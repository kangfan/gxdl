# -*- coding: utf-8 -*-
"""速通钮 gold 掩膜分步可视化。"""
import cv2
import numpy as np

BATCH = r"E:/workspace/gxdl/ResourceCache/dungeon-detail-20261129"
IMG = cv2.imread(rf"{BATCH}/raw/concept-720x1280-v2.png")
x1, y1, x2, y2 = 590, 1492, 834, 1588
pad = 16
crop = IMG[y1 - pad:y2 + pad, x1 - pad:x2 + pad].astype(np.float32)
bic = (pad, pad, crop.shape[1] - pad, crop.shape[0] - pad)
hsv = cv2.cvtColor(np.clip(crop, 0, 255).astype(np.uint8), cv2.COLOR_BGR2HSV).astype(np.float32)
Hh, S, V = hsv[..., 0], hsv[..., 1], hsv[..., 2]
gold = (Hh < 42) & (S > 30) & (V > 150)
m = (gold.astype(np.uint8)) * 255
ch, cw = crop.shape[:2]
box_m = np.zeros((ch, cw), np.uint8)
box_m[bic[1]:bic[3], bic[0]:bic[2]] = 255
m = m * (box_m > 0)
cv2.imwrite(rf"{BATCH}/evidence/probe/speed-m0.png", m)
m2 = cv2.morphologyEx(m, cv2.MORPH_CLOSE, np.ones((9, 9), np.uint8))
cv2.imwrite(rf"{BATCH}/evidence/probe/speed-m1.png", m2)
n, lab, stats, cent = cv2.connectedComponentsWithStats((m2 > 40).astype(np.uint8), 8)
print("components:", n - 1)
order = np.argsort(-stats[1:, cv2.CC_STAT_AREA]) + 1
for i in order[:6]:
    print("  comp", i, "area", stats[i, cv2.CC_STAT_AREA], "bbox",
          stats[i, cv2.CC_STAT_LEFT], stats[i, cv2.CC_STAT_TOP],
          stats[i, cv2.CC_STAT_WIDTH], stats[i, cv2.CC_STAT_HEIGHT])
big = (lab == order[0]).astype(np.uint8)
cv2.imwrite(rf"{BATCH}/evidence/probe/speed-comp.png", big * 255)
