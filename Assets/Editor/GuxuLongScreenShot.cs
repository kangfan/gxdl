using System;
using System.Collections;
using System.IO;
using System.Linq;
using Gxdl;
using Gxdl.Modules;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 长屏档（720×1600）关键页实拍：主界面 / 十域地图 / 资源秘境 / 战前准备。
/// 复测统一标准要求 720×1280 与长屏两档；本工具只读页面，存档快照整体还原。
/// 回执 Logs/qa/longscreen-shot.txt，截图 Logs/qa/longscreen-shots/。
/// </summary>
[InitializeOnLoad]
public static class GuxuLongScreenShot
{
    const string RunKey = "GXDL.Exp.LongScreenShot";
    const string Key = "GXDL.Accounts.PhoneTest";
    const string Receipt = "Logs/qa/longscreen-shot.txt";
    const string ShotDir = "Logs/qa/longscreen-shots";
    const string Username = "gxdl_high", Password = "GxdlHigh123!";
    static bool running, resApplied;
    static int previousSizeIndex = -1;

    static string Root => Directory.GetParent(Application.dataPath)?.FullName ?? ".";

    static GuxuLongScreenShot()
    {
        EditorApplication.update += Monitor;
        EditorApplication.playModeStateChanged += Restore;
    }

    [MenuItem("GXDL/QA/LongScreen Shot (720x1600)")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode first.");
        string scope = GuxuExperienceAccounts.Scope("high");
        GameRules.SelectAccount(scope);
        GameRules.SelectAccount("");
        foreach (string key in new[] { GxdlGame.OpeningStoryKey, GxdlGame.FirstUnsealStoryKey })
            PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
        Directory.CreateDirectory(Path.Combine(Root, ShotDir));
        File.WriteAllText(Path.Combine(Root, Receipt), "RUNNING " + DateTimeOffset.Now.ToString("O") + "\n");
        SessionState.SetBool(Key, true);
        SessionState.SetBool(RunKey, true);
        SessionState.SetFloat(RunKey + ".deadline", (float)EditorApplication.timeSinceStartup + 420);
        EditorApplication.isPlaying = true;
    }

    static void Monitor()
    {
        if (!SessionState.GetBool(RunKey, false)) return;
        if (EditorApplication.isPlaying && GxdlGame.Instance != null &&
            GxdlGame.Instance.GetComponent<GuxuAccountSession>() != null &&
            GxdlGame.Instance.EntryStage == GuxuEntryStage.Login && !running)
        {
            running = true;
            new GameObject("LongScreen Shot").AddComponent<LongScreenRunner>()
                .StartCoroutine(LongScreenRunner.Guard(Steps(), Receipt));
        }
        if (EditorApplication.timeSinceStartup > SessionState.GetFloat(RunKey + ".deadline", 0))
        {
            File.AppendAllText(Path.Combine(Root, Receipt), "FAIL timeout\n");
            EditorApplication.isPlaying = false;
        }
    }

    static void Restore(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode) return;
        SessionState.SetBool(Key, false);
        ResetResolution();
        if (!SessionState.GetBool(RunKey, false)) return;
        foreach (string key in new[] { GxdlGame.OpeningStoryKey, GxdlGame.FirstUnsealStoryKey })
            PlayerPrefs.DeleteKey(key);
        GameRules.SelectAccount("");
        PlayerPrefs.Save();
        SessionState.SetBool(RunKey, false);
        running = false;
        File.AppendAllText(Path.Combine(Root, Receipt),
            "RESTORED editor account scope " + DateTimeOffset.Now.ToString("O") + "\n");
    }

    static void W(string line) =>
        File.AppendAllText(Path.Combine(Root, Receipt), line + "\n");

    static void ApplyResolution()
    {
        try
        {
            var gameView = EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));
            var prop = gameView.GetType().GetProperty("selectedSizeIndex");
            if (prop != null) previousSizeIndex = prop.GetValue(gameView) is int v ? v : -1;
        }
        catch { }
        try
        {
            PlayModeWindow.SetCustomRenderingResolution(720u, 1600u, "Assets/TempLongScreen.renderTexture");
            resApplied = true;
            W("INFO 渲染分辨率 720x1600 已设置");
        }
        catch (Exception error) { W("WARN 分辨率设置失败 " + error.Message); }
    }

    static void ResetResolution()
    {
        if (!resApplied) return;
        resApplied = false;
        try
        {
            var gameView = EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));
            var prop = gameView.GetType().GetProperty("selectedSizeIndex");
            if (prop != null && previousSizeIndex >= 0) prop.SetValue(gameView, previousSizeIndex);
        }
        catch { }
    }

    static IEnumerator Steps()
    {
        yield return new WaitForSeconds(1f);
        var game = GxdlGame.Instance;
        var account = game.GetComponent<GuxuAccountSession>();

        W("STEP login（LoginExperience 真实链路）");
        account.LoginExperience(Username, Password);
        float end = Time.realtimeSinceStartup + 15f;
        while (!account.CanPlay && Time.realtimeSinceStartup < end) yield return null;
        if (!account.CanPlay) { W("FAIL login msg=" + account.Message); EditorApplication.isPlaying = false; yield break; }
        W("PASS login");
        end = Time.realtimeSinceStartup + 20f;
        while ((game.Rules == null || game.EntryStage == GuxuEntryStage.Loading) && Time.realtimeSinceStartup < end)
            yield return null;
        yield return new WaitForSecondsRealtime(1f);
        end = Time.realtimeSinceStartup + 25f;
        while (!game.CanPlay && Time.realtimeSinceStartup < end)
        {
            var skip = UnityEngine.Object.FindObjectsOfType<Button>(true)
                .FirstOrDefault(b => b.gameObject.activeInHierarchy &&
                    (b.GetComponentInChildren<Text>()?.text ?? "").Contains("跳过"));
            if (skip != null) { skip.onClick.Invoke(); W("INFO 点击跳过剧情"); }
            yield return new WaitForSecondsRealtime(1.5f);
        }
        if (!game.CanPlay || game.Rules == null)
        {
            W("FAIL 进入主界面超时 entry=" + game.EntryStage);
            EditorApplication.isPlaying = false;
            yield break;
        }

        ApplyResolution();
        yield return new WaitForSecondsRealtime(0.8f);

        var backup = JsonConvert.SerializeObject(game.Rules.Save);
        int shot = 0;

        W("STEP 主界面（720x1600）");
        yield return new WaitForSecondsRealtime(0.6f);
        yield return Shot(shot++, "home");

        W("STEP 十域地图");
        game.ShowWorldMap();
        yield return new WaitForSecondsRealtime(1.2f);
        var map = UnityEngine.Object.FindObjectsOfType<WorldMapView>(true)
            .FirstOrDefault(m => m != null && m.gameObject.activeInHierarchy);
        W(map != null ? "PASS WorldMapView 在屏" : "FAIL 世界地图未打开");
        yield return Shot(shot++, "worldmap");

        W("STEP 资源秘境");
        game.ShowDungeons();
        yield return new WaitForSecondsRealtime(1.2f);
        yield return Shot(shot++, "dungeons");

        W("STEP 战前准备（第160关）");
        var stagesProperty = game.GetType().GetProperty("Stages",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var config = stagesProperty?.GetValue(game) as GuxuStageConfig;
        if (config?.stages == null || config.stages.Length < 160)
        {
            W("FAIL 战前准备：关卡表不可用");
            EditorApplication.isPlaying = false;
            yield break;
        }
        game.ShowBattlePrep(config.stages[159]);
        yield return new WaitForSecondsRealtime(1.2f);
        yield return Shot(shot++, "battleprep");

        game.Rules.Save = JsonConvert.DeserializeObject<SaveData>(backup);
        game.Rules.Store();
        W("INFO 存档快照已还原 stage=" + game.Rules.Save.stage);
        W("RESULT DONE");
        yield return new WaitForSecondsRealtime(.5f);
        EditorApplication.isPlaying = false;
    }

    static IEnumerator Shot(int index, string name)
    {
        var path = Path.Combine(ShotDir, index.ToString("00") + "-" + name + ".png");
        var before = DateTime.UtcNow;
        Canvas.ForceUpdateCanvases();
        ScreenCapture.CaptureScreenshot(path);
        var wait = new WaitForSecondsRealtime(0.1f);
        for (var t = 0f; t < 8f; t += 0.1f)
        {
            yield return wait;
            if (File.Exists(path))
            {
                var info = new FileInfo(path);
                if (info.LastWriteTimeUtc >= before.AddSeconds(-1) && info.Length > 10000) break;
            }
        }
        yield return new WaitForSecondsRealtime(0.2f);
    }
}

/// <summary>长屏档专用守卫，异常落盘到回执，复用批次A/B的 ShotRunner 模式。</summary>
public sealed class LongScreenRunner : MonoBehaviour
{
    internal static IEnumerator Guard(IEnumerator steps, string receipt)
    {
        while (true)
        {
            object current = null; bool more;
            try { more = steps.MoveNext(); current = more ? steps.Current : null; }
            catch (Exception error)
            {
                var root = Directory.GetParent(Application.dataPath)?.FullName ?? ".";
                File.AppendAllText(Path.Combine(root, receipt), "EXCEPTION " + error + "\n");
                EditorApplication.isPlaying = false;
                yield break;
            }
            if (!more) yield break;
            yield return current;
        }
    }
}
