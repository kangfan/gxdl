using System.Collections.Generic;
using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    /// <summary>
    /// 秘境详情 prefab 生成器（换皮批次 chapter-dungeon-20261126 + map-20261126）。
    /// 十层难度节点用高铭牌三态切片，坐标与宿主 difficultyPlatforms、
    /// DungeonDetailView.TierPoints 三方同源（左右蛇形排布）。
    /// 已通/当前/锁定铭牌、速通钮、收益页签与底部详情由 DungeonDetailView.Apply 按存档填入。
    /// </summary>
    [InitializeOnLoad]
    public static class DungeonDetailPrefabSource
    {
        public const string PrefabPath = "Assets/Resources/" + UiScreens.DungeonDetail + ".prefab";
        const string SkinPath = "Assets/Resources/Game/Guxu/Expansion/UI/";

        const float HeaderHeight = 180f;
        const float DetailHeight = 425f;
        const float PlaqueWidth = 150f;
        const float PlaqueHeight = 250f;

        static readonly Color Ink = new Color(0.12f, 0.25f, 0.28f);
        static readonly Color NumberInk = new Color(0.18f, 0.25f, 0.3f);
        static readonly Color ChallengeInk = new Color(0.42f, 0.26f, 0.03f);
        // P1-3：页头实时文字用的深墨（浅色花枝/天光底上可读），比面板墨色略暖。
        static readonly Color HeaderInk = new Color(0.25f, 0.17f, 0.07f);

        static DungeonDetailPrefabSource()
        {
            ScreenPrefabKit.Register("DungeonDetail", Build);
        }

        [MenuItem("Gxdl/UI/生成/秘境详情", priority = 304)]
        public static void Generate()
        {
            var path = Build();
            if (path != null) EditorUtility.DisplayDialog("生成完成", "已生成\n" + path, "确定");
        }

        static Sprite Skin(string key)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + key + ".png");
            if (sprite == null) Debug.LogError("[DungeonDetail] 缺少换皮切片：" + SkinPath + key + ".png");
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
            using (var builder = new UiPrefabBuilder("DungeonDetailView",
                new Vector2(UiRootLayout.DesignWidth, UiRootLayout.DesignHeight)))
            {
                var root = builder.Root;
                AnchorUtility.Apply(root, AnchorPreset.Stretch, Vector2.zero, Vector2.zero);
                ScreenPrefabKit.AddRootComponents(root);

                // 功能页整页底图，与商城/图鉴同规格（ui-bg-fullscreen）。
                var background = builder.AnchoredNode("", "Background", AnchorPreset.Stretch, Vector2.zero)
                    .gameObject.AddComponent<Image>();
                background.sprite = Skin("ui-bg-fullscreen");
                background.color = background.sprite != null ? Color.white : new Color(0.035f, 0.13f, 0.18f);
                background.raycastTarget = false;
                background.gameObject.AddComponent<UiViewportBackground>();

                BuildPath(builder);
                BuildHeader(builder);
                BuildDetail(builder);

                var path = builder.Save(PrefabPath);
                AssetDatabase.SaveAssets();
                if (path != null) Bind(path);
                return path;
            }
        }

        static void BuildPath(UiPrefabBuilder builder)
        {
            // 视口夹在头部 180 与底部详情 425 之间，内容高度与宿主 DungeonPathHeight 一致。
            var viewport = builder.AnchoredNode("", "Difficulty Path Viewport", AnchorPreset.Stretch,
                new Vector2(0f, -HeaderHeight - DetailHeight), new Vector2(0f, HeaderHeight));
            viewport.offsetMin = new Vector2(0f, DetailHeight);
            viewport.offsetMax = new Vector2(0f, -HeaderHeight);

            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            var contentHeight = DungeonDetailView.ContentHeight;
            var content = builder.Node("Difficulty Path Viewport", "Difficulty Path Content", 0f, 0f, 720f, contentHeight);
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 75f;
            scroll.decelerationRate = 0.06f;

            // 未开层遮罩：高度在运行时按最后一个可达层设置（自内容顶向下盖）。
            var shade = builder.Node("Difficulty Path Viewport/Difficulty Path Content", "Locked Shade", 0f, 0f, 720f, contentHeight);
            shade.gameObject.AddComponent<Image>().color = new Color(0.015f, 0.045f, 0.065f, 0.52f);
            shade.gameObject.SetActive(false);

            // P2-2：锁定罩下沿的渐变淡出带（消除横贯全页的硬切线）。
            // 渐变贴图由 DungeonDetailView.Apply 运行时生成挂上（Sprite.Create 不入 prefab），
            // 节点默认隐藏、无 sprite，不参与序列化引用。
            var shadeFade = builder.Node("Difficulty Path Viewport/Difficulty Path Content", "Locked Shade Fade", 0f, 0f, 720f, 130f);
            var fadeImage = shadeFade.gameObject.AddComponent<Image>();
            fadeImage.color = new Color(0.015f, 0.045f, 0.065f, 0.52f);
            fadeImage.enabled = false;
            shadeFade.gameObject.SetActive(false);

            for (var i = 0; i < 10; i++) BuildNode(builder, i + 1);
        }

        static void BuildNode(UiPrefabBuilder builder, int tier)
        {
            var point = DungeonDetailView.TierPoints[tier - 1];
            var parent = "Difficulty Path Viewport/Difficulty Path Content";
            var name = "Node " + tier;
            var left = point.x - PlaqueWidth * 0.5f;
            var top = point.y - PlaqueHeight * 0.5f;

            var button = builder.Node(parent, name, left, top, PlaqueWidth + 20f, PlaqueHeight + 20f);
            var buttonImage = button.gameObject.AddComponent<Image>();
            buttonImage.color = new Color(0f, 0f, 0f, 0.001f);
            buttonImage.raycastTarget = true;
            var selectable = button.gameObject.AddComponent<Button>();
            selectable.targetGraphic = buttonImage;
            selectable.transition = Selectable.Transition.None;

            // 铭牌三态由运行时切换（dungeon-node-cleared/current/locked），默认挂当前态占位。
            var plate = builder.ImageNode(parent + "/" + name, "Plate", 10f, 10f, PlaqueWidth, PlaqueHeight, Color.white);
            plate.name = "Plate";
            plate.sprite = Skin("dungeon-node-current");
            plate.enabled = plate.sprite != null;

            // 选中态：金椭圆光晕垫在铭牌底部（沿用 mockup 的平台光晕语言），运行时按选中切换。
            var ring = builder.Node(parent + "/" + name, "Selection", -20f, PlaqueHeight - 30f, PlaqueWidth + 40f, 90f);
            var ringImage = ring.gameObject.AddComponent<Image>();
            ringImage.sprite = Skin("map-deco-halo");
            ringImage.raycastTarget = false;
            ringImage.enabled = ringImage.sprite != null;
            ring.gameObject.SetActive(false);

            // 圆形铭心放层数，下部横牌放状态文字，坐标按 382x634 铭牌比例折算。
            builder.TextNode(parent + "/" + name, "Number", 15f, 72f, PlaqueWidth - 30f, 46f,
                tier.ToString(), 38, NumberInk, TextAnchor.MiddleCenter);

            builder.TextNode(parent + "/" + name, "State", 15f, 168f, PlaqueWidth - 30f, 34f,
                string.Empty, 22, Ink, TextAnchor.MiddleCenter);
        }

        static void BuildHeader(UiPrefabBuilder builder)
        {
            var header = builder.Node("", "Header", 0f, 0f, 720f, HeaderHeight);
            header.gameObject.AddComponent<Image>().color = Color.clear;

            var back = SkinImage(builder, "Header", "Back", 16f, 22f, 177f, 52f, "map-btn-back", true);
            if (back != null) back.type = Image.Type.Sliced;
            back.gameObject.AddComponent<Button>().targetGraphic = back;
            builder.TextNode("Header/Back", "Label", 0f, 0f, 177f, 52f, "返回", 24, ScreenPrefabKit.Cream, TextAnchor.MiddleCenter);

            var plate = SkinImage(builder, "Header", "Name Plate", 140f, 10f, 440f, 84f, "map-title-plate");
            if (plate != null) plate.type = Image.Type.Sliced;
            builder.TextNode("Header", "Name", 150f, 19f, 420f, 64f, string.Empty, 40, ScreenPrefabKit.Gold, TextAnchor.MiddleCenter);

            // 页头 Portal 槽：portal v2 原生高 340-367 远超页头 180 且不得缩放（批次裁定），
            // 本批不挂页头 Portal，节点移除；秘境主题由详情区与总览四门表达。
            // P1-3 返工：页头"今日剩余次数/已通关难度"落在整页底图浅色花枝/天光上，改深墨字保证可读。
            builder.TextNode("Header", "Attempts", 45f, 100f, 630f, 34f, string.Empty, 24, HeaderInk);
            builder.TextNode("Header", "Hint", 25f, 140f, 420f, 30f, "已通关难度可速通", 21, HeaderInk);

            // 收益记录页签：tab-record 切片底板，文字实时。
            var history = SkinImage(builder, "Header", "History", 477f, 124f, 240f, 52f, "dungeon-tab-record", true);
            if (history != null) history.type = Image.Type.Sliced;
            history.gameObject.AddComponent<Button>().targetGraphic = history;
            builder.TextNode("Header/History", "Label", 0f, 0f, 240f, 52f, "收益记录", 22, ScreenPrefabKit.Cream, TextAnchor.MiddleCenter);
        }

        static void BuildDetail(UiPrefabBuilder builder)
        {
            var detail = builder.AnchoredNode("", "Detail", AnchorPreset.StretchBottom,
                new Vector2(0f, DetailHeight), Vector2.zero);
            detail.sizeDelta = new Vector2(0f, DetailHeight);
            detail.gameObject.AddComponent<Image>().color = Color.clear;

            var plate = SkinImage(builder, "Detail", "Plate", 11f, 5f, 698f, 415f, "map-panel-detail");
            if (plate != null) plate.type = Image.Type.Sliced;

            builder.TextNode("Detail", "Title", 185f, 20f, 360f, 44f, string.Empty, 28, ScreenPrefabKit.Gold, TextAnchor.MiddleCenter);
            builder.TextNode("Detail", "Reward State", 60f, 78f, 630f, 36f, string.Empty, 25, ScreenPrefabKit.Cream);

            for (var i = 0; i < 4; i++)
            {
                var slotName = "Reward " + i;
                var slot = builder.Node("Detail", slotName, 58f + i * 160f, 118f, 124f, 129f);
                SkinImage(builder, "Detail/" + slotName, "Icon Slot", 0f, 0f, 124f, 129f, "map-slot-reward-0" + (i + 1));
                var icon = builder.ImageNode("Detail/" + slotName, "Icon", 32f, 12f, 60f, 62f, Color.white);
                icon.name = "Icon";
                builder.TextNode("Detail/" + slotName, "Value", 4f, 80f, 116f, 44f, string.Empty, 19, Ink, TextAnchor.MiddleCenter);
                slot.gameObject.SetActive(false);
            }

            builder.TextNode("Detail", "Condition", 55f, 256f, 640f, 52f, string.Empty, 22, ScreenPrefabKit.Cream);

            var challenge = SkinImage(builder, "Detail", "Challenge", 68f, 306f, 345f, 86f, "map-btn-challenge", true);
            if (challenge != null) challenge.type = Image.Type.Sliced;
            challenge.gameObject.AddComponent<Button>().targetGraphic = challenge;
            builder.TextNode("Detail/Challenge", "Label", 0f, 0f, 345f, 86f, "挑战", 32, ChallengeInk, TextAnchor.MiddleCenter);

            // 速通钮：批次速通切片（棕底云纹，九宫格 60/40）。
            var sweep = SkinImage(builder, "Detail", "Sweep", 443f, 306f, 245f, 86f, "dungeon-btn-speed", true);
            if (sweep != null) sweep.type = Image.Type.Sliced;
            sweep.gameObject.AddComponent<Button>().targetGraphic = sweep;
            builder.TextNode("Detail/Sweep", "Label", 0f, 0f, 245f, 86f, "速通", 30, ScreenPrefabKit.Cream, TextAnchor.MiddleCenter);
        }

        static void Bind(string prefabPath)
        {
            var contents = PrefabUtility.LoadPrefabContents(prefabPath);
            if (contents == null) return;
            try
            {
                var view = contents.GetComponent<DungeonDetailView>();
                if (view == null) view = contents.AddComponent<DungeonDetailView>();

                var so = new SerializedObject(view);
                Set(so, "tierClearedSprite", AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + "dungeon-node-cleared.png"));
                Set(so, "tierCurrentSprite", AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + "dungeon-node-current.png"));
                Set(so, "tierLockedSprite", AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + "dungeon-node-locked.png"));
                Set(so, "backButton", Find(contents, "Header/Back")?.GetComponent<Button>());
                Set(so, "nameText", Find(contents, "Header/Name")?.GetComponent<Text>());
                Set(so, "attemptsText", Find(contents, "Header/Attempts")?.GetComponent<Text>());
                Set(so, "historyButton", Find(contents, "Header/History")?.GetComponent<Button>());
                Set(so, "scroll", Find(contents, "Difficulty Path Viewport")?.GetComponent<ScrollRect>());
                Set(so, "content", Find(contents, "Difficulty Path Viewport/Difficulty Path Content"));
                Set(so, "lockedShade", Find(contents, "Difficulty Path Viewport/Difficulty Path Content/Locked Shade")?.GetComponent<Image>());
                Set(so, "lockedShadeFade", Find(contents, "Difficulty Path Viewport/Difficulty Path Content/Locked Shade Fade")?.GetComponent<Image>());
                Set(so, "detailTitleText", Find(contents, "Detail/Title")?.GetComponent<Text>());
                Set(so, "detailRewardStateText", Find(contents, "Detail/Reward State")?.GetComponent<Text>());
                Set(so, "conditionText", Find(contents, "Detail/Condition")?.GetComponent<Text>());
                Set(so, "challengeButton", Find(contents, "Detail/Challenge")?.GetComponent<Button>());
                Set(so, "challengeText", FindText(contents, "Detail/Challenge/Label")?.GetComponent<Text>());
                Set(so, "sweepButton", Find(contents, "Detail/Sweep")?.GetComponent<Button>());

                var buttons = new List<Button>();
                var plates = new List<Image>();
                var selections = new List<GameObject>();
                var numbers = new List<Text>();
                var states = new List<Text>();
                for (var tier = 1; tier <= 10; tier++)
                {
                    var path = "Difficulty Path Viewport/Difficulty Path Content/Node " + tier;
                    buttons.Add(Find(contents, path)?.GetComponent<Button>());
                    plates.Add(Find(contents, path + "/Plate")?.GetComponent<Image>());
                    selections.Add(Find(contents, path + "/Selection")?.gameObject);
                    numbers.Add(Find(contents, path + "/Number")?.GetComponent<Text>());
                    states.Add(Find(contents, path + "/State")?.GetComponent<Text>());
                }

                SetArray(so, "tierButtons", buttons);
                SetArray(so, "tierPlates", plates);
                SetArray(so, "tierSelections", selections);
                SetArray(so, "tierNumbers", numbers);
                SetArray(so, "tierStates", states);

                var slots = new List<GameObject>();
                var slotLabels = new List<Text>();
                var slotIcons = new List<Image>();
                for (var i = 0; i < 4; i++)
                {
                    slots.Add(Find(contents, "Detail/Reward " + i)?.gameObject);
                    slotLabels.Add(Find(contents, "Detail/Reward " + i + "/Value")?.GetComponent<Text>());
                    slotIcons.Add(Find(contents, "Detail/Reward " + i + "/Icon")?.GetComponent<Image>());
                }

                SetArray(so, "detailSlots", slots);
                SetArray(so, "detailSlotLabels", slotLabels);
                SetArray(so, "detailSlotIcons", slotIcons);
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[DungeonDetail] 已生成并绑定 " + prefabPath);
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
                if (property == null) Debug.LogError("[DungeonDetail] Bind 字段缺失：" + field);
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
