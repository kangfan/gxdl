// 探针：内存隔离构造锁定态（不改磁盘存档，不调 Store），刷新秘境页供截图。
var game = GxdlGame.Instance;
var sb = new System.Text.StringBuilder();
if (game == null || game.Rules == null) { sb.Append("no-game"); }
else
{
    var save = game.Rules.Save;
    save.stage = 1;
    for (var i = 0; i < save.dungeonClears.Length; i++) save.dungeonClears[i] = 0;
    for (var i = 0; i < save.dungeonClaims.Length; i++) save.dungeonClaims[i] = 0;
    game.ShowDungeons();
    sb.Append("highestClear=" + game.Rules.HighestClear + ";reshown;dungeons=" + game.ExpansionScreen);
}
System.IO.File.WriteAllText(@"G:/demos/gxdl/Logs/qa/dungeons-fix-20261129/locked-state.txt", sb.ToString());
UnityEngine.Debug.Log("[ProbeLocked] " + sb);
