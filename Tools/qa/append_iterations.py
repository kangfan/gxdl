import io

entry = (
    "- P2-1 锁定牌接入 + QA 命名修正（2026-11-26 19:40）：**完成，待设计师复核**。"
    "美术批次 `ResourceCache/lockplate-20261126` 三切片（lockplate-normal 148×130 / elite 226×149 / boss 338×200，透明无字，SHA256 与 manifest 一致）"
    "以 chapter-node-lock-*.png 拷贝入 `Assets/Resources/Game/Guxu/Expansion/UI/`（新文件新 GUID 无覆盖；pipeline.ps1 未走通：本机无 pwsh7 且 manifest 无 generator 字段，与 map-20261126 等前批一致的直接拷贝路线）；"
    "`GuxuFinalArtImporter` 新增 chapter-node-lock- 分支（Sprite 单图 512）。"
    "ChapterMapView 锁定分支按设计师裁定**整牌替换**（普通 120 宽等大 / 精英 224 / boss 230 等比高，牌心对齐点击区中心、点击区不变；解锁态恢复生成器牌体尺寸），"
    "锁定文字深棕墨字置于纹章下留白带（普通单行 / 精英·首领两行 19—20 号字），普通关\"第N关\"Index 锁定时隐藏（避免压挂锁），\"锁\"字 Mark 移除（挂锁已烤图）、已通关保留 ✓；"
    "新增 nodeLockedNormal/Elite/BossSprite 与 nodeIndexTexts 序列化字段并绑 prefab。"
    "证据：`Logs/qa/rework-shots/`（19:37/19:39 重拍，10/11=夹具第 9/10 章、12=首领锁定牌取证）——普通/精英（双剑纹章第185关）/首领（门拱铁链第200关）三变体一眼可辨、无遮挡无越界；"
    "QA 命名修正：`GuxuReskinReworkShot` 首轮只拍已解锁章（stage/20），重复截图消除。"
    "flowcheck 25/25 PASS（19:40+）、存档 MD5 与基线一致、控制台 0 错误。\n"
)

with io.open(r"G:/demos/gxdl/Design/ITERATIONS.md", "a", encoding="utf-8") as f:
    f.write(entry)
print("appended")
