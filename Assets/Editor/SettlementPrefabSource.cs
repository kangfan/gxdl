using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    /// <summary>
    /// 战斗结算 prefab 生成器（批次 batchc1-20261126 图集接入）。
    /// panel-settlement 674×792 九宫格（border 64）拉伸 680×1150；两态共用面板，
    /// 头部插画 emblem-victory (654×378) / emblem-defeat (680×370) 与结果绶带
    /// title-result-victory (692×261) / title-result-defeat (687×219) 分区显隐切换，
    /// 全部原生尺寸零缩放（结果绶带燕尾两侧各溢出面板 ~6px，批次裁定允许）。
    /// 文案一律运行时渲染；建议 chip 切片不接（设计师裁定：真实规则未实现）；
    /// 失败态"挑战失败不扣次数与奖励"为真实规则文案（GuxuStageRules.Settle 仅 Won 入账）。
    /// 节点契约见 specs §1，重皮不改名。
    /// </summary>
    [InitializeOnLoad]
    public static class SettlementPrefabSource
    {
        public const string PrefabPath = "Assets/Resources/" + UiScreens.Settlement + ".prefab";

        const string SkinPath = "Assets/Resources/Game/Guxu/Expansion/UI/";
        const float PanelWidth = 680f;
        const float PanelHeight = 1180f;

        static readonly Color Ink = new Color(0.12f, 0.16f, 0.15f);
        static readonly Color InkSoft = new Color(0.32f, 0.36f, 0.34f);
        static readonly Color Cream = new Color(0.94f, 0.94f, 0.87f);

        static SettlementPrefabSource()
        {
            ScreenPrefabKit.Register("Settlement", Build);
        }

        [MenuItem("Gxdl/UI/生成/战斗结算", priority = 304)]
        public static void Generate()
        {
            var path = Build();
            if (path != null) EditorUtility.DisplayDialog("生成完成", "已生成\n" + path, "确定");
        }

        static Sprite Skin(string key) => AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + key + ".png");

        static Image SkinImage(UiPrefabBuilder builder, string parent, string name,
            float x, float y, float width, float height, string key, bool sliced = false, bool raycast = false)
        {
            var image = builder.Node(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
            image.sprite = Skin(key);
            if (image.sprite != null && sliced) image.type = Image.Type.Sliced;
            image.enabled = image.sprite != null;
            image.raycastTarget = raycast;
            return image;
        }

        public static string Build()
        {
            using (var builder = new UiPrefabBuilder("SettlementView",
                new Vector2(UiRootLayout.DesignWidth, UiRootLayout.DesignHeight)))
            {
                var root = builder.Root;
                AnchorUtility.Apply(root, AnchorPreset.Stretch, Vector2.zero, Vector2.zero);
                ScreenPrefabKit.AddRootComponents(root);

                var shade = builder.AnchoredNode("", "Full Canvas Modal Shade", AnchorPreset.Stretch, Vector2.zero);
                var shadeImage = shade.gameObject.AddComponent<Image>();
                shadeImage.color = new Color(0.01f, 0.05f, 0.07f, 0.68f);
                shadeImage.raycastTarget = true;
                shadeImage.gameObject.AddComponent<UiViewportBackground>();

                var panel = builder.AnchoredNode("", "Settlement Panel", AnchorPreset.Center,
                    new Vector2(PanelWidth, PanelHeight));
                BuildPanel(builder, panel);
                BuildContent(builder);
                BuildFooter(builder);

                var path = builder.Save(PrefabPath);
                AssetDatabase.SaveAssets();
                if (path != null) Bind(path);
                return path;
            }
        }

        static void BuildPanel(UiPrefabBuilder builder, RectTransform panel)
        {
            // 面板：panel-settlement 九宫格（border 64）纵向拉伸 674×792 → 680×1150。
            var paper = builder.ImageNode("", "Modal Paper", 0f, 0f, PanelWidth, PanelHeight, Color.white);
            paper.sprite = Skin("panel-settlement");
            if (paper.sprite != null) paper.type = Image.Type.Sliced;
            paper.enabled = paper.sprite != null;
            paper.raycastTarget = true;

            // 头部插画两态（原生尺寸，零缩放）。
            SkinImage(builder, "", "Emblem Victory", 13f, 8f, 654f, 378f, "emblem-victory");
            SkinImage(builder, "", "Emblem Defeat", 0f, 8f, 680f, 370f, "emblem-defeat");

            // 结果绶带两态（燕尾两侧溢出面板各 ~6px，批次裁定允许）；绶带叠压头部插画下沿（合成图构图）。
            SkinImage(builder, "", "Result Victory", -6f, 170f, 692f, 261f, "title-result-victory");
            SkinImage(builder, "", "Result Defeat", -4f, 170f, 687f, 219f, "title-result-defeat");

            // 结果大字：渲染在绶带牌面上，纵向位置由 SettlementView.Apply 按两态对齐。
            var result = builder.TextNode("", "Settlement Result", 40f, 250f, 600f, 60f, string.Empty, 46,
                Ink, TextAnchor.MiddleCenter);
            Fit(result);

            // 关卡卷轴（原生 550×114）+ 关卡名。
            SkinImage(builder, "", "Settlement Stage Strip", 65f, 436f, 550f, 114f, "title-stage-scroll");
            var stage = builder.TextNode("Settlement Stage Strip", "Stage", 60f, 28f, 430f, 56f, string.Empty, 30,
                Ink, TextAnchor.MiddleCenter);
            Fit(stage);

            // 终局横幅：仅主线最后一关或古塔百层显示。
            var complete = builder.Node("", "Settlement Complete", 165f, 450f, 350f, 46f);
            var completeImage = complete.gameObject.AddComponent<Image>();
            completeImage.color = new Color(0.15f, 0.38f, 0.35f, 0.94f);
            var completeButton = complete.gameObject.AddComponent<Button>();
            completeButton.targetGraphic = completeImage;
            completeButton.interactable = false;
            builder.TextNode("Settlement Complete", "Label", 0f, 0f, 350f, 46f, string.Empty, 25, Cream,
                TextAnchor.MiddleCenter);
            complete.gameObject.SetActive(false);

            // 关闭钮：家族暖金钮 close.png（88×98 原生）。
            var close = builder.Node("", "Settlement Close", 578f, 12f, 88f, 98f);
            var closeImage = close.gameObject.AddComponent<Image>();
            closeImage.sprite = Skin("close");
            closeImage.enabled = closeImage.sprite != null;
            closeImage.raycastTarget = true;
            close.gameObject.AddComponent<Button>().targetGraphic = closeImage;
        }

        static void BuildContent(UiPrefabBuilder builder)
        {
            // ── 胜利区：小节标题条（title-section 原生 548×57）+ 三槽一排。
            var reward = builder.Node("", "Settlement Reward", 0f, 556f, PanelWidth, 180f);
            SkinImage(builder, "Settlement Reward", "Section Bar", 66f, 0f, 548f, 57f, "title-section");
            var heading = builder.TextNode("Settlement Reward/Section Bar", "Reward Heading", 30f, 10f, 488f, 38f,
                string.Empty, 26, Ink, TextAnchor.MiddleCenter);
            Fit(heading);

            for (var i = 0; i < 3; i++)
            {
                var x = 30f + i * 210f;
                var slot = builder.Node("Settlement Reward", "Reward Slot " + i, x, 62f, 200f, 150f);
                var cell = builder.ImageNode("Settlement Reward/Reward Slot " + i, "Icon", 44f, 0f, 112f, 112f,
                    Color.white);
                cell.raycastTarget = false;
                // 数量角标：金底标签（btn-gold 九宫格）置图标右上，贴新图标家族。
                var tag = SkinImage(builder, "Settlement Reward/Reward Slot " + i, "Count Backing", 98f, 0f, 96f, 30f,
                    "btn-gold", sliced: true);
                tag.raycastTarget = false;
                var value = builder.TextNode("Settlement Reward/Reward Slot " + i, "Value", 100f, 0f, 92f, 30f,
                    string.Empty, 23, Ink, TextAnchor.MiddleRight);
                Fit(value);
                var name = builder.TextNode("Settlement Reward/Reward Slot " + i, "Name", 5f, 116f, 190f, 30f,
                    string.Empty, 24, Ink, TextAnchor.MiddleCenter);
                Fit(name);
                slot.gameObject.SetActive(false);
            }

            var none = builder.TextNode("Settlement Reward", "No Reward", 66f, 80f, 548f, 40f, "本次无可领取奖励", 26,
                Ink, TextAnchor.MiddleCenter);
            Fit(none);

            // ── 失败区：真实规则文案 + 建议（建议 chip 切片不接，设计师裁定）。
            var defeat = builder.Node("", "Settlement Defeat", 0f, 556f, PanelWidth, 180f);
            var rule = builder.TextNode("Settlement Defeat", "Defeat Rule", 66f, 0f, 548f, 36f,
                "挑战失败不扣除次数与奖励", 24, InkSoft, TextAnchor.MiddleCenter);
            Fit(rule);
            var advice = builder.TextNode("Settlement Defeat", "Advice", 66f, 44f, 548f, 132f, string.Empty, 26, Ink,
                TextAnchor.UpperLeft);
            Fit(advice);
            advice.verticalOverflow = VerticalWrapMode.Overflow;
            defeat.gameObject.SetActive(false);

            // ── 首通解锁横幅（bg-unlock-banner 原生 499×90，条件显隐）。
            var unlockBanner = builder.Node("", "Settlement Unlock Banner", 90f, 898f, 499f, 90f);
            var unlockImage = unlockBanner.gameObject.AddComponent<Image>();
            unlockImage.sprite = Skin("bg-unlock-banner");
            unlockImage.enabled = unlockImage.sprite != null;
            unlockImage.raycastTarget = false;
            var unlock = builder.TextNode("Settlement Unlock Banner", "Unlock Label", 20f, 20f, 459f, 50f,
                string.Empty, 24, Ink, TextAnchor.MiddleCenter);
            Fit(unlock);
            unlockBanner.gameObject.SetActive(false);
        }

        static void BuildFooter(UiPrefabBuilder builder)
        {
            // 双倍横幅按钮（bg-double-banner 原生 634×104，回执存在才显示）。
            var bonus = builder.Node("", "Reward Double", 23f, 992f, 634f, 104f);
            var bonusImage = bonus.gameObject.AddComponent<Image>();
            bonusImage.sprite = Skin("bg-double-banner");
            bonusImage.enabled = bonusImage.sprite != null;
            bonusImage.raycastTarget = true;
            bonus.gameObject.AddComponent<Button>().targetGraphic = bonusImage;
            var bonusLabel = builder.TextNode("Reward Double", "Label", 0f, 24f, 634f, 52f, string.Empty, 28, Ink,
                TextAnchor.MiddleCenter);
            Fit(bonusLabel);
            bonus.gameObject.SetActive(false);

            // 统计框一排四格（panel-stat-frame 206×118 九宫格 Sliced 一图四用）。
            string[] labels = { "回合", "输出", "承伤", "治疗" };
            for (var i = 0; i < 4; i++)
            {
                var frame = SkinImage(builder, "", "Stat Frame " + i, 30f + i * 160f, 774f, 150f, 118f,
                    "panel-stat-frame", sliced: true);
                var label = builder.TextNode("Stat Frame " + i, "Stat Label", 0f, 16f, 150f, 34f, labels[i], 22,
                    InkSoft, TextAnchor.MiddleCenter);
                var value = builder.TextNode("Stat Frame " + i, "Stat Value", 0f, 52f, 150f, 44f, string.Empty, 30,
                    Ink, TextAnchor.MiddleCenter);
                Fit(label);
                Fit(value);
                frame.raycastTarget = false;
            }

            // 底部双按钮：复用 prep-btn-gold / prep-btn-teal（batchc 裁定不重切）。
            var challenge = builder.Node("", "Settlement Challenge", 45f, 1100f, 285f, 68f);
            var challengeImage = challenge.gameObject.AddComponent<Image>();
            challengeImage.sprite = Skin("prep-btn-gold");
            challengeImage.enabled = challengeImage.sprite != null;
            challengeImage.raycastTarget = true;
            challenge.gameObject.AddComponent<Button>().targetGraphic = challengeImage;
            var challengeLabel = builder.TextNode("Settlement Challenge", "Label", 0f, 0f, 285f, 68f, string.Empty,
                27, new Color(0.18f, 0.09f, 0.02f), TextAnchor.MiddleCenter);
            Fit(challengeLabel);

            var growth = builder.Node("", "Settlement Growth", 350f, 1100f, 285f, 68f);
            var growthImage = growth.gameObject.AddComponent<Image>();
            growthImage.sprite = Skin("prep-btn-teal");
            growthImage.enabled = growthImage.sprite != null;
            growthImage.raycastTarget = true;
            growth.gameObject.AddComponent<Button>().targetGraphic = growthImage;
            var growthLabel = builder.TextNode("Settlement Growth", "Label", 0f, 0f, 285f, 68f, "调整养成", 27, Cream,
                TextAnchor.MiddleCenter);
            Fit(growthLabel);

            // 「返回」纯文字按钮，只有终局状态显示。
            var back = builder.Node("", "Settlement Back", 200f, 452f, 280f, 52f);
            var backImage = back.gameObject.AddComponent<Image>();
            backImage.color = Color.clear;
            backImage.raycastTarget = true;
            back.gameObject.AddComponent<Button>().targetGraphic = backImage;
            var backLabel = builder.TextNode("Settlement Back", "Label", 0f, 0f, 280f, 52f, "返回", 25, Ink,
                TextAnchor.MiddleCenter);
            Fit(backLabel);
            back.gameObject.SetActive(false);
        }

        static void Fit(Text text)
        {
            if (text == null) return;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(16, text.fontSize * 2 / 3);
            text.resizeTextMaxSize = text.fontSize;
        }

        static void Bind(string prefabPath)
        {
            var contents = PrefabUtility.LoadPrefabContents(prefabPath);
            if (contents == null) return;
            try
            {
                var view = contents.GetComponent<SettlementView>();
                if (view == null) view = contents.AddComponent<SettlementView>();

                var so = new SerializedObject(view);
                Set(so, "resultText", FindText(contents, "Settlement Result"));
                Set(so, "stageText", FindText(contents, "Settlement Stage Strip/Stage"));
                Set(so, "closeButton", Get<Button>(contents, "Settlement Close"));
                Set(so, "completeButton", Get<Button>(contents, "Settlement Complete"));
                Set(so, "emblemVictory", Get<Image>(contents, "Emblem Victory"));
                Set(so, "emblemDefeat", Get<Image>(contents, "Emblem Defeat"));
                Set(so, "resultVictory", Get<Image>(contents, "Result Victory"));
                Set(so, "resultDefeat", Get<Image>(contents, "Result Defeat"));
                Set(so, "rewardHeadingText", FindText(contents, "Settlement Reward/Section Bar/Reward Heading"));
                Set(so, "rewardBlock", Find(contents, "Settlement Reward"));
                Set(so, "noRewardText", FindText(contents, "Settlement Reward/No Reward"));
                Set(so, "defeatBlock", Find(contents, "Settlement Defeat"));
                Set(so, "defeatAdviceText", FindText(contents, "Settlement Defeat/Advice"));
                Set(so, "unlockText", FindText(contents, "Settlement Unlock Banner/Unlock Label"));
                Set(so, "unlockBanner", Find(contents, "Settlement Unlock Banner"));
                Set(so, "bonusButton", Get<Button>(contents, "Reward Double"));
                Set(so, "bonusLabel", FindText(contents, "Reward Double/Label"));
                Set(so, "challengeButton", Get<Button>(contents, "Settlement Challenge"));
                Set(so, "challengeLabel", FindText(contents, "Settlement Challenge/Label"));
                Set(so, "growthButton", Get<Button>(contents, "Settlement Growth"));
                Set(so, "backButton", Get<Button>(contents, "Settlement Back"));

                var slots = new System.Collections.Generic.List<GameObject>();
                var icons = new System.Collections.Generic.List<Image>();
                var names = new System.Collections.Generic.List<Text>();
                var values = new System.Collections.Generic.List<Text>();
                for (var i = 0; i < 3; i++)
                {
                    var path = "Settlement Reward/Reward Slot " + i;
                    slots.Add(Find(contents, path));
                    icons.Add(Get<Image>(contents, path + "/Icon"));
                    names.Add(FindText(contents, path + "/Name"));
                    values.Add(Get<Text>(contents, path + "/Value"));
                }
                SetArray(so, "rewardSlots", slots);
                SetArray(so, "rewardIcons", icons);
                SetArray(so, "rewardNames", names);
                SetArray(so, "rewardValues", values);

                var labels = new System.Collections.Generic.List<Text>();
                var stats = new System.Collections.Generic.List<Text>();
                for (var i = 0; i < 4; i++)
                {
                    labels.Add(FindText(contents, "Stat Frame " + i + "/Stat Label"));
                    stats.Add(FindText(contents, "Stat Frame " + i + "/Stat Value"));
                }
                SetArray(so, "statLabels", labels);
                SetArray(so, "statValues", stats);
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[Settlement] 已生成并绑定 " + prefabPath);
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
