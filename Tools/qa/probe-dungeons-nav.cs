// 探针：Play 内初始化推进。Login 阶段执行编辑器测试登录（与 flowcheck 普通回归同入口）；
// CanPlay 后打开资源秘境 prefab 页。不做任何等待循环（同步探针禁止阻塞主线程）。
var sb = new System.Text.StringBuilder();
var game = GxdlGame.Instance;
if (game == null) { sb.Append("no-instance"); }
else
{
    sb.Append("stage=" + game.EntryStage);
    if (game.EntryStage.ToString() == "Login")
    {
        var session = UnityEngine.Object.FindObjectOfType<GuxuAccountSession>();
        if (session != null) { session.LoginEditorPreview(); sb.Append(";login=issued"); }
        else sb.Append(";session=missing");
    }
    else if (game.EntryStage.ToString() == "Opening")
    {
        foreach (var button in UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Button>(true))
        {
            if (!button.gameObject.activeInHierarchy) continue;
            var label = button.GetComponentInChildren<UnityEngine.UI.Text>();
            if (label != null && label.text != null && label.text.Contains("跳过")) { button.onClick.Invoke(); sb.Append(";skip=clicked"); break; }
        }
        if (!sb.ToString().Contains("skip")) sb.Append(";skip=button-missing");
    }
    else if (game.CanPlay && Gxdl.Core.GameBootstrap.Instance != null && Gxdl.Core.GameBootstrap.Instance.UiModules != null)
    {
        game.ShowDungeons();
        sb.Append(";dungeons=shown;expansion=" + (string.IsNullOrEmpty(game.ExpansionScreen) ? "?" : game.ExpansionScreen));
    }
    else sb.Append(";canplay=" + game.CanPlay);
}
System.IO.File.WriteAllText(@"G:/demos/gxdl/Logs/qa/dungeons-fix-20261129/nav-state.txt", sb.ToString());
UnityEngine.Debug.Log("[ProbeNav] " + sb);
