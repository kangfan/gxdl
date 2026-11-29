using System;
using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    [InitializeOnLoad]
    public static class LoadoutPrefabSource
    {
        public const string PrefabPath = "Assets/Resources/" + UiScreens.Loadout + ".prefab";
        const string SkinPath = "Assets/Resources/Game/Guxu/Expansion/UI/LoadoutReskin/";
        static readonly Color Ink = Hex(0x233F43), GoldInk = Hex(0x603B12), Cream = Hex(0xFFF3CE);
        static readonly string[] Sections = { "Header Back", "Title Banner", "Prep Divider", "Subtitle", "Skill Root", "Loadout Detail", "Loadout Actions" };

        static LoadoutPrefabSource() { ScreenPrefabKit.Register("Loadout", Build); }
        static Color Hex(int value) => new Color(((value >> 16) & 255) / 255f, ((value >> 8) & 255) / 255f, (value & 255) / 255f);
        static Sprite Skin(string key) => AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + key + ".png")
            ?? throw new InvalidOperationException("Missing Loadout sprite: " + key);

        static Image Art(UiPrefabBuilder b, string parent, string name, float x, float y, float width, float height, string key)
        {
            var image = b.Node(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
            image.rectTransform.pivot = new Vector2(.5f, .5f);
            image.rectTransform.anchoredPosition = new Vector2(x + width * .5f, -y - height * .5f);
            image.sprite = Skin(key);
            image.preserveAspect = true;
            if (key == "loadout-detail") { image.type = Image.Type.Sliced; image.preserveAspect = false; }
            image.raycastTarget = false;
            return image;
        }

        static Button Button(UiPrefabBuilder b, string parent, string name, float x, float y, float width, float height, string key, string label, Color color, int size = 30)
        {
            var root = b.Node(parent, name, x, y, width, height);
            root.gameObject.AddComponent<UiRaycast>();
            string path = string.IsNullOrEmpty(parent) ? name : parent + "/" + name;
            var art = Art(b, path, "Art", 0, 0, width, height, key);
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = art;
            var colors = button.colors;
            colors.disabledColor = new Color(.74f, .76f, .73f, 1f);
            button.colors = colors;
            var text = b.TextNode(path, "Label", 0, 0, width, height, label, size, color, TextAnchor.MiddleCenter);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            return button;
        }

        [MenuItem("Gxdl/UI/生成/战备装备", priority = 312)]
        public static void Generate() { Build(); }

        public static string Build()
        {
            using (var b = new UiPrefabBuilder("LoadoutView", new Vector2(720, 1280)))
            {
                AnchorUtility.Apply(b.Root, AnchorPreset.Stretch, Vector2.zero, Vector2.zero);
                ScreenPrefabKit.AddRootComponents(b.Root);
                var background = b.AnchoredNode("", "Background", AnchorPreset.Stretch, Vector2.zero).gameObject.AddComponent<Image>();
                background.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Game/Guxu/Expansion/UI/ui-bg-fullscreen.png");
                background.raycastTarget = false;
                background.gameObject.AddComponent<UiViewportBackground>();
                BuildContent(b);
                Bind(b.Root.gameObject);
                return b.Save(PrefabPath);
            }
        }

        // Preserve the current root, background and unrelated user-authored objects.
        [MenuItem("Gxdl/UI/Upgrade Loadout Skin")]
        public static void UpgradeSkin()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play before upgrading Loadout.");
            var stage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.assetPath == PrefabPath) throw new InvalidOperationException("Save and close the Loadout prefab stage first.");
            var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                using (var b = new UiPrefabBuilder("Loadout Source", new Vector2(720, 1280)))
                {
                    BuildContent(b);
                    foreach (var name in Sections)
                    {
                        var old = contents.transform.Find(name);
                        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
                    }
                    foreach (Transform child in b.Root)
                    {
                        var copy = UnityEngine.Object.Instantiate(child.gameObject, contents.transform, false);
                        copy.name = child.name;
                    }
                    Bind(contents);
                    PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }

        static void BuildContent(UiPrefabBuilder b)
        {
            Art(b, "", "Title Banner", 175, 48, 370, 86, "loadout-title");
            b.TextNode("Title Banner", "Title", 40, 7, 290, 68, "战前布置", 38, Cream, TextAnchor.MiddleCenter);
            b.Node("", "Prep Divider", 145, 174, 430, 20);
            Art(b, "Prep Divider", "Left", 0, 0, 50, 20, "loadout-divider");
            Art(b, "Prep Divider", "Right", 380, 0, 50, 20, "loadout-divider");
            b.TextNode("", "Subtitle", 190, 160, 340, 48, "选择一项主动技能", 27, Ink, TextAnchor.MiddleCenter);
            BuildSkills(b);
            BuildDetail(b);
            b.Node("", "Loadout Actions", 24, 1124, 672, 100);
            Button(b, "Loadout Actions", "Return", 0, 0, 310, 100, "loadout-button-jade", "返回修行", Cream, 31);
            Button(b, "Loadout Actions", "Challenge", 362, 0, 310, 100, "loadout-button-gold", "前往挑战", GoldInk, 31);
        }

        static void BuildSkills(UiPrefabBuilder b)
        {
            b.Node("", "Skill Root", 24, 225, 672, 280);
            for (int i = 0; i < 4; i++)
            {
                string path = "Skill Root/Skill " + i;
                var root = b.Node("Skill Root", "Skill " + i, i % 2 * 348, i / 2 * 142, 324, 138);
                var hit = root.gameObject.AddComponent<UiRaycast>();
                Art(b, path, "Circle", 0, 14, 324, 112, "loadout-card");
                var ring = Art(b, path, "Ring", 0, 14, 324, 112, "loadout-card-selected");
                ring.gameObject.SetActive(false);
                Art(b, path + "/Ring", "Selected Flag", 165, 69, 142, 36, "loadout-tag-selected");
                b.TextNode(path + "/Ring/Selected Flag", "Label", 10, 0, 122, 36, "查看中", 20, GoldInk, TextAnchor.MiddleCenter);
                Art(b, path, "Icon", 0, 19, 100, 100, "loadout-skill-" + i);
                var name = b.TextNode(path, "Name", 0, 0, 324, 138, string.Empty, 31, Ink, TextAnchor.MiddleCenter);
                name.rectTransform.anchorMin = Vector2.zero;
                name.rectTransform.anchorMax = Vector2.one;
                name.rectTransform.offsetMin = name.rectTransform.offsetMax = Vector2.zero;
                var flag = Art(b, path, "Equipped Flag", 160, -2, 150, 36, "loadout-tag-equipped");
                b.TextNode(path + "/Equipped Flag", "Label", 12, 0, 126, 36, "已装备", 20, Cream, TextAnchor.MiddleCenter);
                flag.gameObject.SetActive(false);
                var button = root.gameObject.AddComponent<Button>();
                button.targetGraphic = hit;
                button.transition = Selectable.Transition.None;
            }
        }

        static void BuildDetail(UiPrefabBuilder b)
        {
            Art(b, "", "Loadout Detail", 20, 515, 680, 550, "loadout-detail");
            Art(b, "Loadout Detail", "Selected Icon", 35, 56, 200, 200, "loadout-skill-0");
            Art(b, "Loadout Detail", "Name Plate", 247, 35, 330, 66, "loadout-tag-selected");
            b.TextNode("Loadout Detail", "Selected Name", 267, 36, 290, 64, string.Empty, 35, GoldInk, TextAnchor.MiddleCenter);
            var detail = b.TextNode("Loadout Detail", "Selected Detail", 255, 114, 385, 140, string.Empty, 25, Ink, TextAnchor.UpperLeft);
            detail.lineSpacing = 1.12f;
            Button(b, "Loadout Detail", "Equip", 165, 253, 350, 96, "loadout-button-gold", string.Empty, GoldInk, 34);
            Art(b, "Loadout Detail", "Split Divider", 45, 344, 590, 30, "loadout-divider");
            b.TextNode("Loadout Detail", "Auto Title", 87, 373, 230, 64, "自动释放", 30, Ink, TextAnchor.MiddleCenter);
            Button(b, "Loadout Detail", "Auto", 375, 360, 218, 88, "loadout-toggle-off", string.Empty, Cream, 25);
            b.TextNode("Loadout Detail", "Auto Detail", 65, 435, 550, 62, string.Empty, 23, Ink, TextAnchor.MiddleCenter);
            b.TextNode("Loadout Detail", "Passive Note", 60, 502, 560, 28, "被动效果来自装备、天赋与灵玉。", 20, Hex(0x4E5B58), TextAnchor.MiddleCenter);
        }

        static void Bind(GameObject root)
        {
            var view = root.GetComponent<LoadoutView>() ?? root.AddComponent<LoadoutView>();
            var so = new SerializedObject(view);
            Set(so, "backButton", Component<Button>(root, "Loadout Actions/Return"));
            Set(so, "returnButton", Component<Button>(root, "Loadout Actions/Return"));
            Set(so, "challengeButton", Component<Button>(root, "Loadout Actions/Challenge"));
            Set(so, "skillRoot", root.transform.Find("Skill Root"));
            BindArray<Image>(so, "skillIcons", root, "Icon");
            BindArray<Image>(so, "skillRings", root, "Ring");
            BindArray<Text>(so, "skillNames", root, "Name");
            BindArray<Image>(so, "skillEquippedFlags", root, "Equipped Flag");
            BindArray<Button>(so, "skillButtons", root, "");
            var sprites = so.FindProperty("skillSprites"); sprites.arraySize = 4;
            for (int i = 0; i < 4; i++) sprites.GetArrayElementAtIndex(i).objectReferenceValue = Skin("loadout-skill-" + i);
            so.FindProperty("normalNameColor").colorValue = Ink;
            so.FindProperty("selectedNameColor").colorValue = GoldInk;
            Set(so, "selectedIcon", Component<Image>(root, "Loadout Detail/Selected Icon"));
            Set(so, "selectedName", Component<Text>(root, "Loadout Detail/Selected Name"));
            Set(so, "selectedDetail", Component<Text>(root, "Loadout Detail/Selected Detail"));
            Set(so, "equipButton", Component<Button>(root, "Loadout Detail/Equip"));
            Set(so, "equipLabel", Component<Text>(root, "Loadout Detail/Equip/Label"));
            Set(so, "autoButton", Component<Button>(root, "Loadout Detail/Auto"));
            Set(so, "autoLabel", Component<Text>(root, "Loadout Detail/Auto/Label"));
            Set(so, "autoDetail", Component<Text>(root, "Loadout Detail/Auto Detail"));
            Set(so, "autoToggle", Component<Image>(root, "Loadout Detail/Auto/Art"));
            Set(so, "autoOnSprite", Skin("loadout-toggle-on"));
            Set(so, "autoOffSprite", Skin("loadout-toggle-off"));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static T Component<T>(GameObject root, string path) where T : UnityEngine.Component => root.transform.Find(path).GetComponent<T>();
        static void Set(SerializedObject so, string field, UnityEngine.Object value)
        {
            if (value == null) throw new InvalidOperationException("Unbound Loadout field: " + field);
            so.FindProperty(field).objectReferenceValue = value;
        }
        static void BindArray<T>(SerializedObject so, string field, GameObject root, string suffix) where T : UnityEngine.Component
        {
            var property = so.FindProperty(field); property.arraySize = 4;
            for (int i = 0; i < 4; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = Component<T>(root, "Skill Root/Skill " + i + (suffix.Length == 0 ? "" : "/" + suffix));
        }
    }
}
