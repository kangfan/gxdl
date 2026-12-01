using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    [InitializeOnLoad]
    public static class BattleHudPrefabSource
    {
        public const string PrefabPath = "Assets/Resources/" + UiScreens.BattleHud + ".prefab";
        const string ArtRoot = "Assets/Resources/Game/Guxu/Expansion/UI/";
        const string Lower = "Battle Lower HUD";
        const string Warning = "Battle Warning Row";
        const float DesignScale = 750f / 720f;
        static readonly Color Cream = new Color32(250, 250, 241, 255);
        static readonly Color Gold = new Color32(252, 238, 168, 255);
        static readonly Color PlayerGold = new Color32(255, 248, 192, 255);
        static readonly Color WarningInk = new Color32(250, 239, 204, 255);
        static readonly Color Dark = new Color(.03f, .12f, .16f);

        static BattleHudPrefabSource() => ScreenPrefabKit.Register("BattleHud", Build);

        [MenuItem("Gxdl/UI/生成/战斗 HUD", priority = 303)]
        public static void Generate() => Build();

        public static string Build()
        {
            using (var b = new UiPrefabBuilder("BattleHudView", new Vector2(750f, 1334f)))
            {
                AnchorUtility.Apply(b.Root, AnchorPreset.Stretch, Vector2.zero, Vector2.zero);
                var bindings = new SerializedObject(b.Root.gameObject.AddComponent<BattleHudView>());
                BuildTop(b, bindings);
                BuildLower(b, bindings);
                bindings.ApplyModifiedPropertiesWithoutUndo();
                if (!b.Root.GetComponent<BattleHudView>().IsComplete)
                    throw new System.InvalidOperationException("Incomplete dungeon battle HUD bindings");
                return b.Save(PrefabPath);
            }
        }

        static void BuildTop(UiPrefabBuilder b, SerializedObject view)
        {
            var leftFlourish = ImageNode(b, "", "Battle Title Flourish Left", 179, 27, 82, 27, Color.white);
            var rightFlourish = ImageNode(b, "", "Battle Title Flourish Right", 459, 27, 82, 27, Color.white);
            rightFlourish.rectTransform.pivot = new Vector2(.5f, .5f);
            rightFlourish.rectTransform.anchoredPosition = new Vector2(D(500), -D(40.5f));
            rightFlourish.rectTransform.localScale = new Vector3(-1, 1, 1);
            Bind(view, "leftFlourish", leftFlourish);
            Bind(view, "rightFlourish", rightFlourish);
            Paint(b, "", "Battle Title Plate", "title", 256, 20, 208, 43);
            Bind(view, "region", Label(b, "", "Battle Region", 275, 21, 170, 40, "", 27, Gold, TextAnchor.MiddleCenter));
            var exit = Action(b, "", "退出挑战", 15, 0, 134, 85);
            exit.targetGraphic = Paint(b, "退出挑战", "Button Art", "action", 7, 21, 119, 42);
            Bind(view, "exit", exit);
            Label(b, "退出挑战", "Label", 14, 22, 106, 39, "‹ 退出", 21, Cream, TextAnchor.MiddleCenter);
            var speed = Action(b, "", "Battle Speed", 571, 0, 136, 85);
            speed.targetGraphic = Paint(b, "Battle Speed", "Button Art", "action", 9, 21, 118, 42);
            Bind(view, "speed", speed);
            Bind(view, "speedLabel", Label(b, "Battle Speed", "Label", 14, 22, 108, 39, "", 21, Cream, TextAnchor.MiddleCenter));

            Paint(b, "", "Battle Enemy Backing", "status", 28, 87, 664, 126);
            Bind(view, "enemyPortrait", Portrait(b, "", "Battle Enemy Portrait", 47, 106, 87, new Color32(249, 240, 211, 255)));
            Rule(b, "", "Enemy Portrait Divider", 156, 107, .7f, 74);
            Bind(view, "enemyName", Label(b, "", "Battle Enemy Name", 187, 98, 187, 41, "", 30, Gold));
            HealthLabel(b, view, "", "Enemy", "enemy", 378, 105, 284);
            HealthTrack(b, view, "", "Enemy", "enemy", "enemy-fill", 182, 145, 483, 18);
            Shield(b, view, "", "Enemy", "enemy", 161, 177, 277, 182, 123, 13);
            Rule(b, "", "Enemy Progress Divider", 421, 179, .7f, 18);
            Rule(b, "", "Enemy Wave Divider", 574, 179, .7f, 18);
            Bind(view, "round", Label(b, "", "Battle Round", 434, 170, 128, 33, "", 19, Cream, TextAnchor.MiddleCenter));
            Bind(view, "wave", Label(b, "", "Battle Wave", 585, 170, 92, 33, "", 19, Cream, TextAnchor.MiddleCenter));
            Bind(view, "enemyStatus", Label(b, "", "Enemy Combat Status", 185, 194, 478, 18, "", 14, Cream));

            Bind(view, "ordinaryEvent", Label(b, "", "Battle Event", 40, 225, 640, 44, "", 20, Cream, TextAnchor.MiddleCenter));
            var warning = Place(b, "", Warning, 51, 228, 618, 39);
            Paint(b, Warning, "Battle Warning Art", "warning", 0, 0, 618, 39);
            Label(b, Warning, "Warning Diamond", 151, 0, 32, 39, "◆", 27, new Color32(251, 169, 74, 255), TextAnchor.MiddleCenter);
            Label(b, Warning, "Warning Exclamation", 151, 0, 32, 39, "!", 18, new Color32(115, 67, 35, 255), TextAnchor.MiddleCenter);
            Bind(view, "warning", Label(b, Warning, "Boss Warning", 185, 0, 298, 39, "", 24, WarningInk, TextAnchor.MiddleCenter));
            Bind(view, "warningRow", warning.gameObject);
            warning.gameObject.SetActive(false);
        }

        static void BuildLower(UiPrefabBuilder b, SerializedObject view)
        {
            b.AnchoredNode("", Lower, AnchorPreset.BottomLeft, new Vector2(750f, D(280)), Vector2.zero);
            Paint(b, Lower, "Battle Controls Backing", "controls", 17, 1, 686, 252);
            Bind(view, "playerPortrait", Portrait(b, Lower, "Battle Player Portrait", 43, 26, 69, Dark));
            Label(b, Lower, "Battle Player Name", 134, 23, 100, 33, "寻墟者", 25, PlayerGold);
            Rule(b, Lower, "Player Portrait Divider", 235, 30, .7f, 57);
            HealthLabel(b, view, Lower, "Player", "player", 255, 24, 160);
            HealthTrack(b, view, Lower, "Player", "player", "player-fill", 418, 34, 253, 16);
            Shield(b, view, Lower, "Player", "player", 256, 63, 367, 68, 255, 14);
            Bind(view, "playerStatus", Label(b, Lower, "Player Combat Status", 253, 82, 415, 17, "", 14, Cream));
            Rule(b, Lower, "Vitals Separator", 40, 99, 640, .7f);

            string skill = Lower + "/Cast Skill";
            Bind(view, "skill", Action(b, Lower, "Cast Skill", 103, 101, 307, 101, false));
            Paint(b, skill, "Skill Seal Art", "skill-ring", 12, 4, 95, 94);
            var ring = Paint(b, skill, "Skill Cooldown Ring", "skill-ring", 12, 4, 95, 94);
            ring.color = new Color32(169, 222, 239, 255);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = 2;
            ring.fillClockwise = false;
            ring.enabled = false;
            Bind(view, "cooldownRing", ring);
            var icon = ImageNode(b, skill, "Battle Skill Icon", 28, 19, 59, 62, Color.white);
            icon.preserveAspect = true;
            Bind(view, "skillIcon", icon);
            Bind(view, "skillName", Label(b, skill, "Battle Skill Name", 134, 9, 165, 43, "", 29, Gold));
            Bind(view, "skillState", Label(b, skill, "Battle Skill State", 160, 52, 130, 34, "", 21, Cream));

            const string automatic = Lower + "/Auto Skill";
            Bind(view, "autoSkill", Action(b, Lower, "Auto Skill", 449, 106, 220, 91, false));
            Rule(b, Lower, "Skill Separator", 432, 120, .8f, 52);
            const string home = ArtRoot + "HomeReskin/Formal/formal-toggle-";
            Bind(view, "toggleOn", Load(home + "track-on.png"));
            Bind(view, "toggleOff", Load(home + "track-off.png"));
            var toggleTrack = ImageNode(b, automatic, "Toggle Track", 135, 27, 60, 22, Color.white);
            var knob = ImageNode(b, automatic, "Toggle Thumb", 137, 28, 20, 20, Color.white);
            knob.sprite = Load(home + "thumb.png");
            Bind(view, "toggleTrack", toggleTrack);
            Bind(view, "toggleThumb", knob.rectTransform);
            Label(b, automatic, "Toggle Caption", 25, 17, 106, 42, "自动技能", 23, Cream);

            Rule(b, Lower, "Statistics Separator", 40, 204, 640, .7f);
            Rule(b, Lower, "Output Separator", 269, 215, .7f, 19);
            Rule(b, Lower, "Damage Separator", 452, 215, .7f, 19);
            var statPositions = new[] { 91f, 272f, 454f };
            var statNames = new[] { "Battle Damage Done", "Battle Damage Taken", "Battle Healing Done" };
            var statFields = new[] { "damageDone", "damageTaken", "healingDone" };
            for (int i = 0; i < statNames.Length; i++)
                Bind(view, statFields[i], Label(b, Lower, statNames[i], statPositions[i], 205, 176, 38, "", 22, Cream, TextAnchor.MiddleCenter));
        }

        static void HealthLabel(UiPrefabBuilder b, SerializedObject view, string parent, string title, string id, float x, float y, float width)
        {
            bool player = id == "player";
            float valueStart = player ? 52 : 57;
            Label(b, parent, title + " Health Caption", x, y, valueStart, 33, "生命", 21, Cream);
            var value = Label(b, parent, title + " Health Value", x + valueStart, y, width - valueStart, 33, "", 21, Cream);
            value.resizeTextMinSize = Mathf.RoundToInt(D(12));
            Bind(view, id + "Health", value);
        }

        static void HealthTrack(UiPrefabBuilder b, SerializedObject view, string parent, string title, string id,
            string fill, float x, float y, float width, float height)
        {
            Paint(b, parent, title + " Health Track", "track", x, y, width, height);
            Bind(view, id + "HealthBar", Fill(b, parent, title + " Health Bar", fill, x + 3, y + 3, width - 6, height - 6));
        }

        static void Shield(UiPrefabBuilder b, SerializedObject view, string parent, string title, string id,
            float iconX, float iconY, float trackX, float trackY, float trackWidth, float trackHeight)
        {
            var icon = ImageNode(b, parent, title + " Shield Icon", iconX - 2f, iconY - 1f, 24f, 24f, Color.white);
            icon.preserveAspect = true;
            Bind(view, id + "ShieldIcon", icon);
            float textStart = iconX + (id == "player" ? 29 : 26);
            Bind(view, id + "Shield", Label(b, parent, title + " Shield Value", textStart, iconY - 5, trackX - textStart - 5, 32, "", 20, Cream));
            Paint(b, parent, title + " Shield Track", "track", trackX, trackY, trackWidth, trackHeight);
            Bind(view, id + "ShieldBar", Fill(b, parent, title + " Shield Bar", "shield-fill", trackX + 2, trackY + 2, trackWidth - 4, trackHeight - 4));
        }

        static Image Paint(UiPrefabBuilder b, string parent, string name, string key, float x, float y, float width, float height)
        {
            var area = SpriteCoverage(key);
            float drawnWidth = width / area.width;
            float drawnHeight = height / area.height;
            var image = ImageNode(b, parent, name, x - area.x * drawnWidth, y - area.y * drawnHeight, drawnWidth, drawnHeight, Color.white);
            image.sprite = Load(ArtRoot + "DungeonCombatRedesign/dungeon-hud-" + key + ".png");
            return image;
        }

        // Reference positions describe visible alpha edges. Coverage is measured from the verified final PNGs at alpha >= 128.
        static Rect SpriteCoverage(string key)
        {
            switch (key)
            {
                case "action": return Coverage(256, 64, 35, 3, 222, 61);
                case "controls": return Coverage(512, 192, 2, 8, 510, 183);
                case "enemy-fill": return Coverage(256, 16, 1, 3, 255, 13);
                case "player-fill": return Coverage(256, 16, 1, 2, 255, 13);
                case "shield-fill": return Coverage(256, 12, 1, 2, 255, 9);
                case "skill-ring": return Coverage(128, 128, 3, 5, 124, 121);
                case "status": return Coverage(512, 112, 2, 7, 510, 105);
                case "title": return Coverage(384, 64, 15, 2, 369, 62);
                case "track": return Coverage(256, 24, 1, 6, 255, 18);
                case "warning": return Coverage(384, 54, 14, 11, 370, 44);
                default: throw new System.InvalidOperationException("Missing visible bounds for " + key);
            }
        }

        static Rect Coverage(float w, float h, float left, float top, float right, float bottom)
            => Rect.MinMaxRect(left / w, top / h, right / w, bottom / h);

        static Image Fill(UiPrefabBuilder b, string parent, string name, string key, float x, float y, float width, float height)
        {
            var image = Paint(b, parent, name, key, x, y, width, height);
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = 0;
            return image;
        }

        static Image Portrait(UiPrefabBuilder b, string parent, string name, float x, float y, float size, Color background)
        {
            string prefix = parent.Length == 0 ? "" : parent + "/";
            var rim = Place(b, parent, name + " Rim", x - 2, y - 2, size + 4, size + 4).gameObject.AddComponent<GuxuPortraitDisc>();
            rim.color = Gold;
            rim.raycastTarget = false;
            var mask = Place(b, parent, name + " Mask", x, y, size, size).gameObject.AddComponent<GuxuPortraitDisc>();
            mask.color = background;
            mask.raycastTarget = false;
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var image = ImageNode(b, prefix + name + " Mask", name, 2, 2, size - 4, size - 4, Color.white);
            image.preserveAspect = true;
            return image;
        }

        static Text Label(UiPrefabBuilder b, string parent, string name, float x, float y, float width, float height,
            string value, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var text = b.TextNode(parent, name, D(x), D(y), D(width), D(height), value, Mathf.RoundToInt(D(size)), color, align);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(11, Mathf.RoundToInt(D(size * .72f)));
            text.resizeTextMaxSize = text.fontSize;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(.035f, .09f, .105f, .66f);
            outline.effectDistance = new Vector2(.55f, -.55f);
            return text;
        }

        static void Rule(UiPrefabBuilder b, string parent, string name, float x, float y, float width, float height)
            => ImageNode(b, parent, name, x, y, width, height, new Color(.87f, .81f, .63f, .56f));

        static Button Action(UiPrefabBuilder b, string parent, string name, float x, float y, float width, float height, bool decorated = true)
        {
            var hit = ImageNode(b, parent, name, x, y, width, height, Color.clear, true);
            var button = hit.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            if (!decorated)
            {
                button.transition = Selectable.Transition.None;
            }
            var colors = button.colors;
            colors.disabledColor = new Color(.64f, .72f, .73f, .85f);
            button.colors = colors;
            return button;
        }

        static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path)
            ?? throw new System.InvalidOperationException("Missing dungeon HUD sprite " + path);

        static void Bind(SerializedObject view, string field, Object value)
            => view.FindProperty(field).objectReferenceValue = value;

        static float D(float referencePixels) => referencePixels * DesignScale;
        static RectTransform Place(UiPrefabBuilder b, string parent, string name, float x, float y, float width, float height)
            => b.Node(parent, name, D(x), D(y), D(width), D(height));
        static Image ImageNode(UiPrefabBuilder b, string parent, string name, float x, float y, float width, float height, Color tint, bool hit = false)
            => b.ImageNode(parent, name, D(x), D(y), D(width), D(height), tint, hit);
    }
}
