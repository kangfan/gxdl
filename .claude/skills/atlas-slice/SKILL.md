---
name: atlas-slice
description: 图集提取切图：输入一张带透明背景的图集 PNG，切出图中独立元素并集中输出到一个文件夹，含粘连拆分与按内容重命名。只管"图集→切图"，换皮全流程走 ui-reskin。
---

# 图集提取切图（已验证）

输入带透明背景的图集 → 输出按内容重命名的元素切片，全部集中在一个文件夹。样板：商域图集（`ResourceCache/shop-20261125/processed/sliced/`，35 张）。

## 0. 环境

- `"$LOCALAPPDATA/Python/bin/python.exe"`（WindowsApps python/py 是坏链）。缺库先 `python -m pip install opencv-python numpy`。
- 切图脚本 `Tools/ResourcePipeline/slice_atlas.py`：`slice_atlas.py <图集> <输出夹> [padding] [alpha阈值]`，改动后先跑 `--selftest`。
- 拼图核验脚本 `Tools/ResourcePipeline/atlas_review_sheet.py <切片文件夹>`（全量编号拼图 `_contact_sheet.png` + 小件 4x 放大 `_small_sheet.png`）。
- 多行 `python -c` 在 bash 里转义必炸：**脚本一律写文件执行，禁 heredoc**。

## 1. 切图

0. **模型生成的图集先清雾**：跑 `Tools/ResourcePipeline/clean_alpha_mist.py <输入> <输出> 16`（alpha<16 置 0），把生成附带的半透明底雾清成真透明；raw/ 保留原图，清雾结果写 processed/。设计稿导出的图集可跳过，直接进第 1 步。
1. **先看 alpha 直方图再定阈值**。设计稿导出常带 alpha 1—15 的淡雾铺满整图，阈值 0 会把所有元素连成一整块（首切 720×1272 整图一块即此坑）。统计各 alpha 段像素占比；实际内容通常 ≥64，阈值取 32—64。
2. 输出集中到**一个文件夹**：`ResourceCache/<批次>/processed/sliced/`。
3. 切完先打印每张尺寸：**出现接近原图尺寸的切片 = 粘连，阈值不够**，升阈值重切；升不动（真相连）走第 3 步。

## 2. 识别与核验

- 跑 review sheet 目检，按编号认内容；小件（<60px）必须看放大图，否则认不出。
- 抽查大件切片（Read 图片）确认切边干净、无缺角。

## 3. 粘连拆分（投影找缝）

连通域对描边相接的元素无能为力，腐蚀也拆不开（真重叠）。用 alpha 投影找缝：

- 竖排粘连（如上下两张卡）：`rows = (a>阈值).sum(axis=1)`，在高度 35%—65% 窗口取 argmin；横排（如并排两个购买按钮）：列投影 `axis=0`。
- 缝处 alpha_sum 很小（个位数到几十）= 干净；按缝裁两半，逐张目检两半完整。
- 拆出的临时名（card-pair-top / btn-buy-left 等）在重命名时一并归位。

## 4. 按内容重命名

- kebab-case 按类型前缀：bg- / btn- / card- / title- / footer-bar / subtitle-bar / panel- / currency- / deco- / swirl- / ribbon- / diamond- / petal-；同类多张加序号。
- 灰雾碎片/水印残渣（认不出用途的小块）命名 mist-XX，汇报注明大概率可删，**不擅自删除**。
- 重命名用显式 dict 脚本 + 断言：源缺失即报错，跑完检查无 `sprite_*` 残留。

## 5. 汇报

输出文件夹 + 数量 + 命名清单 + 已知缺陷（哪些元素真相连无法自动拆）。识别把握不大的切片向用户标注，不编造用途。
