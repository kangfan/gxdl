// 探针：总览页数据实证。打开秘境总览，dump 内存存档值与屏上全部 Text，对照状态板渲染。
var sb = new System.Text.StringBuilder();
var game = GxdlGame.Instance;
if (game == null || game.Rules == null) { sb.Append("no-game"); }
else
{
    var save = game.Rules.Save;
    sb.Append("save: stage=" + save.stage + " clears=[" + string.Join(",", save.dungeonClears) + "] claims=[" + string.Join(",", save.dungeonClaims) + "] highest=" + game.Rules.HighestClear);
    game.ShowDungeons();
    sb.Append(" | expansion=" + game.ExpansionScreen);
    var texts = UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Text>();
    var hits = new System.Collections.Generic.List<string>();
    foreach (var t in texts)
    {
        if (t == null || !t.gameObject.activeInHierarchy || string.IsNullOrEmpty(t.text)) continue;
        if (t.text.Contains("/ 10") || t.text.Contains("剩余") || t.text.Contains("已通关") || t.text.Contains("开放") || t.text.Contains("解锁") || t.name == "Name" || t.name == "Progress" || t.name == "Attempts")
            hits.Add(t.name + "='" + t.text + "' parent=" + (t.transform.parent != null ? t.transform.parent.name : "?"));
    }
    sb.Append(" | texts(" + hits.Count + "): " + string.Join(" ;; ", hits.ToArray()));
}
System.IO.File.WriteAllText(@"G:/demos/gxdl/Logs/qa/dungeons-fix-20261129/dump-state.txt", sb.ToString());
UnityEngine.Debug.Log("[ProbeDump] " + sb);
