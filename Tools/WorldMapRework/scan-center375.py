# -*- coding: utf-8 -*-
"""扫描生成器中以 375 为中心（x+w/2 ≈ 375）的绝对定位元素（720 口径需左移 15）。"""
import io
import re

files = ['LoginPrefabSource', 'SettlementPrefabSource', 'ForgePrefabSource', 'StoryOverlayPrefabSource',
         'DifficultyPrefabSource', 'GemsPrefabSource']
pat = re.compile(r'(\d+(?:\.\d+)?)f,\s*(\d+(?:\.\d+)?)f,\s*(\d+(?:\.\d+)?)f,\s*(\d+(?:\.\d+)?)f')
for f in files:
    s = io.open('G:/demos/gxdl/Assets/Editor/%s.cs' % f, encoding='utf-8').read()
    hits = []
    for m in pat.finditer(s):
        x, y, w, h = (float(g) for g in m.groups())
        c = x + w / 2
        if 368 <= c <= 382 and w >= 200:
            line = s[:m.start()].count('\n') + 1
            hits.append((line, x, y, w, h))
    print(f, len(hits))
    for t in hits[:14]:
        print('   line', t)
