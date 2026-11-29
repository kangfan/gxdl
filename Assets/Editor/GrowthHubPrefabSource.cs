using System;
using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    [InitializeOnLoad]
    public static class GrowthHubPrefabSource
    {
        public const string PrefabPath = "Assets/Resources/" + UiScreens.GrowthHub + ".prefab";
        const string ArtRoot = "Assets/Resources/Game/Guxu/Expansion/UI/";
        const string Content = "Growth Content";
        static readonly Vector2 DesignSize = new Vector2(UiRootLayout.DesignWidth, UiRootLayout.DesignHeight);
        static readonly string[] RowKeys = { "Forge", "Realm", "Talents", "Gems" };
        static readonly string[] IconKeys = { "growth-forge", "growth-realm", "growth-talents", "growth-gems" };
        static readonly Color TitleInk = new Color32(65, 39, 18, 255);
        static readonly Color BodyInk = new Color32(60, 52, 43, 255);
        static readonly Color JadeInk = new Color32(29, 65, 54, 255);
        static readonly Color Cream = new Color32(255, 245, 216, 255);
        static readonly Color Gold = new Color32(255, 223, 155, 255);

        static GrowthHubPrefabSource() => ScreenPrefabKit.Register("GrowthHub", Build);

        [MenuItem("Gxdl/UI/生成/成长总览", priority = 303)]
        public static void Generate() => Build();

        public static string Build()
        {
            using (var builder = new UiPrefabBuilder("GrowthHubView", DesignSize))
            {
                AnchorUtility.Apply(builder.Root, AnchorPreset.Stretch, Vector2.zero, Vector2.zero);
                ScreenPrefabKit.AddRootComponents(builder.Root);
                var backing = builder.AnchoredNode("", "Backing", AnchorPreset.Stretch, Vector2.zero)
                    .gameObject.AddComponent<Image>();
                backing.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + "ui-bg-fullscreen.png");
                backing.raycastTarget = false;
                backing.gameObject.AddComponent<UiViewportBackground>();
                BuildContent(builder);
                Bind(builder.Root.gameObject);
                return builder.Save(PrefabPath);
            }
        }

        [MenuItem("Gxdl/UI/Upgrade Growth Hub Skin")]
        public static void UpgradeSkin()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play before upgrading Growth Hub.");
            var stage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.assetPath == PrefabPath)
                throw new InvalidOperationException("Save and close the Growth Hub prefab stage first.");

            using (var builder = new UiPrefabBuilder("Growth Hub Source", DesignSize))
            {
                BuildContent(builder);
                var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
                try
                {
                    foreach (string name in new[] { "Board Frame", Content })
                    {
                        var old = contents.transform.Find(name);
                        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
                    }
                    var content = UnityEngine.Object.Instantiate(builder.Root.Find(Content), contents.transform, false);
                    content.name = Content;
                    Bind(contents);
                    if (PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath) == null)
                        throw new InvalidOperationException("Could not save the Growth Hub prefab.");
                }
                finally { PrefabUtility.UnloadPrefabContents(contents); }
            }
        }

        static void BuildContent(UiPrefabBuilder builder)
        {
            builder.Node("", Content, 0, 0, DesignSize.x, DesignSize.y);
            Art(builder, Content, "Title Banner", 169, 22, 382, 78, "growth-title");
            builder.TextNode(Content + "/Title Banner", "Title", 61, 6, 260, 66, "修 行", 41, Cream, TextAnchor.MiddleCenter);
            BuildButton(builder, Content, "Back", 24, 14, 138, 88, 56, "growth-button-jade", "返回", Cream, 27);
            for (int i = 0; i < RowKeys.Length; i++) BuildEntry(builder, i);

            var bottom = Content + "/Bottom";
            builder.Node(Content, "Bottom", 24, 959, 672, 263);
            BuildButton(builder, bottom, "Dungeons", 0, 0, 326, 92, 74, "growth-nav-gold", "前往资源秘境", TitleInk, 29);
            BuildButton(builder, bottom, "Loadout", 346, 0, 326, 92, 74, "growth-nav-jade", "战前技能", Cream, 29);

            Art(builder, bottom, "Resources", 0, 112, 672, 116, "growth-resource-bar", false);
            var resources = bottom + "/Resources";
            BuildResource(builder, resources, "Tokens", "破封符", "growth-resource-seal", 0);
            BuildResource(builder, resources, "Dust", "灵尘", "growth-resource-dust", 232);
            BuildResource(builder, resources, "Power", "基础战力", "growth-resource-power", 448);
        }

        static void BuildEntry(UiPrefabBuilder builder, int index)
        {
            var name = "Entry " + RowKeys[index];
            var path = Content + "/" + name;
            builder.Node(Content, name, 24, 150 + index * 200, 672, 183);
            Art(builder, path, "Card", 0, 0, 672, 183, "growth-card", false);
            Art(builder, path, "Icon", 24, 20, 143, 143, IconKeys[index]);
            Art(builder, path, "Status Plate", 179, 130, 305, 39, "growth-status", false);
            builder.TextNode(path, "Title", 188, 13, 323, 46, "", 33, TitleInk, TextAnchor.MiddleLeft);
            var detail = builder.TextNode(path, "Detail", 188, 57, 312, 67, "", 24, BodyInk, TextAnchor.MiddleLeft);
            detail.lineSpacing = 1.08f;
            BestFit(builder.TextNode(path, "Balance", 198, 129, 265, 41, "", 23, JadeInk, TextAnchor.MiddleLeft), 19);
            BuildButton(builder, path, "Hit", 507, 47, 148, 88, 61, "growth-button-jade", "修习", Cream, 27);
        }

        static void BuildResource(UiPrefabBuilder builder, string path, string name, string heading, string icon, float x)
        {
            Art(builder, path, name + " Icon", x + 20, 26, 58, 65, icon);
            builder.TextNode(path, name + " Heading", x + 78, 17, 128, 38, heading, 24, Cream, TextAnchor.MiddleLeft);
            BestFit(builder.TextNode(path, name, x + 78, 53, 128, 43, "", 29, Gold, TextAnchor.MiddleLeft), 19);
        }

        static void BestFit(Text text, int minimum)
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = minimum;
            text.resizeTextMaxSize = text.fontSize;
        }

        static Image Art(UiPrefabBuilder builder, string parent, string name, float x, float y,
            float width, float height, string key, bool keepAspect = true)
        {
            var image = builder.CenteredNode(parent, name, x + width * .5f, y + height * .5f, width, height)
                .gameObject.AddComponent<Image>();
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + "GrowthHubRedesign/" + key + ".png")
                ?? throw new InvalidOperationException("Missing Growth Hub sprite: " + key);
            image.preserveAspect = keepAspect;
            image.raycastTarget = false;
            return image;
        }

        static void BuildButton(UiPrefabBuilder builder, string parent, string name, float x, float y,
            float width, float height, float artHeight, string key, string label, Color ink, int fontSize)
        {
            var rect = builder.Node(parent, name, x, y, width, height);
            rect.gameObject.AddComponent<UiRaycast>();
            var path = parent + "/" + name;
            var art = Art(builder, path, "Art", 0, (height - artHeight) * .5f, width, artHeight, key);
            rect.gameObject.AddComponent<Button>().targetGraphic = art;
            var text = builder.TextNode(path, "Label", 0, 0, width, height, label, fontSize, ink, TextAnchor.MiddleCenter);
            var labelRect = text.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
        }

        static void Bind(GameObject root)
        {
            var view = root.GetComponent<GrowthHubView>() ?? root.AddComponent<GrowthHubView>();
            var serialized = new SerializedObject(view);
            Set<Button>(serialized, root, "backButton", Content + "/Back");
            Set<Button>(serialized, root, "dungeonsButton", Content + "/Bottom/Dungeons");
            Set<Button>(serialized, root, "loadoutButton", Content + "/Bottom/Loadout");
            Set<Text>(serialized, root, "tokensText", Content + "/Bottom/Resources/Tokens");
            Set<Text>(serialized, root, "dustText", Content + "/Bottom/Resources/Dust");
            Set<Text>(serialized, root, "powerText", Content + "/Bottom/Resources/Power");
            BindEntries<Button>(serialized, root, "entryButtons", "Hit");
            BindEntries<Text>(serialized, root, "entryTitles", "Title");
            BindEntries<Text>(serialized, root, "entryDetails", "Detail");
            BindEntries<Text>(serialized, root, "entryBalances", "Balance");
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Set<T>(SerializedObject serialized, GameObject root, string field, string path) where T : Component =>
            serialized.FindProperty(field).objectReferenceValue = Required<T>(root, path);

        static void BindEntries<T>(SerializedObject serialized, GameObject root, string field, string childName) where T : Component
        {
            var array = serialized.FindProperty(field);
            array.arraySize = RowKeys.Length;
            for (int i = 0; i < RowKeys.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = Required<T>(root, Content + "/Entry " + RowKeys[i] + "/" + childName);
        }

        static T Required<T>(GameObject root, string path) where T : Component =>
            root.transform.Find(path)?.GetComponent<T>() ?? throw new InvalidOperationException("Unbound Growth Hub component: " + path);
    }
}
