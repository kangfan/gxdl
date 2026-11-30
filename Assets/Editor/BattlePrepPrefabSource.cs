using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    /// <summary>
    /// 战前准备 prefab 生成器（批次 battle-prep-reskin-20261130 重设计）。
    /// 720×1280 设计口径；2×2 半宽技能卡网格（310×134）、金匾小标题条、战力带，
    /// 对照已裁决概念稿 battleprep-concept-01；Bind 契约节点名与 batchc-20261126 C0 一致。
    /// 三维横幅、羊皮面板、顶部金匾、关闭钮沿用 C0 切片。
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
            var stage = builder.TextNode("Title Plaque", "Prep Stage", 20f, 30f, 500f, 54f, string.Empty, 28,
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

            var guardian = builder.TextNode("", "Prep Guardian", 60f, 150f, 600f, 50f, string.Empty, 34, Ink,
                TextAnchor.MiddleCenter);
            Fit(guardian);

            // 敌方特性一行：标签 + 机制描述。
            builder.TextNode("", "Prep Trait Label", 100f, 208f, 110f, 32f, "敌方特性", 20, InkSoft);
            var mechanic = builder.TextNode("", "Prep Mechanic", 216f, 208f, 450f, 32f, string.Empty, 20, Ink,
                TextAnchor.MiddleLeft);
            Fit(mechanic);

            // 三维横幅（沿用 C0 prep-stat-bar 深青底）；Wave 行概念稿没有，不再生成。
            SkinImage(builder, "", "Prep Stat Bar", 34f, 248f, 652f, 110f, "prep-stat-bar");
            Fit(builder.TextNode("", "Prep Enemy Attack", 100f, 270f, 170f, 40f, string.Empty, 24, Cream));
            Fit(builder.TextNode("", "Prep Enemy HP", 285f, 270f, 170f, 40f, string.Empty, 24, Cream));
            Fit(builder.TextNode("", "Prep Enemy Defense", 470f, 270f, 190f, 40f, string.Empty, 24, Cream));

            // 首通奖励：金匾小标题条 + 次数上限 + 单行槽位。
            SkinImage(builder, "", "Prep Reward Ribbon", 52f, 368f, 260f, 70f, "battle-prep-ribbon");
            Fit(builder.TextNode("Prep Reward Ribbon", "Prep Reward Title", 20f, 10f, 220f, 50f, "首通奖励", 22,
                TitleInk, TextAnchor.MiddleCenter));
            Fit(builder.TextNode("", "Prep Reward Limit", 500f, 382f, 190f, 30f, string.Empty, 20, Ink,
                TextAnchor.MiddleRight));
            for (var i = 0; i < 6; i++)
            {
                var x = 58f + i * 130f;
                var slot = builder.Node("", "Prep Reward Slot " + i, x, 432f, 130f, 104f);
                builder.ImageNode("Prep Reward Slot " + i, "Icon", 20f, 0f, 90f, 78f, Color.white).raycastTarget = false;
                var label = builder.TextNode("Prep Reward Slot " + i, "Label", 0f, 76f, 130f, 26f, string.Empty, 18,
                    Ink, TextAnchor.MiddleCenter);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                slot.gameObject.SetActive(false);
            }

            var none = builder.TextNode("", "Prep No Reward", 60f, 470f, 600f, 42f, "本层首通奖励已领取", 22, Ink,
                TextAnchor.MiddleCenter);
            Fit(none);

            BuildSkills(builder);
            BuildAssessment(builder);
        }

        static void BuildSkills(UiPrefabBuilder builder)
        {
            // 出战技能：金匾小标题条 + 右侧自动释放开关（概念稿同排）。
            SkinImage(builder, "", "Prep Skill Ribbon", 52f, 540f, 260f, 70f, "battle-prep-ribbon");
            Fit(builder.TextNode("Prep Skill Ribbon", "Prep Skill Heading", 20f, 10f, 220f, 50f, "出战技能", 22,
                TitleInk, TextAnchor.MiddleCenter));

            var mode = builder.Node("", "Prep Auto Skill", 440f, 540f, 230f, 70f);
            var modeImage = mode.gameObject.AddComponent<Image>();
            modeImage.color = Color.clear;
            modeImage.raycastTarget = true;
            mode.gameObject.AddComponent<Button>().targetGraphic = modeImage;
            var toggle = builder.ImageNode("Prep Auto Skill", "Toggle", 0f, 10f, 105f, 48f, Color.white);
            toggle.sprite = Skin("battle-prep-toggle-off");
            toggle.enabled = toggle.sprite != null;
            toggle.raycastTarget = false;
            var modeText = builder.TextNode("Prep Auto Skill", "Label", 112f, 0f, 118f, 70f, string.Empty, 18, Ink,
                TextAnchor.MiddleCenter);
            Fit(modeText);

            // 2×2 半宽技能卡网格（battle-prep-card 535×231 → 显示 310×134，等比）。
            // 两态底图 battle-prep-card / battle-prep-card-active 由 SetSkill 运行时切换。
            for (var i = 0; i < 4; i++)
            {
                var x = 38f + (i % 2) * 334f;
                var y = 640f + (i / 2) * 144f;
                var card = builder.Node("", "Skill Choice " + i, x, y, 310f, 134f);
                var cardImage = card.gameObject.AddComponent<Image>();
                cardImage.sprite = Skin(i == 0 ? "battle-prep-card-active" : "battle-prep-card");
                cardImage.enabled = cardImage.sprite != null;
                cardImage.raycastTarget = true;
                var button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = cardImage;

                // 玉璧圆窗 + 技能图标叠层。
                SkinImage(builder, "Skill Choice " + i, "Jade Window", 14f, 10f, 110f, 111f, "battle-prep-jade-window");
                var icon = builder.ImageNode("Skill Choice " + i, "Icon", 26f, 24f, 86f, 86f, Color.white);
                icon.raycastTarget = false;
                var skillSprite = Skin("prep-skill-" + (i + 1));
                if (skillSprite != null) { icon.sprite = skillSprite; icon.preserveAspect = true; }

                var name = builder.TextNode("Skill Choice " + i, "Name", 130f, 0f, 172f, 134f, string.Empty, 26,
                    Cream, TextAnchor.MiddleCenter);
                Fit(name);

                // 选中标记契约节点保留：active 金卡底图自带空白绶带，不再自绘圆徽。
                var check = builder.Node("Skill Choice " + i, "Selected", 268f, 8f, 34f, 34f);
                check.gameObject.SetActive(false);
            }

            var detail = builder.TextNode("", "Prep Skill Detail", 52f, 935f, 616f, 28f, string.Empty, 18, Ink,
                TextAnchor.MiddleCenter);
            Fit(detail);
        }

        static void BuildAssessment(UiPrefabBuilder builder)
        {
            // 战力带底图（battle-prep-power-band 375×97 原生）：金匾区放基础战力，
            // 会心/连击/反击在带右侧自由区一行三列。
            SkinImage(builder, "", "Prep Power Band", 30f, 978f, 375f, 97f, "battle-prep-power-band");
            Fit(builder.TextNode("", "Prep Power Label", 44f, 993f, 120f, 26f, "基础战力", 18, TitleInk,
                TextAnchor.MiddleCenter));
            Fit(builder.TextNode("", "Prep Power", 44f, 1020f, 130f, 46f, string.Empty, 28, PowerInk,
                TextAnchor.MiddleCenter));
            // 会心/连击/反击按概念稿两行式（词上数下），框放战力带右侧延长区。
            Fit(builder.TextNode("", "Prep Critical", 400f, 998f, 92f, 58f, string.Empty, 18, Ink,
                TextAnchor.MiddleCenter));
            Fit(builder.TextNode("", "Prep Combo", 498f, 998f, 92f, 58f, string.Empty, 18, Ink,
                TextAnchor.MiddleCenter));
            Fit(builder.TextNode("", "Prep Counter", 596f, 998f, 94f, 58f, string.Empty, 18, Ink,
                TextAnchor.MiddleCenter));
        }

        static void BuildFooter(UiPrefabBuilder builder)
        {
            // 双按钮：概念稿口径几乎铺满底宽（切片轻微放大 ≤1.3×，按钮大色块可接受）。
            var growth = builder.Node("", "Prep Growth", 40f, 1138f, 285f, 102f);
            var growthImage = growth.gameObject.AddComponent<Image>();
            growthImage.sprite = Skin("battle-prep-btn-teal");
            growthImage.enabled = growthImage.sprite != null;
            growthImage.raycastTarget = true;
            growth.gameObject.AddComponent<Button>().targetGraphic = growthImage;
            builder.TextNode("Prep Growth", "Label", 0f, 0f, 285f, 102f, "调整养成", 26, Cream, TextAnchor.MiddleCenter);

            var challenge = builder.Node("", "Ruins Challenge", 345f, 1132f, 315f, 112f);
            var challengeImage = challenge.gameObject.AddComponent<Image>();
            challengeImage.sprite = Skin("battle-prep-btn-gold");
            challengeImage.enabled = challengeImage.sprite != null;
            challengeImage.raycastTarget = true;
            challenge.gameObject.AddComponent<Button>().targetGraphic = challengeImage;
            var challengeLabel = builder.TextNode("Ruins Challenge", "Challenge Caption", 0f, 0f, 315f, 112f,
                "开始挑战", 26, new Color(0.18f, 0.09f, 0.02f), TextAnchor.MiddleCenter);
            Fit(challengeLabel);

            // 不可挑战时的压暗层，默认隐藏，由 SetChallenge 控制。
            var block = builder.ImageNode("", "Prep Challenge Block", 345f, 1132f, 315f, 112f,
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
                Set(so, "skillCardNormal", Skin("battle-prep-card"));
                Set(so, "skillCardActive", Skin("battle-prep-card-active"));
                Set(so, "toggleOnSprite", Skin("battle-prep-toggle-on"));
                Set(so, "toggleOffSprite", Skin("battle-prep-toggle-off"));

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
