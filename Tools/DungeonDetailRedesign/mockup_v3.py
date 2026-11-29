# 秘境详情 v3 重设计概念图：真实切片合成 + 运行时状态标注（设计师布局裁定）
# 用法: "$LOCALAPPDATA/Python/bin/python.exe" Tools/DungeonDetailRedesign/mockup_v3.py
from PIL import Image, ImageDraw, ImageFont

ROOT = r"E:\workspace\gxdl"
UI = ROOT + r"\Assets\Resources\Game\Guxu\Expansion\UI"
OUT = ROOT + r"\ResourceCache\dungeon-detail-v3-20261129\raw"
FONT = ROOT + r"\Assets\Resources\Original\GameFont.ttf"
W, H = 720, 1280

def load(name):
    return Image.open(UI + "\\" + name).convert("RGBA")

def scaled(img, w, h):
    return img.resize((int(w), int(h)), Image.LANCZOS)

def paste(base, img, x, y, alpha=1.0):
    if alpha < 1.0:
        img = img.copy()
        a = img.getchannel("A").point(lambda v: int(v * alpha))
        img.putalpha(a)
    base.alpha_composite(img, (int(x), int(y)))

def font(size):
    return ImageFont.truetype(FONT, size)

INK = (30, 48, 56, 255)
GOLD = (212, 175, 96, 255)
CREAM = (238, 236, 224, 255)
CHALLENGE_INK = (107, 66, 8, 255)
TAG = (168, 62, 24, 255)          # 标注色（设计标注，非游戏美术）
TAG_BG = (255, 250, 244, 235)

canvas = Image.new("RGBA", (W, H))
draw = ImageDraw.Draw(canvas)

# 背景
paste(canvas, scaled(load("dungeon-detail-bg-full.png"), W, H), 0, 0)

# ── 页头 0..180 ──────────────────────────────────────────
paste(canvas, scaled(load("dungeon-detail-plaque-title.png"), 440, 96), 140, 12)
draw.text((360, 60), "淬兵遗窟", font=font(40), fill=GOLD, anchor="mm")
paste(canvas, scaled(load("map-btn-back.png"), 170, 50), 16, 24)
draw.text((95, 49), "返回", font=font(22), fill=CREAM, anchor="mm")
paste(canvas, scaled(load("dungeon-tab-record.png"), 220, 50), 492, 118)
draw.text((602, 143), "收益记录", font=font(20), fill=CREAM, anchor="mm")
draw.text((45, 122), "今日剩余3次·失败不扣次数", font=font(24), fill=INK, anchor="lm")
draw.text((45, 156), "已通关难度可速通", font=font(20), fill=INK, anchor="lm")

# ── 中央大铭牌预览 180..810 ───────────────────────────────
paste(canvas, scaled(load("dungeon-detail-halo-selected.png"), 300, 128), 210, 452)
plate = scaled(load("dungeon-detail-plate-7-current.png"), 240, 336)
paste(canvas, plate, 240, 210)
draw.text((360, 300), "8", font=font(76), fill=(52, 66, 76, 255), anchor="mm")
draw.text((360, 424), "可挑战", font=font(30), fill=CHALLENGE_INK, anchor="mm")

# ── 微型路径选层条 815..905（10 层一屏全见）────────────────
states = ["c"] * 7 + ["cur"] + ["l"] * 2
plate_imgs = {
    "c": scaled(load("dungeon-detail-plate-2-cleared.png"), 64, 90),
    "cur": scaled(load("dungeon-detail-plate-7-current.png"), 64, 90),
    "l": scaled(load("dungeon-detail-plate-1-locked.png"), 64, 90),
}
halo_mini = scaled(load("dungeon-detail-halo-selected.png"), 90, 40)
for i, st in enumerate(states):
    cx = 58 + i * 67.3
    cy = 848 - 14 if i % 2 == 0 else 862
    tier = i + 1
    if st == "cur":
        paste(canvas, halo_mini, cx - 45, cy + 8)
    paste(canvas, plate_imgs[st], cx - 32, cy - 45)
    num_color = (52, 66, 76, 255) if st != "l" else (210, 216, 214, 255)
    draw.text((cx, cy - 16), str(tier), font=font(20), fill=num_color, anchor="mm")

# ── 底部动作板 915..1280 ─────────────────────────────────
paste(canvas, scaled(load("dungeon-detail-panel-detail.png"), 700, 365), 10, 913)
draw.text((60, 946), "首次挑战·首通奖励", font=font(22), fill=CREAM, anchor="lm")
slot = scaled(load("dungeon-detail-slot-reward-1.png"), 96, 95)
paste(canvas, slot, 80, 978)
paste(canvas, scaled(load("dungeon-detail-slot-reward-2.png"), 96, 95), 210, 978)
draw.text((128, 1092), "灵尘+290", font=font(16), fill=CREAM, anchor="mm")
draw.text((258, 1092), "玄铁+158", font=font(16), fill=CREAM, anchor="mm")
draw.text((340, 1035), "槽位数=真实奖励数", font=font(15), fill=(200, 214, 214, 255), anchor="lm")
draw.text((60, 1140), "1波试炼·24回合上限", font=font(21), fill=CREAM, anchor="lm")
paste(canvas, scaled(load("dungeon-detail-btn-challenge.png"), 300, 64), 210, 1176)
draw.text((360, 1208), "挑战", font=font(30), fill=CHALLENGE_INK, anchor="mm")

canvas_clean = canvas.copy()

# ── 设计标注层（非游戏美术，仅概念说明）────────────────────
def tag(x, y, text, anchor_y="mm", max_width=260):
    f = font(15)
    lines = text.split("\n")
    wmax = max(draw.textlength(t, font=f) for t in lines)
    hgt = len(lines) * 20 + 12
    bx = min(max(x - wmax / 2 - 8, 4), W - wmax - 20)
    by = y - hgt / 2 if anchor_y == "mm" else y
    draw.rounded_rectangle([bx, by, bx + wmax + 16, by + hgt], 8, fill=TAG_BG, outline=TAG, width=1)
    for k, t in enumerate(lines):
        draw.text((bx + 8 + wmax / 2, by + 10 + k * 20), t, font=f, fill=TAG, anchor="mm")

def leader(x1, y1, x2, y2):
    draw.line([x1, y1, x2, y2], fill=TAG, width=2)

tag(112, 8, "返回（实时字）")
tag(608, 40, "秘境名匾（实时字）")
tag(602, 182, "页签（实时字）")
leader(560, 143, 585, 170)
tag(150, 196, "说明行（实时字·取自存档与规则）", anchor_y="mm")
tag(150, 260, "中央大铭牌预览：选中层放大展示\n层数数字（实时）·状态词（实时）", anchor_y="mm")
leader(230, 262, 258, 300)
tag(150, 700, "选中光环垫底（独立切片）", anchor_y="mm")
leader(240, 700, 250, 560)
tag(360, 762, "微型路径选层条：10层一屏全见·点击切换中央预览\n勾牌=已通关·金框=可挑战·锁链=未解锁·零滚动", anchor_y="mm")
leader(360, 792, 360, 826)
tag(150, 906, "奖励标签（实时字）", anchor_y="mm")
leader(115, 924, 90, 972)
tag(430, 955, "奖励槽=真实奖励数\n数值实时（示例：灵尘/玄铁）", anchor_y="mm")
leader(300, 962, 262, 1000)
tag(150, 1168, "条件行（实时字）", anchor_y="mm")
leader(150, 1158, 120, 1144)
tag(480, 1142, "唯一主动作：挑战（实时字·未解锁显示解锁条件）", anchor_y="mm")
leader(430, 1152, 360, 1180)
tag(580, 1256, "一屏完成：选层/预览/挑战", anchor_y="mm")

import os
os.makedirs(OUT, exist_ok=True)
canvas.convert("RGB").save(OUT + r"\concept-v3-annotated.png")
canvas_clean.convert("RGB").save(OUT + r"\concept-v3-clean.png")
print("OK", OUT)
