using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gxdl.Modules
{
    public sealed class CodexEntryRoot : MonoBehaviour
    {
        [SerializeField] CodexEntryItem itemPrefab;
        readonly List<CodexEntryItem> items = new List<CodexEntryItem>();
        Action<int> onSelect;

        public void BindCallback(Action<int> handler) => onSelect = handler;

        public void Apply(CodexView.EntryCell[] entries)
        {
            var count = entries == null ? 0 : entries.Length;
            while (items.Count > count)
            {
                var last = items[items.Count - 1];
                items.RemoveAt(items.Count - 1);
                last.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(last.gameObject);
                else DestroyImmediate(last.gameObject);
            }
            for (var i = 0; i < count; i++)
            {
                if (i == items.Count)
                {
                    var item = Instantiate(itemPrefab, transform, false);
                    item.name = "CodexEntryItem " + i;
                    items.Add(item);
                }
                items[i].Apply(entries[i], i, Select);
            }
        }

        void Select(int index) => onSelect?.Invoke(index);
    }
}
