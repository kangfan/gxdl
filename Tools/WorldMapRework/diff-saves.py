# -*- coding: utf-8 -*-
# Diff current e7a9 save against the batchc-era baseline snapshot (high backup).
import json, io

cur = json.load(io.open(r'C:/Users/admin/AppData/LocalLow/FunGame/古墟大陆/gxdl-account-e7a96b7d6cf23db75cecfb716757742f7c14318572db623ca0af97f6f811cd14.json', encoding='utf-8'))
base = json.load(io.open(r'G:/demos/gxdl/ResourceCache/high-20261126-save-backup.json', encoding='utf-8'))

def walk(a, b, path=''):
    if isinstance(a, dict) and isinstance(b, dict):
        for k in sorted(set(a) | set(b)):
            walk(a.get(k), b.get(k), path + '.' + str(k))
    elif isinstance(a, list) and isinstance(b, list):
        if len(a) != len(b):
            print(path, 'len', len(b), '->', len(a))
        for i, (x, y) in enumerate(zip(a, b)):
            walk(x, y, path + '[%d]' % i)
    else:
        if a != b:
            print(path, repr(b)[:40], '->', repr(a)[:40])

walk(cur, base)
