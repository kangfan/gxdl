using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.Modules
{
    /// <summary>显示章节、路径节点和选中关卡的实时快照。</summary>
    public sealed class ChapterMapView : UiModule
    {
        public override string ModuleId => "ChapterMapView";

        public const int NodeCount = 20;
        public const float ContentHeight = 2520f;
        public const float TerrainHeight = 920f;
        public const float TerrainStride = 800f;
        // Platform foot positions measured in the source terrain's 720 x 1280 pixel coordinates.
        static readonly Vector2[][] Platforms = {
            new[] { new Vector2(600,300), new Vector2(490,360), new Vector2(320,412), new Vector2(490,502), new Vector2(170,551), new Vector2(465,652), new Vector2(275,900) },
            new[] { new Vector2(342,350), new Vector2(630,352), new Vector2(553,394), new Vector2(495,476), new Vector2(260,554), new Vector2(492,664), new Vector2(270,895) },
            new[] { new Vector2(455,378), new Vector2(580,420), new Vector2(350,480), new Vector2(555,560), new Vector2(200,650), new Vector2(530,770), new Vector2(225,960) },
            new[] { new Vector2(625,355), new Vector2(525,410), new Vector2(425,475), new Vector2(575,548), new Vector2(220,624), new Vector2(480,778), new Vector2(310,995) },
            new[] { new Vector2(645,345), new Vector2(532,380), new Vector2(412,435), new Vector2(535,505), new Vector2(180,600), new Vector2(505,735), new Vector2(285,980) },
            new[] { new Vector2(535,360), new Vector2(630,440), new Vector2(495,493), new Vector2(325,583), new Vector2(495,705), new Vector2(500,860), new Vector2(240,1050) },
            new[] { new Vector2(640,305), new Vector2(590,378), new Vector2(483,428), new Vector2(345,494), new Vector2(185,590), new Vector2(430,720), new Vector2(295,990) },
            new[] { new Vector2(600,411), new Vector2(410,481), new Vector2(194,548), new Vector2(530,620), new Vector2(188,730), new Vector2(532,865), new Vector2(260,1025) },
            new[] { new Vector2(535,267), new Vector2(365,329), new Vector2(520,398), new Vector2(250,464), new Vector2(525,560), new Vector2(220,678), new Vector2(455,860) },
            new[] { new Vector2(620,345), new Vector2(340,410), new Vector2(645,425), new Vector2(500,520), new Vector2(230,608), new Vector2(475,735), new Vector2(280,965) },
        };
        readonly Rect[] labelRects = new Rect[NodeCount];
        int currentChapter;
        static readonly Color MutedGold = new Color(.65f, .72f, .7f);

        [Header("地形与节点素材")]
        [SerializeField] ChapterTerrainImage[] terrainImages;
        [SerializeField] RawImage[] chapterBackdrops;
        [SerializeField] ChapterRouteImage[] routeSegments;
        [SerializeField] Sprite nodeClearedSprite;
        [SerializeField] Sprite nodeOpenSprite;
        [SerializeField] Sprite nodeBossSprite;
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

        public static Vector2 PointOf(int index) => PointOf(0, index);
        public static Vector2 PointOf(int chapterIndex, int index)
        {
            var segment = index / 7;
            var local = index % 7 + (segment == 2 ? 1 : 0);
            var point = Platforms[Mathf.Clamp(chapterIndex, 0, Platforms.Length - 1)][local];
            return new Vector2(segment == 1 ? 720f - point.x : point.x, segment * TerrainStride + point.y - 200f);
        }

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
            currentChapter = chapterIndex;
            var background = Resources.Load<Sprite>("Game/Guxu/Expansion/UI/chapter-bg-" + (chapterIndex + 1).ToString("00"));
            if (terrainImages != null && background != null)
                foreach (var terrain in terrainImages) if (terrain != null) terrain.texture = background.texture;
            if (chapterBackdrops != null && background != null)
                foreach (var backdrop in chapterBackdrops) if(backdrop != null) backdrop.texture = background.texture;
            if (routeSegments != null)
                for (var i=0; i<routeSegments.Length; i++)
                {
                    var from=PointOf(chapterIndex,(i+1)*7-1);
                    var to=PointOf(chapterIndex,(i+1)*7);
                    routeSegments[i].SetEndpoints(from,to);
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

            PlaceLabels(chapterIndex);
            var count = nodes == null ? 0 : Mathf.Min(nodes.Length, nodeButtons == null ? 0 : nodeButtons.Length);
            for (var i = 0; i < count; i++) ApplyNode(i, nodes[i]);
            Select(-1);
        }

        void ApplyNode(int index, ChapterNodeState node)
        {
            var point=PointOf(currentChapter,index);
            var root=(RectTransform)nodeButtons[index].transform;
            root.anchoredPosition=new Vector2(point.x-48f,-(point.y-86f));
            var label=labelRects[index];
            var labelX=label.x-(point.x-48f); var labelY=label.y-(point.y-86f);
            nodeArts[index].rectTransform.anchoredPosition=new Vector2(3f,0f);
            nodeGlows[index].rectTransform.anchoredPosition=new Vector2(-13f,10f);
            nodeLabels[index].rectTransform.anchoredPosition=new Vector2(labelX+4f,-labelY);
            ((RectTransform)root.Find("Label Surface")).anchoredPosition=new Vector2(labelX,-labelY);
            nodeKindBadges[index].rectTransform.anchoredPosition=new Vector2(labelX+4f,-labelY+26f);
            nodeStateBadges[index].rectTransform.anchoredPosition=new Vector2(69f,-68f);
            ((RectTransform)nodeCurrentMarks[index].transform).anchoredPosition=new Vector2(-33f,22f);
            if (nodeArts != null && index < nodeArts.Length && nodeArts[index] != null)
            {
                var art = nodeArts[index];
                art.sprite = node.Boss ? nodeBossSprite : !node.Unlocked ? nodeLockedSprite : node.Cleared ? nodeClearedSprite : nodeOpenSprite;
                art.color = !node.Boss || (node.Unlocked && !node.Cleared) ? Color.white : node.Cleared ? new Color(.64f,.82f,.74f) : new Color(.54f,.60f,.60f);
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

        // Keep labels away from neighbouring labels and landmarks without moving their terrain feet.
        void PlaceLabels(int chapterIndex)
        {
            var offsets = new[] { 0f, -18f, 18f, -36f, 36f, -54f, 54f };
            for (var i=0; i<NodeCount; i++)
            {
                var point=PointOf(chapterIndex,i);
                var bestScore=float.MaxValue;
                foreach (var left in new[] { point.x>460f, point.x<=460f })
                foreach (var offset in offsets)
                {
                    var rect=new Rect(point.x+(left?-222f:48f),point.y-60f+offset,176f,60f);
                    if(rect.xMin<8f || rect.xMax>712f) continue;
                    var score=Mathf.Abs(offset)*.01f;
                    var padded=new Rect(rect.x-7f,rect.y-7f,rect.width+14f,rect.height+14f);
                    for(var j=0;j<i;j++) if(padded.Overlaps(labelRects[j])) score+=1000f;
                    for(var j=0;j<NodeCount;j++)
                    {
                        if(j==i)continue;
                        var other=PointOf(chapterIndex,j);
                        if(padded.Overlaps(new Rect(other.x-40f,other.y-82f,80f,86f))) score+=100f;
                    }
                    if(score>=bestScore)continue;
                    bestScore=score;labelRects[i]=rect;
                }
            }
            // The tree-root approach shares a narrow height band with its next two islands.
            // Reserve the first landmark's full selection ring, then use the free outer side.
            if(chapterIndex==1)
            {
                labelRects[2]=new Rect(264f,182f,176f,60f);
                labelRects[3]=new Rect(536f,216f,176f,60f);
                labelRects[9]=new Rect(280f,982f,176f,60f);
                labelRects[10]=new Rect(8f,1016f,176f,60f);
            }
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
            content.anchoredPosition = new Vector2(0f, Mathf.Clamp(PointOf(currentChapter, index).y - viewport * .62f, 0f, limit));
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
                    if (detailSlotLabels[i] != null) detailSlotLabels[i].text = i < rewards.Length ? rewards[i].Replace(" +", "\n+") : string.Empty;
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

