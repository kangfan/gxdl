# -*- coding: utf-8 -*-
# Compare current high save vs its .bak (should differ if a one-way write happened after last Store).
import json, io, glob, hashlib

files = sorted(glob.glob(r'C:/Users/admin/AppData/LocalLow/FunGame/*/gxdl-account-e7a9*'))
cur = json.load(io.open(files[0], encoding='utf-8'))
bak = json.load(io.open(files[1], encoding='utf-8'))
for f in files:
    print(f[-4:], hashlib.md5(open(f, 'rb').read()).hexdigest())
def walk(a, b, path=''):
    if isinstance(a, dict) and isinstance(b, dict):
        for k in sorted(set(a) | set(b)):
            walk(a.get(k), b.get(k), path + '.' + str(k))
    elif isinstance(a, list) and isinstance(b, list):
        for i, (x, y) in enumerate(zip(a, b)):
            walk(x, y, path + '[%d]' % i)
    else:
        if a != b:
            print(path, repr(b)[:30], '->', repr(a)[:30])
walk(cur, bak)
print('diff-done')
