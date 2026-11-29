# -*- coding: utf-8 -*-
"""批次 C 图集切图：按 placement json 的母版区域像素对像素裁出 15 键元素。
输出 ResourceCache/batchc-20261126/art/atlas/processed/sliced/，附切片 SHA 清单。"""
import hashlib
import io
import json
import os

from PIL import Image

ATLAS = 'G:/demos/gxdl/ResourceCache/batchc-20261126/art/atlas'
OUT = os.path.join(ATLAS, 'processed', 'sliced')
os.makedirs(OUT, exist_ok=True)


def sha256(path):
    h = hashlib.sha256()
    with open(path, 'rb') as f:
        for chunk in iter(lambda: f.read(1 << 20), b''):
            h.update(chunk)
    return h.hexdigest()


report = []
for family in ['prep', 'reward']:
    placement = json.load(io.open('%s/placement-%s.json' % (ATLAS, family), encoding='utf-8'))
    sheets = {}
    for p in placement['pages']:
        path = os.path.join(ATLAS, p['output'])
        got = sha256(path)
        assert got == p['sha256'], ('sheet sha mismatch', p['output'], got)
        sheets[placement['pages'].index(p)] = Image.open(path).convert('RGBA')
    for el in placement['elements']:
        sheet = sheets[el['page']]
        box = (el['x'], el['y'], el['x'] + el['w'], el['y'] + el['h'])
        piece = sheet.crop(box)
        out = os.path.join(OUT, el['key'] + '.png')
        piece.save(out)
        # alpha 纯净度：统计 alpha 1-15 残雾占比
        alpha = piece.getchannel('A')
        hist = alpha.histogram()
        mist = sum(hist[1:16])
        total = el['w'] * el['h']
        report.append({
            'key': el['key'], 'page': el['page'], 'box': list(box),
            'size': [el['w'], el['h']], 'sha256': sha256(out),
            'mistRatio': round(mist / total, 5),
        })
        print(el['key'], el['w'], 'x', el['h'], 'mist', round(mist / total, 4))

with io.open(os.path.join(OUT, 'slices.json'), 'w', encoding='utf-8') as f:
    json.dump({'source': 'placement-prep/reward.json 像素对像素裁切', 'slices': report}, f, ensure_ascii=False, indent=1)
print('total', len(report))
