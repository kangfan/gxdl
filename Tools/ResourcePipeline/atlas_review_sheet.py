"""切片核验拼图：全量编号拼图 + 小件 4x 放大拼图。
用法: atlas_review_sheet.py <切片文件夹>
输出: 文件夹内 _contact_sheet.png / _small_sheet.png
"""
import os
import sys
import glob
import cv2
import numpy as np


def tile(im, max_w, max_h):
    hh, ww = im.shape[:2]
    scale = min(max_w / ww, max_h / hh, 1.0)
    if scale < 1.0:
        im = cv2.resize(im, (max(1, int(ww * scale)), max(1, int(hh * scale))), interpolation=cv2.INTER_AREA)
    hh, ww = im.shape[:2]
    if im.shape[2] == 4:
        alpha = im[:, :, 3:4].astype(np.float32) / 255.0
        bg = np.full((hh, ww, 3), 255, np.uint8)
        return (im[:, :, :3] * alpha + bg * (1 - alpha)).astype(np.uint8)
    return im[:, :, :3]


def sheet(files, cell_w, cell_h, zoom, out_path):
    cols = 6
    rows_n = (len(files) + cols - 1) // cols
    img = np.full((rows_n * cell_h, cols * cell_w, 3), 245, np.uint8)
    for i, f in enumerate(files):
        im = cv2.imread(f, cv2.IMREAD_UNCHANGED)
        if im is None:
            continue
        if zoom > 1:
            im = cv2.resize(im, (im.shape[1] * zoom, im.shape[0] * zoom), interpolation=cv2.INTER_NEAREST)
        t = tile(im, cell_w - 16, cell_h - 30)
        hh, ww = t.shape[:2]
        r, c = divmod(i, cols)
        x0, y0 = c * cell_w + (cell_w - ww) // 2, r * cell_h + 4
        img[y0:y0 + hh, x0:x0 + ww] = t
        cv2.putText(img, os.path.basename(f).rsplit(".", 1)[0], (c * cell_w + 6, r * cell_h + cell_h - 8),
                    cv2.FONT_HERSHEY_SIMPLEX, 0.42, (60, 60, 60), 1, cv2.LINE_AA)
    cv2.imwrite(out_path, img)
    print(out_path, len(files), "items")


def main(d):
    files = sorted(glob.glob(os.path.join(d, "*.png")))
    if not files:
        raise SystemExit(f"no png in {d}")
    sheet(files, 240, 170, 1, os.path.join(d, "_contact_sheet.png"))
    small = [f for f in files if max(cv2.imread(f, cv2.IMREAD_UNCHANGED).shape[:2]) < 60]
    if small:
        sheet(small, 260, 130, 4, os.path.join(d, "_small_sheet.png"))


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else ".")
