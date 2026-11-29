using System;
using System.Collections;
using System.IO;
using System.Linq;
using Gxdl;
using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class GuxuBackgroundOwnershipCheck
{
    const string Folder = "Reference/UiBackgroundOwnership20261127";
    const string Report = Folder + "/runtime-check.txt";

    [MenuItem("GXDL/QA/Background Ownership")]
    public static void Run()
    {
        if (!Application.isPlaying || GxdlGame.Instance == null || !GxdlGame.Instance.CanPlay)
            throw new InvalidOperationException("Run from a ready, idle game session.");
        File.WriteAllText(Report, "RUN " + DateTimeOffset.Now.ToString("O") + "\n");
        new GameObject("Background Ownership QA").AddComponent<OpsRunner>()
            .StartCoroutine(OpsRunner.Guard(Steps(), Report));
    }

    static void Check(bool ok, string message)
    {
        File.AppendAllText(Report, (ok ? "PASS " : "FAIL ") + message + "\n");
        if (!ok) throw new Exception(message);
    }

    static T Active<T>() where T : UiModule => UnityEngine.Object.FindObjectsOfType<T>().FirstOrDefault();

    internal static bool Covers(RectTransform rect)
    {
        var canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var corners = new Vector3[4]; rect.GetWorldCorners(corners);
        var min = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
        var max = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
        return min.x <= 1 && min.y <= 1 && max.x >= Screen.width - 1 && max.y >= Screen.height - 1;
    }

    static IEnumerator Steps()
    {
        var game = GxdlGame.Instance;
        var gameViewType = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
        var gameView = EditorWindow.GetWindow(gameViewType);
        var sizeIndex = gameViewType.GetProperty("selectedSizeIndex", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        var originalSize = (int)sizeIndex.GetValue(gameView);
        var savePath = GameRules.SavePath;
        var saveBytes = File.Exists(savePath) ? File.ReadAllBytes(savePath) : null;
        var pages = new (string name, Action open)[] {
            ("home", game.Home), ("residence", game.ShowFinalResidence),
            ("world", game.ShowWorldMap), ("chapter", () => game.ShowChapter(0)),
            ("dungeons", game.ShowDungeons), ("dungeon", () => game.ShowDungeon(0)),
            ("tower", game.ShowTower), ("rank", game.ShowRank), ("growth", game.ShowGrowthHub),
            ("shop", game.ShowShop), ("loadout", game.ShowLoadout), ("codex", game.ShowCodex)
        };
        try
        {
            foreach (var size in new[] { new Vector2Int(720, 1280), new Vector2Int(720, 1600), new Vector2Int(2048, 1536) })
            {
                PlayModeWindow.SetCustomRenderingResolution((uint)size.x, (uint)size.y, "BGOwnershipQA");
                yield return new WaitForSecondsRealtime(0.3f);
                foreach (var page in pages)
                {
                    page.open(); yield return new WaitForSecondsRealtime(0.2f);
                    var modules = UnityEngine.Object.FindObjectsOfType<UiModule>();
                    Check(modules.Length == 1, size + " " + page.name + " one visible module");
                    var pageRect = (RectTransform)modules[0].transform;
                    var canvas = pageRect.GetComponentInParent<Canvas>().rootCanvas;
                    var center = RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, pageRect.TransformPoint(pageRect.rect.center));
                    Check(Mathf.Abs(center.x - Screen.width * 0.5f) < 2 && Mathf.Abs(center.y - Screen.height * 0.5f) < 2,
                        size + " " + page.name + " page content centered");
                    var background = modules[0].GetComponentsInChildren<UiViewportBackground>()
                        .FirstOrDefault(b => b.GetComponent<Image>() != null && b.GetComponent<Image>().sprite != null);
                    Check(background != null && Covers((RectTransform)background.transform), size + " " + page.name + " prefab background covers viewport");
                    Check(GameObject.Find("Page Frame") == null && GameObject.Find("View Backdrop") == null && GameObject.Find("Viewport Background") == null,
                        size + " " + page.name + " no external background");
                    if (page.name == "home" || page.name == "chapter" || page.name == "residence")
                    {
                        ScreenCapture.CaptureScreenshot(Folder + "/" + page.name + "-" + size.x + "x" + size.y + ".png");
                        yield return new WaitForSecondsRealtime(0.15f);
                    }
                }
                game.Home(); yield return new WaitForSecondsRealtime(0.2f);
                var home = Active<HomeView>();
                var homeSprite = home.transform.Find("Background").GetComponent<Image>().sprite;
                Check(homeSprite.name == "home-bg", size + " home owns original home-bg");
                game.Home(); game.ShowWorldMap(); game.Home();
                yield return new WaitForSecondsRealtime(0.2f);
                Check(Active<HomeView>() == home && home.transform.Find("Background").GetComponent<Image>().sprite == homeSprite,
                    size + " same-frame reopen preserves cached home and background");
                game.ShowBag(); yield return new WaitForSecondsRealtime(0.4f);
                Check(Active<BagView>() != null && home.gameObject.activeInHierarchy && UnityEngine.Object.FindObjectsOfType<UiModule>().Length == 2,
                    size + " transparent bag retains source home");
                ScreenCapture.CaptureScreenshot(Folder + "/bag-" + size.x + "x" + size.y + ".png");
                yield return new WaitForSecondsRealtime(0.15f);
                var bag = Active<BagView>();
                bag.GetComponentsInChildren<Button>().First(b => b.name == "BtnClose").onClick.Invoke();
                yield return new WaitForSecondsRealtime(0.6f);
                Check(Active<BagView>() == null && Active<HomeView>() == home, size + " bag close returns home without residue");
                game.ShowChapter(0); yield return new WaitForSecondsRealtime(0.2f);
                var chapter = Active<ChapterMapView>();
                game.ShowBattlePrep(GuxuStageConfig.Load().stages[0]); yield return new WaitForSecondsRealtime(0.2f);
                Check(Active<BattlePrepView>() != null && chapter.gameObject.activeInHierarchy, size + " prep retains source chapter background");
                Active<BattlePrepView>().Close.onClick.Invoke(); yield return new WaitForSecondsRealtime(0.2f);
                Check(Active<BattlePrepView>() == null && Active<ChapterMapView>() == chapter, size + " prep close restores chapter");
                foreach (var legacy in new (string name, Action open)[] { ("forge", () => game.ShowForge(0)), ("talents", () => game.ShowTalents(0)), ("gems", () => game.ShowGems(0)) })
                {
                    legacy.open(); yield return new WaitForSecondsRealtime(0.2f);
                    var background = UnityEngine.Object.FindObjectsOfType<UiViewportBackground>().FirstOrDefault();
                    Check(background != null && background.transform.parent.name == "Screen", size + " " + legacy.name + " uses owned prefab background");
                    // 旧轨按既有构图裁切/延展，检查背景确实覆盖视口。
                    Check(Covers((RectTransform)background.transform), size + " " + legacy.name + " background covers viewport");
                }
            }
            game.Home();
            Check(saveBytes == null ? !File.Exists(savePath) : File.ReadAllBytes(savePath).SequenceEqual(saveBytes), "save unchanged by navigation");
        }
        finally
        {
            sizeIndex.SetValue(gameView, originalSize);
        }
        yield return new WaitForSecondsRealtime(0.3f);
        Check((int)sizeIndex.GetValue(gameView) == originalSize, "Game View size selection restored");
        File.AppendAllText(Report, "RESULT PASS " + DateTimeOffset.Now.ToString("O") + "\n");
    }
}
