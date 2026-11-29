# -*- coding: utf-8 -*-
# Verify batchc1 slices against placement.json sha256, then copy into Assets.
import json, io, hashlib, shutil, os

base = 'G:/demos/gxdl/ResourceCache/batchc1-20261126/art/atlas'
ui = 'G:/demos/gxdl/Assets/Resources/Game/Guxu/Expansion/UI'
p = json.load(io.open(base + '/placement.json', encoding='utf-8'))
ok = 0
for e in p['elements']:
    src = base + '/' + e['output']
    h = hashlib.sha256(open(src, 'rb').read()).hexdigest()
    good = h == e['sha256']
    ok += good
    print(e['key'], 'sha_ok=', good)
    if good:
        shutil.copy(src, ui + '/' + e['key'] + '.png')
print('verified', ok, '/', len(p['elements']), '- copied to Assets')
