using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    public static class GoldButtonPrefabSource
    {
        public const string PrefabPath = "Assets/Resources/UI/Shared/GoldButton.prefab";
        public const string SpritePath = "Assets/Resources/Game/Guxu/Expansion/UI/HomeReskin/home_btn_pofen.png";

        [MenuItem("Gxdl/UI/生成/共用金色按钮")]
        public static void Build()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
            var border = new Vector4(72f, 0f, 72f, 0f);
            if (importer.spriteBorder != border) { importer.spriteBorder = border; importer.SaveAndReimport(); }
            using (var builder = new UiPrefabBuilder("GoldButton", new Vector2(331f, 111f)))
            {
                var root = builder.Root;
                root.gameObject.AddComponent<UiRaycast>().raycastTarget = true;
                var art = builder.AnchoredNode("", "Art", AnchorPreset.Stretch, Vector2.zero).gameObject.AddComponent<Image>();
                art.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
                art.type = Image.Type.Sliced;
                art.raycastTarget = false;
                art.gameObject.AddComponent<UiGoldButtonArt>();
                var button = root.gameObject.AddComponent<Button>();
                button.targetGraphic = art;
                button.transition = Selectable.Transition.ColorTint;
                var label = builder.TextNode("", "Label", 0f, 0f, 331f, 111f, string.Empty, 24,
                    new Color(.25f, .14f, .05f), TextAnchor.MiddleCenter);
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = new Vector2(12f, 4f);
                label.rectTransform.offsetMax = new Vector2(-12f, -4f);
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 16;
                label.resizeTextMaxSize = 24;
                builder.Save(PrefabPath);
            }
        }

        public static Button Create(Transform parent, string name, float x, float y, float width, float height, string text, int fontSize)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!prefab) { Build(); prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath); }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = name;
            var rect = (RectTransform)instance.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            var label = instance.GetComponentInChildren<Text>();
            label.text = text;
            label.fontSize = label.resizeTextMaxSize = fontSize;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            PrefabUtility.RecordPrefabInstancePropertyModifications(rect);
            PrefabUtility.RecordPrefabInstancePropertyModifications(label);
            return instance.GetComponent<Button>();
        }
    }
}
