# -*- coding: utf-8 -*-
"""面板分割调试。"""
import cv2
import numpy as np

BATCH = r"E:/workspace/gxdl/ResourceCache/dungeon-detail-20261129"
W_img = np.load(rf"{BATCH}/evidence/work-notext.npy").astype(np.float32)
BG = np.load(rf"{BATCH}/evidence/bg-fill.npy").astype(np.float32)
H, W = W_img.shape[:2]
x1, y1, x2, y2 = 10, 1145, 932, 1668
pad = 16
X1, Y1 = x1 - pad, y1 - pad
X2, Y2 = min(W, x2 + pad), min(H, y2 + pad)
C = W_img[Y1:Y2, X1:X2].astype(np.float32)
Bb = BG[Y1:Y2, X1:X2].astype(np.float32)
print("C", C.shape, "Bb", Bb.shape, "C mean", C.mean(), "Bb mean", Bb.mean())
d = np.linalg.norm(C - Bb, axis=2)
box_m = np.zeros(C.shape[:2], np.uint8)
box_m[y1 - Y1:y2 - Y1, x1 - X1:x2 - X1] = 255
sel = d[box_m > 0]
print("d in box: mean", sel.mean(), "p50", np.percentile(sel, 50), "p90", np.percentile(sel, 90))
t, _ = cv2.threshold(np.clip(sel, 0, 255).astype(np.uint8), 0, 255,
                     cv2.THRESH_BINARY + cv2.THRESH_OTSU)
print("otsu t =", t)
alpha = np.clip((d - t * 0.5) / (t * 0.8), 0, 1) * (box_m > 0)
print("alpha>0.6 frac:", (alpha > 0.6).mean())
a_u8 = np.clip(alpha * 255, 0, 255).astype(np.uint8)
a_u8 = cv2.morphologyEx(a_u8, cv2.MORPH_CLOSE, np.ones((7, 7), np.uint8))
n, lab, stats, _ = cv2.connectedComponentsWithStats((a_u8 > 60).astype(np.uint8), 8)
print("comps:", n - 1, "top5:", sorted(stats[1:, 4], reverse=True)[:5])
