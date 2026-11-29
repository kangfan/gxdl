using System.Collections.Generic;
using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    /// <summary>
    /// 遗宝图鉴 prefab 生成器。
    /// 部位格由 CodexEntryRoot 按数据生成，5 品质 × 3 阶级的数值表静态建出，
    /// 表内数值由 CodexView.ApplyTable 在运行时按当前遗域计算后填入。
    /// </summary>
    [InitializeOnLoad]
    public static class CodexPrefabSource
    {
        public const string PrefabPath = "Assets/Resources/" + UiScreens.Codex + ".prefab";
        const string SkinPath = "Assets/Resources/Game/Guxu/Expansion/UI/";

        // 15 行 = 5 品质 × 3 阶级，每 3 行留一道分组间隔。
        const int RowCount = 15;
        const float RowStart = 218f;
        const float RowHeight = 37f;

        // 效果图采样
        static readonly Color TitleInk = FromHex(0x7A3F02);
        static readonly Color HintInk = FromHex(0x453822);
        static readonly Color CellNameInk = FromHex(0x3B1903);

        static Color FromHex(long value) => new Color(
            ((value >> 16) & 0xFF) / 255f, ((value >> 8) & 0xFF) / 255f, (value & 0xFF) / 255f);

        static readonly Color CloseInk = FromHex(0x6E4208);

        static Sprite Skin(string key) => AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + key + ".png");

        static Sprite BgSprite() =>
            AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + "ui-bg-fullscreen.png");

        static Image SkinImage(UiPrefabBuilder builder, string parent, string name,
            float x, float y, float width, float height, string key, bool raycast = false)
        {
            var image = builder.Node(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
            image.sprite = Skin(key);
            image.enabled = image.sprite != null;
            image.raycastTarget = raycast;
            if (key.StartsWith("codex-quality-")) image.preserveAspect = true;
            return image;
        }

        static CodexPrefabSource()
        {
            ScreenPrefabKit.Register("Codex", Build);
        }

        [MenuItem("Gxdl/UI/生成/图鉴", priority = 313)]
        public static void Generate()
        {
            var path = Build();
            if (path != null) EditorUtility.DisplayDialog("生成完成", "已生成\n" + path, "确定");
        }

        public static string Build()
        {
            using (var builder = new UiPrefabBuilder("CodexView",
                new Vector2(UiRootLayout.DesignWidth, UiRootLayout.DesignHeight)))
            {
                var root = builder.Root;
                AnchorUtility.Apply(root, AnchorPreset.Stretch, Vector2.zero, Vector2.zero);
                ScreenPrefabKit.AddRootComponents(root);

                var background = builder.AnchoredNode("", "Background", AnchorPreset.Stretch, Vector2.zero)
                    .gameObject.AddComponent<Image>();
                background.sprite = BgSprite();
                background.raycastTarget = false;
                background.gameObject.AddComponent<UiViewportBackground>();

                BuildHeader(builder);
                BuildEntries(builder);
                BuildTable(builder);

                var path = builder.Save(PrefabPath);
                AssetDatabase.SaveAssets();
                if (path != null) Bind(path);
                return path;
            }
        }

        static void BuildHeader(UiPrefabBuilder builder)
        {
            // 面板大框（图集比例 0.71，显示 620x780 轻微拉伸；720 宽下居中）。
            SkinImage(builder, "", "Codex Panel", 50f, 300f, 620f, 780f, "codex-panel");
            builder.TextNode("Codex Panel", "Title", 152f, 30f, 316f, 44f, "道宝图鉴 · 五品质三阶", 26, TitleInk,
                TextAnchor.MiddleCenter);

            // 关闭钮：图集金色圆形 X，复用 backButton 绑定。
            var backNode = builder.AnchoredNode("", "Header Back", AnchorPreset.TopLeft, new Vector2(42f, 46f), new Vector2(620f, 320f));
            var backImage = backNode.gameObject.AddComponent<Image>();
            backImage.sprite = Skin("codex-close");
            backImage.raycastTarget = true;
            backNode.gameObject.AddComponent<Button>().targetGraphic = backImage;
            builder.TextNode("Header Back", "Label", 0f, 0f, 42f, 46f, string.Empty, 24, ScreenPrefabKit.Cream, TextAnchor.MiddleCenter);

            builder.TextNode("", "Codex Hint", 195f, 402f, 340f, 30f, string.Empty, 18, HintInk);
        }

        static void BuildEntries(UiPrefabBuilder builder)
        {
            builder.Node("", "Codex Entry Root", 0f, 436f, UiRootLayout.DesignWidth, 350f);

        }

        static void BuildTable(UiPrefabBuilder builder)
        {
            var panel = builder.AnchoredNode("", "Tier Table", AnchorPreset.Center, new Vector2(680f, 1080f));
            panel.gameObject.SetActive(false);
            var shade = builder.AnchoredNode("Tier Table", "Shade", AnchorPreset.Center, new Vector2(720f, 1280f)).gameObject.AddComponent<Image>();
            shade.color = new Color(.04f, .10f, .10f, .32f);
            shade.raycastTarget = true;
            shade.gameObject.AddComponent<UiViewportBackground>();
            SkinImage(builder, "Tier Table", "Paper", 0f, 9f, 680f, 1062f, "codex-quality-panel");
            SkinImage(builder, "Tier Table", "Title Plate", 80f, 12f, 520f, 113.75f, "codex-quality-title");
            builder.TextNode("Tier Table", "Title", 100f, 42f, 480f, 52f, string.Empty, 36, FromHex(0x343D34), TextAnchor.MiddleCenter);
            builder.TextNode("Tier Table", "Note", 50f, 116f, 580f, 32f, string.Empty, 20, FromHex(0x686653), TextAnchor.MiddleCenter);
            var headers = new[] { "品质 / 阶级", "攻击力", "生命值", "防御力" };
            var xs = new[] { 62f, 254f, 390f, 526f };
            var widths = new[] { 160f, 104f, 104f, 104f };
            builder.ImageNode("Tier Table", "Header Backing", 44f, 164f, 592f, 42f, new Color(.28f, .37f, .31f, .19f));
            for (var c = 0; c < 4; c++)
                builder.TextNode("Tier Table", "Header " + c, xs[c], 164f, widths[c], 42f, headers[c], 26,
                    FromHex(0x485548), c == 0 ? TextAnchor.MiddleCenter : TextAnchor.MiddleRight);

            builder.Node("Tier Table", "Row Root", 0f, 0f, 680f, 920f);
            for (var quality = 0; quality < 5; quality++)
            {
                var y = RowStart + quality * 136f;
                var keys = new[] { "white", "green", "blue", "purple", "orange" };
                SkinImage(builder, "Tier Table", "Quality " + quality, 57f, y - 1f, 80f, 116f, "codex-quality-" + keys[quality]);
                builder.TextNode("Tier Table/Quality " + quality, "Label", 14f, 31f, 52f, 48f, string.Empty, 32, QualityTextColors[quality], TextAnchor.MiddleCenter);
                SkinImage(builder, "Tier Table", "Divider " + quality, 50f, y + 100f, 580f, 54.375f, "codex-quality-separator");
            }
            for (var i = 0; i < RowCount; i++)
            {
                var path = "Tier Table/Row Root/Row " + i;
                var y = RowStart + i / 3 * 136f + i % 3 * RowHeight;
                var row = builder.Node("Tier Table/Row Root", "Row " + i, 146f, y, 484f, RowHeight);
                var hit = row.gameObject.AddComponent<UiRaycast>();
                var color = QualityTextColors[i / 3];
                builder.TextNode(path, "Label", 0f, 0f, 76f, RowHeight, string.Empty, 26, color, TextAnchor.MiddleCenter);
                builder.TextNode(path, "Attack", 108f, 0f, 104f, RowHeight, string.Empty, 26, color, TextAnchor.MiddleRight);
                builder.TextNode(path, "Hp", 244f, 0f, 104f, RowHeight, string.Empty, 26, color, TextAnchor.MiddleRight);
                builder.TextNode(path, "Defense", 380f, 0f, 104f, RowHeight, string.Empty, 26, color, TextAnchor.MiddleRight);
                var button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = hit;
                button.transition = Selectable.Transition.None;
            }
            var close = builder.AnchoredNode("Tier Table", "Close", AnchorPreset.BottomCenter, new Vector2(320f, 88f), new Vector2(0f, 44f));
            close.gameObject.AddComponent<UiRaycast>();
            var closeImage = SkinImage(builder, "Tier Table/Close", "Art", 0f, 4f, 320f, 80f, "codex-quality-return");
            close.gameObject.AddComponent<Button>().targetGraphic = closeImage;
            builder.TextNode("Tier Table/Close", "Label", 0f, 0f, 320f, 88f, "返回图鉴", 30,
                FromHex(0xF7EBC7), TextAnchor.MiddleCenter);
        }

        static readonly Color[] QualityTextColors = {
            FromHex(0x4E5658), FromHex(0x276044), FromHex(0x285D7E), FromHex(0x6D467D), FromHex(0x915016)
        };

        static void Bind(string prefabPath)
        {
            var contents = PrefabUtility.LoadPrefabContents(prefabPath);
            if (contents == null) return;
            try
            {
                var view = contents.GetComponent<CodexView>();
                if (view == null) view = contents.AddComponent<CodexView>();

                var so = new SerializedObject(view);
                Set(so, "backButton", ButtonAt(contents, "Header Back"));
                Set(so, "hintText", FindText(contents, "Codex Hint"));

                ConfigureEntries(contents, so);

                BindTable(contents, so);
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[Codex] 已生成并绑定 " + prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        static void BindTable(GameObject contents, SerializedObject so)
        {
            Set(so, "tableTitle", FindText(contents, "Tier Table/Title"));
            Set(so, "tableNote", FindText(contents, "Tier Table/Note"));
            Set(so, "tablePanel", Find(contents, "Tier Table"));
            Set(so, "rowRoot", Find(contents, "Tier Table/Row Root"));
            var rowNames = new List<Text>();
            var rowAttack = new List<Text>();
            var rowHp = new List<Text>();
            var rowDefense = new List<Text>();
            var rowButtons = new List<Button>();
            for (var i = 0; i < RowCount; i++)
            {
                var path = "Tier Table/Row Root/Row " + i;
                rowNames.Add(FindText(contents, path + "/Label"));
                rowAttack.Add(FindText(contents, path + "/Attack"));
                rowHp.Add(FindText(contents, path + "/Hp"));
                rowDefense.Add(FindText(contents, path + "/Defense"));
                rowButtons.Add(ButtonAt(contents, path));
            }
            SetArray(so, "rowNames", rowNames);
            SetArray(so, "rowAttack", rowAttack);
            SetArray(so, "rowHp", rowHp);
            SetArray(so, "rowDefense", rowDefense);
            SetArray(so, "rowButtons", rowButtons);
            Set(so, "closeTableButton", ButtonAt(contents, "Tier Table/Close"));
            var qualityLabels = new List<Text>();
            for (var i = 0; i < 5; i++) qualityLabels.Add(FindText(contents, "Tier Table/Quality " + i + "/Label"));
            SetArray(so, "qualityLabels", qualityLabels);
            var colors = so.FindProperty("qualityTextColors");
            colors.arraySize = QualityTextColors.Length;
            for (var i = 0; i < QualityTextColors.Length; i++) colors.GetArrayElementAtIndex(i).colorValue = QualityTextColors[i];
        }

        // 定向替换二级弹窗，保留图鉴主页和用户刚调整的条目根。
        [MenuItem("Gxdl/UI/Upgrade Codex Quality Table")]
        public static void UpgradeTable()
        {
            var stage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.assetPath == PrefabPath)
                throw new System.InvalidOperationException("请先保存并关闭 CodexView prefab 编辑模式，再定向更新品质弹窗。");
            var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                using (var builder = new UiPrefabBuilder("Codex Quality Source", new Vector2(720f, 1280f)))
                {
                    BuildTable(builder);
                    var source = builder.Root.Find("Tier Table");
                    foreach (var image in source.GetComponentsInChildren<Image>(true))
                        if (image.name != "Shade" && image.name != "Header Backing" && image.sprite == null)
                            throw new System.InvalidOperationException("缺少品质弹窗贴图：" + image.name);
                    var old = contents.transform.Find("Tier Table");
                    if (old != null) Object.DestroyImmediate(old.gameObject);
                    var table = Object.Instantiate(source.gameObject, contents.transform, false);
                    table.name = "Tier Table";
                    var so = new SerializedObject(contents.GetComponent<CodexView>());
                    BindTable(contents, so);
                    so.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }

        // 只迁移条目，保留已在 Inspector 中调整的页面与条目美术。
        public static void UpgradeEntries()
        {
            var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var so = new SerializedObject(contents.GetComponent<CodexView>());
                ConfigureEntries(contents, so);
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }

        static void ConfigureEntries(GameObject contents, SerializedObject view)
        {
            const string itemPath = "Assets/Resources/UI/CodexEntryItem.prefab";
            var itemContents = PrefabUtility.LoadPrefabContents(itemPath);
            try
            {
                var item = itemContents.GetComponent<CodexEntryItem>();
                if (item == null) item = itemContents.AddComponent<CodexEntryItem>();
                var itemSo = new SerializedObject(item);
                Set(itemSo, "button", itemContents.GetComponent<Button>());
                Set(itemSo, "icon", FindImage(itemContents, "Icon"));
                Set(itemSo, "nameText", FindText(itemContents, "Name"));
                itemSo.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(itemContents, itemPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(itemContents); }

            var root = Find(contents, "Codex Entry Root");
            for (var i = root.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(root.GetChild(i).gameObject);
            var entries = root.GetComponent<CodexEntryRoot>();
            if (entries == null) entries = root.gameObject.AddComponent<CodexEntryRoot>();
            var entrySo = new SerializedObject(entries);
            Set(entrySo, "itemPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(itemPath).GetComponent<CodexEntryItem>());
            entrySo.ApplyModifiedPropertiesWithoutUndo();
            Set(view, "entryRoot", entries);

            var grid = root.GetComponent<GridLayoutGroup>();
            if (grid == null) grid = root.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(150f, 151f);
            grid.spacing = new Vector2(0f, 16f);
            grid.padding = new RectOffset(60, 60, 0, 0);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            var fitter = root.GetComponent<ContentSizeFitter>();
            if (fitter == null) fitter = root.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        static Transform Find(GameObject root, string path) => root.transform.Find(path);

        static Text FindText(GameObject root, string path)
        {
            var node = Find(root, path);
            return node != null ? node.GetComponent<Text>() : null;
        }

        static Image FindImage(GameObject root, string path)
        {
            var node = Find(root, path);
            return node != null ? node.GetComponent<Image>() : null;
        }

        static Button ButtonAt(GameObject root, string path)
        {
            var node = Find(root, path);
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
