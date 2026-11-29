# -*- coding: utf-8 -*-
"""ICON 重拼：icon-redraw-20261126 13 张 125x125 approved PNG 替换
item-icons-20261110.png 对应单元（键名/GUID/其余 77 键不动）。
单元坐标取自 .meta 内 name→rect（Unity 纹理坐标，y 向上）。"""
import hashlib
import io
import json
import re

from PIL import Image

BATCH = 'G:/demos/gxdl/ResourceCache/icon-redraw-20261126'
ATLAS = 'G:/demos/gxdl/Assets/Resources/Game/Guxu/Expansion/Icons/item-icons-20261110.png'
META = ATLAS + '.meta'

KEYS = ['resource-dust', 'resource-ore', 'quality-1', 'quality-2', 'quality-3', 'quality-4', 'quality-5',
        'equipment-01', 'equipment-02', 'equipment-03', 'equipment-04', 'equipment-05', 'slot-background']


def sha256(path):
    h = hashlib.sha256()
    with open(path, 'rb') as f:
        for chunk in iter(lambda: f.read(1 << 20), b''):
            h.update(chunk)
    return h.hexdigest()


manifest = json.load(io.open(BATCH + '/manifest.json', encoding='utf-8'))
by_key = {e['key']: e for e in manifest['entries']}

# 先备份当前图集
backup = ATLAS + '.pre-repack-bak'
with open(ATLAS, 'rb') as s, open(backup, 'wb') as d:
    d.write(s.read())
print('backup ->', backup)

atlas = Image.open(ATLAS).convert('RGBA')
meta = io.open(META, encoding='utf-8').read()

for key in KEYS:
    entry = by_key[key]
    png = BATCH + '/' + entry['output']
    got = sha256(png)
    assert got == entry['outputSha256'], ('sha mismatch', key, got)
    icon = Image.open(png).convert('RGBA')
    assert icon.size == (125, 125), (key, icon.size)
    m = re.search(r'name: ' + re.escape(key) + r'\s+rect:\s*serializedVersion: 2\s*x: ([\d.]+)\s*y: ([\d.]+)\s*width: ([\d.]+)\s*height: ([\d.]+)', meta.replace('\r', ''))
    assert m, ('meta rect not found', key)
    x, y, w, h = (float(g) for g in m.groups())
    assert int(w) == 125 and int(h) == 125, (key, w, h)
    px, py = int(x), int(atlas.height - y - h)
    atlas.paste(icon, (px, py))  # 无 mask 整格替换：新图标透明区同时清掉旧内容
    print(key, 'cell@', px, py)

atlas.save(ATLAS)
print('atlas saved', atlas.size, 'sha', sha256(ATLAS)[:16])
