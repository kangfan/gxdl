"""清除模型生成图集的半透明底雾：alpha < 阈值 的像素置为全透明。
用法: clean_alpha_mist.py <输入> <输出> [阈值=16]
"""
import sys
import cv2
import numpy as np

src, dst = sys.argv[1], sys.argv[2]
thresh = int(sys.argv[3]) if len(sys.argv) > 3 else 16
img = cv2.imread(src, cv2.IMREAD_UNCHANGED)
assert img is not None and img.shape[2] == 4, "need RGBA png"
a = img[:, :, 3]
cut = a < thresh
img[:, :, 3] = np.where(cut, 0, a)
cv2.imwrite(dst, img)
print(f"cleared {cut.mean()*100:.1f}% low-alpha px (<{thresh}) -> {dst}")
