// 诊断探针：GxdlGame 引导为何未执行；可安全兜底（与 GxdlGame.Bootstrap 同逻辑）。
var sb = new System.Text.StringBuilder();
var found = UnityEngine.Object.FindObjectOfType<GxdlGame>();
sb.Append("found=" + (found != null));
sb.Append(";instanceNull=" + (GxdlGame.Instance == null));
sb.Append(";bootstrap=" + (Gxdl.Core.GameBootstrap.Instance != null));
if (found == null && GxdlGame.Instance == null)
{
    new GameObject("古墟大陆").AddComponent<GxdlGame>();
    sb.Append(";manualBoot=issued");
}
var after = UnityEngine.Object.FindObjectOfType<GxdlGame>();
sb.Append(";after=" + (after != null) + " stage=" + (after != null ? after.EntryStage.ToString() : "?"));
System.IO.File.WriteAllText(@"G:/demos/gxdl/Logs/qa/dungeons-fix-20261129/diag.txt", sb.ToString());
UnityEngine.Debug.Log("[ProbeDiag] " + sb);
