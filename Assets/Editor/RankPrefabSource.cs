using System.Collections.Generic;
using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    /// <summary>
    /// 排行榜 prefab 生成器（换皮批次 tower-rank-20261126，零新生成：全复用已有切片）。
    /// 整页底图 ui-bg-fullscreen，题牌 map-title-plate，返回钮 map-btn-back，
    /// 三行记录卡底 map-panel-detail（九宫格）。MVP 展示本机真实记录的三行指标，
    /// 联网排行接入后只换数据源与说明文字，不动结构。
    /// </summary>
    [InitializeOnLoad]
    public static class RankPrefabSource
    {
        public const string PrefabPath = "Assets/Resources/" + UiScreens.Rank + ".prefab";
        const string SkinFolder = "Assets/Resources/Game/Guxu/Expansion/UI/";

        // 行卡用米色卷轴，文字用墨色系保证对比（卡面近原比例显示，卷云角饰完整）。
        static readonly Color RowLabel = new Color(0.42f, 0.26f, 0.03f);
        static readonly Color RowInk = new Color(0.16f, 0.24f, 0.22f);
        static readonly Color RowSub = new Color(0.38f, 0.35f, 0.30f);
        static readonly Color OutlineInk = new Color(0.05f, 0.10f, 0.12f, 0.85f);

        static RankPrefabSource()
        {
            ScreenPrefabKit.Register("Rank", Build);
        }

        [MenuItem("Gxdl/UI/生成/排行榜", priority = 303)]
        public static void Generate()
        {
            var path = Build();
            if (path != null) EditorUtility.DisplayDialog("生成完成", "已生成\n" + path, "确定");
        }

        static Sprite Skin(string key)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SkinFolder + key + ".png");
            if (sprite == null) Debug.LogError("[Rank] 缺少换皮切片：" + SkinFolder + key + ".png");
            return sprite;
        }

        static Image SkinImage(UiPrefabBuilder builder, string parent, string name,
            float x, float y, float width, float height, string key, bool raycast = false)
        {
            var image = builder.Node(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
            image.sprite = Skin(key);
            image.type = Image.Type.Sliced;
            image.enabled = image.sprite != null;
            image.raycastTarget = raycast;
            return image;
        }

        public static string Build()
        {
            using (var builder = new UiPrefabBuilder("RankView",
                new Vector2(UiRootLayout.DesignWidth, UiRootLayout.DesignHeight)))
            {
                var root = builder.Root;
                AnchorUtility.Apply(root, AnchorPreset.Stretch, Vector2.zero, Vector2.zero);
                ScreenPrefabKit.AddRootComponents(root);

                // 功能页整页底图，替换旧深青纯色底。
                var background = builder.AnchoredNode("", "Background", AnchorPreset.Stretch, Vector2.zero)
                    .gameObject.AddComponent<Image>();
                background.sprite = Skin("ui-bg-fullscreen");
                background.color = background.sprite != null ? Color.white : new Color(0.015f, 0.045f, 0.065f);
                background.raycastTarget = false;
                background.gameObject.AddComponent<UiViewportBackground>();

                var back = SkinImage(builder, "", "Back", 18f, 25f, 124f, 52f, "map-btn-back", true);
                back.gameObject.AddComponent<Button>().targetGraphic = back;
                builder.TextNode("Back", "Label", 0f, 0f, 124f, 52f, "返回", 24, ScreenPrefabKit.Cream,
                    TextAnchor.MiddleCenter);

                SkinImage(builder, "", "Name Plate", 140f, 12f, 440f, 84f, "map-title-plate");
                builder.TextNode("", "Title", 150f, 21f, 420f, 64f, "排行榜", 42, ScreenPrefabKit.Gold,
                    TextAnchor.MiddleCenter);
                // 副题/页脚说明落在整页底图亮部（云天/山景），加深色描边保证可读。
                AddOutline(builder.TextNode("", "Subtitle", 65f, 102f, 590f, 37f, "本机记录", 26,
                    ScreenPrefabKit.Cream));

                for (var i = 0; i < 3; i++) BuildRow(builder, i);
                AddOutline(builder.TextNode("", "Note", 15f, 1200f, 690f, 60f, string.Empty, 22,
                    ScreenPrefabKit.Cream, TextAnchor.MiddleCenter));

                var path = builder.Save(PrefabPath);
                AssetDatabase.SaveAssets();
                if (path != null) Bind(path);
                return path;
            }
        }

        static void BuildRow(UiPrefabBuilder builder, int index)
        {
            var name = "Rank " + index;
            var row = builder.Node("", name, 15f, 200f + index * 230f, 690f, 190f);
            // 行底用米色横宽卷轴（两端卷云饰边框 170 完整保留）；map-panel-detail 在 690×190
            // 尺寸下顶部拱饰会被九宫格切花（实拍踩坑），故不用于行卡。
            var plate = row.gameObject.AddComponent<Image>();
            plate.sprite = Skin("tower-panel-detail-wide");
            plate.type = Image.Type.Sliced;
            plate.enabled = plate.sprite != null;
            plate.raycastTarget = false;

            builder.TextNode(name, "Label", 66f, 24f, 300f, 44f, string.Empty, 30, RowLabel);
            builder.TextNode(name, "Value", 66f, 76f, 600f, 54f, string.Empty, 38, RowInk);
            // P2-5：Detail 原贴卡底饰（y136 底=174，卷云底饰自约 165 起），上移 10px 留出间隙。
            builder.TextNode(name, "Detail", 66f, 126f, 620f, 38f, string.Empty, 22, RowSub);
        }

        static void AddOutline(Text text)
        {
            if (text == null) return;
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = OutlineInk;
            outline.effectDistance = new Vector2(1.6f, -1.6f);
        }

        static void Bind(string prefabPath)
        {
            var contents = PrefabUtility.LoadPrefabContents(prefabPath);
            if (contents == null) return;
            try
            {
                var view = contents.GetComponent<RankView>();
                if (view == null) view = contents.AddComponent<RankView>();

                var so = new SerializedObject(view);
                Set(so, "backButton", Find(contents, "Back")?.GetComponent<Button>());
                Set(so, "noteText", Find(contents, "Note")?.GetComponent<Text>());

                var labels = new List<Text>();
                var values = new List<Text>();
                var details = new List<Text>();
                for (var i = 0; i < 3; i++)
                {
                    var path = "Rank " + i;
                    labels.Add(Find(contents, path + "/Label")?.GetComponent<Text>());
                    values.Add(Find(contents, path + "/Value")?.GetComponent<Text>());
                    details.Add(Find(contents, path + "/Detail")?.GetComponent<Text>());
                }
                SetArray(so, "rowLabels", labels);
                SetArray(so, "rowValues", values);
                SetArray(so, "rowDetails", details);
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[Rank] 已生成并绑定 " + prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        static Transform Find(GameObject root, string path) => root.transform.Find(path);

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
