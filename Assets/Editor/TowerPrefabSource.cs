using System.Collections.Generic;
using Gxdl.Core;
using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    /// <summary>
    /// 通天古塔 prefab 生成器（换皮批次 tower-rank-20261126）。
    /// 楼层行 = 塔身立绘 + 三态铭牌切片（已通/当前/锁定，运行时按存档 towerFloor 切换）；
    /// 右侧层跳转列表用 panel-side-list 竖面板，下部详情用 panel-detail-wide 横宽面板，
    /// 页头题牌/返回钮/奖励记录页签复用 map 批切片。塔身立绘 tower-tier 由宿主运行时 ApplyFloorSkin 挂上。
    /// 节点名与 Bind 路径是契约，重构外观不改节点名。
    /// </summary>
    [InitializeOnLoad]
    public static class TowerPrefabSource
    {
        public const string PrefabPath = "Assets/Resources/" + UiScreens.Tower + ".prefab";
        const string Root = "Tower Climb Content";
        const string ContentPath = "Tower Climb Viewport/" + Root;
        const string SkinFolder = "Assets/Resources/Game/Guxu/Expansion/UI/";
        const int FloorCount = 10;

        static readonly Color ChallengeInk = new Color(0.42f, 0.26f, 0.03f);

        static TowerPrefabSource()
        {
            ScreenPrefabKit.Register("Tower", Build);
        }

        [MenuItem("Gxdl/UI/生成/通天古塔", priority = 302)]
        public static void Generate()
        {
            var path = Build();
            if (path != null) EditorUtility.DisplayDialog("生成完成", "已生成\n" + path, "确定");
        }

        /// <summary>换皮切片必须经 TextureImporter 以 Sprite 导入后取引用，才能序列化进 prefab。</summary>
        static Sprite Skin(string key)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SkinFolder + key + ".png");
            if (sprite == null) Debug.LogError("[Tower] 缺少换皮切片：" + SkinFolder + key + ".png");
            return sprite;
        }

        static Image SkinImage(UiPrefabBuilder builder, string parent, string name,
            float x, float y, float width, float height, string key, bool raycast = false)
        {
            var image = builder.Node(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
            image.sprite = Skin(key);
            image.type = Image.Type.Sliced;
            image.enabled = image.sprite != null;
            image.raycastTarget = raycast;
            return image;
        }

        public static string Build()
        {
            using (var builder = new UiPrefabBuilder("TowerView",
                new Vector2(UiRootLayout.DesignWidth, UiRootLayout.DesignHeight)))
            {
                var root = builder.Root;
                AnchorUtility.Apply(root, AnchorPreset.Stretch, Vector2.zero, Vector2.zero);
                ScreenPrefabKit.AddRootComponents(root);

                // 功能页整页底图，与商城/图鉴/秘境详情同规格；缺失时保留纯色底。
                var background = builder.AnchoredNode("", "Background", AnchorPreset.Stretch, Vector2.zero)
                    .gameObject.AddComponent<Image>();
                background.sprite = Skin("ui-bg-fullscreen");
                background.color = background.sprite != null ? Color.white : new Color(0.035f, 0.13f, 0.18f);
                background.raycastTarget = false;
                background.gameObject.AddComponent<UiViewportBackground>();

                // 先建列表/索引/详情，页头最后建置顶：修复旧版塔图上沿遮断题字。
                BuildClimb(builder);
                BuildIndex(builder);
                BuildDetail(builder);
                BuildHeader(builder);

                var path = builder.Save(PrefabPath);
                AssetDatabase.SaveAssets();
                if (path != null) Bind(path);
                return path;
            }
        }

        static void BuildHeader(UiPrefabBuilder builder)
        {
            var bar = builder.Node("", "Header", 0f, 0f, 720f, 180f);
            bar.gameObject.AddComponent<Image>().color = Color.clear;
            var path = "Header";

            var back = SkinImage(builder, path, "Back", 14f, 24f, 175f, 52f, "map-btn-back", true);
            back.gameObject.AddComponent<Button>().targetGraphic = back;
            builder.TextNode(path + "/Back", "Label", 0f, 0f, 175f, 52f, "返回", 24, ScreenPrefabKit.Cream,
                TextAnchor.MiddleCenter);

            SkinImage(builder, path, "Name Plate", 140f, 10f, 440f, 84f, "map-title-plate");
            builder.TextNode(path, "Title", 150f, 19f, 420f, 64f, "通天古塔", 40, ScreenPrefabKit.Gold,
                TextAnchor.MiddleCenter);
            // 页头文字直接落在整页底图的亮部（云天），加深色描边保证可读。
            AddOutline(builder.TextNode(path, "Progress", 45f, 96f, 630f, 36f, string.Empty, 26, ScreenPrefabKit.Cream));
            AddOutline(builder.TextNode(path, "Status", 45f, 134f, 420f, 34f, string.Empty, 24, ScreenPrefabKit.Gold));

            // 奖励记录页签：复用秘境收益页签切片（tab-record），文字实时。
            var history = SkinImage(builder, path, "Reward History", 465f, 118f, 240f, 52f, "dungeon-tab-record", true);
            history.gameObject.AddComponent<Button>().targetGraphic = history;
            builder.TextNode(path + "/Reward History", "Label", 0f, 0f, 240f, 52f, "奖励记录", 22,
                ScreenPrefabKit.Cream, TextAnchor.MiddleCenter);
        }

        static void BuildClimb(UiPrefabBuilder builder)
        {
            // 视口高度跟随屏幕，旧实现在 Fit 里按实际高度重算，这里交给锚点拉伸。
            var viewport = builder.AnchoredNode("", "Tower Climb Viewport", AnchorPreset.StretchLeft,
                new Vector2(575f, 220f), new Vector2(0f, 180f));
            viewport.pivot = new Vector2(0f, 1f);
            // 顶部必须夹在页头 180 之下：旧版滚动内容顶到题字后面（题字遮断根因）。
            // offsetMax.x 须保持右边界 575，只把 y 改为负值做顶部内缩。
            viewport.offsetMin = new Vector2(0f, 465f);
            viewport.offsetMax = new Vector2(575f, -180f);
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = builder.Node("Tower Climb Viewport", Root, 0f, 0f, 575f, 1950f);
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 90f;
            scroll.decelerationRate = 0.06f;

            BuildFloors(builder);
        }

        static void BuildFloors(UiPrefabBuilder builder)
        {
            for (var i = 0; i < FloorCount; i++)
            {
                // 旧代码 index 从下往上递增，列表自上而下是 10 层到 1 层。
                var y = 38f + (FloorCount - 1 - i) * 190f;
                var path = ContentPath + "/Floor " + (i + 1);
                var card = builder.Node(ContentPath, "Floor " + (i + 1), 18f, y, 540f, 190f);
                var hit = card.gameObject.AddComponent<Image>();
                hit.color = new Color(0f, 0f, 0f, 0.001f);
                hit.raycastTarget = true;
                var button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = hit;
                button.transition = Selectable.Transition.None;

                // 塔身立绘由宿主运行时 ApplyFloorSkin 挂 tower-tier，prefab 里不落 Sprite.Create 引用。
                var art = builder.ImageNode(path, "Art", 0f, 0f, 540f, 210.9f, Color.white);
                art.sprite = null;
                art.preserveAspect = true;

                // 选中光晕垫在铭牌下方（先建即在下层）；Sprite 类型导入保证引用可序列化。
                var glow = builder.ImageNode(path, "Selection Glow", 130f, 56f, 280f, 96f, Color.white);
                glow.sprite = Skin("state-selected");
                glow.enabled = glow.sprite != null;
                glow.gameObject.SetActive(false);

                // 三态铭牌：异形切片原比例显示约 240×84，prefab 默认挂当前态，运行时按存档切换。
                var plate = builder.ImageNode(path, "Plate", 150f, 62f, 240f, 84f, Color.white);
                plate.sprite = Skin("tower-floor-current");
                plate.preserveAspect = true;
                plate.enabled = plate.sprite != null;

                builder.TextNode(path, "Label", 150f, 76f, 240f, 40f, string.Empty, 26, ScreenPrefabKit.Cream,
                    TextAnchor.MiddleCenter);
                var boss = builder.ImageNode(path, "Boss", 408f, 40f, 88f, 93f, Color.white);
                boss.sprite = Skin("chapter-node-boss");
                boss.enabled = boss.sprite != null;
                boss.gameObject.SetActive(false);

                // 已通/锁定小图标由铭牌三态承担（青玉/锁链已在图内），保留节点契约但不再渲染，
                // 避免 Sprite.Create 失效引用渲染白块。
                var cleared = builder.ImageNode(path, "Cleared", 108f, 76f, 35f, 44f, Color.white);
                cleared.enabled = false;
                cleared.gameObject.SetActive(false);

                var locked = builder.ImageNode(path, "Lock", 108f, 76f, 35f, 44f, Color.white);
                locked.enabled = false;
                locked.gameObject.SetActive(false);

                var target = builder.TextNode(path, "Target", 150f, 148f, 240f, 32f, "当前目标", 22, ScreenPrefabKit.Gold,
                    TextAnchor.MiddleCenter);
                target.gameObject.SetActive(false);
            }
        }

        static void BuildIndex(UiPrefabBuilder builder)
        {
            // 层跳转列表竖面板：panel-side-list（九宫格 L40/R40/T60/B60），替换旧深灰裸块。
            // 底部抬到详情区（425）之上，避免与详情横幅重叠。
            var panel = builder.AnchoredNode("", "Tower Segment Index", AnchorPreset.BottomRight,
                new Vector2(190f, 560f), new Vector2(14f, 440f));
            var surface = panel.gameObject.AddComponent<Image>();
            surface.sprite = Skin("tower-panel-side-list");
            surface.type = Image.Type.Sliced;
            surface.raycastTarget = false;
            if (surface.sprite == null) surface.color = new Color(0.055f, 0.12f, 0.16f, 0.96f);
            var path = "Tower Segment Index";

            for (var i = 0; i < FloorCount; i++)
            {
                // P2-4：列表整体下移 12px，顶部"90层 Boss"不再压面板顶饰；行高 35→34。
                var marker = builder.Node(path, "Marker " + i, 30f, 26f + (9 - i) * 34f, 130f, 33f);
                var image = marker.gameObject.AddComponent<Image>();
                image.color = new Color(0f, 0f, 0f, 0.001f);
                image.raycastTarget = true;
                marker.gameObject.AddComponent<Button>().targetGraphic = image;
                // P2-4：小字加深色描边，深绿面板上"90层 Boss"等顶部小字可读（颜色由 View 按当前目标提亮）。
                var label = builder.TextNode(path + "/Marker " + i, "Label", 0f, 0f, 130f, 33f, string.Empty, 22,
                    ScreenPrefabKit.Cream, TextAnchor.MiddleCenter);
                AddOutline(label);
            }

            builder.TextNode(path, "Hint", 30f, 394f, 130f, 30f, "滑动攀登", 22, ScreenPrefabKit.Cream, TextAnchor.MiddleCenter);
            builder.TextNode(path, "Segment", 30f, 432f, 130f, 32f, string.Empty, 24, ScreenPrefabKit.Gold, TextAnchor.MiddleCenter);
            // P2-4：翻段钮改用 map-btn-secondary 成型九宫格切片（与详情"调整养成"同语言），
            // 替换原 SealButton 裸色块；显示尺寸 134×38（章节地图首领牌下横条同切片 39 高已验证）。
            var previous = SkinImage(builder, path, "Previous", 28f, 470f, 134f, 38f, "map-btn-secondary", true);
            previous.gameObject.AddComponent<Button>().targetGraphic = previous;
            builder.TextNode(path + "/Previous", "Label", 0f, 0f, 134f, 38f, string.Empty, 21,
                ScreenPrefabKit.Cream, TextAnchor.MiddleCenter);
            var next = SkinImage(builder, path, "Next", 28f, 513f, 134f, 38f, "map-btn-secondary", true);
            next.gameObject.AddComponent<Button>().targetGraphic = next;
            builder.TextNode(path + "/Next", "Label", 0f, 0f, 134f, 38f, string.Empty, 21,
                ScreenPrefabKit.Cream, TextAnchor.MiddleCenter);
        }

        static void BuildDetail(UiPrefabBuilder builder)
        {
            var panel = builder.AnchoredNode("", "Tower Selection Detail", AnchorPreset.StretchBottom,
                new Vector2(750f, 425f), Vector2.zero);
            panel.pivot = new Vector2(0.5f, 0f);
            // 横向拉伸锚下 sizeDelta.x 必须清零，否则面板被撑成 750+父宽 并按 pivot 左移（同批次 A 秘境 Detail）。
            panel.sizeDelta = new Vector2(0f, 425f);
            panel.gameObject.AddComponent<Image>().color = Color.clear;
            var path = "Tower Selection Detail";

            // 奖励详情：横宽卷轴原比例 6.45:1，单块撑满 425 高会把侧饰垂直拉长（实拍踩坑），
            // 改为上下两块近原比例横幅分区承载（信息区 + 条件与操作区）。
            var paperTop = SkinImage(builder, path, "Plate Top", 11f, 10f, 698f, 185f, "tower-panel-detail-wide");
            paperTop.raycastTarget = true;
            var paperBottom = SkinImage(builder, path, "Plate Bottom", 11f, 212f, 698f, 195f, "tower-panel-detail-wide");
            paperBottom.raycastTarget = true;

            builder.TextNode(path, "Title", 162f, 10f, 396f, 44f, string.Empty, 28, UiFactory.Ink, TextAnchor.MiddleCenter);

            var portrait = builder.ImageNode(path, "Enemy Portrait", 15f, 46f, 138f, 142f, Color.white);
            portrait.sprite = Load("Game/Guxu/Final/guardian");
            portrait.preserveAspect = true;

            builder.TextNode(path, "Enemy Name", 167f, 58f, 510f, 40f, string.Empty, 28, UiFactory.Ink);
            // P2-5：90 层奖励两行文本原贴上横幅下饰带；改顶对齐 + 行距 0.95 + 上移 6px，
            // 底部留出与饰带的明显间隙（顶部与"敌人名"保持 2px 矩形间距、字形不触）。
            var reward = builder.TextNode(path, "Reward", 167f, 100f, 520f, 76f, string.Empty, 23, UiFactory.Ink);
            reward.alignment = TextAnchor.UpperLeft;
            reward.lineSpacing = 0.95f;
            builder.TextNode(path, "Condition", 40f, 226f, 640f, 40f, string.Empty, 23, UiFactory.Ink, TextAnchor.MiddleCenter);

            // 调整养成=青色副按钮，挑战=金色主按钮，均复用 map 批切片，文字实时。
            var growth = SkinImage(builder, path, "Growth", 40f, 286f, 240f, 76f, "map-btn-secondary", true);
            growth.gameObject.AddComponent<Button>().targetGraphic = growth;
            builder.TextNode(path + "/Growth", "Label", 0f, 0f, 240f, 76f, "调整养成", 26, ScreenPrefabKit.Cream,
                TextAnchor.MiddleCenter);

            // 挑战按钮文案由 View 按解锁状态填写，prefab 里留空避免误导。
            var challenge = SkinImage(builder, path, "Challenge", 312f, 286f, 368f, 76f, "map-btn-challenge", true);
            challenge.gameObject.AddComponent<Button>().targetGraphic = challenge;
            builder.TextNode(path + "/Challenge", "Label", 0f, 0f, 368f, 76f, string.Empty, 30, ChallengeInk,
                TextAnchor.MiddleCenter);
        }

        /// <summary>落在整页底图亮部的实时文字统一加深色描边。</summary>
        static void AddOutline(Text text)
        {
            if (text == null) return;
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.10f, 0.12f, 0.85f);
            outline.effectDistance = new Vector2(1.6f, -1.6f);
        }

        /// <summary>仅非换皮控件使用（旧版状态图标等）；Sprite.Create 引用不会序列化，运行时由宿主/View 负责。</summary>
        static Sprite Load(string key)
        {
            var path = key.StartsWith("Game/") ? key : "Game/Guxu/Expansion/UI/" + key;
            var texture = Resources.Load<Texture2D>(path);
            if (texture == null) return null;
            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
        }

        static void Bind(string prefabPath)
        {
            var contents = PrefabUtility.LoadPrefabContents(prefabPath);
            if (contents == null) return;
            try
            {
                var view = contents.GetComponent<TowerView>();
                if (view == null) view = contents.AddComponent<TowerView>();

                var so = new SerializedObject(view);
                Set(so, "floorClearedSprite", AssetDatabase.LoadAssetAtPath<Sprite>(SkinFolder + "tower-floor-cleared.png"));
                Set(so, "floorCurrentSprite", AssetDatabase.LoadAssetAtPath<Sprite>(SkinFolder + "tower-floor-current.png"));
                Set(so, "floorLockedSprite", AssetDatabase.LoadAssetAtPath<Sprite>(SkinFolder + "tower-floor-locked.png"));
                Set(so, "backButton", Component<Button>(contents, "Header/Back"));
                Set(so, "backLabel", FindText(contents, "Header/Back/Label"));
                Set(so, "titleText", FindText(contents, "Header/Title"));
                Set(so, "progressText", FindText(contents, "Header/Progress"));
                Set(so, "statusText", FindText(contents, "Header/Status"));
                Set(so, "hintText", FindText(contents, "Tower Segment Index/Hint"));
                Set(so, "rewardButton", Component<Button>(contents, "Header/Reward History"));
                Set(so, "segmentLabel", FindText(contents, "Tower Segment Index/Segment"));
                Set(so, "previousButton", Component<Button>(contents, "Tower Segment Index/Previous"));
                Set(so, "previousLabel", FindText(contents, "Tower Segment Index/Previous/Label"));
                Set(so, "nextButton", Component<Button>(contents, "Tower Segment Index/Next"));
                Set(so, "nextLabel", FindText(contents, "Tower Segment Index/Next/Label"));
                Set(so, "floorTitle", FindText(contents, "Tower Selection Detail/Title"));
                Set(so, "enemyPortrait", Component<Image>(contents, "Tower Selection Detail/Enemy Portrait"));
                Set(so, "enemyName", FindText(contents, "Tower Selection Detail/Enemy Name"));
                Set(so, "rewardText", FindText(contents, "Tower Selection Detail/Reward"));
                Set(so, "conditionText", FindText(contents, "Tower Selection Detail/Condition"));
                Set(so, "growthButton", Component<Button>(contents, "Tower Selection Detail/Growth"));
                Set(so, "challengeButton", Component<Button>(contents, "Tower Selection Detail/Challenge"));
                Set(so, "challengeLabel", FindText(contents, "Tower Selection Detail/Challenge/Label"));

                var viewport = Find(contents, "Tower Climb Viewport");
                if (viewport != null) Set(so, "scroll", viewport.GetComponent<ScrollRect>());

                var arts = new List<Image>();
                var plates = new List<Image>();
                var glows = new List<Image>();
                var labels = new List<Text>();
                var bosses = new List<Image>();
                var locks = new List<Image>();
                var cleareds = new List<Image>();
                var targets = new List<Text>();
                var markers = new List<Button>();
                var markerLabels = new List<Text>();
                for (var i = 0; i < FloorCount; i++)
                {
                    var floor = ContentPath + "/Floor " + (i + 1);
                    arts.Add(Component<Image>(contents, floor + "/Art"));
                    plates.Add(Component<Image>(contents, floor + "/Plate"));
                    glows.Add(Component<Image>(contents, floor + "/Selection Glow"));
                    labels.Add(Text(contents, floor + "/Label"));
                    bosses.Add(Component<Image>(contents, floor + "/Boss"));
                    locks.Add(Component<Image>(contents, floor + "/Lock"));
                    cleareds.Add(Component<Image>(contents, floor + "/Cleared"));
                    targets.Add(Text(contents, floor + "/Target"));

                    var marker = "Tower Segment Index/Marker " + i;
                    markers.Add(Component<Button>(contents, marker));
                    markerLabels.Add(Text(contents, marker + "/Label"));
                }

                SetArray(so, "floorArts", arts);
                SetArray(so, "floorPlates", plates);
                SetArray(so, "floorGlows", glows);
                SetArray(so, "floorLabels", labels);
                SetArray(so, "floorBosses", bosses);
                SetArray(so, "floorLocks", locks);
                SetArray(so, "floorCleareds", cleareds);
                SetArray(so, "floorTargets", targets);
                SetArray(so, "markerButtons", markers);
                SetArray(so, "markerLabels", markerLabels);
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[Tower] 已生成并绑定 " + prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        static Transform Find(GameObject root, string path) => root.transform.Find(path);

        static T Component<T>(GameObject root, string path) where T : Component
        {
            var node = Find(root, path);
            return node != null ? node.GetComponent<T>() : null;
        }

        static Text Text(GameObject root, string path) => Component<Text>(root, path);

        static Text FindText(GameObject root, string path) => Text(root, path);

        static void Set(SerializedObject so, string field, Object value)
        {
            var property = so.FindProperty(field);
            if (property == null || value == null) return;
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
