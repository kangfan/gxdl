using System.Collections.Generic;
using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    /// <summary>
    /// 资源秘境总览 prefab 生成器。2x2 宫格四个入口与底部两个链接在此搭骨架，
    /// 名称（取自 GuxuStageRules.DungeonNames）、解锁、层数、剩余次数由 DungeonsView.Apply 填入。
    /// </summary>
    [InitializeOnLoad]
    public static class DungeonsPrefabSource
    {
        public const string PrefabPath = "Assets/Resources/" + UiScreens.Dungeons + ".prefab";

        const float LinkHeight = 244f;

        static readonly Color PanelDark = new Color(0.055f, 0.12f, 0.16f, 0.86f);

        static DungeonsPrefabSource()
        {
            ScreenPrefabKit.Register("Dungeons", Build);
        }

        [MenuItem("Gxdl/UI/生成/资源秘境", priority = 303)]
        public static void Generate()
        {
            var path = Build();
            if (path != null) EditorUtility.DisplayDialog("生成完成", "已生成\n" + path, "确定");
        }

        // Portal v2 原生尺寸（batchc-20261126 styleanchor-v4，不得缩放）：
        // 四门按「底边台阶落地线」对齐，2×2 双列总宽 735/761 略超 720，
        // 以门侧云雾留白少量相叠 + 左右出血消化，门体互不遮挡（批次裁定的布局适配方式）。
        static readonly float[][] PortalRects =
        {
            new[] { -8f, 165f, 362f, 340f },   // forge  玄铁
            new[] { 347f, 160f, 373f, 345f },  // gems   灵玉
            new[] { -20f, 581f, 372f, 359f },  // insight 悟道点
            new[] { 331f, 573f, 389f, 367f },  // spirit 修为/突破石
        };

        static readonly string[] PortalKeys = { "dungeon-portal-forge", "dungeon-portal-gems", "dungeon-portal-insight", "dungeon-portal-spirit" };

        public static string Build()
        {
            using (var builder = new UiPrefabBuilder("DungeonsView",
                new Vector2(UiRootLayout.DesignWidth, UiRootLayout.DesignHeight)))
            {
                var root = builder.Root;
                AnchorUtility.Apply(root, AnchorPreset.Stretch, Vector2.zero, Vector2.zero);
                ScreenPrefabKit.AddRootComponents(root);

                var background = builder.AnchoredNode("", "Background", AnchorPreset.Stretch, Vector2.zero)
                    .gameObject.AddComponent<Image>();
                // 功能页整页底图与塔/排行/秘境详情同规格；缺失时保留深青纯色底。
                background.sprite = Skin("ui-bg-fullscreen");
                background.color = background.sprite != null ? Color.white : new Color(0.015f, 0.045f, 0.065f);
                background.raycastTarget = false;
                background.gameObject.AddComponent<UiViewportBackground>();

                BuildHeading(builder);
                BuildGates(builder);
                BuildLinks(builder);

                var path = builder.Save(PrefabPath);
                AssetDatabase.SaveAssets();
                if (path != null) Bind(path);
                return path;
            }
        }

        static void BuildHeading(UiPrefabBuilder builder)
        {
            // R5：删除页头深色板硬切（原 Heading backing 横贯盖花枝立绘），标题组改深色描边直排。
            GoldButtonPrefabSource.Create(builder.Root, "Back", 18f, 20f, 124f, 52f, "返回", 24);

            Outline(builder.TextNode("", "Title", 170f, 14f, 390f, 60f, "资源秘境", 40, ScreenPrefabKit.Gold));
            Outline(builder.TextNode("", "Subtitle", 65f, 80f, 590f, 34f, "每类每日3次收益 · 首通后可速通", 24, ScreenPrefabKit.Cream));
            Outline(builder.TextNode("", "Refresh", 185f, 118f, 350f, 26f, "北京时间零点刷新", 18, ScreenPrefabKit.Cream, TextAnchor.MiddleCenter));
        }

        /// <summary>浅色山水背景上的文字可读性描边（深青 65% 1.5px）。</summary>
        static void Outline(UnityEngine.UI.Text text)
        {
            if (text == null) return;
            var outline = text.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(0.02f, 0.09f, 0.11f, 0.65f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        static void BuildGates(UiPrefabBuilder builder)
        {
            for (var i = 0; i < 4; i++)
            {
                var name = "Gate " + i;
                var rect = PortalRects[i];
                var bottom = rect[1] + rect[3];
                // 门体按原生尺寸直贴页面（不缩放）；门牌/状态/进入按钮按门底对齐。
                var gate = builder.Node("", name, rect[0], rect[1], rect[2], rect[3] + 58f);
                gate.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);

                var portal = builder.ImageNode(name, "Portal", 0f, 0f, rect[2], rect[3], Color.white);
                var portalSprite = Skin(PortalKeys[i]);
                if (portalSprite != null) portal.sprite = portalSprite;

                // R5：删除门名深条与门前奖励标签深色板/灰绿占位块（横切门体、旧占位回潮），
                // 文字改深色描边直排在门体上。
                Outline(builder.TextNode(name, "Name", 10f, 6f, rect[2] - 20f, 42f, GuxuStageRules.DungeonNames[i], 28, ScreenPrefabKit.Gold, TextAnchor.MiddleCenter));

                if (i == 3)
                {
                    Outline(builder.TextNode(name, "Reward A", (rect[2] - 254f) * .5f + 20f, 57f, 214f, 32f, "修为 / 突破石", 20, ScreenPrefabKit.Cream, TextAnchor.MiddleCenter));
                }
                else
                {
                    var label = i == 0 ? "玄铁" : i == 1 ? "灵玉" : "悟道点";
                    Outline(builder.TextNode(name, "Reward A", (rect[2] - 254f) * .5f + 20f, 57f, 214f, 32f, label, 23, ScreenPrefabKit.Cream, TextAnchor.MiddleCenter));
                }

                builder.TextNode(name, "Lock", (rect[2] - 48f) * .5f, 130f, 48f, 60f, "锁", 32, new Color(0.93f, 0.87f, 0.69f), TextAnchor.MiddleCenter);
                builder.ImageNode(name, "State Panel", (rect[2] - 266f) * .5f, rect[3] - 72f, 266f, 64f, PanelDark);
                builder.TextNode(name, "Progress", (rect[2] - 248f) * .5f, rect[3] - 68f, 248f, 30f, string.Empty, 21, ScreenPrefabKit.Cream);
                builder.TextNode(name, "Attempts", (rect[2] - 248f) * .5f, rect[3] - 36f, 248f, 30f, string.Empty, 21, ScreenPrefabKit.Cream);

                GoldButtonPrefabSource.Create(gate, "Enter", (rect[2] - 200f) * .5f, rect[3] + 4f, 200f, 50f, "进入 ›", 24);

                // 整张卡片也是点击区，与底部按钮共用回调语义。
                gate.gameObject.AddComponent<Button>().targetGraphic = gate.gameObject.GetComponent<Image>();
            }
        }

        static void BuildLinks(UiPrefabBuilder builder)
        {
            var links = builder.AnchoredNode("", "Links", AnchorPreset.StretchBottom, new Vector2(0f, LinkHeight), new Vector2(0f, 0f));

            GoldButtonPrefabSource.Create(links, "Tower", 50f, 0f, 620f, 72f, "通天古塔 · 百层试炼", 26);
            GoldButtonPrefabSource.Create(links, "Growth", 205f, 100f, 310f, 52f, "修行与养成", 24);
        }

        static Sprite Skin(string key) =>
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Game/Guxu/Expansion/UI/" + key + ".png");

        static void Bind(string prefabPath)
        {
            var contents = PrefabUtility.LoadPrefabContents(prefabPath);
            if (contents == null) return;
            try
            {
                var view = contents.GetComponent<DungeonsView>();
                if (view == null) view = contents.AddComponent<DungeonsView>();

                var so = new SerializedObject(view);
                Set(so, "backButton", Find(contents, "Back")?.GetComponent<Button>());
                Set(so, "towerButton", Find(contents, "Links/Tower")?.GetComponent<Button>());
                Set(so, "growthButton", Find(contents, "Links/Growth")?.GetComponent<Button>());

                var buttons = new List<Button>();
                var entries = new List<Button>();
                var portals = new List<Image>();
                var names = new List<Text>();
                var locks = new List<GameObject>();
                var progress = new List<Text>();
                var attempts = new List<Text>();
                for (var i = 0; i < 4; i++)
                {
                    var path = "Gate " + i;
                    buttons.Add(Find(contents, path)?.GetComponent<Button>());
                    entries.Add(Find(contents, path + "/Enter")?.GetComponent<Button>());
                    portals.Add(Find(contents, path + "/Portal")?.GetComponent<Image>());
                    names.Add(Find(contents, path + "/Name")?.GetComponent<Text>());
                    locks.Add(Find(contents, path + "/Lock")?.gameObject);
                    progress.Add(Find(contents, path + "/Progress")?.GetComponent<Text>());
                    attempts.Add(Find(contents, path + "/Attempts")?.GetComponent<Text>());
                }

                SetArray(so, "gateButtons", buttons);
                SetArray(so, "gateEntryButtons", entries);
                SetArray(so, "gatePortals", portals);
                SetArray(so, "gateNames", names);
                SetArray(so, "gateLocks", locks);
                SetArray(so, "gateProgress", progress);
                SetArray(so, "gateAttempts", attempts);
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[Dungeons] 已生成并绑定 " + prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        static Transform Find(GameObject root, string path)
        {
            return root.transform.Find(path);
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
