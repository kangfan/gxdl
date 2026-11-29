using System.Collections.Generic;
using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    /// <summary>
    /// 章节地图 prefab 生成器（换皮批次 chapter-dungeon-20261126 + map-20261126）。
    /// 20 个关卡节点的坐标按 ChapterMapView.PointOf 预先摆好，
    /// 关卡文字、铭牌三态、章节底图与底部详情由 ChapterMapView.Apply 在运行时按存档填入。
    /// 节点名与 Bind 路径保持旧契约：Stage i / Glow / Art / Index / Label / Mark / Current。
    /// </summary>
    [InitializeOnLoad]
    public static class ChapterMapPrefabSource
    {
        public const string PrefabPath = "Assets/Resources/" + UiScreens.ChapterMap + ".prefab";
        const string SkinPath = "Assets/Resources/Game/Guxu/Expansion/UI/";

        const float ContentHeight = 2800f;
        const float HeaderHeight = 230f;
        const float DetailHeight = 394f;

        static readonly Color Ink = new Color(0.12f, 0.25f, 0.28f);
        static readonly Color StoryInk = new Color(0.22f, 0.3f, 0.36f);
        static readonly Color ChallengeInk = new Color(0.42f, 0.26f, 0.03f);

        static ChapterMapPrefabSource()
        {
            ScreenPrefabKit.Register("ChapterMap", Build);
        }

        [MenuItem("Gxdl/UI/生成/章节地图", priority = 302)]
        public static void Generate()
        {
            var path = Build();
            if (path != null) EditorUtility.DisplayDialog("生成完成", "已生成\n" + path, "确定");
        }

        static Sprite Skin(string key)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + key + ".png");
            if (sprite == null) Debug.LogError("[ChapterMap] 缺少换皮切片：" + SkinPath + key + ".png");
            return sprite;
        }

        static Image SkinImage(UiPrefabBuilder builder, string parent, string name,
            float x, float y, float width, float height, string key, bool raycast = false)
        {
            var image = builder.Node(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
            image.sprite = Skin(key);
            image.enabled = image.sprite != null;
            image.raycastTarget = raycast;
            return image;
        }

        public static string Build()
        {
            using (var builder = new UiPrefabBuilder("ChapterMapView",
                new Vector2(UiRootLayout.DesignWidth, UiRootLayout.DesignHeight)))
            {
                var root = builder.Root;
                AnchorUtility.Apply(root, AnchorPreset.Stretch, Vector2.zero, Vector2.zero);
                ScreenPrefabKit.AddRootComponents(root);

                // 整页山水底图：prefab 默认挂第 1 章，运行时 Apply 按真实进度所在章切换。
                var background = builder.AnchoredNode("", "Background", AnchorPreset.Stretch, Vector2.zero)
                    .gameObject.AddComponent<Image>();
                background.sprite = Skin("chapter-bg-01");
                background.color = background.sprite != null ? Color.white : new Color(0.015f, 0.045f, 0.065f);
                background.raycastTarget = false;
                background.gameObject.AddComponent<UiViewportBackground>();

                BuildMap(builder);
                BuildHeader(builder);
                BuildDetail(builder);

                var path = builder.Save(PrefabPath);
                AssetDatabase.SaveAssets();
                if (path != null) Bind(path);
                return path;
            }
        }

        static void BuildMap(UiPrefabBuilder builder)
        {
            // 视口在头部与详情之间四向拉伸，高度随屏幕变化，内容高度固定为四段地形。
            // 换皮后地形段删除，背景改为整页图，滚动内容只剩关卡节点。
            var viewport = builder.AnchoredNode("", "Chapter Map Viewport", AnchorPreset.Stretch,
                new Vector2(0f, -HeaderHeight - DetailHeight), new Vector2(0f, HeaderHeight));
            viewport.offsetMin = new Vector2(0f, DetailHeight);
            viewport.offsetMax = new Vector2(0f, -HeaderHeight);

            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = builder.Node("Chapter Map Viewport", "Chapter Map Content", 0f, 0f, 720f, ContentHeight);
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 90f;
            scroll.decelerationRate = 0.06f;

            for (var i = 0; i < 20; i++) BuildNode(builder, i);
        }

        static void BuildNode(UiPrefabBuilder builder, int index)
        {
            var point = ChapterMapView.PointOf(index);
            var boss = index % 20 == 19;
            var elite = !boss && (index + 1) % 5 == 0;
            // 铭牌沿用旧点击宽度，高度按 map-node 铭牌比例（241:214）收窄。
            var width = boss ? 200f : elite ? 146f : 120f;
            var height = boss ? 178f : elite ? 130f : 107f;
            var hitWidth = boss ? 240f : elite ? 224f : 158f;
            var parent = "Chapter Map Viewport/Chapter Map Content";
            var name = "Stage " + (index + 1);

            // 按钮中心对齐平台点，上部留 46px 给选中光晕。
            var button = builder.Node(parent, name,
                point.x - hitWidth * 0.5f, point.y + 8f - height, hitWidth, height + 46f);
            var buttonImage = button.gameObject.AddComponent<Image>();
            buttonImage.color = new Color(0f, 0f, 0f, 0.001f);
            buttonImage.raycastTarget = true;
            var selectable = button.gameObject.AddComponent<Button>();
            selectable.targetGraphic = buttonImage;
            selectable.transition = Selectable.Transition.None;
            selectable.name = name;

            var glowWidth = elite || boss ? 270f : 180f;
            var glow = builder.ImageNode(parent + "/" + name, "Glow", (hitWidth - glowWidth) * 0.5f, height - 48f,
                glowWidth, 88f, Color.white);
            glow.name = "Glow";
            glow.sprite = Skin("map-deco-halo");
            glow.enabled = glow.sprite != null;
            glow.gameObject.SetActive(false);

            // 铭牌三态由运行时切换：当前金框 / 通关青框 / 未解锁青框压灰。
            var art = builder.ImageNode(parent + "/" + name, "Art", (hitWidth - width) * 0.5f, 0f, width, height, Color.white);
            art.name = "Art";
            art.sprite = Skin("map-node-cleared");
            art.enabled = art.sprite != null;
            art.gameObject.AddComponent<Outline>().enabled = false;

            if (!elite && !boss)
            {
                builder.TextNode(parent + "/" + name, "Index", 0f, 21f, hitWidth, 40f,
                    "第" + (index + 1) + "关", 26, ScreenPrefabKit.Cream, TextAnchor.MiddleCenter);
            }

            if (elite || boss)
            {
                // 精英/首领的牌下横条：青玉小横牌切片 + 固定关卡类型副题（首领/精英由节点序号决定）。
                // P1-1 返工：关名与状态改为实时文字放进大牌牌面（运行时 nodeLabels 填"第N关\n状态"），
                // 横条只保留类型副题，不再承担全部文案。
                var plate = SkinImage(builder, parent + "/" + name, "Plate", 0f, height - 5f, hitWidth, 39f, "map-btn-secondary");
                if (plate != null) plate.type = Image.Type.Sliced;
                builder.TextNode(parent + "/" + name, "Kind", 4f, height - 5f, hitWidth - 8f, 39f,
                    boss ? "· 首领 ·" : "· 精英 ·", 20, ScreenPrefabKit.Cream, TextAnchor.MiddleCenter);

                // 牌面文字：避开牌顶"当前"绶带区，居中于金框内部。
                var faceTop = boss ? 50f : 36f;
                var faceHeight = boss ? 78f : 56f;
                builder.TextNode(parent + "/" + name, "Label", (hitWidth - width) * 0.5f + 5f, faceTop,
                    width - 10f, faceHeight, string.Empty, boss ? 24 : 20, ScreenPrefabKit.Cream, TextAnchor.MiddleCenter);
            }
            else
            {
                // 快审微瑕修复：状态行（可挑战/已通关/未解锁）原先贴牌底（bottom=height），
                // 字形触到卷云框线；上移 8px 留出明显间隙。
                builder.TextNode(parent + "/" + name, "Label", 19f, height - 36f, 120f, 28f,
                    string.Empty, 20, ScreenPrefabKit.Cream, TextAnchor.MiddleCenter);
            }

            // ✓/锁标记收进牌面内：与状态行同排右侧的净区（避开牌缘卷云装饰与两行文字）。
            var markX = boss ? (hitWidth + width) * 0.5f - 52f
                : elite ? (hitWidth + width) * 0.5f - 35f
                : hitWidth * 0.5f - 16f;
            var markY = boss ? 88f : elite ? 46f : 57f;
            var mark = builder.TextNode(parent + "/" + name, "Mark", markX, markY, 32f, 35f,
                string.Empty, 22, ScreenPrefabKit.Cream, TextAnchor.MiddleCenter);
            mark.gameObject.SetActive(false);

            // P1-1/P1-4 返工：三种牌的"当前"绶带统一牌顶居中（普通关原先按首领牌旧坐标
            // 落在牌面内遮住关名），有绶带时状态语义由牌面文字承担，不再双"当前"。
            // 普通关牌矮（107 高，关名字形约从 y28 起），绶带略再上提保证不遮字。
            var currentX = (hitWidth - 103f) * 0.5f;
            var currentY = elite || boss ? -14f : -20f;
            var current = builder.Node(parent + "/" + name, "Current", currentX, currentY, 103f, 47f);
            // 绶带对齐效果图：暖金匾底 + 深棕字（普通关保持旧样式不受影响）。
            current.gameObject.AddComponent<Image>().color = new Color(0.97f, 0.8f, 0.4f, 0.96f);
            builder.TextNode(parent + "/" + name + "/Current", "Label", 0f, 0f, 103f, 47f, "当前", 26,
                new Color(0.30f, 0.15f, 0.025f), TextAnchor.MiddleCenter);
            current.gameObject.SetActive(false);
        }

        static void BuildHeader(UiPrefabBuilder builder)
        {
            // 头部不再压深色条带，题牌/返回钮自带底板浮在山水底图上（720 宽口径居中）。
            var header = builder.Node("", "Header", 0f, 0f, 720f, HeaderHeight);
            header.gameObject.AddComponent<Image>().color = Color.clear;

            var back = SkinImage(builder, "Header", "Back", 16f, 22f, 175f, 52f, "map-btn-back", true);
            if (back != null) back.type = Image.Type.Sliced;
            back.gameObject.AddComponent<Button>().targetGraphic = back;
            builder.TextNode("Header/Back", "Label", 0f, 0f, 175f, 52f, "返回", 24, ScreenPrefabKit.Cream, TextAnchor.MiddleCenter);

            var plate = SkinImage(builder, "Header", "Name Plate", 130f, 14f, 460f, 84f, "map-title-plate");
            if (plate != null) plate.type = Image.Type.Sliced;

            builder.TextNode("Header", "Name", 100f, 10f, 520f, 64f, string.Empty, 42, ScreenPrefabKit.Gold, TextAnchor.MiddleCenter);
            builder.TextNode("Header", "Story", 60f, 96f, 600f, 32f, string.Empty, 23, StoryInk, TextAnchor.MiddleCenter);

            // 进度轨整条切片（含四个里程碑节点与末端宝匣），里程碑文案实时标注。
            SkinImage(builder, "Header", "Progress Track", 92f, 160f, 537f, 39f, "map-progress-bar");

            var fill = builder.Node("Header", "Progress Fill", 92f, 194f, 537f, 3f);
            var fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = new Color(1f, 0.82f, 0.45f, 0f); // 进度由文字与轨道呈现，填充保留契约但不可见。
            fillImage.raycastTarget = false;
            // 只改水平 anchorMax 会让宽度塌成 0，这里显式清掉。
            fill.anchorMax = new Vector2(0f, 1f);
            fill.sizeDelta = new Vector2(537f, 3f);

            builder.TextNode("Header", "Progress", 235f, 128f, 250f, 30f, string.Empty, 24, StoryInk, TextAnchor.MiddleCenter);

            // 四个里程碑对应第 5 / 10 / 15 / 20 关，x 对齐轨道切片上的四个节点（20% 步进）。
            for (var i = 0; i < 4; i++)
            {
                var room = (i + 1) * 5;
                var center = 92f + 537f * (0.2f + 0.2f * i);
                builder.TextNode("Header", "Milestone " + i + " Label", center - 46f, 202f, 92f, 28f,
                    room + "关", 22, StoryInk, TextAnchor.MiddleCenter);
            }

            // 宝匣按钮压在轨道切片末端的烤焙宝匣上（轨心 y≈179），锁定/可领取状态由 View 压灰区分。
            var chest = builder.Node("Header", "Chest", 564f, 140f, 82f, 79f);
            var chestImage = chest.gameObject.AddComponent<Image>();
            chestImage.sprite = Skin("map-node-locked");
            chestImage.enabled = chestImage.sprite != null;
            chestImage.raycastTarget = true;
            chest.gameObject.AddComponent<Button>().targetGraphic = chestImage;
            builder.TextNode("Header/Chest", "State", -13f, 84f, 108f, 26f, string.Empty, 21, StoryInk, TextAnchor.MiddleCenter);
        }

        static void BuildDetail(UiPrefabBuilder builder)
        {
            // 详情面板贴底固定高度，地图视口的高度差额全部由它上方的地图吸收。
            // 面板本体用 map-panel-detail 切片，四周透出山水底图。
            var detail = builder.AnchoredNode("", "Detail", AnchorPreset.StretchBottom,
                new Vector2(0f, DetailHeight), Vector2.zero);
            detail.sizeDelta = new Vector2(0f, DetailHeight);
            detail.gameObject.AddComponent<Image>().color = Color.clear;

            var plate = SkinImage(builder, "Detail", "Plate", 11f, 0f, 698f, 384f, "map-panel-detail");
            if (plate != null) plate.type = Image.Type.Sliced;

            builder.TextNode("Detail", "Title", 170f, 14f, 360f, 46f, string.Empty, 31, ScreenPrefabKit.Gold, TextAnchor.MiddleCenter);
            builder.TextNode("Detail", "Enemy", 30f, 66f, 660f, 38f, string.Empty, 26, ScreenPrefabKit.Cream);
            builder.TextNode("Detail", "Reward State", 30f, 106f, 660f, 30f, string.Empty, 22, ScreenPrefabKit.Cream);

            for (var i = 0; i < 5; i++)
            {
                var slotName = "Reward " + i;
                var slot = builder.Node("Detail", slotName, 45f + i * 126f, 134f, 112f, 116f);
                SkinImage(builder, "Detail/" + slotName, "Icon Slot", 0f, 0f, 112f, 116f, "map-slot-reward-0" + (i + 1));
                var icon = builder.ImageNode("Detail/" + slotName, "Icon", 28f, 10f, 56f, 58f, Color.white);
                icon.name = "Icon";
                builder.TextNode("Detail/" + slotName, "Value", 4f, 74f, 104f, 40f, string.Empty, 19, Ink, TextAnchor.MiddleCenter);
                slot.gameObject.SetActive(false);
            }

            var challenge = SkinImage(builder, "Detail", "Challenge", 138f, 272f, 444f, 86f, "map-btn-challenge", true);
            if (challenge != null) challenge.type = Image.Type.Sliced;
            challenge.gameObject.AddComponent<Button>().targetGraphic = challenge;
            builder.TextNode("Detail/Challenge", "Label", 0f, 0f, 444f, 86f, "挑战", 32, ChallengeInk, TextAnchor.MiddleCenter);

            var growth = builder.Node("Detail", "Growth", 42f, 290f, 174f, 64f);
            var growthImage = growth.gameObject.AddComponent<Image>();
            growthImage.color = new Color(0.06f, 0.14f, 0.17f, 0.0f);
            growthImage.raycastTarget = true;
            growth.gameObject.AddComponent<Button>().targetGraphic = growthImage;
            builder.TextNode("Detail/Growth", "Label", 0f, 0f, 174f, 64f, "修行养成 ›", 26, ScreenPrefabKit.Cream, TextAnchor.MiddleCenter);

            // 提示浮在详情面板顶边上方，由 View 依据滚动位置显示 / 隐藏。
            // P1-2 配套：提示区亮度随章翻转（ch08 头部暗、底部亮沙地），用米白字+深描边通吃深浅底图。
            var hint = builder.Node("", "Scroll Hint", 0f, 0f, 230f, 34f);
            var hintLabel = builder.TextNode("Scroll Hint", "Label", 0f, 0f, 230f, 34f, "滑动探索  ▾", 24,
                new Color(0.95f, 0.92f, 0.83f), TextAnchor.MiddleCenter);
            var hintOutline = hintLabel.gameObject.AddComponent<Outline>();
            hintOutline.effectColor = new Color(0.18f, 0.12f, 0.04f, 0.85f);
            hintOutline.effectDistance = new Vector2(1.2f, -1.2f);
            hint.anchorMin = new Vector2(0f, 0f);
            hint.anchorMax = new Vector2(0f, 0f);
            hint.pivot = new Vector2(0f, 0f);
            hint.anchoredPosition = new Vector2(245f, DetailHeight + 34f);
        }

        static void Bind(string prefabPath)
        {
            var contents = PrefabUtility.LoadPrefabContents(prefabPath);
            if (contents == null) return;
            try
            {
                var view = contents.GetComponent<ChapterMapView>();
                if (view == null) view = contents.AddComponent<ChapterMapView>();

                var so = new SerializedObject(view);
                Set(so, "chapterBackgroundImage", Find(contents, "Background")?.GetComponent<Image>());
                Set(so, "nodeClearedSprite", AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + "map-node-cleared.png"));
                Set(so, "nodeCurrentSprite", AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + "map-node-current.png"));
                // P2-1（lockplate-20261126）：锁定态整牌三变体（普通/精英/首领），异形切片原比例。
                Set(so, "nodeLockedNormalSprite", AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + "chapter-node-lock-normal.png"));
                Set(so, "nodeLockedEliteSprite", AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + "chapter-node-lock-elite.png"));
                Set(so, "nodeLockedBossSprite", AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + "chapter-node-lock-boss.png"));
                Set(so, "backButton", Find(contents, "Header/Back")?.GetComponent<Button>());
                Set(so, "chapterNameText", FindText(contents, "Header/Name"));
                Set(so, "chapterStoryText", FindText(contents, "Header/Story"));
                Set(so, "chapterProgressText", FindText(contents, "Header/Progress"));
                Set(so, "progressFill", Find(contents, "Header/Progress Fill"));
                Set(so, "claimButton", Find(contents, "Header/Chest")?.GetComponent<Button>());
                Set(so, "chestStateText", FindText(contents, "Header/Chest/State"));
                Set(so, "scroll", Find(contents, "Chapter Map Viewport")?.GetComponent<ScrollRect>());
                Set(so, "content", Find(contents, "Chapter Map Viewport/Chapter Map Content"));
                Set(so, "detailRoot", Find(contents, "Detail"));
                Set(so, "detailTitleText", FindText(contents, "Detail/Title"));
                Set(so, "detailEnemyText", FindText(contents, "Detail/Enemy"));
                Set(so, "detailRewardStateText", FindText(contents, "Detail/Reward State"));
                Set(so, "challengeButton", Find(contents, "Detail/Challenge")?.GetComponent<Button>());
                Set(so, "challengeText", FindText(contents, "Detail/Challenge/Label"));
                Set(so, "growthButton", Find(contents, "Detail/Growth")?.GetComponent<Button>());
                Set(so, "hintRoot", Find(contents, "Scroll Hint")?.gameObject);

                var milestones = new List<Text>();
                for (var i = 0; i < 4; i++) milestones.Add(FindText(contents, "Header/Milestone " + i + " Label"));
                SetArray(so, "milestoneLabels", milestones);

                // 换皮后无地形段，保留字段契约绑空数组；SetTerrainTint 变为空操作。
                SetArray(so, "terrainImages", new List<Image>());

                var buttons = new List<Button>();
                var glows = new List<Image>();
                var outlines = new List<Outline>();
                var arts = new List<Image>();
                var labels = new List<Text>();
                var marks = new List<Text>();
                var currents = new List<GameObject>();
                var indexes = new List<Text>();
                for (var i = 1; i <= 20; i++)
                {
                    var path = "Chapter Map Viewport/Chapter Map Content/Stage " + i;
                    var node = Find(contents, path);
                    buttons.Add(node?.GetComponent<Button>());
                    glows.Add(ImageOf(contents, path + "/Glow"));
                    arts.Add(ImageOf(contents, path + "/Art"));
                    outlines.Add(Find(contents, path + "/Art")?.GetComponent<Outline>());
                    labels.Add(FindText(contents, path + "/Label"));
                    marks.Add(FindText(contents, path + "/Mark"));
                    currents.Add(Find(contents, path + "/Current")?.gameObject);
                    // Index 只在普通关节点存在（精英/首领无此节点），View 按解锁态显隐。
                    indexes.Add(FindText(contents, path + "/Index"));
                }

                SetArray(so, "nodeButtons", buttons);
                SetArray(so, "nodeGlows", glows);
                SetArray(so, "nodeOutlines", outlines);
                SetArray(so, "nodeArts", arts);
                SetArray(so, "nodeLabels", labels);
                SetArray(so, "nodeMarks", marks);
                SetArray(so, "nodeCurrentMarks", currents);
                SetArray(so, "nodeIndexTexts", indexes);

                var slots = new List<GameObject>();
                var slotLabels = new List<Text>();
                var slotIcons = new List<Image>();
                for (var i = 0; i < 5; i++)
                {
                    slots.Add(Find(contents, "Detail/Reward " + i)?.gameObject);
                    slotLabels.Add(FindText(contents, "Detail/Reward " + i + "/Value"));
                    slotIcons.Add(ImageOf(contents, "Detail/Reward " + i + "/Icon"));
                }

                SetArray(so, "detailSlots", slots);
                SetArray(so, "detailSlotLabels", slotLabels);
                SetArray(so, "detailSlotIcons", slotIcons);
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[ChapterMap] 已生成并绑定 " + prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        static Transform Find(GameObject root, string path)
        {
            return root.transform.Find(path);
        }

        static Text FindText(GameObject root, string path) => Find(root, path)?.GetComponent<Text>();

        static Image ImageOf(GameObject root, string path) => Find(root, path)?.GetComponent<Image>();

        static void Set(SerializedObject so, string field, Object value)
        {
            var property = so.FindProperty(field);
            if (property == null || value == null)
            {
                if (property == null) Debug.LogError("[ChapterMap] Bind 字段缺失：" + field);
                return;
            }
            property.objectReferenceValue = value;
        }

        static void SetArray<T>(SerializedObject so, string field, List<T> values) where T : Object
        {
            var property = so.FindProperty(field);
            if (property == null) return;
            property.arraySize = values.Count;
            for (var i = 0; i < values.Count; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
