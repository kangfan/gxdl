using System.Collections.Generic;
using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    /// <summary>
    /// 秘境详情 prefab 生成器（换皮批次 chapter-dungeon-20261126 + map-20261126）。
    /// 十层难度节点用高铭牌三态切片，坐标与宿主 difficultyPlatforms、
    /// DungeonDetailView.TierPoints 三方同源（左右蛇形排布）。
    /// 已通/当前/锁定铭牌、速通钮、收益页签与底部详情由 DungeonDetailView.Apply 按存档填入。
    /// </summary>
    [InitializeOnLoad]
    public static class DungeonDetailPrefabSource
    {
        public const string PrefabPath = "Assets/Resources/" + UiScreens.DungeonDetail + ".prefab";
        const string SkinPath = "Assets/Resources/Game/Guxu/Expansion/UI/";

        const float HeaderHeight = 180f;
        const float DetailHeight = 250f;
        const float PlaqueWidth = 105f;
        // v4 紧凑网格玉牌（约105×148，与切片 0.74 比例一致）。
        const float PlaqueHeight = 148f;

        static readonly Color Ink = new Color(0.12f, 0.25f, 0.28f);
        static readonly Color NumberInk = new Color(0.18f, 0.25f, 0.3f);
        static readonly Color ChallengeInk = new Color(0.42f, 0.26f, 0.03f);
        // P1-3：页头实时文字用的深墨（浅色花枝/天光底上可读），比面板墨色略暖。
        static readonly Color HeaderInk = new Color(0.25f, 0.17f, 0.07f);

        static DungeonDetailPrefabSource()
        {
            ScreenPrefabKit.Register("DungeonDetail", Build);
        }

        [MenuItem("Gxdl/UI/生成/秘境详情", priority = 304)]
        public static void Generate()
        {
            var path = Build();
            if (path != null) EditorUtility.DisplayDialog("生成完成", "已生成\n" + path, "确定");
        }

        static Sprite Skin(string key)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + key + ".png");
            if (sprite == null) Debug.LogError("[DungeonDetail] 缺少换皮切片：" + SkinPath + key + ".png");
            return sprite;
        }

        static Image SkinImage(UiPrefabBuilder builder, string parent, string name,
            float x, float y, float width, float height, string key, bool raycast = false)
        {
            var image = builder.Node(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
            image.sprite = Skin(key);
            image.enabled = image.sprite != null;
            image.raycastTarget = raycast;
            return image;
        }

        public static string Build()
        {
            using (var builder = new UiPrefabBuilder("DungeonDetailView",
                new Vector2(UiRootLayout.DesignWidth, UiRootLayout.DesignHeight)))
            {
                var root = builder.Root;
                AnchorUtility.Apply(root, AnchorPreset.Stretch, Vector2.zero, Vector2.zero);
                ScreenPrefabKit.AddRootComponents(root);

                // v4 无滚动：整页固定底图（明亮天空+光路贯穿网格区），无分层无撕裂。
                var background = builder.AnchoredNode("", "Background", AnchorPreset.Stretch, Vector2.zero)
                    .gameObject.AddComponent<Image>();
                background.sprite = Skin("dungeon-detail-bg-full");
                background.color = background.sprite != null ? Color.white : new Color(0.035f, 0.13f, 0.18f);
                background.raycastTarget = false;
                background.gameObject.AddComponent<UiViewportBackground>();

                BuildPath(builder);
                BuildHeader(builder);
                BuildDetail(builder);

                var path = builder.Save(PrefabPath);
                AssetDatabase.SaveAssets();
                if (path != null) Bind(path);
                return path;
            }
        }

        static void BuildPath(UiPrefabBuilder builder)
        {
            // v4 紧凑网格：十层节点直挂页面坐标（TierPoints 2×5 直排），无滚动无遮罩无锁定罩。
            for (var i = 0; i < 10; i++) BuildNode(builder, i + 1);
        }

        static void BuildNode(UiPrefabBuilder builder, int tier)
        {
            var point = DungeonDetailView.TierPoints[tier - 1];
            var name = "Node " + tier;
            var left = point.x - PlaqueWidth * 0.5f;
            var top = point.y - PlaqueHeight * 0.5f;

            var button = builder.Node("", name, left, top, PlaqueWidth + 20f, PlaqueHeight + 20f);
            var buttonImage = button.gameObject.AddComponent<Image>();
            buttonImage.color = new Color(0f, 0f, 0f, 0.001f);
            buttonImage.raycastTarget = true;
            var selectable = button.gameObject.AddComponent<Button>();
            selectable.targetGraphic = buttonImage;
            selectable.transition = Selectable.Transition.None;

            // 铭牌三态由运行时切换（dungeon-detail-plate-cleared/current/locked），默认挂当前态占位。
            var plate = builder.ImageNode(name, "Plate", 10f, 10f, PlaqueWidth, PlaqueHeight, Color.white);
            plate.name = "Plate";
            plate.sprite = Skin("dungeon-detail-plate-7-current");
            plate.enabled = plate.sprite != null;

            // 选中态：金椭圆光晕垫在铭牌底部（批次独立切件 halo-selected），运行时按选中切换。
            var ring = builder.Node(name, "Selection", -20f, PlaqueHeight - 50f, PlaqueWidth + 40f, 70f);
            var ringImage = ring.gameObject.AddComponent<Image>();
            ringImage.sprite = Skin("dungeon-detail-halo-selected");
            ringImage.raycastTarget = false;
            ringImage.enabled = ringImage.sprite != null;
            ring.gameObject.SetActive(false);

            // 数字放牌顶空白带，状态文字放牌底横带；文字框与 Plate（x=10, 宽105）对齐保证居中。
            builder.TextNode(name, "Number", 10f, 20f, PlaqueWidth, 34f,
                tier.ToString(), 24, NumberInk, TextAnchor.MiddleCenter);

            var stateText = builder.TextNode(name, "State", 10f, 112f, PlaqueWidth, 28f,
                string.Empty, 16, Ink, TextAnchor.MiddleCenter);
            // P2：锁链暗牌上的浅色字加细描边提升可读性。
            var stateOutline = stateText.gameObject.AddComponent<UnityEngine.UI.Outline>();
            stateOutline.effectColor = new Color(0f, 0f, 0f, 0.55f);
        }

        static void BuildHeader(UiPrefabBuilder builder)
        {
            var header = builder.Node("", "Header", 0f, 0f, 720f, HeaderHeight);
            header.gameObject.AddComponent<Image>().color = Color.clear;

            var back = SkinImage(builder, "Header", "Back", 16f, 22f, 177f, 52f, "map-btn-back", true);
            if (back != null) back.type = Image.Type.Sliced;
            back.gameObject.AddComponent<Button>().targetGraphic = back;
            builder.TextNode("Header/Back", "Label", 0f, 0f, 177f, 52f, "返回", 24, ScreenPrefabKit.Cream, TextAnchor.MiddleCenter);

            // 用户裁定：题匾改透明背景+标题文本（不用题匾图），深墨字保证明亮天空上可读。
            builder.TextNode("Header", "Name", 150f, 19f, 420f, 64f, string.Empty, 40, HeaderInk, TextAnchor.MiddleCenter);

            // 页头 Portal 槽：portal v2 原生高 340-367 远超页头 180 且不得缩放（批次裁定），
            // 本批不挂页头 Portal，节点移除；秘境主题由详情区与总览四门表达。
            // P1-3 返工：页头"今日剩余次数/已通关难度"落在整页底图浅色花枝/天光上，改深墨字保证可读。
            builder.TextNode("Header", "Attempts", 45f, 100f, 630f, 34f, string.Empty, 24, HeaderInk);
            builder.TextNode("Header", "Hint", 25f, 140f, 420f, 30f, "已通关难度可速通", 21, HeaderInk);

            // 用户裁定：收益记录按钮入口删除（History 节点不建，Bind 留空，运行时 null 防御跳过）。
        }

        static void BuildDetail(UiPrefabBuilder builder)
        {
            // v4 底部动作窄条（250 高）：半透明横幅 + 奖励槽单行 + 条件行 + 挑战钮右置。
            var detail = builder.AnchoredNode("", "Detail", AnchorPreset.StretchBottom,
                new Vector2(0f, DetailHeight), Vector2.zero);
            detail.sizeDelta = new Vector2(0f, DetailHeight);
            detail.gameObject.AddComponent<Image>().color = Color.clear;

            var plate = SkinImage(builder, "Detail", "Plate", 11f, 5f, 698f, 240f, "dungeon-detail-panel-detail");
            if (plate != null) plate.type = Image.Type.Sliced;

            // 布局重排：标签独立行避雕饰；槽位行垂直居中；右侧条件行上移、挑战钮板内垂直居中（用户裁定）。
            // 用户裁定：标签下移至槽位行下方（槽底 164，板内安全带至 210）。
            builder.TextNode("Detail", "Reward State", 40f, 166f, 400f, 28f, string.Empty, 19, ScreenPrefabKit.Cream);

            for (var i = 0; i < 4; i++)
            {
                var slotName = "Reward " + i;
                var slot = builder.Node("Detail", slotName, 40f + i * 112f, 76f, 90f, 88f);
                SkinImage(builder, "Detail/" + slotName, "Icon Slot", 0f, 0f, 90f, 88f, "dungeon-detail-slot-reward-" + (i + 1));
                var icon = builder.ImageNode("Detail/" + slotName, "Icon", 24f, 8f, 44f, 46f, Color.white);
                icon.name = "Icon";
                builder.TextNode("Detail/" + slotName, "Value", 2f, 52f, 86f, 34f, string.Empty, 15, Ink, TextAnchor.MiddleCenter);
                slot.gameObject.SetActive(false);
            }

            builder.TextNode("Detail", "Condition", 380f, 170f, 300f, 30f, string.Empty, 17, ScreenPrefabKit.Cream);

            var challenge = SkinImage(builder, "Detail", "Challenge", 395f, 82f, 300f, 76f, "dungeon-detail-btn-challenge", true);
            if (challenge != null) challenge.type = Image.Type.Sliced;
            challenge.gameObject.AddComponent<Button>().targetGraphic = challenge;
            builder.TextNode("Detail/Challenge", "Label", 0f, 0f, 300f, 76f, "挑战", 30, ChallengeInk, TextAnchor.MiddleCenter);

            // 用户裁定：速通按钮屏蔽，Sweep 节点不建（Bind 为空引用，运行时安全跳过）。
        }

        static void Bind(string prefabPath)
        {
            var contents = PrefabUtility.LoadPrefabContents(prefabPath);
            if (contents == null) return;
            try
            {
                var view = contents.GetComponent<DungeonDetailView>();
                if (view == null) view = contents.AddComponent<DungeonDetailView>();

                var so = new SerializedObject(view);
                Set(so, "tierClearedSprite", AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + "dungeon-detail-plate-2-cleared.png"));
                Set(so, "tierCurrentSprite", AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + "dungeon-detail-plate-7-current.png"));
                Set(so, "tierLockedSprite", AssetDatabase.LoadAssetAtPath<Sprite>(SkinPath + "dungeon-detail-plate-1-locked.png"));
                Set(so, "backButton", Find(contents, "Header/Back")?.GetComponent<Button>());
                Set(so, "nameText", Find(contents, "Header/Name")?.GetComponent<Text>());
                Set(so, "attemptsText", Find(contents, "Header/Attempts")?.GetComponent<Text>());
                // v4 紧凑网格：无滚动视口/遮罩/锁定罩（字段留空，View 内 null 防御跳过）。
                Set(so, "detailTitleText", Find(contents, "Detail/Title")?.GetComponent<Text>());
                Set(so, "detailRewardStateText", Find(contents, "Detail/Reward State")?.GetComponent<Text>());
                Set(so, "conditionText", Find(contents, "Detail/Condition")?.GetComponent<Text>());
                Set(so, "challengeButton", Find(contents, "Detail/Challenge")?.GetComponent<Button>());
                Set(so, "challengeText", FindText(contents, "Detail/Challenge/Label")?.GetComponent<Text>());
                Set(so, "sweepButton", Find(contents, "Detail/Sweep")?.GetComponent<Button>());

                var buttons = new List<Button>();
                var plates = new List<Image>();
                var selections = new List<GameObject>();
                var numbers = new List<Text>();
                var states = new List<Text>();
                for (var tier = 1; tier <= 10; tier++)
                {
                    var path = "Node " + tier;
                    buttons.Add(Find(contents, path)?.GetComponent<Button>());
                    plates.Add(Find(contents, path + "/Plate")?.GetComponent<Image>());
                    selections.Add(Find(contents, path + "/Selection")?.gameObject);
                    numbers.Add(Find(contents, path + "/Number")?.GetComponent<Text>());
                    states.Add(Find(contents, path + "/State")?.GetComponent<Text>());
                }

                SetArray(so, "tierButtons", buttons);
                SetArray(so, "tierPlates", plates);
                SetArray(so, "tierSelections", selections);
                SetArray(so, "tierNumbers", numbers);
                SetArray(so, "tierStates", states);

                var slots = new List<GameObject>();
                var slotLabels = new List<Text>();
                var slotIcons = new List<Image>();
                for (var i = 0; i < 4; i++)
                {
                    slots.Add(Find(contents, "Detail/Reward " + i)?.gameObject);
                    slotLabels.Add(Find(contents, "Detail/Reward " + i + "/Value")?.GetComponent<Text>());
                    slotIcons.Add(Find(contents, "Detail/Reward " + i + "/Icon")?.GetComponent<Image>());
                }

                SetArray(so, "detailSlots", slots);
                SetArray(so, "detailSlotLabels", slotLabels);
                SetArray(so, "detailSlotIcons", slotIcons);
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[DungeonDetail] 已生成并绑定 " + prefabPath);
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

        static Text FindText(GameObject root, string path) => Find(root, path)?.GetComponent<Text>();

        static Image ImageOf(GameObject root, string path) => Find(root, path)?.GetComponent<Image>();

        static void Set(SerializedObject so, string field, Object value)
        {
            var property = so.FindProperty(field);
            if (property == null || value == null)
            {
                if (property == null) Debug.LogError("[DungeonDetail] Bind 字段缺失：" + field);
                return;
            }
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
