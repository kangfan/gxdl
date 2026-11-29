# -*- coding: utf-8 -*-
# Backfill integrationStatus/integrationRecord into batchc and icon-redraw manifests.
import io, json

def load(p):
    return json.load(io.open(p, encoding='utf-8'))

def save(p, obj):
    with io.open(p, 'w', encoding='utf-8') as f:
        json.dump(obj, f, ensure_ascii=False, indent=2)

# 1) batchc-20261126/art/manifest.json : prep/reward atlas 15 keys + portal v2 4 doors
p1 = 'G:/demos/gxdl/ResourceCache/batchc-20261126/art/manifest.json'
m1 = load(p1)
m1['integrationStatus'] = (
    'done（2026-11-26 22:13 开发接入完成：prep/reward 两族 15 键按 placement json 母版区域像素对像素切片，'
    '切片原生尺寸接入未缩放；portal 四门原生 340-389 宽直接贴页面，GUID 保留。'
    '复测证据 Logs/qa/batchc-shot.txt 22:13 + batchc-shots/01、02、03、04、05，全部 PASS'
    '；偏差与裁定见 integrationRecord）'
)
m1['integrationRecord'] = {
    'date': '2026-11-26T22:13+08:00',
    'prep': 'BattlePrepView 接 prep 族：prep-modal-panel 九宫格、prep-title、prep-btn-close、stat-bar、'
            'skill-card 普通态+选中态、prep-toggle-on/off 绑真实技能自动释放两态、prep-btn-teal/gold。'
            '未使用：prep-power-plate / prep-chip / prep-assess-line（原生尺寸累计超 1280 高度预算，'
            '经设计师单列四行重排裁定后由实时文本行替代）',
    'reward': '收益/奖励弹窗走方案一最小换皮（GuxuRewardBonusUI.OpenRewardModal）：'
              'reward-modal-panel 700 宽九宫格纵向拉伸、reward-row-card 673×162 原生宽度单列每页 4 行、'
              'reward-btn-claim 693×144、分页 map-btn-secondary、关闭钮复用 prep-btn-close',
    'portal': 'DungeonsView 四门原生零缩放（362-389×340-367），底边台阶落地线对齐 row1 bottom=505 / row2 bottom=940；'
              '2×2 总宽 735/761>720 以门侧云雾留白相叠+左右出血消化；'
              'DungeonDetailView 页头 180px 高放不下原生门（不缩放），裁定本批不挂页头 Portal；'
              '旧轨 dungeon-portal-*.png 保 GUID 原地覆盖；GuxuDungeonCourtyardCheck 断言已同步（宽 340-400 / 高 330-380）',
    'evidence': [
        'Logs/qa/batchc-shot.txt（22:13 运行时实拍回执 RESULT DONE + RESTORED）',
        'Logs/qa/batchc-shots/01-01-battleprep-stage160.png（stat-bar 米白数值、技能名、toggle on 态）',
        'Logs/qa/batchc-shots/05-05-dungeons-courtyard-portals.png（四门原生渲染+状态面板）',
    ],
}
save(p1, m1)

# 2) icon-redraw-20261126/manifest.json : 13 keys repacked into item-icons atlas
p2 = 'G:/demos/gxdl/ResourceCache/icon-redraw-20261126/manifest.json'
m2 = load(p2)
m2['integrationStatus'] = (
    'done（2026-11-26 开发重拼完成：13 键按键名重拼进 Assets/Resources/Game/Guxu/Expansion/Icons/'
    'item-icons-20261110.png，125×125 单元格整格替换，键名与 .meta sprite rect/GUID 不变，'
    '其余键未触碰；重拼前原图备份 item-icons-20261110.png.pre-repack-bak）'
)
save(p2, m2)
print('backfill ok')
