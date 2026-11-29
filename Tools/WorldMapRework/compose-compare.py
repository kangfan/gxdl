# -*- coding: utf-8 -*-
"""世界地图返工对照图：效果图(左) vs 720x1280 运行实拍(右)，整页与卡片区特写并排。
输出 Logs/qa/worldmap-shots/compare-*.png。"""
import io

from PIL import Image

SHOT = 'G:/demos/gxdl/Logs/qa/worldmap-shots/00-worldmap-shot-full-160.png'
EFFECT = 'G:/demos/gxdl/Art/寻虚/效果图.png'
OUT = 'G:/demos/gxdl/Logs/qa/worldmap-shots/'

effect = Image.open(EFFECT).convert('RGB')
shot = Image.open(SHOT).convert('RGB')
print('effect', effect.size, 'shot', shot.size)

# 统一高度 1280
eh = 1280
effect_r = effect.resize((round(effect.width * eh / effect.height), eh), Image.LANCZOS)

def side_by_side(left, right, pad=14, bg=(30, 30, 30)):
    h = max(left.height, right.height)
    canvas = Image.new('RGB', (left.width + right.width + pad * 3, h + pad * 2), bg)
    canvas.paste(left, (pad, pad))
    canvas.paste(right, (left.width + pad * 2, pad))
    return canvas

# 整页并排
side_by_side(effect_r, shot).save(OUT + 'compare-full.png')

# 运行特写坐标（720 宽实拍 = 720 设计像素 1:1；零缩放卡位 345×160 @ x10/x365, RowY 310..1006）
s = shot.width / 720.0
def crop_shot(x, y, w, h):
    return shot.crop((round(x * s), round(y * s), round((x + w) * s), round((y + h) * s)))

# 效果图对应区域按比例折算（效果图整页高 1998 → 游戏页 1334 等比）
es = effect_r.height / 1334.0
def crop_effect(x, y, w, h):
    return effect_r.crop((round(x * es), round(y * es), round((x + w) * es), round((y + h) * es)))

regions = [
    ('header', 20, 170, 480, 140),
    ('row1', 10, 305, 700, 175),
    ('row5', 10, 1000, 700, 175),
    ('tabs', 50, 1170, 650, 80),
]
for name, x, y, w, h in regions:
    side_by_side(crop_effect(x, y, w, h), crop_shot(x, y, w, h)).save(OUT + 'compare-' + name + '.png')
    print('compare-' + name + '.png')
