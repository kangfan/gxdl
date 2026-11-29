# -*- coding: utf-8 -*-
"""dungeon-detail-20261129: 把 evidence/qc-*.png 拼成总览表。"""
import glob, os, cv2
import numpy as np

EVID = r"E:/workspace/gxdl/ResourceCache/dungeon-detail-20261129/evidence"
files = sorted(f for f in glob.glob(rf"{EVID}/qc-*.png") if "overview" not in f)
tiles = []
for f in files:
    im = cv2.imread(f)
    if im is None:
        continue
    h, w = im.shape[:2]
    s = 210.0 / max(h, w)
    im2 = cv2.resize(im, (max(1, int(w * s)), max(1, int(h * s))), interpolation=cv2.INTER_AREA)
    tiles.append((os.path.basename(f)[3:-4], im2))
cols = 6
rows = (len(tiles) + cols - 1) // cols
cw = max(t[1].shape[1] for t in tiles) + 8
ch = max(t[1].shape[0] for t in tiles) + 22
sheet = np.full((rows * ch, cols * cw, 3), 30, np.uint8)
for i, (n, im) in enumerate(tiles):
    r, c = i // cols, i % cols
    y, x = r * ch, c * cw
    sheet[y + 18:y + 18 + im.shape[0], x + 4:x + 4 + im.shape[1]] = im
    cv2.putText(sheet, n, (x + 4, y + 13), cv2.FONT_HERSHEY_SIMPLEX, 0.42, (255, 255, 255), 1)
cv2.imwrite(rf"{EVID}/qc-overview.png", sheet)
print("tiles:", len(tiles))
for n, _ in tiles:
    print(" ", n)
