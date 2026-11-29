# -*- coding: utf-8 -*-
# worldmap-fix manifest: append extended odd-chapter integration record.
import io, json

p = 'G:/demos/gxdl/ResourceCache/worldmap-fix-20261126/manifest.json'
m = json.load(io.open(p, encoding='utf-8'))
m['extendedIntegration'] = {
    'date': '2026-11-26T22:56+08:00',
    'source': 'processed/extended/（ch-1/3/5/7/9，母版延伸背景补齐到偶数族宽 343-345，零缩放）',
    'action': '覆盖 Assets/Resources/Game/Guxu/Expansion/UI/ruins-ch-1/3/5/7/9.png（GUID/meta 保留）；'
              'WorldMapPrefabSource.SliceRect 全表改为原生尺寸零缩放（ACCEPTANCE §10 偏差3 整改），'
              '卡节点 345×160、两列 x=10/365、行距 174；绶带/牌面配准按 verify-extended2.py + measure-even.py 实测平移',
    'note': 'ch10 牌面占满整图，dy 取 -20 折中：绶带顶卡内 30、图底露约 20px 羊皮垫层（Card Backing 同色，视觉为牌面延伸）',
}
json.dump(m, io.open(p, 'w', encoding='utf-8'), ensure_ascii=False, indent=2)
print('ok')
