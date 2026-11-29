# -*- coding: utf-8 -*-
"""按钮去字掩膜可视化。"""
import cv2
import numpy as np

BATCH = r"E:/workspace/gxdl/ResourceCache/dungeon-detail-20261129"
IMG = cv2.imread(rf"{BATCH}/raw/concept-720x1280-v2.png")
H, W = IMG.shape[:2]

def dump(name, box, inset, mode, dil=5):
    x1, y1, x2, y2 = box
    ix1, iy1, ix2, iy2 = x1 + inset, y1 + inset, x2 - inset, y2 - inset
    roi = IMG[iy1:iy2, ix1:ix2]
    L = cv2.cvtColor(roi, cv2.COLOR_BGR2GRAY).astype(np.float32)
    hsv = cv2.cvtColor(roi, cv2.COLOR_BGR2HSV).astype(np.float32)
    Hh, S = hsv[..., 0], hsv[..., 1]
    if mode == "bright":
        m = (L > 168) & (S < 120)
    elif mode == "dark":
        m = L < 135
    m_u8 = cv2.dilate((m.astype(np.uint8)) * 255, np.ones((dil, dil), np.uint8))
    full = np.zeros((H, W), np.uint8)
    full[iy1:iy2, ix1:ix2] = m_u8
    # 覆盖率 + 字区覆盖
    zone = full[max(0, y1):y2, max(0, x1):x2]
    print(f"{name}: mask-frac-in-box={zone.mean()/255:.3f}")
    cv2.imwrite(rf"{BATCH}/evidence/probe/tm-{name}.png", cv2.addWeighted(
        cv2.resize(IMG[y1 - 10:y2 + 10, x1 - 10:x2 + 10], None, fx=1.6, fy=1.6), 1.0,
        cv2.cvtColor(cv2.resize(cv2.dilate(full[y1 - 10:y2 + 10, x1 - 10:x2 + 10],
                    np.ones((3, 3), np.uint8)), None, fx=1.6, fy=1.6),
                    cv2.COLOR_GRAY2BGR), 0.6, 0))

dump("challenge", (140, 1506, 505, 1587), 4, "dark")
dump("speedup", (636, 1502, 794, 1582), 3, "bright")

# 文字实际范围: 挑战=深色, 速通=亮色, 用大区域扫描
sub = IMG[1495:1600, 250:520]
Ls = cv2.cvtColor(sub, cv2.COLOR_BGR2GRAY)
ys, xs = np.where(Ls < 120)
print("challenge dark bbox abs:", xs.min() + 250, xs.max() + 250, ys.min() + 1495, ys.max() + 1495)
sub2 = IMG[1498:1590, 660:800]
Ls2 = cv2.cvtColor(sub2, cv2.COLOR_BGR2GRAY)
hsv2 = cv2.cvtColor(sub2, cv2.COLOR_BGR2HSV)
m2 = (Ls2 > 180) & (hsv2[..., 1] < 110)
ys2, xs2 = np.where(m2)
print("speedup bright bbox abs:", xs2.min() + 660, xs2.max() + 660, ys2.min() + 1498, ys2.max() + 1498)
