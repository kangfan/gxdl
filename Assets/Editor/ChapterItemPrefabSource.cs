using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    public static class ChapterItemPrefabSource
    {
        public const string PrefabPath = "Assets/Resources/UI/Shared/ChapterItem.prefab";

        [MenuItem("Gxdl/UI/生成/章节卡片")]
        public static void Build()
        {
            using (var builder = new UiPrefabBuilder("ChapterItem", new Vector2(345f, 160f)))
            {
                builder.Root.anchorMin = builder.Root.anchorMax = builder.Root.pivot = Vector2.up;
                builder.ImageNode("", "Card", 0, 0, 345, 160, Color.white);
                builder.ImageNode("", "Lock", 2, 2, 341, 156, new Color(.015f, .03f, .045f, 0f));
                builder.TextNode("", "Index", 13, 24, 25, 72, string.Empty, 15,
                    new Color(.93f, .95f, .98f), TextAnchor.MiddleCenter);
                builder.TextNode("", "Name", 48, 29, 112, 24, string.Empty, 21,
                    new Color32(0x3D, 0x29, 0x1F, 255), TextAnchor.MiddleLeft);
                builder.TextNode("", "Range", 48, 54, 110, 19, string.Empty, 15,
                    new Color32(0x34, 0x24, 0x1F, 255), TextAnchor.MiddleLeft);
                builder.TextNode("", "Progress", 48, 74, 114, 17, string.Empty, 13,
                    new Color32(0x26, 0x3E, 0x37, 255), TextAnchor.MiddleLeft).horizontalOverflow = HorizontalWrapMode.Overflow;
                builder.TextNode("", "Entry", 48, 92, 114, 16, string.Empty, 13,
                    new Color32(0x2E, 0x6E, 0x5C, 255), TextAnchor.MiddleLeft).horizontalOverflow = HorizontalWrapMode.Overflow;
                var hit = builder.Node("", "Hit", 0, 0, 297, 137);
                var graphic = hit.gameObject.AddComponent<UiRaycast>();
                var button = hit.gameObject.AddComponent<Button>();
                button.targetGraphic = graphic;
                var view = builder.Root.gameObject.AddComponent<ChapterItemView>();
                var so = new SerializedObject(view);
                so.FindProperty("card").objectReferenceValue = builder.Root.Find("Card").GetComponent<Image>();
                so.FindProperty("locked").objectReferenceValue = builder.Root.Find("Lock").GetComponent<Image>();
                var fields = new[] { "indexText", "nameText", "rangeText", "progressText", "entryText" };
                var nodes = new[] { "Index", "Name", "Range", "Progress", "Entry" };
                for (var i = 0; i < fields.Length; i++)
                    so.FindProperty(fields[i]).objectReferenceValue = builder.Root.Find(nodes[i]).GetComponent<Text>();
                so.FindProperty("hit").objectReferenceValue = button;
                so.ApplyModifiedPropertiesWithoutUndo();
                builder.Save(PrefabPath);
            }
        }
    }
}
