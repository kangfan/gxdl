# -*- coding: utf-8 -*-
import json, io, glob, os
base = json.load(io.open(r'G:/demos/gxdl/ResourceCache/high-20261126-save-backup.json', encoding='utf-8'))
for p in glob.glob(r'C:/Users/admin/AppData/LocalLow/FunGame/*/gxdl-account-*.json'):
    cur = json.load(io.open(p, encoding='utf-8'))
    keys = ['stage', 'curStage', 'chapter']
    diffs = []
    for k in keys:
        if base.get(k) != cur.get(k):
            diffs.append('%s: %s -> %s' % (k, base.get(k), cur.get(k)))
    same = base == cur
    print(os.path.basename(p), 'equal_backup=', same, diffs[:6])
