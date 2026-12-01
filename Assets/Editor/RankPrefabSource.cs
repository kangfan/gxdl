using System;
using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    [InitializeOnLoad]
    public static class RankPrefabSource
    {
        public const string PrefabPath = "Assets/Resources/" + UiScreens.Rank + ".prefab";
        const string SkinFolder = "Assets/Resources/Game/Guxu/Expansion/UI/RankingRedesign/";
        const float RowHeight = 64f;
        const float ListHeight = 636f;
        static readonly Color Ink = new Color(.12f, .22f, .21f);
        static readonly Color Brown = new Color(.28f, .16f, .07f);
        static readonly Color Jade = new Color(.15f, .37f, .29f);
        static readonly Color Rule = new Color(.60f, .48f, .24f, .27f);

        static RankPrefabSource() => ScreenPrefabKit.Register("Rank", Build);

        [MenuItem("Gxdl/UI/生成/排行榜", priority = 303)]
        public static void Generate() => Build();

        public static string Build()
        {
            using (var builder = new UiPrefabBuilder("RankView", new Vector2(720, 1280)))
            {
                AnchorUtility.Apply(builder.Root, AnchorPreset.Stretch, Vector2.zero, Vector2.zero);
                ScreenPrefabKit.AddRootComponents(builder.Root);
                var background = builder.AnchoredNode("", "Background", AnchorPreset.Stretch, Vector2.zero);
                var backdrop = background.gameObject.AddComponent<Image>();
                backdrop.sprite = Skin("rank-bg");
                backdrop.raycastTarget = false;
                background.gameObject.AddComponent<UiViewportBackground>()
                    .ConfigureCoverAspect(backdrop.sprite.rect.width / backdrop.sprite.rect.height);

                var hit = builder.Node("", "Back", 21, 12, 136, 88).gameObject.AddComponent<UiRaycast>();
                var back = hit.gameObject.AddComponent<Button>();
                back.targetGraphic = hit;
                back.transition = Selectable.Transition.None;
                Art(builder, "Back", "Face", 0, 12, 126, 57, "rank-back");
                Label(builder, "Back", "Label", 6, 12, 114, 57, "‹ 返回", 28, ScreenPrefabKit.Cream);

                Art(builder, "", "Name Plate", 163, 66, 394, 91, "rank-title");
                Label(builder, "Name Plate", "Title", 30, 6, 334, 76, "排行榜", 48, ScreenPrefabKit.Gold);

                Art(builder, "", "Table", 32, 190, 656, 800, "rank-panel");
                Art(builder, "Table", "Header", 24, 52, 608, 46, "rank-header");
                Label(builder, "Table/Header", "Rank Column", 22, 0, 98, 46, "名次", 28, Jade);
                Label(builder, "Table/Header", "Name Column", 152, 0, 260, 46, "昵称", 28, Jade, TextAnchor.MiddleLeft);
                Label(builder, "Table/Header", "Power Column", 414, 0, 163, 46, "基础战力", 28, Jade, TextAnchor.MiddleRight);
                var list = BuildList(builder);
                Art(builder, "", "Player", 35, 1037, 650, 127, "rank-player");
                Art(builder, "Player", "Badge", 245, -14, 160, 47, "rank-simulation");
                Label(builder, "Player/Badge", "Label", 12, 1, 136, 42, "本人", 27, ScreenPrefabKit.Cream);
                builder.ImageNode("Player", "Rank Separator", 209, 48, 1, 46, Rule);
                builder.ImageNode("Player", "Power Separator", 449, 48, 1, 46, Rule);
                var playerRank = Label(builder, "Player", "Rank", 62, 40, 141, 64, string.Empty, 34, Brown);
                var playerName = Label(builder, "Player", "Nickname", 215, 40, 228, 64, string.Empty, 31, Ink, minimum: 18);
                var playerPower = Label(builder, "Player", "Power", 453, 40, 135, 64, string.Empty, 30, Ink, minimum: 21);

                var view = builder.Root.gameObject.AddComponent<RankView>();
                var binding = new SerializedObject(view);
                Set(binding, "backButton", back);
                Set(binding, "list", list);
                Set(binding, "playerRankText", playerRank);
                Set(binding, "playerNameText", playerName);
                Set(binding, "playerPowerText", playerPower);
                var medals = binding.FindProperty("medalSprites");
                var medalKeys = new[] { "rank-medal-gold", "rank-medal-silver", "rank-medal-bronze" };
                medals.arraySize = medalKeys.Length;
                for (var i = 0; i < medalKeys.Length; i++)
                    medals.GetArrayElementAtIndex(i).objectReferenceValue = Skin(medalKeys[i]);
                binding.ApplyModifiedPropertiesWithoutUndo();
                return builder.Save(PrefabPath);
            }
        }

        static UiList BuildList(UiPrefabBuilder builder)
        {
            const string path = "Table/List";
            var viewport = builder.Node("Table", "List", 22, 107, 612, ListHeight);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<UiRaycast>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            var content = builder.Node(path, "Content", 0, 0, 612, ListHeight);
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 60;

            var track = builder.ImageNode("Table", "Scroll Track", 632, 114, 5, ListHeight - 15, new Color(.15f, .37f, .29f, .17f), true);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            var handle = builder.AnchoredNode("Table/Scroll Track", "Handle", AnchorPreset.Stretch, Vector2.zero).gameObject.AddComponent<Image>();
            handle.color = new Color(.15f, .37f, .29f, .64f);
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            const string templateParent = path + "/Content";
            const string templatePath = templateParent + "/Rank Row Template";
            var template = builder.Node(templateParent, "Rank Row Template", 0, 0, 605, RowHeight);
            var own = builder.ImageNode(templatePath, "Own Marker", 0, 1, 603, RowHeight - 2, new Color(.29f, .55f, .45f, .18f));
            builder.ImageNode(templatePath + "/Own Marker", "Badge", 113, 19, 31, 26, Jade);
            Label(builder, templatePath + "/Own Marker/Badge", "Label", 0, 0, 31, 26, "我", 20, ScreenPrefabKit.Cream);
            builder.ImageNode(templatePath, "Rule", 0, RowHeight - 1, 603, 1, Rule);
            var medal = builder.ImageNode(templatePath, "Medal", 43, 4, 56, 56, Color.white);
            medal.preserveAspect = true;
            var index = Label(builder, templatePath, "Index", 24, 0, 94, RowHeight, string.Empty, 30, Brown);
            var name = Label(builder, templatePath, "Nickname", 155, 0, 260, RowHeight, string.Empty, 28, Ink, TextAnchor.MiddleLeft, 20);
            var power = Label(builder, templatePath, "Power", 416, 0, 164, RowHeight, string.Empty, 29, Ink, TextAnchor.MiddleRight, 21);
            var row = new SerializedObject(template.gameObject.AddComponent<UiRowView>());
            Set(row, "icon", medal);
            Set(row, "indexLabel", index);
            Set(row, "titleText", name);
            Set(row, "valueText", power);
            Set(row, "selectedMark", own.gameObject);
            row.ApplyModifiedPropertiesWithoutUndo();
            template.gameObject.SetActive(false);

            var list = viewport.gameObject.AddComponent<UiList>();
            list.Configure(scroll, content, template, RowHeight, 6);
            return list;
        }

        static Text Label(UiPrefabBuilder builder, string parent, string name, float x, float y, float width, float height,
            string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, int minimum = 0)
        {
            var label = builder.TextNode(parent, name, x, y, width, height, text, size, color, anchor);
            label.supportRichText = false;
            if (minimum > 0)
            {
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = minimum;
                label.resizeTextMaxSize = size;
            }
            return label;
        }

        static Image Art(UiPrefabBuilder builder, string parent, string name, float x, float y, float width, float height, string key)
        {
            var image = builder.ImageNode(parent, name, x, y, width, height, Color.white);
            image.sprite = Skin(key);
            image.type = image.sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
            return image;
        }

        static Sprite Skin(string key) => AssetDatabase.LoadAssetAtPath<Sprite>(SkinFolder + key + ".png")
            ?? throw new InvalidOperationException("缺少排行榜图素 " + key);

        static void Set(SerializedObject binding, string field, UnityEngine.Object value) => binding.FindProperty(field).objectReferenceValue = value;
    }
}
