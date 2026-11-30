using System;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.Modules
{
    public sealed class CodexEntryItem : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image icon;
        [SerializeField] Text nameText;

        public void Apply(CodexView.EntryCell entry, int index, Action<int> onSelect)
        {
            nameText.text = entry.Name;
            icon.sprite = GuxuUiArt.Item(index);
            button.interactable = entry.Enabled;
            button.onClick.RemoveAllListeners();
            GuxuUiAudio.AddButtonListener(button, () => onSelect?.Invoke(index));
        }
    }
}
