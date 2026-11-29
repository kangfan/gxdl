using System.Collections;
using System.Linq;
using Gxdl;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 保持运行查看：自动以高级体验号（gxdl_high）真实登录并跳过开场，
/// 之后不设 deadline、不自动退 Play，把主界面留在屏上供用户亲自查看/操作。
/// 菜单：GXDL/QA/Keep Playing (high)。退出 Play 由用户手动执行；
/// 查看期间产生的存档写入为正常游玩语义，不做还原。
/// </summary>
[InitializeOnLoad]
public static class GuxuKeepPlaying
{
    const string RunKey = "GXDL.KeepPlaying";
    const string Username = "gxdl_high", Password = "GxdlHigh123!";
    static bool loginSent;
    static float openingSince = -1f;

    static GuxuKeepPlaying()
    {
        EditorApplication.update += Monitor;
    }

    [MenuItem("GXDL/QA/Keep Playing (high)")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        loginSent = false;
        openingSince = -1f;
        SessionState.SetBool("GXDL.Accounts.PhoneTest", true);
        SessionState.SetBool(RunKey, true);
        foreach (string key in new[] { GxdlGame.OpeningStoryKey, GxdlGame.FirstUnsealStoryKey })
            PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
        EditorApplication.isPlaying = true;
    }

    static void Monitor()
    {
        if (!SessionState.GetBool(RunKey, false) || !EditorApplication.isPlaying) return;
        var game = GxdlGame.Instance;
        if (game == null) return;
        var stage = game.EntryStage;
        if (stage == GuxuEntryStage.Login && !loginSent)
        {
            var session = game.GetComponent<GuxuAccountSession>();
            if (session != null)
            {
                session.LoginExperience(Username, Password);
                loginSent = true;
                Debug.Log("[KeepPlaying] 高级号登录已发起");
            }
        }
        else if (stage == GuxuEntryStage.Opening)
        {
            if (openingSince < 0f) openingSince = Time.realtimeSinceStartup;
            else if (Time.realtimeSinceStartup - openingSince > 8f)
            {
                foreach (var button in UnityEngine.Object.FindObjectsOfType<Button>(true))
                {
                    if (!button.gameObject.activeInHierarchy) continue;
                    var label = button.GetComponentInChildren<Text>();
                    if (label != null && label.text != null && label.text.Contains("跳过"))
                    {
                        button.onClick.Invoke();
                        break;
                    }
                }
            }
        }
        else if (game.CanPlay)
        {
            SessionState.SetBool(RunKey, false);
            SessionState.SetBool("GXDL.Accounts.PhoneTest", false);
            Debug.Log("[KeepPlaying] 已进入主界面，保持运行供查看");
        }
    }
}
