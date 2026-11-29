# -*- coding: utf-8 -*-
"""dungeon-detail-20261129 收尾: 清雾核验 + 布局预览 + 元素清单 + manifest + receipt。"""
import os, json, glob, hashlib
import cv2
import numpy as np

ROOT = r"E:/workspace/gxdl"
BATCH = rf"{ROOT}/ResourceCache/dungeon-detail-20261129"
PROC = rf"{BATCH}/processed"
EVID = rf"{BATCH}/evidence"
RAW = rf"{BATCH}/raw/concept-720x1280-v2.png"

def sha256(p):
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""):
            h.update(b)
    return h.hexdigest()

# ---- 1) 清雾核验 (alpha<16 置 0) 并统计 ----
report = {}
files = sorted(glob.glob(rf"{PROC}/*.png"))
for p in files:
    im = cv2.imread(p, cv2.IMREAD_UNCHANGED)
    if im is None or im.ndim != 3 or im.shape[2] != 4:
        continue
    a = im[..., 3]
    low_before = float(((a > 0) & (a < 16)).mean() * 100)
    a2 = np.where(a < 16, 0, a)
    im[..., 3] = a2
    cv2.imwrite(p, im)
    report[os.path.basename(p)] = {
        "size": [im.shape[1], im.shape[0]],
        "alpha_lt16_before_pct": round(low_before, 3),
        "alpha_lt16_after_pct": 0.0,
        "alpha_nonzero_pct": round(float((a2 > 0).mean() * 100), 1),
    }
    print(f"{os.path.basename(p):24s} {im.shape[1]}x{im.shape[0]}  low<16: {low_before:.2f}% -> 0")

# ---- 2) 元素清单 (显示尺寸按 720 宽口径折算, 系数 720/941) ----
SCALE = 720 / 941
DISPLAY_SPEC = {
    "bg-full": ("720x1280 整页", "云雾山水+金线路径+月出, UI 已移除补绘"),
    "plaque-title": ("约460x90", "青玉金边横匾(题名实时)"),
    "tab-back": ("约170x52", "返回垂页签, 保留<角标(文字实时)"),
    "tab-record": ("约200x52", "收益记录垂页签(文字实时)"),
    "deco-band-l": ("饰带/分隔线", "金饰线左, 可兼作匾-签连接带"),
    "deco-band-r": ("饰带/分隔线", "金饰线右"),
    "plate-N-cleared": ("约150x250", "已通关: 青玉牌+左上角✓徽记(烤在牌上)"),
    "plate-N-locked": ("约150x250", "未解锁: 深灰暗牌+金挂锁+锁链"),
    "plate-7-current": ("约150x250", "可挑战/当前: 亮金框牌, 不含底部光晕"),
    "halo-selected": ("约190x90", "金椭圆光环, 运行时垫铭牌底部"),
    "panel-detail": ("约698x415", "青玉半透明面板整幅(含题签横带/金饰线/四角卷云, 无内容)"),
    "label-firstclear": ("约150x44", "首通奖励小标签牌(文字实时)"),
    "slot-reward-N": ("约118x123", "奖励圆槽: 金环+青玉底纹空槽(图标数值实时)"),
    "btn-challenge": ("约340x86", "挑战主钮 暖金卷轴钮(文字实时)"),
    "btn-speedup": ("约240x86", "速通副钮 青玉描金钮(文字实时)"),
    "deco-diamond": ("小饰件", "条件行菱形饰"),
}
def spec_for(name):
    for k, v in DISPLAY_SPEC.items():
        if "N" in k and name.split("-")[0] == k.split("-N")[0].replace("-N", ""):
            pass
    if name.startswith("plate") and "cleared" in name: return DISPLAY_SPEC["plate-N-cleared"]
    if name.startswith("plate") and "locked" in name: return DISPLAY_SPEC["plate-N-locked"]
    if name == "plate-7-current": return DISPLAY_SPEC["plate-7-current"]
    if name.startswith("slot-reward"): return DISPLAY_SPEC["slot-reward-N"]
    return DISPLAY_SPEC.get(name, ("", ""))

elements = []
for p in files:
    n = os.path.basename(p)[:-4]
    im = cv2.imread(p, cv2.IMREAD_UNCHANGED)
    if im is None or im.ndim != 3 or im.shape[2] != 4:
        if n == "bg-full":
            im2 = cv2.imread(p, cv2.IMREAD_COLOR)
            elements.append({
                "name": n, "file": f"processed/{n}.png",
                "sliceSourceSize": [im2.shape[1], im2.shape[0]],
                "displaySizeAt720": [round(im2.shape[1] * SCALE), round(im2.shape[0] * SCALE)],
                "displaySpec": DISPLAY_SPEC[n][0], "note": DISPLAY_SPEC[n][1],
                "opaquePct": 100.0, "semiPct": 0.0, "alpha": "不透明整页底图",
            })
        continue
    w, h = im.shape[1], im.shape[0]
    spec, desc = spec_for(n)
    a = im[..., 3]
    opaque = float((a >= 250).mean() * 100)
    semi = float(((a > 16) & (a < 250)).mean() * 100)
    elements.append({
        "name": n, "file": f"processed/{n}.png",
        "sliceSourceSize": [w, h],
        "displaySizeAt720": [round(w * SCALE), round(h * SCALE)],
        "displaySpec": spec, "note": desc,
        "opaquePct": round(opaque, 1), "semiPct": round(semi, 1),
    })
with open(rf"{PROC}/element-list.json", "w", encoding="utf-8") as f:
    json.dump({"scaleNote": "displaySizeAt720 = 切片源尺寸 x 720/941 (V2 概念图原生比例, 无拉伸); "
                            "displaySpec 为需求规格近似值, V2 实际元素略小, 接入时按布局统一缩放",
               "elements": elements}, f, ensure_ascii=False, indent=1)
print("element-list.json written:", len(elements))

# ---- 3) 布局预览: bg + 元素按 V2 原位回贴 (offsets.json 优先) ----
bg = cv2.imread(rf"{PROC}/bg-full.png", cv2.IMREAD_COLOR).astype(np.float32)
H, W = bg.shape[:2]
canvas = bg.copy()
LAYOUT = {
    "panel-detail": (10, 1145), "plaque-title": (238, 3), "tab-back": (12, 22),
    "tab-record": (710, 22), "btn-challenge": (80, 1492), "btn-speedup": (590, 1492),
    "plate-1-locked": (188, 190), "plate-2-cleared": (176, 373), "plate-3-locked": (188, 556),
    "plate-4-cleared": (176, 738), "plate-5-locked": (188, 924), "plate-6-locked": (566, 258),
    "plate-7-current": (588, 438), "plate-8-cleared": (566, 614), "plate-9-locked": (566, 790),
    "plate-10-cleared": (566, 962), "label-firstclear": (48, 1236), "deco-diamond": (58, 1426),
    "deco-band-l": (146, 1177), "deco-band-r": (640, 1177),
}
try:
    with open(rf"{EVID}/offsets.json", encoding="utf-8") as f:
        OFF = json.load(f)
except FileNotFoundError:
    OFF = {}
for k, v in OFF.items():
    LAYOUT[k] = tuple(v)
SLOTS = [(208, 1349), (385, 1349), (562, 1349), (738, 1349)]

def paste(canvas, rgba, x, y, scale=1.0):
    im = rgba
    if scale != 1.0:
        im = cv2.resize(rgba, None, fx=scale, fy=scale, interpolation=cv2.INTER_AREA)
    h, w = im.shape[:2]
    x2, y2 = min(W, x + w), min(H, y + h)
    if x >= W or y >= H or x2 <= 0 or y2 <= 0:
        return
    roi = canvas[y:y2, x:x2]
    a = im[:y2 - y, :x2 - x, 3:4].astype(np.float32) / 255.0
    canvas[y:y2, x:x2] = roi * (1 - a) + im[:y2 - y, :x2 - x, :3].astype(np.float32) * a

def load_rgba(n):
    p = rf"{PROC}/{n}.png"
    im = cv2.imread(p, cv2.IMREAD_UNCHANGED)
    if im is None or im.shape[2] != 4:
        return None
    return im

for n, (x, y) in LAYOUT.items():
    im = load_rgba(n)
    if im is None:
        continue
    h, w = im.shape[:2]
    # 贴回原切件 abs_off 位置: panel/plaque/tabs/btns/labels 的 off 存在文件记录中, 这里用布局表
    paste(canvas, im, x, y)
for (cx, cy), i in zip(SLOTS, range(1, 5)):
    im = load_rgba(f"slot-reward-{i}")
    if im is not None:
        paste(canvas, im, cx - im.shape[1] // 2, cy - im.shape[0] // 2)
im = load_rgba("halo-selected")
if im is not None:
    paste(canvas, im, 588 + 64 - im.shape[1] // 2, 438 + 170 - 30)
out = np.clip(canvas, 0, 255).astype(np.uint8)
cv2.imwrite(rf"{EVID}/preview-layout.png", out)
cv2.imwrite(rf"{EVID}/preview-layout-half.png", cv2.resize(out, (W // 2, H // 2), interpolation=cv2.INTER_AREA))
print("preview-layout written")

# ---- 4) SHA256 汇总 ----
sums = {os.path.basename(p): sha256(p) for p in files}
with open(rf"{EVID}/sha256.json", "w", encoding="utf-8") as f:
    json.dump(sums, f, indent=1)
print("sha256.json written:", len(sums))
