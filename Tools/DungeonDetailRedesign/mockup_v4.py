# 秘境详情 v4 概念图（用户裁定方向：紧凑网格一屏全见）：真实切片合成 + 运行时状态标注
# 用法: "$LOCALAPPDATA/Python/bin/python.exe" Tools/DungeonDetailRedesign/mockup_v4.py
from PIL import Image, ImageDraw, ImageFont

ROOT = r"E:\workspace\gxdl"
UI = ROOT + r"\Assets\Resources\Game\Guxu\Expansion\UI"
OUT = ROOT + r"\ResourceCache\dungeon-detail-v4-20261129\raw"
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
LOCK_NUM = (208, 214, 212, 255)
CLEAR_NUM = (46, 88, 66, 255)
CUR_NUM = (52, 66, 76, 255)
TAG = (168, 62, 24, 255)
TAG_BG = (255, 250, 244, 235)

canvas = Image.new("RGBA", (W, H))
draw = ImageDraw.Draw(canvas)

# 背景
paste(canvas, scaled(load("dungeon-detail-bg-full.png"), W, H), 0, 0)

# ── 页头 0..170 ──────────────────────────────────────────
paste(canvas, scaled(load("dungeon-detail-plaque-title.png"), 440, 92), 140, 10)
draw.text((360, 56), "淬兵遗窟", font=font(38), fill=GOLD, anchor="mm")
paste(canvas, scaled(load("map-btn-back.png"), 164, 48), 16, 20)
draw.text((92, 44), "返回", font=font(21), fill=CREAM, anchor="mm")
paste(canvas, scaled(load("dungeon-tab-record.png"), 216, 48), 496, 112)
draw.text((598, 136), "收益记录", font=font(19), fill=CREAM, anchor="mm")
draw.text((45, 118), "今日剩余3次·失败不扣次数", font=font(23), fill=INK, anchor="lm")
draw.text((45, 152), "已通关难度可速通", font=font(19), fill=INK, anchor="lm")

# ── 2×5 紧凑网格 180..950（十牌一屏全见）──────────────────
states = ["c"] * 7 + ["cur"] + ["l"] * 2
plate_imgs = {
    "c": scaled(load("dungeon-detail-plate-2-cleared.png"), 105, 148),
    "cur": scaled(load("dungeon-detail-plate-7-current.png"), 105, 148),
    "l": scaled(load("dungeon-detail-plate-1-locked.png"), 105, 148),
}
PW, PH = 105, 148
for i, st in enumerate(states):
    col, row = i % 2, i // 2
    cx = 195 if col == 0 else 525
    cy = 252 + row * 164
    paste(canvas, plate_imgs[st], cx - PW / 2, cy - PH / 2)
    num_color = CUR_NUM if st == "cur" else (CLEAR_NUM if st == "c" else LOCK_NUM)
    draw.text((cx, cy - 34), str(i + 1), font=font(27), fill=num_color, anchor="mm")
    state_word = {"c": "已通关", "cur": "可挑战", "l": "未解锁"}[st]
    draw.text((cx, cy + 50), state_word, font=font(14), fill=num_color, anchor="mm")

# ── 底部动作窄条 980..1280（主界面底部导航同族横幅）────────
paste(canvas, scaled(load("dungeon-detail-panel-detail.png"), 700, 250), 10, 1010)
draw.text((48, 1044), "首次挑战·首通奖励", font=font(20), fill=CREAM, anchor="lm")
paste(canvas, scaled(load("dungeon-detail-slot-reward-1.png"), 84, 83), 56, 1068)
paste(canvas, scaled(load("dungeon-detail-slot-reward-2.png"), 84, 83), 158, 1068)
draw.text((98, 1168), "灵尘+290", font=font(15), fill=CREAM, anchor="mm")
draw.text((200, 1168), "玄铁+158", font=font(15), fill=CREAM, anchor="mm")
draw.text((290, 1110), "1波试炼·24回合上限", font=font(20), fill=CREAM, anchor="lm")
paste(canvas, scaled(load("dungeon-detail-btn-challenge.png"), 280, 68), 408, 1168)
draw.text((548, 1202), "挑战", font=font(28), fill=CHALLENGE_INK, anchor="mm")

canvas_clean = canvas.copy()

# ── 设计标注层 ───────────────────────────────────────────
def tag(x, y, text, anchor_y="mm"):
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
tag(600, 26, "秘境名匾（实时字）")
tag(598, 178, "页签（实时字）")
leader(566, 136, 588, 164)
tag(160, 196, "说明行（实时字·取自存档与规则）", anchor_y="mm")
tag(355, 396, "2×5紧凑网格：10层一屏全见·点牌直接挑战\n勾牌=已通关·金框=可挑战·锁链=未解锁·零滚动", anchor_y="mm")
leader(232, 408, 148, 420)
tag(150, 596, "数字/状态词实时·缩小适配牌面", anchor_y="mm")
leader(150, 600, 145, 636)
tag(360, 645, "点中即挑战：无预览大牌·无遮罩·无滚动边界", anchor_y="mm")
tag(140, 990, "底部动作窄条（主界面底部导航同族横幅）", anchor_y="mm")
leader(200, 998, 210, 1018)
tag(430, 1040, "奖励槽=真实奖励数·数值实时", anchor_y="mm")
leader(280, 1046, 210, 1072)
tag(560, 1140, "挑战=唯一主动作（实时字）", anchor_y="mm")
leader(560, 1150, 548, 1172)
tag(580, 1256, "一屏完成：选层/挑战", anchor_y="mm")

import os
os.makedirs(OUT, exist_ok=True)
canvas.convert("RGB").save(OUT + r"\concept-v4-annotated.png")
canvas_clean.convert("RGB").save(OUT + r"\concept-v4-clean.png")
print("OK", OUT)
