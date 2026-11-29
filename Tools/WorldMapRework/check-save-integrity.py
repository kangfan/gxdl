# -*- coding: utf-8 -*-
"""存档保护核验：当前高级号持久存档 vs 12:05 基线备份。"""
import hashlib
import io
import json

cur = 'C:/Users/admin/AppData/LocalLow/FunGame/古墟大陆/gxdl-account-e7a96b7d6cf23db75cecfb716757742f7c14318572db623ca0af97f6f811cd14.json'
base = 'G:/demos/gxdl/Logs/qa/high-tour-save-backup.json'

def sha(p):
    h = hashlib.sha256()
    with open(p, 'rb') as f:
        for c in iter(lambda: f.read(1 << 20), b''):
            h.update(c)
    return h.hexdigest()

print('cur ', sha(cur))
print('base', sha(base))
a = json.load(io.open(cur, encoding='utf-8'))
b = json.load(io.open(base, encoding='utf-8'))
if isinstance(a, dict) and isinstance(b, dict):
    ka, kb = set(a), set(b)
    print('keys only cur', ka - kb, 'only base', kb - ka)
    diff = [k for k in ka & kb if a[k] != b[k]]
    print('diff keys', diff)
    for k in diff:
        print(' ', k, 'cur=', repr(a[k])[:120], ' base=', repr(b[k])[:120])
