# 数值分析：从 Game/OriginalConfig 与 Stages.json 产出成长/经济曲线表，供评估报告引用。
import json, io, sys
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')

cfg = json.load(open('Assets/Resources/Game/OriginalConfig.json', encoding='utf-8'))
stages = json.load(open('Assets/Resources/Game/Guxu/Stages.json', encoding='utf-8'))
srows = stages if isinstance(stages, list) else stages.get('stages', [])
out = []

def w(line=''):
    out.append(str(line))

realms = cfg.get('realms', [])
w('== 境界表（共 %d 阶）==' % len(realms))
w('id, 名称, 本阶突破需求, 每次修炼, 攻击, 生命, 防御, 速度')
prev_max = 0
for r in realms:
    dm = int(r['demonicMax']); need = dm - prev_max; prev_max = dm
    w(f"{r['id']}, {r['displayName']}, {need}, {r['demonicEachDream']}, {r['attackBase']}, {r['hpBase']}, {r['attackDef']}, {r['speedBase']}")
w()

w('== 关卡奖励抽样（每 10 关）==')
w('id, region, waves, 破封符奖励, 灵尘奖励, 敌方系数permille, maxRounds')
for s in srows[::10][:21]:
    w(f"{s['id']}, r{s['region']}, {s['waves']}, {s['sealReward']}, {s['dustReward']}, {s['enemyScalePermille']}, {s['maxRounds']}")
w()

w('== 怪物等级强度 ==')
for l in cfg.get('monsterLevels', []):
    w(f"Lv{l['id']}: 攻{l.get('attackBase')} 生{l.get('hpBase')} 防{l.get('defBase')} 速{l.get('speedBase')}")
w()

eq = cfg.get('equipment', [])
w('== 装备基线（前 12 条 / 共 %d）==' % len(eq))
for e in eq[:12]:
    w(json.dumps(e, ensure_ascii=False)[:220])
w()

trees = cfg.get('trees', [])
w('== 封灵树（%d 行，前 12）==' % len(trees))
for t in trees[:12]:
    w(json.dumps(t, ensure_ascii=False)[:220])
w()

w('== 数据源 ==')
w('Assets/Resources/Game/OriginalConfig.json, Assets/Resources/Game/Guxu/Stages.json')
open('Tools/qa/numeric-analysis.txt', 'w', encoding='utf-8').write('\n'.join(out))
print('rows written:', len(out))
