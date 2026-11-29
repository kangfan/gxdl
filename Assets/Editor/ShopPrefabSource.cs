using System;
using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    [InitializeOnLoad]
    public static class ShopPrefabSource
    {
        public const string PrefabPath = "Assets/Resources/" + UiScreens.Shop + ".prefab";
        const string ArtRoot = "Assets/Resources/Game/Guxu/Expansion/UI/";
        const string Content = "Shop Content";
        static readonly Vector2 DesignSize = new Vector2(UiRootLayout.DesignWidth, UiRootLayout.DesignHeight);
        static readonly Color Ink = new Color32(63, 42, 25, 255);
        static readonly Color BodyInk = new Color32(64, 55, 43, 255);
        static readonly Color Gold = new Color32(255, 224, 161, 255);
        static readonly Color Cream = new Color32(255, 248, 222, 255);

        static ShopPrefabSource() => ScreenPrefabKit.Register("Shop", Build);

        [MenuItem("Gxdl/UI/生成/商城", priority = 303)]
        public static void Generate() => Build();

        public static string Build()
        {
            using (var builder = new UiPrefabBuilder("ShopView", DesignSize))
            {
                AnchorUtility.Apply(builder.Root, AnchorPreset.Stretch, Vector2.zero, Vector2.zero);
                ScreenPrefabKit.AddRootComponents(builder.Root);
                var backing = builder.AnchoredNode("", "Background", AnchorPreset.Stretch, Vector2.zero)
                    .gameObject.AddComponent<Image>();
                backing.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + "ui-bg-fullscreen.png");
                backing.raycastTarget = false;
                backing.gameObject.AddComponent<UiViewportBackground>();
                BuildContent(builder);
                Bind(builder.Root.gameObject);
                return builder.Save(PrefabPath);
            }
        }

        public static void UpgradeSkin()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage()?.assetPath == PrefabPath)
                throw new InvalidOperationException("Stop Play and close the Shop prefab stage before upgrading Shop.");
            using (var builder = new UiPrefabBuilder("Shop Content Source", DesignSize))
            {
                BuildContent(builder);
                var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
                try
                {
                    foreach (var name in new[] { "Back", "Title Art", "Subtitle", "Currency", "Note Bar", Content })
                    {
                        var old = contents.transform.Find(name);
                        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
                    }
                    for (int i = 0; i < GameRules.ShopGoods.Length; i++)
                    {
                        var old = contents.transform.Find("Good " + i);
                        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
                    }
                    var child = UnityEngine.Object.Instantiate(builder.Root.Find(Content), contents.transform, false);
                    child.name = Content;
                    Bind(contents);
                    if (PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath) == null)
                        throw new InvalidOperationException("Could not save the Shop prefab.");
                }
                finally { PrefabUtility.UnloadPrefabContents(contents); }
            }
        }

        static void BuildContent(UiPrefabBuilder builder)
        {
            builder.Node("", Content, 0, 0, DesignSize.x, DesignSize.y);
            Art(builder, Content, "Title Art", 170, 48, 380, 105, "shop-title");
            builder.TextNode(Content, "Title", 210, 48, 300, 105, "商城", 42, Cream, TextAnchor.MiddleCenter);
            BuildButton(builder, Content, "Back", 21, 19, 137, 88, 61, "shop-back", "返回", Cream, 26);

            Art(builder, Content, "Currency", 125, 168, 470, 84, "shop-balance");
            var currency = Content + "/Currency";
            Art(builder, currency, "Dust Icon", 27, 12, 60, 60, "shop-coin");
            builder.TextNode(currency, "Currency Label", 104, 0, 125, 84, "持有灵尘", 22, Cream);
            var balance = builder.TextNode(currency, "Coin Balance", 235, 0, 204, 84, "", 36, Gold, TextAnchor.MiddleCenter);
            balance.resizeTextForBestFit = true;
            balance.resizeTextMinSize = 22;
            balance.resizeTextMaxSize = balance.fontSize;

            Art(builder, Content, "Counter Canopy", 18, 253, 684, 92, "shop-canopy");
            for (int i = 0; i < GameRules.ShopGoods.Length; i++)
                BuildRow(builder, i);
        }

        static void BuildRow(UiPrefabBuilder builder, int index)
        {
            var name = "Good " + index;
            var parent = Content + "/" + name;
            builder.Node(Content, name, 30, 346 + index * 182, 660, 170);
            Art(builder, parent, "Card", 0, 0, 660, 170, "shop-row", false);
            Art(builder, parent, "Item Slot", 34, 66, 126, 103, "shop-item-slot");
            var icon = builder.CenteredNode(parent, "Icon", 97, 67, 106, 106).gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            builder.TextNode(parent, "Name", 192, 26, 263, 46, "", 32, Ink);
            builder.TextNode(parent, "Desc", 192, 81, 263, 61, "", 23, BodyInk);
            builder.TextNode(parent, "Price", 472, 16, 166, 40, "", 28, Ink, TextAnchor.MiddleCenter);
            BuildButton(builder, parent, "Buy", 466, 58, 178, 88, 66, "shop-buy", "", Ink, 26);
        }

        static Image Art(UiPrefabBuilder builder, string parent, string name, float x, float y,
            float width, float height, string key, bool keepAspect = true)
        {
            var image = builder.CenteredNode(parent, name, x + width * .5f, y + height * .5f, width, height)
                .gameObject.AddComponent<Image>();
            image.sprite = Skin(key);
            image.preserveAspect = keepAspect;
            image.raycastTarget = false;
            return image;
        }

        static Sprite Skin(string key) =>
            AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + "ShopReskin/" + key + ".png")
            ?? throw new InvalidOperationException("Missing Shop sprite: " + key);

        static void BuildButton(UiPrefabBuilder builder, string parent, string name, float x, float y,
            float width, float height, float artHeight, string key, string label, Color ink, int fontSize)
        {
            var rect = builder.Node(parent, name, x, y, width, height);
            rect.gameObject.AddComponent<UiRaycast>();
            var path = parent + "/" + name;
            var art = Art(builder, path, "Art", 0, (height - artHeight) * .5f, width, artHeight, key);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = art;
            if (key == "shop-buy")
            {
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = new SpriteState { disabledSprite = Skin("shop-buy-disabled") };
            }
            var text = builder.TextNode(path, "Label", 0, 0, width, height, label, fontSize, ink, TextAnchor.MiddleCenter);
            var labelRect = text.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
        }

        static void Bind(GameObject root)
        {
            var view = root.GetComponent<ShopView>() ?? root.AddComponent<ShopView>();
            var serialized = new SerializedObject(view);
            Set<Button>(serialized, root, "backButton", Content + "/Back");
            Set<Text>(serialized, root, "coinText", Content + "/Currency/Coin Balance");
            BindGoods<Image>(serialized, root, "goodIcons", "Icon");
            BindGoods<Text>(serialized, root, "goodNames", "Name");
            BindGoods<Text>(serialized, root, "goodDescs", "Desc");
            BindGoods<Text>(serialized, root, "goodPrices", "Price");
            BindGoods<Text>(serialized, root, "buyLabels", "Buy/Label");
            BindGoods<Button>(serialized, root, "buyButtons", "Buy");
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Set<T>(SerializedObject serialized, GameObject root, string field, string path) where T : Component =>
            serialized.FindProperty(field).objectReferenceValue = Required<T>(root, path);

        static void BindGoods<T>(SerializedObject serialized, GameObject root, string field, string childName) where T : Component
        {
            var array = serialized.FindProperty(field);
            array.arraySize = GameRules.ShopGoods.Length;
            for (int i = 0; i < array.arraySize; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = Required<T>(root, Content + "/Good " + i + "/" + childName);
        }

        static T Required<T>(GameObject root, string path) where T : Component =>
            root.transform.Find(path)?.GetComponent<T>() ?? throw new InvalidOperationException("Unbound Shop component: " + path);
    }
}
