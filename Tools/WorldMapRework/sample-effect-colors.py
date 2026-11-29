# -*- coding: utf-8 -*-
"""采样效果图页头副题与题字颜色。"""
import numpy as np
from PIL import Image

im = Image.open('G:/demos/gxdl/Art/寻虚/效果图.png').convert('RGB')
print(im.size)
a = np.array(im)
h, w = a.shape[:2]

# 副题：金匾下方（金匾约 y 290-375/1998，副题约 y 385-440）
sx0, sx1 = int(w * 90 / 1125), int(w * 420 / 1125)
sy0, sy1 = int(h * 382 / 1998), int(h * 445 / 1998)
reg = a[sy0:sy1, sx0:sx1].reshape(-1, 3)
lum = reg.astype(int).sum(axis=1) / 3
dark = reg[lum < 135]
print('subtitle dark mean', dark.mean(axis=0) if len(dark) else None, len(dark))

# 题字：金匾内
tx0, tx1 = int(w * 150 / 1125), int(w * 390 / 1125)
ty0, ty1 = int(h * 295 / 1998), int(h * 372 / 1998)
reg2 = a[ty0:ty1, tx0:tx1].reshape(-1, 3)
lum2 = reg2.astype(int).sum(axis=1) / 3
dark2 = reg2[lum2 < 145]
print('title dark mean', dark2.mean(axis=0) if len(dark2) else None, len(dark2))
