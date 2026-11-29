# -*- coding: utf-8 -*-
"""worldmap-fix-20261126 manifest 回填 integration（只补开发接入记录，不改任何生成事实）。"""
import io
import json

base = 'G:/demos/gxdl/ResourceCache/worldmap-fix-20261126'
now = '2026-11-26 21:30'

guids = {
    'ch-1': ('ruins-ch-1.png', '90ca4c5c3ae3a7942a9d606883d71de3'),
    'ch-3': ('ruins-ch-3.png', 'ef42ec12f018c1942b912a443f7dd8fd'),
    'ch-5': ('ruins-ch-5.png', 'ba0f9d7f883552047970bcfc13445192'),
    'ch-7': ('ruins-ch-7.png', 'd809617be4eb9564c957b2e10034f453'),
    'ch-9': ('ruins-ch-9.png', 'dfe7bd17e98e9ae4d9a96da8025a93c9'),
}

mpath = base + '/manifest.json'
manifest = json.load(io.open(mpath, encoding='utf-8'))

route_note = (
    '接入路线：沿用 map/lockplate 前批直接拷贝先例（pipeline.ps1 未走通：本机无 pwsh7、manifest 缺 generator 字段）。'
    '本批为既有资产内容替换（非新文件）：processed/ch-N.png 逐张 SHA256 核验匹配后直接覆盖 '
    'Assets/Resources/Game/Guxu/Expansion/UI/ruins-ch-N.png，.meta/GUID 原样保留（Sprite 导入规则复用既有 ruins-ch- 分支）。'
    '开发配套：WorldMapPrefabSource 新增 SliceRect 十章注册表（每张切片按统一缩放 297/345、137/160 显示，'
    '绶带左缘/顶缘统一对齐卡内 (14,24)，牌面左上统一落 (40-44,29-30)）；'
    '页头金匾放大 252x72 + 题字 40 + 副题「挑战古墟，问鼎仙途」20 号 + 真实主线进度移匾右；'
    '用字改「通关第N0关解锁」（N0=i*20 来自真实解锁规则）、进行中章显示「已通关 x/20」、'
    '未解锁「尚未解锁」；「进入遗域 ›」收进牌面不再贴边；底部页签补「◇」前缀、闲置页签墨色加深。'
    '接入自测：GXDL/QA/WorldMap Rework Shot 720x1280 三档实拍 + 断言全 PASS（Logs/qa/worldmap-rework-shot.txt），'
    'flowcheck 25/25 PASS，控制台 0 错误，高级号存档字节级零变化（cur==bak SHA765141aa）。'
)

for s in manifest['slices']:
    key = s['key']
    if key in guids:
        final, guid = guids[key]
        s['integration'] = (
            f"done {now}：已覆盖 {final}（GUID {guid} 保留）；" + route_note
        )

manifest['integrationStatus'] = 'done（2026-11-26 21:30 开发接入完成，切片逐张 SHA 匹配、GUID 保留；复测证据见 routeNote）'
manifest['integrationRecord'] = {
    'integratedAt': now,
    'finalPaths': ['Assets/Resources/Game/Guxu/Expansion/UI/' + guids[k][0] for k in guids],
    'guidsPreserved': {guids[k][0]: guids[k][1] for k in guids},
    'importerBranch': 'GuxuFinalArtImporter 既有 ruins-ch- 分支复用（Sprite 单图），meta 未改动',
    'devLayoutAdaptation': 'SliceRect 十章注册表 + 页头/用字/页签重排（详见 routeNote）',
    'evidence': 'Logs/qa/worldmap-rework-shot.txt（RESULT DONE + RESTORED，0 FAIL）、'
                'Logs/qa/worldmap-shots/（00-02 整页三档 + crop-* 特写 + compare-* 并排）、'
                'Logs/qa/flow-check.txt（21:24 25 PASS 0 FAIL RESULT PASS）',
}

with io.open(mpath, 'w', encoding='utf-8') as f:
    json.dump(manifest, f, ensure_ascii=False, indent=2)
print('manifest integrationStatus =', manifest['integrationStatus'])
