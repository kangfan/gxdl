import json, io, sys
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')
bk = json.load(open('ResourceCache/balance-backup-20261126/Stages.json', encoding='utf-8'))
cur = json.load(open('Assets/Resources/Game/Guxu/Stages.json', encoding='utf-8'))
def by_id(doc):
    rows = doc['stages'] if isinstance(doc, dict) else doc
    return {s['id']: s for s in rows}
b, c = by_id(bk), by_id(cur)
for i in (155, 160, 161):
    print(i, 'backup:', json.dumps(b[i].get('enemyStats')), b[i].get('enemyTraits', {}).get('shieldPercent'))
    print(i, 'current:', json.dumps(c[i].get('enemyStats')), c[i].get('enemyTraits', {}).get('shieldPercent'))
print('backup id160 sourceMonster:', b[160].get('sourceMonsterId'), b[160].get('sourceMonsterLevelId'), 'scale', b[160].get('enemyScalePermille'))
