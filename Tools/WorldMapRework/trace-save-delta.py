# -*- coding: utf-8 -*-
"""追溯：.bak 与当前值差异——判断增量发生在哪一轮。"""
import io
import json
import os

folder = os.path.join(os.environ['USERPROFILE'], 'AppData', 'LocalLow', 'FunGame')
folders = os.listdir(folder)
save_dir = None
for f in folders:
    p = os.path.join(folder, f)
    if os.path.isdir(p) and any(x.startswith('gxdl-account-') for x in os.listdir(p)):
        save_dir = p
cur = os.path.join(save_dir, 'gxdl-account-e7a96b7d6cf23db75cecfb716757742f7c14318572db623ca0af97f6f811cd14.json')
bak = cur + '.bak'
base = 'G:/demos/gxdl/Logs/qa/high-tour-save-backup.json'

a = json.load(io.open(cur, encoding='utf-8'))
c = json.load(io.open(bak, encoding='utf-8'))
b = json.load(io.open(base, encoding='utf-8'))
keys = ['insight', 'peaches', 'breakthroughStones', 'talents', 'cuts', 'exp', 'coins', 'stage']
print('%-20s %10s %10s %10s' % ('key', 'cur', 'bak', 'baseline'))
for k in keys:
    va = a.get(k); vc = c.get(k); vb = b.get(k)
    print('%-20s %10s %10s %10s' % (k, str(va)[:40], str(vc)[:40], str(vb)[:40]))
