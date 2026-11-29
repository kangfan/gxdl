// 探针：核验重建后 DungeonsView.prefab 的节点坐标、渲染顺序与字段绑定。
var sb = new System.Text.StringBuilder();
var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Resources/UI/DungeonsView.prefab");
if (prefab == null) { sb.Append("PREFAB_NULL"); }
else
{
    sb.Append("heading:");
    foreach (var n in new[] { "Title", "Subtitle", "Refresh" })
    {
        var t = prefab.transform.Find(n) as UnityEngine.RectTransform;
        sb.Append(n + "=" + (t != null ? t.anchoredPosition.y + "," + t.sizeDelta.y : "MISS") + " ");
    }
    var rects = new float[][] {
        new[] { -8f, 186f, 362f, 340f }, new[] { 347f, 181f, 373f, 345f },
        new[] { -20f, 602f, 372f, 359f }, new[] { 331f, 594f, 389f, 367f } };
    var view = prefab.GetComponent("Gxdl.Modules.DungeonsView");
    for (var i = 0; i < 4; i++)
    {
        var gate = prefab.transform.Find("Gate " + i) as UnityEngine.RectTransform;
        sb.Append("|G" + i + ":");
        if (gate == null) { sb.Append("MISS"); continue; }
        sb.Append("gateY=" + gate.anchoredPosition.y);
        var name = gate.Find("Name") as UnityEngine.RectTransform;
        var panel = gate.Find("State Panel") as UnityEngine.RectTransform;
        var prog = gate.Find("Progress") as UnityEngine.RectTransform;
        var att = gate.Find("Attempts") as UnityEngine.RectTransform;
        var lockGo = gate.Find("Lock");
        var rewardA = gate.Find("Reward A");
        sb.Append(" nameY=" + (name != null ? name.anchoredPosition.y.ToString() + "x" + name.sizeDelta.x + "sib" + name.GetSiblingIndex() : "MISS"));
        sb.Append(" panelY=" + (panel != null ? panel.anchoredPosition.y.ToString() + "h" + panel.sizeDelta.y : "MISS"));
        sb.Append(" progY=" + (prog != null ? prog.anchoredPosition.y.ToString() : "MISS"));
        sb.Append(" attY=" + (att != null ? att.anchoredPosition.y.ToString() : "MISS"));
        sb.Append(" lockY=" + (lockGo != null ? (lockGo as UnityEngine.RectTransform).anchoredPosition.y.ToString() : "MISS"));
        sb.Append(" rewardA=" + (rewardA != null ? "STILL_THERE" : "removed"));
        // 渲染顺序：Name 必须晚于 State Panel（sibling index 更大）
        sb.Append(" nameAbovePanel=" + (name != null && panel != null && name.GetSiblingIndex() > panel.GetSiblingIndex()));
        // 绑定：view 序列化字段四数组非空
        if (view != null)
        {
            var so = new UnityEditor.SerializedObject(view);
            var names = so.FindProperty("gateNames");
            var portals = so.FindProperty("gatePortals");
            sb.Append(" bind[" + i + "]=" + (names != null && names.arraySize == 4 && names.GetArrayElementAtIndex(i).objectReferenceValue != null && portals != null && portals.arraySize == 4 && portals.GetArrayElementAtIndex(i).objectReferenceValue != null));
        }
    }
    sb.Append("|view=" + (view != null));
}
System.IO.File.WriteAllText(@"G:/demos/gxdl/Logs/qa/dungeons-fix-20261129/structure-check.txt", sb.ToString());
UnityEngine.Debug.Log("[ProbeDungeonsVerify] " + sb);
