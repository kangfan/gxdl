using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    /// <summary>
    /// 战前准备 prefab 生成器（批次 batchc-20261126 C0 换皮）。
    /// 720×1280 设计口径；切片按原生尺寸摆放、绝不缩放（specs §0.1），
    /// 技能卡 654×119 原生宽 → 单列四行重排；面板 prep-modal-panel 九宫格纵向拉伸。
    /// 节点名 = Bind 契约，重皮不改名；新增子节点仅 Card/Toggle 两个两态底图挂点。
    /// 未使用的 C0 切片：prep-power-plate / prep-chip / prep-assess-line（原生尺寸累计
    /// 超出 1280 高度预算，对应信息改实时文本行呈现，偏差已记录交设计师复核）。
    /// </summary>
    [InitializeOnLoad]
    public static class BattlePrepPrefabSource
    {
        public const string PrefabPath = "Assets/Resources/" + UiScreens.BattlePrep + ".prefab";

        const string SkinPath = "Assets/Resources/Game/Guxu/Expansion/UI/";

        // 羊皮面板上的墨色系（对照概念稿采样）。
        static readonly Color Ink = new Color(0.29f, 0.23f, 0.18f);
        static readonly Color InkSoft = new Color(0.38f, 0.32f, 0.26f);
        static readonly Color TitleInk = new Color(0.49f, 0.27f, 0.04f);
        static readonly Color PowerInk = new Color(0.12f, 0.36f, 0.32f);
        static readonly Color Cream = ScreenPrefabKit.Cream;

        static BattlePrepPrefabSource()
        {
            ScreenPrefabKit.Register("BattlePrep", Build);
        }

        [MenuItem("Gxdl/UI/生成/战前准备", priority = 302)]
        public static void Generate()
        {
            var path = Build();
            if (path != null) EditorUtility.DisplayDialog("生成完成", "已生成\n" + path, "确定");
        }

        static Sprite Skin(string key) => AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + key + ".png");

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
            using (var builder = new UiPrefabBuilder("BattlePrepView",
                new Vector2(UiRootLayout.DesignWidth, UiRootLayout.DesignHeight)))
            {
                var root = builder.Root;
                AnchorUtility.Apply(root, AnchorPreset.Stretch, Vector2.zero, Vector2.zero);
                ScreenPrefabKit.AddRootComponents(root);

                // 整屏遮罩：阻断背后的章节界面点击，换分辨率时铺满。
                var shade = builder.AnchoredNode("", "Prep Shade", AnchorPreset.Stretch, Vector2.zero);
                var shadeImage = shade.gameObject.AddComponent<Image>();
                shadeImage.color = new Color(0.025f, 0.075f, 0.10f, 0.74f);
                shadeImage.raycastTarget = true;
                shadeImage.gameObject.AddComponent<UiViewportBackground>();

                BuildHeader(builder);
                BuildPanel(builder);
                BuildFooter(builder);

                var path = builder.Save(PrefabPath);
                AssetDatabase.SaveAssets();
                if (path != null) Bind(path);
                return path;
            }
        }

        static void BuildHeader(UiPrefabBuilder builder)
        {
            // 标题牌（复用 prep-title 540×111）+ 圆形关闭钮（prep-btn-close 113×112 原生）。
            SkinImage(builder, "", "Title Plaque", 58f, 8f, 540f, 111f, "prep-title");
            var stage = builder.TextNode("Title Plaque", "Prep Stage", 20f, 24f, 500f, 62f, string.Empty, 34,
                TitleInk, TextAnchor.MiddleCenter);
            Fit(stage);

            // 关闭钮换家族暖金钮 close.png（88×98 原生；R7：红钮偏离青玉/暖金家族）。
            SkinImage(builder, "", "Prep Close", 606f, 15f, 88f, 98f, "close", raycast: true)
                .gameObject.AddComponent<Button>();
        }

        static void BuildPanel(UiPrefabBuilder builder)
        {
            // 主面板：原生 670×952，九宫格纵向拉伸到 1160（拉伸区属布局适配惯例）。
            SkinImage(builder, "", "Prep Panel", 25f, 108f, 670f, 1160f, "prep-modal-panel");

            var guardian = builder.TextNode("", "Prep Guardian", 60f, 120f, 600f, 42f, string.Empty, 34, Ink,
                TextAnchor.MiddleCenter);
            Fit(guardian);

            // 敌方特性一行：标签 + 机制描述（R1：移除无精灵深色占位块，效果图口径为纯文字）。
            builder.TextNode("", "Prep Trait Label", 52f, 164f, 110f, 32f, "敌方特性", 20, InkSoft);
            var mechanic = builder.TextNode("", "Prep Mechanic", 168f, 164f, 498f, 32f, string.Empty, 20, Ink,
                TextAnchor.MiddleLeft);
            Fit(mechanic);

            // 三维横幅（prep-stat-bar 652×110 原生，深青底）：三栏数值米白；x 从 100 起
            // 避开卷轴左端装饰（R2：攻击力首字不再压卷轴端）。
            SkinImage(builder, "", "Prep Stat Bar", 34f, 204f, 652f, 110f, "prep-stat-bar");
            Fit(builder.TextNode("", "Prep Enemy Attack", 100f, 236f, 170f, 40f, string.Empty, 24, Cream));
            Fit(builder.TextNode("", "Prep Enemy HP", 285f, 236f, 170f, 40f, string.Empty, 24, Cream));
            Fit(builder.TextNode("", "Prep Enemy Defense", 470f, 236f, 190f, 40f, string.Empty, 24, Cream));
            Fit(builder.TextNode("", "Prep Wave", 100f, 282f, 560f, 24f, string.Empty, 16,
                new Color(0.85f, 0.82f, 0.72f), TextAnchor.MiddleCenter));

            // 首通奖励：标题 + 次数上限 + 单行五槽（图标 72 + 名称）；内文左边距 52（R2）。
            Fit(builder.TextNode("", "Prep Reward Title", 52f, 320f, 180f, 30f, string.Empty, 22, TitleInk,
                TextAnchor.MiddleLeft));
            Fit(builder.TextNode("", "Prep Reward Limit", 400f, 320f, 268f, 30f, string.Empty, 20, Ink,
                TextAnchor.MiddleRight));
            for (var i = 0; i < 6; i++)
            {
                var x = 58f + i * 122f;
                var slot = builder.Node("", "Prep Reward Slot " + i, x, 354f, 116f, 106f);
                builder.ImageNode("Prep Reward Slot " + i, "Icon", 22f, 0f, 72f, 72f, Color.white).raycastTarget = false;
                var label = builder.TextNode("Prep Reward Slot " + i, "Label", -2f, 74f, 120f, 30f, string.Empty, 18,
                    Ink, TextAnchor.MiddleCenter);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                slot.gameObject.SetActive(false);
            }

            var none = builder.TextNode("", "Prep No Reward", 60f, 380f, 600f, 42f, "本层首通奖励已领取", 22, Ink,
                TextAnchor.MiddleCenter);
            Fit(none);

            BuildSkills(builder);
            BuildAssessment(builder);
        }

        static void BuildSkills(UiPrefabBuilder builder)
        {
            builder.TextNode("", "Prep Skill Heading", 52f, 466f, 110f, 30f, "出战技能", 22, TitleInk,
                TextAnchor.MiddleLeft);
            var hint = builder.TextNode("", "Prep Skill Hint", 168f, 466f, 500f, 30f, "天赋、装备词条与灵玉自动生效。",
                18, InkSoft, TextAnchor.MiddleLeft);
            Fit(hint);

            // 技能卡 654×119 原生宽 → 720 宽下单列四行（不得缩放，批次硬约束）。
            // 两态底图 prep-skill-card / prep-skill-card-active 由 SetSkill 运行时切换。
            for (var i = 0; i < 4; i++)
            {
                var y = 500f + i * 119f;
                var card = builder.Node("", "Skill Choice " + i, 33f, y, 654f, 119f);
                var cardImage = card.gameObject.AddComponent<Image>();
                cardImage.sprite = Skin(i == 0 ? "prep-skill-card-active" : "prep-skill-card");
                cardImage.enabled = cardImage.sprite != null;
                cardImage.raycastTarget = true;
                var button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = cardImage;

                var icon = builder.ImageNode("Skill Choice " + i, "Icon", 30f, 14f, 90f, 90f, Color.white);
                icon.raycastTarget = false;
                var skillSprite = Skin("prep-skill-" + (i + 1));
                if (skillSprite != null) { icon.sprite = skillSprite; icon.preserveAspect = true; }

                var name = builder.TextNode("Skill Choice " + i, "Name", 124f, 22f, 320f, 76f, string.Empty, 30,
                    Cream, TextAnchor.MiddleLeft);
                Fit(name);

                // 选中标记（契约节点 Selected 保留但不再自绘圆徽：active 底图自带绶带✓，
                // R7 去重——此前圆徽与绶带角标双✓重复）。
                var check = builder.Node("Skill Choice " + i, "Selected", 592f, 8f, 44f, 44f);
                check.gameObject.SetActive(i == 0);
            }

            var detail = builder.TextNode("", "Prep Skill Detail", 52f, 980f, 616f, 26f, string.Empty, 18, Ink,
                TextAnchor.MiddleCenter);
            Fit(detail);

            // 自动释放开关（Bind：Prep Auto Skill / Label；新增 Toggle 子节点绑两态底图）。
            var mode = builder.Node("", "Prep Auto Skill", 34f, 1008f, 620f, 75f);
            var modeImage = mode.gameObject.AddComponent<Image>();
            modeImage.color = Color.clear;
            modeImage.raycastTarget = true;
            mode.gameObject.AddComponent<Button>().targetGraphic = modeImage;
            var toggle = builder.ImageNode("Prep Auto Skill", "Toggle", 0f, 0f, 185f, 75f, Color.white);
            toggle.sprite = Skin("prep-toggle-off");
            toggle.enabled = toggle.sprite != null;
            toggle.raycastTarget = false;
            var modeText = builder.TextNode("Prep Auto Skill", "Label", 200f, 0f, 420f, 75f, string.Empty, 21, Ink,
                TextAnchor.MiddleLeft);
            Fit(modeText);
        }

        static void BuildAssessment(UiPrefabBuilder builder)
        {
            // 战力行改实时文本（prep-power-plate 原生 107 高放不下，偏差记录）；左边距 52（R2）。
            builder.TextNode("", "Prep Power Label", 52f, 1089f, 130f, 40f, "基础战力", 22, InkSoft,
                TextAnchor.MiddleLeft);
            Fit(builder.TextNode("", "Prep Power", 187f, 1085f, 308f, 44f, string.Empty, 36, PowerInk,
                TextAnchor.MiddleLeft));

            // 三条战斗属性一行（prep-chip 原生尺寸放不下，改文本行，偏差记录）。
            Fit(builder.TextNode("", "Prep Critical", 52f, 1133f, 200f, 28f, string.Empty, 19, Ink,
                TextAnchor.MiddleLeft));
            Fit(builder.TextNode("", "Prep Combo", 262f, 1133f, 200f, 28f, string.Empty, 19, Ink,
                TextAnchor.MiddleLeft));
            Fit(builder.TextNode("", "Prep Counter", 472f, 1133f, 212f, 28f, string.Empty, 19, Ink,
                TextAnchor.MiddleLeft));

            // 校验行 + 条件说明同行两段（prep-assess-line 原生尺寸放不下，偏差记录）。
            Fit(builder.TextNode("", "Prep Assessment", 52f, 1163f, 310f, 24f, string.Empty, 17, Ink,
                TextAnchor.MiddleLeft));
            Fit(builder.TextNode("", "Prep Assessment Conditions", 366f, 1163f, 320f, 24f,
                "当前配装 / 自动释放抽样估计，手动时机影响结果", 13, InkSoft, TextAnchor.MiddleLeft));
        }

        static void BuildFooter(UiPrefabBuilder builder)
        {
            // 双按钮：复用既有 prep-btn-teal（305×69）/ prep-btn-gold（320×72）原生尺寸。
            var growth = builder.Node("", "Prep Growth", 37f, 1191f, 305f, 69f);
            var growthImage = growth.gameObject.AddComponent<Image>();
            growthImage.sprite = Skin("prep-btn-teal");
            growthImage.enabled = growthImage.sprite != null;
            growthImage.raycastTarget = true;
            growth.gameObject.AddComponent<Button>().targetGraphic = growthImage;
            builder.TextNode("Prep Growth", "Label", 0f, 0f, 305f, 69f, "调整养成", 26, Cream, TextAnchor.MiddleCenter);

            var challenge = builder.Node("", "Ruins Challenge", 378f, 1191f, 320f, 72f);
            var challengeImage = challenge.gameObject.AddComponent<Image>();
            challengeImage.sprite = Skin("prep-btn-gold");
            challengeImage.enabled = challengeImage.sprite != null;
            challengeImage.raycastTarget = true;
            challenge.gameObject.AddComponent<Button>().targetGraphic = challengeImage;
            var challengeLabel = builder.TextNode("Ruins Challenge", "Challenge Caption", 0f, 0f, 320f, 72f,
                "开始挑战", 26, new Color(0.18f, 0.09f, 0.02f), TextAnchor.MiddleCenter);
            Fit(challengeLabel);

            // 不可挑战时的压暗层，默认隐藏，由 SetChallenge 控制。
            var block = builder.ImageNode("", "Prep Challenge Block", 388f, 1198f, 300f, 58f,
                new Color(0.03f, 0.06f, 0.08f, 0.35f));
            block.raycastTarget = false;
            block.rectTransform.SetAsLastSibling();
            block.gameObject.SetActive(false);
        }

        /// <summary>原界面统一用 resizeTextForBestFit，prefab 同步保留，长文案不撑破版面。</summary>
        static void Fit(Text text)
        {
            if (text == null) return;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(14, text.fontSize * 2 / 3);
            text.resizeTextMaxSize = text.fontSize;
        }

        static void Bind(string prefabPath)
        {
            var contents = PrefabUtility.LoadPrefabContents(prefabPath);
            if (contents == null) return;
            try
            {
                var view = contents.GetComponent<BattlePrepView>();
                if (view == null) view = contents.AddComponent<BattlePrepView>();

                var so = new SerializedObject(view);
                Set(so, "stageNameText", FindText(contents, "Title Plaque/Prep Stage"));
                Set(so, "closeButton", Get<Button>(contents, "Prep Close"));
                Set(so, "guardianText", FindText(contents, "Prep Guardian"));
                Set(so, "mechanicText", FindText(contents, "Prep Mechanic"));
                Set(so, "waveText", FindText(contents, "Prep Wave"));
                Set(so, "attackText", FindText(contents, "Prep Enemy Attack"));
                Set(so, "hpText", FindText(contents, "Prep Enemy HP"));
                Set(so, "defenseText", FindText(contents, "Prep Enemy Defense"));
                Set(so, "rewardTitleText", FindText(contents, "Prep Reward Title"));
                Set(so, "rewardLimitText", FindText(contents, "Prep Reward Limit"));
                Set(so, "noRewardText", FindText(contents, "Prep No Reward"));
                Set(so, "skillDetailText", FindText(contents, "Prep Skill Detail"));
                Set(so, "autoSkillButton", Get<Button>(contents, "Prep Auto Skill"));
                Set(so, "skillModeText", FindText(contents, "Prep Auto Skill/Label"));
                Set(so, "autoSkillToggle", Get<Image>(contents, "Prep Auto Skill/Toggle"));
                Set(so, "assessmentText", FindText(contents, "Prep Assessment"));
                Set(so, "powerText", FindText(contents, "Prep Power"));
                Set(so, "criticalText", FindText(contents, "Prep Critical"));
                Set(so, "comboText", FindText(contents, "Prep Combo"));
                Set(so, "counterText", FindText(contents, "Prep Counter"));
                Set(so, "growthButton", Get<Button>(contents, "Prep Growth"));
                Set(so, "challengeButton", Get<Button>(contents, "Ruins Challenge"));
                Set(so, "challengeLabel", FindText(contents, "Ruins Challenge/Challenge Caption"));
                Set(so, "challengeBlock", Find(contents, "Prep Challenge Block"));
                Set(so, "skillCardNormal", Skin("prep-skill-card"));
                Set(so, "skillCardActive", Skin("prep-skill-card-active"));
                Set(so, "toggleOnSprite", Skin("prep-toggle-on"));
                Set(so, "toggleOffSprite", Skin("prep-toggle-off"));

                var slots = new System.Collections.Generic.List<GameObject>();
                var icons = new System.Collections.Generic.List<Image>();
                var labels = new System.Collections.Generic.List<Text>();
                var values = new System.Collections.Generic.List<Text>();
                for (var i = 0; i < 6; i++)
                {
                    var path = "Prep Reward Slot " + i;
                    slots.Add(Find(contents, path));
                    icons.Add(Get<Image>(contents, path + "/Icon"));
                    labels.Add(Get<Text>(contents, path + "/Label"));
                    values.Add(Get<Text>(contents, path + "/Label"));
                }
                SetArray(so, "rewardSlots", slots);
                SetArray(so, "rewardIcons", icons);
                SetArray(so, "rewardLabels", labels);
                SetArray(so, "rewardValues", values);

                var buttons = new System.Collections.Generic.List<Button>();
                var cards = new System.Collections.Generic.List<Image>();
                var names = new System.Collections.Generic.List<Text>();
                var skillIcons = new System.Collections.Generic.List<Image>();
                var checks = new System.Collections.Generic.List<GameObject>();
                for (var i = 0; i < 4; i++)
                {
                    var path = "Skill Choice " + i;
                    buttons.Add(Get<Button>(contents, path));
                    cards.Add(Get<Image>(contents, path));
                    names.Add(Get<Text>(contents, path + "/Name"));
                    skillIcons.Add(Get<Image>(contents, path + "/Icon"));
                    var check = Find(contents, path + "/Selected");
                    checks.Add(check != null ? check.gameObject : null);
                }
                SetArray(so, "skillButtons", buttons);
                SetArray(so, "skillCards", cards);
                SetArray(so, "skillNameTexts", names);
                SetArray(so, "skillIcons", skillIcons);
                SetArray(so, "skillChecks", checks);
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[BattlePrep] 已生成并绑定 " + prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        static GameObject Find(GameObject root, string path)
        {
            var node = root.transform.Find(path);
            return node != null ? node.gameObject : null;
        }

        static Text FindText(GameObject root, string path)
        {
            var node = Find(root, path);
            return node != null ? node.GetComponent<Text>() : null;
        }

        /// <summary>按路径取组件；节点或组件缺失时返回 null，绑定阶段只跳过不中断。</summary>
        static T Get<T>(GameObject root, string path) where T : Component
        {
            var node = Find(root, path);
            return node != null ? node.GetComponent<T>() : null;
        }

        static void Set(SerializedObject so, string field, Object value)
        {
            var property = so.FindProperty(field);
            if (property == null || value == null) return;
            property.objectReferenceValue = value;
        }

        static void SetArray<T>(SerializedObject so, string field, System.Collections.Generic.List<T> values) where T : Object
        {
            var property = so.FindProperty(field);
            if (property == null) return;
            property.arraySize = values.Count;
            for (var i = 0; i < values.Count; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
