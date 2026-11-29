import json, glob, re
print(open('ProjectSettings/ProjectSettings.asset', encoding='utf-8').read()[:0] or '')
for line in open('ProjectSettings/ProjectSettings.asset', encoding='utf-8', errors='replace'):
    if 'companyName' in line or 'productName' in line:
        print(line.strip())
p = glob.glob(r'C:\Users\admin\AppData\LocalLow\FunGame\*\gxdl-account-e7a96b7d6cf23db75cecfb716757742f7c14318572db623ca0af97f6f811cd14.json')
print(p)
if p:
    d = json.load(open(p[0], encoding='utf-8'))
    print('level', d.get('level'), 'stage', d.get('stage'), 'coins', d.get('coins'),
          'peaches', d.get('peaches'), 'towerFloor', d.get('towerFloor'),
          'forgeOre', d.get('forgeOre'), 'insight', d.get('insight'))
    print('forgeLevels', d.get('forgeLevels'))
    print('talents', d.get('talents'))
    print('dungeonClears', d.get('dungeonClears'), 'dungeonClaims', d.get('dungeonClaims'))
