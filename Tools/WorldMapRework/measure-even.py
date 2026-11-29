# -*- coding: utf-8 -*-
# 偶数章（当前 UI 目录）绶带/牌面配准，供 SliceRect 零缩放标定。
import numpy as np
from PIL import Image

UI = 'G:/demos/gxdl/Assets/Resources/Game/Guxu/Expansion/UI'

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

for n in [2, 4, 6, 8, 10]:
    im = Image.open(UI + '/ruins-ch-%d.png' % n).convert('RGBA')
    print('ch-%d' % n, im.size, 'ribbon', ribbon_bbox(im), 'plaque', plaque_bbox(im))
