# -*- coding: utf-8 -*-
"""挑战钮 patch_fill 调试: 掩膜覆盖 vs 实际清除效果。"""
import cv2
import numpy as np

BATCH = r"E:/workspace/gxdl/ResourceCache/dungeon-detail-20261129"
IMG = cv2.imread(rf"{BATCH}/raw/concept-720x1280-v2.png").astype(np.float32)
H, W = IMG.shape[:2]

def inpaint_u8(img_u8, mask, r=4):
    return cv2.inpaint(img_u8, mask, r, cv2.INPAINT_TELEA)

def to_u8(x):
    return np.clip(x, 0, 255).astype(np.uint8)

def patch_fill(img, mask):
    u8 = to_u8(img)
    base = inpaint_u8(u8, mask, 12)
    base = inpaint_u8(base, mask, 6).astype(np.float32)
    blur = cv2.GaussianBlur(u8, (0, 0), 12).astype(np.float32)
    hf = u8.astype(np.float32) - blur
    hf = np.clip(hf + 128, 0, 255).astype(np.uint8)
    hf_fix = inpaint_u8(hf, mask, 4).astype(np.float32) - 128
    hf_fix = np.clip(hf_fix, -14, 14)
    mf = cv2.GaussianBlur(mask.astype(np.float32) / 255.0, (0, 0), 3)[..., None]
    out = img * (1 - mf) + (base + hf_fix) * mf
    return np.clip(out, 0, 255)

# 挑战 ROI
x1, y1, x2, y2 = 268, 1512, 390, 1575
m = np.zeros((H, W), np.uint8)
roi = to_u8(IMG[y1:y2, x1:x2])
L = cv2.cvtColor(roi, cv2.COLOR_BGR2GRAY).astype(np.float32)
mm = (L < 135).astype(np.uint8) * 255
mm = cv2.dilate(mm, np.ones((5, 5), np.uint8))
m[y1:y2, x1:x2] = mm
print("mask px:", int((m > 0).sum()))
out = patch_fill(IMG, m)
cv2.imwrite(rf"{BATCH}/evidence/probe/chal-before.png", to_u8(IMG[1495:1600, 80:566]))
cv2.imwrite(rf"{BATCH}/evidence/probe/chal-after.png", to_u8(out[1495:1600, 80:566]))
cv2.imwrite(rf"{BATCH}/evidence/probe/chal-mask.png", m[1495:1600, 80:566])
