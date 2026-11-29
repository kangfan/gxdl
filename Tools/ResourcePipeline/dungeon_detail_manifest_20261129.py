# -*- coding: utf-8 -*-
"""dungeon-detail-20261129: 生成 manifest.json 与 receipt.json。"""
import os, json, hashlib, glob

ROOT = r"E:/workspace/gxdl"
BATCH = rf"{ROOT}/ResourceCache/dungeon-detail-20261129"
PROC = rf"{BATCH}/processed"

def sha256(p):
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""):
            h.update(b)
    return h.hexdigest()

V2 = rf"{BATCH}/raw/concept-720x1280-v2.png"
with open(rf"{BATCH}/evidence/sha256.json", encoding="utf-8") as f:
    SUMS = json.load(f)
with open(rf"{BATCH}/evidence/offsets.json", encoding="utf-8") as f:
    OFF = json.load(f)
with open(rf"{BATCH}/evidence/atlas-rects.json", encoding="utf-8") as f:
    RECTS = json.load(f)

NINE = {"btn-challenge": "九宫格建议 42/32", "btn-speedup": "九宫格建议 30/22",
        "plaque-title": "九宫格建议 34/24", "tab-back": "九宫格建议 26/16",
        "tab-record": "九宫格建议 26/16", "panel-detail": "九宫格建议 60/44(角饰区不拉伸)",
        "label-firstclear": "九宫格建议 18/12"}

TARGET_DIR = "Assets/Resources/Game/Guxu/Expansion/UI/DungeonDetailReskin"
entries = []
for name, off in sorted(OFF.items()):
    p = rf"{PROC}/{name}.png"
    if not os.path.exists(p):
        continue
    e = {
        "key": f"Game/Guxu/UI/dungeon-detail-reskin/{name}",
        "source": "raw/concept-720x1280-v2.png",
        "sourceRect": {"x": off[0], "y": off[1]},
        "alpha": "transparent (alpha<16 已清零; plate-7 含去光晕处理)",
        "output": f"processed/{name}.png",
        "target": f"{TARGET_DIR}/{name}.png",
        "integration": "pending (由开发按 atlas-slice/四件套流程接入)",
        "sourceSha256": SUMS.get(f"{name}.png"),
    }
    if name in NINE:
        e["integration"] += f"; {NINE[name]}"
    entries.append(e)
# bg-full
entries.append({
    "key": "Game/Guxu/UI/dungeon-detail-reskin/bg-full",
    "source": "raw/concept-720x1280-v2.png",
    "sourceRect": {"x": 0, "y": 0, "note": "全图, UI 元素已补绘移除"},
    "alpha": "不透明整页底图",
    "output": "processed/bg-full.png",
    "target": f"{TARGET_DIR}/bg-full.png",
    "integration": "pending; 面板/铭牌原位已云雾化补绘, 可整页使用",
    "sourceSha256": SUMS.get("bg-full.png"),
})
# atlas
entries.append({
    "key": "Game/Guxu/UI/dungeon-detail-reskin/atlas-elements",
    "source": "processed/ 单件拼装",
    "sourceSize": [1468, 849],
    "alpha": "transparent (alpha<16 已清零)",
    "output": "processed/atlas-elements.png",
    "target": f"{TARGET_DIR}/atlas-elements.png",
    "integration": "pending; 切片矩形见 processed/atlas-rects 段",
    "sourceSha256": SUMS.get("atlas-elements.png"),
})

manifest = {
    "schemaVersion": 1,
    "source": {
        "kind": "element-organization-from-approved-concept",
        "entry": "本轮为元素整理轮, 未新发生成; 源图为已通过设计检查的 V2 效果图",
        "sourceImage": {
            "path": "ResourceCache/dungeon-detail-20261129/raw/concept-720x1280-v2.png",
            "size": [941, 1672],
            "sha256": sha256(V2),
            "note": "V1(concept-720x1280.png) 因偏冷蓝灰被用户否决, 本轮唯一源为 V2",
        },
        "styleReference": {
            "path": "ResourceCache/style-reference/main-ui.webp",
            "sha256": "62c640ddad1fa3c19fbf1223b2d6718bf3ea4f354d9beeacd2f8d8091c278dd1",
        },
    },
    "importer": None,
    "atlasRects": RECTS,
    "entries": entries,
}
with open(rf"{BATCH}/manifest.json", "w", encoding="utf-8") as f:
    json.dump(manifest, f, ensure_ascii=False, indent=1)
print("manifest.json:", len(entries), "entries")

receipt = {
    "schemaVersion": 1,
    "batch": "dungeon-detail-20261129",
    "date": "2026-11-29",
    "task": "秘境详情页 DungeonDetailView 重设计产出链第二轮: 效果图定稿(V2)后的无字透明元素图集整理",
    "status": "produced",
    "artStatus": "art-ready (缓存交付, 未接入工程)",
    "integrationStatus": "pending",
    "sourceOfTruth": {
        "v1": "raw/concept-720x1280.png (2026-11-29 17:43, 整体偏冷蓝灰, 用户否决, 本轮未使用)",
        "v2": "raw/concept-720x1280-v2.png (2026-11-29 17:46, 已通过游戏设计师设计检查, 本轮唯一源)",
        "v2Sha256": sha256(V2),
        "v2Prompt": "prompt-body.txt (V2 提交文本)",
        "generatedBy": "V1/V2 由主会话侧授权链路生成; 本整理子会话未观测到模型名/任务ID, 不补填",
    },
    "entryCheck": {
        "browserRoute": "不可用: preview_start 仍固定读取 G:/demos/gxdl/.claude/launch.json (本轮禁写 G 盘), evidence/preview-launch-error.txt 存首轮原始报错, 本轮复现同样报错",
        "apiRoute": "未获得凭据: GALA_USER/GALA_PASS 在本轮进程环境及 Windows User/Machine 作用域均为空, 无法走 gala_generate.py; 本轮整理不需要生成, 仅在需补图时才受阻",
    },
    "referenceImages": [
        {
            "role": "style-reference",
            "path": "ResourceCache/style-reference/main-ui.webp",
            "sha256": "62c640ddad1fa3c19fbf1223b2d6718bf3ea4f354d9beeacd2f8d8091c278dd1",
            "note": "本轮无生图, 未上传; 风格一致性由源图 V2 继承(其生成时已附)",
        },
        {
            "role": "approved-concept",
            "path": "ResourceCache/dungeon-detail-20261129/raw/concept-720x1280-v2.png",
            "sha256": sha256(V2),
            "verified": "本轮全部切片/补绘以 V2 为唯一源",
        },
        {
            "role": "current-screen",
            "path": "E:/workspace/gxdl/Logs/qa/shots/134-F1-Detail.png",
            "sha256": "340802cd401c95802269e2a4df7cd247aa888f52d0d6a88797f375f2436da87a",
            "note": "上一轮已登记的旧版界面截图, 本轮整理未直接使用",
        },
    ],
    "generation": {
        "produced": False,
        "note": "本轮为元素整理轮, 未调用任何生图服务; 若 QC 后需补图/局部重绘, 需主会话提供 GALA_USER/GALA_PASS (本轮环境未注入) 或修复浏览器路线",
    },
    "processing": {
        "script": "Tools/ResourcePipeline/dungeon_detail_organize_20261129.py (+ _finalize/_qc_sheet 辅助)",
        "stages": [
            "去字: 细白字 Telea; 题匾金字/挑战深字/速通亮字 = 逐行锚点插值 + 干净区2D高频镜像平铺 clone_fill; 页签框内混色云雾 Telea 桥接",
            "切片: rough box + 背景(平面拟合/Telea)距离分割或色彩掩膜; 页签用暗青面部凸包剪影; 铭牌带天空残絮过滤; 当前牌低阈值+大闭合+erode 去光晕溢边",
            "去色边: 软边带以背景估计做 alpha 反解 (E=(C-(1-a)B)/a)",
            "干净底图: UI 区域 1/8 尺度结构补绘 + 中缝净带高频云纹镜像平铺 + 竖向雾化渐变",
            "面板半透明: 对合成底 unmix 估 alpha*=0.95, 按需求'必须可感知半透明'交付值钳制 0.90 (金边框/角饰不透明)",
            "槽位: 环不透明, 内部对 V2 观测底 unmix (内部半透明)",
            "光环: 程序化椭圆光晕(252x108), 色板采自 V2 当前牌底部光晕 — V2 原生光晕与金色路径交叠无法干净分离, 故按 190x90 规格程序化重建",
            "标签牌: 取收益记录页签同族直段裁切 (V2 的'首通奖励'为无底板裸字, 无可切底牌)",
            "清雾: 全部 RGBA 交付件 alpha<16 置 0, 逐件核验 0.00%",
        ],
    },
    "deliverables": {
        "processed": sorted(os.path.basename(p) for p in glob.glob(rf"{PROC}/*.png")) + ["processed/element-list.json"],
        "evidence": ["evidence/qc-overview.png", "evidence/qc-*.png (逐件)", "evidence/preview-layout.png",
                     "evidence/stage-notext.png", "evidence/probe/*", "evidence/atlas-rects.json",
                     "evidence/sha256.json", "evidence/offsets.json"],
    },
    "qualityChecks": {
        "textFree": "题匾/双页签/题签横带/首通奖励/条件行/挑战/速通 文字全部移除, QC 图逐件核验; 返回页签保留 < 角标(图形)",
        "alpha": "全部交付件 alpha<16 占比 0.00%; 面板内部统一 alpha≈0.90 半透明, 槽位内部按观测底反解半透明, 其余实心",
        "sizes": "切片源尺寸=元素在 V2 内实际像素, 无拉伸; 底图 941x1672(<=2048), 面板 922x541(<=1024), 钮/匾/牌 128-512, 小件 96-252",
        "knownLimitations": [
            "bg-full: 铭牌/面板原位为云雾化补绘(结构+高频合成), 非逐像素山水复原; 金色路径在补绘带内自然延续但存在轻微平行回声; 运行时被铭牌/面板覆盖的区域不可见",
            "plate-7-current: 已去光晕; 底部光晕以独立 halo-selected 件交付",
            "个别已通关牌(plate-2/4/8/10)顶部边缘残留少量云雾淡絮(数十像素级): 云雾与牌缘混色无法阈值干净分离; 实际运行垫在明亮云雾底图上可自然融入, 如需完全干净需凭据恢复后定点补图",
            "deco-band-l/r: 仅直线段+端头 (约96x13), 题匾与页签间在 V2 中无独立饰带可切, 该两件兼作面板题签行分隔线与顶部连接带替代",
            "deco-diamond 28x27: 低于 128 小件规格下限, 系其真实尺寸, 不放大",
            "面板 alpha 交付 0.90 (估计 0.95): 如需更透可由开发在 Unity 侧调 Image alpha",
            "btn-speedup: 字区以左侧净面低幅纹理填充, 图案有轻微重复感 (无字残留)",
        ],
    },
    "deliveryFlags": {
        "artReady": True,
        "needsRegeneration": False,
        "credentialsNote": "本轮未使用凭据; 若返工需生图, 请由主会话经环境变量注入 GALA_USER/GALA_PASS, 凭据不落盘, 交付后提醒改密",
    },
}
with open(rf"{BATCH}/receipt.json", "w", encoding="utf-8") as f:
    json.dump(receipt, f, ensure_ascii=False, indent=1)
print("receipt.json written")
