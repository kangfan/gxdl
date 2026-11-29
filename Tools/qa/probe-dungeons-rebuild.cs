// 探针：直调 DungeonsPrefabSource.Build() 重建资源秘境 prefab。
// 不走菜单 Gxdl/UI/生成/资源秘境，因 Generate() 结尾的 DisplayDialog 模态弹窗会卡住外部 bridge 调用。
var path = Gxdl.EditorTools.DungeonsPrefabSource.Build();
var go = path != null ? UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path) : null;
var sb = new System.Text.StringBuilder();
sb.Append("path=" + (path ?? "NULL"));
sb.Append(";loaded=" + (go != null));
sb.Append(";view=" + (go != null && go.GetComponent("DungeonsView") != null));
sb.Append(";time=" + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
System.IO.File.WriteAllText(@"G:/demos/gxdl/Logs/qa/dungeons-fix-20261129/rebuild-result.txt", sb.ToString());
UnityEngine.Debug.Log("[ProbeDungeons] rebuild " + sb);
