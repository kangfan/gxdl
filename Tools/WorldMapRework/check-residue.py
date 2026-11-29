# -*- coding: utf-8 -*-
import json, io, glob
for p in glob.glob(r'C:/Users/admin/AppData/LocalLow/FunGame/*/gxdl-account-e7a9*.json'):
    cur = json.load(io.open(p, encoding='utf-8'))
    rs = cur.get('rewardReceipts', [])
    print('receipts total', len(rs))
    print('stage1 receipts:', [r for r in rs if r.get('source') == 'main' and r.get('sourceId') == 1])
    main_ids = sorted(set(r.get('sourceId') for r in rs if r.get('source') == 'main'))
    print('main sourceIds tail:', main_ids[-8:])
    fc = cur.get('firstClears', [])
    print('stage', cur.get('stage'), 'firstClears[159]=', fc[159] if len(fc) > 159 else '?')
