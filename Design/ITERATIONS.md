# 古墟大陆迭代记录

维护者：游戏设计师 `game_designer`。每轮有明确目标和完成标准，状态与证据同步更新。

## SETUP-20261110：三角色配置与交接

- 用户目标：创建游戏设计师、开发程序员、美术设计师三个项目角色，串联整体设计、Image 2.6 缓存生产、工程实现、自测和打包职责。
- 范围：角色配置、项目协作说明、设计基线、迭代记录，以及利用现有缓存进行交接演练。
- 状态：blocked（配置及缓存交接检查已通过；当前会话未加载新角色，实际调用待重新加载项目后验证）。
- 负责人：当前主会话；独立只读检查代理 `/root/review_role_setup`（explorer，不冒充三个新角色）。
- 目标平台/构建：not-requested；本轮不修改游戏实现，不重新生成图片，不构建安装包。
- 验收：三个 TOML 可解析且必需字段完整；项目引用存在；角色能实际调用或如实记录会话加载限制；缓存交接可核验真实图片、规格、SHA256 和现有 manifest。
- 证据目录：`Logs/agent-setup/20261110/`。
- 设计、缓存与生产代码的分工：见 `AGENTS.md` 和 `Tools/ResourcePipeline/AGENT-WORKFLOW.txt`。
- 验收结果：三个 TOML 解析、必需字段、角色名与 11 个项目引用通过；无模型/权限/提供商覆盖。独立检查未发现职责、循环委派、manifest 兼容性或 setup 范围冲突。
- 缓存演练：复用图标及跳过按钮，共 2 批、4 项；prepare-only 处理结果与历史 processed/Assets 字节一致，尺寸及真实 alpha 通过，41 个原文件（含 .meta）哈希未变。样本位于 `ResourceCache/AgentSetupVerification20261110/`，没有新生图或导入。
- 调用限制：直接调用 `art_designer` 返回 `unknown agent_type 'art_designer'`；独立检查代理的可用角色列表也未出现三个新角色。新进程启动配置检查退出码为 0，但该命令不列举自定义角色，不能证明注册或调用成功。
- 下一步：重新加载该项目的新会话后，逐个实际调用三个角色完成只读交接验收；不用重新复制角色配置，不把默认代理模拟当作注册成功。当前会话没有可用的角色热重载接口，未自动创建用户聊天或重启应用。
- 证据：`Logs/agent-setup/20261110/definition-validation.json`、`handoff-validation.json`、`交付说明.txt`。

## UI23-20261110：05—27 页面视觉重设计

- 用户目标：执行 05—27 共 23 页重设计，与已完成的 01 世界总览、02 章节选择、03 战前准备、04 养成总览保持一致。
- 授权范围：23页画面、动态UI与已有交互回归；01—04只回归，不重新设计；用户后续追加 `Assets/Resources/Game/Guxu/UI` 现有资源像素与后续Image 2.6输出规格优化；不增加玩法/养成，不构建、不发布。
- 状态：experience-accepted（r02的23页美术来源、接入、技术自测及实际体验已重新完成，最终标准/长屏/登录技术快照PASS；无开放阻断问题）。
- 实际负责人：主代理 `/root`；设计 `/root/ui_design`及接续 `/root/game_designer_finish`（均default）；开发 `/root/ui_development`（worker）；美术 `/root/ui_art`（default）。各自读取项目对应角色TOML履职；自定义 `game_designer` 未被本会话识别，不能记录为注册调用成功。
- 设计与验收依据：`Reference/UIRedesign20261110/DESIGN-AND-ACCEPTANCE.md`；逐页状态 `Reference/UIRedesign20261110/PAGE-TRACKER.json`；资源映射 `page-resource-map.json`。
- 视觉决定：青玉/古铜/暖金延续新版基准；各系统有独立视觉中心；文字与动态数据实时显示；以 `ui23-` 新资源键限定本轮页面，保护01—04。
- 文件归属：设计负责 `Design/`、本轮设计/追踪/体验记录；开发负责生产代码、资源导入、技术自测；美术负责唯一批次缓存与来源证据。不得覆盖他人修改。
- 资源请求：`ResourceCache/UI23-20261110-Shared-r01/request.json`（8种共享组件）；`ResourceCache/UI23-20261110-Pages-r01/request.json`（10种主题背景）；实际生成批次以美术receipt记录为准。
- 环境：Unity 2022.3.62f3c1，主场景 GxdlMain；750×1334及750×1624。设计师完成隔离体验并End恢复后交回主代理；最终技术QA也已恢复并Stop，Console错误0，见Logs/UIRedesign20261110/final-editor-verification.json。
- 体验验收：23页标准/长屏、重点状态和实际交互；01—04回归；保护存档、PlayerPrefs及编辑器状态。看历史截图、首张示范图静态审查均不算本轮试玩。
- 证据目录：`Reference/UIRedesign20261110/experience`为设计师实际操作，`experience/evidence-index.json`按时间与执行者筛出152份状态/对应截图及SHA；最终技术快照为accepted-r02、accepted-r02-tall、login-r02。历史before/after/qa/backups保留，不混作最终通过。
- 构建/安装包运行/真机：not-requested；不将编辑器视觉验收当作真机认证通过。
- 中期静态审查：05—26的22页首轮实际截图已逐张检查；05三项标准图修订成立，仍有共享控件/内容问题待修，见 `qa/LAYOUT-REVIEW-01.md`。这些不是设计师实际试玩，experience状态仍pending。
- 尺寸优化验收：分别核对原始生成像素、工程/Importer尺寸、显示Rect与点击Rect；降纹理分辨率不缩点击区；本轮新标准/长屏图验证无拉伸、糊边、裁切和内容丢失，保留05按钮高度要求。
- r02新增强制来源要求：每次Image 2.6生成必须将对应界面截图作为Prompt中的真实图片附件上传。仅写路径、文字描述或生成后补添reference字段不满足。receipt/manifest须记录referenceImages实际路径、SHA256、对应页面和能看到Prompt附件的页面证据；详见 `qa/ART-PROVENANCE-GATE.md`。
- r01来源核查：据美术向主代理的核查报告，此前已审计11次生成、11批、13纹理均未实际上传对应参考截图。全部r01保留为中间草案，已接入不等于最终美术合规；旧静态评审只证明当时布局观察，不计最终艺术通过。
- 重跑处理：不删除旧raw、布局缺陷与修改证据；r02使用新批次并关联replacesBatch。05r02首屏先静态审图，全部23页资源/接入与技术QA后，再交设计师实际试玩；所有旧结论均需按最终r02复测，01—04保持设计只回归。
- r02尺寸依据：美术核验当前网页最小画布为655360像素；小UI用满足限制的最小画布图集再裁切成较小运行时纹理，竖屏背景按768×1360接近目标生成。实际网页参数、工程输出及显示/点击Rect仍须分别记录，不假填完成值。
- 当前通过数：r02原截图来源覆盖23/23、14批16生产资产来源闭环；05—27实际体验23/23通过，01—04回归通过。27限定UI/本地校验，真实认证排除；各页抽样路线、操作数据及缺陷闭环见EXPERIENCE-REPORT.md和PAGE-TRACKER.json，不以自动断言或来源计数替代试玩。
- 用户追加实时数据要求：所有页面绑定真实配置/规则与玩家状态，禁止照抄概念示例值；操作成功后文字/数量/属性/按钮/解锁即时联动，跨页一致，失败不错误扣资源。逐页标准见 `qa/LIVE-DATA-ACCEPTANCE.md`。
- 05r02概念阶段：已独立核对两个实际参考附件与输出SHA256，并查看Prompt/结果页面证据，完整概念来源通过；仅为含字排版参考，生产背景/组件及实际游戏仍待验。证据 `qa/05-R02-CONCEPT-REVIEW.md`。
- r02共享资产22:33检查：六类运行贴图真实附件/模型/输出/工程哈希及静态观感通过，60次SHA核对和Dark/Modal历史Prompt恢复补证4次均匹配。补证明确事后采集，不冒称生成前；详见 `qa/SHARED-R02-REVIEW.md`。这只是单资产通过，非23页最终艺术或体验通过。
- r02布局22:27批次复查：已逐张看05/10/12/15/16/17/18/19/20/21/22/25；05等级对比、15资源牌/前往、16零差值、10锁定奖励、22表格在本次标准图静态修复。仍有部分flat小按钮主体偏扁，及难度10“主线进度201”需要核对内部通关哨兵文案。证据 `qa/LAYOUT-REVIEW-R02.md`；27及实际交互/长屏待资源和Unity交接。
- r02最终准备：final-r02及final-r02-tall各26页技术截图PASS；10已显示“主线通关”语义并保留真实解锁判断，10/15等flat已60逻辑单位高。长屏750×1624按固定比例居中，上下各约145像素留边，不称铺满适配。来源闭环见 `qa/PROVENANCE-CLOSURE.md`，准备路线 `qa/EXPERIENCE-ROUTE.md`，交付记录 `DELIVERY.md` 待实际体验后定稿。

### r02最终体验与交付收口（2026-11-10 UTC / 北京时间11日凌晨）

- 原设计师独立操作：login-01 8步、login-02 3步、gameplay-01 22步、gameplay-02 001—013；接续设计师独立操作：gameplay-02 014—108及gameplay-finalboss 001—011。actualType均default。152个记录含输入/点击/观察/比例与夹具切换，不等于152次点击。
- 体验覆盖：锻造扣费/切槽；天赋三系前置/修习/全返重置；灵玉槽孔/镶卸/合成/库存；境界实际突破和不足禁用；秘境首通/解锁/常规收益/耗尽扫荡；古塔首层与返回；洞府剧情回看保护存档；伙伴真实未开放状态；技能装备/自动联动；盾10874与冷却2回合、速度、退出；真实败北与同关重试；200终章首通与返回防重。详细范围见体验报告，不宣称人工全通200关或100层。
- 终章通过合法成熟构筑正常UI挑战，第6回合胜利；奖励与预览一致，内部stage201只在界面显示“主线已通关”，继续按钮禁用。最后End于15:59:44.5001643Z确认原Rules/save/PlayerPrefs/GameView及原存档字节恢复；随后Stop。
- 体验缺陷闭环：UI23-27-01勾协议清旧错误、UI23-15-02动画首帧两处符数、UI23-RESIZE-01现有home/弹窗跨比例均独立复测关闭；UI23-TEXT-01的06/09/11/25局部对比实测通过。历史静态记录的“待验”指当时阶段，最终以本段及PAGE-TRACKER为准。
- 技术：数据绑定512断言PASS（15:26:55.5014282Z），完整运行959断言PASS；最终标准16:01:02.9167986Z、长屏16:01:46.7535808Z分别26页面状态PASS，各含额外锻造前对照共27 PNG；登录16:02:34.1252403Z两比例12状态PASS且协议偏好恢复。技术图/断言不归为人工试玩。
- 当前版本：`Reference/UIRedesign20261110/qa/accepted-version.json`记录58份源码/配置/管线文件SHA、16纹理×3阶段48次SHA一致、16GUID保留及66张最终PNG哈希。旧final-version.json保留历史时间与阶段，不重写成最终验收快照。
- 如实记录：gameplay-02有4条过时/禁用导航被Review桥拒绝的操作异常，未改变Save，不作为产品缺陷，也不宣称该段Console为零；最后终章轮及最终技术结束Console错误0。
- 长屏采用固定750×1334内容居中、上下约145留边；无铺满适配/Android dp/真机触控声明。真实SMS/TapTap认证、未配置协议链接、打包/安装包/真机未验证，伙伴数值养成未开放。15装饰小字及27副标题弱对比不阻断本轮主要信息。
- 交付索引：`Reference/UIRedesign20261110/DELIVERY.md`、`EXPERIENCE-REPORT.md`、`PAGE-TRACKER.json`、`page-resource-map.json`、`experience/evidence-index.json`。

## UISTYLE-20261111：完整界面审美返工

- 用户目标：用户新图指出沉剑遗庭20关4×5深色矩形网格明显简陋、不符合游戏风格；授权所有相似页面由美术重新完整设计并出资源。
- 范围：本轮自查全部01—27页，包含此前保留的01—04；按视觉家庭具体判定结构重做、局部完善、保留主体，不一刀切。旧UI23验收为历史，当前用户的视觉否定优先。
- 状态：experience-accepted。当前本轮27/27页编辑器视觉及独立核心路线抽样通过：02/06/13/14既有独立批、18页EXPERIENCE-READY-PAGES、最后04/05/10/11/25见EXPERIENCE-FINAL-PAGES。历史055128恢复缺证保留，不以本次恢复补造。未打包/真机/正式认证；本轮不扩展玩法。
- 实际负责人：主代理/root协调，设计/root/game_designer_finish后由/root/game_designer_review接续（actualType=default，重读game_designer.toml履职）；开发、美术由主代理协调同级接续，实际agentType以其真实记录为准，不循环派发。
- 2026-11-11接续：新角色现已实际加载，当前设计`/root/game_designer_acceptance`（game_designer）、开发`/root/game_developer_finish`（game_developer）、美术`/root/art_designer_finish`（art_designer）。此前default/worker履职记录保留为历史，不能倒填成当时已注册。
- 第一优先02：可滚动遗迹路径保留20关、普通/精英/Boss独立轮廓、通关/当前/锁定双编码、固定选中详情与唯一主CTA，章节宝匣和20关进度整合。完整brief为Reference/UIStyleRework20261111/02-CHAPTER-BRIEF.md。
- 初审清单：结构重做15页02/05/06/07/09/10/11/12/13/14/19/23/24/25/26；局部完善6页08/18/20/21/22/27；保留主体6页01/03/04/15/16/17。27张既有最终运行截图及用户图已静态逐张检查，当前不是本轮新实现试玩。
- 美术方式：指定网页Image 2.6，本次实际模型由美术观测；先完整含字概念，设计师给出通过/返工与具体图证，再拆素材。02首批ResourceCache/UIStyleRework20261111-Chapter-r01；真实参考图必须实际附件上传并记录SHA/证据。不能只给无字背景让开发继续套旧卡片。
- 玩法与数据边界：每章20关、天赋24节点/三系/前置、12装备槽/双孔/4类6级灵玉等保留现配置；文字/奖励/状态由Config/Rules/Save绑定。布局可重排/滚动/收敛重复动作；不加新天赋互斥、新槽位或伙伴养成。
- 视觉验收：完整概念与最终标准/长屏运行图逐项核对视觉重心、层级、节点/状态符号、真实尺寸字体、密度与主动作；若实现回到同款矩形卡片堆叠，即使功能通过也返工。保持数据即时刷新与隔离存档恢复的独立技术/体验验收。
- 环境：Unity实例gxdl@d0106ad3a0b45359，项目G:/demos/gxdl，2022.3.62f3c1，GxdlMain；设计师已核验Stop/idle，未为初审进入Play或改变存档。需要新运行证据时采用Review隔离夹具并End恢复后明确交接。
- 文件归属：设计维护Design/及Reference/UIStyleRework20261111；开发代码/导入/技术验证，美术唯一缓存批次。没有回退旧资源、覆盖他人生产修改或改写旧历史日志。
- 证据与输出：Reference/UIStyleRework20261111/VISUAL-AUDIT.md、PAGE-TRACKER.json、各家庭brief、source-evidence.json；完整概念和拆分素材由美术/开发交付。用户应能看到明确前后图。
- 首屏推进：02完整概念已由设计师实际看图通过，详见CONCEPT-REVIEW-02.md；宝匣三态、锁定后段路径低亮、业务占位替换为生产必改项。750×720无字七地台环境静态通过，节点/组合/滚动接缝仍待验；当前新运行视觉仍0/27。
- 设计交接：06-TALENTS-BRIEF.md、07-GEMS-BRIEF.md、09-11-EXPLORATION-BRIEF.md、12-14-26-COMBAT-BRIEF.md、19-23-24-HANDBOOK-BRIEF.md、05-25-WORKBENCH-BRIEF.md、REFINEMENT-AND-RETAIN.md已覆盖全部27页具体布局与复用边界。开发确认06真实三系各8节点严格单链，禁止臆造分叉/互斥。设计已把Unity只读核验后的Stop状态交给/root/game_developer_rework，本轮尚未开启设计试玩夹具。
- 构建/安装包/真机：本轮未请求，不因视觉返工擅自打包发布；当前仍未验证。
- 接续设计评审：02/06完整概念已通过，13/14 HUD概念于2026-11-11实际看图通过，详见CONCEPT-REVIEW-13-14.md；原角色/敌人/场景继续复用，真实重击/狂暴只进固定警戒位，不新增战斗规则。HUD概念9项来源/证据/原图SHA复核一致；生产资产与运行独立待验。
- 02第二轮静态复查：已实际查看冻结pass02标准/长屏/拖动/10与20 Boss五图，首轮焦点、灰度、悬空线、接片和完成签修订成立；SharedStates替换像素锁及末端提示收敛仍待验。第一轮报告引用已固定到pass01，防止live证据覆盖。设计师未接管Unity，尚无新实际试玩或视觉通过声明。
- 02独立体验收口（02:44—02:51Z）：设计师在sessions/20261111-024459-532独立产生19份新状态快照，完成两比例、锁定与选择/当前分离、真拖430、15/20滚动末端、首通/重访、宝匣实领及重入防重、终章200语义；02运行视觉和实际交互通过，当前新通过数1/27。End于02:51:32.232565Z确认原Rules/Save/PlayerPrefs/GameView和存档字节恢复，随后Stop交还root。见EXPERIENCE-02.md；1次普通click误用于禁用按钮被桥拒绝，后续正确reject-click验证，不掩盖接口误用。
- 新概念：12胜利完整概念、23纸册完整样板已实际看图通过；26失败、19品质规则、24伙伴按明确状态映射复用骨架，最终运行各自待验，不能共享一个“通过”。详见CONCEPT-REVIEW-12-26.md与CONCEPT-REVIEW-19-23-24.md。CombatParts、TalentEnvironment、TalentSymbols单资产静态通过及来源补证见ASSET-REVIEW.md；当前未把素材就绪当整页通过。
- 03本轮追加实际问题STYLE-03-DUPLICATE：主调整养成/开始战斗下又有修行与养成/继续主线，重复动作及旧网格背景边缘与新章节不衔接；已交root/开发保留主体局部清理，03仍待复测。
- 06/HUD首轮运行静态审查：实际查看sessions/20261111-031704-896六张06状态图与20261111-031645-686两张HUD图。结构成立但视觉未通过：06标题压金饰、纵向连接弱、页签占位感；HUD白回合条、长屏横接缝、技能名压饰边、玩家盾信息贴边、预警重复。详见RUNTIME-REVIEW-06.md与RUNTIME-REVIEW-13-14.md。开发25/24技术断言分列；修订代码已由负责者处理，须新图复核再关闭，当前仍1/27。
- 06/HUD后续通过：返修静态复核关闭上述8项，另修真实Boss肖像错误。设计师独立session20261111-041520-731产生31份状态/截图，实际修习三系、锁定拒绝、重置取消/确认、重入、140万蛊蛛母手动护盾/冷却/消耗/狂暴、自动/×2/退出及两比例成立。04:22:10.6836513Z End验证原存档字节和Rules/PlayerPrefs/GameView恢复，Stop+Console0后交回开发。新增06/13/14通过，总计4/27。未打包/真机。
- 09完整概念已由实际game_designer查看与核验三附件/模型/源SHA，四座有身份门庭方向通过；运行修正“难度0/10”为已通关进度，聚灵两种资源分别用真实图标。复用现有庭院背景，仅请求四个无字透明门户；生产及运行未验，详CONCEPT-REVIEW-09.md。
- 05/10/11/25完整概念已实际看图与来源核验通过，全部结构返工页均已有明确完整概念或已审共享骨架。运行纠正分别包括：05明确槽位锻造加成；10真实灵玉奖励图和锁段降亮；11按真实普通巡卫/Boss层映射与完整奖励，不复制过时“章节Boss投影”；25选中/已装备分离和删除重复冷却说明。详各页CONCEPT-REVIEW文件。
- 追加资源静态/来源：03透明面板、结算双印、手册签/窗景和r02可九宫格主体、07工作台/孔座、09四门户均通过，按ASSET-REVIEW记录。Handbook r01主体中段流苏不适多高度已实际返修，旧批保留未倒填；素材通过不计整页。
- 运行中期复核：03两项返修静态关闭；18/21/22两比例静态通过，19/23/24布局成立（23签内字位置最后微调待看）；12/26背景HUD/印章偏轴已修，最后人物残帧待收；07四处对比/间距/字区/装备清晰度、08边距/说明对比仍返修。新独立体验通过仍4/27，详PAGE-TRACKER与RUNTIME-REVIEW各文件，自动断言和看图未计人工试玩。
- 接续实际角色：设计/root/game_designer_closure（game_designer）、开发/root/game_developer_closure（game_developer）、美术/root/art_designer_closure（art_designer）；设计仅维护Design与本轮设计/体验记录，生产由开发负责。旧4页证据保留，不为计数重复长测试。
- 05:05—05:27Z独立体验：本次90份玩法状态/截图和最终7份正常登录本地状态/截图，新增01/03/07/08/09/12/15/16/17/18/19/20/21/22/23/24/26/27共18页通过，总22/27。两比例实际看图；真实镶/卸/合成、突破/不足禁用、秘境首胜与次数、品质规则持久化/自动停、掉落分解、鉴宝消耗/概率刷新、图鉴部位数值、重温开场/跳过存档不变、终章200六奖/通关禁用/返回防重、真实败北/同关重试与本地登录校验均有逐步状态证据。覆盖限具体抽样，不宣称人工全200关/所有槽与所有分支；详细见EXPERIENCE-READY-PAGES.md及experience-ready-pages-evidence-index.json。
- 新问题STYLE-04-RESIZE：修行总览运行时1334→1624后内容移出视口，session050549的013/019/020可重现；重入恢复不算关闭。开发已准备FitGrowthHub回调修复和1334→1624→1334→1624专用QA，须新独立体验复测。其余本批03重复动作、07对比/尺寸/间距、08边距、09标题、12/26人物残帧、23签内字压饰在新运行关闭。
- 本批恢复与交接：玩法End05:24:09.2373018Z验证原Rules/save/Prefs/GameView及原存档字节恢复；正常登录最终End05:27:01.0701594Z恢复consent/Prefs/GameView，随后Stop，Console错误/警告0，明确交开发接入最后四页。登录首次归档UTC筛选错误已如实记录，重新7步冻结后引用最终证据，旧live先备份后恢复。版本哈希记录引用开发接入前closure-backups/20261111-052746，避免拿后续新代码冒充体验版本。
- 最后四批生产资产：DifficultyNode/TowerTier/ForgeEnvironment/LoadoutAltar已实际看成品、暗亮底/拼接与附件可见证据，8参考及相关产物41项SHA一致，来源和单资产静态通过。Tower改512×200保护完整轮廓，低层在前/pitch190；Forge实际台面729需运行适配，不能假称原位置达标；05/25附件补证为生成后Edit prompt恢复，诚实区分前后。见ASSET-REVIEW.md与asset-review-source-final-four.json。未计为05/10/11/25整页通过。

- 最后收口（07:16—07:30Z）：/root/game_designer_final_play（game_designer）在唯一新session071625-157完成72份状态/PNG，05真实升级/双币/重入，10锁阶/首通/扫荡与庭院同步，11锁层/拖动/91—100边界/真实1层胜利更新，25四技能浏览与装备分离、自动开关、重入、战前和HUD一致；两比例新图逐项对照概念。04采用055128-291在05:57Z的003—008连续resize与境界往返独立证据关闭STYLE-04-RESIZE。最后新增5页，合计27/27，详EXPERIENCE-FINAL-PAGES及证据索引。
- 最终技术/版本分开计数：7入口723断言（41/13/59/39/14/24/533）为开发05:28—05:37Z结果，本次未重复运行；当前closure-final-version-qa-recovery.json SHA8fc87a84b3818fe82d28d68e9355b32184042ce54590f55df8107a833e96a247仅比旧723版本改2个Editor恢复保障文件，生产与44资产不变。结束比对106源文件/44资产及meta共298项哈希全部一致。
- 新会话恢复：071625于07:30:05.9747075Z End为RESTORED后Stop/idle，recovery-before/after除at完全相同，原8级7关存档与备份SHA56d21423815a986b2f6a3d4ed2d77ae979607d576880d17b2ac7f5f68e429e8a一致，Prefs/Rules/GameView187恢复，无reload-trigger/restore-error。Console保留1条操作者误点禁用Tower Challenge的Review guard异常，无生产动作或扣费，不能写该会话Console0。Unity已交回root。
- 历史恢复限制：旧055128在04复测后05:58:20 domain reload丢static fixture，旧ACTIVE不改写；原磁盘存档与前bak同SHA仅证明玩家数据保全，旧Prefs/GameView前值缺证。新持久checkpoint/域重载前End保护与065403小核验不能补造旧恢复。详technical/recovery-055128/handoff.txt。
- 本轮交付索引：Reference/UIStyleRework20261111/DELIVERY.md、PAGE-TRACKER.json、四份分批EXPERIENCE报告；18生产批44当前资产、11概念批分别列入production-cache-closure-index。未构建、无新包路径、未安装运行/真机/真实SMS或TapTap认证，保留固定高度页长屏留边等已知限制。

## MOTIONVFX-20261111：角色动作与原生粒子特效

- 用户目标：破封必须连贯呈现施法→符文飞出→击破古石；角色与Boss脚底浮云解决悬空；增强尤其战斗特效。用户追加明确优先Unity原生ParticleSystem。
- 授权范围：现有动作/表现/VFX、必要粒子素材、接入与自测迭代；不打包发布、不重开UI27、不改Rules/经济/掉落或战斗预计算结果。
- 状态：completed within bounded Editor scope；已修pending导致古石提前隐藏，首次/普通飞符命中与碎裂同帧，现有Spine抬臂/转腕与Home站位优化，原生ParticleSystem脚云/拖尾/冲击/盾/治疗/Boss主题已接入。保留规则与预计算结算，不重做UI27。
- 优先级：P0破封相位与命中碎裂同步；P1脚底云锚点/遮挡；P1普通攻击/技能/受击/护盾/Boss重招层次；P0生命周期/一次性结算/原存档保护。
- 验收：Reference/MotionVfx20261111/DESIGN-AND-ACCEPTANCE.md 的MV-01—MV-11；两比例、逐帧/视频、实际pointer与Rules状态、速度/取消/结算清理、ParticleSystem真实性及恢复前后。
- 负责人：设计/root/game_designer_final_play；开发复用/root/game_developer_closure；开发按需复用实际art_designer。设计拥有Design及新Reference体验文档，生产与QA由开发负责，不回退他人修改。
- 资源：指定网页Image2.6，实际上传本轮真实运行截图，记录附件可见证据/路径SHA/覆盖/实际模型；ResourceCache/MotionVfx20261111唯一批次raw/processed，pipeline导入保护meta。
- 环境：gxdl@d0106ad3a0b45359 / G:/demos/gxdl / Unity2022.3.62f3c1 / GxdlMain / Windows Editor 750×1334与750×1624。先仅Editor独立目录与有界记录入口，基线后再生产实现。
- 范围外：安装包/真机/真实认证/长期平衡及留存。UIStyle055128恢复缺证保留，不以新恢复洗白。
- 素材/来源：ParticleTextures-r01指定网页实际gpt-image-2.6-sunburst，3新真实运行附件，832²透明原图→cloud256×128/wisp128²，pipeline接入，根22来源项与150源/接入项独立哈希复核通过；保留真实Spine47骨骼，不声称生成新Spine。
- 技术：Motion Technical85+触点HUD窄回归4通过，包含预计算触点/速度/合成慢帧、215锚点边界、两Boss、取消和带盾inactive停发。合成慢帧不是性能基准；全部Boss分配公式检查不是全部人工战斗。
- 独立体验：084039-119真实pointer，56成功PNG/JSON、17段2817实时采样帧，两比例首次/普通/自动保留/跳过、四技能、200太虚残神/140蛛母、x1→x2、带盾结算/退出及回Home通过；采样峰80粒子，结算/退出0，Home仅两云。精确相位取消由技术覆盖，品质4/5额外揭示未单独人工抽中。
- 冻结/恢复：production-version SHA84063ea39d11a903df12125f186a474ec1d06fd5f23933b8c1b75df4490fa4f4，75文件与对应meta无漂移。08:52:51Z End RESTORED后Stop，before/after除at同值，原存档/备份SHA56d21423815a986b2f6a3d4ed2d77ae979607d576880d17b2ac7f5f68e429e8a。
- 异常如实保留：独立Console1次操作者点击已结算消失的Battle Speed导致Review guard，无生产回调；开发081713 RESTORE FAILED保留，下一081850 before证明原状态回归；081850 reload守卫恢复但中断录制不计最终验收；旧UIStyle055128缺证不变。
- 交付：Reference/MotionVfx20261111/DELIVERY.md、EXPERIENCE-FINAL.md、experience-final-validation.json与evidence-index。未打包、无新包路径，未安装/真机/真实认证。

## 后续待办

| 条目 | 建议目标 | 状态 |
| --- | --- | --- |
| 编辑器UI与核心循环体验 | 已纳入UI23本轮并实际完成，问题修订与独立复测见本轮证据 | completed within UI23 scope |
| 真机/正式账号/安装包验收 | 当前未请求；如后续启动，单独验证真实认证、安装、DPI与触控 | not-requested；未执行 |

## 后续迭代记录格式

复制所需字段即可，不预建空任务：

- ID / 日期 / 用户目标 / 来源与授权范围。
- 当前现状与证据 / 设计方案 / 优先级 / 验收标准。
- 负责人和实际 agent ID / 文件归属 / 资源批次 / 测试环境 / 构建平台。
- 状态：planned、implementing、technical-verified、experience-accepted、delivered；阻塞使用 blocked 并记录原因、已完成内容、下一步。
- 代码配置变更 / 技术测试 / 体验复测 / 包路径、时间和 SHA256 / 未验证项。
- 本轮结论 / 遗留问题 / 下一轮建议。

体验问题记录：问题ID、严重程度、复现步骤、实际结果、期望结果、截图/视频、建议、负责人、复测结论。只读分析、自动测试、实际试玩、安装包运行、真机验证分别说明。

## MOTIONVFX-CINEMATIC-20261111：大幅施法、下肢仙云与宽幅打击

- 用户目标：上一轮施法仍过小，云雾需包围角色/Boss下肢，打击需要修仙战斗的大气魔幻范围；继续优先Unity原生ParticleSystem。
- 状态：experience-accepted / delivered within bounded Editor scope；上一轮薄云/小幅动作结论仅保留历史，本轮三项视觉反馈已重新实现和验收，详本节最终收口。
- 设计：Reference/MotionVfxCinematic20261111/DESIGN-AND-ACCEPTANCE.md；CIN-01—07涵盖大姿态/接触同帧/下肢雾/宽幅攻击/双比例速度/清场/恢复。
- 范围：复用47骨骼Spine与现有2粒子纹理优先，普通蓄势约0.72秒、飞行约0.28秒，首次1.5释放/2.5接触/10.2总长保持；真实规则、奖励、HUD事件同步不变。不重开UI27、不打包和真机。
- 实际负责人：接续设计/root/cinematic_designer；开发/root/game_developer_closure；root负责来源和独立审核。旧设计代理恢复未回报，root已interrupt，生产改动尚未发生。
- 基线：baseline-version.json对75文件核验仅Editor Cinematic入口不同，生产与上一轮冻结版相同；旧084039对照可用，新093824普通/首次最小实录补充。
- Unity：gxdl@d0106ad3a0b45359 / G:/demos/gxdl /2022.3.62f3c1；串行交接，所有试玩隔离存档，结束校验恢复。

- 用户最新追加（本轮进行中）：动作技术路线开放，允许帧动画替代Spine；自然肩肘腕、无异常扭曲/折断及完整衣袖优先。开发需检查大动作中间帧和恢复，若现rig无法自然完成则调美术按真实运行截图附件生成动作序列帧，并保证混合切换/手脚锚点连续；粒子仍优先Unity原生。

- 首版中间帧返工：094412普通003/0017—0019确认袖口/前臂背景间隙，CIN-01不通过；已派开发实际调用美术做完整角色大施法8姿态序列帧，普通/首次可共用，保留自然成熟动作。用户允许攻击角色与握持剑同帧生成，剑气/云/冲击继续独立原生粒子。不是假定所有Spine都不可用，而是本次具体大动作已出现变形需换路线。

- 美术实际派发：开发followup /root/art_designer_closure，缓存ResourceCache/MotionVfxCinematic20261111-UnsealFrames-r01，request.json已含真实Home/断肘负例/095248新战斗三参考SHA；目标16连续帧，8为主姿态节点。当前art-requested、未生成/接入，不提前记就绪。
- 云/战斗首版静态修订：095248-168/005帧0000/0028/0088/0175实际查看，三高度云连续承托下肢，宽剑气/紫色冲击范围增大且HUD可读，方向可用；仍待最终动作资源、独立运行/速度/清场验收。

- 新施法美术art-ready：UnsealFrames-r01两次实际Image2.6 sunburst/2048×1536/透明PNG，三真实运行附件+后次额外原A表作连续性参考；固定裁16张512×768（15独特+末00闭环），release8、实际掌脚锚点齐。设计已实看暗亮整序、锚点图和两次Prompt证据，静态通过；工程与独立体验pending。

- 新帧首轮实装：100802-930显示整身序列替代大幅破封，抬臂/推掌肩肘完整，三层脚云与宽战斗粒子继续使用原生PS；原有自然Spine待机/成熟战斗保留。首拍冷加载使首采样直接frame2，开发补Home预热和播放起点帧钟后重验；100802不作最终时序通过。末帧回待机约10—15像素头脚差已提交正常速度复查，最终体验尚未完成。

- 最终收口：新Home整身16帧/release8替代断肘首版，统一真实鞋底注册与比例，预热后从00开始；保留自然Spine待机/战斗。三高度下肢云、宽气击/御剑/重招与自然尾波均为本轮实际完成。用户偏好已入GAME-DESIGN：后续新挥剑帧人物和手持剑同帧生产，外部剑气/命中独立；本轮没有新增挥剑动作帧。
- 技术：101756-824于10:18:25Z最终125 PASS/RESTORED，101213-871四项HUD PASS；后者之后只改Home注册。技术/美术/独立体验分别记录，不合并冒称人工测试数。
- 独立体验：设计/root/cinematic_designer在102210-741真实pointer完成37份状态PNG/JSON、15段1764张实时采样，普通/首次/长屏自动保留/真实Skip、1334御剑×1含普通气击与重招、1624玄甲盾×2、带盾结算/再入退出/返Home。CIN-01—07按所录范围通过，普通全部16姿态与Full关键相邻过渡实际看图，时间轴和限制详EXPERIENCE-FINAL；不冒称人眼播放连续视频。
- 清场/范围：两个结算与退出整段0原生PS/粒子，返Home仅2云；采样峰232，不是移动性能。衣摆/发丝回旧待机仍有细节轮廓切换，头脚比例稳定；Home长屏留边。未重跑全UI、全技能/Boss，未打包/安装/真机/真实认证。
- 冻结/恢复：production-version SHA4b1778922f01627432295fd240d3c509f6fee45cb6a9c9441d7f4fbbd5171124，93文件及对应meta无漂移，root核7业务文件未改。10:31:47.1752410Z End RESTORED后Stop/idle，before/after除at全等，原Save SHA56d21423815a986b2f6a3d4ed2d77ae979607d576880d17b2ac7f5f68e429e8a，Prefs/GameView187恢复，独立Console错误/警告0，无reload-trigger/restore-error。Unity明确交回root。
- 交付：Reference/MotionVfxCinematic20261111/DELIVERY.md、EXPERIENCE-FINAL.md、experience-final-validation.json、FINAL-PREVIEW.png；首版失败证据不覆盖，技术报告和root最终审计分别引用。

## HUD-REWORK-20261111：Home/战斗五区轻量重设计

- 用户目标/授权：本轮用户否定任务板与附图5处厚重HUD，要求参考其他游戏，任务可无底板、彩色文字和下划线；明确授权设计、出图、实现和自测，不需再确认。
- 状态：experience-accepted / delivered within bounded Editor scope。范围仅Home身份货币、破封组、主线追踪，以及战斗上部导航/Boss、下部玩家/技能；不重开全部UI，不打包（build=not-requested）。
- 负责人：原设计/root/cinematic_designer已中断，2026-11-11由/root/hud_designer_acceptance接替；开发复用/root/game_developer_closure，概念美术/root/art_designer_closure，最终六件无字组件由root协调/root/hud_art_parts实际生产。设计与本轮Reference归设计，代码/QA/Assets归开发，ResourceCache归美术；不回退他人修改，Unity串行交接。
- 依据：Reference/HudRework20261111/DESIGN-AND-ACCEPTANCE.md与user-redlines.png；root实际浏览FFXIV任务/HUD及剑网3历史官方任务图，SOURCE-NOTES区分真实观察与本项目下划线要求。
- 设计目标：任务去厚纸板且整区透明可点；轻身份/货币组、唯一强破封动作、薄Boss血盾、紧凑技能自动组，375宽可读。先两张完整概念经设计/root审，再拆无字共享小组件并pipeline接入。
- 已核现状：93生产文件仍匹配CIN冻结，可用102210-741干净整页作同版参考（不冒称新录）；Header/破封/任务集中GuxuHome，战斗集中GuxuCombatView。Home保留设置关闭auto但背后文字未即时刷、任务标题硬编码纳入本轮修正；不改Rules公式。
- 验收HUD-01—08：来源、视觉、真实绑定、普通/禁用/费用不足/自动/任务阶段、血盾技能/速度/退出重入、两比例与恢复分别通过；以本轮新技术与真实体验为据，旧CIN通过不抵消本轮审美要求。
- 概念审查：接替设计师实际查看Home/Battle的375宽概念和用户红框，两页方向通过，允许最小6个无字组件生产；root另有独立审查和23项来源哈希复核。详DESIGNER-CONCEPT-REVIEW.md。完成态采用与Adventure去向一致的“重访遗域 ›”；未完成态用“前往真实区域”与当前目标/关卡，不从概念新增规则。实际代码已有半血狂暴机制，真实mechanic提示保留。概念通过不代表资源或运行通过。
- 现有窄技术修复：11:07:59Z显示逻辑15项PASS并恢复，仅覆盖自动保留刷新和已展示事件累计，不代表新布局完成。独立体验仅围绕HUD-01—08，不重复无关旧125项检查；明确开发交回Unity后开始。
- 最终接入/技术：六无字组件经pipeline导入并核尺寸/九宫格/透明/引用；最终113857-494布局77PASS、113945-772显示累计15PASS，均恢复。修正技能生效时冷却更新滞后、HP首字贴端帽，保留初次失败记录。源码冻结f5fc6884551e58f0ed524e634ede39cddad1571f0b8137c6056768738f9ff754。
- 独立体验：114157-466真实pointer完成47份状态PNG/JSON、10段525采样帧；两比例、任务真实去向、破封/分解装备/自动保留/零符、御剑手动与自动/×1×2/玄甲盾/结算与提前退出重入通过。405个战斗采样HUD与显示统计一致；042/0007—0008盾0→20052与冷却同帧刷新。FINAL-PREVIEW及四375预览由设计/root实际看图通过。
- 恢复/日志：11:48:47.9743943Z End RESTORED后Stop/idle，原Lv8/stage7、Save SHA56d214…429e8a、Prefs和GameView187恢复；102文件+100meta无漂移。保留1条结算后尝试点已消失退出按钮的Review ElementAt异常，随后039/043提前退出复测通过；无其他error/warning，不声称Console0。
- 交付：Reference/HudRework20261111/DELIVERY.md、EXPERIENCE-FINAL.md、experience-final-validation.json、FINAL-PREVIEW.png；根侧来源/生产/最终审计分别记录。无包、安装/真机、正式认证、全27页或长期平衡验证；Home既有长屏居中留边保留，无本轮未关闭生产问题，不自动启动下一轮。

## PHONE-TEST-APK-20261111：指定手机号真机测试包

- 用户授权：手机13527645605、验证码123456成功登录并打包APK；本轮以独立测试包实现，不将固定凭据带入正式发布认证。
- 负责人：主会话/root协调与独立核验，开发程序员/root/phone_test_apk实现、技术自测、构建和模拟器运行。范围限账号测试分支/构建/交付，不改玩法、美术或经济规则。
- 已接入：仅GXDL_PHONE_TEST一次性构建定义、Development模式、专用包名com.localrebuild.guxudalu.phonetest共同满足才启用固定凭据；正常发布保留配置预检与真实认证。测试账号稳定隔离，不要求先发送短信，不调用短信或实名SDK；界面明确测试状态。
- 技术自测：20:06:56+08:00 PASS ALL，错号错码、真实输入框/按钮、Loading→开场跳过→Home、退出重登、后台恢复与存档隔离通过，测试存档文件集合/字节及观看标记恢复。见Reference/PhoneTestApk20261111-2010/phone-test-qa.txt；首轮点击时序失败记录保留。
- 构建：独立快照Assets 1050文件逐一SHA256核对，Unity2022.3.62f3c1 Android IL2CPP/ARM64+ARMv7，20:23:59+08:00 BuildReport Succeeded，0错误/1条无图形模式探针警告；签名v2核验通过。
- 产物：G:/demos/gxdl/Builds/Android/GuxuDalu-0.1.3-PhoneTest.apk；409887612字节；SHA256 FC67F55C167472E402E842C09AA6AC08BC507118912783530D816D0D4058EAD4。BuildReport总bytes包含其他构建产物，不作为APK大小。
- 安装运行：现有Android模拟器安装启动、实际手机号/错码拒绝、正确码→Loading→开场→跳过后Home已产生截图；根侧独立查看wrong-code-confirmed、loading、opening、home-after-skip并核APK哈希/ZIP架构。首张wrong-code.png为空输入，不计错码用例。实体手机、真实短信/实名认证及移动性能未验证。
- 证据：Reference/PhoneTestApk20261111-2010；完整原生构建日志、BuildReport、签名、快照哈希、编辑器恢复及模拟器截图分别保留。安装包已交付路径，使用范围为测试包，非正式发布包。

## GROWTH-REWARD-20261111：成长曲线与双倍奖励

- 用户目标：协调所有已开放养成与主线/副本难度、收益和提升节奏，实际试玩并修复有证据的UI问题；当前最新决定为保留广告占位按钮，点击直接领取双倍，不接SDK/不模拟视频。
- 状态：experience-accepted / delivered within bounded Editor scope。设计 `/root/balance_reward_designer`；实际开发 `/root/balance_reward_designer/growth_reward_dev`；root独立审查。目标Editor竖屏与Android兼容运行逻辑；build=not-requested。
- 范围：100境界/20封灵树、15档12槽装备、锻造/24天赋/灵玉/4技能，当前200主线/40资源副本/100塔；先真实规则基线和可获得资源模拟，再针对卡点调参，不盲调一个Power乘数。
- 双倍覆盖：主线通关基础奖励、章节任务宝匣、资源副本通关/扫荡、古塔首次奖励；基础照常到账，按钮一次补原快照一份，保存来源/ID/领取状态，失败重复重入不多发，不重复首通/进度/日次数。不新建未存在的任务系统。
- 优先级：P0自然经济/存档和奖励幂等；P1成长可感知及Boss/普通关节奏；P1真实UI刷新和双比例；P2无证据外观建议进待办。
- 设计及可观察验收：Reference/GrowthBalance20261111/DESIGN-AND-ACCEPTANCE.md GB-01—07；技术/模拟由开发，真实新手及可获得中后段抽样由设计师实际交互。结果分模拟/体验/构建设备，不冒称全真人长周期已测。
- 当前基线：已核最新PhoneTest分支仍在；Unity2022.3.62f3c1、G:/demos/gxdl、GxdlMain。旧Review new含测试资源，本轮须真默认新手；Power不计词条/技能，当前缺陷不可固化为目标。
- 文件归属：Design和体验报告归设计；Assets/配置/QA及必要资源接入归开发。证据根 Reference/GrowthBalance20261111，修改前备份当前文件，不覆盖其他工作。
- 最终实现：境界关口平滑、鉴宝20级递增品质/成本重排、主线与副本真实规则配装校准、塔新层跟随主线且已过层保留。旧鉴宝13级起100%橙改为13级29%/20级74%，影响未来掉落，既有装备不变。保留基础Power并统一名称；词条前后值与24场真实战前抽样补足机制评价，不承诺必胜。
- 最终模拟：三掉落种子与独立战斗评估组；同日常规/有限操作202次主线、414破封、318总战斗通200，全双倍200/400/312。完全不养成停5、仅装备境界同日停25；分日明记实际日上限和日期，资源按来源/用途闭账。详simulation四组r03；不是人工200关通关或耗时/留存结论。
- 技术与体验分开：规则85、两比例UI12、停止修复25、刷新/引导55项分别通过；Unity/.NET256组一致。独立实际默认新手失败/换装/突破、1玄铁副本+2锻造通6，中段天赋/技能、后段灵玉/全双倍160/章节箱/塔零收益通过，31项实际记录复核通过；3个真实问题已修并复测，见EXPERIENCE-FINAL。
- 冻结/恢复：production-freeze-r03 SHA DEBE021B92C612E6DA4ACC442AAC2A8A401497D6B35AC884F81549036878A706；233文件和既有.meta/PhoneTest保护边界匹配。8个会话各自RESTORED，最后13:50:22Z End+Stop；root13:52:43Z保护恢复本轮最初Save56d214…429e8a，Prefs/账号范围/GameView9保持。root-final-audit PASS；此后不再Play。
- 交付：Reference/GrowthBalance20261111/DELIVERY.md、EXPERIENCE-FINAL.md、experience-validation.json、FINAL-PREVIEW.png和preview-manifest.json。无新美术/包/安装/真机或真人长期留存结论；当前按钮即领符合用户决定，SDK未来未请求。此前PhoneTest APK不包含本轮改动；本轮无未关闭问题，不自动开下一轮。

## EXPERIENCE-ACCOUNTS-20261112：新手／中级／高级体验账号

- 用户目标：创建可实际登录体验的三个成长阶段账号，装备等级、战力、通关、锻造等均符合正常游戏可达数据，保留后续游玩进度。
- 状态：implementing。主会话/root协调；设计/root/experience_accounts负责阶段与可达性/体验文档；开发/root/phone_test_apk负责生成/接入/技术测试及新测试APK，不回退其他会话修改。
- 当前目标：新手真实默认新档待挑战1关/已通0关，首次播放开场；中级/高级待挑战80/160关、已通79/159。中高档等级、12槽装备、锻造、天赋灵玉、资源和基础战力由最新生产规则真实回放得出，不硬填战力；主动领取当前可用奖励加倍，避免初次登录积压大量未领历史，明确该合法策略不代表真人平均曲线。
- 依据/验收：Reference/ExperienceAccounts20261112-r01/DESIGN-AND-ACCEPTANCE.md EA-01—07；默认40符300尘、种子42、每章一个模拟日、实际战斗/经济闭账。禁止调用旧调参模式，正式经济与认证不变。
- 范围：测试存档/登录/初始化隔离/新测试APK；不新增美术、不重调平衡。登录形式等待用户可选回复，规则生成先进行。当前MCP工具不可用，编译/生成可用.NET与隔离Unity batch，真实运行通过ADB模拟器另列；实体手机不提前宣称。
- 用户登录方式补充已落实为设计约束：手机号验证内容不变，同时支持账号密码登录；三个体验号使用gxdl_new/GxdlNew123!、gxdl_mid/GxdlMid123!、gxdl_high/GxdlHigh123!，仅该测试包。旧13527645605/123456手机测试身份与存档保持，真实手机验证不改，新增账号各自独立scope。
- 用户最新纠正覆盖早先第6关新手目标：gxdl_new必须真实默认新档从0通关开始，Lv1/初始装备和40符300尘/零锻造天赋玉/无奖励历史，不执行模拟动作，不预写OpeningSeen或FirstUnseal；新scope确保旧手机号标记不影响，首次登录Loading后播放开场，可主动跳过，后续体验进度照常保存。中级待80、高级待160保持。
- 数据静态验收：新手Lv1/基础1462/通0/锻造0；中级Lv52/基础55008/通79/锻造总142；高级Lv84/基础107272/通159/锻造总256。中高使用真实即时加倍的固定种子42第4/8模拟日轨迹；设计师独立累加30资源delta与3档实际JSON完全匹配，8源SHA/3档SHA匹配。首版报告可变数组引用污染已修复，实际JSON未污染；完整字段表与限制见DATA-REVIEW.md、designer-data-audit.json。当前只是数据通过，真实登录/安装/体验验收仍进行中。
- 用户追加强调副本通关/解锁/任务匹配：EA-02扩展为生产CanEnter/RequiredProgress/CanClaimChapter的逐档全矩阵，包括主线firstClears、10章节箱/任务文案、4类40难度已通/可入/可扫荡/当日次数、100塔层已通/下一层门槛；中高真实打开章节任务/副本/塔抽样。当前没有独立每日任务系统，不新增虚构任务标记。该追加在本轮验收范围内。
- 副本体验适配决定：中高达标当日四类次数均已消耗，初始体验改为“达标后次日首次登录”；各自快照深拷贝调用生产RefreshDaily，成长日4/8→登录日5/9，仅rewardDay/dungeonClaims变化，资源/装备/通关完全保持。首次导入映射实际日，重登不刷新，正常跨日照原规则。必须同步新JSON、全解锁矩阵及最终APK；该合法日切改善测试可操作性，不给测试号注资。

### EXPERIENCE-ACCOUNTS-20261112 交付范围更新

- 用户最新指令：生成APK即可停止测试。2026-11-12已停止后续测试和设计体验，不继续开展三个账号的安装包交互验收。
- 最终APK已生成：G:/demos/gxdl/Builds/Android/GuxuDalu-0.1.4-ExperienceAccounts.apk；409983168字节；SHA256 D82C2B4E484E52C87406AF54F3B9D7BE43B42BDC794105810C1DD38093FD4183；BuildReport Succeeded/0错误/0警告，v2签名有效，versionCode5。
- 已有验证仅按实际范围保留：真实生产规则生成、.NET首登持久化和账号隔离、完整解锁矩阵、源码保护及APK签名/产物核验。APK已在模拟器覆盖安装并启动到登录页；未输入体验账号、未进行本轮三档APK交互验收，未做实体手机验证。
- 新手是默认零进度并沿现有首次开场规则；中高级为正常成长后的次日初始状态。手机号发送/登录代码逐字保持原样；三体验账号密码仅专用测试包可用。原手机号存档和Prefs按备份收尾恢复。
- 设计师未操作设备，无设计试玩通过结论。旧18:26静态数据审计为日切前记录，日切后采用开发18:35规则矩阵及全字段不变断言；未将旧设计审计冒充最终日切验收。

## UNSEAL-VIDEO-20261112：镜像视频动作与取消首破封引导

- 用户已确认执行：镜像参考视频为朝右对古石，连续大幅送符、透明资源清理与待机衔接；首次破封去专属引导/长演出，使用同一普通流程。登录开场保留。
- 状态：experience-accepted / delivered within bounded Editor scope。设计/root/unseal_video_designer；开发/root/unseal_video_designer/unseal_video_dev；美术由开发按角色链派发。Design/体验归设计，Assets/导入/QA归开发，缓存归美术；不得回退其他修改。
- 证据Reference/UnsealVideo20261112-r01，缓存ResourceCache/UnsealVideo20261112-r01；DESIGN-AND-ACCEPTANCE.md定义UV-01—07，root-baseline保留当前712文件与存档hash。最新ExperienceAccounts0.1.4实现受保护。
- 优先级：P0真实扣符/一次掉落/首破封行为一致；P1动作自然与镜像方向、手符接触、同源待机；P1绿幕/异常色清理、两比例、清场和存档恢复。
- 目标Editor实际运行及Android兼容代码，build=not-requested。当前MCP工具缺失，开发核可用运行入口；未实际运行前不标体验通过。仅本轮相关回归，不重跑200关或其他页面。
- 最终实现：用户视频水平镜像/绿幕清理，57张512×768连续透明帧，24fps、frame16/0.667秒离手，2.333秒末帧、普通演出约2.45秒；Home同源待机，独立128²符纸/96²显示，原生粒子云雾/拖尾/冲击。首次10.2秒专属演出及入口取消，普通首次完成仍写兼容key以保留仅一次首武器，第二次恢复正常随机槽；登录开场与战斗角色保持。
- 美术与布局返工：早期紫色鞋块/下摆碎片及错误矩形擦除导致腿缺口均经暗浅底审查修正；实际Play发现蓄势手压在左入口下、前伸穿石，改Home527显示高/固定脚位/人物左20/石右35，HUD不挪。最终375宽和12姿态两组由设计/root实际看图通过；源事实明确user-provided-video，不伪填Image2.6。
- 技术：带图形batch Unity2022.3.62f3c1、GxdlMain真实Play，123项运行断言、5项来源管线校验通过；57帧ASTC6×6、无ReadWrite/无mipmap，Editor纹理44,865,384字节，Android块存储估算10,039,296字节，旧16帧加载0。不是设备峰值/帧率结论。
- 独立体验：session20261112-130039-493，实际EventSystem pointer点击首次1334/后续1624、装备/分解、自动中途停止、修行返回与待机；首次40→39/slot0、第二次39→38/slot6、结束约2.46/2.49秒，停止后35符/5次/同一pending稳定。19项结果复核PASS；两次错误按钮名属于设计师桥操作，纠正并复测，未宣称零异常。长屏保持既有居中留边，非原生窗口/真机体验。
- 恢复/保护：13:05:42Z End+Stop恢复、13:05:48Z桥关闭；root13:06:27Z严格比对仅空rewardReceipts差异后恢复最初56D214…429E8A。root-final-audit确认834冻结文件、既有meta及两份原存档全匹配；13:07:34Z结束本轮专用PID98756恢复最初无gxdl进程，两档再次核对。之后不再Play。
- 交付：Reference/UnsealVideo20261112-r01/DELIVERY.md、EXPERIENCE-FINAL.md、TECHNICAL-DELIVERY.md、experience-validation.json、FINAL-PREVIEW.png。美术/接入/技术/Editor独立验收已完成；未生成APK、未安装或真机测试，先前0.1.4包不含本轮改动；不扩全游戏/不自动下一轮。

## UNSEAL-ORIGINAL-HERO-20261113：保留原角色，只参考视频动作

- 用户纠正“只是参考动作不换角色”，直接授权修正；上一轮视频人物替换被否定，旧技术历史保留但不抵销用户反馈。状态partial-complete / new-motion-blocked：原身份恢复完成，视频宽幅动作尚未完成。
- 设计/root/unseal_video_designer负责Design/实际体验，原开发/root/unseal_video_designer/unseal_video_dev负责代码/导入/QA，原美术沿角色链负责缓存。新证据Reference/UnsealOriginalHero20261113-r01，缓存同名；root-baseline由根维护，开发先保护真实原档/Prefs再Play。
- P0恢复原角色脸/发冠发带/白金青绿袍/护腕靴/比例；P1自然宽幅动作与原待机连续，原生粒子与掌脚锚点准确；保留已正确取消首引导及首武器/扣符结算。保护今日动作库和其他最新代码，不整文件退旧。
- 先核旧16帧与新动作库；现已实际看原home-hero及旧00/08，身份匹配但08是竖直抬掌，仍需判断足够动作姿态。必要新图需指定网页实际Image2.6、真实原角色/镜像动作附件，不能再抠视频人物。HERO-IDENTITY-ANCHOR.png/manifest固定原身份。
- DESIGN-AND-ACCEPTANCE.md定义OH-01—07：身份、发力、来源规格、符石同步、玩法、两比例实际交互、最终精确恢复。目标Editor与Android兼容，build=not-requested；不扩大其他UI/战斗/成长、不以旧123项冒充新测。
- 可行修正已完成：原16帧恢复Home待机/施法/收势，OriginalHero元数据明确interim；Home人物右移40至-25让原宽袍完整。首次普通流程、首武器/扣符与奖励保持，旧视频人物57PNG/57meta/JSON/meta共116文件逐SHA备份后移出Assets，只留独立符纸。保护现有动作库及其他最新代码。
- 必要技术17项PASS；最终022042-853的1334首次/1624自动中停与两比例图审通过。设计独立022348-023长屏真实pointer破封40→39/slot0、2.081秒样本结束、装备300→320尘/pending清除、原待机按钮恢复；不将旧抬掌视作新宽甩通过。375并排预览RESTORED-HERO-PREVIEW.png已实看。
- 生图阻塞：指定Playground两个原页/一次正常刷新/新页均白屏，无模型/上传入口；modelObserved=null、uploaded=false、generated=false。五份原角色/历史运行/镜像动作本地参考与prompt备好，raw/processed空，缓存receipt blocked；没有替换服务。OH-02新动作待页面恢复后继续，整轮不标experience-accepted。
- 收尾：02:24:35Z End/Stop、02:25:02Z桥关闭；两原档SHA56D214…429E8A/D26661…8F64B、Prefs/scope/GameView匹配。02:25:39Z精确核项目命令行后退出本轮专用86264并复核两档，见designer-recovery-check.json/designer-editor-shutdown.json；之后不再Play。生产freeze DCBEC073…C59，root只读复核。
- 交付Reference/UnsealOriginalHero20261113-r01/DELIVERY.md、EXPERIENCE-RESTORATION.md、TECHNICAL-RESTORATION.md。无APK/安装/真机/性能验证，剩余仅原身份视频动作迁移及其新验收，不自动扩游戏。

## UNSEAL-ORIGINAL-HERO-20261116：原角色视频动作迁移续作

- 用户要求：修改角色动作，视频只参考动作，不更换角色；无需重复确认。状态 implementing。
- 负责人：设计 /root/original_hero_motion_20261116；开发 /root/original_hero_motion_20261116/original_motion_dev；美术由开发调用，root独立关键姿态目视。
- 现状：20261113仅恢复原身份与旧16帧，宽幅视频动作仍未完成，不能以旧恢复或调速交付。
- 目标：保持原Home角色脸冠发袍/比例，参考镜像视频回身蓄势、宽弧甩臂向右送符、指向与衣发余势后收势；先4关键姿态通过再补帧/接入，手符接触同步与首引导取消保持。
- 优先级：P0身份/存档/真实结算；P1幅度自然、手臂连续、两比例与375宽；P1实际Image2.6/真实Prompt附件来源。
- 边界：Design/体验归设计，Assets/配置/QA/导入归开发，美术仅缓存；不回退library/attack_combo/成长奖励体验账号，不打包。Unity单owner、真实当前存档备份恢复。
- 证据与可观察门槛：Reference/UnsealOriginalHero20261116-r01/DESIGN-AND-ACCEPTANCE.md OM-01—07；ResourceCache同名；root-baseline归root。
- 本轮收口：blocked。角色代理曾受usage limit中断，恢复后root接管指定网页；最终因浏览器识别限制停止操作，没有本轮可核模型/附件/生成产物。生产代码和资源0修改、Unity0操作，无本轮新技术/体验通过，不重复使用旧恢复结果。两实际原档只读备份核验，无存档写入；未打包。

### 2026-11-16 用户授权接续（原角色动作，Chrome）

- 状态：implementing；历史blocked记录保留。设计 /root/original_hero_motion_continue，开发 /root/original_hero_motion_continue/motion_dev_resume；新证据写Reference/UnsealOriginalHero20261116-r01/resume-20261116，不覆盖历史。
- 继续OM-01—07：指定Chrome Images Playground实际Image 2.6，原角色与镜像动作真实附件，四关键姿态内部审查后补帧/接入；只参考动作，原角色身份不变，不打包。
- 浏览器交开发链美术单owner；新资产就绪前不Play，技术结束交设计实际体验；最终精确恢复存档/Prefs/编辑器。


### 2026-11-16 本次接续收口：新候选已生成，接入仍阻塞

- 状态：blocked / art-candidates-only。实际角色设计 /root/original_hero_motion_continue、开发 /root/original_hero_motion_continue/motion_dev_resume、美术 /root/original_hero_motion_continue/motion_dev_resume/motion_art_resume。
- 指定Chrome Playground恢复可用，实际gpt-image-2.6-sunburst及原身份/真实Home/镜像动作附件均有页面、AX与SHA来源证据；r02/r03四姿态、r04/r05单蓄势已生成下载，原角色身份保留。
- 设计/root实际逐批审图：r02/03蓄势与送符换臂且送符手越格；r04同一近侧右臂正确但仍竖掌，仅可作中间姿态；r05幅度变大却仍远侧臂，不能与近侧送符拼成连续动作。关键姿态未整体通过，未补连续帧、未接入。
- 透明勘误：raw工具预览的灰雾是alpha0隐藏RGB，实际暗浅底合成干净；r02/03/04 receipt及设计审查已更正，不需要清边损伤衣发。
- r06根因策略：固定相机不锁躯干，允许原角色胸肩转前3/4，原hero.png胸襟参考与关节示意真实附加。浏览器恢复后先核History无r06，再重附5图/参数且仅提交一次，0s及1m7s见生成中；结果未下载/未审，receipt=submitted-result-unverified。
- 用户明确授权“允许，用原生方式继续 Chrome”，此授权保留。但后续原生Computer Use因无法可靠确认当前Windows浏览器URL以实施策略而强制stop work/send final，故停止；这不是自动审批拒绝，也不证明生图失败。确切原文/调用见r06/evidence/browser-stop.txt。
- 本次生产代码/Assets资源0修改，Unity0操作，运行技术QA/独立体验均未开展，未打包。开发核root-resume-baseline679项SHA零漂移；两实际原档与root最初值的只读核验见technical交付/根侧核验。
- 交付Reference/UnsealOriginalHero20261116-r01/resume-20261116/DELIVERY.md及KEYPOSE-REVIEW-01—04.md、SOURCE-REVIEW.md。下一次先查已提交r06结果，不能重复生成；同臂/身份/自然关键姿态审过后再补帧/接入/新运行验收。

## ICON-125-20261116：参考图风格的图标与道具UI

- 用户明确要求参考效果截图的风格同时设计图标和UI，最终图标统一125×125；美术产出后由用户指定requirement_developer替换。本任务不采用其外部工单流程，仅G:/demos/gxdl。
- 状态 implementing；设计/root/icon_redesign_125，美术/icon_art，实际开发/icon_impl（requirement_developer，调用成功）。本轮不推进旧动作r06、不打包。
- 范围：12装备/7资源/24灵玉共43业务图标，旧41frame核复用；共享品质格及背包、装备详情、奖励/灵玉道具呈现。导航技能角色场景不扩展。用户截图实物材质、暗灰槽底、薄圆角边框和紧凑层次作为方向，不能只缩放旧图。
- 设计/可观察验收见Reference/IconRedesign125-20261116-r01/DESIGN-AND-ACCEPTANCE.md I125-01—06；真实动态数量、原五品级色/状态保持，禁止照搬参考不存在的丹药碎片系统。美术指定Playground实际Image2.6并真实上传用户图/本游戏截图，先概念后无字125生产资源。
- 当前无新资源/生产修改/Unity运行，源与体验分别待验收，root-baseline归root。

### ICON-125 本轮前检更新

- 精确atlas盘点：43业务图标，41frame仅历史空框生产未引用；实际品质框由quality-1..5/quality-atlas提供，因此制作43实物+5品质框+共享暗槽，不制作41重复空框。UI覆盖共享GearCard、背包、灵玉、锻造槽与奖励格；既有状态语义保持。
- 指定Chrome连接本轮实际恢复，但两个既有Playground标签均authentication token invalidated，需要用户正常重登。无模型/Prompt入口，modelObserved=null、uploaded=false、generation=false；美术停止在handoff，不操作凭据或旧动作r06。证据缓存evidence/playground-auth-invalid.png及txt。
- root内部已审通过设计规格（不是概念/美术通过）。当前生产和Unity仍0修改，先整理可审输入，状态partial-preparation / blocked-auth。

### ICON-125 本轮阶段交付

- 状态 partial-preparation / blocked-auth。设计规格、43真实keys映射、49规划资源（43物品+5框+1暗底）、共享UI状态规格、3份可上传参考SHA与概念/生产Prompt已就绪。
- 指定Chrome本轮实际可连接，Playground两标签token invalidated需用户正常重登；尚无模型/Prompt入口，未上传或生成，无art-ready概念/生产资源。
- 生产代码/Assets/Unity/存档0修改，无本轮技术/体验通过，无APK。详Reference/IconRedesign125-20261116-r01/DELIVERY.md；缓存receipt=blocked。原动作r06未碰。

### ICON-125 用户授权继续

- 用户现要求继续，本轮重开implementing，保留上述登录阻塞历史。设计重新唤醒原icon_art，唯一网页持有者核当前登录/model；恢复即沿既有参考/Prompt生成完整UI概念和代表图，再生产43+5+1的125资源。
- 新美术ready前不修改Assets或启动Play，不重新全盘盘点；旧动作r06不操作。目标与I125-01—06保持，不打包。

### ICON-125 新美术进展（本次继续）

- 登录已实际恢复；美术在指定Playground实际gpt-image-2.6-sunburst上传用户效果图+历史真实背包/灵玉截图，生成r02完整概念。设计/root审结构通过，实物荧光糖果感提出返工，正式分组压金并改写实材料。
- 正式r03装备12、r04资源7、r05红绿灵玉12、r06蓝紫灵玉12，均125透明单图；设计与root实际看原尺寸暗浅底/合成通过，43实物齐。来源/附件/下载/裁切SHA由各receipt/processing记录，详ART-REVIEW.md。
- r07五品质框+暗底/弹窗面板生产中。尚无Assets导入或运行验收，不能将美术通过视为运行通过。开发原14文件/13meta及84子Sprite身份已备份，最终49独特格125，7×7/903²含2像素padding、90entry保兼容名方案通过。

### ICON-125 美术就绪/接入实施

- r07五品质框与暗槽125、独立面板512已设计/root实际合成看图通过；全部49张125+panel共50文件就绪，r01/delivery-index.json提供r03—07来源SHA与裁切索引。
- 美术已停生图，receipt art-ready/integration pending；原需求开发者icon_impl已获得导入/最小UI实现授权，按唯一903² atlas保GUID/旧sprite身份及独立panel接入，避免49闲置单图冗余。
- 技术与体验尚待本轮运行；Unity由开发单owner，编译/导入/QA后交设计，不打包。

### ICON-125 本轮交付收口（2026-11-16）

- 状态：delivered within bounded Editor scope。r03—07全部49个125切片与512面板已通过美术，指定Image2.6及真实图片附件来源留存；唯一903²图集接入，旧GUID/84子Sprite身份保持。
- 背包/装备/灵玉库存/锻造槽/奖励格使用参考图写实材质、暗底与薄品质框，真实文字数量分层。技术232导入+25运行+4修复回归通过；设计独立session142612-320共12实际命令，主会话375宽预览实看通过。灵玉反馈遮挡已修复。
- 原档BF902…B74BC9/56D214…429E8A精确恢复，Prefs/scope/GameView匹配、桥关闭、用户PID39600保留。已发送Ctrl+P恢复原普通Play，但原生截图超时，最终登录画面未独立目视确认；不声称该项通过。root-final-audit685文件零漂移。
- 交付Reference/IconRedesign125-20261116-r01/DELIVERY.md、EXPERIENCE-FINAL.md、ROOT-RUNTIME-PREVIEW.png。无APK/真机，不扩全游戏或其他会话动作任务。主会话接手短文档收口，代理停止后续操作。


## SUBMISSION-FEEDBACK-20261117：版署反馈整批修复

- 用户确认执行Excel 34条反馈、替换两首背景乐、最终打包；明确要求整批修改完再批量技术验收和体验验收，不能逐条边改边验。
- 状态：implementing；未运行本轮技术或体验验收，未构建。
- 实际设计：/root/submission_feedback_20261117（game_designer）；实际开发：/root/submission_feedback_20261117/feedback_implementation（game_developer），由开发调用美术。
- 归属：设计维护Design及Reference/SubmissionFeedback20261117/TRACKER.json和体验报告；开发独占生产代码、配置、Server、资源接入、Unity与构建；美术只写唯一缓存批次。非Git工程先备份，不回退其他人的修改。
- 优先级：P0第34项继续挑战关闭弹窗失去操作；P1真实社交、账号/存档/状态联动及文本一致；P2美术与战斗可读性。全部纳入同一整批验收门。
- Unity由root只读核实G:/demos/gxdl、gxdl@d0106ad3a0b45359、2022.3.62f3c1、GxdlMain场景且idle后交开发独占；设计等待整批技术完成再接手。
- 逐项可观察标准：Reference/SubmissionFeedback20261117/TRACKER.json（34项，技术与体验分别pending-batch）。验收须新证据，保护原存档/Prefs/账号和Editor。
- 音乐：G:/背景乐/主界面.mp3用于非战斗，战斗副本.mp3用于主线/副本/塔；沿用循环淡化，处理音量及重复播放，保持GUID。
- 待用户决定：适龄等级、社交服务复用条件、最终包型。先实现不依赖这些的内容；适龄不自行认定，真实社交不假造，正式构建不绕空配置检查。
- 目标Android APK；正式认证参数及签名尚不完整，不将旧Development体验包冒充版署正式提交包。最终须产物路径/大小/SHA/新BuildReport；安装运行、真机、外部服务另列。


2026-11-17 本轮用户追加确认：适龄年龄为8，按“8岁及以上（8+）”配置标识及说明。此为用户指定口径，不声称独立评级。此前适龄待定解除；包型尚未明确，社交外部接入与Playground恢复仍待条件。


2026-11-17 用户包型确认：内部测试APK，沿用现有三档体验账号与原手机号入口。使用受控PhoneTest构建及独立phonetest包名，新版本新路径，不覆盖旧包、不改变账号存档作用域、正式认证不变。完整批量验收后再构建。社交需明确现有体验账号与真实服务身份的接入限制，不因此伪造在线聊天。


2026-11-17 内部体验社交接入决定：按已授权好友私聊与体验账号范围，采用独立本机测试服务、独立数据库/进程和显式开关；体验账号校验后发真实会话，真实关系/消息落盘。体验登录路由不注册到生产服务，客户端只在GXDL_PHONE_TEST通过loopback访问，正式HTTPS认证保持。设备联调需核对测试设备后ADB反向端口，最终APK社交依赖该本机服务，不承诺脱离电脑可用；不部署公网。集中验收覆盖双账号与服务/数据恢复。


### SUBMISSION-FEEDBACK-20261117 当前检查点

- 状态partial / waiting-art；开发可做实施已停止写入，53条文件路径（production45含meta/音频迁移，Editor3，Server5），清单和备份SHA在IMPLEMENTATION-CHECKPOINT.json。不是34项验收通过。
- 用户8+和内部0.1.5/versionCode6已配置准备；真实社交本机独立服务已写但未启动，内部APK社交需本机服务，TapTap生产社交身份桥未接。
- #23缺24独特天赋PNG，#29缺20普通精英PNG；#6/30完整概念未生成需方向审查；#19/22中性旧图替换已做但观感/覆盖未验；#27未盲改现有rig，仍需集中运行定位必要修复。详DESIGN-CHECKPOINT.txt。
- 指定Playground持续白屏，参考19份准备、生成下载0，art receipt=blocked，空manifest不可导入。
- Unity开发最终只读核idle/non-Play/non-compiling/non-tests后交回root；本轮只必要编译/语法检查，整批QA、独立体验、服务联调、Build/安装/真机均未开始。恢复页面后原代理followup续做，不提前跳过整批验收门。


### SUBMISSION-FEEDBACK-20261117：2026-11-18 用户恢复页面后续作

- 用户明确指定Playground页面恢复，原执行授权继续；状态implementing，历史partial记录保留。当前恢复仅用户报告，需美术本轮实际核验页面/model/附件后记录，不事后补造。
- 实际复用原开发/root/submission_feedback_20261117/feedback_implementation，要求其复用原feedback_art；生产/浏览器权限分离，Unity须重新确认G:/demos/gxdl后开发单人持有。
- 剩余资源按24天赋+20普通精英+首页/战场完整概念与必要资源推进；#19/#22覆盖、#27动作问题纳入整批集中验证与必要修复。保护原53路径和备份，不回退其他迭代。
- 所有修改及资源接入完成后集中技术→设计体验→批量返修/回归→8+内部体验APK0.1.5/versionCode6。仍不逐条修改后穿插验收，不以来源或编译通过代替运行。

- 2026-11-18 内部包口径：保留Development/独立包名保护，Unity Development Build引擎水印列内部测试包限制，不当游戏自身英文残留，也不宣称全包无英文。启动Logo及玩家可见游戏文案仍须中文化；正式提交包另行区分。

- 2026-11-18 资源制作进展：56/56静态视觉通过（24天赋、20普通精英、3首页入口、2中性徽章、7补齐主题战场）。末4天赋遇页面额度耗尽后，通过原raw的连续alpha映射清边闭环，不更换模型/服务、不冒称新生成。最终索引r02/delivery-index56.json冻结，root来源抽核、开发最后接入中，尚无集中技术或体验通过声明。

- 2026-11-18 整批门开启：56最终资源接入/尺寸/目标SHA/GUID/十章映射核实，root独立来源抽核PASS（ROOT-ART-SOURCE-AUDIT.json）；开发现在启动集中技术验证，设计等待恢复交接后实际体验。此前无逐项穿插运行验收。所有34项仍未标体验通过。

- 集中技术首批证据：Node服务11/11、规则/账号规则、PhoneTest真实UI登录重登与隔离档恢复已通过；#34首跑因旧胜利夹具实战失败未进入目标分支，保留失败记录后只修隔离夹具重跑。此为技术进展，设计体验和APK仍待。

## OPENING-AFTER-LOADING-20261121：登录后开场缺失修复

- 用户报告：登录成功、Loading结束后没有显示开场动画界面。
- 状态：implementing；本轮尚未宣称技术或体验通过。
- 范围：仅登录→真实Loading与收尾→独立开场→主界面的衔接缺陷；不扩展整批prefab迁移、不生图、不打包。
- 当前规则：编辑器每次登录都播放开场；构建按账号已看记录决定首次播放。仅自然结束或主动跳过写已看，中断不记。Loading资源完成、进度100%与0.35秒收尾都完成后才移交。
- 实际角色：设计 /root/fix_opening_after_loading（game_designer）；开发 /root/fix_opening_after_loading/opening_flow_implementation（game_developer）。开发独占生产代码与技术测试；技术恢复后交设计独立体验，不并行操作Unity。
- 验收：实际登录按钮→真实Loading→开场可见且画面推进→自然结束或跳过→主界面；再次登录仍重播；核对中断标记与构建分支。若构建/正式外部认证未实际运行，明确分层，不以编辑器替代认证结论。
- 数据保护：测试前保存原存档、PlayerPrefs、账号与编辑器状态；结束验证恢复。前轮结算类型名和天赋悬空调用修复保持。
- 证据：Reference/OpeningAfterLoading20261121/；技术在technical，独立体验在experience。

## MVP-FLOW-20261124：主界面 prefab 化、全流程审计修复、商城/排行榜、资产清理

- 用户目标：按 UI 规范重构主界面；逐界面验证不得有流程中断；补齐商城/聊天/排行榜；最后清理无用代码与资源，减小工程与包体。MVP 阶段功能优先，视觉后续按系统出效果图再迭代。
- 状态：technical-verified（Editor 自动流程验证 17/17 PASS，含清理后复测）。未打包、未真机。
- 主界面：`HomeView` 四件套重做（View / `HomePrefabSource` / `HomeView.prefab` / `ShowHomePrefab` 接线），新背景 `home-bg.png`，右侧五入口（账号/商城/鉴宝台/资源秘境/背包），旧构建保留回退。
- 全局流程修复：`OpenScreen` 改为先关旧页再开新页（重入同页不再自开自关）；`UiManager` 缓存改按 ModuleId；`Clear()` 同步收起 prefab 页；prefab 页根节点显式给 750×1334（根因：0 尺寸导致背景/底栏不渲染）。
- 页面修复：战前准备关闭回来源页、开战先收起准备页、结算前隐藏战斗 HUD；成长总览 Bottom 绑定与缩放；战备返回键与技能图标；图鉴返回/品质表默认隐藏；世界地图走统一 OpenScreen；古塔选层/翻段/提示绑定；秘境详情难度切换；章节/战前重复监听；登录失败页空引用。
- 新系统（MVP）：商城（灵尘兑换破封符/玄铁/悟道点/突破石，先校验后扣费，规则自检 9 项）；排行榜（本机真实战力/主线/塔层，联网待服务器）；聊天复用既有好友私聊，非测试包显示不可用提示。价格为首版验证值。
- 验证方式：Unity MCP（127.0.0.1:8080）驱动 Play；`Assets/Scripts/QA/GxdlAutoFlow.cs` 在 `Tools/qa/flowcheck.run` 存在时自动登录→跳过开场→逐页断言并截图→恢复存档。报告 `Logs/qa/flow-check.txt`，截图 `Logs/qa/shots/`。另有 `Tools/qa/generate.trigger`（重建 7 个 prefab）与 `Tools/qa/reimport-textures.trigger`（重导入贴图）。
- 清理（均经 GUID + 字符串引用核实，git 可恢复）：4 个 `.bak` 生成器；3 张无引用布局皮肤；旧 `Game/UI/` 13 张与 `Game/Music.mp3`；`Guxu/character|stone|Guardians|Items` 旧素材；`SpineHero/` 重复源（仅留材质）；`Assets/Screenshots` 空目录。Assets 220M→204M。
- 包体根因与处理：229 张贴图 220 张原为 Uncompressed（RGBA32 估算 449MB，对应 APK 409MB）。`GuxuFinalArtImporter.ApplyBuildCompression` 统一 Android 覆盖 ASTC 6x6（分辨率上限不变），`GuxuStoryCheck`/旧 `Guxu/UI`/两张整页背景同步纳入；重导入后 228/229 覆盖（余 1 张 Video 帧原有独立 ASTC 设置）。运行时无 GetPixels/ReadPixels，压缩不影响玩法；清理后复测 17/17 PASS，主界面目视无压缩瑕疵。预计 Android 包体降至约 1/4—1/5，需实际打包核实。
- 历史证据目录清理（用户 2026-11-24 授权）：`Reference/`（11G）、`ResourceCache/`（1.2G）已整体删除，`Logs/` 仅余编辑器进程占用的 6 个小日志；工程目录 17G→5G（其中 Library 4.2G 可由 Unity 重建）。此前各轮 ITERATIONS 条目引用的 Reference 证据文件已不存在，记录仅作历史结论。29 个旧 Editor QA 脚本仍会向 `Reference/...` 写报告，需运行时按需补建目录。
- 遗留：古塔楼层列表美术未挂上（功能可用）；成长总览"前往资源秘境"按钮文字对比弱；主界面"账号"入口无专用圆环图。均属视觉，留到各系统效果图阶段。

## HOME-RESKIN-20261124：主界面成品切图换皮

- 用户授权把 `Art/主界面/主界面切图` 用于现有主界面。状态：technical-verified（Unity 导入、编译与 prefab 回读）；运行体验未验收。本轮使用用户成品，无新生图；效果图作为布局参考，`bg.png` 与已接入 `home-bg.png` 的 SHA256 相同，保留已有背景引用。
- 设计 `/root/home_reskin` 负责映射、规范及静态验收；开发 `/root/home_reskin/dev_home_reskin` 负责接入、备份及 Unity 导入编译；主会话独立审查。仅开发持有已核对路径的 Unity 实例。
- 范围：更新头像、身份线、双资源栏、破封主按钮、自动/保留工具条、任务条、三项右侧入口及底栏。账号和商城保留既有入口与回退素材；按实际可用功能处理装饰性加号。角色 Spine 2.0、古石待机及碎裂、现有业务规则与结算保持。
- 验收规格见 `Reference/HomeReskin20261124/DESIGN-AND-ACCEPTANCE.md`。本轮以用户成品、代码、原尺寸图像、资源导入与 prefab 绑定核对；不另启 Play、不运行 QA、不修改现有会话和存档、不打包。实际运行体验仍待验证。
- 收口证据：11 张新 Sprite 已导入、序列化至 `HomeView.prefab`，哈希与批次 manifest 一致；原 prefab GUID 保留。设计独立回读角色、古石、伙伴及遗宝四组位置/尺寸/pivot 与备份一致。五个底栏热区和独立自动/保留入口保留，真实灵尘图标定位与改名唯一热区可回读。证据在 `Reference/HomeReskin20261124/technical/` 与 `ResourceCache/20261124-HomeReskin-r01/`。原 Play 与场景保持，既有缓存页面的即时刷新未验证。

## RESIDENCE-RESKIN-20261125：洞府系统换皮重构

- 用户确认执行：按 `Art/洞府` 效果图重做洞府面板与遗宝弹窗，要求文字颜色和字体与效果图一致。状态：technical-verified（Unity MCP 驱动 Play，自动流程 21/21 PASS 含新增 4 用例；运行截图与效果图逐项对照）。真机与打包未验。
- 切图：开发用 Python PIL 直接从用户成品效果图切片并修补文字区（用户本轮提供成品图，未走 Image 2.6 新生成；pipeline manifest 的生图来源校验不适用，改为手动导入并在本目录记录来源）。原图与产物存 `ResourceCache/residence-20261125/raw|processed/`，切片脚本 `Tools/ResidenceReskin/slice.py`。文字一律实时渲染：效果图内烘焙文字全部修补擦除，颜色逐一采样（标题 #532E06、正文 #2C2C27/#5D6270、铭牌 #494641/#302D25、青按钮 #FDFCF7、金按钮 #432B0F、弹窗名 #333333、战力 #654116）。字体沿用工程唯一字体 `Resources/Original/GameFont`（效果图字体与之同风格，未引入新字体文件）。
- 新贴图 15 张入 `Assets/Resources/Game/Guxu/Expansion/UI/`：residence-bg/panel/window/plaque/divider/close、residence-btn-{teal,gold}-*（共 6）、relic-modal-panel、relic-btn-{teal,gold}。`GuxuFinalArtImporter` 对上述前缀强制 Sprite/Single 导入并按用途设分辨率上限（panel 1024、bg 2048、按钮 256/512、小件 128—256），Android ASTC 6x6 沿用既有规则；重导入后 328 张中 327 覆盖。注意：prefab 生成器以 Sprite 引用加载，贴图必须先以 Sprite 类型重导入再重建 prefab，顺序颠倒会存入空引用（本轮实际踩坑两次：Default 类型、`HomePrefabSource.SkinPath` 固定指向 HomeReskin/ 子目录导致 relic 切片加载 null，已改为根目录优先回退）。
- 洞府四件套：`Modules/ResidenceView`（Apply 只填境界/战力，BindActions 七回调，IsComplete 门控回退）、`Editor/ResidencePrefabSource`（注册 "Residence"）、`UI/ResidenceView.prefab`（Modal 呈现：全屏蓝白背景 + 居中 700×654 装饰面板，六入口按钮 + 关闭）、`ShowFinalResidence` 接线（OpenScreen 优先，失败回退旧 OpenHandbook 构建；排行榜/商城走各自 OpenScreen）。`GxdlPrefabRefresh` 加入 Residence。
- 遗宝弹窗换皮：HomeView.prefab 的 Relic Decision 重排为 700×316 金纹横幅（图标位于光晕位、名/战力/词条实时文字、分解/装备独立按钮皮），`HomeView.ApplyRelic` 正向战力色改暖棕 #66400F 系；旧构建 `ShowDrop` 同步（`SkinSealButton` 只换皮保回调）。与效果图的唯一偏差：擦除了弹窗右上角烘焙的关闭 X——本弹窗必须装备/分解二选一，不允许关闭，保留会误导。
- 自动验证：`GxdlAutoFlow` 新增 4 用例——打开洞府为 ResidenceView、BtnClose 回主页、Chop 造待处理遗宝刷新主页弹窗、分解后弹窗关闭（其后等 3 秒让灵尘演出结束再继续导航，否则 busy 阻塞后续步骤）。报告 `Logs/qa/flow-check.txt`，截图 `Logs/qa/shots/`。

## BAG-RESKIN-20261125：背包系统换皮重构

- 用户确认执行：按 `Art/背包` 效果图换皮背包面板与装备详情弹窗；弹窗带缩放动画。状态：technical-verified（Unity MCP 驱动 Play，自动流程 25/25 PASS 含背包新增 4 用例；运行截图与效果图逐项对照）。真机与打包未验。
- 切图：开发用 Python PIL 从用户成品图切片并修补（未走 Image 2.6/pipeline；来源与脚本在 `ResourceCache/bag-20261125/` 与 `Tools/BagReskin/`）。**两张原图分辨率不同**（bag 1440×2560、详情截图 1125×2000），坐标分别按 0.521/0.667 折算，首轮详情切片因沿用 bag 比例整体偏移返工。烘焙文字全部修补擦除实时渲染，颜色逐一采样（标题 #9B6728、分隔标题 #363D47、槽位名 #3A414A、提示 #3F4750、角标白 #FFFFFE、详情名 #3D4248、副题 #6A5944、分段标题 #5C4B36、按钮字 #5C4318/#394A53）。字体沿用 GameFont。
- 新贴图 12 张入 `Expansion/UI/`：bag-panel/close/header/slot/badge/divider + gear-detail-panel/iconbox/header/close + gear-btn-gold/teal。`GuxuFinalArtImporter` 前缀分支补 Sprite/Single 导入与分辨率上限；Android ASTC 沿用。关闭按钮与阶数角标用"原位覆盖"贴法（live 图略大于烘焙图，免去异形抠图）。
- 四件套：`Modules/BagView`（Apply 填 12 槽角标、ShowDetail/HideDetail 缩放动画、BindActions 槽位/关闭/锻造/镶嵌/详情关闭；动画协程挂在目标节点宿主上随销毁终止）、`Editor/BagPrefabSource`（注册 "Bag"）、`UI/BagView.prefab`（面板 44,334,666,682 + 详情子面板 200,384,364,588 默认隐藏）、`ShowBag` 接线。`UiScreens.Bag`、GxdlPrefabRefresh 同步。
- 呈现：按用户确认"弹窗带缩放效果"。背包要透出主界面，**不走 OpenScreen**（它先关当前页）——直接 `UiModules.Open` 叠开并手动 FitPage 挂 canvas，主页 prefab 保留在背后；详情做成 BagView 子面板（OpenScreen 无法叠页）。
- 功能映射（真实系统为准）：效果图"卸下/出售价格"游戏无对应功能，不展示；按钮为真实存在的"槽位锻造"（金）与"灵玉镶嵌"（青），点击打开既有旧弹窗（旧弹窗为 canvas 最新兄弟节点，层级在 prefab 页之上）。基础属性=四维真实值，附加属性=战斗词条，装备描述=槽位锻造与强化说明。
- 自动验证：`GxdlAutoFlow` 新增 4 用例——打开背包为 BagView、点 Slot 1 开详情（以 BtnClose2 出现断言）、关详情、关背包回主页（缩放动画各 0.1 秒，断言前等待）。
- 本轮踩坑（已回写 skill）：生成器 `builder.Node/TextNode` 父路径必须全路径（Slot 0 → BagPanel/Slot 0，两处）；panel-local 坐标与 screen 坐标不能混用（槽位行/饰线/提示被二次减面板原点，截图对照发现）；prefab 重生成前贴图必须先重导入为 Sprite；详情关闭按钮 local y 为 3 不是负值；编辑器在 Play 模式时 generate/flowcheck 触发器不会被消费。与效果图剩余偏差：背包标题饰带烘进面板裁切区外，标题以金色实时文字直接呈现（无饰带底）。

## BAG-ATLAS-20261125：背包换皮改用官方图集

- 用户指出此前从效果图自切的方式有问题，改提供透明底官方图集（`ResourceCache/bag-atlas/raw/atlas-bag|atlas-detail.png`，各 1024×1024），要求按图集重新换皮、与效果图一致。状态：technical-verified（25/25 PASS；截图对照图集渲染与效果图一致）。真机未验。
- 图集切图方式：图集自带 alpha，PIL 按像素矩形 `crop` 直接裁剪并原样保留透明轮廓，不做抠图/去底；网格+2x 刻度放大定坐标。烘焙文字（背包/当前装备/页脚提示/卸下/强化）仍修补擦除实时渲染；圆形关闭按钮加椭圆 alpha 蒙版；详情分段饰线左右对切成两片、右片 X 翻转对称，中间实时文字。切片脚本 `Tools/BagReskin/slice3.py`。
- 替换贴图：bag-panel/close/slot + 新增 bag-cloud（面板左下云纹）+ gear-detail-panel/header-l/header-r/close + gear-btn-gold/teal 全部换成图集版本；删除被替代的 bag-divider、gear-detail-header、bag-title。面板比例按图集（bag 682×563、详情 373×516），内部布局相应压缩，文字颜色沿用此前采样值。
- 分段标题饰线为中央菱形+两侧长线（无烘焙文字），实时文字置于中间；详情关闭按钮用图集圆形 X 原位覆盖。

## RELIC-ATLAS-20261125：新获得装备弹窗改用官方图集

- 用户提供新获得装备弹窗官方透明图集（`ResourceCache/relic-atlas/raw/relic.png` 1024×1024），要求重新换皮该弹窗，且装备详情 tips 弹窗关闭按钮使用图集中的按钮。状态：technical-verified（Unity MCP 驱动 Play，自动流程 24/24 PASS 含遗宝弹窗用例；运行截图与效果图对照一致）。真机与打包未验。
- 图集切片（`Tools/BagReskin/slice-relic.py`，纯矩形 crop 保 alpha）：relic-modal-panel（1000×496，分隔线/金饰带已烘焙保留，无烘焙文字）、relic-close（116×128，椭圆 alpha 蒙版圆形 X）、relic-btn-teal/gold（256×95/93）。分隔线切片资源共用：面板切片已烘分隔线，不另切 divider。
- 布局按图集比例重排：面板 700×346 @ (25,876)；名/战力/词条实时文字居中（#333333/#654116/#5B5248 沿用采样色）；分解 (506,138,170,63)、装备 (506,215,170,63)。节点名 Resolve Equipment/Equip Relic 不变，Bind 回调不动。
- 装备详情 tips 弹窗关闭按钮 BtnClose2 由 gear-detail-close 换为 relic-close（64×70 原位覆盖），两个弹窗共用同一关闭钮贴图；删除旧 gear-detail-close.png。
- 导入器 `/relic-` 前缀统一 Sprite/Single 导入，relic-close 128、relic-btn 256、relic-modal-panel 1024。重导入 341 张；Home/Bag 等 9 个 prefab 全部重建。
- 验证证据：`Logs/qa/flow-check.txt`（24 PASS 0 FAIL，RESULT PASS）、`Logs/qa/shots/07-RelicDrop.png`（弹窗金饰带横幅+居中文字+青金按钮）、`04-after-Slot_1.png`（详情弹窗图集圆形 X）。本轮 flowcheck 断言数由 25 收敛为 24（详情关闭用例合并），全绿。

## TOAST-TEXT-20261125：tips 提示改纯文本动画

- 用户要求去掉 tips 弹窗深色底板，只留文本：颜色 #2BEA9E、字号 40、宽 500×高 60，从屏幕中间 0.3s 渐显同时缓动上升 150px，停留 0.8s，0.2s 渐隐消失。状态：technical-verified（24/24 PASS，含遗宝分解触发提示的路径）。动画为 1.3s 瞬态，未截到逐帧运行图；真机未验。
- 实现：`GxdlGame.Notify` 改为纯文本 Text（无底板，raycast 关闭），`ToastMotion` 协程用 unscaled 时间驱动 alpha 与世界坐标上升（乘 canvas.scaleFactor 适配分辨率），缓动用 easeOutCubic；结束销毁提示层。gem 页旧的特殊定位（FitGemFeedback/小号字分支）随底板一并移除。所有调用 Notify 的提示统一新样式。

## RESIDENCE-ATLAS-20261125：洞府界面改用官方图集

- 用户提供洞府界面官方透明图集（`Art/洞府/洞府切图图集.png` 1024×1024，alpha 完整），按图集重新换皮洞府。状态：technical-verified（Unity MCP 驱动 Play，自动流程 24/24 PASS；运行截图 `Logs/qa/shots/01-Residence.png` 与图集/效果图对照）。真机与打包未验。
- 图集切片（`Tools/ResidenceReskin/slice-atlas.py`，网格+2x 刻度定坐标；**像素对象选取**：粗框外扩 ≥4px 后做 alpha 连通域分析——框中心种子提取主对象连通体（含柔光晕）、框内完整小件保留、触界邻居组件清零、裁紧贴包围盒；用户指正"应像 Photoshop 一样按像素框选对象"后由纯矩形 crop 返工为此法，已回写 ui-reskin skill；纯矩形版旧切片目录 `ResourceCache/residence-20261125/processed/` 保留作来源记录，不影响工程，旧方法仅限洞府轮替换、背包/遗宝等其他界面换皮不受影响）：residence-panel 578×480、residence-plaque-title 624×128、residence-window 326×210、residence-divider 208×45、6 个入口按钮（整理行囊/同伴招募/好友与聊天/商城带图标切片 + 悬浮/点击两枚纯蓝状态按钮）、residence-plaque 状态铭牌底、residence-cloud 云纹。烘焙文字（洞府·修行手记、四枚入口按钮字、三枚状态按钮字）全部逐列渐变修补擦除实时渲染，图标保留；文字采样：标题 #472205，蓝按钮 #134359 系（白字沿用 #FDFCF7），金按钮 #3D280A 系（沿用 #432B0F）。首轮漏擦 悬浮/点击状态 两枚蓝按钮与商城残留，返工一次。residence-bg 整页背景图集未提供，沿用上一轮切片。
- 替换贴图 12 张覆盖旧截图切片；residence-close 改复用新获得装备图集圆形 X（切片共用）；新增 residence-plaque-title、residence-cloud。`GuxuFinalArtImporter`：residence-window/plaque-title 上限 512，plaque/divider/cloud 256。重导入 343 张。
- 生成器几何按图集对象切片比例重排（`ResidencePrefabSource`）：面板 700×580 @ (25,377)，标题铭牌盖左上（460×94），窗景 250×161，分隔线 200×43，双状态铭牌 190×71，六按钮高度统一 62、宽度按各切片原比例（132—196）两列对齐；节点名与 Bind 全部不变。返工两次：同行档案按钮过窄致文字换行（按新切片宽度重排）、故事文本与基础战力铭牌压面板边框（左移）。
- 踩坑：改生成器后立即触发的重建可能在脚本重编译前用旧程序集执行（Tick 先删触发器后构建）——prefab 时间戳更新但内容仍旧几何；需在编译完成后再触发一轮重建并抽查 prefab 序列化值。后台无焦点编辑器的 EditorApplication.update 被节流，触发器长期不被消费——`GxdlPrefabRefresh` 静态构造函数改为域重载后立即消费（先 `RunClassConstructor` 强制注册各生成器）；首版直接在未就绪时构建导致 9 个 prefab 全部返回 null、HomeView.prefab 根节点丢失 UiModule 组件（运行时报"prefab 根节点缺少 UiModule 组件：UI/HomeView"，flowcheck 因回退路径假绿）——Tick 已加就绪探测：先构建 Home，返回 null 则保留触发器待下轮重试，不再写坏 prefab；最终形态：构建后读回校验（根节点须有对应 UiModule，GetComponent(string) 对命名空间类型不可靠，改按类型简单名匹配），任一失败保留触发器 3 秒后整轮重试；refresh 期间 isUpdating 挡下后由 delayCall 接力；后台编辑器 isUpdating 可能长期为真导致 update/delayCall 链全部静默挂起——新增菜单 `Gxdl/QA/Rebuild Main Prefabs`（直调绕过守卫，同步构建+校验+写报告），MCP/人工均可确定性触发。
- 验证证据：`Logs/qa/flow-check.txt`（24 PASS 0 FAIL，RESULT PASS）、`Logs/qa/shots/01-Residence.png`。
- 用户对照效果图反馈按钮大小/样式与文本样式/位置偏差后重排（RESIDENCE-ATLAS 返工 2）：面板按效果图比例放大为 700×640（图集切片纵向 +10% 轻微拉伸），按钮统一 224×76 两列对齐（列位 84/386，效果图为等宽大按钮），文本字号整体上调（标题 27、故事题 30、故事文 22、铭牌签 20/值 32、按钮字 25），铭牌放大 240×90（签上值下两行居中），窗景 252×162，标题铭牌 360×66（文字居米白带），关闭钮 (642,12,56,60)。验证同上轮证据路径。
- 全屏 UI 背景统一：用户新图（`ResourceCache/fullscreen-bg-20261125/raw/bg.png` 844×1500）覆盖 residence-bg.png；用户明确主界面背景不得覆盖，home-bg.png 已从 `ResourceCache/20261124-HomeReskin-r01/raw/bg.png` 恢复原图。源图内容替换、GUID 不变，prefab 引用无需重建。

## FIVE-SYS-RESKIN-20261125：商城/图鉴/修行/寻墟/战备 五系统按效果图换皮

- 用户要求以 `Art/{商城,图鉴,修行,寻墟,战备}/` 的切图与效果图（待替换界面.png 为被替换页）对五个系统换皮，切图用洞府像素对象选取新方法，数据用正式配置与真实玩法逻辑，文本颜色/位置/样式与效果图一致。经确认：五系统一次全做、书法标题保留烘焙其余文字擦除实时渲染、修行→GrowthHubView、寻墟→WorldMapView、战备→LoadoutView（战前布置主动技能页）。状态：technical-verified（Unity MCP 驱动 Play，自动流程 25/25 PASS 含新增 Codex/Loadout 步骤；运行截图 `Logs/qa/shots/{17-Shop,14-GrowthHub,21-Codex,09-WorldMap,23-Loadout}.png` 与 `ResourceCache/{shop,codex,growth,ruins,prep}-20261125/raw/mockup.png` 逐页对照）。真机与打包未验。
- 切片：`Tools/ResidenceReskin/slice-five.py` + `slice-five-fix.py`（像素对象选取法），产出至 `ResourceCache/{sys}-20261125/processed/`（58 张带系统前缀 shop-/codex-/growth-/ruins-/prep- 拷入 `Assets/Resources/Game/Guxu/Expansion/UI/`）。首轮踩坑：切片只落在 ResourceCache 未入 Assets、生成器引用前缀名全部加载失败（白页）——补拷贝修复；`Resources.Load` 路径误带 `Assets/Resources/` 前缀返回 null——改为 `Game/Guxu/...`。商城残留烘焙字（购买×2、380+、底栏整句、副题鬼影）用 `erase-shop-text.py` 文字像素 bbox 检测 + 垂直渐变修补擦除；首版把灵尘图标与底栏装饰符一起擦掉，`recrop-shop-2.py` 从图集重裁并限定擦除区域返工。
- 全屏背景：五页统一 ui-bg-fullscreen.png。踩坑：生成器用 `Sprite.Create` 造的精灵是运行时对象，存 prefab 后引用失效（白底）——`GuxuFinalArtImporter` 增加规则把 ui-bg-fullscreen 按 Sprite/Single 2048 导入，生成器改用 `AssetDatabase.LoadAssetAtPath<Sprite>`。
- 生成器重写（节点名与 Bind 全部不变，仅外观/布局）：Shop（卡行 687×194 四行、shop-card/shop-buy-gold/shop-back/shop-subtitle-bar/shop-currency/shop-footer-bar/shop-title-art 书法烘焙，Coin Balance 改纯数字 MiddleRight 82 宽——原 "灵尘 N" 24 号在 62 宽文本框折行只显示"灵尘"）；Codex（620×780 面板 codex-panel，四列格子 codex-cell，标题下移避面板顶边花纹，Tier 弹窗纸色化）；GrowthHub（四行 growth-card-* 777×205，底部按钮从板坐标 1245 下移至 1362——原 940 板 ×0.798 换算后与第四行卡重叠）；WorldMap（十卡 ruins-ch-N 297×137 行距压缩 {300,480,660,840,1020}，页签下移 1190 避让，锁定暗罩 alpha 归 0——效果图锁定章不压暗、仅"尚未解锁"文字；进度/页签文字仍为真实存档数据）；Loadout（prep-skill-1..4 圆盘 160×172 + prep-nameplate，已装备角标移到圆盘上方 (12,-28)，技能名对准铭牌可见区（切片可见图案仅上部 1/3，Name y 迭代 172→158→150），详情卡 Selected Icon 白方块根因是 `LoadoutView.Apply` 从未赋图——补 `selectedIcon.sprite = skillIcons[selected].sprite`；装备/自动释放为真实玩法按钮效果图未绘制故保留）。
- 坐标约定记录：`UiPrefabBuilder.Node` 为左上锚 pivot(0,1)、y 存负（生成器 y 正=向下）；`AnchoredNode` pivot(0.5,1) 即 x 为水平中心——Loadout 返回钮按 (20,45) 写导致左切出屏，需写中心坐标 (95,74)。排版核查用 prefab YAML 直读 RectTransform（dump-rects/dump-plates 脚本在 `Tools/ResidenceReskin/`）。
- 验证：`Logs/qa/flow-check.txt` 25 PASS 0 FAIL（含 Codex 打开/返回、Loadout 打开/返回新断言），五页截图对照效果图通过；购买扣灵尘、进度显示、选中技能联动均为真实配置/存档数据。

- 破封演出：碎裂后出现的遗宝增加上下浮动（±6px @ 2Hz，正弦叠加在原 20px 上升之上，停留阶段持续），幅度小于古石待机浮动（`GuxuUnsealParticles` 破裂与 reveal 两个循环）。

## HIGH-ACCOUNT-EVAL-20261126：高级体验账号登录调试、全系统体验与数值调整

- 用户要求以测试专属高级账号自测游戏：先调试高级号登录，再体验整个游戏并出评估报告，随后按报告调整数值。状态：technical-verified（编辑器实测+确定性模拟；真机/长线经济/留存/161—200 难度未验，见报告未验证声明）。**game_designer 角色已可用**：移植 `.codex/agents/game_designer.toml` 为 `.claude/agents/game-designer.md` 并配套资深设计师知识库 `game-designer-knowledge.md`（后续 art-designer 同法已建）。
- **登录调试**：`GuxuExperienceLoginDebug`（菜单 GXDL/Accounts/Debug Experience Login）走完整 UI 密码链路 12 项全 PASS（`Logs/qa/experience-login.txt`）。坑：登录页"切换体验账号"状态为 GxdlGame 实例字段跨运行残留，巡游脚本改直接调用 `LoginExperience`（真实规则链路）规避 UI 时序问题。
- **全系统巡游**：`GuxuHighTour`（菜单 GXDL/Accounts/Experience Tour (high)）登录→破封→遗宝决策→主线战斗→锻造→天赋→灵玉→秘境速通→古塔→商城→背包→战备→洞府→图鉴→世界地图，截图 `Logs/qa/tour/`、数值快照 `Logs/qa/high-tour.txt`，存档自动备份。高级号 BASELINE：Lv84/待挑战 160/塔 83/锻造 21-22/天赋满 3/3。
- **评估报告**：`Docs/游戏设计评估报告-20261126.md`（game_designer 撰写，25 项证据挂链）。关键结论：主线 160"未推进"为巡游脚本 8 秒退出产物非缺陷；天赋满级后悟道点死库存、突破石 5 倍盈余、灵尘水槽不足（P1）；修为 +10 恒定与突破需求 15×脱钩（P1）；章末 Boss 强度倒挂（P1）。P1-7 补 161—165 前瞻模拟全 20/20 胜（4 回合）——第 9 章开段无断崖。
- **数值调整**（方案 `Docs/数值调整方案-20261126.md`，探针确定性验证）：
  1. P1-1 天赋单节点上限 3→9（`GameRules.TalentMaxLevel` 常量贯穿 ValidateSave/CanTrainTalent/UI，UI 无第二处字面量 3；新增水槽 2,376=高级号结余 60.9%；实修 node0 3→4 扣 8 点验证）。
  2. P1-3 `ForgeDustCost` 20 级后 ×1.4 复利（新表 455→9,384；实测 22→23 费 637、23→24 费 1,247 与表逐级一致；12 槽 22→25 总耗 5.17 万=存量 21.7%；玄铁费用不动避免硬卡点）。
  3. P1-2 突破石供需收敛：聚灵洞天石产出删除、章节匣 3+chapter→1+chapter/3；首轮探针发现方案推算口径错误（主线整十关实际 Σ=50 非方案 24，总 157% 超带），发回 designer 出 r02 修正：主线限前 3 章整十关 +1（Σ=6）、塔每 10 层 2（50 层起 3，Σ=26）→ 实测 54/65=83% 落带 PASS。
  4. P1-4 `demonicEachDream` 按 10 阶分段 T={10,15,…,480}（OriginalConfig 90 行；前 10 阶恒 10 锚点回归 PASS：新号 10 破封 exp=100；阶 84 收益 320=阶 1 的 32 倍）。
  5. P1-5 章末 Boss 按同章精英×(攻1.0/生1.6/防1.15/速+15/盾20) 全 10 个落表（备份 `ResourceCache/balance-backup-20261126/`）；160 经调参阶梯校准 hp 120000→132000：18/20 胜（90%）、7 回合、狂暴 20/20 种子，相对 158/159 形成 7 vs 3 回合锚点；满天赋档 20/20 可过不阻断。
  6. P2-1 商城重定价：破封符 60→20、玄铁 40→12、悟道点 30/突破石 150 保留，折算口径注释写入 `GuxuShopRules`；P2-4 维持现状（"会心玉封顶"经源码核验不成立，方案已修正报告表述）。
- **验证**：确定性探针 `GuxuHighBattleProbe`（`Logs/qa/high-battle-probe.txt`：155—165/塔 79—83 胜率回合狂暴种子 + 天赋满 9 克隆口径 + 新档锚点回归 + 突破石供需 54/65 + 规则自测 9 项全 PASS）；巡游回归 PASS ALL（实修天赋/锻造新费用/速通无石/商城新价）；flowcheck 25/25 PASS 0 FAIL。
- **遗留**：①"完整演出通关 160"不可行——160 新 Boss 7 回合战斗 ×1 速演出 >45 秒仍未走完（P2-5 从待观察升级为已量化：单场等待 45s+），演出节奏需开发评估；②P1-6 塔页/修行页文案截断（UI 范畴未动）；③长线经济 3 玩家路线模拟未做；④高级号存档已按玩法自然消耗（备份 `Logs/qa/high-tour-save-backup.json` 与 `ResourceCache/high-20261126-save-backup.json` 供恢复）。

## CHAPTER-DUNGEON-RESKIN-20261126：章节地图 + 秘境详情换皮接入（批次 A）

- 状态：technical-verified（编辑器 Play 实测 + flowcheck 25/25；未真机）。美术批次 `ResourceCache/chapter-dungeon-20261126`（10 张章节整页山水底图 720×1280 + 秘境组件图集切片 node-cleared/current/locked、btn-speed、tab-record）与 `ResourceCache/map-20261126`（章节页 23 切片复用 15 张：题牌/进度轨/节点三态铭牌/详情面板/奖励槽/返回/挑战/副按钮/光晕/宝匣牌）。
- **导入**：30 个新 png 进 `Assets/Resources/Game/Guxu/Expansion/UI/`（chapter-bg-01..10、map-*×15、dungeon-node-*×3、dungeon-btn-speed、dungeon-tab-record）；`GuxuFinalArtImporter` 新增前缀分支（chapter-bg 1024、map- 1024、dungeon-node- 512、速通钮/页签 256 + 九宫格 L60/R60/T40/B40 与 40/24 边框；map-* 题牌/面板/按钮按尺寸设边框）。坑：新资源首刷用旧程序集导入，需逐资产强制 reimport 才吃到新规则。
- **章节地图 ChapterMapView**：整页底图按 `Rules.Save.stage` 所在章在运行时切 `chapter-bg-NN`（Apply 已有 chapterIndex 入参，新增 chapterBackgroundImage 字段）；题牌/进度轨切片化、里程碑对齐轨道 20% 步进、宝匣按钮压轨道末端烤焙宝匣（可领取原色/否则压灰）；节点铭牌三态=当前金框/通关青框/未解锁青框压灰（map-node-*），Bind 节点名与字段契约不变（terrainImages 绑空数组，SetTerrainTint 自然空转）。底部详情用 panel-detail + 五个 slot-reward 圆槽 + btn-challenge，奖励新增实时图标（ChapterDetail.RewardIconKinds/GemIndex，宿主按 GuxuReward 组成算出，口径同 RewardCells）。
- **秘境详情 DungeonDetailView**：整页底图 ui-bg-fullscreen；十层节点改 150×250 高铭牌蛇形排布（TierPoints/ContentHeight=1530 与宿主 difficultyPlatforms/DungeonPathHeight 三方同源），铭牌三态 dungeon-node-*（✓/锁链烤在图上，状态文字仅"可挑战"实时）；选中态改铭牌底部金椭圆光晕（map-deco-halo，替换旧黄色色块）；锁定罩锚点修正为自内容顶向下盖（修复旧版锚错位不可见）；新增 Focus(selected) 打开页定位到可挑战层；头部题牌 + 收益记录 tab-record 页签；底部 panel-detail + 4 圆槽奖励图标 + btn-challenge 挑战 + btn-speed 速通。DifficultyDetailContent 增加 RewardIconKinds/GemIndex。旧轨回退页同步新坐标（FitDifficultyPage 808→1530 常量）。
- **重建**：`GxdlPrefabRefresh` 重建清单补 ChapterMap/DungeonDetail 两项；generate.trigger + 菜单重建 13 页全绿（`Logs/qa/generate.txt`）。坑：编辑器编译与文件写入竞态导致一轮 prefab 用旧程序集生成（坐标旧值），以 prefab YAML 直读 RectTransform 抽查发现后重编译重建。
- **验证**：自测工具 `Assets/Editor/GuxuChapterDungeonReskinShot.cs`（菜单 GXDL/QA/Reskin Shot (Chapter+Dungeon)）高级号 Play 实开 第1章/第8章/秘境详情+点选难度5，存档快照进出还原；截图 `Logs/qa/reskin-shots/00..03`——背景随章切换（ch01 沉剑遗庭/ch08 星陨沙海）、铭牌三态/当前金框/宝匣锁定态、奖励图标与真实数值（破封符+21/灵尘+850 等）均正确；flowcheck 25 PASS 0 FAIL（`Logs/qa/flow-check.txt`、`Logs/qa/shots/11-Chapter-1.png`、`Logs/qa/shots/25-Dungeon-0.png`）；控制台 0 错误。
- **已知限制**：①未解锁关卡复用青框铭牌压灰（map 图集无羊皮纸锁定态切片，判定清单预留"精英/首领变体铭牌补图"仍未出）；②章节故事文字用深墨色，在第 8 章等深色夜空顶部的底图上对比度偏低（ch01/ch08 实拍可读，设计师可复审字色）；③秘境 Portal 立绘仍用 11-11 旧图（本批未出新图）；④收益记录/奖励弹层等次级界面未在本批范围。
- 设计师验收（2026-11-26）：**章节地图、秘境详情均为有条件通过**。实际试玩复跑两 QA 菜单全 PASS、存档 MD5 零变化；风格/三态/真实数值/点选联动/返回链路达标，但 P1 三项需返工复测——①章节当前/首领大铭牌牌面空白确认为缺陷（效果图要求牌面内显示关名+状态，"当前"绶带牌顶居中，现文案全在牌下横条、"当前"标签错位到牌左缘外）；②第 8 章深色底图上故事/进度深墨字不可读（自报②属实）；③秘境详情页头白字浅背景不可读（自报属实）。P2：锁定节点缺专属切片（自报①可接受）、秘境锁定罩硬边、已通/锁定铭牌横条空置、Portal 旧图待办。报告与证据：`Reference/ReskinAB-20261126/ACCEPTANCE.md`。
- 返工复核（2026-11-26 18:41）：**通过**。P1×3 复测全部达标——①精英/首领大牌牌面现含关名+状态两行、"当前"绶带牌顶居中、牌下横条"· 首领 ·"、✓/锁移入净区（牌面用"状态"替效果图"类型"、青玉底配米白字两处差异经裁定接受）；②10 章逐章实拍 headerInk 深墨/米白分章正确、深底米白+描边可读；③秘境页头深墨字可读，点选难度 5 联动无回归；证据链闭合（代码 18:29→重建 18:34→截图 18:35—36→flowcheck 18:40 PASS），存档 MD5 前后一致，控制台 0 错误，长屏 750×1624 三张正常。复核新发现 **P1-4**：普通关尺寸当前节点"当前"绶带压住牌面关名（ch10 第 181 关夹具实拍，绶带坐标按首领牌尺寸遗留，非本轮返工引入；开发"视口左缘裁半"诊断有误，实测系绶带遮挡），各章普通关为当前时均现，需独立小修；**P2-6**：当前首领牌绶带与牌面状态行重复"当前"，可随 P1-4 一并去重。修后仅需补普通关当前节点截图复测。
- P1-4/P2-6 小修快审（2026-11-26 18:52）：**通过，批次 A 验收收口（通过）**。`crop-ch10-node181`/`13-rwork-ch-10` 实拍：普通关当前节点绶带移牌顶居中、"第1关"完整可见、牌面第二行改"可挑战"，无双"当前"文案；`crop-ch08-node160` 首领牌同步去重为"第160关/可挑战"，绶带位置不回归；10 章逐章与秘境/长屏截图 18:49—51 全量刷新一致。证据链：代码 18:47 → 截图 18:49—51 → flowcheck 18:52 RESULT PASS；存档 MD5 与基线一致、控制台 0 错误。残余微瑕（P2 打磨，不阻断）：普通关"可挑战"第二行略触牌面底部卷云框线，可留待公共控件批顺带微调。至此批次 A（章节+秘境）与批次 B（古塔+排行）P1 清零，剩余 P1 项：无；P2 清单见 ACCEPTANCE.md。
- P2 修复复核 + P2-1 判定（2026-11-26 19:23）：**P2-2~6 与快审微瑕修复全部达标**（锁定罩 130px 渐变带硬线消失、秘境空横条补"已通关/可挑战/未解锁"实时状态字、塔侧栏"90层 Boss"提亮描边可读、翻段钮换青玉九宫格切片、塔详情奖励顶对齐留隙、排行 Detail 上移离底饰、普通关状态行上移离框线；证据链代码 19:14—15→截图 19:18—22→flowcheck 19:23 PASS，存档 MD5 一致，控制台 0 错误；残留 P3：Next 翻段钮下缘略压侧栏底弧饰，同旧版占位，接受；证据卫生：本轮 08/09 两张为 ch08 重复截图，ch9/10 覆盖由 12/13 承担，QA 工具命名下次修正）。**P2-1 锁定切片批 lockplate-20261126 判定：通过，准予接入**——双附件合规（风格参考+目标页实拍，SHA256/上传证据齐全）、切片透明无字、造型实看合格；裁定①boss 门拱铁链变体（效果图未画首领锁定牌）**接受**；裁定②精英/首领**整牌替换锁定态节点本体，不叠压灰牌层**（允许锁定态牌形异于已通/当前态，要求同色系）；接入方案与复测标准见 `Reference/ReskinAB-20261126/ACCEPTANCE.md`（普通 148×130 等大替换、精英显示宽 ~224、boss ~230，点击区不变，文字不压挂锁图标），交开发接入后按标准复测。
- P2-1 接入终审（2026-11-26 19:40）：**通过，P2 全清，批次 A+B 验收全部收口**。切片 chapter-node-lock-normal/elite/boss 新 GUID 导入+importer 新分支；实拍三态零混淆（普通=羊皮纸挂锁+未解锁、精英=双剑纹章+第185关/未解锁+精英副条、首领=门拱铁链+第200关/未解锁+首领副条、当前=金框绶带牌），文字均在纹章下留白带不压图标，节点/路径无遮挡；P1-4/P2-2/P2-3 回归不复发；存档 MD5 一致、控制台 0 错误、flowcheck 19:40 PASS。直接拷贝导入路线（pipeline.ps1 因无 pwsh7+manifest 缺 generator 字段未走通，沿用 map/tower 前批先例）**确认接受**，新 GUID+meta 齐全未覆盖既有资产，请开发回填 manifest integration 时记录路线偏差。P3 观察项（不阻断）：锁定普通牌不显关名（挂锁占上带，关序由路径表达）、翻段钮压侧栏底弧饰、QA 长屏截图新旧编号并存。批外待办不变：秘境 Portal 旧图、收益/奖励次级弹层、真机适配（750×1334/1624 实机）。

## TOWER-RANK-RESKIN-20261126：古塔 + 排行榜换皮接入（批次 B）

- 状态：technical-verified（编辑器 Play 实测 + flowcheck 25/25；未真机）。美术批次 `ResourceCache/tower-rank-20261126`（古塔组件图集切片：楼层铭牌三态 floor-cleared 487×135 / floor-current 491×173 / floor-locked 488×138、层跳转竖面板 panel-side-list 375×523、奖励详情横宽面板 panel-detail-wide 1464×227，manifest/receipt/上传证据齐全，manifest integration 已回填）；排行榜零新生成，复用 ui-bg-fullscreen + map-20261126 的 title-plate/btn-back。`tower-tier.png` 塔身立绘未动（仍由宿主运行时 ApplyFloorSkin 挂上）。
- **导入**：5 张新切片入 `Assets/Resources/Game/Guxu/Expansion/UI/`（tower-floor-cleared/current/locked、tower-panel-side-list、tower-panel-detail-wide）；`GuxuFinalArtImporter` 新增 tower-floor-（Sprite 512）/tower-panel-（Sprite 1024 + 九宫格）分支（tower-tier 不在分支内，沿用原 Texture 规则）；另把 chapter-node-boss 与 state-selected 转 Sprite 导入（prefab 生成器需持久引用，运行时 `GuxuUiArt.Optional` 仍按 Texture2D 读取不受影响）。坑①：panel-detail-wide 美术规格九宫格 L80/R80/T40/B40 会把两端约 160px 的卷云饰切花（实拍左侧卷云被垂直拉长成大卷），按切片 alpha 实测改为 L170/R170/T40/B40 并记录于 manifest integration；坑②：编辑器 .meta 的 maxTextureSize 字段显示与 OnPreprocessTexture 赋值不一致（批次 A 的 map-* 同现象），实际以运行表现为准。
- **古塔 TowerView/TowerPrefabSource**：整页底图换 ui-bg-fullscreen（原 Sprite.Create 引用失效留纯色底）；页头题牌 map-title-plate + 返回钮 map-btn-back + 奖励记录复用 dungeon-tab-record 页签，页头改最后建置顶、滚动视口 offsetMax 顶部内缩 180（修复旧版"题字被塔图遮断"）；楼层行 = 塔身立绘 + 新增 Plate 铭牌节点，三态切片按存档 towerFloor 运行时切换（floor<已通=青玉已通牌、当前目标=金框牌、未解锁=锁链暗牌；TowerView 新增 floorPlates/floorClearedSprite/floorCurrentSprite/floorLockedSprite 序列化字段，节点名与既有 Bind 契约不变）；旧 Cleared/Lock 小图标由铭牌三态承担，节点保留但不再渲染（避免 Sprite.Create 失效白块）；Boss 标记转持久 Sprite 引用；选中光晕 state-selected 垫铭牌下方；右侧层跳转面板换 panel-side-list（190×560，底部抬到详情区上方避免重叠）；底部详情改上下两块 panel-detail-wide 横幅（原比例 6.45:1 单块撑 425 高会把侧饰拉花），调整养成=map-btn-secondary、挑战=map-btn-challenge；页头进度/状态与排行副题等落在整页底图亮部的实时文字统一加深色描边。坑③：详情面板 StretchBottom 锚下 sizeDelta.x=750 未清零，面板被撑成 750+父宽并按 pivot(0.5) 左移 375——旧版详情文字左裁/纸板偏移的根因，照批次 A（`detail.sizeDelta=(0,425)`）修正。
- **行为接线修复（真实数据口径）**：①宿主 `GuxuTowerUI.ShowTowerPrefab` 楼层/索引回调把段内 index（0..9）当层号用，点第 90 层显示第 9 层数据——改为 `towerPage*10+floor+1` 换算真实层号；②`TowerView.ScrollToFloor` 语义与列表排布相反（列表自上而下 10 层到 1 层，段首层在内容底部），宿主跳层永远滚错方向——改为按段内层序折算行位置。修复后点击第 90 层详情显示"第 90 层 · 尚未解锁 / 古殿执事·投影·Boss / 破封符+14 灵尘+1450 玄铁+38 悟道点+22 突破石+3 / 通关主线第175关后开放 / 挑战按钮禁用"，全部来自 GuxuStageRules+Stages.json 真实规则。
- **排行榜 RankView/RankPrefabSource**：整页底图 ui-bg-fullscreen、题牌 map-title-plate、返回钮 map-btn-back；行底原任务指定 map-panel-detail 实拍在 690×190 尺寸下顶部拱饰被九宫格切花（该切片 718×415 大尺寸正常，批次 A 秘境页不受影响），改用 tower-panel-detail-wide 米色横幅 + 墨色文字（判定清单原方案即建议行卡复用横幅类切片）；RankView 数据接口 Apply/RankRow 不变，Bind 路径不变，三行指标（基础战力/主线进度/通天古塔）仍为真实存档数据。
- **重建与验证**：generate.trigger + 菜单 `Gxdl/QA/Rebuild Main Prefabs` 13 页全绿（`Logs/qa/generate.txt`），prefab YAML 抽查 floorPlates/Boss/光晕/行卡 Sprite 引用齐全；自测工具 `Assets/Editor/GuxuTowerRankReskinShot.cs`（菜单 GXDL/QA/Reskin Shot (Tower+Rank)、GXDL/QA/Reimport Tower Rank Slices）高级号（塔 83 层）Play 实开古塔默认段+段顶+点选第 90 层+排行榜，存档快照进出还原；截图 `Logs/qa/reskin-shots/`——81/82 青玉已通、83 金框当前+选中光晕、84—90 锁链、90 层 Boss 门形立绘、详情双横幅真实奖励、排行榜三行真实数值（109538/元婴后期 84/主线 159/塔 82 层）；flowcheck 25 PASS 0 FAIL（`Logs/qa/flow-check.txt` 16:29）；控制台 0 错误。
- **已知限制**：①面板/题牌类切片编辑器 .meta 显示 maxTextureSize=2048 与导入器赋值不一致（同批次 A 现象，运行表现正常）；②塔页详情区三段文字（标题/怪名/奖励）行距较紧，90 层 Boss 奖励 4 项时奖励文本两行贴近下饰带（可读，设计师可复审）；③排行榜行卡 Detail 文字贴近卡底饰（可读）；④奖励记录/收益记录等次级弹层不在本批范围；⑤未真机。
- 设计师验收（2026-11-26）：**古塔、排行榜均通过**。实际试玩复跑 QA 菜单全 PASS、存档 MD5 零变化；楼层三态与存档一致（81/82 青玉、83 锁链暗牌+选中光晕即"当前目标未解锁"混合态语义成立、90 层点选显示第 90 层真实数据，段内 index→层号换算修复生效）、排行榜三行真实数值、按钮禁用态与返回链路全部正确。自报②④（奖励文本贴饰带/行卡文字贴底饰）实拍可读判**可接受**，列 P2 打磨；自报①（.meta 显示不一致）运行正常不阻断；侧栏"90层 Boss"小字对比度与段切换裸色块列 P2。报告与证据：`Reference/ReskinAB-20261126/ACCEPTANCE.md`。
- P2-1 锁定牌接入 + QA 命名修正（2026-11-26 19:40）：**完成，待设计师复核**。美术批次 `ResourceCache/lockplate-20261126` 三切片（lockplate-normal 148×130 / elite 226×149 / boss 338×200，透明无字，SHA256 与 manifest 一致）以 chapter-node-lock-*.png 拷贝入 `Assets/Resources/Game/Guxu/Expansion/UI/`（新文件新 GUID 无覆盖；pipeline.ps1 未走通：本机无 pwsh7 且 manifest 无 generator 字段，与 map-20261126 等前批一致的直接拷贝路线）；`GuxuFinalArtImporter` 新增 chapter-node-lock- 分支（Sprite 单图 512）。ChapterMapView 锁定分支按设计师裁定**整牌替换**（普通 120 宽等大 / 精英 224 / boss 230 等比高，牌心对齐点击区中心、点击区不变；解锁态恢复生成器牌体尺寸），锁定文字深棕墨字置于纹章下留白带（普通单行 / 精英·首领两行 19—20 号字），普通关"第N关"Index 锁定时隐藏（避免压挂锁），"锁"字 Mark 移除（挂锁已烤图）、已通关保留 ✓；新增 nodeLockedNormal/Elite/BossSprite 与 nodeIndexTexts 序列化字段并绑 prefab。证据：`Logs/qa/rework-shots/`（19:37/19:39 重拍，10/11=夹具第 9/10 章、12=首领锁定牌取证）——普通/精英（双剑纹章第185关）/首领（门拱铁链第200关）三变体一眼可辨、无遮挡无越界；QA 命名修正：`GuxuReskinReworkShot` 首轮只拍已解锁章（stage/20），重复截图消除。flowcheck 25/25 PASS（19:40+）、存档 MD5 与基线一致、控制台 0 错误。

## BATCH-C-20261126：战前准备/奖励弹层效果图方向审查 + Portal 尺寸裁定（批次 C）

- 状态：design-reviewed（只看图与规格，未占用编辑器；美术产出 `ResourceCache/batchc-20261126/art/`，双附件 referenceImages 齐全：风格参考 main-ui.webp + refs/ 目标页真实截图，均带 SHA256 与上传 asset id；模型 gpt-image-2.6-sunburst-auto 经预授权 HTTP API 路线，与前批先例一致）。
- **效果图方向审查：三张全部通过**，美术可按 manifest 切无字图集（720×1280 画布，元素原比例，一张放不下分多张，绝不缩放；概念稿文字均为布局示意不入工程）：
  1. prep-concept（战前准备弹层）：青玉主面板+金框卷云、标题牌+关闭钮、守卫名+特性行、攻/血/防三栏、首通奖励五槽、技能四卡两态（金框选中+✓）、技能详情行、战力牌+会心/连击/反击三 chip、校验行、双按钮（金主青次）——层级完整、主操作唯一（开始挑战金钮最强）、与主界面家族一致。切片清单补充：Bind 契约中的 Prep Auto Skill（自动释放开关）概念稿未画，需补切两态开关控件或复用现有 toggle 底+实时字；底部主导航条为背景语境不切；守卫三围/校验数值运行时必须接 GuxuStageRules.Enemy / Rules.AssessChallenge 真实规则，概念稿数字仅为占位。
  2. reward-concept（奖励记录）：面板+标题牌+关闭钮、行卡两态清晰（可领取金边暖金字 vs 已领取压灰）、分页钮成型——通过。空态"暂无记录"用面板+实时字，无需切片。
  3. reward-receipt-concept（奖励明细）：标题牌+来源行+基础已到账/额外获得两段数值+金卷轴领取钮——通过。已领取态可运行时压灰或加切一张变体（可选）；数值接 Rules.Save.rewardReceipts 真实收据。
  - 复用裁定（省图集位）：标题牌、金/青主次按钮、关闭钮、分页钮优先复用工程现有同族切片（map-title-plate 族、prep-btn-gold/teal、map-btn-secondary 族）；美术只切新键：prep-modal-panel、prep-skill-card/-active、prep-btn-close、属性三栏条底、战力牌底、三 chip 底、校验装饰线、reward-modal-panel、reward-row-card 两态、receipt 金卷轴钮。
- **Portal 尺寸裁定（依用户最终缩放规则二次修订）：方案 C 重出图**。用户 2026-11-26 定稿缩放豁免唯一例外=道具图标，Portal 门户属"全程不得缩放"清单，故否决方案 A（原生纹理+显示缩放 330）。审定：网关合法画布 816×816 或 1024×1024 重出四门，门体在画布内占比约 1/3 → 像素对像素切出原生 ≈330±16px 元素 → 显示=原生零缩放；已交付 ~715px 切片造型合格、尺寸不合规，保留作风格基准不入工程。specs.md §0.1 第 6 条与 §3 已同步修订。开发侧：importer 分支尺寸、GuxuDungeonCourtyardCheck 尺寸断言、总览/详情页槽位随原生尺寸适配。
- Portal 造型实看：四门同族（拱门+台阶+云雾+门内景），按秘境主题分化（forge 熔岩暗石拱 / spirit 白玉紫曜拱等），与主界面古铜金/云雾山水一致，造型方向通过（重出仅调尺寸构图，风格不变）。
- 下一步：美术重出 Portal（方案 C）+ 切三张弹层无字图集 → 开发接入（战前准备 prefab 重皮、收益/奖励弹层换皮、Portal 双页装载）→ 设计师试玩验收。
- Portal 方案 C 重出裁定（2026-11-26 21:24，五轮收敛后）：①**接受 ~365px 原生零缩放显示**——模型在该风格下的尺寸下限已实证（绝对像素指令无效，2×2 母版格面积 15%→10%→8%→去锚定稳定在 ~360-390px），继续收敛收益递减且会牺牲造型；用户规则的核心是"显示=原生不缩放"，v4/v5 原生显示即完全合规；Portal 为独立浮动元素，±30px 不影响对齐逻辑。②**选 v4 造型锚定组**（`portal-v2/processed-styleanchor-v4/`，362-389×340-367）——实看 forge/spirit 与已通过风格基准（金焰顶饰/环形门洞/云雾台阶）几乎一致，v5 无锚定组纹样演化偏离家族（forge 破损拱无顶饰、spirit 星云洞不贴基准）。布局约束同步开发：Portal 独立元素按各自原生尺寸设 RectTransform（建议总览四门台阶落地线对齐）；**详情页头原 100×100 槽无法容纳 ~365px 原生门体且不得缩放**——页头要么按原生尺寸重排（放大页头区），要么本批不挂页头 Portal（维持空缺改用其他装饰），由开发评估后二选一，不得缩放顶替。自检核验：无字/透明/双附件/模型档位均达标，未以缩放顶替，如实上报合格。
- 附带复核（同轮）：①世界地图奇数章重切 `worldmap-fix-20261126/processed/ch-1/3/5/7/9`（324-338×154-160）——抽看 ch-1/ch-9 绶带完整、章体图案正确、邻章不混入，自检 5/5 PASS 数据齐（W1 修复达标；W2-W8 仍待开发重排）；②C0 无字图集 15 键就绪（`batchc-20261126/art/atlas/`，含按设计师意见补画的 prep-toggle-off/on 两态），双附件/无字/清雾达标。**接入期硬约束提示**：图集元素原生尺寸远大于概念稿显示尺寸（如技能卡原生 654×119 vs 概念 ~330×86），按用户零缩放规则不得缩放显示——720 宽下技能卡须改**单列四行**重排（其余面板类走九宫格拉伸不受影响），收益行卡同理按原生宽度单列排布；开发接入前按 placement-*.json 原生尺寸重算版式，不要按概念稿 2×2 硬排。

## WORLDMAP-C0-MERGE-20261126：世界地图返工 + C0/Portal/图标/720 分辨率合并接入验收 — 部分通过，三处需 P1 打磨轮

- 逐元素对照标准验收（证据 `Logs/qa/worldmap-shots/`、`batchc-shots/00—05` 22:26、flowcheck 22:14 PASS、控制台 0 错误）。完整对照表与返工清单 R1—R7 见 `Reference/ReskinAB-20261126/ACCEPTANCE.md` 第 10 节。
- **通过**：世界地图 W1—W8 全闭环（绶带 10/10 对称、章名落牌面、用字正确、锁定不压暗、页头金匾+副题、双页签、进度真实）；Portal 四门 v4 造型（家族一致原生显示）；图标重拼运行生效（灵尘青瓷盂/玄铁金纹锭，与审计方向一致）；收益明细弹窗；720 分辨率下世界地图/古塔/排行/秘境详情版式。
- **需返工（R1—R6，一个 P1 打磨轮覆盖）**：R1 战前准备特性图标深色方块占位；R2 文字叠压裁切（攻击力压卷轴端、基础战力/会心/校验首字贴边）；R3 技能图标圆环半出血卡外（附 P2 红圈关闭钮偏离家族、双✓、选中名对比弱）；R4 旧轨 modal 层 letterbox 黑带系统性露出（系统性 P1）；R5 秘境总览页头深色板带+门前占位方块/灰块+门名深条横切（P2 按钮裸色块）；R6 奖励记录行卡两态未生效+行内第二行文字对比度严重不足（两态切片已产出未接线）。R7（P2）世界地图卡面透明感不均+副题偏淡。
- 自报偏差裁定：三切片弃用改实时文本=接受（R2 必修）；页头不挂 Portal=接受；reward 走旧轨 modal=接受（R4/红钮随修）；**奇数章 ≤6% 拉伸=不符合零缩放规则需整改**（优选母版补齐奇数卡宽度至偶数一致，备选原生居中接受参差）。
- 存档纠正：高级号 MD5 不变；默认账号 fd22 出现游玩型推进（160→170 关等，非测试消耗），请与用户确认是否本人游玩；后续轮存档声明分账号逐一列明。
- R1—R7/P2 打磨轮复验收口（2026-11-26 22:58）：**R1—R7 全部清零，世界地图 + 批外弹层（战前准备/收益记录/奖励明细/秘境总览）+ Portal 四门 + 图标重拼 + 720 分辨率整块验收关闭**。复验要点：战前准备特性行纯文字无方块、属性文字入栏、技能环收进卡内、单✓、家族关闭钮、满幅山水底无黑带；秘境总览页头浅色化、占位块移除、门名直排、按钮换青玉切片；奖励记录行卡两态分明（金绿可领取/银白已领取）且行内文字可读；世界地图零缩放新卡位列对齐、牌面对比改善；flowcheck 22:58 PASS、控制台 0 错误、存档分账号 cur==bak。自报限制裁定：ch10 垫层 P3 接受（下批重切捎带）、"敌方特性"首字邻弧饰 P2 待办（标签右移 10—20px）、claimed 银轴配色 P3 接受、OpenModal"×"文字钮 P2 待办（公共控件批换 close.png）。剩余 P2/P3 待办汇总见 ACCEPTANCE 第 11 节。

## OPENMODAL-20261126：公共弹窗骨架换皮复核 + 存档残留事件备案

- **OpenModal 骨架换皮：有条件通过**。实拍 `Logs/qa/openmodal-shots/00-account-panel.png`：羊皮云纹面板（relic-modal-panel 族）+ 家族关闭钮 + 内容/按钮可读，数据真实（高级体验账号提示与退出/切换账号按钮）；reward 明细弹窗回归通过（`batchc-shots/04` 新拍：布局不变、关闭钮家族色、无黑带）。遗留 P2：**弹层标题"账号"悬在面板外左上角**，与奖励明细"标题嵌面板"样式不一致——OpenModal 为账号/鉴宝/图鉴等通用弹窗共享骨架，标题位置问题会复制到全部通用弹窗，下轮把标题移入面板或加题牌（接口零改动的前提下仅调布局）。
- **存档残留事件备案**：结算取证第 1 轮真实战斗在高级体验号存档留下一条"第1关"reward receipt 测试残留（对象级快照还原未抹掉）；开发已从 cur/bak 清除（68→67 条，未翻倍未领取，删除无副作用），SettlementShot 工具改为**存档文件级字节还原**杜绝再犯。设计师已核对当前高级号 MD5=70093b7f…（与开发上报清理后一致，fd22 不变 f2b9…），**后续验收以 70093b7f… 为高级号新基线**。默认账号 160→170 游玩推进仍待用户确认是否本人试玩。
- 待办衔接：结算页两态效果图（batchc1）出齐后，连同 OpenModal 标题位置修复一起验收。

## C1-SETTLEMENT-20261127：结算页两态接入验收（真实战斗取证）— 通过，C1 收口

- 取证：`GXDL/QA/Settlement Shot (victory/defeat)` 实跑——胜利态第 1 关真实战斗（×3 加速）、失败态探测无自然必败关后回退 stage200 必败模拟（回执如实 WARN）；**存档文件级字节还原生效（跑后高级号 MD5=93375548… 与基线一致零残留）**；实拍 `Logs/qa/settlement-shots/00/01`；flowcheck 00:01 RESULT PASS；控制台 0 错误。
- 逐元素达标：Panel/头部插画两态（金拱凯旋/残拱败北）/Result 绶带大字/Stage 卷轴/基础奖励金匾（破封符+2 灵尘+20 修为+5 与第 1 关规则一致）/Stat 四格真实战斗数据/双倍横幅真实回据联动/双按钮/家族金×；失败态"挑战失败不扣除次数与奖励"+整备建议为真实规则动态生成（文案异于概念稿占位）；无黑带满幅。
- 偏差裁定：①面板拉伸 1180 接受（失败态中部留白 P3）；②绶带燕尾溢出 6px 接受（概念稿绶带尾本出牌外，非缺陷）；③奖励数量角标旧深底样式 **P2 小改**（改概念稿右上金标签，随 C2 前小修）；④unlock/双倍并存紧排——本次未复现并存态，接受为 P2 打磨，**要求开发补并存态实拍**（第 5 关精英或里程碑关）。
- **C1 结算页收口**。下一步 C2 弹窗族（账号/鉴宝/遗宝图鉴/品质数据/重置天赋，OpenModal 骨架就绪，含 OpenModal 标题移入面板小修）。详细对照见 `Reference/ReskinAB-20261126/ACCEPTANCE.md` 第 12 节。

## C2-POPUPS-20261127：五弹窗族接入验收（含捎带小修核验）— 通过，C2 收口

- 证据：`Logs/qa/c2-popups-shots/00—04`（00:14）、settlement-shots `01-settlement-milestone`（unlock/双倍并存态）与 `00-victory`（新角标）、`_tag-crop.png`、回执 c2-popups-shot.txt RESULT DONE、flowcheck 00:16 PASS、高级号 MD5=93375548… 未变、控制台 0 错误。
- 五弹窗逐张核验：①账号面板——OpenModal 标题"账号"已移入面板内（捎带小修落实）；②鉴宝台升级（唯一代码改动）——五行品质当前/下一级概率各自合计 100%（4/22/33/29/12 → 0/18/32/34/16），升级消耗 15000 与拥有 237032 均真实存档值，金钮可用态；③遗宝图鉴——转 prefab 轨（旧轨退役），12 件装备重设计图标+名称阵列、金框槽位，家族一致；④装备品质数据——5 品质×3 阶攻/生/防全表单调递增、"按当前部位·遗域等级计算含部位权重"真实口径标注；⑤重置天赋确认——语义完整、确认钮真实（背景页 剑意6/9、悟道点3874 实拍一致）。OpenModal 标题小修同步落于鉴宝台/重置天赋弹窗。
- **角标争议裁定（以运行实拍为准）**：milestone 与 _tag-crop 一致显示**裸墨字数量（+7/+150/+3）贴图标右上，无金底标签**——开发自述"金底右上清晰"与实况不符，予以更正记录。裁定：**裸墨字定稿达标**（羊皮底上可读、无深色块冲突、无需新切片），原 C1-③"金底标签"改判为 P3 可选（如需贴概念稿再派 125×48 金标签小图）。"无缺切片不需派美术"确认成立。
- ④并存态补证达标：第 20 关里程碑实拍 unlock 卷轴（"新开放：灵玉镶嵌/灵玉秘境"真实规则）与双倍横幅并存、纵排无裁切。
- 遗留 P3：品质数据弹层为裸羊皮纸无框无关闭钮（与四张新骨架弹窗不一致，数据表页简洁处理可接受，公共控件批顺带统一）；图鉴面板下部留白。
- **C2 收口**。下一步 C3（Loading+开场）。

## C3-LOADING-STORY-20261127：Loading 页与开场故事评审 — 达标，保留现状结项（无美术轮）

- 评审对象：`ResourceCache/batchc3-20261126/refs/00—06`（Loading 720×1280 早/晚双阶段 12%→85%、开场三镜、720×1600 长屏两页）；specs §4 五条流程契约逐条核对。开发取证确认两页已是成品级换皮（非占位），设计师按新审美标准复验通过。
- **Loading**：整幅主视觉（书法金 LOGO+城徽、主角崖顶远眺云上仙城与双环门、花瓣粒子）+ 青玉绿条暖金框进度条，百分比 12%→85% 单调真实、阶段提示运行时渲染（"正在加载场景与角色……"→"加载完成"），§4 契约 1/2/4 满足；青玉/暖金/云雾与主界面家族完全一致。
- **开场叠层**：序章章头（遗石初鸣；镜一"云上仙城·盛世"鲸游云城 / 镜三"仙宫崩落·古石封存"鎏金封链坠落宫阙）电影级立绘，字幕系统（旁白+说话人）与"跳过动画"钮运行时渲染、家族样式位正确，§4 契约 3/4/5 满足；1600 长屏构图适配良好。
- **结论：保留现状，C3 结项，零美术轮**。仅记 P3 可选项（不立项）：开场亮底镜头（镜一/1600 档）字幕底部可加常驻浅色渐变 scrim 保对比度；Loading 无改动。
- 至此批次 C 全部收口：C1 结算（通过）、C2 五弹窗（通过）、C3 Loading/开场（保留现状）。换皮项目剩余待办仅 P2/P3 清单（见 ACCEPTANCE 第 11 节）与真机两档适配、默认账号游玩推进待用户确认。

## C4C5-20261127：养成三页控件切片化终审 + 登录页保留现状确认 — 双通过

- **C4 控件切片化（批准 9 项全交付，全复用既有切片零新美术）：通过**。三页实拍 `ResourceCache/batchc4-20261126/refs/00—02` 逐元素核验：
  - 槽位锻造：12 槽金框品质格+重设计图标+等级角标、兵器/品阶切片签、锻造加成羊皮面板（攻/生/防 +192/+1440/+48 与 玄铁 77/78、灵尘 1247/237032 真实存档值互证）、"已达当前上限"禁用态+"获取玄铁"按钮、页脚真实资源条——按钮/面板/页签全部切片化，环境带保留。
  - 悟道天赋：夜空环境保留、三系切片页签（攻伐金选/御守/灵息）、九节点环+连线+等级、羊皮详情面板（剑意 6/9、消耗 14、可用 3874 真实）、修习金钮+免费重置/获取悟道点。
  - 灵玉镶嵌：库存 16/12 类别签/双镶孔（赤曜攻击 4 级+3 级、攻击力+64）/四系玉签/1—6 级库存格（2/0/0/0/0/0）/详情面板（+8、拥有 2、目标镶孔 1）与 3合1 规则（1级×3→2级×1）全真实。
  - P3 记录：forge 背景带状拼接、gems 玉签"赤曜·攻击力"两行折行、库存格深色小角标——均不阻断，公共控件批顺带。
- **C5 登录页：确认保留现状**。实拍 `batchc5-20261126/refs/` 双比例——整幅主视觉+青玉登录面板（TapTap 登录/手机验证码/获取验证码/验证并登录金钮/协议勾选/适龄提示/健康忠告/实名说明）成品级且认证要素齐全；login-shot 回执证实 LoginView.prefab 实例=无（死轨无引用）、旧轨认证按钮清单完整无测试替身。裁定：登录页不动（认证敏感、零收益改动），LoginView.prefab 死轨保持原状。
- 证据：flowcheck 00:49 RESULT PASS、prefab 21 页重建 0 null、分账号 MD5 无漂移（高级号 93375548…）、c4-shot/login-shot 回执 RESULT DONE+RESTORED。
- 下一步：全游戏高级账号测试用例自测（flowcheck 25 断言 + INVENTORY §6.2 新增 9 条断言 + 8 维度用例），测试方案先送设计师审。

## BATCHC1-20261126：结算页两态效果图方向审查（通过，附图集切片约束）

- 审查对象：`ResourceCache/batchc1-20261126/art/concept/settlement-victory/defeat.png` + `preview/compare-refs-vs-concept.png` 四联对照；specs 节点契约（Settlement Panel/Emblem/Result/Stage/Reward Heading/Reward Icon·Label/Unlock/Stat 0—3/Bonus/Challenge/Growth/Close）。双附件合规（main-ui.webp + refs/00/01 两态实拍）。
- **方向通过**。羊皮纸金框家族、亮底深字（解决旧轨暗底暗字）；两态分明：胜利=金绶带"破阵凯旋"+战利品+解锁下一关+双倍领取、失败=青灰绶带"重整行装"+整备建议+"挑战失败不扣次数"（真实规则）；四项统计表格、双按钮（金主/青次）、金×关闭齐全；层级完整、主操作唯一；徽记位以门拱插画承载，贴 settlement-emblem 门拱语义。
- **裁定①（胜利态概念稿 941×1672→LANCZOS 720×1280，scaled=true）**：**接受**——概念稿属方向参考，非生产资产，缩放不影响零缩放生产链；但该缩放稿**不得作为图集/切片来源**，图集批次必须按母版原生密度像素对像素切出。
- **裁定②（两态面板宽度不一）**：图集批次**统一面板模板**——一张九宫格面板两态共用，状态差异用头部插画（胜利金拱/失败残拱两张）与分区显隐表达，不做两张不同宽面板。
- **图集切片三条硬约束（随派单）**：①绶带/卷轴牌/统计表格框全部无字化（破阵凯旋、重整行装、关卡名、战利品、解锁下一关、回合/输出/承伤/治疗等字样一律运行时渲染）；②头部插画**原生宽≈面板显示宽（~660—690px）**——出图时在母版内按该占比构图，重蹈 Portal ~715px 超宽不可缩放教训（面板九宫格可适配，异形插画不可）；③整备建议 chip 为新增信息节点——接入时文案必须由真实战斗/养成规则生成，本轮无法实现真实规则则先不接入该节点（切片可备）。
- 附注：旧 settlement-victory/defeat-emblem（512×256）被新头部插画取代，开发接入时可退役其引用（保留文件避免断链）。下一步：美术按约束出无字图集 → 开发结算接入（OpenModal 标题小修先行完成）→ 设计师试玩验收（含胜利/失败两态真实战斗取证）。

## WORLDMAP-REWORK-20261126：世界地图（十域地图）用户否决追溯复核与返工立项 — P1

- 用户以 `Logs/qa/user-report-worldmap-1126.webp` 对照 `Art/寻虚/效果图.png` 判定该页（FIVE-SYS-20261125 已验收项）不合格；设计师追溯复核**确认成立**，逐元素差异 W1—W8 全部 P1，详见 `Reference/ReskinAB-20261126/ACCEPTANCE.md` 第 9 节。要点：①奇数章缺竖绶带——根因 `ruins-20261125/processed/ch-1/3/5/7/9.png` 切片错裁（绶带被裁出框，偶数切片完好）；②章名压立绘；③"通关/通过"用字不符、"进入遗迹"贴边裁切、页头金匾+副题缺失、底部双页签待核。
- **流程教训（全轮次执行）**：视觉验收必须逐元素对照效果图（存在性/位置/用字/层级/状态），可读+联动+无报错≠视觉通过；已验收页面遇用户对照证据须重新逐元素复核，不以既往记录抵销。C0 概念稿已按同一严格度对照 Bind 契约复核（prep 缺 Prep Auto Skill 开关节，已列入切片补充）。
- 返工标准：切片重切逐张自检 → 720×1280 实拍逐元素对照（绶带 10/10、四行落牌面、距边≥12px、用字一致、进度入牌面、入口不裁切、页头金匾+副题、双页签）→ 三态/链路/进度实时回归 → 交付逐元素对照表。状态：**rework-required（待派美术重切 + 开发重排）**。

## ICON-AUDIT-20261126：道具/装备图标风格审计（授权重绘批次依据）

- 审计对象：`Assets/Resources/Game/Guxu/Expansion/Icons/item-icons-20261110.png`（903×903，125px×7×7 格；ICON-125-20261116 重设计批打包，provenance=approved PNGs 确定性拼图）。资源 7 + 装备 12 + 灵玉 24 + 品质框 5 + 槽底 1；各系统奖励图标（GuxuUiArt.BattlePrepReward 0-5）即其中资源六件，宝石走 Gem(encoded)。对照锚点：主界面青玉/古铜/暖金家族（style-reference/main-ui.webp）。仅看现有图，未占编辑器。
- **建议重绘清单（按优先级）**：
  - P1：① resource-dust 灵尘（紫灰土堆，闷暗读作碎石；建议青瓷盂盛青金雾尘，加暖金光点）——全场最高频货币；② resource-ore 玄铁（近黑低对比，暗槽上读作木炭；建议黑铁锭叠+金纹锻痕/冷蓝高光）；③ quality-1..5 品质框（素细线方框，与新版金色雕花槽位族完全脱节；建议青玉/古铜金雕花框五色：白/绿/蓝/紫/橙）；④ equipment-02 白翼（西幻天使翅、亮白无族色，仙侠语境最违和；建议灵羽背饰+青金羽尖）。
  - P2：⑤ equipment-03/04/05 靴/腰带/护腕暗色皮具三件（近黑低对比；提亮材质+古铜扣件/玉嵌）；⑥ slot-background 槽底（纯深青方块；改用 map-slot-reward 圆金槽族或重出同族）；⑦ equipment-01 头饰（剪影含混）。
  - P3（可选润色）：⑧ resource-seal 破封符略提饱和；⑨ equipment-00 剑格暖金化；⑩ equipment-11 白袍加暖边；⑪ equipment-09 旗幡提亮。
  - 通过不动：resource-insight（玉璧）、resource-exp（铜香炉）、resource-chest、resource-stone、equipment-06 葫芦、07/08 玉佩项链、10 紫金球、灵玉 24 张（四色六阶簇状升级可辨，风格可后批统一鎏金纹但非必需）。
- 重绘批次约束：125×125 逐张出图（沿用 ICON-125 流程与确定性拼图），无字、透明底、双附件（风格参考+现图对照），道具图标属缩放豁免类；重绘后仅替换对应 approved PNG 重拼图集，键名与 GUID 不变。

## FULLTEST-20261127：全游戏高级账号自测方案（设计师作者稿，已自审）

- 方案落 `Reference/BatchFull-20261126/TEST-PLAN.md`，要点：34 断言扩展回归（既有 25 + 新增 N1—N9 对应 INVENTORY §6.2 缺口；N7 长屏维持专用 QA 不并入 flowcheck、N9 旧轨去留待开发确认）+ 8 维度 24 条用例，分三次 Play 串行（S1 只读回归 / S2 操作联动与失败保护 / S3 中断恢复·双比例·收尾）。
- 断言全部挂真实数据源（Rules.Save / GuxuStageRules / Stages.json / EquipmentTiers / 文件 MD5），Toast 以资源 delta+按钮态替代瞬态断言；S2 真实扣费/领取一律走真实 UI 点击，C5/C6/C7 操作后文件级还原；夹具不新增账号（stage 反射只读）；高级号基线 93375548…、fd22b 只读列席。
- 通过判据：34 断言全 PASS + 资源 delta 与规则值精确相等 + 分账号 MD5 无未声明漂移（含 rewardReceipts 条数核对）+ 控制台 0 错误 + 设计师抽验复跑（S1 全部 + S2 三条 C1/C2/D1 + S3 一条 G2）。待开发按方案执行，产出物与验收表路径见方案 §6。

## FULLTEST-CLOSE-20261127：全游戏高级账号自测复验收口 — 通过，全项目收口

- 设计师按 TEST-PLAN §7 复跑抽验（全部亲跑）：S1 全量回归 98 断言行 0 FAIL（N1—N9 全过，两态绶带/页眉=存档值/弹层开关实证）+ S2 三条（C1 购买 delta 精确 ±0 且幂等再购、C2 双倍领取全链（回据 doubled=true→按钮 disabled→灵尘 delta=20）+ D1 必败零发放零扣次零回据变化）+ S3 一条（G2 战斗中退出回章节、无结算残留、资源零变化）；三次会话跑后高级号 MD5 均==基线 93375548…（文件级还原实测零残留）。开发全量回执抽读：S2 59 PASS、S3 30 PASS（E1 八页双比例关键词断言 16 条全过）、0 FAIL。
- 两项声明裁定：①fd22b MD5 变化（bdef582a）解释**成立接受**——设计师独立核验该号为 stage=1 新手号、rewardDay 已滚至 2026-11-27、dungeonClaims 本为零，01:11 误启动 Play 跨天 RefreshDaily 属正常日刷新语义非测试写入；**附带更正**：该号前日"主线 160→170"表述有误，实为 exp 前期经验推进（已在 ReskinAB ACCEPTANCE §10 更正），后续以 bdef582a… 为 fd22b 观察基线。②N9 SKIP-CONFIRMED **确认关闭**——DifficultyView 为回退死轨，与 LoginView.prefab 同口径保留不动。
- 验收表：`Reference/BatchFull-20261126/ACCEPTANCE.md`（TEST-PLAN §6 交付物，通过判据七条全勾）。
- **全项目收口**：换皮全批（A/B/C1—C5/控件切片/Portal/图标/720 分辨率/世界地图返工/全量自测）全部通过关闭。遗留不阻断待办：P2/P3 清单（ReskinAB ACCEPTANCE 第 11 节）、真机 720×1280/1600 两档实机适配、fd22b 游玩推进待用户确认。

## UI-BACKGROUND-20261127：背景归属与界面生命周期 — technical-verified

- 用户要求：主界面独占自己的背景；其他系统自己的背景放入对应界面 prefab 并随界面生命周期。负责人：本轮 `game_developer` / `ui_background_ownership`；未生图、未打包（not-requested）。
- 实现：移除 `OpenScreen` 的 Page Frame 公共底图及 `Clear` 的 View Backdrop。18 个相关 prefab 内背景/遮罩增加 `UiViewportBackground`；主界面引用原 home-bg，Forge/Gems/Talents 旧轨仅复用其 prefab 背景节点，未迁移整页。Home/Forge/Talents/Gems 四张背景改为持久 Sprite 引用，纹理像素及 GUID 保持。
- 生命周期：切页通过 UiManager 关闭缓存页；透明背包、战前/结算保留来源背景。取消销毁公共页框后，修正缓存页根布局冲突，固定构图由宿主 FitPrefabPage 负责；防止 Home 重入重复添加氛围组件。旧 Page Background Audit 的页框断言同步改为 prefab 自有背景断言。
- 本轮运行：Unity 2022.3.62f3c1，720×1280 / 720×1600 / 2048×1536；12 个 prefab 主页面逐页切换、背景覆盖与内容中心，Home 同帧重入、背包与战前真实关闭按钮、3 个旧轨成长页背景覆盖，共 182 PASS。最新 `runtime-check.txt` 2026-11-27 17:11:57 +08:00 在 Game View 恢复断言后写 RESULT PASS；初跑清理异常与洞府重入偏移均已修复，初跑记录单独保留，不作通过证据。
- 证据：`Reference/UiBackgroundOwnership20261127/DELIVERY.md`、`runtime-check.txt`、三比例截图、`prefab-check.txt`、`guid-check.txt`、`compile-result.json`、`save-verification.json`、`restoration.json`。22/22 UI prefab .meta 不变；三个账号及其 .bak 共六文件哈希不变。最终恢复播放与锻造页，见 restoration。
- 验证边界：本轮为背景归属、切换和有限截图技术自测；不宣称全玩法/完整视觉设计验收、完整战斗结算链、付费流程、打包或真机通过。登录/Loading/开场及未启用旧回退界面未重构。

## 2026-11-27 主界面四处标注调整

已完成：顶栏使用共享符令/灵尘图标与无符号圆条；古石按用户指定 (305.85,-437)、256平方、1.5缩放，破碎中心/回退碎片匹配；任务Y=-1000完整显示；底部导航背景在Home prefab内铺满视口底边且按钮固定尺寸。720×1280/720×1600运行、五导航/任务点击、无扣费演出与恢复通过。实际范围、截图、编译及存档观察见 Reference/HomeFourAdjustments20261127/DELIVERY.md；保留恢复后观察到的高级号进度，不覆盖用户存档。未生图/打包/真机测试。

## 2026-11-27 全局点击特效接入 — static/compile-verified

接入用户 PortableClickEffect.unitypackage 的必要资源并保持原GUID，排除Demo；主场景独立根唯一实例覆盖登录及所有游戏界面、按钮和空白处的左键/触摸开始。复用原输入去重与0.52秒效果复用，适配URP加法材质和粒子层级，使用720×1280/.5缩放基准。静态资产、ShaderUtil及编译检查通过，控制台0错。按用户“修改完即可，我来运行时验收”指示，未Play/点击/截图/运行或真机验收，编辑器保持停止。证据：Reference/PortableClickEffect20261127/DELIVERY.md。

## 2026-11-27 主界面破封作为共用按钮 — static/compile-verified

新增Shared/GoldButton.prefab，主界面破封与资源秘境页7按钮真实嵌套复用同一无字底图/状态；原图增左右切片并按高度保形。页面文字、原点击Rect及功能保留，补齐Enter子按钮回调和与门体一致的锁定状态。Home前轮四项与页面背景归属保留。编译0错、Edit Mode来源/布局/监听器/状态检查通过；用户自行运行验收，本轮未Play/点击/运行截图、未生图/打包。详见Reference/SharedGoldButton20261127/DELIVERY.md。

## 2026-11-27 世界地图局部清理 — static/compile-verified

按明确路径仅删除第一章Card Backing，保留其它章背板与全部章卡点击/状态；删除底部快捷入口和统计及其活代码绑定；Header Back保留原位置和命名，复用GoldButton并显示“返回”回Home，不替换古墟标题。生成器、旧回退实时交互/文字和相关旧QA断言已同步，正常页面背景归属保持。编译与编辑模式定点/关联检查通过；未Play/运行截图，用户自行验收。详见Reference/WorldMapCleanup20261127/DELIVERY.md。

## 2026-11-27 WorldMap ChapterItem共享模板 — edit-mode-verified

WorldMapView改为单ChapterItem模板+十份纯美术配置，按原规则快照创建并复用Chapter 1..10/Hit。保留各章Sprite/原生尺寸/偏移/文字样式与解锁状态、共享返回/背景/已删除底栏。以本轮实际备份为准，十章此前均无背板，模板与生成器不复活背板。编辑探针逐项布局比对、多轮刷新/关闭重开/缩减再增长/缓存恢复、单次正确回调通过；编译0错、console0错。未Play/运行截图，用户自行运行验收。详见Reference/ChapterItem20261127/DELIVERY.md。

## GAME-SERVER-20261127：游戏账号与社交服务器 — technical-verified

- 用户要求创建服务器目录，实现登录用户验证、游戏改名、聊天及好友。实际复用既有 Server/ Node.js 24 + SQLite 服务，由 game_developer `/root/game_server` 实现，主会话复核。服务端代码和测试归开发，根忽略规则与项目记录归主会话；美术/Unity/打包 not-requested。
- 保留短信账号与现有客户端社交协议；新增 TapTap 官方凭据验证换游戏会话、世界聊天、消息分页、好友拒绝/撤回、健康检查和过期记录清理。昵称/好友/私聊/世界消息持久化，权限以服务端会话为准。
- 本轮 npm test 19/19 PASS：旧11项回归及新增8项，包括伪造与过期凭据、昵称冲突、好友权限、私聊隔离、分页/限流、重启持久化、旧schema升级、独立进程启动。主会话已读实现、测试及报告；未重复执行相同测试。
- 交付说明 Server/README.md；证据 Reference/GameServer20261127/DELIVERY.md、server-tests.txt、files-sha256.json。根 .gitignore 取消整个 Server 排除，Server/.gitignore 继续排除凭据/数据/依赖。本轮相关原文件已备份，无覆盖其他修改。
- 边界：服务端技术自测完成，未部署或真实短信/TapTap 联调；Unity TapTap 换票及世界频道 UI 尚未接线，现有手机号/好友私聊协议保持。未操作真实玩家库、Unity或真机，未验证生产负载；当前单实例，运营审核及数据保留策略另行实现。

## CODEX-ENTRY-20261127 — 图鉴条目按数据实例化
- 用户目标：CodexEntryItem 替换 Codex Entry Root/Entry，由 CodexEntryRoot 根据数据生成。
- 状态：technical-verified；执行角色：game_developer（/root/codex_entry）；build：not-requested。
- 实现：新增 CodexEntryRoot / CodexEntryItem 组件，沿用现有 Item prefab 美术及真实 CodexSnapshot；移除静态条目，按数据生成/回收，重复刷新复用；同步定向迁移及生成器。
- 验证：编译 0 error；隔离实例 Edit / Play 专项 PASS，覆盖数量变化、数据绑定、点击、禁用、重绑、重入与表格开关；运行截图 720×1280 可见 12 条。原存档 SHA256 前后一致，编辑器恢复未播放且场景无 dirty。
- 证据：Reference/CodexEntry20261127/DELIVERY.md、codex-runtime.png；Logs/qa/codex-entry-edit.txt、codex-entry-play.txt。
- 未验证：完整登录流程、长期数值、打包、安装包及真机；本轮未变更规则或生成新美术。

## CODEX-QUALITY-20261127 — 图鉴品质数据弹窗重设计
- 用户目标：重设计截图所示品质数据弹窗，文本按品质分色。
- 状态：delivered（本轮限定编辑器范围，2026-11-27）；设计师 /root/codex_quality_redesign，开发 /root/codex_quality_redesign/quality_implementation，美术其下quality_art；build：not-requested。
- 范围：仅 CodexView/Tier Table，保留图鉴主页和刚完成的数据生成；五品质三阶分组、层级与数值对齐、真实品质色与浅底对比、返回焦点。
- 数据：沿 EquipmentTiers 与当前部位/lootBand 计算，不改公式和玩家状态。
- 流程：指定来源完整概念→设计审核→无字透明图集→开发定向接入→技术自测→独立体验验收。
- 验收/归属/限制：Reference/CodexQuality20261127-r01/DESIGN-AND-ACCEPTANCE.md；资源缓存 ResourceCache/CodexQuality20261127-r01。当前尚无本轮通过结论。
- 阶段完成：TierRow 增加真实 Quality，CodexTierRows 直接取 EquipmentTiers.quality；12部位×10遗域段×15档=1800行校验通过，原标签与攻血防未变。只做非播放预览场景验证，未登录或写存档/Prefs。
- 阶段阻塞：Chrome已有指定Gala标签，但CUA选标签CDP超时，原生窗口最小化且文档支持的launch_app恢复失败，无法核模型或上传两类参考。receipt明确not-uploaded/未提交生成；没有新概念、图集、布局、颜色接入或体验验收。主会话已请用户恢复已登录Gala窗口，等恢复后按原授权继续。
- 恢复尝试：用户回复已恢复后继续使用原任务链；原生Chrome AX可读并正常Raise，CDP/截图连接仍异常。随后用户物理Escape停止Computer Use，工具禁止本turn继续，已停止操作；两类参考仍未上传、概念与图集未生成。不得把品质数据准备视为视觉交付。开发状态见 Reference/CodexQuality20261127-r01/DEVELOPMENT-STATUS.md。
- 协作保护：开发链未改/保存CodexView.prefab，但发现其哈希已有外部变化，已保留；续作需重读并备份当前版本，不能覆盖回本轮旧备份。
- 再次续作：用户明确授权继续浏览器操作，撤销此前Escape停止；沿既有开发/美术代理继续完整概念、资源、接入与验收。1800行Quality准备保留，网页模型/上传与新视觉仍待实际完成后记录。
- 职责澄清：用户明确界面设计交给 @art_designer；复用现有 quality_art。具体视觉方案、构图、配色、概念与图集由美术负责，设计师文档只作需求/验收约束与内部验收，开发负责接入。
- 概念进展：Gala已恢复，双参考真实上传，实际gpt-image-2.6-sunburst/1K/9:16/PNG生成并下载concept-r01.png。设计师实际审图方向通过，五品质印记与每组三阶分隔、列对齐、标题/返回层级清楚；修正移除额外X、运行时品质全文分色并剥离所有文字与外部背景。审核见Reference/CodexQuality20261127-r01/CONCEPT-REVIEW.md，仍待图集/接入/最终验收。
- 最终交付：Images Playground实际gpt-image-2.6-sunburst、三参考生成无字图集，九元素清雾切片接入；仅Tier Table定向迁移，主页与最新外部修改保持。真实Quality/Level绑定，五品质印记、三阶分组、品质全文色、居中标题、单一返回完成。
- 最终验证：编译0错/1既有警告，三尺寸技术1080行/72次指针开关与遮罩通过。设计师独立条目→返回→换条目/重开及750×1334/1624、2048×1536、375×667实际体验通过。原6存档SHA一致，所核两个Prefs路径仍不存在，已退出Play且场景无dirty。证据Reference/CodexQuality20261127-r01/DELIVERY.md、EXPERIENCE-FINAL.md。无打包/安装包/真机或完整登录流程结论。

## CLIENT-SERVER-20261127：Unity社交接入 — delivered（登录按用户要求暂缓）

- 用户目标：TapTap登录、改名、好友、世界聊天接现有Server，完成联调和自测。设计师 /root/client_server_integration，开发 /root/client_server_integration/client_implementation；build/deploy/art：not-requested。
- 代码/配置/QA归开发，设计文档与体验验收归设计师；Unity串行交接，先保护原存档/Prefs及其他任务修改。
- 规则与验收：Reference/ClientServerIntegration20261127/DESIGN-AND-ACCEPTANCE.md。重点为正式鉴权门控、Tap存档兼容、服务器确认改名、两账号好友状态、世界/私聊隔离分页、过期/断线/切账号与轮询生命周期。
- 交付分层：真实HTTP本机联调、隔离上游fixture测试、真实Tap供应商/真机分别记录；缺真实配置不冒称通过。当前实现与验证进行中。

- 用户最新范围修订：先不处理登录，只处理改名、好友和聊天。停止TapTap换票实现，精确撤回本轮不再需要的登录改动；保留必要社交会话边界修复。本轮以现有体验账号做隔离真实HTTP联调，真实Tap配置不再阻塞社交交付。

- 最终交付（2026-11-27）：改名服务端确认/Home同步、好友搜索申请接受拒绝撤回删除、世界/私聊分页与4秒轮询、草稿保留重试、账号/页面生命周期接入完成。Tap登录/AccountConfig/Loading与本轮前一致，仅补社交身份读取和清理。
- 技术：Server19项回归、Unity客户端43/43断言通过，含三组150ms真实指针与1.5秒后台读取重叠；编译0错。发现并修复Unity销毁对象旧回包重开弹层、限流跨账号以及后台轮询吞发送点击。
- 设计师独立：实际raycast指针改名/搜索申请/接受、12汉字显示、r2世界/私聊150ms发送与对方接收通过；720×1280/720×1600正常朝向截图通过。错误方向截图与旧尺寸辅助函数435×774采样不纳最终视觉证据。
- 恢复：最终19:55:08原存档/偏好/GameView/测试开关恢复，4/4既有存档SHA独立匹配，编辑器停止且场景clean。所有本轮Node进程退出记录随DELIVERY归档。
- 证据：Reference/ClientServerIntegration20261127/DELIVERY.md、EXPERIENCE-FINAL.md、DEVELOPMENT-DELIVERY.md、run-20261127-194900/client-tests.txt、designer-r2。登录、部署、打包/真机、真实供应商认证均未处理；普通高级预览沿原登录，社交复跑走文档明确的体验账号菜单/本机服务。

## GROWTH-HUB-REDESIGN-20261129：修行总览优化

- 状态 delivered，范围为编辑器。设计与独立体验由 /root/growth_hub_redesign 负责，开发与技术自测由 /root/growth_hub_redesign/growth_implementation 负责，美术由其下 growth_art 实际生成。构建未申请。
- 范围为 GrowthHubView 及其绑定和生成器，解决首屏留白、卡中文字越界、按钮与资源层级及小屏阅读。四项养成、三项底栏数据和现有导航沿用真实规则。
- 验收和原图哈希见 Reference/GrowthHubRedesign20261129-r01/DESIGN-AND-ACCEPTANCE.md。资源批次为 ResourceCache/GrowthHubRedesign20261129-r01。
- 交付：指定双参考概念及无字透明图集，14 片已导入。首卡前收紧空白，四卡按语义排版，底栏三项真实数值完整，七按钮主标签全拉伸、零偏移、居中。只替换目标视觉内容。
- 验证：编译零错误零警告，四尺寸和十位数文本及七入口真实点击通过。独立验收含 375 宽预览、境界、秘境、主页、战前往返，原运行数据、六存档哈希、五偏好项和原修行页 Play 均恢复。证据 Reference/GrowthHubRedesign20261129-r01/DELIVERY.md。未打包或真机验证。

## SHOP-REDESIGN-20261129：商城界面优化

- 用户目标为优化 ShopView。本轮 delivered，范围为编辑器。设计与体验由 /root/shop_redesign 负责，接入与技术自测由 /root/shop_redesign/shop_implementation 负责，美术由其下 shop_art 实际生成。
- 使用真实配置绑定四商品的单次奖励数量与价格，突出灵尘余额和不足提示，保留既有购买与返回行为。
- 证据与验收见 Reference/ShopRedesign20261129-r01/DESIGN-AND-ACCEPTANCE.md，资源批次 ResourceCache/ShopRedesign20261129-r01。
- 概念已审核，九张无字透明素材通过来源、切片和 Unity 贴图检查。隔离工程编译和四尺寸测试通过，实际购买四种商品与购买失败均通过，独立体验完成购买、返回主页、由背包兑换重入以及 375 宽预览。
- 用户原编辑器自行退出 Play 后定向接入，Unity 自动导入新版预制体并验证五个居中按钮。原六存档和五项偏好比对匹配，保留期间正常游玩的新增文件。交付见 Reference/ShopRedesign20261129-r01/DELIVERY.md，构建未申请。

## RAW-STONE-UPGRADE-20261129：原石升级与界面优化

- delivered，范围为编辑器。用户明确将鉴宝台升级改为原石升级，强调古石破封获得装备的因果并优化界面。设计和独立体验归 /root/raw_stone_upgrade，开发与 Unity 技术自测归其下 implementation，视觉由其下 art 制作。构建、安装和真机验证未申请。
- 范围含主界面入口、升级弹窗、同系统升级通知和相关叙事。现有掉落规则由 `GameRules.RollQuality` 读取 `Save.treeLevel`，已有等级、费用、品质曲线和上限继续使用。当前五档、下一级、灵尘余额与状态从同一现有规则取得。
- 批次 ResourceCache/RawStoneUpgrade20261129-r01，验收见 Reference/RawStoneUpgrade20261129-r01/DESIGN-AND-ACCEPTANCE.md。指定双参考、图片来源、透明图集、实际接入及独立体验分别验证。
- 2026-11-29 17:24 隔离验收：跨四尺寸核对当前与下一级概率、弹窗可读性及真实射线点击。9→10 精确支付 15,000 灵尘，刷新等级、余额与概率并持久化，余额不足和满级禁用再点不动账。固定种子生产破封证明继续按当前原石等级抽取品质。独立验证另通过主界面原石入口、关闭重开及 375 宽状态，详技术记录和 EXPERIENCE-FINAL.md。
- 18:08 主工程接入：原 Unity 自行退出 Play 后正式导入三张切片并定向替换 Home 入口，主 AssetDatabase 验证 Sprite、入口名/图标、原 prefab GUID，16/16 件生产文件哈希匹配验收工程。主档和五偏好不变，唯一变化是正常退出 Play 时轮换的 high 备档，保留新备档。主 Unity 保留最新 Edit 状态。详 DELIVERY.md。

## NICKNAME-RENAME-20261129：主界面改名入口与昵称弹窗

- 用户要求在主角头像下新增「改名」入口，优化弹窗并显示「请输入新名称」。状态 delivered。设计与独立体验为 /root/rename_ui，开发与技术自测为其下 implementation，其下 art 完成设计图和透明切片；开发代理额度中止后由设计师接手最后接入与复跑。
- 原头像和好友入口继续可用。以现有服务校验和保存为准，成功刷新主页，失败保留草稿。只用本机隔离账号验证，生产服务器与真实账号不用于本轮测试。
- 设计与验收见 Reference/NicknameRename20261129-r01/DESIGN-AND-ACCEPTANCE.md。未请求构建。
- 主工程导入两张透明切片，定向更新 Home，保留 prefab GUID。隔离实点通过旧头像与新增入口、两尺寸、空值、离线恢复、重名草稿及最长昵称成功刷新。11 件与主工程一致，隔离存档和偏好恢复，临时进程已清理。交付见 Reference/NicknameRename20261129-r01/DELIVERY.md。

## SCENE-BACKGROUND-20261129：主线与副本战斗场景重设计

- 用户目标：副本和主线剧情中的场景背景参考主界面风格重新设计，突出场景名称，同时简单克制，为角色战斗服务。状态 delivered，限定编辑器；不打包（not-requested）。
- 负责人：设计与独立体验 /root/scene_background_redesign，生产资源接入与技术自测 /root/scene_background_redesign/background_implementation，美术由开发下级 background_art 执行。
- 当前核验范围为 15 张现用背景：10 主线章节、4 资源秘境和 1 古塔。200 主线、40 副本难度、100 古塔层沿现有共享映射，不逐关重复出图。另 3 张未见生产引用的旧图暂不纳入。
- 以主界面通透东方仙山、青玉/古铜/暖金与轻雾为风格锚点，少量远侧标志景物表达名称，中央低对比低细节；重做旧暗黑密集写实构图，去除烘焙字牌与繁复细节。
- 验收规范及场景设计表：Reference/SceneBackgroundRedesign20261129-r01/DESIGN-AND-ACCEPTANCE.md；资源批次 ResourceCache/SceneBackgroundRedesign20261129-r01。每次生成保存主参考与当前真实战斗图双附件证据、实际模型和文件哈希，原 GUID 保留。
- 实际交付：15张完整无字场景重新生成，赤焰/雷泽/九曜采用一次定向修订r02，最终720×1280；指定双附件、实际Image2.6模型和来源哈希已核。仅替换15个Scenes PNG，原GUID/meta、规则、角色、配置和其他UI保持。
- 15键对应340配置的技术验证、19张运行截图及设计师逐图审查通过；独立真实EventSystem交互和实时相机采样覆盖寒月主线10秒150帧、淬兵长屏8秒120帧，技能/普攻清楚，重入/退出和恢复通过。详EXPERIENCE-FINAL.md，不冒称原生窗口点击或真机性能。
- 主工程已通过pipeline定向导入与AssetDatabase核验；15PNG哈希正确、15meta字节不变，7份主存档/备档与5项Prefs及账号作用域保持。主Editor留GxdlMain/Edit/clean/idle，控制台错误0，本轮隔离进程退出。详TECHNICAL-DELIVERY.md及SCENE-COVERAGE.md；总览与两组旧新对比在同证据目录。

## CHAPTER-MAP-REDESIGN-20261129：章节地图改版

- 状态 delivered（编辑器），美术 /root/chapter_art、生产与技术 /root/chapter_dev、独立体验 /root/rename_ui。构建未请求。
- 重新分层布置章名、进度、路径节点和固定详情；保留原有十章地形、真实 20 关与宝匣规则。配置标记精英、首领，显示当前、选中、已通关与锁定；后段章节选择映射修复。
- 两类真实参考实际上传，17 张透明无字切片通过来源、视觉、现有管线和 Unity 导入，保留 ChapterMapView GUID。主工程七份档案和五项偏好一致，保持 Edit/clean。
- 三尺寸技术实跑通过，独立 375 宽实点第 159/160、战前回流和进度 161 重访，宝匣锁定、可领、已领及一次奖励通过。隔离克隆正常退出。详 Reference/ChapterMapRedesign20261129-r01/DELIVERY.md 及 EXPERIENCE-FINAL.md。

## UI-AUDIO-20261130：UI 音效整合

- 状态 delivered（编辑器技术验证）；负责人 /root/ui_audio_integration（game_developer）。用户提供 F:/workspace/footballmaster2-20221128/AssetsExport/UI音效_20261130/，本轮仅接入现有游戏，不创建足球项目功能、不生图、不打包。
- 21 个原格式音频接入 Assets/Resources/Game/Guxu/Audio/UI，21/21 原文件哈希匹配。10 个唯一音频映射点击、返回、关闭、主页进入、页签长短、翻页、刷新、购买成功与分解成功；11 个导入备用。缓存 ResourceCache/UIAudio20261130-r01。
- 新增 GuxuUiAudio；39 个现有脚本共 81 个监听绑定使用统一包装，ChapterItemView 保留 RemoveListener 契约。UI 独立 2D 非循环音源，同帧按优先级合并，原 BGM/战斗声音保持；当前没有音效开关，不扩展设置页。
- 2026-11-30 10:39:23（上海）完成本轮 40 项技术断言：21 音频可解码非静音、真实射线 PointerClick/Submit、禁用与 CanvasGroup、重开绑定、购买成功优先级、页签短变体、主页刷新静音和播放停用清理。最终编译 0 错误/0 警告、Console 错误 0。
- 原 Rules、存档、故事偏好和 GameView 恢复；原存档字节一致，编辑器 GxdlMain/Edit/clean。证据 Reference/UIAudio20261130/DELIVERY.md、technical.txt、restored.txt。首次 QA 过早于健康提示被拒绝，不计通过；修正等待就绪后完整重跑。
- 未进行主观试听、打包、安装包运行或真机验证；正式认证、玩法与存档结构未变。

## BATTLE-PREP-REDESIGN-20261130-r02：最新节点战前准备重设计

- 用户拉取最新节点后重新授权读取 BattlePrepView，参考主界面重设计实现。状态 implementing；设计/体验 /root/battle_prep_redesign，开发其下 implementation，美术待实际派发；build not-requested。
- 新基线已核：2×2技能卡、金匾/玉璧/战力带、标题右侧自动开关、短释放文案与两行属性；不恢复已移除的Wave/Assessment节点。上一r01已撤回，不作新基线。
- 当前partial Model全量Apply清空其余数据缺陷仍存在，本轮修复与真实运行复验；保留UI音效和现有游戏规则。
- 以主界面通透山水、青玉古铜暖金重设计，指定双附件概念→透明图集→切片接入→运行对照。缓存ResourceCache/BattlePrepRedesign20261130-r02，验收Reference/BattlePrepRedesign20261130-r02/DESIGN-AND-ACCEPTANCE.md；目前无本轮通过结论。
- 概念阶段：指定Gala双参考产concept-r01.png（720×1280），设计师实际审图通过，浅玉云山/轻金线/紧凑2×2/详情/三属性/金主青次。详本轮CONCEPT-REVIEW.md；图集与运行验收待完成，概念示意次数/数值不进入业务规则。
- 美术静态阶段：概念、独立无UI背景、14透明UI元素深浅底及4复用技能重裁图已实际审图通过，允许开发导入。原图集低alpha雾已清理，详ART-REVIEW.md；此阶段仍不是运行验收。
- 最终交付：新背景+14透明控件+4原图集重裁技能图接入，当前Prefab GUID保持；完整模型刷新修复，UI音效/短文案/两行属性保持，6槽按真实数量排列。9旧图meta导入错误同时修复且GUID保留。
- 技术363项PASS，680奖励组合max6；设计师独立22条命令（20射线点击/1拒点/1检查），主线6奖励、技能与方式交错、真实锻造战力13548→13658重入同步、秘境次数耗尽、塔复打无奖、真实主线20开战与退出通过。375宽/标准竖屏/长屏/平板已实看。
- 独立体验发现禁用方形灰遮片与浅天空标题对比问题，开发定向尾修后两尺寸复验并设计师实看通过，未扩展重跑无关范围。最终预览final-runtime.png，最终19:31会话恢复true/true，GxdlMain/Edit/clean/Console错误0。
- 状态 delivered（限定编辑器）。证据Reference/BattlePrepRedesign20261130-r02/DELIVERY.md、EXPERIENCE-FINAL.md和TECHNICAL-DELIVERY.md；原档/Prefs/账号/GameView恢复，无打包、安装包、真机或主观试听结论。

## RANKING-REDESIGN-20261201：主界面排行榜入口与战力排行

- 状态 delivered（Unity 编辑器）。用户要求主界面右侧「资源秘境」正下方新增「排行榜」，并重设计入口及页面。设计与体验 `/root/ranking_redesign`，开发与技术自测其下 `implementation`，美术为开发下的 `art`。构建未要求。
- 用户进一步指定玩家战力排行，允许设置 20 位虚拟玩家。替换旧三项个人记录的榜单内容，展示本人真实基础战力与 20 位固定虚拟玩家，共 21 条，降序和平手规则固定。突出前三与本人，自身名次固定可见，标明「本机模拟」。入口独立于秘境进度解锁并遵守主页操作门控，洞府入口保留。
- 目标与验收见 `Reference/RankingRedesign20261201-r01/DESIGN-AND-ACCEPTANCE.md`；缓存 `ResourceCache/RankingRedesign20261201-r01`。真实页面和主界面风格附件生成概念，审核后出无字透明元素图集并定向接入，最终技术及独立交互验收。
- 已实审新版 Gala 榜单和主页入口概念，批准新徽记及玩家战力榜布局。三指标旧稿在需求追加前提交，已归档作废。详 `Reference/RankingRedesign20261201-r01/CONCEPT-REVIEW.md`。
- 运行美术已实审 10 透明切片和 1 独立背景，在深浅底确认榜册和前三徽记可辨。本人底卡修边后通过静态检查，授权定向导入。详 `Reference/RankingRedesign20261201-r01/ART-REVIEW.md`。
- 正式接入后洞府及主页的排行榜入口复用战力榜。设置「个人记录」保留当前基础战力、主线进度、古塔进度。20 位固定对手战力 820–178600，平手本人优先。保留两 Prefab GUID 和现有音效约定。
- 最终 298 项技术检查和 27 条设计师独立命令通过。覆盖四尺寸、秘境未解锁和已解锁、两入口返回、榜底第 21、本人固定区、稳定排序及长名大值。独立真实锻造 4 次后基础战力 13548→13988，榜名次 12→11。8 份原存档和 Prefs、作用域、GameView 恢复，`GxdlMain` Edit、场景无未保存修改、最终控制台无错误。
- 最终预览和证据见 `Reference/RankingRedesign20261201-r01/DELIVERY.md`、`EXPERIENCE-FINAL.md`、`TECHNICAL-DELIVERY.md`。未打包或真机验证。

## ENTRY-OPENING-REDESIGN-20261201：登录与《遗石初鸣》开场

- 状态 implementing。用户要求登录与开场按调整后的主界面风格重新设计。设计与独立验收 `/root/entry_opening_redesign`，开发 `/root/entry_opening_redesign/implementation`，美术由开发派发。构建未要求。
- 生产目标为实际 `GuxuAccountUI` 登录和其后的七镜开场。青玉、古铜、暖金与通透云山统一两处视觉；登录清楚区分入口和校验反馈，开场把镜头运动、字幕、过渡与主页交接一起重做。原认证、合规、Loading、剧情顺序、账号记录和重播仍沿现有流程。
- 本轮设计、来源与验收标准见 `Reference/EntryOpeningRedesign20261201-r01/DESIGN-AND-ACCEPTANCE.md`，素材批次 `ResourceCache/EntryOpeningRedesign20261201-r01`。
- 用户追加：高级体验账号仅编辑器可见，普通正式包只显示真实平台、手机登录及合规流程，去掉测试入口、切换与说明。美术概念使用正式文字，运行切片无字。原独立开发测试包与普通正式包保持隔离。
- 用户再追加：登录把原 8+ 文本替换为其提供的原样等比年龄标识，按配置显示，保留适龄提示点击与弹窗。
- 用户追加：开场保留一个共享的「跳过动画」，背景用项目通用次按钮，镜头图不烘焙按钮或字幕。

## FOOT-CLOUD-PARTICLES-20261201：角色与怪物脚下浮云

- 状态 delivered（限定Unity编辑器）。用户要求主角、普通怪物及首领脚下浮云使用 Unity 原生粒子系统实现，并自然流畅；覆盖 Home 与实际战斗。设计/独立体验 /root/foot_cloud_particles，开发/技术其下 implementation。无打包任务。
- 当前实现已经为 GuxuFootCloud + ParticleSystem；本轮优先改现有发射与生命周期，不重叠另一套。已核固定周期同步四朵、初始同龄预发与重复 Attach 的风险，待实际基线确认；保留当前 Home rig 战斗 start_01 和15张背景。
- 证据与标准 Reference/FootCloudParticles20261201-r01/DESIGN-AND-ACCEPTANCE.md。开发负责生产、备份、技术；设计负责独立交互及连续运动审查。保护同期开场改版，Unity 串行，存档/Prefs/编辑器状态可恢复。
- 验收覆盖 Home、普通怪和大首领，待机/攻击/已有位移、出入重入、×1/×2和两代表竖屏，粒子排序/锚点/清理/数量稳定。本轮验收结果见下方收口记录。
- 最终状态 delivered（限定Unity编辑器）。原生PS改连续错峰发射、3.2—4.8秒随机寿命、渐入渐出与微扰；仅修改GuxuParticleFx.cs脚云段，Attach幂等和启停清理配对，现有纹理/公共火花/角色/背景/玩法保持。
- 开发13专项断言、654采样帧覆盖Home待机施法、普通怪/Boss×1×2和三尺寸，最大单层26、双角色总峰91。设计师独立真实射线点击、333新帧与0—7.5秒时序审查通过，稳定期无消空、LateUpdate后足锚最大差异0；Home往返和战斗重入退出清理/Save不变通过。
- 主工程已定向单文件接入并编译0错误0警告；9存档/备档、5Prefs、scope和GxdlMain/Edit/clean保持。主Console有1条MCP-for-Unity插件WebSocket失败，与脚云无关，未冒称Console0。视频三段实际解码PASS，时长约7.93秒。
- 总交付Reference/FootCloudParticles20261201-r01/DELIVERY.md，体验EXPERIENCE-FINAL.md，技术TECHNICAL-DELIVERY.md。未打包、安装包运行、真机或全Boss穷举；保留本轮原代码备份。

## FOOT-CLOUD-REMOVAL-20261201：删除全部角色脚下浮云

- 用户反馈浮云效果不佳，要求全部删除。状态 delivered（Unity 编辑器），开发 `/root/foot_cloud_particles/implementation`。移除主页及战斗角色、普通怪物和首领的脚云创建与专用实现，护盾和首领预警继续使用共用脚底定位。
- 主工程编译零错误零警告，加载程序集已确认脚云类移除。隔离主场景实测主页往返、普通怪与首领战斗和重入，所有采样均无脚云对象，60 项断言通过。已恢复测试夹具并关闭隔离进程。运行截图、原文件备份和验证记录见 `Reference/FootCloudRemoval20261201-r01/`。

## CHAPTER-EXPLORATION-REDESIGN-20261201-r02：章节探索风格统一

- 状态 implementing。用户认为章节探索与主界面风格差异明显，授权重新设计实现。设计与独立体验 /root/chapter_exploration_redesign；开发/美术按角色链执行。build not-requested。
- 以主界面通透山水、青玉古铜暖金为准，减少重复重金框，采用景观主导的小型地标节点、轻题头和紧凑详情，当前目标与主挑战操作突出。保留20关/章、十章真实规则、进度/选中/锁定/首领精英/奖励/宝匣及原交互。
- 标准与证据 Reference/ChapterExplorationRedesign20261201-r02/DESIGN-AND-ACCEPTANCE.md；缓存 ResourceCache/ChapterExplorationRedesign20261201-r02。要求当前真实截图双附件概念、透明图集、定向接入、四尺寸技术与独立实际交互，以及原存档/Prefs/编辑器恢复。尚无本轮通过结论。
- 概念阶段：指定Gala双附件产出 concept-r01.png（720×1280），设计师与主会话均实际审图，通过轻题头、剑印地标与浅绢详情方向。实施条件为详情收紧但六奖励清楚、当前/选中独立、首领门按真实类型、沿用十章背景；详CONCEPT-REVIEW.md。已授权透明图集阶段，尚未接入或运行验收。
- 用户追加必须实现：地图底图、路径与关卡同滚动，关卡标点固定于对应地形位置。覆盖初始固定背景假设；顶部与底部仍固定。先核十章原图兼容性并按等比地图/地形锚点方案实现，必要底图适配已授权，禁止机械拉长旧图。四尺寸、首中尾拖动、Focus/重入/后章验证相对位置稳定、无露底与遮挡。

## ENTRY-LOADING-CINEMATIC-20261201-r02：Loading 与七镜开场改版

- 用户要求重新设计实现开场动画、Loading 背景及 Loading 资源，追加指出登录与效果图差距大，按已认可效果图保真返工。状态 implementing，设计与独立体验 `/root/entry_loading_redesign`，开发 `/root/entry_loading_redesign/implementation`，美术按角色链。当前登录背景及原图 8+ 继续使用。打包未请求。
- 青玉山脊、古石门和暖金云光构成 Loading 专属背景，独立 prefab 管理页面生命周期；无字透明图集拆进度槽、填充、前沿、完成印与微雾，百分比和阶段由实际进度和 Unity 文字提供。开场保留剧情顺序、七镜、约 30 秒及唯一通用跳过，重做轨迹、转场、有效字幕停留、进主页交接，以及与叙事相配的中段贴图。
- 设计与验收 `Reference/EntryLoadingCinematic20261201-r02/DESIGN-AND-ACCEPTANCE.md`，拟用缓存 `ResourceCache/EntryLoadingCinematic20261201-r02`。在抢修交接后取当前真实图，与固定主界面风格图作双类型附件，概念和运行资源分别验证来源。加载实值、完成回执、认证限制、失败重试、跳过/自然结束、跨比例与存档恢复均须以新运行证据通过。
- 最新真实参考路径和 SHA256 `Reference/EntryLoadingCinematic20261201-r02/BASELINE-REFERENCES.md`；修复 74% 时提前提示加载完成，片头仅保留一次标题。登录实际图和效果图对照后，以标题质感、面板内层级、素青短按钮、真实错误行与健康提示为优先。独立回归补真实账号会话就绪判定，避免健康忠告期间提前跑 QA。
- 用户明确效果图与配套元素图集成套生产，再按图集切图并结合效果图开发。作品按「效果图元素 → 图集区域 → 运行 PNG/资源键 → 实际控件」逐项对照，记录布局、透明与九宫格。登录直接对齐已认可效果图，Loading 产出整页效果及配套图集，开场产出分镜、镜头及透明动效。实审旧第四镜只有无人遗址，补符合字幕的寻墟者踏入远景；保留完成验证的新版首尾镜头作连续性基线。
- Loading 效果图已实审通过。Gala 实测 sunburst/720×1280/PNG，真实主界面加 Loading 进行中、100% 三附件；门阶纵深、深青轨、暖金内填与菱形前沿清楚。详 `Reference/EntryLoadingCinematic20261201-r02/CONCEPT-REVIEW.md`；已让美术按同效果图继续配套无字图集，尚未交接运行资产。
- 开场四格效果图已实审通过。Gala 记录 sunburst/720×1280 和主界面/六张实际镜头附件；四格明确天门、崩落、入遗址与留信四处动作焦点。确认四张各自生成正式竖版，比例分别服务由门到落石、远处入门和近处看信；继续提交无字素材及透明效果图集。

## DUNGEON-COMBAT-REDESIGN-20261201-r01：资源副本战斗界面重设计

- 状态 implementing。用户标注敌我生命和护盾条，要求一并重设计全套副本战斗界面。范围为四类资源副本，通天古塔为独立玩法并与主线一起做负回归。设计与体验 `/root/dungeon_combat_redesign`，开发与技术其下 `implementation`，美术按角色链。构建未要求。
- 当前活动入口为 `GuxuCombatView`。以主界面风格重排顶底 HUD，统一敌我生命与独立护盾，区分机制、事件和首领警戒，保留当前场景、真数据、技能操作和结算。沿最新决定继续无脚云。
- 设计和技术验收见 `Reference/DungeonCombatRedesign20261201-r01/DESIGN-AND-ACCEPTANCE.md`，缓存 `ResourceCache/DungeonCombatRedesign20261201-r01`。设计师独立实玩与开发技术检查分别留证。尚无本轮通过结论。
- 已取得当前灵玉秘境首领战、750×1334、首波满血与护盾的无脚云实机参考；从挑战进入并退出，隔离状态已恢复。基础截图与双参考 SHA256 见 `Reference/DungeonCombatRedesign20261201-r01/BASELINE-REFERENCES.md`。
- Gala 双附件概念稿已实审通过，顶底青玉卡、金/青生命、蓝盾、单警戒槽与中央留白为接入依据；设计要求满值与条形一致、最长状态有余量。实审见 `Reference/DungeonCombatRedesign20261201-r01/CONCEPT-REVIEW.md`。配套透明图集和正式运行待验证。
- 阶段状态 blocked（正式美术）。切换至指定 Playground 时浏览器工具因无法核验 Windows 当前地址强制停止本轮，正式图集尚未上传或生成。隔离临时纹理版本 407 项功能断言通过，覆盖实战血盾/切波/首领警戒、四副本及主线塔回归；夹具已恢复。主工程未接入，最终视觉与独立实玩待恢复正式素材后完成。详 `Reference/DungeonCombatRedesign20261201-r01/HANDOFF.md`。
- 用户指定本批改用 Gala Studio API，无需浏览器。配套效果与原透明图集均通过实际模型 `gpt-image-2.6-sunburst-auto`，各为原生 1K 720×1280，附三张真上传参考。10 件清雾切片与明暗底通过素材审查。首轮正式技术 140 项通过。用户随后要求运行文字颜色、背景大小和位置严格跟正式效果图一致，特别要求加速文本不越出可见底板。本轮进入视觉对图与复验，实际像素标准 `Reference/DungeonCombatRedesign20261201-r01/VISUAL-MATCH-720.md`，主工程仍待最终接入。
- 最终 delivered。按 API 效果的 720 坐标严格对齐字色和有效可见底框，119 项最新隔离技术、230 项字框、58 项独立实点及 11 项原生可见边界通过，四种尺寸均验证。主工程十切片与运行绑定导入、Prefab GUID 保持、编译零错误，恢复原 Play/Login、9存档与5偏好。两件原生720×1280配套图、旧新对比、同尺寸效果与实机叠加见 `Reference/DungeonCombatRedesign20261201-r01/DELIVERY.md`。

## TOWER-REDESIGN-20261201-r01：通天古塔界面重设计

- 状态 implementing。用户要求古塔页面优化重设计实现，完整授权概念、美术、开发及独立体验，构建 not-requested。设计与体验 `/root/tower_redesign_execution`，开发/技术其下 `implementation`，美术按开发链路调用。
- 针对重复暗塔、窄长重复索引和底部厚金面板，按主界面通透云山、青玉古铜暖金重排为塔主题单套楼层导航、独立当前/选中状态与紧凑真实详情。100层、十层/段、首通一次/重访无奖、真实守关者/奖励、来源返回与既有音效保留。
- 设计与可复测标准 `Reference/TowerRedesign20261201-r01/DESIGN-AND-ACCEPTANCE.md`，缓存 `ResourceCache/TowerRedesign20261201-r01`。先独立隔离工程取真实图，双参考附件概念共审，再无字透明图集与定向接入。四尺寸技术与设计师实点分开，保护存档/Prefs/编辑器。
- 严限 TowerView 和选择业务，不覆盖同期登录/Loading/战斗HUD，不恢复已暂停章节探索，保持脚云删除。尚无美术就绪、接入或运行通过结论。
- 阶段状态 blocked（浏览器工具明确 URL 置信度 policy 停止）。实际隔离基线和可恢复夹具已完成，概念 `concept-r01.png` 已由设计师/主会话实看通过，左石印路径/右完整古塔/单浅绢详情方向批准。隔离逻辑准备及预编译完成，生产未接入。
- 工具在正常下载后读取下载页时停止，禁止换代理/窗口/HTTP绕过。运行图集未生成、未切片、未导入、未完成技术及独立体验；主会话要求收口、恢复本轮隔离状态，等待用户恢复浏览器后再续。详本轮 `CONCEPT-REVIEW.md`、`STATUS.md`，不标 delivered。
- 20:12收口核验：生产Editor未操作，六件目标生产文件前后SHA一致；隔离Unity进程为空，基线Rules/作用域/storage/GameView及两项夹具Prefs恢复证据齐全，见`PAUSE-HANDOFF.md`。pending保留最小逻辑准备，最终夹具补充尚待重编验证。

## SOCIAL-CHAT-REDESIGN-20261201-r01：聊天弹窗重设计

- 原聊天弹窗改版已被 2026-12-01 的最新决定取代：移除玩家可见的好友和聊天入口。下方保留此前范围与浏览器阻塞记录。
- 设计与独立体验 `/root/social_chat_redesign`，开发技术 `/root/social_chat_redesign/chat_developer`，美术由开发调用。同期登录/战斗HUD文件受保护，章节探索维持暂停、古塔不恢复，生产Editor不占用。
- 消息区突出、厚装饰减轻，当前会话明确，输入与发送相邻，历史和返回刷新按次操作安排。保留真实API、纯文本、分页轮询、200字、限流、失败草稿与切账号隔离。
- 目标及可复测标准 `Reference/SocialChatRedesign20261201-r01/DESIGN-AND-ACCEPTANCE.md`，资源批次 `ResourceCache/SocialChatRedesign20261201-r01`。指定双附件概念→实际共审→透明图集→切片接入→四尺寸技术与独立交互，当前尚无通过声明。
- 所有聊天测试仅独立本机fixture/mock及隔离存档Prefs，不向真实用户发送测试消息。保留原状态前后证据；375×667、750×1334、750×1624、2048×1536验证可读与命中。
- 本轮阶段状态 blocked：美术实际启动并重新检查当前Chrome入口，工具在选择窗口读取状态时明确因无法可靠确认Windows当前URL而中止；本轮未上传参考附件、未生成/下载概念或运行素材，不换窗口/工具/API绕过。开发仅完成独立克隆及只读备份，未启动Unity/fixture、未修改生产聊天文件；不启动无概念实现，待入口恢复后续作。最终准备与核验见本轮STATUS.md。

## FORMAL-LOGIN-20261201-r01：正式三种登录入口

- 玩家登录页展示「TapTap 账号登录」，并在「账号密码」「手机验证码」间切换。普通 Unity Play 移除高级体验账号按钮，内部 QA 继续通过独立入口。保留新版布局、8+ 标识、协议、实名及防沉迷。
- 正式账号密码走 HTTPS 服务端密码验证，后台按需开通账号，密码用随机盐和 scrypt 校验，复用现有会话、登出与存档隔离。已有手机号及 TapTap 的身份和入口继续使用。
- Unity 编译零错误零警告，服务端 20 项通过；三种登录界面与新版 Loading、七镜自然开场／首尾跳过到主页，在 750×1334、750×1624、375×812 隔离实测 107 项通过，原 9 份存档与相关偏好、GameView 一致。该证据同时补齐 r02 的入场体验核验。
- 证据 `Reference/FormalLogin20261201-r01/`。本地未配置生产账号服务、TapTap SDK 与协议地址，未部署、打包或真机认证。

## REMOVE-SOCIAL-ENTRY-20261201：移除好友与聊天入口

- 用户要求移除玩家侧好友和聊天入口。已删除主界面设置及洞府中的入口，洞府旧布局同步处理；设置弹窗收紧，洞府同行档案居中。主界面改名仍可打开。
- 洞府预制体删除目标按钮及绑定，其他节点 ID 和 prefab GUID 保持。Unity 编译零错误零警告，隔离实跑 24 项通过，覆盖正式洞府、备用洞府、设置和改名的实际点击。见 `Reference/RemoveSocialEntry20261201/`。验证范围为 Unity 编辑器。

## TOWER-REDESIGN-20261202-r01：通天古塔选层界面重设计

- 状态 delivered，验证范围为 Unity 编辑器。设计与独立体验 `/root/tower_redesign`，开发与技术其下 `implementation`，主会话按用户要求负责正式 Gala Studio API 生成，美术通过开发链负责图集清雾与切片。旧轮未接入生产，本轮续其设计方向并使用新资源批次。
- 用通透云山中的单座古塔和一套可滚动的石印动线承接主页风格，顶部固定真实进度和当前目标，底部聚合所选层的实际守关者、奖励、解锁原因和挑战。浏览选中不会改变当前目标。真实 100 层、十层一段、首领配置、首通和重访沿用现有规则。
- Gala API 已取得同批原生 720×1280 效果、透明图集和独立无字背景。16 件图集切片已清雾、验透明并与背景一同接入。新专项 150 项与独立 47 个实际步骤通过，测到第 100 层、真实首通、重访无奖和奖励计数刷新。主工程确认编译/运行加载、17 张贴图引用和原 prefab GUID，9 份存档以及 5 个相关偏好前后一致。详 `Reference/TowerRedesign20261202-r01/DELIVERY.md`。
- 用户追加移除「调整养成」并居中挑战按钮。正式与备用古塔页已同步，标准和窄屏、实际点击进入战前与返回、锁定拦截共 18 项通过。主工程已接入并编译通过。详 `Reference/TowerRedesign20261202-r01/followup-centered-challenge/RESULT.md`。

## EXPERIENCE-LOGIN-20261202：三档体验账号密码登录

- 状态 technical-verified；开发代理 `/root/experience_login`。普通 Unity Play 与专用测试包的统一账号密码入口支持 gxdl_new / gxdl_mid / gxdl_high，三账号复用测试豁免跳过 SDK 实名与防沉迷，保留原存档与首次种子规则；普通正式账号及普通正式构建认证不变。
- 实际 UI 三档登录、错误密码、普通账号路径、Loading/开场/Home、独立存档、重登持久化及 PhoneTest 模式均通过。Unity 编译和普通 Android/PhoneTest C# 分支编译通过；正式程序集排除测试密码。原数据和编辑器 Play/Login 状态恢复。
- 证据 `Reference/ExperienceLogin20261202/DELIVERY.md`。未打包、真机、生产认证或社交 HTTP 联调。

### EXPERIENCE-LOGIN-20261202 追加：登录校验与错误反馈

- 用户要求错密码提示并参考常见游戏验证体验。分别提示空账号、空密码和格式问题，错误凭据统一“账号或密码不正确，请重新输入”；服务错误保持独立分类。失败/勾协议保留账号与掩码密码，切登录方式/成功/退出清密码，聚焦重试，忙时禁用输入提交并守卫重复请求。
- 实际 UI 与三档回归 69 项 PASS，Unity 和两 Android C# 编译分支通过。真实错误截图已目视确认可读，原存档/Prefs/Play Login 状态恢复。独立证据 `Reference/ExperienceLogin20261202/validation-feedback/DELIVERY.md`。未打包/真机，生产认证后台未配置。

## LOCAL-RENAME-20261202：昵称本地存储

- 状态 technical-verified；开发 `/root/experience_login`。玩家改名移除服务器依赖，复用当前账号 SaveData.nickname 与 Store；规范化/校验后落盘，失败回滚旧名，成功即时刷新主界面，社交快照不再覆盖本地名。联网昵称与本地显示明确区分，其他好友聊天网络逻辑保留。
- 实际按钮及规则边界共 64 项 PASS，覆盖 0 改名请求、取消重入、跨页刷新、磁盘写锁失败与重试、三账号隔离、重登和完整 Play 重启后持久化。Unity 与两 Android C# 分支编译通过，稳定弹窗截图已目视确认，原数据及初始 Play/Login 状态恢复。
- 证据 `Reference/LocalRename20261202/DELIVERY.md`。未打包、安装包或真机验证；本地昵称仅当前设备对应账号使用，不同步给其他玩家。

## HOME-DUNGEON-ENTRY-VISIBILITY-20261202：主界面资源秘境入口

- 状态 delivered（Unity 编辑器）。旧逻辑在通关主线第 5 关前隐藏正式和备用主界面的资源秘境入口。现移除主页可见性门控，先开放总览查看真实条件，四类秘境及挑战仍遵既有解锁条件。
- 隔离旧版复现 5 项，修复后真实点击 16 项通过，覆盖新档四门锁定、恰好通关第 5 关进入淬兵详情、返回与备用主页。主工程零错误零警告，原预制体及秘境规则保持，存档、偏好和编辑器 Play/Login 状态恢复。详 `Reference/HomeDungeonEntryVisibility20261202-r01/TECHNICAL-RESULT.md`。

## MAINLINE-BATTLE-HUD-20261202：主线挑战共用新版战斗 HUD

- 状态 delivered（Unity 编辑器）。资源秘境和主线挑战共用现有新版战斗 HUD，保留地区、角色和实际战斗数据，通天古塔仍使用独立战斗界面。
- 主线第 7 关双波与第 200 关首领预警、倍速、技能、退出及秘境和古塔回归，共 54 项隔离检查通过。主工程零错误零警告，预制体 GUID、存档、偏好和原登录状态核验一致。证据 `Reference/MainlineBattleHud20261202-r01/isolated-final/result.json`。

## ENEMY-ATTACK-MOTION-20261203：敌方动作随攻击事件出手

- 状态 delivered（Unity 编辑器）。设计与独立体验 `/root/enemy_attack_motion`，开发与技术 `/root/enemy_attack_motion/implementation`。用户要求所有怪物在攻击时播放攻击动作，覆盖主线、资源秘境、通天古塔。
- 验收标准及试玩矩阵见 `Reference/EnemyAttackMotion20261203-r01/DESIGN-AND-ACCEPTANCE.md`。专属首领动作及多段命中沿用既有资源，其他敌人含古塔第 100 层以当前立绘补程序动作。攻防数值、战斗事件及结算从现有规则读取。
- 技术 9 项通过，逐关真实构造 340 个敌人实例，69 关有专属帧，271 关走通用动作。独立体验 50 项通过，抽查主线第 1、5、10 关、灵玉秘境第 1 阶和古塔第 100 层，覆盖 ×1/×2/×3、全盾吸收、专属三段及古塔中途退出与重进。证据 `Reference/EnemyAttackMotion20261203-r01/EXPERIENCE-RESULT.md`。
- 主工程完整编译 0 错误、0 警告，三份源码与最终测试件哈希一致，正式程序集已加载动作类型和事件分派。进入前后的编辑器 Edit/Stopped、场景状态、九份存档与五项偏好快照一致。

## ENEMY-LIMB-ATTACKS-20261203：敌方兵器与肢体出手返工

- 状态 implementing。用户更正上轮判据，要求实际可见的刺、砍、横扫等出手。保存上轮事件同步和退出修复。设计与独立体验 `/root/enemy_attack_motion`，开发 `/root/enemy_attack_motion/implementation`。
- 十章普通/精英 20 套立绘与古塔同一锤卫立绘需要真实肢体演出，按二十一套原始造型的武器和体型安排刺、劈、砸、扫、挥爪；原专属首领帧另核。设计和验收见 `Reference/EnemyLimbAttacks20261203-r01/DESIGN-AND-ACCEPTANCE.md`。

### BOSS-LIMB-SETS-20261203：逐首领配套循环待机与攻击

- 状态 pilot-verified，待用户确认是否批量。灵玉秘境「星砂巨像」是本轮唯一实施的造型。待机及重拳砸击、星砂震荡、陨星投掷、星砂漩涡各有 12 张不同实际关键帧，共 60 张，保持原 7 个命中点。
- 隔离 Unity 技术 11 项和独立体验 18 项通过，覆盖真实挑战、三档倍速、四招完整逐帧、命中和退出，隔离存档恢复。暂未导入正式工程或扩到其他角色。证据与可播放动图见 `Reference/BossLimbSets20261203-r01/STAR-GOLEM-PREVIEW.md`。

### ENEMY-SINGLE-ATTACK-20261203：逐怪唯一实际肢体攻击

- 状态 delivered（Unity 编辑器）。用户确认开始批量，明确每个怪物或首领只配一套肢体攻击，删除多余运行攻击资源。按实际视觉造型核对 31 套，覆盖主线、资源秘境和古塔 340 关。每套的待机与攻击各 12 张不同姿势。星砂巨像复用试样中的待机与重拳砸击。
- 唯一攻击及验收矩阵 `Reference/EnemySingleAttack20261203-r02/DESIGN-AND-ACCEPTANCE.md`。资源新批 `ResourceCache/EnemySingleAttack20261203-r02/`，设计及体验 `/root/enemy_attack_motion`，开发 `/root/enemy_attack_motion/implementation`。
- 技术 15 项通过，覆盖 340 关装配与每个实际身份的唯一攻势；16 场独立实战 103 项通过，覆盖三档速度、全盾吸收、星砂连续三次与古塔攻击中途退出。证据与动图 `Reference/EnemySingleAttack20261203-r02/EXPERIENCE-RESULT.md`。
- 正式接入 124 张动画图集，10 份旧首领图集裁为单张头像，保留原 GUID 并备份旧全图，移除旧多招帧表和 210 个旧姿势锚。主工程编译 0 错误、0 警告，存档、偏好和接入前后编辑器快照一致。

## COMBAT-EFFECTS-REMOVAL-20261203：战斗去装饰特效

- 状态 delivered（Unity 编辑器）。用户要求移除战斗特效，主线、资源秘境、古塔共用规则。静态 HUD、角色出手与受击姿势、数字飘字、危险文字、读数、规则与结算保留。星砂短突进的单只样例另外录无特效实拍保留在隔离预览。
- 核对清单与验收 `Reference/CombatEffectsRemoval20261203-r01/DESIGN-AND-ACCEPTANCE.md`，设计复核 `/root/enemy_attack_motion`，开发 `/root/enemy_attack_motion/implementation`。
- 主线、秘境和古塔等实际隔离测试 16 项、独立星砂无特效单样例 12 项通过。正式编译 0 错误、0 警告，编辑器状态与偏好一致。接入后临时快照中的三组体验档变化对应并行登录测试夹具，其测试结束后另证已恢复原存档。实拍、核验与主工程证据 `Reference/CombatEffectsRemoval20261203-r01/INDEPENDENT-REVIEW.md`。

## PLAYER-ATTACK-ADVANCE-20261203：主角攻击前短距突进

- 状态 delivered（Unity 编辑器）。用户追加主角先突进小段再播放攻击动作。主线、资源秘境和古塔共用主角短进与骨骼出手，三段共用一个停点，收势后归位。防护、治疗、蚀灵等事件维持原地，攻击段命中时点与伤害保留。星砂单只短突进仍在独立预览。
- 主线第 1 关、灵玉秘境第 1 阶和古塔第 100 层的实际入口覆盖 ×1、×2、×3，双竖屏尺寸技术检查 79 项。独立核对主线 ×1 实录帧，主角先前移约 67 像素而后挥剑，双方躯干留有间距。普通攻击命中与血条、飘字和输出同步，御剑三连三次扣血均发生在同一停点，收势回原点。
- 主工程编译 0 错误、0 警告，接入前后九个存档、偏好、场景和 Edit 状态快照哈希一致。设计 `Reference/PlayerAttackAdvance20261203-r01/DESIGN-AND-ACCEPTANCE.md`，技术及实拍 `Reference/PlayerAttackApproach20261203-r01/DELIVERY.md`。设计复核 `/root/enemy_attack_motion`，开发 `/root/player_attack_approach`。

## LOCAL-ACCOUNT-VALIDATION-20261203：三档账号统一本地验证

- 状态 technical-verified；开发 `/root/experience_login`。按用户新指令账号密码暂时不走服务器，显式 LocalPasswordValidation=true：编辑器、普通 Android、专用测试包均只接受三档既有账号正确密码，未知号/错误/空字段本地拒绝。既有隔离作用域、种子和本地昵称保留，TapTap/SMS真实链路不变。
- 普通 Android 的本地模式构建配置校验免除SDK/账号服务/协议地址前置，保留适龄、包名匹配和原构建/签名规则。未自动打包。
- 本轮90项实际UI/登录断言PASS，认证及社交HTTP请求0；Unity与两Android C#分支编译通过，两个玩家条件编译程序集实际认证方法调用PASS。原存档/Prefs恢复，编辑器恢复stopped。Console保留原有Unity MCP插件WebSocket错误，不算游戏错误或无错误声明。
- 证据 `Reference/LocalAccountValidation20261203/DELIVERY.md`。未APK构建、安装运行、真机验证；固定本地凭据属于临时模式，恢复线上验证须一并移除普通包中的测试凭据。

## SIMPLE-EXPERIENCE-ACCOUNTS-20261203：简化账号凭据

- 低/中/高三档改为 gxdl001/gxdl002/gxdl003，统一密码123456；旧账号及密码失效。new/mid/high身份与存档scope不变，旧进度和本地昵称直接读取。
- 当前自动化、QA、调试工具及体验社交配置同步；历史证据保留。104项实际检查PASS，普通Android/PhoneTest编译及玩家IL认证调用通过；体验社交仅内存验证旧UUID不变，未部署。原存档/Prefs和编辑器停止状态已恢复。
- 证据 `Reference/SimpleExperienceAccounts20261203/DELIVERY.md`。未打包/安装/真机，未逐个运行无关调试巡游。

## STABLE-ENEMY-ATTACKS-20261203：主线与副本敌方短进及稳定出手

- 状态 delivered（Unity 编辑器）。用户确认按星砂巨像的稳定方式改主线 200 关及四类资源秘境 40 关。配置覆盖 30 个实画，星砂复用确认样例，另 29 个逐一制作局部肢体或武器。一进一退，支撑位稳定，真实接触时点同步到受击与数字。古塔 100 层由原战斗路径播放。
- 设计与独立体验 `/root/enemy_attack_motion`，开发 `/root/enemy_attack_motion/implementation`。证据与按造型验收 `Reference/StableEnemyAttacks20261203-r01/`，美术唯一批 `ResourceCache/StableEnemyAttacks20261203-r01/`。正式前使用隔离工程验证全部装配、古塔对照和真实入口实录。无打包。
- 隔离最终构造 340 个战斗对象，实际运行采样 17 段，96 项通过。机关剑卫与荆棘蛛的短进停点已按实拍缩短间距。资源、命中、回位、古塔旧动作与隔离存档恢复见 `Reference/StableEnemyAttacks20261203-r01/INDEPENDENT-REVIEW.md`。
- 正式编译 0 错误、0 警告，120 页新攻击图集实际加载通过，42 页无引用的老攻击图集及元数据已缓存归档，古塔 80 个原文件内容相同。正式接入前后九个存档、五项偏好、场景与编辑器状态快照一致。

## DEVICE-LOCAL-LOGIN-20261203：客户端配置账号验证

- 用户明确要求客户端读取体验号配置简单验证；密码入口改纯同步本地配置流程，移除SDK/HTTP/服务器回退，资源 accounts.json 定义三档凭据。未知账号“该账号不存在”，错密码“密码错误，请重新输入”，配置异常明确拒绝。TapTap/SMS原流程不改。
- 107项运行回归及18项配置验证PASS，认证HTTP请求0；Unity、普通Android/PhoneTest C#编译及玩家IL实际读取Resources认证通过。原存档/Prefs及stopped状态恢复，无测试服务残留。
- 原真机提示尚未取得包/日志证据：ADB设备unauthorized，本工作区未发现APK，不能断言旧包。本轮不构建/安装/卸载，未真机验证。详 `Reference/DeviceLocalLogin20261203/DELIVERY.md`。
