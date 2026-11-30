using System.Collections.Generic;
using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    [InitializeOnLoad]
    public static class ChapterMapPrefabSource
    {
        public const string PrefabPath = "Assets/Resources/" + UiScreens.ChapterMap + ".prefab";
        const string SkinPath = "Assets/Resources/Game/Guxu/Expansion/UI/";
        const string SkinFolder = "ChapterMapRedesign/";
        const string Viewport = "Chapter Map Viewport";
        const string MapPath = Viewport + "/Chapter Map Content";
        const float HeaderHeight = 228f;
        const float DetailHeight = 328f;
        const int RewardCount = 6;

        static readonly Color Cream = new Color(.98f, .95f, .84f);
        static readonly Color Gold = new Color(1f, .87f, .56f);
        static readonly Color DarkInk = new Color(.31f, .19f, .06f);
        static readonly string[] SkinKeys = {
            "chapter-title", "chapter-btn-jade", "chapter-btn-gold", "chapter-detail", "chapter-progress",
            "chapter-milestone", "chapter-chest", "chapter-node-cleared", "chapter-node-open",
            "chapter-node-locked", "chapter-badge-elite", "chapter-badge-boss", "chapter-current",
            "chapter-selection", "chapter-badge-check", "chapter-badge-lock", "chapter-reward"
        };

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

        static Sprite Skin(string key) => AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + SkinFolder + key + ".png");

        static Image Art(UiPrefabBuilder builder, string parent, string name,
            float x, float y, float width, float height, string key, bool fit = true)
        {
            var image = builder.ImageNode(parent, name, x, y, width, height, Color.white);
            image.sprite = Skin(key);
            image.preserveAspect = fit;
            return image;
        }

        static Text Label(UiPrefabBuilder builder, string parent, string name, string content,
            int size, Color color, bool wrap = false)
        {
            var label = builder.TextNode(parent, name, 0f, 0f, 0f, 0f, content, size, color, TextAnchor.MiddleCenter);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            return label;
        }

        static void Button(UiPrefabBuilder builder, string parent, string name, float x, float y,
            float width, float height, string skin, string text, int size, Color color)
        {
            var node = builder.Node(parent, name, x, y, width, height);
            node.gameObject.AddComponent<UiRaycast>();
            var art = Art(builder, parent + "/" + name, "Art", 0f, 0f, width, height, skin, false);
            if (art.sprite.border != Vector4.zero) art.type = Image.Type.Sliced;
            node.gameObject.AddComponent<Button>().targetGraphic = art;
            Label(builder, parent + "/" + name, "Label", text, size, color);
        }

        public static string Build()
        {
            foreach (var key in SkinKeys)
                if (Skin(key) == null) throw new System.InvalidOperationException("[ChapterMap] 缺少已导入切片 " + key);

            using (var builder = new UiPrefabBuilder("ChapterMapView",
                new Vector2(UiRootLayout.DesignWidth, UiRootLayout.DesignHeight)))
            {
                var root = builder.Root;
                AnchorUtility.Apply(root, AnchorPreset.Stretch, Vector2.zero, Vector2.zero);
                ScreenPrefabKit.AddRootComponents(root);

                var background = builder.AnchoredNode("", "Background", AnchorPreset.Stretch, Vector2.zero)
                    .gameObject.AddComponent<Image>();
                background.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + "chapter-bg-01.png");
                background.raycastTarget = false;
                background.gameObject.AddComponent<UiViewportBackground>();

                BuildMap(builder);
                BuildHeader(builder);
                BuildDetail(builder);

                var path = builder.Save(PrefabPath);
                if (path != null) Bind(path);
                return path;
            }
        }

        static void BuildMap(UiPrefabBuilder builder)
        {
            var viewport = builder.AnchoredNode("", Viewport, AnchorPreset.Stretch, Vector2.zero);
            viewport.offsetMin = new Vector2(0f, DetailHeight);
            viewport.offsetMax = new Vector2(0f, -HeaderHeight);
            viewport.gameObject.AddComponent<UiRaycast>();
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = builder.Node(Viewport, "Chapter Map Content", 0f, 0f, 720f, ChapterMapView.ContentHeight);
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 90f;
            scroll.decelerationRate = .06f;

            for (var i = 1; i < ChapterMapView.NodeCount; i++)
            {
                var from = ChapterMapView.PointOf(i - 1);
                var to = ChapterMapView.PointOf(i);
                var midpoint = (from + to) * .5f;
                var direction = to - from;
                var segment = builder.CenteredNode(MapPath, "Route " + i, midpoint.x, midpoint.y, direction.magnitude, 6f);
                segment.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(-direction.y, direction.x) * Mathf.Rad2Deg);
                var stroke = segment.gameObject.AddComponent<Image>();
                stroke.color = new Color(.94f, .76f, .40f, .63f);
                stroke.raycastTarget = false;
            }

            for (var i = 0; i < ChapterMapView.NodeCount; i++) BuildNode(builder, i);
        }

        static void BuildNode(UiPrefabBuilder builder, int index)
        {
            var point = ChapterMapView.PointOf(index);
            var name = "Stage " + (index + 1);
            var path = MapPath + "/" + name;
            var rect = builder.CenteredNode(MapPath, name, point.x, point.y, 178f, 104f);
            rect.gameObject.AddComponent<UiRaycast>();
            var button = rect.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;

            var selection = Art(builder, path, "Glow", -12f, -10f, 202f, 124f, "chapter-selection", false);
            selection.gameObject.SetActive(false);
            var face = Art(builder, path, "Art", 0f, 0f, 178f, 104f, "chapter-node-open", false);
            button.targetGraphic = face;
            Label(builder, path, "Label", string.Empty, 21, Cream, true);

            Art(builder, path, "Kind Badge", 137f, -14f, 38f, 38f, "chapter-badge-elite").enabled = false;
            Art(builder, path, "State Badge", 4f, -12f, 30f, 30f, "chapter-badge-check").enabled = false;

            var current = Art(builder, path, "Current", 46f, -22f, 86f, 30f, "chapter-current", false);
            Label(builder, path + "/Current", "Label", "当前", 17, DarkInk);
            current.gameObject.SetActive(false);
        }

        static void BuildHeader(UiPrefabBuilder builder)
        {
            builder.Node("", "Header", 0f, 0f, 720f, HeaderHeight);
            Button(builder, "Header", "Back", 14f, 22f, 146f, 64f, "chapter-btn-jade", "‹ 十域地图", 22, Cream);
            Art(builder, "Header", "Name Plate", 162f, 12f, 396f, 82f, "chapter-title", false);
            builder.TextNode("Header", "Name", 187f, 18f, 346f, 64f, string.Empty, 39, Gold, TextAnchor.MiddleCenter);

            var backdrop = Art(builder, "Header", "Progress Surface", 25f, 95f, 670f, 128f, "chapter-progress", false);
            if (backdrop.sprite.border != Vector4.zero) backdrop.type = Image.Type.Sliced;
            builder.TextNode("Header", "Story", 63f, 104f, 594f, 34f, string.Empty, 22, Cream, TextAnchor.MiddleCenter);
            builder.TextNode("Header", "Progress", 58f, 137f, 187f, 24f, string.Empty, 20, Gold, TextAnchor.MiddleLeft);
            builder.ImageNode("Header", "Progress Track", 66f, 173f, 448f, 4f, new Color(.49f, .57f, .54f));
            builder.Node("Header", "Progress Line", 66f, 173f, 448f, 4f);
            var fill = builder.ImageNode("Header/Progress Line", "Fill", 0f, 0f, 0f, 0f, Gold).rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;

            for (var i = 0; i < 4; i++)
            {
                var room = (i + 1) * 5;
                var center = 66f + 112f * (i + 1);
                Art(builder, "Header", "Milestone " + i, center - 16f, 159f, 32f, 32f, "chapter-milestone");
                Art(builder, "Header", "Milestone " + i + " Check", center + 4f, 156f, 16f, 16f, "chapter-badge-check").gameObject.SetActive(false);
                builder.TextNode("Header", "Milestone " + i + " Label", center - 45f, 193f, 90f, 22f,
                    room + "关", 19, Cream, TextAnchor.MiddleCenter);
            }

            var chest = builder.Node("Header", "Chest", 538f, 124f, 137f, 92f);
            chest.gameObject.AddComponent<UiRaycast>();
            var chestArt = Art(builder, "Header/Chest", "Art", 38f, 1f, 61f, 32f, "chapter-chest");
            var claim = chest.gameObject.AddComponent<Button>();
            claim.targetGraphic = chestArt;
            claim.transition = Selectable.Transition.None;
            Label(builder, "Header/Chest", "State", string.Empty, 21, Cream);
        }

        static void BuildDetail(UiPrefabBuilder builder)
        {
            builder.AnchoredNode("", "Detail", AnchorPreset.StretchBottom, new Vector2(0f, DetailHeight));
            Art(builder, "Detail", "Plate", 18f, 2f, 684f, 239f, "chapter-detail", false);
            builder.TextNode("Detail", "Title", 200f, 6f, 320f, 40f, string.Empty, 29, Gold, TextAnchor.MiddleCenter);
            builder.TextNode("Detail", "Enemy", 44f, 53f, 632f, 34f, string.Empty, 26, Cream);
            builder.TextNode("Detail", "Reward State", 44f, 88f, 632f, 29f, string.Empty, 22, Gold);

            for (var i = 0; i < RewardCount; i++)
            {
                var name = "Reward " + i;
                var slot = builder.Node("Detail", name, 43f + i * 107f, 121f, 99f, 93f);
                Art(builder, "Detail/" + name, "Icon Slot", 14f, 0f, 71f, 67f, "chapter-reward", false);
                var icon = builder.ImageNode("Detail/" + name, "Icon", 26f, 8f, 47f, 47f, Color.white);
                icon.preserveAspect = true;
                builder.TextNode("Detail/" + name, "Value", 0f, 65f, 99f, 28f, string.Empty, 17, Cream, TextAnchor.MiddleCenter);
                slot.gameObject.SetActive(false);
            }

            Button(builder, "Detail", "Growth", 18f, 248f, 222f, 64f, "chapter-btn-jade", "修行养成", 28, Cream);
            Button(builder, "Detail", "Challenge", 254f, 248f, 448f, 64f, "chapter-btn-gold", "挑战", 34, DarkInk);
        }

        static void Bind(string prefabPath)
        {
            var contents = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var view = contents.GetComponent<ChapterMapView>() ?? contents.AddComponent<ChapterMapView>();
                var so = new SerializedObject(view);
                T At<T>(string path) where T : Component => contents.transform.Find(path)?.GetComponent<T>();
                void Set(string field, Object value)
                {
                    if (!value) throw new System.InvalidOperationException("[ChapterMap] 没有找到绑定节点 " + field);
                    so.FindProperty(field).objectReferenceValue = value;
                }
                void Array<T>(string field, int count, System.Func<int, T> load) where T : Object
                {
                    var property = so.FindProperty(field);
                    property.arraySize = count;
                    for (var i = 0; i < count; i++)
                    {
                        var value = load(i);
                        if (!value) throw new System.InvalidOperationException("[ChapterMap] 绑定节点缺少 " + field + "[" + i + "]");
                        property.GetArrayElementAtIndex(i).objectReferenceValue = value;
                    }
                }

                Set("chapterBackgroundImage", At<Image>("Background"));
                Set("nodeClearedSprite", Skin("chapter-node-cleared"));
                Set("nodeOpenSprite", Skin("chapter-node-open"));
                Set("nodeLockedSprite", Skin("chapter-node-locked"));
                Set("eliteBadge", Skin("chapter-badge-elite"));
                Set("bossBadge", Skin("chapter-badge-boss"));
                Set("clearedBadge", Skin("chapter-badge-check"));
                Set("lockedBadge", Skin("chapter-badge-lock"));
                Set("backButton", At<Button>("Header/Back"));
                Set("chapterNameText", At<Text>("Header/Name"));
                Set("chapterStoryText", At<Text>("Header/Story"));
                Set("chapterProgressText", At<Text>("Header/Progress"));
                Set("progressFill", At<RectTransform>("Header/Progress Line/Fill"));
                Array("milestones", 4, i => At<Image>("Header/Milestone " + i));
                Array("milestoneChecks", 4, i => At<RectTransform>("Header/Milestone " + i + " Check"));
                Set("claimButton", At<Button>("Header/Chest"));
                Set("chestArt", At<Image>("Header/Chest/Art"));
                Set("chestStateText", At<Text>("Header/Chest/State"));
                Set("scroll", At<ScrollRect>(Viewport));
                Set("content", At<RectTransform>(MapPath));
                string Node(int index) => MapPath + "/Stage " + (index + 1);
                Array("nodeButtons", ChapterMapView.NodeCount, i => At<Button>(Node(i)));
                Array("nodeGlows", ChapterMapView.NodeCount, i => At<Image>(Node(i) + "/Glow"));
                Array("nodeArts", ChapterMapView.NodeCount, i => At<Image>(Node(i) + "/Art"));
                Array("nodeLabels", ChapterMapView.NodeCount, i => At<Text>(Node(i) + "/Label"));
                Array("nodeKindBadges", ChapterMapView.NodeCount, i => At<Image>(Node(i) + "/Kind Badge"));
                Array("nodeStateBadges", ChapterMapView.NodeCount, i => At<Image>(Node(i) + "/State Badge"));
                Array("nodeCurrentMarks", ChapterMapView.NodeCount, i => At<RectTransform>(Node(i) + "/Current")?.gameObject);
                Set("detailTitleText", At<Text>("Detail/Title"));
                Set("detailEnemyText", At<Text>("Detail/Enemy"));
                Set("detailRewardStateText", At<Text>("Detail/Reward State"));
                Array("detailSlots", RewardCount, i => At<RectTransform>("Detail/Reward " + i)?.gameObject);
                Array("detailSlotLabels", RewardCount, i => At<Text>("Detail/Reward " + i + "/Value"));
                Array("detailSlotIcons", RewardCount, i => At<Image>("Detail/Reward " + i + "/Icon"));
                Set("challengeButton", At<Button>("Detail/Challenge"));
                Set("challengeText", At<Text>("Detail/Challenge/Label"));
                Set("growthButton", At<Button>("Detail/Growth"));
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
    }
}
