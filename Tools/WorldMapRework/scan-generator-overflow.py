# -*- coding: utf-8 -*-
"""扫描生成器中 x+w>725 或 y+h>1290 的越界坐标（720x1280 口径）。"""
import io
import re

files = ['LoginPrefabSource', 'SettlementPrefabSource', 'DifficultyPrefabSource', 'ForgePrefabSource',
         'GemsPrefabSource', 'TalentsPrefabSource', 'BattleHudPrefabSource', 'StoryOverlayPrefabSource']
pat = re.compile(r'(\d+(?:\.\d+)?)f?,\s*(\d+(?:\.\d+)?)f?,\s*(\d+(?:\.\d+)?)f?,\s*(\d+(?:\.\d+)?)f?')
for f in files:
    s = io.open('G:/demos/gxdl/Assets/Editor/%s.cs' % f, encoding='utf-8').read()
    hits = []
    for m in pat.finditer(s):
        x, y, w, h = (float(g) for g in m.groups())
        if x + w > 725 or y + h > 1290:
            line = s[:m.start()].count('\n') + 1
            hits.append((line, x, y, w, h))
    print(f, len(hits))
    for t in hits[:14]:
        print('   line', t)
