using System;
using System.IO;
using System.Linq;
using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Gxdl.EditorTools
{
    public static class CodexEntryCheck
    {
        [MenuItem("Gxdl/QA/Check Codex Entries")]
        public static void Run()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CodexPrefabSource.PrefabPath);
            Check(prefab.transform.Find("Codex Entry Root").childCount == 0, "Prefab contains static entries");
            var instance = Object.Instantiate(prefab);
            try
            {
                var view = instance.GetComponent<CodexView>();
                var root = instance.GetComponentInChildren<CodexEntryRoot>();
                var entries = Gxdl.EquipmentTiers.Names.Select(name => new CodexView.EntryCell { Name = name, Enabled = true }).ToArray();
                var snapshot = new CodexView.CodexSnapshot { Entries = entries, Hint = "QA" };
                var selected = -1;
                var calls = 0;
                view.BindCallbacks(index => { selected = index; calls++; }, null);
                view.ApplyEntries(snapshot);
                var initial = root.GetComponentsInChildren<CodexEntryItem>();
                Check(initial.Length == entries.Length, "Real data count mismatch");
                for (var i = 0; i < initial.Length; i++)
                {
                    Check(initial[i].transform.Find("Name").GetComponent<Text>().text == entries[i].Name, "Name mismatch");
                    Check(initial[i].transform.Find("Icon").GetComponent<Image>().sprite == Gxdl.GuxuUiArt.Item(i), "Icon mismatch");
                    initial[i].GetComponent<Button>().onClick.Invoke();
                    Check(selected == i, "Click index mismatch");
                }
                calls = 0;
                view.ApplyEntries(snapshot);
                view.BindCallbacks(index => { selected = index; calls++; }, null);
                Check(root.GetComponentsInChildren<CodexEntryItem>().SequenceEqual(initial), "Refresh duplicated instances");
                initial[0].GetComponent<Button>().onClick.Invoke();
                Check(calls == 1 && selected == 0, "Callbacks duplicated");
                entries[0].Name = "Updated";
                entries[0].Enabled = false;
                view.ApplyEntries(snapshot);
                Check(initial[0].transform.Find("Name").GetComponent<Text>().text == "Updated", "Name did not refresh");
                Check(!initial[0].GetComponent<Button>().interactable, "Disabled state did not refresh");
                initial[0].GetComponent<Button>().OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
                Check(calls == 1, "Disabled item received click");
                view.ApplyEntries(new CodexView.CodexSnapshot { Entries = entries.Take(3).ToArray() });
                Check(root.GetComponentsInChildren<CodexEntryItem>().Length == 3, "Shrink left active entries");
                view.ApplyEntries(default);
                Check(root.GetComponentsInChildren<CodexEntryItem>().Length == 0, "Null entries not cleared");
                entries[0].Enabled = true;
                entries[0].Name = Gxdl.EquipmentTiers.Names[0];
                view.ApplyEntries(snapshot);
                instance.SetActive(false);
                instance.SetActive(true);
                view.ApplyEntries(snapshot);
                Check(root.GetComponentsInChildren<CodexEntryItem>().Length == entries.Length, "Reentry duplicated instances");
                view.BindCallbacks(index => { view.ApplyTable(entries[index].Name, "", Array.Empty<CodexView.TierRow>()); view.ShowTable(true); }, null);
                root.GetComponentsInChildren<CodexEntryItem>()[entries.Length - 1].GetComponent<Button>().onClick.Invoke();
                Check(instance.transform.Find("Tier Table").gameObject.activeSelf, "Click did not open table");
                Check(instance.transform.Find("Tier Table/Title").GetComponent<Text>().text == entries[entries.Length - 1].Name, "Wrong table title");
                view.ShowTable(false);
                Check(!instance.transform.Find("Tier Table").gameObject.activeSelf, "Table did not close");
                var report = DateTime.UtcNow.ToString("O") + " PASS mode=" + (Application.isPlaying ? "Play" : "Edit") + " real entries=" + entries.Length + "\nVerified: prefab reference, names/icons, click indices, repeat refresh, rebind, disabled click, shrink/null/grow, reentry, table open/close.\nNo save or PlayerPrefs writes.";
                Directory.CreateDirectory("Logs/qa");
                File.WriteAllText("Logs/qa/codex-entry-" + (Application.isPlaying ? "play" : "edit") + ".txt", report);
                Debug.Log(report);
            }
            finally { Object.DestroyImmediate(instance); }
        }

        static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("[CodexEntryCheck] " + message);
        }
    }
}
