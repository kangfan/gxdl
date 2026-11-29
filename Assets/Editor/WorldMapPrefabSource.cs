using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    /// <summary>
    /// 世界地图 prefab 生成器。
    ///
    /// 页面自有背景、十章切片与实时进度；返回复用共用金色按钮。
    /// </summary>
    [InitializeOnLoad]
    public static class WorldMapPrefabSource
    {
        public const string PrefabPath = "Assets/Resources/" + UiScreens.WorldMap + ".prefab";

        const string SkinPath = "Assets/Resources/Game/Guxu/Expansion/UI/";
        // 分辨率统一改造：720×1280 设计口径（CanvasScaler 与 prefab 坐标同步）。
        const float W = 720f, H = 1280f;

        // 奇数章接入 extended 组（worldmap-fix-20261126/processed/extended，343-345 宽
        // 与偶数族一致）后，10 章全部按原生尺寸显示、零缩放（ACCEPTANCE §10 偏差3 整改）。
        // 卡节点 345×160；两列 x=10 / 365（720 = 10+345+10+345+10）；行距 174（间隔 14）。
        static readonly float[] RowY = { 310f, 484f, 658f, 832f, 1006f };

        // 章卡切片注册表：每章 4 值 = Card 图在卡节点内的 x, y, w, h（原生尺寸，零缩放）。
        // 平移目标：绶带左缘≈卡内 x13、顶缘=y24，牌面左上=卡内 (46,30)，文字锚 (48,29) 全章共用。
        // 绶带/牌面配准来源：Tools/WorldMapRework/verify-extended2.py（奇数=extended）+ measure-even.py（偶数）。
        // ch10 牌面占满整图（亮云区干扰），dy 取 -20 折中：绶带顶卡内 30、图底露 20px 羊皮垫层（偏差已记录）。
        static readonly float[] SliceRect = {
            -11f,  -7f, 345f, 158f,   // ch1  extended 345x158 绶带(26,31)
              0f,  -2f, 345f, 160f,   // ch2  345x160 绶带(13,26)
             -9f,  -2f, 344f, 154f,   // ch3  extended 344x154 绶带(22,26)
             -2f, -13f, 344f, 160f,   // ch4  344x160 绶带(14,37)
            -10f,  -2f, 343f, 154f,   // ch5  extended 343x154 绶带(20,26)
             -2f, -16f, 343f, 160f,   // ch6  343x160 绶带(13,40)
            -10f,  -6f, 343f, 154f,   // ch7  extended 343x154 绶带(26,30)
             -1f,  -9f, 343f, 152f,   // ch8  343x152 绶带(14,33)
            -11f,  -8f, 344f, 160f,   // ch9  extended 344x160 绶带(11,32)
             -1f, -20f, 344f, 160f,   // ch10 344x160 绶带(14,50)
        };

        // 效果图采样（副题/进度墨色较采样值 #787B8A 加深一档，运行期亮云背景上保证可读）
        static readonly Color TitleInk = FromHex(0x7C440B);
        static readonly Color SubtitleInk = FromHex(0x434859);

        static Color FromHex(long value) => new Color(
            ((value >> 16) & 0xFF) / 255f, ((value >> 8) & 0xFF) / 255f, (value & 0xFF) / 255f);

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

        static WorldMapPrefabSource()
        {
            ScreenPrefabKit.Register("WorldMap", Build);
        }

        [MenuItem("Gxdl/UI/生成/世界地图", priority = 301)]
        public static void Generate()
        {
            var path = Build();
            if (path != null) EditorUtility.DisplayDialog("生成完成", "已生成\n" + path, "确定");
        }

        public static string Build()
        {
            using (var builder = new UiPrefabBuilder("WorldMapView", new Vector2(W, H)))
            {
                // 不挂 UiRootLayout：整页按 750x1334 画，缩放交给 FitPage。
                var root = builder.Root;
                AnchorUtility.Apply(root, AnchorPreset.Stretch, Vector2.zero, Vector2.zero);

                var background = builder.ImageNode("", "Background", 0f, 0f, W, H, Color.white);
                background.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + "ui-bg-fullscreen.png");
                background.preserveAspect = false;
                background.raycastTarget = false;
                background.gameObject.AddComponent<UiViewportBackground>();
                background.name = "Background";

                BuildHeader(builder);

                var path = builder.Save(PrefabPath);
                AssetDatabase.SaveAssets();
                if (path != null) Bind(path);
                return path;
            }
        }

        static void BuildHeader(UiPrefabBuilder builder)
        {
            GoldButtonPrefabSource.Create(builder.Root, "Header Back", 18f, 21f, 136f, 46f, "返回", 20);

            // 古墟标题金匾 + 副题（效果图 W7：匾 ~252x73、题字 ~40、副题 ~20）；主线进度为真实存档数据，由 Apply 填。
            SkinImage(builder, "", "Title Plaque", 48f, 190f, 252f, 72f, "ruins-title");
            builder.TextNode("Title Plaque", "World Title", 0f, 4f, 252f, 58f, "古墟", 40, TitleInk,
                TextAnchor.MiddleCenter);
            builder.TextNode("", "World Subtitle", 64f, 270f, 340f, 30f, "挑战古墟，问鼎仙途", 20,
                SubtitleInk, TextAnchor.MiddleLeft);
            var progress = builder.TextNode("", "World Progress", 312f, 206f, 240f, 26f, string.Empty, 16,
                SubtitleInk, TextAnchor.MiddleLeft);
            progress.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        public static void BindChapterTemplate(SerializedObject so)
        {
            var template = AssetDatabase.LoadAssetAtPath<GameObject>(ChapterItemPrefabSource.PrefabPath)?.GetComponent<ChapterItemView>();
            if (!template)
            {
                ChapterItemPrefabSource.Build();
                template = AssetDatabase.LoadAssetAtPath<GameObject>(ChapterItemPrefabSource.PrefabPath)?.GetComponent<ChapterItemView>();
            }
            so.FindProperty("chapterPrefab").objectReferenceValue = template;
            var art = so.FindProperty("chapterArt");
            art.arraySize = 10;
            for (var i = 0; i < 10; i++)
            {
                var entry = art.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("Sprite").objectReferenceValue = Skin("ruins-ch-" + (i + 1));
                entry.FindPropertyRelative("Position").vector2Value = new Vector2(i % 2 == 0 ? 10f : 365f, -RowY[i / 2]);
                entry.FindPropertyRelative("CardRect").rectValue = new Rect(SliceRect[i * 4], SliceRect[i * 4 + 1], SliceRect[i * 4 + 2], SliceRect[i * 4 + 3]);
            }
        }

        static void Bind(string prefabPath)
        {
            var contents = PrefabUtility.LoadPrefabContents(prefabPath);
            if (contents == null) return;
            try
            {
                var view = contents.GetComponent<WorldMapView>();
                if (view == null) view = contents.AddComponent<WorldMapView>();

                var so = new SerializedObject(view);
                Set(so, "backButton", Find(contents, "Header Back") != null ? Find(contents, "Header Back").GetComponent<Button>() : null);
                Set(so, "progressText", FindText(contents, "World Progress"));

                BindChapterTemplate(so);
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[WorldMap] 已生成并绑定 " + prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        static Transform Find(GameObject root, string path) => root.transform.Find(path);

        static Text FindText(GameObject root, string path)
        {
            var node = Find(root, path);
            return node != null ? node.GetComponent<Text>() : null;
        }

        static void Set(SerializedObject so, string field, Object value)
        {
            var property = so.FindProperty(field);
            if (property == null || value == null) return;
            property.objectReferenceValue = value;
        }

    }
}
