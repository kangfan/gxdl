using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gxdl;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 体验账号登录调试：开启 PhoneTest 开关进入 Play，用高级体验账号（gxdl_high）走
/// 账号密码登录链路，产出 Logs/qa/experience-login.txt。体验账号存档按 scope 隔离，
/// 结束后仅恢复原账号 scope 与开场剧情 PlayerPrefs，不动主账号存档。
/// </summary>
[InitializeOnLoad]
public static class GuxuExperienceLoginDebug
{
    const string Key = "GXDL.Accounts.PhoneTest", RunKey = "GXDL.Exp.LoginQA";
    const string Receipt = "Logs/qa/experience-login.txt";
    const string Username = "gxdl_high", Password = "GxdlHigh123!";
    static bool running;

    static string Root => Directory.GetParent(Application.dataPath)?.FullName ?? ".";

    [MenuItem("GXDL/Accounts/Debug Experience Login")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode first.");
        string previous = GameRules.AccountScope;
        SessionState.SetString(RunKey + ".scope", previous);
        foreach (string key in new[] { GxdlGame.OpeningStoryKey, GxdlGame.FirstUnsealStoryKey })
        {
            SessionState.SetInt(RunKey + key, PlayerPrefs.GetInt(key, -1));
            PlayerPrefs.DeleteKey(key);
        }
        PlayerPrefs.Save();
        Directory.CreateDirectory(Path.Combine(Root, "Logs/qa"));
        File.WriteAllText(Path.Combine(Root, Receipt), "RUNNING " + DateTimeOffset.Now.ToString("O") + "\n");
        SessionState.SetBool(Key, true);
        SessionState.SetBool(RunKey, true);
        SessionState.SetFloat(RunKey + ".deadline", (float)EditorApplication.timeSinceStartup + 90);
        EditorApplication.isPlaying = true;
    }

    static GuxuExperienceLoginDebug()
    {
        EditorApplication.update += Monitor;
        EditorApplication.playModeStateChanged += Restore;
    }

    static void Monitor()
    {
        if (!SessionState.GetBool(RunKey, false)) return;
        if (EditorApplication.isPlaying && GxdlGame.Instance != null &&
            GxdlGame.Instance.GetComponent<GuxuAccountSession>() != null &&
            GxdlGame.Instance.EntryStage == GuxuEntryStage.Login && !running)
        {
            running = true;
            new GameObject("Experience Login QA").AddComponent<Runner>().StartCoroutine(Runner.Guard(Steps()));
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
        if (!SessionState.GetBool(RunKey, false)) return;
        foreach (string key in new[] { GxdlGame.OpeningStoryKey, GxdlGame.FirstUnsealStoryKey })
        {
            int saved = SessionState.GetInt(RunKey + key, -1);
            if (saved < 0) PlayerPrefs.DeleteKey(key);
            else PlayerPrefs.SetInt(key, saved);
        }
        GameRules.SelectAccount(SessionState.GetString(RunKey + ".scope", ""));
        PlayerPrefs.Save();
        SessionState.SetBool(RunKey, false);
        running = false;
        File.AppendAllText(Path.Combine(Root, Receipt),
            "RESTORED original account scope and story flags " + DateTimeOffset.Now.ToString("O") + "\n");
    }

    static void Require(bool value, string label)
    {
        if (!value) throw new Exception(label);
        File.AppendAllText(Path.Combine(Root, Receipt), "PASS " + label + "\n");
    }

    static void Click(string name)
    {
        var button = UnityEngine.Object.FindObjectsOfType<Button>(true)
            .Single(b => b.name == name && b.gameObject.activeInHierarchy);
        button.onClick.Invoke();
    }

    static IEnumerator Steps()
    {
        yield return new WaitForSeconds(1f);
        var game = GxdlGame.Instance;
        var account = game.GetComponent<GuxuAccountSession>();
        Require(GuxuPhoneTestLogin.Enabled, "PhoneTest switch enabled in editor");
        Require(!game.CanPlay && game.EntryStage == GuxuEntryStage.Login, "startup requires login");
        Click("Account Login Mode");
        yield return null;
        var username = SetInput("Experience Username", Username);
        var password = SetInput("Experience Password", Password);
        Require(username != null && password != null, "experience inputs visible after mode toggle");
        Click("Experience Login");
        float end = Time.realtimeSinceStartup + 15f;
        while (!account.CanPlay && Time.realtimeSinceStartup < end) yield return null;
        Require(account.CanPlay, "experience login grants CanPlay");
        Require(account.DisplayName == GuxuExperienceAccounts.Label("high") && account.DisplayName == "高级体验账号",
            "display name is 高级体验账号 (actual: " + account.DisplayName + ")");
        Require(account.SaveScope == GuxuExperienceAccounts.Scope("high"), "save scope isolated to high profile");
        end = Time.realtimeSinceStartup + 20f;
        while (game.EntryStage == GuxuEntryStage.Loading && Time.realtimeSinceStartup < end) yield return null;
        Require(game.EntryStage == GuxuEntryStage.Opening, "Loading completes into Opening (actual: " + game.EntryStage + ")");
        yield return new WaitForSecondsRealtime(.3f);
        Click("Skip Story");
        end = Time.realtimeSinceStartup + 15f;
        while (!game.CanPlay && Time.realtimeSinceStartup < end) yield return null;
        Require(game.CanPlay, "skip opening enters Home with premium save");
        var save = game.Rules.Save;
        File.AppendAllText(Path.Combine(Root, Receipt),
            "INFO coins=" + save.coins + " peaches=" + save.peaches + " level=" + save.level +
            " insight=" + save.insight + " forgeOre=" + save.forgeOre + "\n");
        Require(save.coins >= 200000, "premium grant loaded (coins=" + save.coins + ")");
        Require(GameRules.AccountScope == GuxuExperienceAccounts.Scope("high"), "rules bound to high account scope");
        File.AppendAllText(Path.Combine(Root, Receipt), "PASS ALL " + DateTimeOffset.Now.ToString("O") + "\n");
        yield return new WaitForSecondsRealtime(.5f);
        EditorApplication.isPlaying = false;
    }

    static InputField SetInput(string name, string value)
    {
        var field = UnityEngine.Object.FindObjectsOfType<InputField>(true)
            .FirstOrDefault(f => f.name == name && f.gameObject.activeInHierarchy);
        if (field == null) return null;
        field.text = value;
        return field;
    }

    sealed class Runner : MonoBehaviour
    {
        public static IEnumerator Guard(IEnumerator routine)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(routine);
            try
            {
                while (stack.Count > 0)
                {
                    var current = stack.Peek();
                    bool more; object next;
                    try { more = current.MoveNext(); next = more ? current.Current : null; }
                    catch (Exception error)
                    {
                        File.AppendAllText(Path.Combine(
                            Directory.GetParent(Application.dataPath)?.FullName ?? ".", Receipt),
                            "FAIL " + error + "\n");
                        Debug.LogException(error);
                        yield break;
                    }
                    if (!more) { (stack.Pop() as IDisposable)?.Dispose(); continue; }
                    if (next is IEnumerator nested) { stack.Push(nested); continue; }
                    yield return next;
                }
            }
            finally
            {
                while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose();
                EditorApplication.isPlaying = false;
            }
        }
    }
}
