using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.Modules
{
    /// <summary>
    /// 章节地图界面视图。20 个关卡节点的位置在 prefab 中按 ChapterPoint 公式预先摆好，
    /// 解锁、通关、当前、选中状态与底部详情全部由控制器按真实存档在运行时填入。
    /// </summary>
    public sealed class ChapterMapView : UiModule
    {
        public override string ModuleId => "ChapterMapView";

        const int NodeCount = 20;
        const float ContentHeight = 2800f;

        [Header("地形")]
        [SerializeField] Image[] terrainImages;

        [Header("换皮（chapter-dungeon-20261126 + map-20261126）")]
        [SerializeField] Image chapterBackgroundImage;
        [SerializeField] Sprite nodeClearedSprite;
        [SerializeField] Sprite nodeCurrentSprite;
        [Header("换皮（lockplate-20261126）锁定态整牌")]
        [SerializeField] Sprite nodeLockedNormalSprite;
        [SerializeField] Sprite nodeLockedEliteSprite;
        [SerializeField] Sprite nodeLockedBossSprite;
        [SerializeField] Image[] detailSlotIcons;

        [Header("章节头部")]
        [SerializeField] Button backButton;
        [SerializeField] Text chapterNameText;
        [SerializeField] Text chapterStoryText;
        [SerializeField] Text chapterProgressText;
        [SerializeField] RectTransform progressFill;
        [SerializeField] Text[] milestoneLabels;
        [SerializeField] Button claimButton;
        [SerializeField] Text chestStateText;

        [Header("关卡节点")]
        [SerializeField] ScrollRect scroll;
        [SerializeField] RectTransform content;
        [SerializeField] Button[] nodeButtons;
        [SerializeField] Image[] nodeGlows;
        [SerializeField] Outline[] nodeOutlines;
        [SerializeField] Image[] nodeArts;
        [SerializeField] Text[] nodeLabels;
        [SerializeField] Text[] nodeMarks;
        [SerializeField] GameObject[] nodeCurrentMarks;
        [SerializeField] Text[] nodeIndexTexts;

        [Header("底部详情")]
        [SerializeField] Transform detailRoot;
        [SerializeField] Text detailTitleText;
        [SerializeField] Text detailEnemyText;
        [SerializeField] Text detailRewardStateText;
        [SerializeField] GameObject[] detailSlots;
        [SerializeField] Text[] detailSlotLabels;
        [SerializeField] Button challengeButton;
        [SerializeField] Text challengeText;
        [SerializeField] Button growthButton;
        [SerializeField] GameObject hintRoot;

        readonly Vector2[] points = new Vector2[NodeCount];
        bool pointsReady;

        public Button Back => backButton;

        public Button Chest => claimButton;

        public Button Challenge => challengeButton;

        public Button Growth => growthButton;

        /// <summary>节点坐标只算一次，聚焦时直接查表。</summary>
        void EnsurePoints()
        {
            if (pointsReady) return;
            for (var i = 0; i < NodeCount; i++) points[i] = PointOf(i);
            pointsReady = true;
        }

        /// <summary>节点索引 → 坐标。与 prefab 生成器共用同一公式，保证聚焦一致。</summary>
        public static Vector2 PointOf(int index)
        {
            // 平台坐标按原版章节地图逐关规定；先 7 关一屏，之后每 5 关叠加一个地形段。
            var platforms = new[]
            {
                new Vector2(152f, 73f), new Vector2(375f, 121f), new Vector2(185f, 210f),
                new Vector2(542f, 273f), new Vector2(265f, 371f), new Vector2(541f, 449f),
                new Vector2(336f, 550f)
            };
            var later = new[] { 0, 1, 4, 5, 6 };
            var tile = index < 7 ? 0 : 1 + (index - 7) / 5;
            var slot = index < 7 ? index : later[(index - 7) % 5];
            var point = platforms[slot];
            point.y += 45f + tile * 720f;
            // 分辨率统一改造：内容宽 750→720，平台坐标整体左移 15 保持居中。
            point.x -= 15f;
            return point;
        }

        public void BindNodeCallbacks(System.Action<int> handler)
        {
            if (nodeButtons == null || handler == null) return;
            for (var i = 0; i < nodeButtons.Length; i++)
            {
                if (nodeButtons[i] == null) continue;
                var index = i;
                nodeButtons[i].onClick.RemoveAllListeners();
                nodeButtons[i].onClick.AddListener(() => handler(index));
            }
        }

        public void BindChallenge(System.Action handler)
        {
            if (challengeButton == null || handler == null) return;
            challengeButton.onClick.RemoveAllListeners();
            challengeButton.onClick.AddListener(() => handler());
        }

        public void BindGrowth(System.Action handler)
        {
            if (growthButton == null || handler == null) return;
            growthButton.onClick.RemoveAllListeners();
            growthButton.onClick.AddListener(() => handler());
        }

        /// <summary>按章节与真实存档刷新整页。</summary>
        public void Apply(int chapterIndex, ChapterHeader header, ChapterNodeState[] nodes)
        {
            // 整页山水底图按当前章节切换（10 章各用各图）；缺图时保留 prefab 默认底图。
            if (chapterBackgroundImage != null)
            {
                var bg = Resources.Load<Sprite>("Game/Guxu/Expansion/UI/chapter-bg-" + (chapterIndex + 1).ToString("00"));
                if (bg != null)
                {
                    chapterBackgroundImage.sprite = bg;
                    chapterBackgroundImage.color = Color.white;
                }
            }

            // P1-2：头部字色按章节底图明暗由配置传入（宿主读 region.headerInk），缺省回退深墨。
            var headerInk = header.Ink.a > 0f ? header.Ink : new Color(0.22f, 0.3f, 0.36f);
            // 浅色字章节（深色底图）的头部局部可能有亮区（如满月/天光），加深色描边兜底可读性。
            var inkLight = (headerInk.r * 0.299f + headerInk.g * 0.587f + headerInk.b * 0.114f) > 0.5f;
            ApplyHeaderStroke(chapterStoryText, inkLight);
            ApplyHeaderStroke(chapterProgressText, inkLight);
            ApplyHeaderStroke(chestStateText, inkLight);
            if (milestoneLabels != null)
            {
                for (var i = 0; i < milestoneLabels.Length; i++) ApplyHeaderStroke(milestoneLabels[i], inkLight);
            }

            if (chapterNameText != null) chapterNameText.text = header.Name;
            if (chapterStoryText != null) { chapterStoryText.text = header.Story; chapterStoryText.color = headerInk; }
            if (chapterProgressText != null) { chapterProgressText.text = header.Progress; chapterProgressText.color = headerInk; }

            // anchorMax 改了宽度会残留，sizeDelta 归零让宽度完全由锚点决定。
            var ratio = Mathf.Clamp01(header.ClearedCount / 20f);
            if (progressFill != null)
            {
                progressFill.anchorMax = new Vector2(ratio, 1f);
                progressFill.sizeDelta = Vector2.zero;
            }
            if (milestoneLabels != null)
            {
                // 四个里程碑分别对应第 5 / 10 / 15 / 20 关。
                // P1-2：里程碑文字与故事/进度同用章节头部字色，保证深浅底图上均可读。
                for (var i = 0; i < milestoneLabels.Length; i++)
                {
                    if (milestoneLabels[i] != null) milestoneLabels[i].color = headerInk;
                }
            }

            if (claimButton != null) claimButton.interactable = header.ChestReady;
            // 宝匣铭牌可领取时保持原色，锁定/已领取压灰区分。
            if (claimButton != null && claimButton.image != null)
                claimButton.image.color = header.ChestReady ? Color.white : new Color(0.78f, 0.8f, 0.81f);
            if (chestStateText != null) { chestStateText.text = header.ChestState; chestStateText.color = headerInk; }

            var count = nodes == null ? 0 : Mathf.Min(nodes.Length, nodeButtons == null ? 0 : nodeButtons.Length);
            for (var i = 0; i < count; i++) ApplyNode(i, nodes[i]);

            // 选中态由 Select 独立控制，切章时先清空避免旧高亮残留。
            Select(-1);
        }

        /// <summary>浅色字时启用深色描边（Outline 组件按需挂载），深墨字章节保持无描边的干净版式。</summary>
        static void ApplyHeaderStroke(Text text, bool enable)
        {
            if (text == null) return;
            var outline = text.GetComponent<Outline>();
            if (outline == null)
            {
                if (!enable) return;
                outline = text.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0.16f, 0.1f, 0.03f, 0.62f);
                outline.effectDistance = new Vector2(1.1f, -1.1f);
            }
            outline.enabled = enable;
        }

        void ApplyNode(int index, ChapterNodeState node)
        {
            // 节点类型判定与生成器同式：首领=index%20==19，精英=非首领且序号逢 5。
            var boss = index % NodeCount == NodeCount - 1;
            var elite = !boss && (index + 1) % 5 == 0;

            // P2-1（lockplate-20261126）：锁定态整牌替换为羊皮纸锁定铭牌（挂锁纹章已烤进图），
            // 不再叠压灰牌层。尺寸按设计师裁定：普通=现役等大 120 宽；精英显示宽 224；
            // boss 显示宽 230 等比高；点击区（按钮矩形）维持生成器现役不变。
            if (nodeArts != null && index < nodeArts.Length && nodeArts[index] != null)
            {
                var art = nodeArts[index];
                var rect = art.rectTransform;
                // 生成器牌体尺寸（解除锁定时恢复，两种状态间来回刷新不残留）。
                var plateW = boss ? 200f : elite ? 146f : 120f;
                var plateH = boss ? 178f : elite ? 130f : 107f;
                var hitWidth = boss ? 240f : elite ? 224f : 158f;
                if (!node.Unlocked)
                {
                    var locked = boss ? nodeLockedBossSprite : elite ? nodeLockedEliteSprite : nodeLockedNormalSprite;
                    if (locked != null)
                    {
                        art.sprite = locked;
                        art.color = Color.white;
                        plateW = boss ? 230f : elite ? 224f : 120f;
                        plateH = boss ? 230f * 200f / 338f : elite ? 224f * 149f / 226f : 120f * 130f / 148f;
                    }
                }
                else
                {
                    if (node.Current && nodeCurrentSprite != null) art.sprite = nodeCurrentSprite;
                    else if (nodeClearedSprite != null) art.sprite = nodeClearedSprite;
                    art.color = Color.white;
                }

                rect.sizeDelta = new Vector2(plateW, plateH);
                rect.anchoredPosition = new Vector2((hitWidth - plateW) * 0.5f, 0f);
            }

            if (nodeLabels != null && index < nodeLabels.Length && nodeLabels[index] != null)
            {
                var label = nodeLabels[index];
                label.text = node.Label;
                var rect = label.rectTransform;
                if (!node.Unlocked)
                {
                    // 羊皮纸牌面：深棕墨字置于挂锁/双剑纹章下方的留白带（普通关单行中下带，
                    // 精英/首领"第N关\n未解锁"两行），字号收一档保证两行不越带。
                    label.color = new Color(0.32f, 0.22f, 0.10f);
                    label.fontSize = boss ? 20 : elite ? 19 : 20;
                    if (boss) { rect.sizeDelta = new Vector2(220f, 48f); rect.anchoredPosition = new Vector2(10f, -78f); }
                    else if (elite) { rect.sizeDelta = new Vector2(214f, 48f); rect.anchoredPosition = new Vector2(5f, -84f); }
                    else { rect.sizeDelta = new Vector2(120f, 28f); rect.anchoredPosition = new Vector2(19f, -62f); }
                }
                else
                {
                    label.color = new Color(0.94f, 0.94f, 0.87f);
                    // 恢复生成器默认版式（当前/通关牌，米白字居牌面）。
                    label.fontSize = boss ? 24 : elite ? 20 : 20;
                    if (boss) { rect.sizeDelta = new Vector2(190f, 78f); rect.anchoredPosition = new Vector2(25f, -50f); }
                    else if (elite) { rect.sizeDelta = new Vector2(136f, 56f); rect.anchoredPosition = new Vector2(44f, -36f); }
                    else { rect.sizeDelta = new Vector2(120f, 28f); rect.anchoredPosition = new Vector2(19f, -71f); }
                }
            }

            // 普通关牌面"第N关"在羊皮纸锁定牌上会压挂锁纹章，锁定时隐藏（关名语义由状态字承担）。
            if (nodeIndexTexts != null && index < nodeIndexTexts.Length && nodeIndexTexts[index] != null)
            {
                nodeIndexTexts[index].gameObject.SetActive(node.Unlocked);
            }

            if (nodeMarks != null && index < nodeMarks.Length && nodeMarks[index] != null)
            {
                // 挂锁已烤进锁定牌，锁定节点不再叠"锁"字；已通关保留右上 ✓。
                var show = node.Cleared;
                nodeMarks[index].gameObject.SetActive(show);
                nodeMarks[index].text = "✓";
                nodeMarks[index].color = new Color(1f, 0.93f, 0.65f);
            }

            if (nodeCurrentMarks != null && index < nodeCurrentMarks.Length && nodeCurrentMarks[index] != null)
            {
                nodeCurrentMarks[index].SetActive(node.Current);
            }
        }

        /// <summary>切换选中高亮，不影响节点数据。</summary>
        public void Select(int index)
        {
            if (nodeGlows != null)
            {
                for (var i = 0; i < nodeGlows.Length; i++)
                {
                    if (nodeGlows[i] != null) nodeGlows[i].gameObject.SetActive(i == index);
                }
            }

            if (nodeOutlines != null)
            {
                for (var i = 0; i < nodeOutlines.Length; i++)
                {
                    if (nodeOutlines[i] != null) nodeOutlines[i].enabled = i == index;
                }
            }
        }

        /// <summary>把选中节点滚到视口偏上的位置，避免被底部详情面板挡住。</summary>
        public void Focus(int index)
        {
            if (scroll == null || content == null) return;
            if (index < 0 || index >= points.Length) return;
            EnsurePoints();

            var viewport = scroll.viewport != null ? scroll.viewport.rect.height : 0f;
            var limit = Mathf.Max(0f, content.rect.height - viewport);
            scroll.StopMovement();
            content.anchoredPosition = new Vector2(0f, Mathf.Clamp(points[index].y - viewport * 0.68f, 0f, limit));
        }

        /// <summary>非首章用地区色给地形叠一层色调。</summary>
        public void SetTerrainTint(Color tint)
        {
            if (terrainImages == null) return;
            var baseColor = Color.Lerp(Color.white, tint, 0.22f);
            for (var i = 0; i < terrainImages.Length; i++)
            {
                if (terrainImages[i] != null) terrainImages[i].color = baseColor;
            }
        }

        public void ApplyDetail(ChapterDetail detail)
        {
            if (detailTitleText != null) detailTitleText.text = detail.Title;
            if (detailEnemyText != null) detailEnemyText.text = detail.Enemy;
            if (detailRewardStateText != null) detailRewardStateText.text = detail.RewardState;

            var rewards = detail.Rewards ?? new string[0];
            if (detailSlots != null)
            {
                for (var i = 0; i < detailSlots.Length; i++)
                {
                    if (detailSlots[i] != null) detailSlots[i].SetActive(i < rewards.Length);
                }
            }

            // 奖励图标与数值同源：IconKind 由宿主按 GuxuReward 组成算好传入，-1 表示宝石。
            if (detailSlotIcons != null && detail.RewardIconKinds != null)
            {
                for (var i = 0; i < detailSlotIcons.Length; i++)
                {
                    if (detailSlotIcons[i] == null) continue;
                    if (i >= detail.RewardIconKinds.Length) { detailSlotIcons[i].enabled = false; continue; }
                    var kind = detail.RewardIconKinds[i];
                    detailSlotIcons[i].sprite = kind < 0
                        ? GuxuItemIcons.Gem(detail.RewardGemIndex + 1)
                        : GuxuUiArt.BattlePrepReward(kind);
                    detailSlotIcons[i].enabled = detailSlotIcons[i].sprite != null;
                }
            }

            if (detailSlotLabels != null)
            {
                for (var i = 0; i < detailSlotLabels.Length; i++)
                {
                    if (detailSlotLabels[i] != null) detailSlotLabels[i].text = i < rewards.Length ? rewards[i] : string.Empty;
                }
            }

            if (challengeText != null) challengeText.text = detail.ChallengeLabel;
            if (challengeButton != null) challengeButton.interactable = detail.CanEnter;
        }

        public void SetHintVisible(bool visible)
        {
            if (hintRoot != null) hintRoot.SetActive(visible);
        }

        /// <summary>头部动态值：章节名、通关数、宝匣状态。Ink 为头部文字色（随章节底图明暗配置，alpha=0 时视图回退深墨）。</summary>
        public struct ChapterHeader
        {
            public string Name;
            public string Story;
            public string Progress;
            public int ClearedCount;
            public bool ChestReady;
            public string ChestState;
            public Color Ink;
        }

        /// <summary>单关节点状态。Label 由控制器按章节规则生成，视图不拼业务文案。</summary>
        public struct ChapterNodeState
        {
            public string Label;
            public bool Unlocked;
            public bool Cleared;
            public bool Current;
        }

        /// <summary>底部选中详情。Rewards 已是「名称 + 数值」成品文本；图标口径由宿主算好传入。</summary>
        public struct ChapterDetail
        {
            public string Title;
            public string Enemy;
            public string RewardState;
            public string[] Rewards;
            public int[] RewardIconKinds;
            public int RewardGemIndex;
            public string ChallengeLabel;
            public bool CanEnter;
        }
    }
}
