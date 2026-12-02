using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    [InitializeOnLoad]
    public static class TowerPrefabSource
    {
        public const string PrefabPath = "Assets/Resources/" + UiScreens.Tower + ".prefab";
        const string SkinFolder = "Assets/Resources/Game/Guxu/Expansion/UI/TowerRedesign/tower2-";
        const string Header = "Header";
        const string Climb = "Tower Climb Viewport";
        const string Content = Climb + "/Tower Climb Content";
        const string Segment = "Tower Segment";
        const string Detail = "Tower Selection Detail";
        static readonly Color Ink = new Color32(16, 51, 52, 255);
        static readonly Color Ivory = new Color32(253, 250, 229, 255);
        static readonly Color Gold = new Color32(255, 224, 139, 255);
        static readonly Color ButtonInk = new Color32(95, 52, 16, 255);
        static readonly float[] FloorX = { 97, 88, 123, 164, 185, 250, 219, 174, 207, 235 };
        static readonly float[] FloorY = { 698, 594, 498, 398, 303, 219, 121, 22, -77, -176 };

        static TowerPrefabSource() => ScreenPrefabKit.Register("Tower", Build);

        [MenuItem("Gxdl/UI/生成/通天古塔", priority = 302)]
        public static void Generate() => Build();

        public static string Build()
        {
            using (var builder = new UiPrefabBuilder("TowerView", new Vector2(720, 1280)))
            {
                var root = builder.Root;
                AnchorUtility.Apply(root, AnchorPreset.Stretch, Vector2.zero, Vector2.zero);
                ScreenPrefabKit.AddRootComponents(root);
                var view = root.gameObject.AddComponent<TowerView>();
                var bindings = new SerializedObject(view);
                var background = Art(builder, "", "Background", "bg", 0, 0, 720, 1280);
                background.gameObject.AddComponent<UiViewportBackground>().ConfigureCoverAspect(720f / 1280f);
                BuildClimb(builder, bindings);
                BuildSegment(builder, bindings);
                BuildDetail(builder, bindings);
                BuildHeader(builder, bindings);
                bindings.ApplyModifiedPropertiesWithoutUndo();
                if (!view.IsComplete) throw new System.InvalidOperationException("Tower prefab references incomplete.");
                return builder.Save(PrefabPath);
            }
        }

        static void BuildHeader(UiPrefabBuilder b, SerializedObject s)
        {
            b.Node("", Header, 0, 0, 720, 160);
            Set(s, "backButton", Button(b, Header, "Back", "back", 16, 16, 141, 46, "‹ 返回", 24, Ivory, out _));
            Set(s, "rewardButton", Button(b, Header, "Reward History", "back", 559, 16, 142, 46, "奖励记录", 22, Ivory, out var reward));
            Set(s, "rewardLabel", reward);
            Art(b, Header, "Gold Title Rule", "title", 184, 44, 359, 26);
            Label(b, Header, "Title", 241, 12, 238, 48, "通天古塔", 42, Ink, TextAnchor.MiddleCenter);
            Set(s, "progressText", Label(b, Header, "Tower Progress", 215, 77, 290, 31, "", 26, Ink, TextAnchor.MiddleCenter));
            Set(s, "currentButton", Button(b, Header, "Tower Focus Current", "target", 230, 110, 260, 42, "", 24, Ivory, out var current));
            Set(s, "statusText", current);
            current.name = "Tower Current Target";
        }

        static void BuildClimb(UiPrefabBuilder b, SerializedObject s)
        {
            const float viewportTop = 167, viewportWidth = 390, viewportHeight = 594, contentHeight = 1000;
            var viewport = b.ImageNode("", Climb, 14, viewportTop, viewportWidth, viewportHeight, Color.clear, true);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = b.Node(Climb, "Tower Climb Content", 0, 0, viewportWidth, contentHeight);
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.decelerationRate = .06f;
            scroll.scrollSensitivity = 73;
            Set(s, "scroll", scroll);

            float Y(int i) => FloorY[i] - viewportTop + contentHeight - viewportHeight;
            for (int i = 0; i < FloorX.Length - 1; i++)
            {
                float x1 = FloorX[i] - 14, x2 = FloorX[i + 1] - 14;
                var line = Art(b, Content, "Path " + (i + 1), "path", Mathf.Min(x1, x2) - 25, Y(i + 1) - 10,
                    Mathf.Abs(x2 - x1) + 50, Y(i) - Y(i + 1) + 20);
                if (x2 < x1)
                {
                    var rect = line.rectTransform;
                    rect.anchoredPosition += new Vector2(rect.rect.width, 0);
                    rect.localScale = new Vector3(-1, 1, 1);
                }
            }

            var buttons = new Button[10];
            var stones = new Image[10];
            var glows = new Image[10];
            var names = new Text[10];
            var states = new Text[10];
            var flags = new Text[10];
            for (int i = 0; i < FloorX.Length; i++)
            {
                string node = "Floor " + (i + 1), path = Content + "/" + node;
                var hit = b.ImageNode(Content, node, FloorX[i] - 14 - 49, Y(i) - 42, 98, 84, Color.clear, true);
                buttons[i] = hit.gameObject.AddComponent<Button>();
                buttons[i].targetGraphic = hit;
                buttons[i].transition = Selectable.Transition.None;
                glows[i] = Art(b, path, "Selected Ring", "current", 0, -4, 98, 93);
                glows[i].gameObject.SetActive(false);
                stones[i] = Art(b, path, "Stone Inscription", "stone", 8, 4, 82, 73);
                states[i] = Label(b, path, "Floor State", 97, 42, 100, 28, "", 19, Ink);
                names[i] = Label(b, path, "Floor Label", 97, 13, 103, 29, "", 24, Ink);
                names[i].resizeTextMinSize = 17;
                if (i >= 5) { FloorTextEdge(states[i]); FloorTextEdge(names[i]); }
                var flag = Art(b, path, "Current Flag", "current-flag", i == 2 ? 173 : 66, i == 2 ? 8 : -7, 54, 35);
                flags[i] = Label(b, path + "/Current Flag", "Flag Label", 7, 0, 41, 26, "当前", 15, Ivory, TextAnchor.MiddleCenter);
                flag.gameObject.SetActive(false);
            }
            SetArray(s, "floorButtons", buttons);
            SetArray(s, "floorPlates", stones);
            SetArray(s, "floorGlows", glows);
            SetArray(s, "floorLabels", names);
            SetArray(s, "floorStates", states);
            SetArray(s, "floorTargets", flags);
            Set(s, "floorStone", Skin("stone"));
            Set(s, "floorCleared", Skin("cleared"));
            Set(s, "floorLocked", Skin("locked"));
            Set(s, "floorBoss", Skin("boss"));
            Label(b, "", "Tower Climb Hint", 420, 733, 212, 39, "⌃ 滑动浏览楼层 ⌃", 22, Ink, TextAnchor.MiddleCenter);
        }

        static void BuildSegment(UiPrefabBuilder b, SerializedObject s)
        {
            b.Node("", Segment, 0, 786, 720, 62);
            Art(b, Segment, "Tab Connector", "title", 230, 25, 261, 16);
            Set(s, "previousButton", Button(b, Segment, "Tower Previous Segment", "tab-inactive", 105, 10, 140, 43, "‹ 上一段", 22, Ink, out var previous));
            Set(s, "previousLabel", previous);
            Art(b, Segment, "Current Segment Plate", "tab", 282, 10, 156, 43);
            Set(s, "segmentLabel", Label(b, Segment, "Tower Segment Label", 294, 14, 132, 34, "", 24, Ivory, TextAnchor.MiddleCenter));
            Set(s, "nextButton", Button(b, Segment, "Tower Next Segment", "tab-inactive", 475, 10, 141, 43, "下一段 ›", 22, Ink, out var next));
            Set(s, "nextLabel", next);
        }

        static void BuildDetail(UiPrefabBuilder b, SerializedObject s)
        {
            b.Node("", Detail, 0, 856, 720, 423);
            Art(b, Detail, "Parchment", "detail", 18, 13, 684, 257);
            Art(b, Detail, "Detail Title Plate", "detail-title", 198, 0, 328, 44);
            Set(s, "floorTitle", Label(b, Detail, "Tower Selection Title", 215, 3, 294, 37, "", 27, Ink, TextAnchor.MiddleCenter));
            var portrait = b.ImageNode(Detail, "Tower Enemy Portrait", 34, 40, 154, 174, Color.white);
            portrait.preserveAspect = true;
            Set(s, "enemyPortrait", portrait);
            Set(s, "enemyName", Label(b, Detail, "Tower Enemy Name", 208, 49, 463, 40, "", 25, Ink));

            const string rewardWell = Detail + "/Reward Well";
            Set(s, "rewardWell", b.ImageNode(Detail, "Reward Well", 205, 106, 473, 118, new Color(.35f, .28f, .17f, .09f)).gameObject);
            Rule(b, rewardWell, "Reward Row Rule", 9, 62, 456, 1);
            Rule(b, rewardWell, "Reward Column Rule 1", 163, 12, 1, 96);
            Rule(b, rewardWell, "Reward Column Rule 2", 318, 12, 1, 96);
            Art(b, Detail, "Reward Caption Plate", "target", 208, 91, 124, 28);
            Set(s, "rewardCaption", Label(b, Detail, "Tower Reward Caption", 216, 94, 106, 23, "", 17, Gold, TextAnchor.MiddleCenter));
            var icons = new Image[6];
            var rewards = new Text[6];
            for (int i = 0; i < icons.Length; i++)
            {
                string key = "Tower Reward Slot " + i;
                b.Node(rewardWell, key, 14 + i % 3 * 155, 15 + i / 3 * 48, 147, 43);
                icons[i] = b.ImageNode(rewardWell + "/" + key, "Tower Reward Icon " + i, 0, 4, 35, 35, Color.white);
                icons[i].preserveAspect = true;
                rewards[i] = Label(b, rewardWell + "/" + key, "Tower Reward Value " + i, 39, 4, 107, 35, "", 17, Ink);
                rewards[i].resizeTextMinSize = 13;
            }
            SetArray(s, "rewardIcons", icons);
            SetArray(s, "rewardLabels", rewards);
            Rule(b, Detail, "Notice Rule Left", 207, 244, 55, 1);
            Rule(b, Detail, "Notice Rule Right", 620, 244, 55, 1);
            Set(s, "conditionText", Label(b, Detail, "Tower Condition", 260, 229, 362, 31, "", 19, Ink, TextAnchor.MiddleCenter));
            Set(s, "challengeButton", Button(b, Detail, "Tower Challenge", "primary", 167.5f, 294, 385, 73, "", 36, ButtonInk, out var challenge));
            Set(s, "challengeLabel", challenge);
        }

        static Button Button(UiPrefabBuilder b, string parent, string name, string key, float x, float y, float w, float h,
            string caption, int size, Color ink, out Text text)
        {
            float pad = Mathf.Max(0f, (52 - h) * .5f);
            var hit = b.ImageNode(parent, name, x, y - pad, w, h + 2 * pad, Color.clear, true);
            var button = hit.gameObject.AddComponent<Button>();
            var path = parent + "/" + name;
            button.targetGraphic = Art(b, path, "Frame", key, 0, pad, w, h);
            var colors = button.colors;
            colors.highlightedColor = new Color(.97f, 1f, .96f);
            colors.pressedColor = new Color(.91f, .98f, .88f);
            colors.disabledColor = new Color(.68f, .72f, .70f, .80f);
            button.colors = colors;
            float inset = w > 190 ? 22 : 13;
            text = Label(b, path, "Label", inset, pad + 4, w - 2 * inset, h - 8, caption, size, ink, TextAnchor.MiddleCenter);
            return button;
        }

        static Text Label(UiPrefabBuilder b, string parent, string name, float x, float y, float w, float h,
            string caption, int size, Color ink, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var text = b.TextNode(parent, name, x, y, w, h, caption, size, ink, align);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Min(size, 15);
            text.resizeTextMaxSize = size;
            return text;
        }

        static void FloorTextEdge(Text text)
        {
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(.93f, .95f, .93f, .82f);
            outline.effectDistance = new Vector2(.75f, -.75f);
        }

        static void Rule(UiPrefabBuilder b, string parent, string name, float x, float y, float w, float h) =>
            b.ImageNode(parent, name, x, y, w, h, new Color(.49f, .39f, .23f, .32f));

        static Image Art(UiPrefabBuilder b, string parent, string name, string key, float x, float y, float w, float h)
        {
            var sprite = Skin(key);
            var bounds = VisiblePixels(key);
            if (bounds.width > 0)
            {
                float sx = w / bounds.width, sy = h / bounds.height;
                x -= bounds.x * sx;
                y -= bounds.y * sy;
                w = sprite.rect.width * sx;
                h = sprite.rect.height * sy;
            }
            var image = b.ImageNode(parent, name, x, y, w, h, Color.white);
            image.sprite = sprite;
            return image;
        }

        // Final cutouts include transparent bleed. Place the modeled visible outline at the concept coordinates.
        static Rect VisiblePixels(string key)
        {
            switch (key)
            {
                case "back": return new Rect(8, 4, 207, 67);
                case "title": return new Rect(8, 5, 415, 36);
                case "target": return new Rect(4, 3, 232, 55);
                case "tab": return new Rect(4, 3, 216, 68);
                case "tab-inactive": return new Rect(6, 4, 213, 60);
                case "detail": return new Rect(4, 3, 504, 198);
                case "detail-title": return new Rect(3, 5, 226, 58);
                case "secondary": return new Rect(6, 3, 251, 77);
                case "primary": return new Rect(8, 6, 399, 88);
                default: return Rect.zero;
            }
        }

        static Sprite Skin(string key)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SkinFolder + key + ".png");
            if (!sprite) throw new System.InvalidOperationException("Missing Tower sprite: " + SkinFolder + key + ".png");
            return sprite;
        }

        static void Set(SerializedObject bindings, string field, Object value) =>
            bindings.FindProperty(field).objectReferenceValue = value;

        static void SetArray<T>(SerializedObject bindings, string field, T[] values) where T : Object
        {
            var property = bindings.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
