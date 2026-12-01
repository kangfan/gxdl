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
        const string SkinFolder = "ChapterExplorationRedesign/";
        const string Viewport = "Chapter Map Viewport";
        const string MapPath = Viewport + "/Chapter Map Content";
        const float HeaderHeight = 170f;
        const float DetailHeight = 282f;
        const int RewardCount = 6;

        static readonly Color Cream = new Color(.98f, .95f, .84f);
        static readonly Color Gold = new Color(1f, .87f, .56f);
        static readonly Color DarkInk = new Color(.12f, .25f, .24f);
        static readonly string[] SkinKeys = {
            "chapter-btn-secondary", "chapter-btn-primary", "chapter-detail-light", "chapter-label-light",
            "chapter-chest", "chapter-landmark-cleared", "chapter-landmark-open", "chapter-landmark-locked",
            "chapter-landmark-boss", "chapter-mark-elite", "chapter-mark-boss", "chapter-current-marker",
            "chapter-landmark-selected", "chapter-mark-clear", "chapter-mark-lock"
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
                    .gameObject.AddComponent<ChapterTerrainImage>();
                background.texture=AssetDatabase.LoadAssetAtPath<Texture2D>(SkinPath+"chapter-bg-01.png");
                background.uvRect=new Rect(0,.8f,1,.2f);
                background.raycastTarget = false;
                background.gameObject.AddComponent<UiViewportBackground>().ConfigureCoverAspect(720f/256f);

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

            for (var i=0; i<3; i++)
            {
                var terrain=builder.Node(MapPath,"Terrain "+i,0f,i*ChapterMapView.TerrainStride,720f,ChapterMapView.TerrainHeight)
                    .gameObject.AddComponent<ChapterTerrainImage>();
                terrain.texture=AssetDatabase.LoadAssetAtPath<Texture2D>(SkinPath+"chapter-bg-01.png");
                terrain.uvRect=new Rect(i==1?1f:0f,.125f,i==1?-1f:1f,.71875f);
                terrain.TopFade=i==0?0f:120f;
                terrain.raycastTarget=false;
            }
            for (var i=0; i<2; i++)
            {
                var from=ChapterMapView.PointOf((i+1)*7-1); var to=ChapterMapView.PointOf((i+1)*7);
                var route=builder.Node(MapPath,"Route "+i,0f,0f,720f,ChapterMapView.ContentHeight).gameObject.AddComponent<ChapterRouteImage>();
                route.SetEndpoints(from,to);route.color=new Color(.98f,.84f,.57f);route.raycastTarget=false;
            }

            for (var i = 0; i < ChapterMapView.NodeCount; i++) BuildNode(builder, i);
        }

        static void BuildNode(UiPrefabBuilder builder, int index)
        {
            var point = ChapterMapView.PointOf(index);
            var name = "Stage " + (index + 1);
            var path = MapPath + "/" + name;
            var rect = builder.Node(MapPath, name, point.x - 48f, point.y - 86f, 280f, 100f);
            var button = rect.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;

            var selection = Art(builder, path, "Glow", -13f, -10f, 122f, 112f, "chapter-landmark-selected");
            selection.gameObject.SetActive(false);
            var face = Art(builder, path, "Art", 3f, 0f, 90f, 90f, "chapter-landmark-open");
            button.targetGraphic = face;
            face.raycastTarget = true;
            Art(builder, path, "Label Surface", 96f, 26f, 176f, 60f, "chapter-label-light", false).raycastTarget = true;
            var label = builder.TextNode(path, "Label", 100f, 26f, 168f, 60f, string.Empty, 22, DarkInk, TextAnchor.MiddleCenter);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            Art(builder, path, "Kind Badge", 108f, 2f, 32f, 32f, "chapter-mark-elite").enabled = false;
            Art(builder, path, "State Badge", 69f, 68f, 26f, 26f, "chapter-mark-clear").enabled = false;

            var current = Art(builder, path, "Current", -33f, -22f, 74f, 74f, "chapter-current-marker");
            builder.TextNode(path + "/Current", "Label", 18f, 9f, 60f, 26f, "当前", 18, Cream, TextAnchor.MiddleCenter);
            current.gameObject.SetActive(false);
        }

        static void BuildHeader(UiPrefabBuilder builder)
        {
            builder.Node("", "Header", 0f, 0f, 720f, HeaderHeight);
            var sky=builder.Node("Header","Sky",0f,0f,720f,210f).gameObject.AddComponent<ChapterTerrainImage>();
            sky.texture=AssetDatabase.LoadAssetAtPath<Texture2D>(SkinPath+"chapter-bg-01.png");sky.uvRect=new Rect(0,1f-210f/1280f,1f,210f/1280f);sky.BottomFade=40f;sky.raycastTarget=false;
            var veil=builder.Node("Header","Sky Veil",0f,0f,720f,180f).gameObject.AddComponent<ChapterTerrainImage>();
            veil.texture=Texture2D.whiteTexture;veil.color=new Color(.94f,.97f,.94f,.48f);veil.BottomFade=38f;veil.raycastTarget=false;
            Button(builder, "Header", "Back", 18f, 14f, 139f, 54f, "chapter-btn-secondary", "‹ 十域地图", 22, Cream);
            builder.TextNode("Header", "Name", 175f, 12f, 370f, 56f, string.Empty, 40, DarkInk, TextAnchor.MiddleCenter);
            builder.TextNode("Header", "Story", 36f, 68f, 648f, 32f, string.Empty, 23, DarkInk, TextAnchor.MiddleCenter);
            builder.TextNode("Header", "Progress", 36f, 110f, 158f, 30f, string.Empty, 21, DarkInk, TextAnchor.MiddleLeft);
            builder.ImageNode("Header", "Progress Track", 205f, 125f, 320f, 3f, new Color(.32f, .48f, .44f, .38f));
            builder.Node("Header", "Progress Line", 205f, 125f, 320f, 3f);
            var fill = builder.ImageNode("Header/Progress Line", "Fill", 0f, 0f, 0f, 0f, new Color(.74f,.51f,.17f)).rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            var milestone = AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + "ChapterMapRedesign/chapter-milestone.png");
            for (var i = 0; i < 4; i++)
            {
                var center = 205f + 80f * (i + 1);
                var dot = builder.ImageNode("Header", "Milestone " + i, center - 10f, 116f, 20f, 20f, Color.white);
                dot.sprite = milestone;
                Art(builder, "Header", "Milestone " + i + " Check", center - 7f, 119f, 14f, 14f, "chapter-mark-clear").gameObject.SetActive(false);
                builder.TextNode("Header", "Milestone " + i + " Label", center - 32f, 140f, 64f, 25f,
                    ((i + 1) * 5) + "关", 20, DarkInk, TextAnchor.MiddleCenter);
            }
            var chest = builder.Node("Header", "Chest", 567f, 86f, 130f, 80f);
            chest.gameObject.AddComponent<UiRaycast>();
            var chestArt = Art(builder, "Header/Chest", "Art", 40f, 0f, 50f, 43f, "chapter-chest");
            var claim = chest.gameObject.AddComponent<Button>();
            claim.targetGraphic = chestArt;
            claim.transition = Selectable.Transition.None;
            builder.TextNode("Header/Chest", "State", 0f, 45f, 130f, 30f, string.Empty, 21, DarkInk, TextAnchor.MiddleCenter);
        }

        static void BuildDetail(UiPrefabBuilder builder)
        {
            builder.AnchoredNode("", "Detail", AnchorPreset.StretchBottom, new Vector2(0f, DetailHeight));
            var cloud=builder.Node("Detail","Clouds",0f,-40f,720f,322f).gameObject.AddComponent<ChapterTerrainImage>();
            cloud.texture=AssetDatabase.LoadAssetAtPath<Texture2D>(SkinPath+"chapter-bg-01.png");cloud.uvRect=new Rect(0,0,1f,322f/1280f);cloud.TopFade=40f;cloud.raycastTarget=false;
            var panel=Art(builder, "Detail", "Plate", 10f, 0f, 700f, 272f, "chapter-detail-light", false);
            panel.type=Image.Type.Sliced;panel.pixelsPerUnitMultiplier=1.5f;
            builder.TextNode("Detail", "Title", 180f, 9f, 360f, 36f, string.Empty, 29, DarkInk, TextAnchor.MiddleCenter);
            builder.TextNode("Detail", "Enemy", 36f, 48f, 450f, 29f, string.Empty, 24, DarkInk);
            builder.TextNode("Detail", "Reward State", 36f, 79f, 648f, 27f, string.Empty, 21, new Color(.47f,.30f,.10f));
            for (var i = 0; i < RewardCount; i++)
            {
                var name = "Reward " + i;
                var slot = builder.Node("Detail", name, 37f + i * 108f, 109f, 106f, 96f);
                var icon = builder.ImageNode("Detail/" + name, "Icon", 30f, 0f, 46f, 46f, Color.white);
                icon.preserveAspect = true;
                var value = builder.TextNode("Detail/" + name, "Value", 0f, 46f, 106f, 50f, string.Empty, 21, DarkInk, TextAnchor.MiddleCenter);
                value.horizontalOverflow = HorizontalWrapMode.Wrap;
                slot.gameObject.SetActive(false);
            }
            Button(builder, "Detail", "Growth", 24f, 206f, 208f, 62f, "chapter-btn-secondary", "修行养成", 27, Cream);
            Button(builder, "Detail", "Challenge", 250f, 206f, 446f, 62f, "chapter-btn-primary", "挑战", 32, new Color(.38f,.22f,.06f));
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

                Array("chapterBackdrops", 3, i => At<RawImage>(i==0?"Background":i==1?"Header/Sky":"Detail/Clouds"));
                Array("terrainImages", 3, i => At<ChapterTerrainImage>(MapPath + "/Terrain " + i));
                Array("routeSegments", 2, i => At<ChapterRouteImage>(MapPath + "/Route " + i));
                Set("nodeClearedSprite", Skin("chapter-landmark-cleared"));
                Set("nodeOpenSprite", Skin("chapter-landmark-open"));
                Set("nodeBossSprite", Skin("chapter-landmark-boss"));
                Set("nodeLockedSprite", Skin("chapter-landmark-locked"));
                Set("eliteBadge", Skin("chapter-mark-elite"));
                Set("bossBadge", Skin("chapter-mark-boss"));
                Set("clearedBadge", Skin("chapter-mark-clear"));
                Set("lockedBadge", Skin("chapter-mark-lock"));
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



