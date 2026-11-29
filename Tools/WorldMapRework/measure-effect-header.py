# -*- coding: utf-8 -*-
"""测量效果图页头金匾与题字几何（1440x2560 → 750 设计折算）。"""
import numpy as np
from PIL import Image

im = Image.open('G:/demos/gxdl/Art/寻虚/效果图.png').convert('RGB')
a = np.array(im)
h, w = a.shape[:2]
f = 750.0 / w  # 设计折算系数

# 金匾区域：y 约 270-400/2560（设计 187-278）。暖金边框色：R>170, G 120-170, B<110
reg = a[0:520, 0:w]
r = reg[:, :, 0].astype(int); g = reg[:, :, 1].astype(int); b = reg[:, :, 2].astype(int)
gold = (r > 165) & (g > 115) & (g < 185) & (b < 115) & (r - b > 70)
cols = np.where(gold.sum(axis=0) > 8)[0]
rows = np.where(gold.sum(axis=1) > 8)[0]
print('plaque gold bbox px x', cols.min(), cols.max(), 'y', rows.min(), rows.max())
print('plaque design x %.0f-%.0f (w %.0f) y %.0f-%.0f (h %.0f)' % (
    cols.min() * f, cols.max() * f, (cols.max() - cols.min()) * f,
    rows.min() * f, rows.max() * f, (rows.max() - rows.min()) * f))

# 题字（匾内深棕字）与副题字高：在匾 bbox 内找暗行/列跨度
x0, x1, y0, y1 = cols.min(), cols.max(), rows.min(), rows.max()
inner = a[y0:y1, x0:x1]
ri = inner[:, :, 0].astype(int); gi = inner[:, :, 1].astype(int); bi = inner[:, :, 2].astype(int)
ink = (ri < 150) & (bi < 110)
irows = np.where(ink.sum(axis=1) > 3)[0]
print('title ink rows px', irows.min(), irows.max(), '-> 字高设计 %.0f' % ((irows.max() - irows.min()) * f))

# 副题：匾下方 y 400-470/2560
reg2 = a[y1 + 10:y1 + 120, 0:w]
r2 = reg2[:, :, 0].astype(int); g2 = reg2[:, :, 1].astype(int); b2 = reg2[:, :, 2].astype(int)
sub = (r2 < 150) & (b2 < 150)
scols = np.where(sub.sum(axis=0) > 2)[0]
srows = np.where(sub.sum(axis=1) > 2)[0]
if len(scols):
    print('subtitle design x %.0f-%.0f y %.0f-%.0f 字高 %.0f' % (
        scols.min() * f, scols.max() * f, (y1 + 10 + srows.min()) * f,
        (y1 + 10 + srows.max()) * f, (srows.max() - srows.min()) * f))
