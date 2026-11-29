# 资深 Unity 开发知识库 + 古墟大陆工程框架（game-developer 专用）

使用方式：执行任何开发/自测/打包任务前先通读本文。本文与 `Docs/架构重构交接.md` 互补；两者冲突时**以本文的实测状态为准**（交接文档最后更新 2026-11-19，部分状态已过时，差异见 §10）。

## 1. 资深 Unity 开发守则（本项目适用）

- **编辑器操作纪律**：Play/QA/导入/打包串行使用同一编辑器实例；改代码 → `refresh_unity(compile=request, force)` → `read_console` 确认 0 错误 → 才能用新类型/触发重建。后台无焦点编辑器的 `EditorApplication.update` 可能被节流、`isUpdating` 可能长期为真——**确定性路径是菜单直调**（见 §4）。
- **序列化红线**：`Sprite.Create` 造的运行时精灵存不进 prefab（引用失效）——prefab 里用的精灵必须经 TextureImporter 以 Sprite 类型导入后用 `AssetDatabase.LoadAssetAtPath<Sprite>` 取。`Resources.Load` 路径不带 `Assets/Resources/` 前缀。
- **域重载**：默认每次进出 Play 都域重载，静态字段/SessionState 语义要分清（SessionState 跨域重载但编辑器重启即失；PlayerPrefs 永久）。实例字段状态跨 Play 残留是真实踩过的坑（登录页 experienceLogin）。
- **UGUI**：一个节点只能有一个 Graphic；文字节点做热区直接用 Text 当 targetGraphic。无 TextMeshPro，全用 `UnityEngine.UI.Text`。
- **协程**：不要在同步 C# 探针里推进协程（unscaledDeltaTime=0 死循环）；Play 内自动化用 MonoBehaviour 协程 + realtime 等待。
- **存档安全**：存档是玩家资产——测试先备份、结束恢复；写失败保留原文件（`GameRules.ReadSave` 已有 `.invalid` 保护）；任何"先扣后给"必须校验前置（`BuyShopGood` 模式：先验→扣→发）。
- **性能**：预计算战斗事件制（`GuxuBattle.NextTurn` 返回事件列表）是本项目的战斗基石，表现层只回放事件、不得改变数值结论；粒子用原生 ParticleSystem；粒子峰值是 Editor 观察值，不代表移动端承诺。

## 2. 工程底座（实测口径）

- Unity 2022.3.62f3c1 / URP 14 / UGUI 1.0（无 TMP）/ C# 9 / **无 asmdef**（全部 Assembly-CSharp + Editor 程序集）。
- Git 仓库已建立（main 分支，交接文档"非 Git 仓库"已过时），但历史仅 6 个提交——**回滚靠备份文件而非 git**；大改前复制原文件到备份目录。
- 组合根：`Gxdl.Core.GameBootstrap`（服务注册）+ `GameContext.Get<T>()` 服务定位 + `EventBus`（readonly struct 事件、`UiModule.Track<T>()` 自动回收）+ `ProcedureManager` 五流程（Login/Loading/Lobby/Dungeon/Battle）。
- 命名空间陷阱：不要新建 `Gxdl.Systems.Battle` / `Gxdl.Systems.Role`（遮蔽根命名空间遗留类型）；统一 `Gxdl.Systems`。

## 3. 双轨 UI 架构（关键！）

**新轨（prefab 化）**：`Assets/Scripts/Modules/XxxView.cs`（继承 `UiModule`，`[SerializeField]` 字段）+ `Assets/Editor/XxxPrefabSource.cs`（`ScreenPrefabKit.Register` 生成器 + 显式 `Bind`）→ `Assets/Resources/UI/XxxView.prefab`。17 个 View 已全部生成并接线（Home/WorldMap/ChapterMap/Dungeons/DungeonDetail/Tower/GrowthHub/Talents/Gems/Forge/Loadout/Codex/BattlePrep/BattleHud/Settlement/Difficulty/Bag 等），宿主 `ShowXxx` 方法优先 `UiManager.Open(UiScreens.Xxx)` 失败回退旧构建。

**旧轨（运行时构建）**：`GxdlGame` 是横跨 29+ 个 partial 文件的巨型宿主（GuxuHome/GuxuCombatView/GuxuExpansionUI/GuxuShopRankUI/GuxuForgeUI/GuxuTalentsUI/GuxuGemsUI/GuxuDifficultyUI/GuxuDungeonUI/GuxuTowerUI/GuxuGrowthHub/GuxuChapterMap/GuxuAccountUI/GuxuRefinedPanels…），每文件一组 `ShowXxx`/页面构建方法，UI 全代码搭建（`Art/Txt/Btn/SealButton/HudText` 原语）。**改行为时先分清目标页面走哪条轨**：Modules View 改 prefab 生成器；旧轨直接改 partial 文件。两者数据同源（同一个 `Rules`），不要造第二套状态。

## 4. Prefab 生成器约定（踩坑浓缩）

- `UiPrefabBuilder.Node(parent, name, x, y, w, h)`：**左上锚 pivot(0,1)、y 存负值**（生成器传正 y=向下）；`AnchoredNode(..., size, pos)` 的 **pivot=(0.5,1)，x 是水平中心**——两套语义混用会切屏（实测：Loadout 返回钮按左上写导致切出屏外）。父路径必须全路径。
- 生成器模式：`Skin(key)` 用 `AssetDatabase.LoadAssetAtPath<Sprite>`（路径 `Assets/Resources/Game/Guxu/Expansion/UI/`）；Background 若用 `Sprite.Create` 会存不进 prefab。
- Bind：`PrefabUtility.LoadPrefabContents` → `SerializedObject` 逐字段 `Set`/`SetArray` → `SaveAsPrefabAsset`。节点名与 Bind 路径是契约，**重构外观不改节点名**。
- 重建：写 `Tools/qa/generate.trigger` 后菜单 `Gxdl/QA/Rebuild Main Prefabs`（绕过守卫同步构建+读回校验+写 `Logs/qa/generate.txt`）；后台编辑器靠触发器 Tick 会静默挂起，MCP 一律走菜单。
- 导入规则：`GuxuFinalArtImporter.OnPreprocessTexture` 按 `lowerAsset.Contains("/shop-")` 等前缀分支设定 Sprite/尺寸；新前缀资源要加分支；`ui-bg-fullscreen` 等特殊键单独规则。改 png 内容保 GUID（prefab 引用不断）；新增 png 需 refresh 让 Unity 生成 .meta。

## 5. 规则与数据层

- `GameRules` 同为 partial：核心 `GameRules.cs`（Chop/Resolve/Win/Breakthrough/Enemy/SelfTest）+ `GuxuGrowthRules.cs`（锻造/天赋/灵玉/境界/章节匣/Grant/ValidateSave）+ `GuxuShopRules.cs`（商城）+ `GuxuStageRules.cs`（关卡/战斗/奖励/Sweep）。**数值只改一处公式**，禁止第二套数字（评估验收红线）。
- 配置：`Assets/Resources/Game/OriginalConfig.json`（境界/怪物/装备/封灵树，`Realm.demonicEachDream` 等为每阶独立字符串字段）+ `Game/Guxu/Stages.json`（stages/dungeons/tower/regions，含 enemyStats 覆盖——`Enemy()` 优先读 stage.enemyStats）。改 JSON 后需 refresh+重导入生效。
- 存档：`persistentDataPath/gxdl-account-<sha256(scope)>.json`；`GameRules.SelectAccount(scope)` 切换；scope 是 64 位十六进制（非法抛异常）。体验账号三档 `GuxuExperienceAccounts`（gxdl_new/mid/high + 密码），编辑器开关 `SessionState["GXDL.Accounts.PhoneTest"]`。

## 6. QA 体系与证据纪律

- **flowcheck**：`Tools/qa/flowcheck.run` 触发 → Play 自动跑 25 项全界面断言 → `Logs/qa/flow-check.txt` + `Logs/qa/shots/`。Play 中触发不消费——先停 Play、touch、再 Play。
- **探针/巡游**（菜单 GXDL/Accounts/*）：高级号登录调试、全系统巡游（`GuxuHighTour`，自动备份存档）、战斗探针 `GuxuHighBattleProbe`（20 种子胜率/狂暴种子/锚点回归/供需/规则自测，输出 `Logs/qa/high-battle-probe.txt`）。
- **规则自测**：`GXDL/Validate Rules` = `GameRules.SelfTest` 9 项（也可从探针内调，结果落盘）。旧日志不能当本轮证据；验证以新时间戳文件为准。
- 数值改动验证三板斧：SelfTest（规则契约）→ BattleProbe（确定性模拟）→ 巡游（真实 UI 联动）；UI 外观改动用 flowcheck + 截图对照效果图。

## 7. 资源管线

- 来源：美术交 `ResourceCache/<批次>/raw|processed`；开发用 `pipeline.ps1` 导入工程（保护 .meta/GUID）。切片脚本在 `Tools/ResidenceReskin/`（像素对象选取法，见 ui-reskin / atlas-slice skill）。
- UI 底图不烘焙文字（正文实时渲染）；烘焙书法字例外。业务数值必须来自真实配置/规则/玩家状态，禁止演示常量。
- 分辨率约定：九宫格按钮 256×64、flat/input 256×48、面板 256²、modal 512²；特殊比例按真实切片。

## 8. 已踩坑清单（每条都真实付出过返工）

1. `Resources.Load` 带 `Assets/Resources/` 前缀 → null（整页白）。
2. `Sprite.Create` 精灵序列化失效 → prefab 背景丢失。
3. 切片只落 ResourceCache 未拷 Assets → 生成器全 null → 白页；文件名前缀必须与生成器引用一致。
4. `AnchoredNode` 中心锚 vs `Node` 左上锚混用 → 控件出屏。
5. 改生成器后立即触发重建可能在旧程序集执行 → prefab 时间戳新内容旧；流程=编译完成后再触发+抽查 prefab 序列化值。
6. 刷新中构建会写坏 prefab（m_Script fileID:0）→ 就绪校验+失败保留触发器重试+菜单直调兜底。
7. 域重载/Play 残留的 UI 状态字段（experienceLogin）→ 自动化优先调规则 API 而非 UI 翻转。
8. bash 命令行含中文/heredoc 含中文会编码失败 → 一律 Write 脚本文件再执行；`python` 用 `$LOCALAPPDATA/Python/bin/python.exe -I`。
9. `_review.png` 等非切片文件混入拷贝；探针循环边界（ForProgress/CanEnter 锁定关抛异常需 try/catch）。
10. JsonConfiguration：Stages.json 里 enemyStats 已预填，`Enemy()` 优先直读——改怪物强度改 JSON 的 enemyStats，不改 MonsterLevel 表。

## 9. 构建与交付

- 构建入口：`GXDL/Build Android APK` / `Build Android Phone Test APK` / `Build Windows Preview`（先测试后构建；核对 BuildReport 时间/大小/SHA256）。
- 交付口径分级：实现 / 技术自测 / 打包 / 安装包运行 / 真机验证——只声明实际完成的；没有实际产物不得标记打包成功。
- 证据落 `Logs/qa/`；迭代记录写 `Design/ITERATIONS.md`；设计决策归 `Design/GAME-DESIGN.md`（由设计师维护，开发不改）。

## 10. 与交接文档的状态差异（2026-11-26 实测）

| 交接文档说 | 实际现状 |
| --- | --- |
| 工程非 Git 仓库 | 已是 Git 仓库（main，含远程），但历史浅，回滚仍以文件备份为主 |
| prefab 化仅 1/17 接入 | 17 页全部接线并在用（flowcheck 25/25 断言覆盖）；五系统已按效果图完成换皮 |
| `*.bak`/53 个 Check 脚本停用 | .bak 已删除；QA 菜单体系（Validate Rules/探针/巡游/flowcheck）为当前主自测手段 |
| unity-tools TCP Bridge | 本会话实测走 MCP for Unity（mcp__UnityMCP__*，端口/实例自动发现），Bridge 为备用 |
