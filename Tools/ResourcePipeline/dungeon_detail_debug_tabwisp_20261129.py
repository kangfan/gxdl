# -*- coding: utf-8 -*-
"""页签残留云絮像素采样。"""
import cv2
import numpy as np

BATCH = r"E:/workspace/gxdl/ResourceCache/dungeon-detail-20261129"
IMG = cv2.imread(rf"{BATCH}/raw/concept-720x1280-v2.png")
hsv = cv2.cvtColor(IMG, cv2.COLOR_BGR2HSV)
print("== tab-back 顶部右侧云絮区 (x200-235, y24-36)")
for y in (26, 30, 34):
    row = []
    for x in (205, 215, 225, 235):
        h, s, v = hsv[y, x]
        row.append(f"({h},{s},{v})")
    print(" y", y, " ".join(row))
print("== tab-back 右端尖角 (x236-248, y48-56)")
for y in (50, 54):
    row = []
    for x in (238, 243, 248):
        h, s, v = hsv[y, x]
        row.append(f"({h},{s},{v})")
    print(" y", y, " ".join(row))
print("== tab-back 面部参考 (x60-200, y45-60)")
for y in (48, 58):
    row = []
    for x in (70, 120, 180):
        h, s, v = hsv[y, x]
        row.append(f"({h},{s},{v})")
    print(" y", y, " ".join(row))
print("== tab 底部左侧云 (x30-60, y80-90)")
for y in (82, 88):
    row = []
    for x in (35, 50, 60):
        h, s, v = hsv[y, x]
        row.append(f"({h},{s},{v})")
    print(" y", y, " ".join(row))
