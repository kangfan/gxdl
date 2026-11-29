# -*- coding: utf-8 -*-
# Remove the stage-1 test residue receipt from the high account save (cur+bak).
import json, io, glob, hashlib, os

for p in glob.glob(r'C:/Users/admin/AppData/LocalLow/FunGame/*/gxdl-account-e7a9*'):
    data = json.load(io.open(p, encoding='utf-8'))
    before = len(data.get('rewardReceipts', []))
    data['rewardReceipts'] = [r for r in data.get('rewardReceipts', [])
                              if not (r.get('source') == 'main' and r.get('sourceId') == 1)]
    after = len(data['rewardReceipts'])
    with io.open(p, 'w', encoding='utf-8') as f:
        json.dump(data, f, ensure_ascii=False)
    h = hashlib.md5(open(p, 'rb').read()).hexdigest()
    print(p.split('\\')[-1][:40], 'receipts', before, '->', after, 'md5', h)
