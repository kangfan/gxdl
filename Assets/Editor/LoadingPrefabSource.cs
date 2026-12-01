using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    public static class LoadingPrefabSource
    {
        const string SkinPath = "Assets/Resources/Game/Guxu/Expansion/UI/EntryLoadingCinematicR02/";
        const string Panel = "Loading Controls";
        const string Track = Panel + "/Loading Track";
        static readonly Color Gold = new Color(.98f, .87f, .61f);
        static readonly Color Cream = new Color(.97f, .95f, .85f);

        [MenuItem("Gxdl/UI/生成/加载界面")]
        static void Generate() => Build();

        public static string Build()
        {
            using var builder = new UiPrefabBuilder("LoadingView", new Vector2(750, 1334));
            AnchorUtility.Apply(builder.Root, AnchorPreset.Stretch, Vector2.zero, Vector2.zero);

            var background = Skin(builder.AnchoredNode("", "Loading Background", AnchorPreset.Center, new Vector2(750, 1334)), "loading-background");
            background.raycastTarget = true;
            var mist = new Image[2];
            for (int i = 0; i < mist.Length; i++)
                mist[i] = Skin(builder.AnchoredNode("", "Loading Mist " + i, AnchorPreset.Center, new Vector2(760 + i * 140, 175 + i * 40)), "loading-mist");
            var motes = new Image[7];
            for (int i = 0; i < motes.Length; i++)
            {
                float size = 6 + i % 3 * 3;
                motes[i] = Skin(builder.Node("", "Loading Petal " + i, 0, 0, size, size), "loading-spark");
            }

            Skin(builder.Node("", "Loading Title Accent", 171, 49, 408, 130), "loading-title-accent");
            var title = builder.TextNode("", "Loading Logo", 74, 124, 602, 112, "古墟大陆", 98, Color.white, TextAnchor.MiddleCenter);
            title.gameObject.AddComponent<GuxuGoldTitle>();
            Shadow(title, 2f);
            var shade = builder.AnchoredNode("", "Loading Lower Shade", AnchorPreset.StretchBottom, new Vector2(0, 355));
            shade.gameObject.AddComponent<GuxuStoryShade>().raycastTarget = false;
            shade.gameObject.AddComponent<Gxdl.Modules.UiViewportBackground>().ConfigureBottomGradient(979);

            builder.AnchoredNode("", Panel, AnchorPreset.BottomCenter, new Vector2(610, 194), new Vector2(0, 144));
            var percent = builder.TextNode(Panel, "Loading Percent", 395, 0, 132, 43, "0%", 31, Gold, TextAnchor.MiddleRight);
            Shadow(percent, 1f);

            var frame = Skin(builder.Node(Panel, "Loading Frame", 3, 53, 604, 46), "loading-track");
            frame.type = Image.Type.Sliced;
            builder.Node(Panel, "Loading Track", 60, 64, 490, 23);
            var fill = Skin(builder.Node(Track, "Loading Fill", 0, 0, 490, 23), "loading-fill");
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0;
            var head = Skin(builder.Node(Track, "Loading Progress Glow", -26, -12, 52, 47), "loading-head");
            var ready = Skin(builder.CenteredNode(Panel, "Loading Ready", 578, 76, 72, 72), "loading-ready");
            head.color = ready.color = new Color(1, 1, 1, 0);
            Skin(builder.Node(Panel, "Loading Phase Rule Left", 28, 138, 100, 10), "loading-divider");
            Skin(builder.Node(Panel, "Loading Phase Rule Right", 482, 138, 100, 10), "loading-divider");
            var phase = builder.TextNode(Panel, "Loading Phase", 116, 122, 378, 42, "", 25, Cream, TextAnchor.MiddleCenter);
            Shadow(phase, 1f);

            var screen = builder.Root.gameObject.AddComponent<GuxuLoadingScreen>();
            var fields = new SerializedObject(screen);
            Set(fields, "background", background);
            Set(fields, "frame", frame);
            Set(fields, "fill", fill);
            Set(fields, "head", head);
            Set(fields, "ready", ready);
            Set(fields, "percent", percent);
            Set(fields, "phase", phase);
            Set(fields, "petals", motes);
            Set(fields, "mist", mist);
            fields.ApplyModifiedPropertiesWithoutUndo();
            return builder.Save("Assets/Resources/" + GuxuLoadingScreen.PrefabPath + ".prefab");
        }

        static Image Skin(RectTransform node, string key)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + key + ".png");
            if (!sprite) throw new InvalidOperationException("Missing Loading sprite: " + key);
            var image = node.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        static void Shadow(Text text, float size)
        {
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.025f, .08f, .095f, .92f);
            shadow.effectDistance = new Vector2(size, -size);
        }

        static void Set(SerializedObject fields, string name, UnityEngine.Object value) => fields.FindProperty(name).objectReferenceValue = value;

        static void Set(SerializedObject fields, string name, Image[] images)
        {
            var array = fields.FindProperty(name);
            array.arraySize = images.Length;
            for (int i = 0; i < images.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = images[i];
        }
    }
}
