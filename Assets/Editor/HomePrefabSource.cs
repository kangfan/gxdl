using System.Collections.Generic;
using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    /// <summary>
    /// 主界面 prefab 生成器。
    /// 使用 Art/主界面/主界面切图的独立素材；主界面文字和状态由 HomeView 刷新。
    /// </summary>
    [InitializeOnLoad]
    public static class HomePrefabSource
    {
        public const string PrefabPath = "Assets/Resources/" + UiScreens.Home + ".prefab";
        const string SkinPath = "Assets/Resources/Game/Guxu/Expansion/UI/HomeReskin/";

        static readonly Color Gold = ScreenPrefabKit.Gold;
        static readonly Color Cream = ScreenPrefabKit.Cream;
        static readonly Color Ink = new Color(0.16f, 0.13f, 0.09f);
        static readonly Color QuestJade = new Color(0.66f, 1f, 0.86f);

        static HomePrefabSource()
        {
            ScreenPrefabKit.Register("Home", Build);
        }

        [MenuItem("Gxdl/UI/生成/主界面", priority = 303)]
        public static void Generate()
        {
            var path = Build();
            if (path != null) EditorUtility.DisplayDialog("生成完成", "已生成\n" + path, "确定");
        }

        public static string Build()
        {
            using (var builder = new UiPrefabBuilder("HomeView",
                new Vector2(UiRootLayout.DesignWidth, UiRootLayout.DesignHeight)))
            {
                var root = builder.Root;
                // Home is a fixed art composition; FitPage is its only root layout owner.
                AnchorUtility.Apply(root, AnchorPreset.Center,
                    new Vector2(UiRootLayout.DesignWidth, UiRootLayout.DesignHeight), Vector2.zero);

                var background = builder.AnchoredNode("", "Background", AnchorPreset.Stretch, Vector2.zero)
                    .gameObject.AddComponent<Image>();
                background.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Game/Guxu/Expansion/UI/home-bg.png");
                background.color = Color.white;
                background.raycastTarget = false;
                background.gameObject.AddComponent<UiViewportBackground>();

                BuildCharacterLayer(builder);
                BuildPlayerHud(builder);
                BuildSideEntries(builder);
                BuildSealGroup(builder);
                BuildQuest(builder);
                BuildRelicDecision(builder);
                BuildNavigation(builder);

                var path = builder.Save(PrefabPath);
                AssetDatabase.SaveAssets();
                if (path != null) Bind(path);
                return path;
            }
        }

        static void BuildCharacterLayer(UiPrefabBuilder builder)
        {
            // 坐标对照旧 Home()：角色与封石压在背景的岩台上（横向按 720/750 折算）。
            ChildImage(builder, "", "Seeker Ground Shadow", 108f, 955f, 159f, 36f,
                new Color(0.035f, 0.08f, 0.09f, 0.20f));

            var seeker = ChildImage(builder, "", "Seeker Character Layer", -24f, 440f, 384f, 527f, Color.white);
            seeker.preserveAspect = true;

            var stone = ChildImage(builder, "", "Sealed Stone Layer", 305.85f, 437f, 256f, 256f, Color.white);
            stone.rectTransform.localScale = Vector3.one * 1.5f;
            stone.preserveAspect = true;

            builder.Node("", "Companion A Zhuan", 494f, 300f, 139f, 125f);

            var relic = ChildImage(builder, "", "Pending Relic Display", 432f, 470f, 144f, 150f, Color.white);
            relic.preserveAspect = true;
            relic.gameObject.SetActive(false);
        }

        static void BuildPlayerHud(UiPrefabBuilder builder)
        {
            builder.Node("", "Player HUD", 0f, 0f, 720f, 108f);
            SkinImage(builder, "Player HUD", "Header Flourish", 49f, 62f, 625f, 24f, "formal-hud-divider");
            var portrait = SkinImage(builder, "Player HUD", "Home Player Portrait", 28f, 15f, 83f, 89f, "img_toux");
            portrait.raycastTarget = true;
            portrait.gameObject.AddComponent<Button>().targetGraphic = portrait;
            CreateRenameEntry(portrait.transform.parent);
            var identity = builder.TextNode("Player HUD", "Player Identity", 119f, 20f, 103f, 31f, string.Empty, 28, Cream);
            identity.resizeTextForBestFit = true; identity.resizeTextMinSize = 16; identity.supportRichText = false; HeaderOutline(identity);
            HeaderOutline(builder.TextNode("Player HUD", "Player Level", 223f, 22f, 96f, 26f, string.Empty, 16, Gold));
            HeaderOutline(builder.TextNode("Player HUD", "Player Power", 218f, 49f, 178f, 24f, string.Empty, 16, Gold));
            HeaderOutline(builder.TextNode("Player HUD", "Player Realm", 119f, 49f, 99f, 25f, string.Empty, 17, Cream));
            HitArea(builder, "Player HUD", "Cultivation Header", 115f, 48f, 280f, 38f);
            BuildBalance(builder, "Seal Token Plate", "Seal Token Icon", "Seal Token Balance", "formal-resource-seal", 406f, 107f);
            BuildBalance(builder, "Spirit Dust Plate", "Spirit Dust Icon", "Spirit Stone Balance", "formal-resource-dust", 521f, 125f);
            HitArea(builder, "Player HUD", "Home Settings", 654f, 19f, 50f, 50f);
            SkinImage(builder, "Player HUD/Home Settings", "Icon", 8f, 8f, 33f, 33f, "formal-settings");
        }

        public static Button CreateRenameEntry(Transform hud)
        {
            var node = new GameObject("Home Rename", typeof(RectTransform));
            var rect = (RectTransform)node.transform;
            rect.SetParent(hud, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(25f, -106f);
            rect.sizeDelta = new Vector2(89f, 64f);

            node.AddComponent<UiRaycast>().raycastTarget = true;
            var artNode = new GameObject("Art", typeof(RectTransform));
            var artRect = (RectTransform)artNode.transform;
            artRect.SetParent(rect, false);
            artRect.anchorMin = new Vector2(0f, .5f);
            artRect.anchorMax = new Vector2(1f, .5f);
            artRect.sizeDelta = new Vector2(0f, 30f);
            artRect.anchoredPosition = Vector2.zero;
            var art = artNode.AddComponent<Image>();
            art.raycastTarget = false;
            var sprite = GetSkin("Rename/rename-entry");
            art.sprite = sprite ?? GetSkin("ui23-button-secondary");
            if (sprite == null && art.sprite != null && art.sprite.border.sqrMagnitude > 0f)
                art.type = Image.Type.Sliced;
            var button = node.AddComponent<Button>();
            button.targetGraphic = art;

            var labelNode = new GameObject("Label", typeof(RectTransform));
            var labelRect = (RectTransform)labelNode.transform;
            labelRect.SetParent(rect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            var label = labelNode.AddComponent<Text>();
            label.font = Resources.Load<Font>("Original/GameFont");
            label.text = "改名";
            label.fontSize = 22;
            label.color = Cream;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            return button;
        }

        static void BuildBalance(UiPrefabBuilder builder, string plateName, string iconName, string textName, string itemKey, float x, float width)
        {
            SkinImage(builder, "Player HUD", plateName, x, 26f, width, 38f, "formal-text-underlay");
            var icon = SkinImage(builder, "Player HUD", iconName, x + 4f, 29f, 32f, 34f, itemKey);
            icon.preserveAspect = true;
            var amount = builder.TextNode("Player HUD", textName, x + 39f, 31f, width - 39f, 29f, string.Empty, 22, Cream);
            amount.resizeTextForBestFit = true; amount.resizeTextMinSize = 12; HeaderOutline(amount);
        }

        static void HeaderOutline(Text text)
        {
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.06f, 0.13f, 0.19f, 0.85f);
            outline.effectDistance = new Vector2(1f, -1f);
        }

        static void BuildSideEntries(UiPrefabBuilder builder)
        {
            SideEntry(builder, "Entry 鉴宝台", "原石升级", 607f, 330f, "RawStoneUpgrade/raw-stone-icon");
            SideEntry(builder, "Entry 资源秘境", "资源秘境", 607f, 439f, "formal-entry-dungeon");
            SideEntry(builder, "Entry 排行榜", "排行榜", 607f, 548f, "RankingRedesign/rank-entry");
        }

        static void SideEntry(UiPrefabBuilder builder, string nodeName, string label, float x, float y, string key)
        {
            HitArea(builder, "", nodeName, x, y, 104f, 106f);
            SkinImage(builder, nodeName, "Art", 14f, 4f, 76f, 74f, key).preserveAspect = true;
            SkinImage(builder, nodeName, "Text Underlay", 0f, 68f, 104f, 28f, "formal-text-underlay");
            var text = builder.TextNode(nodeName, "Label", 0f, 66f, 104f, 29f, label, label.Length > 3 ? 20 : 21, Cream, TextAnchor.MiddleCenter);
            HeaderOutline(text);
        }

        static void BuildSealGroup(UiPrefabBuilder builder)
        {
            var unseal = GoldButtonPrefabSource.Create(builder.Root, "Unseal", 372f, 801f, 313f, 101f, "破  封", 42);
            var art = unseal.transform.Find("Art").GetComponent<Image>();
            art.sprite = GetSkin("formal-unseal-button"); art.type = Image.Type.Simple;
            PrefabUtility.RecordPrefabInstancePropertyModifications(art);
            var label = unseal.GetComponentInChildren<Text>().rectTransform;
            label.anchorMin = label.anchorMax = label.pivot = Vector2.up;
            label.anchoredPosition = new Vector2(36f, -11f); label.sizeDelta = new Vector2(243f, 76f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(label);
            SkinImage(builder, "", "Seal Token Cost Icon", 472f, 918f, 31f, 31f, "formal-resource-seal");
            builder.TextNode("", "Seal Token Cost", 505f, 918f, 175f, 30f, string.Empty, 18, Ink);
            SkinImage(builder, "", "Auto Options Plate", 389f, 960f, 284f, 45f, "formal-automation-underlay");
            HitArea(builder, "", "Auto Unseal", 402f, 955f, 151f, 53f);
            SkinImage(builder, "Auto Unseal", "Toggle Track", 8f, 13f, 46f, 22f, "formal-toggle-track-off");
            SkinImage(builder, "Auto Unseal", "Toggle Thumb", 7f, 12f, 22f, 22f, "formal-toggle-thumb");
            HeaderOutline(builder.TextNode("Auto Unseal", "Toggle Caption", 63f, 10f, 85f, 28f, "自动破封", 17, Cream));
            ChildImage(builder, "", "Automation Divider", 553f, 971f, 1f, 16f, new Color(.98f,.87f,.63f,.55f));
            HitArea(builder, "", "Retention", 554f, 955f, 119f, 53f);
            HeaderOutline(builder.TextNode("Retention", "Label", 9f, 10f, 77f, 28f, "保留规则", 17, Cream));
            SkinImage(builder, "Retention", "Chevron", 86f, 17f, 8f, 13f, "formal-chevron");
        }

        static void BuildQuest(UiPrefabBuilder builder)
        {
            HitArea(builder, "", "Go Quest Target", 26f, 1008f, 442f, 132f);
            SkinImage(builder, "Go Quest Target", "Quest Plate", 0f, 0f, 442f, 132f, "formal-quest-plate");
            SkinImage(builder, "Go Quest Target", "Quest Marker", 23f, 19f, 20f, 20f, "formal-quest-marker");
            builder.TextNode("Go Quest Target", "Main Quest Title", 52f, 10f, 330f, 33f, string.Empty, 22, Gold);
            builder.TextNode("Go Quest Target", "Main Quest Target", 52f, 43f, 330f, 30f, string.Empty, 23, QuestJade);
            builder.TextNode("Go Quest Target", "Progress Marker", 29f, 82f, 15f, 28f, "•", 18, Gold);
            var progress = builder.TextNode("Go Quest Target", "Main Quest Progress", 52f, 82f, 365f, 28f, string.Empty, 18, Cream);
            progress.resizeTextForBestFit = true; progress.resizeTextMinSize = 14;
        }

        static void BuildRelicDecision(UiPrefabBuilder builder)
        {
            // 金纹横幅弹窗（官方图集 1000x496）：显示 672x332，分隔线烘焙，文字实时居中。
            var panel = SkinImage(builder, "", "Relic Decision", 24f, 876f, 672f, 332f, "relic-modal-panel");
            panel.raycastTarget = true;
            panel.gameObject.SetActive(false);

            ChildImage(builder, "Relic Decision", "Relic Icon", 58f, 60f, 134f, 132f, Color.white);
            builder.TextNode("Relic Decision", "Relic Name", 72f, 50f, 480f, 44f, string.Empty, 30,
                new Color(0.20f, 0.20f, 0.20f), TextAnchor.MiddleCenter);
            builder.TextNode("Relic Decision", "Relic Delta", 72f, 96f, 480f, 52f, string.Empty, 32,
                new Color(0.40f, 0.25f, 0.09f), TextAnchor.MiddleCenter);
            var affix = builder.TextNode("Relic Decision", "Relic Affix", 96f, 173f, 480f, 70f, string.Empty, 20,
                new Color(0.36f, 0.32f, 0.28f), TextAnchor.MiddleCenter);
            affix.lineSpacing = 1.1f;

            SkinButton(builder, "Relic Decision", "Resolve Equipment", 486f, 133f, 163f, 60f,
                "relic-btn-teal", "分解", new Color(0.98f, 0.96f, 0.89f));
            SkinButton(builder, "Relic Decision", "Equip Relic", 486f, 206f, 163f, 60f,
                "relic-btn-gold", "装备", new Color(0.26f, 0.17f, 0.06f));
        }

        static Button SkinButton(UiPrefabBuilder builder, string parent, string name, float x, float y,
            float width, float height, string key, string label, Color textColor)
        {
            var image = SkinImage(builder, parent, name, x, y, width, height, key);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            builder.TextNode(parent + "/" + name, "Label", 8f, 4f, width - 16f, height - 8f, label, 24,
                textColor, TextAnchor.MiddleCenter);
            return button;
        }

        static void BuildNavigation(UiPrefabBuilder builder)
        {
            var backing = builder.AnchoredNode("", "Navigation Backing", AnchorPreset.StretchBottom, new Vector2(0f, 110f));
            var backingImage = backing.gameObject.AddComponent<Image>();
            backingImage.color = new Color32(38, 62, 75, 255); backingImage.raycastTarget = false;
            var bar = builder.AnchoredNode("", "Navigation Panel", AnchorPreset.BottomCenter, new Vector2(704f, 120f), new Vector2(0f, 9f));
            var skin = bar.gameObject.AddComponent<Image>(); skin.sprite = GetSkin("formal-nav-plate"); skin.raycastTarget = false;
            string[] names = { "背包", "修行", "寻墟", "图鉴", "战备" };
            string[] keys = { "bag", "cultivation", "ruins-active", "codex", "readiness" };
            float[] centers = { 79f, 214f, 352f, 489f, 627f };
            for (var i = 0; i < names.Length; i++)
            {
                var parent = "Navigation Panel/Tab " + names[i];
                HitArea(builder, "Navigation Panel", "Tab " + names[i], i * 140.8f, 0f, 140.8f, 120f);
                float width = i == 2 ? 75f : 65f, height = i == 2 ? 69f : 58f;
                SkinImage(builder, parent, "Icon", centers[i] - i * 140.8f - width * .5f, i == 2 ? 11f : 17f, width, height, "formal-nav-" + keys[i]).preserveAspect = true;
                builder.TextNode(parent, "Label", 0f, 73f, 140.8f, 34f, names[i], i == 2 ? 26 : 23, i == 2 ? Cream : Gold, TextAnchor.MiddleCenter);
            }
        }

        // —— 节点原语 ——

        static Image ChildImage(UiPrefabBuilder builder, string parent, string name, float x, float y,
            float width, float height, Color color, bool raycast = false)
        {
            return builder.ImageNode(parent, name, x, y, width, height, color, raycast);
        }

        // 洞府换皮切片在 Expansion/UI 根目录，旧主界面皮肤在 HomeReskin/ 子目录。
        static Sprite GetSkin(string key) => key == null ? null :
            AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + "Formal/" + key + ".png") ??
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Game/Guxu/Expansion/UI/" + key + ".png") ??
            AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + key + ".png");

        static Image SkinImage(UiPrefabBuilder builder, string parent, string name, float x, float y, float width, float height, string key)
        {
            var image = ChildImage(builder, parent, name, x, y, width, height, Color.white);
            image.sprite = GetSkin(key);
            image.enabled = image.sprite != null;
            return image;
        }

        static Button HitArea(UiPrefabBuilder builder, string parent, string name, float x, float y, float width, float height)
        {
            var node = builder.Node(parent, name, x, y, width, height);
            var hit = node.gameObject.AddComponent<UiRaycast>();
            hit.raycastTarget = true;
            var button = node.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            return button;
        }

        static void PanelButton(UiPrefabBuilder builder, string parent, string name, float x, float y,
            float width, float height, string label)
        {
            var node = builder.Node(parent, name, x, y, width, height);
            var image = node.gameObject.AddComponent<Image>();
            image.color = label == "装备" ? new Color(0.8f, 0.66f, 0.36f) : new Color(0.15f, 0.38f, 0.35f);
            image.raycastTarget = true;
            node.gameObject.AddComponent<Button>().targetGraphic = image;
            builder.TextNode(parent + "/" + name, "Label", 0f, 0f, width, height, label, 24,
                label == "装备" ? new Color(0.25f, 0.14f, 0.05f) : Cream, TextAnchor.MiddleCenter);
        }

        static void Bind(string prefabPath)
        {
            var contents = PrefabUtility.LoadPrefabContents(prefabPath);
            if (contents == null) return;
            try
            {
                var view = contents.GetComponent<HomeView>();
                if (view == null) view = contents.AddComponent<HomeView>();

                var so = new SerializedObject(view);
                Set(so, "background", FindImage(contents, "Background"));
                Set(so, "navBacking", FindRect(contents, "Navigation Backing"));
                Set(so, "seeker", FindImage(contents, "Seeker Character Layer"));
                Set(so, "stone", FindImage(contents, "Sealed Stone Layer"));
                Set(so, "pendingRelic", FindImage(contents, "Pending Relic Display"));
                Set(so, "companion", FindRect(contents, "Companion A Zhuan"));

                Set(so, "portraitButton", FindButton(contents, "Player HUD/Home Player Portrait"));
                Set(so, "renameButton", FindButton(contents, "Player HUD/Home Rename"));
                Set(so, "identityText", FindText(contents, "Player HUD/Player Identity"));
                Set(so, "levelText", FindText(contents, "Player HUD/Player Level"));
                Set(so, "settingsButton", FindButton(contents, "Player HUD/Home Settings"));
                Set(so, "powerText", FindText(contents, "Player HUD/Player Power"));
                Set(so, "realmText", FindText(contents, "Player HUD/Player Realm"));
                Set(so, "sealTokenIcon", FindImage(contents, "Player HUD/Seal Token Icon"));
                Set(so, "sealTokenText", FindText(contents, "Player HUD/Seal Token Balance"));
                Set(so, "spiritStoneIcon", FindImage(contents, "Player HUD/Spirit Dust Icon"));
                Set(so, "spiritStoneText", FindText(contents, "Player HUD/Spirit Stone Balance"));
                Set(so, "cultivationButton", FindButton(contents, "Player HUD/Cultivation Header"));

                Set(so, "accountEntry", FindRect(contents, "Entry 账号"));
                Set(so, "accountButton", FindButton(contents, "Entry 账号"));
                Set(so, "accountIcon", FindImage(contents, "Entry 账号/Icon"));
                Set(so, "shopButton", FindButton(contents, "Entry 商城"));
                Set(so, "shopArt", FindImage(contents, "Entry 商城/Art"));
                Set(so, "appraisalButton", FindButton(contents, "Entry 鉴宝台"));
                Set(so, "appraisalArt", FindImage(contents, "Entry 鉴宝台/Art"));
                Set(so, "dungeonButton", FindButton(contents, "Entry 资源秘境"));
                Set(so, "rankButton", FindButton(contents, "Entry 排行榜"));
                Set(so, "dungeonArt", FindImage(contents, "Entry 资源秘境/Art"));
                Set(so, "bagButton", FindButton(contents, "Entry 背包"));
                Set(so, "bagArt", FindImage(contents, "Entry 背包/Art"));

                Set(so, "unsealButton", FindButton(contents, "Unseal"));
                Set(so, "unsealLabel", FindText(contents, "Unseal/Label"));
                Set(so, "sealCostIcon", FindImage(contents, "Seal Token Cost Icon"));
                Set(so, "sealCostText", FindText(contents, "Seal Token Cost"));
                Set(so, "autoButton", FindButton(contents, "Auto Unseal"));
                Set(so, "autoTrack", FindImage(contents, "Auto Unseal/Toggle Track"));
                Set(so, "autoOnSprite", GetSkin("formal-toggle-track-on"));
                Set(so, "autoOffSprite", GetSkin("formal-toggle-track-off"));
                Set(so, "autoThumb", FindRect(contents, "Auto Unseal/Toggle Thumb"));
                Set(so, "autoLabel", FindText(contents, "Auto Unseal/Toggle Caption"));
                Set(so, "retentionButton", FindButton(contents, "Retention"));

                Set(so, "questButton", FindButton(contents, "Go Quest Target"));
                Set(so, "questTitle", FindText(contents, "Go Quest Target/Main Quest Title"));
                Set(so, "questTarget", FindText(contents, "Go Quest Target/Main Quest Target"));
                Set(so, "questUnderline", FindImage(contents, "Go Quest Target/Main Quest Underline"));
                Set(so, "questProgress", FindText(contents, "Go Quest Target/Main Quest Progress"));

                Set(so, "relicPanel", FindRect(contents, "Relic Decision"));
                Set(so, "relicIcon", FindImage(contents, "Relic Decision/Relic Icon"));
                Set(so, "relicName", FindText(contents, "Relic Decision/Relic Name"));
                Set(so, "relicDelta", FindText(contents, "Relic Decision/Relic Delta"));
                Set(so, "relicAffix", FindText(contents, "Relic Decision/Relic Affix"));
                Set(so, "relicDismantle", FindButton(contents, "Relic Decision/Resolve Equipment"));
                Set(so, "relicEquip", FindButton(contents, "Relic Decision/Equip Relic"));

                var tabs = new List<Button>();
                var icons = new List<Image>();
                string[] names = { "背包", "修行", "寻墟", "图鉴", "战备" };
                for (var i = 0; i < names.Length; i++)
                {
                    tabs.Add(FindButton(contents, "Navigation Panel/Tab " + names[i]));
                    icons.Add(FindImage(contents, "Navigation Panel/Tab " + names[i] + "/Icon"));
                }
                SetArray(so, "navButtons", tabs);
                Set(so, "navPanel", FindImage(contents, "Navigation Panel"));
                SetArray(so, "navIcons", icons);

                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[Home] 已生成并绑定 " + prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        static Image FindImage(GameObject root, string path)
        {
            var node = root.transform.Find(path);
            return node != null ? node.GetComponent<Image>() : null;
        }

        static RectTransform FindRect(GameObject root, string path)
        {
            return root.transform.Find(path) as RectTransform;
        }

        static Text FindText(GameObject root, string path)
        {
            var node = root.transform.Find(path);
            return node != null ? node.GetComponent<Text>() : null;
        }

        static Button FindButton(GameObject root, string path)
        {
            var node = root.transform.Find(path);
            return node != null ? node.GetComponent<Button>() : null;
        }

        static void Set(SerializedObject so, string field, Object value)
        {
            var property = so.FindProperty(field);
            if (property == null || value == null) return;
            property.objectReferenceValue = value;
        }

        static void SetArray<T>(SerializedObject so, string field, List<T> values) where T : Object
        {
            var property = so.FindProperty(field);
            if (property == null) return;
            property.arraySize = values.Count;
            for (var i = 0; i < values.Count; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
