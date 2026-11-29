using System;
using System.Collections;
using System.IO;
using System.Linq;
using Gxdl;
using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    // 仅编辑器的内存存档夹具；保留真实图鉴控制器与 EventSystem 点击路径。
    [InitializeOnLoad]
    public static class CodexQualityCheck
    {
        const string Evidence = "Reference/CodexQuality20261127-r01/";
        static GxdlGame game;
        static GameRules originalRules;
        static GameRules testRules;
        static string testSavePath;
        static int previousSizeIndex = -1;
        static bool checking;

        static CodexQualityCheck()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingPlayMode) Close();
            };
        }

        [MenuItem("Gxdl/QA/Open Codex Quality Preview")]
        public static void Open()
        {
            if (!EditorApplication.isPlaying) throw new InvalidOperationException("请先进入 Play（停留登录页即可）。");
            if (game != null) return;
            var current = GxdlGame.Instance;
            if (current == null || current.GetComponent<GuxuAccountSession>() == null)
                throw new InvalidOperationException("请等待三秒健康提示结束、登录页初始化完成，再打开图鉴测试夹具。");
            game = current;
            originalRules = game.Rules;
            var scope = GameRules.AccountScope;
            try
            {
                GameRules.SelectAccount(Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"));
                testRules = new GameRules(OriginalConfig.Load(), null, 123);
                testSavePath = GameRules.SavePath;
            }
            finally { GameRules.SelectAccount(scope); }
            typeof(GxdlGame).GetProperty("Rules").GetSetMethod(true).Invoke(game, new object[] { testRules });
            var window = EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));
            previousSizeIndex = (int)window.GetType().GetProperty("selectedSizeIndex").GetValue(window);
            game.ShowCodex();
            Debug.Log("[CodexQuality] 隔离图鉴已打开，真实登录状态未修改；结束执行 Close Codex Quality Preview。");
        }

        public static void SetBand(int band)
        {
            Require(game != null && testRules != null, "Preview is not open");
            foreach (var gear in testRules.Save.gear) gear.lootBand = Mathf.Clamp(band, 0, 9);
        }

        public static void Click(string relativePath)
        {
            Canvas.ForceUpdateCanvases();
            var view = UnityEngine.Object.FindObjectsOfType<CodexView>().Single(v => v.gameObject.activeInHierarchy);
            var target = view.transform.Find(relativePath);
            Require(target != null && target.gameObject.activeInHierarchy, "Target is not visible: " + relativePath);
            var canvas = view.GetComponentInParent<Canvas>();
            var rect = target.GetComponent<RectTransform>();
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var point = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
            var pointer = new PointerEventData(EventSystem.current) { position = point, button = PointerEventData.InputButton.Left };
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Require(hits.Count > 0, "No raycast hit: " + relativePath);
            var hit = hits[0].gameObject;
            Require(hit.transform == target || hit.transform.IsChildOf(target), "Click blocked by " + hit.name);
            ExecuteEvents.ExecuteHierarchy(hit, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(hit, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.ExecuteHierarchy(hit, pointer, ExecuteEvents.pointerClickHandler);
        }

        [MenuItem("Gxdl/QA/Check Codex Quality Preview")]
        public static void Check()
        {
            Require(game != null && testRules != null, "Preview is not open");
            Require(!checking, "Check already running");
            checking = true;
            game.StartCoroutine(Guard(CheckSteps()));
        }

        static IEnumerator Guard(IEnumerator steps)
        {
            while (true)
            {
                var next = false;
                Exception error = null;
                try { next = steps.MoveNext(); }
                catch (Exception exception) { error = exception; }
                if (error != null)
                {
                    File.AppendAllText(Evidence + "technical-check.txt", DateTime.UtcNow.ToString("O") + " FAIL " + error + "\n");
                    Debug.LogException(error);
                    checking = false;
                    yield break;
                }
                if (!next) { checking = false; yield break; }
                yield return steps.Current;
            }
        }

        static IEnumerator CheckSteps()
        {
            var page = UnityEngine.Object.FindObjectsOfType<CodexView>().Single(v => v.gameObject.activeInHierarchy);
            if (page.transform.Find("Tier Table").gameObject.activeSelf) { Click("Tier Table/Close"); yield return new WaitForSecondsRealtime(.15f); }
            var items = page.GetComponentsInChildren<CodexEntryItem>();
            Require(items.Length == EquipmentTiers.Names.Length, "Codex item count changed");
            var colors = new[] { "4E5658", "276044", "285D7E", "6D467D", "915016" };
            var rowsChecked = 0;
            foreach (var band in new[] { 0, 9 })
            {
                SetBand(band);
                for (var slot = 0; slot < items.Length; slot++)
                {
                    Click("Codex Entry Root/" + items[slot].name);
                    yield return new WaitForSecondsRealtime(.15f);
                    var table = page.transform.Find("Tier Table");
                    Require(table.gameObject.activeSelf, "Table did not open");
                    Require(table.Find("Title").GetComponent<Text>().text.Contains(EquipmentTiers.Names[slot]), "Stale title");
                    Require(table.Find("Note").GetComponent<Text>().text.Contains("遗域等级 " + (band + 1)), "Stale loot band");
                    for (var rowIndex = 0; rowIndex < EquipmentTiers.All.Length; rowIndex++)
                    {
                        var tier = EquipmentTiers.All[rowIndex];
                        var expected = new Gear { slot = slot, quality = tier.quality, level = tier.level, lootBand = band };
                        EquipmentTiers.Apply(expected);
                        var row = table.Find("Row Root/Row " + rowIndex);
                        var values = new[] { tier.level + "阶", expected.attack.ToString(), expected.hp.ToString(), expected.defense.ToString() };
                        var paths = new[] { "Label", "Attack", "Hp", "Defense" };
                        for (var column = 0; column < paths.Length; column++)
                        {
                            var text = row.Find(paths[column]).GetComponent<Text>();
                            Require(text.text == values[column], "Wrong displayed value");
                            Require(ColorUtility.ToHtmlStringRGB(text.color) == colors[tier.quality - 1], "Wrong quality text color");
                            Require(text.preferredWidth <= text.rectTransform.rect.width + 1f && text.preferredHeight <= text.rectTransform.rect.height + 1f, "Text clipped: " + text.text);
                        }
                        rowsChecked++;
                    }
                    Require(page.CloseTable.GetComponent<RectTransform>().rect.height >= 88f, "Return hit area too small");
                    Click("Tier Table/Close");
                    yield return new WaitForSecondsRealtime(.15f);
                    Require(!table.gameObject.activeSelf, "Return did not close only table");
                    Require(page.gameObject.activeInHierarchy && page.GetComponentsInChildren<CodexEntryItem>().Length == items.Length, "Return lost or duplicated codex");
                }
            }
            SetBand(7);
            Click("Codex Entry Root/" + items[0].name);
            yield return new WaitForSecondsRealtime(.15f);
            var report = DateTime.UtcNow.ToString("O") + " PASS screen=" + Screen.width + "x" + Screen.height + " rows=" + rowsChecked + "; real pointer raycasts, 12 slots, bands 0/9, rule values, quality colors, text bounds, title/note refresh, 24 open/return transitions. Editor-only in-memory fixture; no login or PlayerPrefs mutation.";
            File.AppendAllText(Evidence + "technical-check.txt", report + Environment.NewLine);
            Debug.Log(report);
        }

        public static void CheckViewport()
        {
            var page = UnityEngine.Object.FindObjectsOfType<CodexView>().Single(v => v.gameObject.activeInHierarchy);
            var table = page.transform.Find("Tier Table").GetComponent<RectTransform>();
            Require(table.gameObject.activeSelf, "Open table before viewport check");
            var canvas = page.GetComponentInParent<Canvas>();
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var shade = table.Find("Shade").GetComponent<RectTransform>();
            foreach (var point in new[] { new Vector2(1, 1), new Vector2(Screen.width - 1, 1), new Vector2(1, Screen.height - 1), new Vector2(Screen.width - 1, Screen.height - 1) })
            {
                Require(RectTransformUtility.RectangleContainsScreenPoint(shade, point, camera), "Shade does not cover screen corner");
                var hits = new System.Collections.Generic.List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
                Require(hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(table), "Pointer passes through modal shade");
            }
            var corners = new Vector3[4];
            table.GetWorldCorners(corners);
            foreach (var corner in corners)
            {
                var point = RectTransformUtility.WorldToScreenPoint(camera, corner);
                Require(point.x >= -1 && point.y >= -1 && point.x <= Screen.width + 1 && point.y <= Screen.height + 1, "Table outside viewport");
            }
            File.AppendAllText(Evidence + "technical-check.txt", DateTime.UtcNow.ToString("O") + " PASS viewport=" + Screen.width + "x" + Screen.height + " full shade raycast coverage and panel bounds\n");
        }

        [MenuItem("Gxdl/QA/Close Codex Quality Preview")]
        public static void Close()
        {
            if (game != null)
            {
                var page = UnityEngine.Object.FindObjectsOfType<CodexView>().FirstOrDefault(v => v.gameObject.activeInHierarchy);
                if (page != null) page.ShowTable(false);
                typeof(GxdlGame).GetProperty("Rules").GetSetMethod(true).Invoke(game, new object[] { originalRules });
            }
            if (previousSizeIndex >= 0)
            {
                var window = EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));
                window.GetType().GetProperty("selectedSizeIndex").SetValue(window, previousSizeIndex);
            }
            // 仅清理本夹具随机作用域产生的文件，绝不触碰原账号路径。
            if (!string.IsNullOrEmpty(testSavePath))
                foreach (var suffix in new[] { "", ".tmp", ".bak" })
                    if (File.Exists(testSavePath + suffix)) File.Delete(testSavePath + suffix);
            game = null;
            originalRules = testRules = null;
            testSavePath = null;
            previousSizeIndex = -1;
            checking = false;
        }

        static void Require(bool value, string message)
        {
            if (!value) throw new InvalidOperationException("[CodexQuality] " + message);
        }
    }
}
