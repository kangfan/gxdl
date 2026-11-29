# -*- coding: utf-8 -*-
# Extended 组绶带/牌面配准（与 verify-fix-batch.py 同口径，供 SliceRect 标定）。
import numpy as np
from PIL import Image

D = 'G:/demos/gxdl/ResourceCache/worldmap-fix-20261126/processed/extended'

def ribbon_bbox(im):
    a = np.array(im)
    rgb = a[:, :, :3].astype(int)
    lum = rgb.sum(axis=2) / 3
    alpha = a[:, :, 3]
    dark = (lum < 110) & (alpha > 150)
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

for n in [1, 3, 5, 7, 9]:
    im = Image.open(D + '/ch-%d.png' % n).convert('RGBA')
    print('ch-%d' % n, im.size, 'ribbon', ribbon_bbox(im), 'plaque', plaque_bbox(im))
