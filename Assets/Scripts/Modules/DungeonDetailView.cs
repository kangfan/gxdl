using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.Modules
{
    /// <summary>
    /// 秘境详情（十层难度路径）视图。十层节点的可用、通关、选中状态与底部详情
    /// 都由控制器按 Rules.Save.dungeonClears / dungeonClaims 填入。
    /// </summary>
    public sealed class DungeonDetailView : UiModule
    {
        public override string ModuleId => "DungeonDetailView";

        /// <summary>十层节点中心坐标（页面左上原点，y 向下）。v4 紧凑网格：2×5 直排、一屏全见、无滚动。</summary>
        public static readonly Vector2[] TierPoints =
        {
            new Vector2(195f, 254f), new Vector2(525f, 254f), new Vector2(195f, 418f),
            new Vector2(525f, 418f), new Vector2(195f, 582f), new Vector2(525f, 582f),
            new Vector2(195f, 746f), new Vector2(525f, 746f), new Vector2(195f, 910f),
            new Vector2(525f, 910f)
        };

        /// <summary>路径内容总高，与生成器 ContentHeight、宿主锁定罩口径一致。</summary>
        public const float ContentHeight = 1530f;

        [Header("头部")]
        [SerializeField] Button backButton;
        [SerializeField] Text nameText;
        [SerializeField] Text attemptsText;
        [SerializeField] Button historyButton;

        [Header("十层路径")]
        [SerializeField] ScrollRect scroll;
        [SerializeField] RectTransform content;
        [SerializeField] Image lockedShade;
        [SerializeField] Image lockedShadeFade;
        [SerializeField] Button[] tierButtons;
        [SerializeField] Image[] tierPlates;
        [SerializeField] GameObject[] tierSelections;
        [SerializeField] Text[] tierNumbers;
        [SerializeField] Text[] tierStates;

        [Header("换皮（chapter-dungeon-20261126）")]
        [SerializeField] Sprite tierClearedSprite;
        [SerializeField] Sprite tierCurrentSprite;
        [SerializeField] Sprite tierLockedSprite;
        [SerializeField] Image[] detailSlotIcons;

        [Header("底部详情")]
        [SerializeField] Text detailTitleText;
        [SerializeField] Text detailRewardStateText;
        [SerializeField] GameObject[] detailSlots;
        [SerializeField] Text[] detailSlotLabels;
        [SerializeField] Text conditionText;
        [SerializeField] Button challengeButton;
        [SerializeField] Text challengeText;
        [SerializeField] Button sweepButton;

        public Button Back => backButton;

        public Button History => historyButton;

        public Button Challenge => challengeButton;

        public Button Sweep => sweepButton;

        public void BindTierCallbacks(System.Action<int> handler)
        {
            if (tierButtons == null || handler == null) return;
            for (var i = 0; i < tierButtons.Length; i++)
            {
                if (tierButtons[i] == null) continue;
                var tier = i + 1;
                tierButtons[i].onClick.RemoveAllListeners();
                GuxuUiAudio.AddButtonListener(tierButtons[i], () => handler(tier));
            }
        }

        public void BindChallenge(System.Action handler)
        {
            if (challengeButton == null || handler == null) return;
            challengeButton.onClick.RemoveAllListeners();
            GuxuUiAudio.AddButtonListener(challengeButton, () => handler());
        }

        public void BindSweep(System.Action handler)
        {
            if (sweepButton == null || handler == null) return;
            sweepButton.onClick.RemoveAllListeners();
            GuxuUiAudio.AddButtonListener(sweepButton, () => handler());
        }

        /// <summary>按秘境与存档刷新头部与十层路径。</summary>
        public void Apply(DetailHeader header, TierNodeState[] tiers)
        {
            if (nameText != null) nameText.text = header.Name;
            if (attemptsText != null) attemptsText.text = header.Attempts;
            if (historyButton != null) historyButton.gameObject.SetActive(header.ShowHistory);

            // 未开层的路径整体压暗：从内容顶部盖到最后一开层与下一层的中点（y 自顶向下）。
            if (lockedShade != null)
            {
                lockedShade.gameObject.SetActive(header.LockBottom > 0f);
                if (header.LockBottom > 0f)
                {
                    var rect = lockedShade.rectTransform;
                    rect.anchorMin = new Vector2(0f, 1f);
                    rect.anchorMax = new Vector2(1f, 1f);
                    rect.pivot = new Vector2(0.5f, 1f);
                    rect.sizeDelta = new Vector2(0f, header.LockBottom);
                    rect.anchoredPosition = Vector2.zero;
                }
            }

            // P2-2：锁定罩下沿挂渐变淡出带，消除横贯全页的硬切线；淡出带紧贴罩底边。
            if (lockedShadeFade != null)
            {
                lockedShadeFade.gameObject.SetActive(header.LockBottom > 0f);
                if (header.LockBottom > 0f)
                {
                    var fade = lockedShadeFade;
                    if (fade.sprite == null) fade.sprite = LockedFadeSprite();
                    fade.enabled = fade.sprite != null;
                    var fadeRect = fade.rectTransform;
                    fadeRect.anchorMin = new Vector2(0f, 1f);
                    fadeRect.anchorMax = new Vector2(1f, 1f);
                    fadeRect.pivot = new Vector2(0.5f, 1f);
                    fadeRect.sizeDelta = new Vector2(0f, FadeHeight);
                    fadeRect.anchoredPosition = new Vector2(0f, -header.LockBottom);
                }
            }

            var count = tiers == null ? 0 : Mathf.Min(tiers.Length, tierButtons == null ? 0 : tierButtons.Length);
            for (var i = 0; i < count; i++) ApplyTier(i, tiers[i]);
        }

        void ApplyTier(int index, TierNodeState tier)
        {
            if (tierButtons != null && index < tierButtons.Length && tierButtons[index] != null) tierButtons[index].interactable = tier.Unlocked;

            // 铭牌三态：已通关（左上烤 ✓ 徽记）、当前可挑战（金框）、锁定（锁链暗牌）。
            if (tierPlates != null && index < tierPlates.Length && tierPlates[index] != null)
            {
                var plate = tierPlates[index];
                if (tier.Cleared && tierClearedSprite != null) { plate.sprite = tierClearedSprite; plate.color = Color.white; }
                else if (tier.Unlocked && tierCurrentSprite != null) { plate.sprite = tierCurrentSprite; plate.color = Color.white; }
                else if (tierLockedSprite != null) { plate.sprite = tierLockedSprite; plate.color = Color.white; }
            }

            if (tierSelections != null && index < tierSelections.Length && tierSelections[index] != null) tierSelections[index].SetActive(tier.Selected);
            if (tierNumbers != null && index < tierNumbers.Length && tierNumbers[index] != null) tierNumbers[index].text = (index + 1).ToString();

            // P2-3：铭牌下横条按真实存档状态填实时字（已通关/可挑战/未解锁），不再留空横条。
            // ✓ 与锁链已烤进铭牌，文字只作状态补充；颜色随铭牌三态配（青玉牌用墨字、锁链暗牌用米白）。
            if (tierStates != null && index < tierStates.Length && tierStates[index] != null)
            {
                var state = tierStates[index];
                if (tier.Unlocked && !tier.Cleared)
                {
                    state.gameObject.SetActive(true);
                    state.text = "可挑战";
                    state.color = new Color(0.42f, 0.3f, 0.08f);
                }
                else if (tier.Cleared)
                {
                    state.gameObject.SetActive(true);
                    state.text = "已通关";
                    state.color = new Color(0.12f, 0.25f, 0.28f);
                }
                else
                {
                    state.gameObject.SetActive(true);
                    state.text = "未解锁";
                    state.color = new Color(0.82f, 0.84f, 0.8f);
                }
            }
        }

        /// <summary>把选中/当前档位滚到视口内，长内容打开时定位到玩家可挑战的层。</summary>
        public void Focus(int tier)
        {
            if (scroll == null || content == null || tier < 1 || tier > TierPoints.Length) return;
            var viewport = scroll.viewport != null ? scroll.viewport.rect.height : 0f;
            if (viewport <= 0f) return;
            var limit = Mathf.Max(0f, content.rect.height - viewport);
            scroll.StopMovement();
            content.anchoredPosition = new Vector2(0f,
                Mathf.Clamp(TierPoints[tier - 1].y - viewport * 0.55f, 0f, limit));
        }

        /// <summary>只切换选中环，供点选时局部刷新。</summary>
        public void Select(int tier)
        {
            if (tierSelections == null) return;
            for (var i = 0; i < tierSelections.Length; i++)
            {
                if (tierSelections[i] != null) tierSelections[i].SetActive(i == tier - 1);
            }
        }

        public void ApplyDetail(DetailContent detail)
        {
            if (detailTitleText != null) detailTitleText.text = detail.Title;
            if (detailRewardStateText != null) detailRewardStateText.text = detail.RewardState;
            if (conditionText != null) conditionText.text = detail.Condition;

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
            if (challengeButton != null) challengeButton.interactable = detail.CanChallenge;
            if (sweepButton != null) sweepButton.interactable = detail.CanSweep;
        }

        /// <summary>锁定罩下渐变淡出带高度（内容像素）。</summary>
        const float FadeHeight = 130f;

        static Sprite lockedFadeSprite;

        /// <summary>
        /// 运行时生成一次的垂直渐变贴图（顶部同罩色不透明、底部全透明）。
        /// Sprite.Create 引用不入 prefab，仅运行时挂在 Locked Shade Fade 上。
        /// </summary>
        static Sprite LockedFadeSprite()
        {
            if (lockedFadeSprite != null) return lockedFadeSprite;
            var texture = new Texture2D(4, 64, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[4 * 64];
            for (var y = 0; y < 64; y++)
            {
                // v=0 在贴图底部：alpha 自底 0 渐升至顶 1，smoothstep 让淡出更柔和。
                var t = y / 63f;
                var alpha = t * t * (3f - 2f * t);
                var pixel = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                for (var x = 0; x < 4; x++) pixels[y * 4 + x] = pixel;
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            lockedFadeSprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, 64f), new Vector2(0.5f, 0.5f), 100f);
            return lockedFadeSprite;
        }

        public struct DetailHeader
        {
            public string Name;
            public string Attempts;
            public bool ShowHistory;
            public float LockBottom;
        }

        public struct TierNodeState
        {
            public bool Unlocked;
            public bool Cleared;
            public bool Selected;
        }

        public struct DetailContent
        {
            public string Title;
            public string RewardState;
            public string[] Rewards;
            public int[] RewardIconKinds;
            public int RewardGemIndex;
            public string Condition;
            public string ChallengeLabel;
            public bool CanChallenge;
            public bool CanSweep;
        }
    }
}
