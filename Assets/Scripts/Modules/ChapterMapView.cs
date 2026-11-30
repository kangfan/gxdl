using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.Modules
{
    /// <summary>显示章节、路径节点和选中关卡的实时快照。</summary>
    public sealed class ChapterMapView : UiModule
    {
        public override string ModuleId => "ChapterMapView";

        public const int NodeCount = 20;
        public const float ContentHeight = 2860f;
        static readonly float[] PathX = { 160f, 358f, 542f, 387f, 174f, 300f, 510f, 390f };
        static readonly Color MutedGold = new Color(.65f, .72f, .7f);

        [Header("地形与节点素材")]
        [SerializeField] Image chapterBackgroundImage;
        [SerializeField] Sprite nodeClearedSprite;
        [SerializeField] Sprite nodeOpenSprite;
        [SerializeField] Sprite nodeLockedSprite;
        [SerializeField] Sprite eliteBadge;
        [SerializeField] Sprite bossBadge;
        [SerializeField] Sprite clearedBadge;
        [SerializeField] Sprite lockedBadge;

        [Header("章节头部")]
        [SerializeField] Button backButton;
        [SerializeField] Text chapterNameText;
        [SerializeField] Text chapterStoryText;
        [SerializeField] Text chapterProgressText;
        [SerializeField] RectTransform progressFill;
        [SerializeField] Image[] milestones;
        [SerializeField] RectTransform[] milestoneChecks;
        [SerializeField] Button claimButton;
        [SerializeField] Image chestArt;
        [SerializeField] Text chestStateText;

        [Header("路径节点")]
        [SerializeField] ScrollRect scroll;
        [SerializeField] RectTransform content;
        [SerializeField] Button[] nodeButtons;
        [SerializeField] Image[] nodeGlows;
        [SerializeField] Image[] nodeArts;
        [SerializeField] Text[] nodeLabels;
        [SerializeField] Image[] nodeKindBadges;
        [SerializeField] Image[] nodeStateBadges;
        [SerializeField] GameObject[] nodeCurrentMarks;

        [Header("底部详情")]
        [SerializeField] Text detailTitleText;
        [SerializeField] Text detailEnemyText;
        [SerializeField] Text detailRewardStateText;
        [SerializeField] GameObject[] detailSlots;
        [SerializeField] Text[] detailSlotLabels;
        [SerializeField] Image[] detailSlotIcons;
        [SerializeField] Button challengeButton;
        [SerializeField] Text challengeText;
        [SerializeField] Button growthButton;

        public Button Back => backButton;
        public Button Chest => claimButton;
        public Button Challenge => challengeButton;
        public Button Growth => growthButton;

        public static Vector2 PointOf(int index) => new Vector2(PathX[index % PathX.Length], 88f + index * 140f);

        public void BindNodeCallbacks(System.Action<int> handler)
        {
            if (nodeButtons == null || handler == null) return;
            for (var i = 0; i < nodeButtons.Length; i++)
            {
                if (nodeButtons[i] == null) continue;
                var index = i;
                nodeButtons[i].onClick.RemoveAllListeners();
                GuxuUiAudio.AddButtonListener(nodeButtons[i], () => handler(index));
            }
        }

        public void BindChallenge(System.Action handler)
        {
            if (challengeButton == null || handler == null) return;
            challengeButton.onClick.RemoveAllListeners();
            GuxuUiAudio.AddButtonListener(challengeButton, () => handler());
        }

        public void BindGrowth(System.Action handler)
        {
            if (growthButton == null || handler == null) return;
            growthButton.onClick.RemoveAllListeners();
            GuxuUiAudio.AddButtonListener(growthButton, () => handler());
        }

        public void Apply(int chapterIndex, ChapterHeader header, ChapterNodeState[] nodes)
        {
            if (chapterBackgroundImage != null)
            {
                var bg = Resources.Load<Sprite>("Game/Guxu/Expansion/UI/chapter-bg-" + (chapterIndex + 1).ToString("00"));
                if (bg != null) chapterBackgroundImage.sprite = bg;
            }

            if (chapterNameText != null) chapterNameText.text = header.Name;
            if (chapterStoryText != null) chapterStoryText.text = header.Story;
            if (chapterProgressText != null) chapterProgressText.text = header.Progress;
            if (progressFill != null)
            {
                progressFill.anchorMax = new Vector2(Mathf.Clamp01(header.ClearedCount / (float)NodeCount), 1f);
                progressFill.offsetMin = progressFill.offsetMax = Vector2.zero;
            }
            if (milestones != null)
            {
                for (var i = 0; i < milestones.Length; i++)
                {
                    var reached = header.ClearedCount >= (i + 1) * 5;
                    if (milestones[i] != null) milestones[i].color = reached ? Color.white : MutedGold;
                    if (milestoneChecks != null && i < milestoneChecks.Length && milestoneChecks[i] != null)
                        milestoneChecks[i].gameObject.SetActive(reached);
                }
            }
            if (claimButton != null) claimButton.interactable = header.ChestReady;
            if (chestArt != null) chestArt.color = header.ChestReady ? Color.white : MutedGold;
            if (chestStateText != null) chestStateText.text = header.ChestState;

            var count = nodes == null ? 0 : Mathf.Min(nodes.Length, nodeButtons == null ? 0 : nodeButtons.Length);
            for (var i = 0; i < count; i++) ApplyNode(i, nodes[i]);
            Select(-1);
        }

        void ApplyNode(int index, ChapterNodeState node)
        {
            if (nodeArts != null && index < nodeArts.Length && nodeArts[index] != null)
            {
                var art = nodeArts[index];
                art.sprite = !node.Unlocked ? nodeLockedSprite : node.Cleared ? nodeClearedSprite : nodeOpenSprite;
            }
            if (nodeLabels != null && index < nodeLabels.Length && nodeLabels[index] != null)
                nodeLabels[index].text = node.Label;
            if (nodeKindBadges != null && index < nodeKindBadges.Length)
                SetBadge(nodeKindBadges[index], node.Boss ? bossBadge : node.Elite ? eliteBadge : null);
            if (nodeStateBadges != null && index < nodeStateBadges.Length)
                SetBadge(nodeStateBadges[index], node.Cleared ? clearedBadge : !node.Unlocked ? lockedBadge : null);
            if (nodeCurrentMarks != null && index < nodeCurrentMarks.Length && nodeCurrentMarks[index] != null)
                nodeCurrentMarks[index].SetActive(node.Current);
        }

        static void SetBadge(Image image, Sprite sprite)
        {
            if (image == null) return;
            image.sprite = sprite;
            image.enabled = sprite != null;
        }

        public void Select(int index)
        {
            if (nodeGlows == null) return;
            for (var i = 0; i < nodeGlows.Length; i++)
                if (nodeGlows[i] != null) nodeGlows[i].gameObject.SetActive(i == index);
        }

        public void Focus(int index)
        {
            if (scroll == null || content == null || index < 0 || index >= NodeCount) return;
            var viewport = scroll.viewport != null ? scroll.viewport.rect.height : 0f;
            var limit = Mathf.Max(0f, content.rect.height - viewport);
            scroll.StopMovement();
            content.anchoredPosition = new Vector2(0f, Mathf.Clamp(PointOf(index).y - viewport * .62f, 0f, limit));
        }

        public void ApplyDetail(ChapterDetail detail)
        {
            if (detailTitleText != null) detailTitleText.text = detail.Title;
            if (detailEnemyText != null) detailEnemyText.text = detail.Enemy;
            if (detailRewardStateText != null) detailRewardStateText.text = detail.RewardState;

            var rewards = detail.Rewards ?? System.Array.Empty<string>();
            if (detailSlots != null)
            {
                for (var i = 0; i < detailSlots.Length; i++)
                    if (detailSlots[i] != null) detailSlots[i].SetActive(i < rewards.Length);
            }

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
                    if (detailSlotLabels[i] != null) detailSlotLabels[i].text = i < rewards.Length ? rewards[i] : string.Empty;
            }

            if (challengeText != null) challengeText.text = detail.ChallengeLabel;
            if (challengeButton != null) challengeButton.interactable = detail.CanEnter;
        }

        public struct ChapterHeader
        {
            public string Name;
            public string Story;
            public string Progress;
            public int ClearedCount;
            public bool ChestReady;
            public string ChestState;
        }

        public struct ChapterNodeState
        {
            public string Label;
            public bool Unlocked;
            public bool Cleared;
            public bool Current;
            public bool Boss;
            public bool Elite;
        }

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
