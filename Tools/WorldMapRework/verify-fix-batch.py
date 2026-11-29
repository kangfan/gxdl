# -*- coding: utf-8 -*-
"""worldmap-fix-20261126 批次核验：SHA256 对照 manifest、尺寸/alpha、
绶带与牌面在切片内的像素配准（用于开发接入的 Image 偏移标定）。"""
import hashlib
import io
import json

import numpy as np
from PIL import Image

BATCH = 'G:/demos/gxdl/ResourceCache/worldmap-fix-20261126'
UI = 'G:/demos/gxdl/Assets/Resources/Game/Guxu/Expansion/UI'

manifest = json.load(io.open(BATCH + '/manifest.json', encoding='utf-8'))

def sha256(path):
    h = hashlib.sha256()
    with open(path, 'rb') as f:
        for chunk in iter(lambda: f.read(1 << 20), b''):
            h.update(chunk)
    return h.hexdigest()

print('== manifest 核验 ==')
for s in manifest['slices']:
    p = BATCH + '/processed/' + s['key'] + '.png'
    got = sha256(p)
    ok = got == s['sha256']
    im = Image.open(p)
    alpha_ok = im.mode == 'RGBA'
    print(s['key'], im.size, 'sha_ok=', ok, 'rgba=', alpha_ok)

print('== 绶带/牌面配准（切片px）==')

def ribbon_bbox(im):
    a = np.array(im)
    rgb = a[:, :, :3].astype(int)
    lum = rgb.sum(axis=2) / 3
    alpha = a[:, :, 3]
    dark = (lum < 110) & (alpha > 150)
    # 绶带=左侧 60px 内最大深色连通（逐行计数后取 bbox）
    dark[:, 60:] = False
    cols = np.where(dark.sum(axis=0) > 10)[0]
    rows = np.where(dark.sum(axis=1) > 5)[0]
    return int(cols.min()), int(rows.min()), int(cols.max()), int(rows.max())

def plaque_bbox(im):
    a = np.array(im)
    rgb = a[:, :, :3].astype(int)
    lum = rgb.sum(axis=2) / 3
    alpha = a[:, :, 3]
    cream = (lum > 195) & (alpha > 150)
    core = cream[:, 60:int(im.size[0] * 0.6)]
    rows = np.where(core.sum(axis=1) > 40)[0]
    cols = np.where(cream.sum(axis=0)[40:] > 40)[0] + 40
    return int(cols.min()), int(rows.min()), int(cols.max()), int(rows.max())

for n in range(1, 11):
    src = (BATCH + '/processed/ch-%d.png' % n) if n % 2 == 1 else (UI + '/ruins-ch-%d.png' % n)
    im = Image.open(src).convert('RGBA')
    rb = ribbon_bbox(im)
    pb = plaque_bbox(im)
    print('ch-%d' % n, im.size, 'ribbon', rb, 'plaque', pb)
