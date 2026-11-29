# 数值调整实施（方案 Docs/数值调整方案-20261126.md）：
# P1-4 OriginalConfig realms id11-100 的 demonicEachDream 按 10 阶分段 T 表；
# P1-5 Stages.json 10 个章末 Boss（id=20c）按同章精英(id=20(c-1)+15)锚定：
#   attack=精英.attack，hp=精英.hp*1.6(取整到百位)，defense=round(*1.15)，speed=+15，shieldPercent=20。
# 幂等可重跑；写前备份原文件到 ResourceCache/balance-backup-20261126/。
import json, shutil, os, io, sys
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')

BK = 'ResourceCache/balance-backup-20261126'
os.makedirs(BK, exist_ok=True)

# ---- P1-4 ----
p1 = 'Assets/Resources/Game/OriginalConfig.json'
shutil.copy2(p1, os.path.join(BK, 'OriginalConfig.json'))
cfg = json.load(open(p1, encoding='utf-8'))
T = [10, 15, 25, 40, 60, 90, 140, 210, 320, 480]
changed = 0
for r in cfg['realms']:
    rid = int(r['id'])
    new = str(T[(rid - 1) // 10])
    if r['demonicEachDream'] != new:
        r['demonicEachDream'] = new
        changed += 1
json.dump(cfg, open(p1, 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print('P1-4 realms demonicEachDream updated rows:', changed)

# ---- P1-5 ----
p2 = 'Assets/Resources/Game/Guxu/Stages.json'
shutil.copy2(p2, os.path.join(BK, 'Stages.json'))
st = json.load(open(p2, encoding='utf-8'))
rows = st['stages'] if isinstance(st, dict) else st
by_id = {s['id']: s for s in rows}
for c in range(1, 11):
    boss = by_id[20 * c]
    elite = by_id[20 * (c - 1) + 15]
    es = elite['enemyStats']
    old = dict(boss['enemyStats'])
    boss['enemyStats']['attack'] = es['attack']
    # id160 校准值（20261126 探针首测 19/20 胜 @120000，胜率>90% 触发阶梯 hp×1.1）：
    # 其余章末按公式 hp=精英×1.6 取整到百位；复跑本脚本不会覆盖 160 的校准值。
    boss['enemyStats']['hp'] = 132000 if boss['id'] == 160 else int(round(es['hp'] * 1.6, -2))
    boss['enemyStats']['defense'] = int(round(es['defense'] * 1.15))
    boss['enemyStats']['speed'] = es['speed'] + 15
    boss.setdefault('enemyTraits', {})['shieldPercent'] = 20
    print(f"Boss id{boss['id']}: {old['attack']}/{old['hp']}/{old['defense']}/{old['speed']} -> "
          f"{boss['enemyStats']['attack']}/{boss['enemyStats']['hp']}/{boss['enemyStats']['defense']}/{boss['enemyStats']['speed']} shield=20")
json.dump(st, open(p2, 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print('done')
