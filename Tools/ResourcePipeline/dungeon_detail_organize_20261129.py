# -*- coding: utf-8 -*-
"""dungeon-detail-20261129 元素图集整理：从已验收概念图 V2 (941x1672) 切分/补绘/透明化。

输入: ResourceCache/dungeon-detail-20261129/raw/concept-720x1280-v2.png (RGB)
输出: ResourceCache/dungeon-detail-20261129/processed/*.png + atlas + evidence/qc-*
方法:
  1) 工作副本去字: 细白字 Telea; 大字 = Telea 基底 + 高频纹理修补(高频图本身按掩膜修补)
  2) 元素 rough box + 距离/色相分割抠出, 软边带用背景估计做反解去色边
  3) 干净底图: 顶栏/铭牌 Telea; 面板区 1/8 尺度结构补绘 + 上方云带高频纹理迁移 + 竖向雾化渐变
  4) 面板整体对合成底 unmix 估计统一 alpha(半透明); 槽位内部对 V2 观测底 unmix
用法: python dungeon_detail_organize_20261129.py [all|elements|bg|panel|atlas]
"""
import os, sys, json, glob
import cv2
import numpy as np

ROOT = r"E:/workspace/gxdl"
BATCH = rf"{ROOT}/ResourceCache/dungeon-detail-20261129"
RAW = rf"{BATCH}/raw/concept-720x1280-v2.png"
PROC = rf"{BATCH}/processed"
EVID = rf"{BATCH}/evidence"
os.makedirs(PROC, exist_ok=True)
os.makedirs(EVID, exist_ok=True)

IMG = cv2.imread(RAW, cv2.IMREAD_COLOR).astype(np.float32)
H, W = IMG.shape[:2]
assert (W, H) == (941, 1672), f"unexpected size {W}x{H}"

# ---------- 基础工具 ----------

def inpaint_u8(img_u8, mask, r=4):
    return cv2.inpaint(img_u8, mask, r, cv2.INPAINT_TELEA)

def to_u8(x):
    return np.clip(x, 0, 255).astype(np.uint8)

def largest_component(mask):
    n, lab, stats, _ = cv2.connectedComponentsWithStats(mask, 8)
    if n <= 2:
        return mask
    best = 1 + np.argmax(stats[1:, cv2.CC_STAT_AREA])
    return (lab == best).astype(np.uint8)

def fill_holes(mask):
    m = mask.copy()
    h, w = m.shape
    pad = np.zeros((h + 2, w + 2), np.uint8)
    inv = (1 - m).astype(np.uint8)
    cv2.floodFill(inv, pad, (0, 0), 0)
    return ((m | inv) > 0).astype(np.uint8)

def plane_fit_bg(crop, box_in_crop, ring=10, v_max=None):
    """用 box 外圈 ring 像素做逐通道线性平面拟合, 估计 box 内背景(平滑渐变背景用)。
    v_max: 只采样亮度低于该值的环带像素(排除光晕干扰)。"""
    ch, cw = crop.shape[:2]
    x1, y1, x2, y2 = box_in_crop
    mask = np.zeros((ch, cw), bool)
    mask[max(0, y1 - ring):min(ch, y2 + ring), max(0, x1 - ring):min(cw, x2 + ring)] = True
    mask[max(0, y1):y2, max(0, x1):x2] = False
    ys, xs = np.where(mask)
    if v_max is not None:
        L = cv2.cvtColor(to_u8(crop), cv2.COLOR_BGR2GRAY).astype(np.float32)
        keep = L[ys, xs] < v_max
        ys, xs = ys[keep], xs[keep]
        if len(ys) < 50:
            ys, xs = np.where(mask)
    A = np.stack([xs, ys, np.ones_like(xs)], axis=1).astype(np.float64)
    bg = np.zeros_like(crop)
    for c in range(3):
        coef, *_ = np.linalg.lstsq(A, crop[ys, xs, c].astype(np.float64), rcond=None)
        yy, xx = np.mgrid[0:ch, 0:cw]
        bg[..., c] = (coef[0] * xx + coef[1] * yy + coef[2]).astype(np.float32)
    return bg

def solid_matte(comp, feather=1.4):
    """内部实心 alpha=1, 仅边缘 feather 软化。"""
    a = cv2.GaussianBlur(comp.astype(np.float32), (0, 0), feather)
    a = np.where(comp > 0, np.maximum(a, comp.astype(np.float32)), a)
    return np.clip(a, 0, 1)

def sky_wisp_filter(comp, crop, core_er=9, cloud_s=85):
    """去掉与主体相连的天空残絮: 淡蓝云(H>85,V>228)与纯白絮(V>235,S<45), 且不在实心核心内。"""
    hsv = cv2.cvtColor(to_u8(crop), cv2.COLOR_BGR2HSV).astype(np.float32)
    Hh, S, V = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    cloud = ((Hh > 85) & (S < cloud_s) & (V > 228)) | ((S < 45) & (V > 235))
    core = cv2.erode(comp, np.ones((core_er, core_er), np.uint8))
    remove = cloud & (core == 0)
    out = comp * (1 - remove.astype(np.uint8))
    out = cv2.morphologyEx(out, cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))
    return largest_component(out)

def seg_with_bg(crop, box_in_crop, min_th=None, max_th=None, erode=0, feather=1.4,
                bg_mode="telea", solid=True, sky_filter=False, close_k=5, v_max=None):
    """crop: float BGR; box_in_crop=(x1,y1,x2,y2)。
    bg_mode: telea=Telea 填充 | plane=外圈平面拟合。solid=True 内部 alpha 实心化。"""
    ch, cw = crop.shape[:2]
    box_m = np.zeros((ch, cw), np.uint8)
    x1, y1, x2, y2 = box_in_crop
    box_m[y1:y2, x1:x2] = 255
    if bg_mode == "plane":
        bg = plane_fit_bg(crop, box_in_crop, v_max=v_max)
    else:
        bg = inpaint_u8(to_u8(crop), box_m, 6).astype(np.float32)
    d = np.linalg.norm(crop - bg, axis=2)
    sel = d[box_m > 0]
    t, _ = cv2.threshold(np.clip(sel, 0, 255).astype(np.uint8), 0, 255,
                         cv2.THRESH_BINARY + cv2.THRESH_OTSU)
    t = float(t)
    if min_th is None: min_th = max(8.0, t * 0.55)
    if max_th is None: max_th = max(20.0, t * 1.05)
    a = np.clip((d - min_th) / max(1.0, max_th - min_th), 0, 1) * (box_m > 0)
    a_u8 = to_u8(a * 255)
    a_u8 = cv2.morphologyEx(a_u8, cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))
    if close_k > 1:
        a_u8 = cv2.morphologyEx(a_u8, cv2.MORPH_CLOSE, np.ones((close_k, close_k), np.uint8))
    comp = largest_component((a_u8 > 40).astype(np.uint8))
    comp = fill_holes(comp)
    if sky_filter:
        comp = sky_wisp_filter(comp, crop)
    if erode:
        k = erode * 2 + 1
        comp = cv2.erode(comp, np.ones((k, k), np.uint8))
        comp = fill_holes(largest_component((comp > 0).astype(np.uint8)))
    if solid:
        a = solid_matte(comp, feather)
    else:
        a = a * comp
        if feather:
            a = cv2.GaussianBlur(a, (0, 0), feather)
    return a, bg

def seg_by_color(crop, box_in_crop, erode=0, feather=1.4):
    """金/亮奶油色掩膜分割(按钮用, 不依赖背景估计)。"""
    ch, cw = crop.shape[:2]
    x1, y1, x2, y2 = box_in_crop
    hsv = cv2.cvtColor(to_u8(crop), cv2.COLOR_BGR2HSV).astype(np.float32)
    Hh, S, V = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    gold = (Hh < 38) & (S > 55) & (V > 120)
    cream = (V > 185) & (S > 25) & (S < 130)
    m = ((gold | cream).astype(np.uint8)) * 255
    box_m = np.zeros((ch, cw), np.uint8)
    box_m[y1:y2, x1:x2] = 255
    m = m * (box_m > 0)
    m = cv2.morphologyEx(m, cv2.MORPH_CLOSE, np.ones((9, 9), np.uint8))
    comp = largest_component((m > 40).astype(np.uint8))
    comp = fill_holes(comp)
    if erode:
        k = erode * 2 + 1
        comp = cv2.erode(comp, np.ones((k, k), np.uint8))
    return solid_matte(comp, feather)

def seg_gold_line(crop, box_in_crop, feather=1.2, s_th=45, v_th=110, close=5, erode=0):
    """纯金色细线/饰件分割(饰带、菱形、金框钮)。"""
    ch, cw = crop.shape[:2]
    x1, y1, x2, y2 = box_in_crop
    hsv = cv2.cvtColor(to_u8(crop), cv2.COLOR_BGR2HSV).astype(np.float32)
    Hh, S, V = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    gold = (Hh < 42) & (S > s_th) & (V > v_th)
    m = ((gold).astype(np.uint8)) * 255
    box_m = np.zeros((ch, cw), np.uint8)
    box_m[y1:y2, x1:x2] = 255
    m = m * (box_m > 0)
    m = cv2.morphologyEx(m, cv2.MORPH_CLOSE, np.ones((close, close), np.uint8))
    comp = largest_component((m > 40).astype(np.uint8))
    comp = fill_holes(comp)
    if erode:
        k = erode * 2 + 1
        comp = cv2.erode(comp, np.ones((k, k), np.uint8))
    return solid_matte(comp, feather)

def decontam(C, alpha, B):
    """软边带反解去色边: E=(C-(1-a)B)/a"""
    a = np.clip(alpha, 0, 1)[..., None]
    band = ((alpha > 0.03) & (alpha < 0.985))[..., None]
    a_safe = np.maximum(a, 0.35)
    E = (C - (1 - a_safe) * B) / a_safe
    return np.clip(np.where(band, E, C), 0, 255)

def rgba_pack(rgb, alpha):
    chans = [np.clip(c, 0, 255).astype(np.uint8) for c in cv2.split(rgb)]
    chans.append(np.clip(alpha * 255, 0, 255).astype(np.uint8))
    return cv2.merge(chans)

def trim_rgba(rgba, thr=8):
    a = rgba[..., 3]
    ys, xs = np.where(a > thr)
    y1, y2, x1, x2 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    return rgba[y1:y2, x1:x2].copy(), (int(x1), int(y1))

MANIFEST = []
OFFSETS = {}

def save_el(name, rgba, note, off=None):
    path = rf"{PROC}/{name}.png"
    cv2.imwrite(path, rgba)
    h, w = rgba.shape[:2]
    nz = (rgba[..., 3] > 0).mean() * 100
    low = ((rgba[..., 3] > 0) & (rgba[..., 3] < 16)).mean() * 100
    print(f"  {name}: {w}x{h} nz={nz:.1f}% lowA={low:.2f}%  {note}")
    MANIFEST.append({"name": name, "file": f"processed/{name}.png",
                     "w": w, "h": h, "note": note})
    if off is not None:
        OFFSETS[name] = [int(off[0]), int(off[1])]
    return rgba

def checker_bg(h, w, s=16):
    yy, xx = np.mgrid[0:h, 0:w]
    c = (((yy // s) + (xx // s)) % 2) * 40 + 110
    return cv2.merge([c, c, c]).astype(np.float32)

def qc_sheet(rgba, name, scale=None):
    h, w = rgba.shape[:2]
    if scale is None:
        scale = 1.0 if max(h, w) <= 560 else 560.0 / max(h, w)
    a = rgba[..., 3:4].astype(np.float32) / 255.0
    comp = checker_bg(h, w) * (1 - a) + rgba[..., :3].astype(np.float32) * a
    out = to_u8(comp)
    if abs(scale - 1) > 1e-3:
        interp = cv2.INTER_AREA if scale < 1 else cv2.INTER_NEAREST
        out = cv2.resize(out, None, fx=scale, fy=scale, interpolation=interp)
    cv2.imwrite(rf"{EVID}/qc-{name}.png", out)

def seg_tab(crop, box_in_crop, feather=1.4):
    """页签剪影: 暗青面部(V<175)最大组件 -> 凸包填充(+3px 容纳金边) -> 并原组件。
    云絮为凹凸附着, 被凸包排除。"""
    ch, cw = crop.shape[:2]
    x1, y1, x2, y2 = box_in_crop
    hsv = cv2.cvtColor(to_u8(crop), cv2.COLOR_BGR2HSV).astype(np.float32)
    Hh, S, V = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    box_m = np.zeros((ch, cw), np.uint8)
    box_m[y1:y2, x1:x2] = 255
    face = ((V < 175) & (S > 15)).astype(np.uint8) * (box_m > 0)
    face = cv2.morphologyEx(face, cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))
    comp = largest_component(face)
    comp = fill_holes(comp)
    ys, xs = np.where(comp > 0)
    hull = cv2.convexHull(np.stack([xs, ys], axis=1).astype(np.int32))
    hullm = np.zeros((ch, cw), np.uint8)
    cv2.fillPoly(hullm, [hull], 255)
    hullm = cv2.dilate(hullm, np.ones((7, 7), np.uint8))
    final = ((hullm > 0) | (comp > 0)).astype(np.uint8)
    final = largest_component(final)
    return solid_matte(final, feather)

def grab(img, name, box, erode=0, feather=1.4, min_th=None, max_th=None, note="",
         bg_mode="telea", sky_filter=False, seg="bg", close_k=5,
         s_th=45, v_line=110, g_close=5, v_max=None):
    """从 img 的 box 抠元素。seg: bg=背景距离分割 | color=金/奶油色掩膜 | gold=纯金线。"""
    x1, y1, x2, y2 = box
    pad = 16
    X1, Y1 = max(0, x1 - pad), max(0, y1 - pad)
    X2, Y2 = min(W, x2 + pad), min(H, y2 + pad)
    crop = img[Y1:Y2, X1:X2]
    bic = (x1 - X1, y1 - Y1, x2 - X1, y2 - Y1)
    if seg == "color":
        a = seg_by_color(crop, bic, erode=erode, feather=feather)
        bg = plane_fit_bg(crop, bic, v_max=v_max)
    elif seg == "gold":
        a = seg_gold_line(crop, bic, feather=feather, s_th=s_th, v_th=v_line, close=g_close, erode=erode)
        bg = plane_fit_bg(crop, bic, v_max=v_max)
    elif seg == "tab":
        a = seg_tab(crop, bic, feather=feather)
        bg = plane_fit_bg(crop, bic, v_max=210)
    else:
        a, bg = seg_with_bg(crop, bic, min_th=min_th, max_th=max_th, erode=erode,
                            feather=feather, bg_mode=bg_mode, sky_filter=sky_filter,
                            close_k=close_k, v_max=v_max)
    rgb = decontam(crop, a, bg)
    rgba = rgba_pack(rgb, a)
    rgba, off = trim_rgba(rgba)
    save_el(name, rgba, f"abs_off=({off[0]},{off[1]}) {note}", off=(X1 + off[0], Y1 + off[1]))
    qc_sheet(rgba, name)
    return rgba

# ---------- 去字 ----------

def build_text_mask(img, box, inset, mode, keep_boxes=(), dil=5):
    x1, y1, x2, y2 = box
    ix1, iy1, ix2, iy2 = x1 + inset, y1 + inset, x2 - inset, y2 - inset
    roi = img[iy1:iy2, ix1:ix2]
    L = cv2.cvtColor(to_u8(roi), cv2.COLOR_BGR2GRAY).astype(np.float32)
    hsv = cv2.cvtColor(to_u8(roi), cv2.COLOR_BGR2HSV).astype(np.float32)
    Hh, S = hsv[..., 0], hsv[..., 1]
    if mode == "bright":
        m = (L > 168) & (S < 120)
    elif mode == "gold":
        m = (L > 125) | ((Hh < 45) & (S > 35))
    elif mode == "dark":
        m = L < 172
    m_u8 = cv2.dilate((m.astype(np.uint8)) * 255, np.ones((dil, dil), np.uint8))
    full = np.zeros((H, W), np.uint8)
    full[iy1:iy2, ix1:ix2] = m_u8
    for kx1, ky1, kx2, ky2 in keep_boxes:
        full[max(0, ky1):ky2, max(0, kx1):kx2] = 0
    return full

def rect_mask(box, dil=3):
    x1, y1, x2, y2 = box
    m = np.zeros((H, W), np.uint8)
    m[y1:y2, x1:x2] = 255
    return cv2.dilate(m, np.ones((dil, dil), np.uint8))

def mirror_tile(tile, need_h, need_w):
    """镜像平铺 tile 到 (need_h, need_w)。"""
    th, tw = tile.shape[:2]
    rows = []
    y, flip = 0, False
    while len(rows) * 0 + sum(r.shape[0] for r in rows) < need_h:
        rows.append(cv2.flip(tile, 0) if flip else tile)
        flip = not flip
    big = np.vstack(rows)[:need_h]
    cols = []
    x, flip = 0, False
    while sum(c.shape[1] for c in cols) < need_w:
        cols.append(cv2.flip(big, 1) if flip else big)
        flip = not flip
    return np.hstack(cols)[:, :need_w]

def clone_fill(img, mask, hf_rect, clip=18):
    """大字移除: 逐行锚点插值基底 + hf_rect 干净区 2D 高频镜像平铺。"""
    u8 = to_u8(img)
    base = u8.astype(np.float32).copy()
    h, w = mask.shape
    strong = (mask > 0)
    for y in range(h):
        row = strong[y]
        if not row.any():
            continue
        xs = np.where(row)[0]
        splits = np.where(np.diff(xs) > 1)[0] + 1
        for run in np.split(xs, splits):
            ra, rb = run[0], run[-1]
            lpx = base[y, max(0, ra - 5):ra]
            l_anchor = lpx.mean(axis=0) if len(lpx) else base[y, ra]
            rpx = base[y, rb + 1:min(w, rb + 6)]
            r_anchor = rpx.mean(axis=0) if len(rpx) else base[y, rb]
            n = rb - ra + 1
            t = np.linspace(0, 1, n)[:, None]
            base[y, ra:rb + 1] = (1 - t) * l_anchor[None, :] + t * r_anchor[None, :]
    ys, xs = np.where(strong)
    y0, y1v, x0, x1v = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    hx1, hy1, hx2, hy2 = hf_rect
    hf_src = u8[hy1:hy2, hx1:hx2].astype(np.float32) - \
        cv2.GaussianBlur(u8[hy1:hy2, hx1:hx2], (0, 0), 9).astype(np.float32)
    hf_tile = mirror_tile(hf_src, y1v - y0, x1v - x0)
    hf_tile = np.clip(hf_tile, -clip, clip)
    region = base[y0:y1v, x0:x1v]
    mreg = strong[y0:y1v, x0:x1v][..., None].astype(np.float32)
    base[y0:y1v, x0:x1v] = region * (1 - mreg) + (region + hf_tile) * mreg
    mf = cv2.GaussianBlur(mask.astype(np.float32) / 255.0, (0, 0), 2)[..., None]
    out = img * (1 - mf) + base * mf
    return np.clip(out, 0, 255)

SLOT_CIRCLES = [(208, 1349, 78), (385, 1349, 78), (562, 1349, 78), (738, 1349, 78)]

def slot_keep_boxes(margin=10):
    return [(cx - r, cy - r, cx + r, cy + r) for cx, cy, r in SLOT_CIRCLES]

def do_text_removal():
    img = IMG.copy()
    # 1 题匾金字: 字区 ROI(326,16,624,100), clone_fill, 纹理取字上方净带
    m = build_text_mask(IMG, (326, 16, 624, 100), 0, "gold", dil=7)
    img = clone_fill(img, m, hf_rect=(330, 22, 618, 36), clip=6)
    # 2 页签白字 (返回页签保留 < 角标)
    m = build_text_mask(IMG, (10, 15, 246, 90), 8, "bright", keep_boxes=[(10, 15, 58, 90)])
    img = inpaint_u8(to_u8(img), m, 4).astype(np.float32)
    m = build_text_mask(IMG, (712, 15, 930, 90), 8, "bright")
    img = inpaint_u8(to_u8(img), m, 4).astype(np.float32)
    # 2.5 页签框内亮云修补: 混色云雾无法阈值分离, 直接 Telea 桥接
    mh = np.zeros((H, W), np.uint8)
    for bx1, by1, bx2, by2 in [(8, 15, 250, 95), (700, 15, 940, 95)]:
        roi = to_u8(img[by1:by2, bx1:bx2])
        rh = cv2.cvtColor(roi, cv2.COLOR_BGR2HSV).astype(np.float32)
        cloud = (rh[..., 0] > 85) & (rh[..., 1] < 135) & (rh[..., 2] > 198)
        cm = cv2.dilate((cloud.astype(np.uint8)) * 255, np.ones((7, 7), np.uint8))
        mh[by1:by2, bx1:bx2] = cm
    mh[25:85, 14:58] = 0  # 保护 < 角标
    img = inpaint_u8(to_u8(img), mh, 6).astype(np.float32)
    # 3 题签横带白字
    m = build_text_mask(IMG, (270, 1156, 672, 1224), 8, "bright")
    img = inpaint_u8(to_u8(img), m, 4).astype(np.float32)
    kb = slot_keep_boxes()
    # 4 首通奖励金字 (面板 face)
    m = build_text_mask(IMG, (48, 1236, 258, 1282), 2, "gold", keep_boxes=kb)
    img = inpaint_u8(to_u8(img), m, 5).astype(np.float32)
    # 5 条件行白字 + 菱形饰 (面板 face 清理)
    m = build_text_mask(IMG, (58, 1426, 470, 1474), 2, "bright", keep_boxes=kb)
    img = inpaint_u8(to_u8(img), m, 5).astype(np.float32)
    md = np.zeros((H, W), np.uint8); md[1428:1474, 58:112] = 255
    img = inpaint_u8(to_u8(img), md, 5).astype(np.float32)
    # 6 挑战大字 (深字亮面) 纯字区 ROI, 纹理取字右侧净面
    m = build_text_mask(IMG, (262, 1508, 396, 1578), 0, "dark", dil=7)
    img = clone_fill(img, m, hf_rect=(402, 1508, 532, 1576))
    # 7 速通字 (亮字青面) 纯字区 ROI, 避开金框, 纹理取字左侧净面(低限幅)
    m = build_text_mask(IMG, (688, 1510, 798, 1580), 0, "bright", dil=7)
    img = clone_fill(img, m, hf_rect=(618, 1512, 681, 1578), clip=4)
    cv2.imwrite(rf"{EVID}/stage-notext.png", to_u8(img))
    print("text removal done")
    return img

# ---------- 元素 ----------

PLATES = [
    ("plate-1-locked",   (188, 190, 362, 372), 0),
    ("plate-2-cleared",  (176, 373, 362, 548), 0),
    ("plate-3-locked",   (188, 556, 362, 742), 0),
    ("plate-4-cleared",  (176, 738, 362, 922), 0),
    ("plate-5-locked",   (188, 924, 362, 1106), 0),
    ("plate-6-locked",   (566, 258, 722, 448), 0),
    ("plate-8-cleared",  (566, 614, 722, 806), 0),
    ("plate-9-locked",   (566, 790, 722, 974), 0),
    ("plate-10-cleared", (566, 962, 722, 1152), 0),
]

def do_elements(W_img):
    print("top bar:")
    grab(W_img, "plaque-title", (238, 3, 708, 112), bg_mode="plane", sky_filter=True,
         note="题匾 无字")
    # 页签: 凸包剪影法 (暗青面部种子, 云絮凹凸被凸包排除)
    grab(W_img, "tab-back", (12, 22, 242, 82), seg="tab",
         note="返回页签 无字 保留<角标")
    grab(W_img, "tab-record", (710, 22, 932, 82), seg="tab",
         note="收益记录页签 无字")
    print("plates:")
    for name, box, ero in PLATES:
        grab(W_img, name, box, erode=ero, sky_filter=True, note="铭牌")
    # 当前牌: 光晕环境, 单独调参 (低阈值+大闭合愈边, erode 去光晕溢边)
    grab(W_img, "plate-7-current", (588, 438, 716, 620), erode=2, min_th=18, max_th=60,
         close_k=15, sky_filter=True, note="铭牌-可挑战(去光晕)")
    print("panel attach pieces:")
    grab(W_img, "deco-band-l", (146, 1177, 300, 1211), seg="gold", note="金饰线左")
    grab(W_img, "deco-band-r", (640, 1177, 800, 1211), seg="gold", note="金饰线右")
    # 菱形饰从原图切 (W_img 中已被补掉)
    grab(IMG, "deco-diamond", (58, 1426, 112, 1476), seg="gold", note="条件行菱形饰")
    grab(W_img, "btn-challenge", (80, 1492, 566, 1598), seg="color", erode=4, v_max=150,
         note="挑战主钮 无字")
    grab(W_img, "btn-speedup", (590, 1492, 834, 1588), seg="gold", s_th=30, v_line=150,
         g_close=25, erode=2, note="速通副钮 无字")
    for i, (cx, cy, r) in enumerate(SLOT_CIRCLES):
        grab(W_img, f"slot-reward-{i+1}", (cx - r - 6, cy - r - 6, cx + r + 6, cy + r + 6),
             feather=1.6, note="奖励圆槽")

# ---------- 干净底图 ----------

def do_bg(W_img):
    """干净整页底图: 全部 UI 区域 1/8 尺度结构补绘 + 干净带高频云纹平铺 + 雾化渐变。"""
    img = W_img.copy()
    m = np.zeros((H, W), np.uint8)
    m[3:118, 4:938] = 255          # 顶栏
    m[178:1160, 172:366] = 255     # 左列带(含✓徽外扩)
    m[246:1160, 516:784] = 255     # 右列带(含当前牌光晕外扩)
    m[1143:H, 4:938] = 255         # 面板直到图底
    ss = 8
    small = cv2.resize(to_u8(img), (W // ss, H // ss), interpolation=cv2.INTER_AREA)
    ms = cv2.resize(m, (W // ss, H // ss), interpolation=cv2.INTER_NEAREST)
    ms[ms > 0] = 255
    small_fill = inpaint_u8(small, ms, 8)
    base = cv2.resize(small_fill, (W, H), interpolation=cv2.INTER_CUBIC).astype(np.float32)
    base = cv2.GaussianBlur(base, (0, 0), 7)
    # 高频云纹: 中缝净带(370-512, 250-1140) 镜像平铺 + 顶部净带(126-176) 补上部
    donor = to_u8(img)[250:1140, 372:512].astype(np.float32)
    hf_d = donor - cv2.GaussianBlur(to_u8(donor), (0, 0), 9).astype(np.float32)
    hf_main = mirror_tile(hf_d, H, W)
    topband = to_u8(img)[126:176, 4:938].astype(np.float32)
    hf_t = topband - cv2.GaussianBlur(to_u8(topband), (0, 0), 9).astype(np.float32)
    hf_top = mirror_tile(hf_t, 260, W)
    hf = hf_main.copy()
    hf[:260] = hf_top
    hf = cv2.GaussianBlur(hf, (0, 0), 4)
    hf = np.clip(hf, -22, 22) * 0.75
    mf = cv2.GaussianBlur(m.astype(np.float32) / 255.0, (0, 0), 6)[..., None]
    ramp = np.linspace(0, 14, H, dtype=np.float32)[:, None, None]
    fill = np.clip(base + hf * 0.9 * mf + ramp * mf, 0, 255)
    out = img * (1 - mf) + fill * mf
    u8 = to_u8(out)
    # 全域轻微柔化融化接缝, 仅限补绘区
    sm = cv2.GaussianBlur(u8, (0, 0), 1.6)
    u8 = to_u8(u8 * (1 - mf) + sm * mf)
    cv2.imwrite(rf"{PROC}/bg-full.png", u8)
    print(f"  bg-full: {u8.shape[1]}x{u8.shape[0]}")
    qc = cv2.resize(u8, (W // 2, H // 2), interpolation=cv2.INTER_AREA)
    cv2.imwrite(rf"{EVID}/qc-bg-full.png", qc)
    return u8.astype(np.float32)

# ---------- 面板(半透明反解) ----------

def unmix_alpha(C, B, valid, lo=0.55, hi=0.93, step=0.01):
    best, besta = None, lo
    for a in np.arange(lo, hi + 1e-6, step):
        E = (C - (1 - a) * B) / a
        g = cv2.Laplacian(to_u8(E), cv2.CV_32F)
        e = float((g[valid] ** 2).mean())
        if best is None or e < best:
            best, besta = e, float(a)
    return besta

def do_panel(W_img, BG):
    # 面板副本: 补掉槽位/按钮/标签字与条件行痕迹, 面板件应为无内容底板
    Wp = W_img.copy()
    mh = np.zeros((H, W), np.uint8)
    for cx, cy, r in SLOT_CIRCLES:
        cv2.circle(mh, (cx, cy), r + 8, 255, -1)
    mh[1480:1650, 66:586] = 255    # 挑战钮区(含外晕)
    mh[1478:1610, 576:852] = 255   # 速通钮区(含外晕)
    mh[1236:1284, 46:262] = 255    # 首通奖励标签字区
    mh[1424:1476, 52:478] = 255    # 条件行字区
    u8p = inpaint_u8(to_u8(Wp), mh, 10)
    Wp = u8p.astype(np.float32)
    x1, y1, x2, y2 = 10, 1145, 932, 1668
    pad = 16
    X1, Y1 = max(0, x1 - pad), max(0, y1 - pad)
    X2, Y2 = min(W, x2 + pad), min(H, y2 + pad)
    C = Wp[Y1:Y2, X1:X2].astype(np.float32)
    Bb = BG[Y1:Y2, X1:X2].astype(np.float32)
    d = np.linalg.norm(C - Bb, axis=2)
    box_m = np.zeros(C.shape[:2], np.uint8)
    box_m[y1 - Y1:y2 - Y1, x1 - X1:x2 - X1] = 255
    sel = d[box_m > 0]
    t, _ = cv2.threshold(np.clip(sel, 0, 255).astype(np.uint8), 0, 255,
                         cv2.THRESH_BINARY + cv2.THRESH_OTSU)
    t = max(float(t), 18)
    alpha = np.clip((d - t * 0.5) / (t * 0.8), 0, 1) * (box_m > 0)
    a_u8 = to_u8(alpha * 255)
    a_u8 = cv2.morphologyEx(a_u8, cv2.MORPH_CLOSE, np.ones((7, 7), np.uint8))
    comp = largest_component((a_u8 > 60).astype(np.uint8))
    comp = fill_holes(comp)
    alpha = cv2.GaussianBlur(alpha * comp, (0, 0), 1.6)
    # 估计统一 alpha: 平滑区纹理能量最小
    L = cv2.cvtColor(to_u8(C), cv2.COLOR_BGR2GRAY).astype(np.float32)
    grad = np.abs(cv2.Laplacian(L, cv2.CV_32F))
    smooth = (grad < 6) & (alpha > 0.96)
    a_star = unmix_alpha(C, Bb, smooth, lo=0.55, hi=0.95)
    a_deliver = min(a_star, 0.90)   # 保留可感知半透明, 交付值钳制
    print(f"  panel alpha*={a_star:.2f} -> deliver {a_deliver:.2f}")
    E = np.clip((C - (1 - a_deliver) * Bb) / a_deliver, 0, 255)
    band = ((alpha > 0.03) & (alpha < 0.985))[..., None]
    a_safe = np.maximum(alpha[..., None], 0.35)
    Eedge = np.clip((C - (1 - a_safe) * Bb) / a_safe, 0, 255)
    rgb_out = np.where(band, Eedge, E)
    alpha_out = np.where(alpha > 0.985, a_deliver, alpha)
    hsv = cv2.cvtColor(to_u8(C), cv2.COLOR_BGR2HSV).astype(np.float32)
    gold = (hsv[..., 0] < 40) & (hsv[..., 1] > 70) & (hsv[..., 2] > 120)
    gold = cv2.dilate(gold.astype(np.uint8), np.ones((3, 3), np.uint8)).astype(bool)
    alpha_out = np.where(gold, 1.0, alpha_out)
    rgba = rgba_pack(rgb_out, alpha_out)
    rgba, off = trim_rgba(rgba)
    save_el("panel-detail", rgba, f"off=({off[0]},{off[1]}) alpha*={a_star:.2f} 交付={a_deliver:.2f} 半透明青玉面板",
            off=(X1 + off[0], Y1 + off[1]))
    qc_sheet(rgba, "panel-detail")
    return rgba

def do_slots(W_img):
    for i, (cx, cy, r) in enumerate(SLOT_CIRCLES):
        box = (cx - r - 6, cy - r - 6, cx + r + 6, cy + r + 6)
        pad = 16
        X1, Y1 = max(0, box[0] - pad), max(0, box[1] - pad)
        X2, Y2 = min(W, box[2] + pad), min(H, box[3] + pad)
        crop = W_img[Y1:Y2, X1:X2].astype(np.float32)
        bic = (box[0] - X1, box[1] - Y1, box[2] - X1, box[3] - Y1)
        a, bg = seg_with_bg(crop, bic, feather=1.6)
        disc = (a > 0.55).astype(np.uint8)
        disc = fill_holes(largest_component(disc))
        hsv = cv2.cvtColor(to_u8(crop), cv2.COLOR_BGR2HSV).astype(np.float32)
        gold = (hsv[..., 0] < 40) & (hsv[..., 1] > 55) & (hsv[..., 2] > 125) & (disc > 0)
        ring = cv2.dilate(gold.astype(np.uint8), np.ones((5, 5), np.uint8)) * (disc > 0)
        interior = (disc > 0) & (ring == 0)
        Bobs = crop  # 观测底 = V2 原像素(运行时垫在面板上, 与面板观测一致)
        sm = np.zeros(crop.shape[:2], bool); sm[interior] = True
        a_s = unmix_alpha(crop, Bobs, sm, lo=0.25, hi=0.9)
        Eint = np.clip((crop - (1 - a_s) * Bobs) / a_s, 0, 255)
        rgb = np.where(interior[..., None], Eint, crop)
        alpha_out = np.where(interior, a_s, np.where(disc > 0, 1.0, a))
        rgba = rgba_pack(rgb, alpha_out)
        rgba, off = trim_rgba(rgba)
        save_el(f"slot-reward-{i+1}", rgba, f"内部alpha={a_s:.2f} 环不透明")
        qc_sheet(rgba, f"slot-reward-{i+1}")

def do_halo(W_img):
    s1 = W_img[616:648, 600:700].reshape(-1, 3)
    s2 = W_img[644:672, 556:744].reshape(-1, 3)
    c_in = np.median(s1, axis=0); c_out = np.median(s2, axis=0)
    w_, h_ = 252, 120
    yy, xx = np.mgrid[0:h_, 0:w_]
    nx = (xx - (w_ - 1) / 2) / ((w_ - 1) / 2)
    ny = (yy - (h_ - 1) / 2) / ((h_ - 1) / 2)
    r = np.sqrt(nx * nx * 0.82 + ny * ny)
    alpha = np.clip(1.0 - (r - 0.22) / 0.78, 0, 1) ** 1.6
    alpha = cv2.GaussianBlur(alpha, (0, 0), 3)
    t = alpha[..., None]
    rgb = c_out[None, None, :] * (1 - t) + c_in[None, None, :] * t
    hot = np.clip(1.0 - np.abs(r - 0.42) / 0.38, 0, 1) ** 2
    rgb = rgb + hot[..., None] * np.array([36, 30, 8])
    rgba = rgba_pack(rgb, alpha)
    rgba, off = trim_rgba(rgba)
    save_el("halo-selected", rgba, "程序化椭圆光晕 色采自当前牌底部")

def do_label(W_img):
    # 从已切好的收益记录页签件取直段, 作同族小标签牌 (题签横带含弧顶不适合直裁)
    tab = cv2.imread(rf"{PROC}/tab-record.png", cv2.IMREAD_UNCHANGED)
    th, tw = tab.shape[:2]
    y1, y2v = int(th * 0.16), int(th * 0.86)
    x1, x2v = int(tw * 0.14), int(tw * 0.78)
    lab = tab[y1:y2v, x1:x2v].copy()
    save_el("label-firstclear", lab, f"{lab.shape[1]}x{lab.shape[0]} 取自收益页签同族直段 无字")
    qc_sheet(lab, "label-firstclear")

# ---------- 图集 ----------

def do_atlas():
    pieces = []
    for p in sorted(glob.glob(rf"{PROC}/*.png")):
        n = os.path.basename(p)[:-4]
        if n in ("atlas-elements", "bg-full", "panel-detail"):
            continue
        im = cv2.imread(p, cv2.IMREAD_UNCHANGED)
        if im.ndim == 3 and im.shape[2] == 4 and im.shape[0] <= 300:
            pieces.append((n, im))
    pieces.sort(key=lambda t: (-t[1].shape[0], -t[1].shape[1]))
    pad = 6
    cols = 4
    rows = (len(pieces) + cols - 1) // cols
    colw = [0] * cols
    rowh = [0] * rows
    for i, (n, im) in enumerate(pieces):
        c, r = i % cols, i // cols
        colw[c] = max(colw[c], im.shape[1])
        rowh[r] = max(rowh[r], im.shape[0])
    AW = sum(colw) + pad * (cols + 1)
    AH = sum(rowh) + pad * (rows + 1)
    atlas = np.zeros((AH, AW, 4), np.uint8)
    rects = {}
    y = pad
    for r in range(rows):
        x = pad
        for c in range(cols):
            i = r * cols + c
            if i >= len(pieces):
                break
            n, im = pieces[i]
            atlas[y:y + im.shape[0], x:x + im.shape[1]] = im
            rects[n] = {"x": x, "y": y, "w": im.shape[1], "h": im.shape[0]}
            x += colw[c] + pad
        y += rowh[r] + pad
    cv2.imwrite(rf"{PROC}/atlas-elements.png", atlas)
    print(f"  atlas-elements: {AW}x{AH}  pieces={len(pieces)}")
    a = atlas.astype(np.float32)
    al = a[..., 3:4] / 255.0
    comp = checker_bg(AH, AW) * (1 - al) + a[..., :3] * al
    cv2.imwrite(rf"{EVID}/qc-atlas.png",
                to_u8(cv2.resize(comp, (int(AW * 0.75), int(AH * 0.75)), interpolation=cv2.INTER_AREA)))
    return rects

def main():
    stage = sys.argv[1] if len(sys.argv) > 1 else "all"
    np.save(rf"{EVID}/_stage_ok.npy", np.array([1]))
    if stage in ("all", "elements"):
        W_img = do_text_removal()
        do_elements(W_img)
        np.save(rf"{EVID}/work-notext.npy", W_img.astype(np.float16))
        with open(rf"{EVID}/offsets.json", "w", encoding="utf-8") as f:
            json.dump(OFFSETS, f, ensure_ascii=False, indent=1)
    if stage in ("all", "bg"):
        W_img = np.load(rf"{EVID}/work-notext.npy").astype(np.float32)
        BG = do_bg(W_img)
        np.save(rf"{EVID}/bg-fill.npy", BG.astype(np.float16))
    if stage in ("all", "panel"):
        W_img = np.load(rf"{EVID}/work-notext.npy").astype(np.float32)
        BG = np.load(rf"{EVID}/bg-fill.npy").astype(np.float32)
        do_panel(W_img, BG)
        do_slots(W_img)
        do_halo(W_img)
        do_label(W_img)
        try:
            with open(rf"{EVID}/offsets.json", encoding="utf-8") as f:
                old = json.load(f)
            old.update(OFFSETS)
            with open(rf"{EVID}/offsets.json", "w", encoding="utf-8") as f:
                json.dump(old, f, ensure_ascii=False, indent=1)
        except FileNotFoundError:
            pass
    if stage in ("all", "atlas"):
        rects = do_atlas()
        with open(rf"{EVID}/atlas-rects.json", "w", encoding="utf-8") as f:
            json.dump(rects, f, ensure_ascii=False, indent=1)
    print("MANIFEST:")
    print(json.dumps(MANIFEST, ensure_ascii=False, indent=1))

if __name__ == "__main__":
    main()
