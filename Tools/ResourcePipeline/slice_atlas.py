import os
import sys
import cv2
import numpy as np


def slice_transparent_atlas(image_path, output_dir, padding=0, alpha_thresh=0):
    os.makedirs(output_dir, exist_ok=True)

    img = cv2.imread(image_path, cv2.IMREAD_UNCHANGED)
    if img is None or img.ndim < 3 or img.shape[2] < 4:
        raise ValueError("请确保输入的是带有透明通道的 PNG 图片")

    alpha = img[:, :, 3]
    _, binary = cv2.threshold(alpha, alpha_thresh, 255, cv2.THRESH_BINARY)
    num_labels, _, stats, _ = cv2.connectedComponentsWithStats(binary, connectivity=8)

    boxes = [stats[i] for i in range(1, num_labels) if stats[i][2] >= 4 and stats[i][3] >= 4]
    # ponytail: 按 (y,x) 排序，行距不齐的图集会交错；需要时再改行聚类
    boxes.sort(key=lambda b: (b[1], b[0]))

    count = 0
    h_img, w_img = img.shape[:2]
    for x, y, w, h, _area in boxes:
        x1, y1 = max(0, x - padding), max(0, y - padding)
        x2, y2 = min(w_img, x + w + padding), min(h_img, y + h + padding)
        cv2.imwrite(os.path.join(output_dir, f"sprite_{count:03d}.png"), img[y1:y2, x1:x2])
        count += 1

    print(f"切图完成，共导出 {count} 张独立素材至 {output_dir}")
    return count


def _selftest():
    import tempfile
    atlas = np.zeros((100, 100, 4), np.uint8)
    atlas[10:30, 10:40, 3] = 255
    atlas[60:90, 50:80, 3] = 255
    d = tempfile.mkdtemp()
    p = os.path.join(d, "atlas.png")
    cv2.imwrite(p, atlas)
    out = os.path.join(d, "sprites")
    assert slice_transparent_atlas(p, out) == 2
    files = sorted(os.listdir(out))
    assert files == ["sprite_000.png", "sprite_001.png"]
    first = cv2.imread(os.path.join(out, files[0]), cv2.IMREAD_UNCHANGED)
    assert first.shape[0] == 20, "排序错误：第一张应是上方图块"
    print("selftest ok")


if __name__ == "__main__":
    if "--selftest" in sys.argv:
        _selftest()
    else:
        src = sys.argv[1] if len(sys.argv) > 1 else "atlas.png"
        dst = sys.argv[2] if len(sys.argv) > 2 else "output_sprites"
        pad = int(sys.argv[3]) if len(sys.argv) > 3 else 0
        thresh = int(sys.argv[4]) if len(sys.argv) > 4 else 0
        slice_transparent_atlas(src, dst, pad, thresh)
