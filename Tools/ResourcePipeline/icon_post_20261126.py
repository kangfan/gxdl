"""icon-redraw-20261126 后处理：清雾 -> 切片 -> 规格化 125 -> 质检报告。
用法: python icon_post_20261126.py
"""
import json
import os
import subprocess
import sys

import numpy as np
from PIL import Image

ROOT = "G:/demos/gxdl"
B = f"{ROOT}/ResourceCache/icon-redraw-20261126"
PY = sys.executable
CLEAN = f"{ROOT}/Tools/ResourcePipeline/clean_alpha_mist.py"

# 单件：raw 名 -> key；sheet：名 -> (列数, [keys])
PLAN = {
    "singles": ["resource-dust", "resource-ore", "equipment-02", "equipment-01", "slot-background"],
    "sheets": {"sheet-quality": (5, [f"quality-{i}" for i in range(1, 6)]),
               "sheet-gear": (3, ["equipment-03", "equipment-04", "equipment-05"])},
}
FULLBLEED = {"slot-background"}  # 槽底近满格
FRAME_KEYS = {f"quality-{i}" for i in range(1, 6)}


def clean(src, dst):
    subprocess.run([PY, CLEAN, src, dst, "16"], check=True)


def keep_major_components(img, min_frac=0.15):
    """保留面积 >= 最大连通域 15% 的组件，去掉切片带入的邻格细小残片。"""
    a = np.array(img)[:, :, 3] > 16
    h, w = a.shape
    seen = np.zeros((h, w), bool)
    comps = []
    for sy in range(h):
        for sx in range(w):
            if a[sy, sx] and not seen[sy, sx]:
                stack = [(sy, sx)]
                seen[sy, sx] = True
                comp = []
                while stack:
                    y, x = stack.pop()
                    comp.append((y, x))
                    for dy, dx in ((1,0),(-1,0),(0,1),(0,-1)):
                        ny, nx = y+dy, x+dx
                        if 0 <= ny < h and 0 <= nx < w and a[ny, nx] and not seen[ny, nx]:
                            seen[ny, nx] = True
                            stack.append((ny, nx))
                comps.append(comp)
    if not comps:
        return img
    mx = max(len(c) for c in comps)
    keep_ids = [c for c in comps if len(c) >= mx * min_frac]
    if len(keep_ids) == len(comps):
        return img
    mask = np.zeros((h, w), np.uint8)
    for c in keep_ids:
        for y, x in c:
            mask[y, x] = 255
    out = np.array(img).copy()
    out[:, :, 3] = np.minimum(out[:, :, 3], mask)
    return Image.fromarray(out)


def cell_normalize(img, target_maxdim, drop_fragments=False):
    """裁内容 bbox、按最长边缩放、居中放入 125x125 透明格。"""
    if drop_fragments:
        img = keep_major_components(img)
    a = np.array(img)[:, :, 3]
    ys, xs = np.where(a > 16)
    if len(xs) == 0:
        raise SystemExit("empty content")
    x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
    c = img.crop((x0, y0, x1, y1))
    w, h = c.size
    s = target_maxdim / max(w, h)
    c = c.resize((max(1, round(w * s)), max(1, round(h * s))), Image.LANCZOS)
    cell = Image.new("RGBA", (125, 125), (0, 0, 0, 0))
    cell.paste(c, ((125 - c.size[0]) // 2, (125 - c.size[1]) // 2), c)
    return cell


def main():
    report = {}
    outs = []
    for name in PLAN["singles"]:
        src = f"{B}/raw/{name}.png"
        mid = f"{B}/processed/_clean-{name}.png"
        clean(src, mid)
        img = Image.open(mid).convert("RGBA")
        tgt = 120 if name in FULLBLEED else 112
        cell = cell_normalize(img, tgt)
        dst = f"{B}/processed/{name}.png"
        cell.save(dst)
        outs.append(name)

    for sheet, (ncols, keys) in PLAN["sheets"].items():
        src = f"{B}/raw/{sheet}.png"
        mid = f"{B}/processed/_clean-{sheet}.png"
        clean(src, mid)
        img = Image.open(mid).convert("RGBA")
        W, H = img.size
        cw = W // ncols
        for i, key in enumerate(keys):
            part = img.crop((i * cw, 0, (i + 1) * cw, H))
            tgt = 120 if key in FRAME_KEYS else 112
            cell = cell_normalize(part, tgt, drop_fragments=True)
            cell.save(f"{B}/processed/{key}.png")
            outs.append(key)

    # 质检
    for key in outs:
        im = Image.open(f"{B}/processed/{key}.png")
        a = np.array(im)[:, :, 3]
        ys, xs = np.where(a > 16)
        corners = [a[0, 0], a[0, -1], a[-1, 0], a[-1, -1]]
        cov = (xs.max() - xs.min() + 1) / 125, (ys.max() - ys.min() + 1) / 125
        report[key] = {
            "size": list(im.size),
            "cornerAlpha": [int(v) for v in corners],
            "alphaCoverage": round(float((a > 16).mean()), 3),
            "contentBBox": [round(v, 2) for v in cov],
        }
    print(json.dumps(report, indent=1))
    # 预览对比图：新图标 vs 现图标
    order = ["resource-dust", "resource-ore", "equipment-01", "equipment-02",
             "quality-1", "quality-2", "quality-3", "quality-4", "quality-5",
             "equipment-03", "equipment-04", "equipment-05", "slot-background"]
    sheet = Image.new("RGBA", (4 * 260, 4 * 130), (24, 34, 34, 255))
    for i, k in enumerate(order):
        cx, cy = (i % 4) * 260, (i // 4) * 130
        old = Image.open(f"{B}/current-crops/{k}.png")
        new = Image.open(f"{B}/processed/{k}.png")
        sheet.paste(old, (cx + 2, cy + 2), old)
        sheet.paste(new, (cx + 130, cy + 2), new)
    sheet.convert("RGB").save(f"{B}/processed/_preview-old-vs-new.png")
    print("preview saved")


if __name__ == "__main__":
    main()
