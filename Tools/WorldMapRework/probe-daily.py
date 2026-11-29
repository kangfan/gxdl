# -*- coding: utf-8 -*-
# Look for timestamp/login-ish fields in the high save that change per login.
import json, io, glob
for p in glob.glob(r'C:/Users/admin/AppData/LocalLow/FunGame/*/gxdl-account-e7a9*.json'):
    d = json.load(io.open(p, encoding='utf-8'))
    for k, v in d.items():
        if isinstance(v, str) and ('20' in v and ':' in v or 'T' in v and len(v) < 40):
            print(p[-8:], k, '=', v)
        if k in ('lastRefresh', 'lastDaily', 'lastLogin', 'lastPlay', 'refreshedOn', 'day', 'lastFree'):
            print(p[-8:], k, '=', repr(v)[:60])
    # top-level scalar diff candidates
    print('keys sample:', sorted(d.keys())[:40])
