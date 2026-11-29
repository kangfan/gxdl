# -*- coding: utf-8 -*-
"""速通钮分割参数探查。"""
import cv2
import numpy as np

BATCH = r"E:/workspace/gxdl/ResourceCache/dungeon-detail-20261129"
IMG = cv2.imread(rf"{BATCH}/raw/concept-720x1280-v2.png")
crop = IMG[1476:1604, 574:850]
hsv = cv2.cvtColor(crop, cv2.COLOR_BGR2HSV)
H, S, V = hsv[..., 0].astype(int), hsv[..., 1].astype(int), hsv[..., 2].astype(int)
cv2.imwrite(rf"{BATCH}/evidence/probe/speed-crop.png", crop)
for name, m in [("gold S>25 V>140", (H < 42) & (S > 25) & (V > 140)),
                ("gold S>15 V>160", (H < 42) & (S > 15) & (V > 160)),
                ("bright V>170", V > 170),
                ("notdark V>120", V > 120)]:
    print(name, "frac", round(float(m.mean()), 3))
print("top border:", [tuple(int(v) for v in hsv[y, 760 - 574]) for y in (22, 27, 32)])
print("bot border:", [tuple(int(v) for v in hsv[y, 760 - 574]) for y in (94, 99, 104)])
print("left border:", [tuple(int(v) for v in hsv[54, x]) for x in (26, 36, 46)])
print("right border:", [tuple(int(v) for v in hsv[54, x]) for x in (240, 250, 258)])
print("face:", [tuple(int(v) for v in hsv[59, x]) for x in (86, 126, 186)])
print("shadow below:", [tuple(int(v) for v in hsv[y, 186]) for y in (112, 118, 124)])
