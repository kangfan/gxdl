using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.Modules
{
    /// <summary>
    /// 遗宝图鉴界面视图。12 个部位的图标与名称来自静态配置，
    /// 阶级数值文本由控制器按当前遗域等级计算后填入。
    /// </summary>
    public sealed class CodexView : UiModule
    {
        public override string ModuleId => "CodexView";

        [Header("顶栏")]
        [SerializeField] Button backButton;
        [SerializeField] Text hintText;

        [Header("部位格")]
        [SerializeField] CodexEntryRoot entryRoot;

        [Header("阶级表")]
        [SerializeField] RectTransform tablePanel;
        [SerializeField] Text tableTitle;
        [SerializeField] Text tableNote;
        [SerializeField] Transform rowRoot;
        [SerializeField] Text[] rowNames;
        [SerializeField] Text[] rowAttack;
        [SerializeField] Text[] rowHp;
        [SerializeField] Text[] rowDefense;
        [SerializeField] Button[] rowButtons;
        [SerializeField] Button closeTableButton;
        [SerializeField] Text[] qualityLabels;
        [SerializeField] Color[] qualityTextColors;

        public Button Back => backButton;
        public Button CloseTable => closeTableButton;

        public void ShowTable(bool visible)
        {
            if (tablePanel != null) tablePanel.gameObject.SetActive(visible);
            if (closeTableButton != null) closeTableButton.gameObject.SetActive(visible);
        }

        public void BindCallbacks(System.Action<int> onSlot, System.Action<int> onRow)
        {
            if (entryRoot != null) entryRoot.BindCallback(onSlot);
            Wire(rowButtons, onRow);
        }

        /// <summary>按快照生成部位条目并刷新名称与可用状态。</summary>
        public void ApplyEntries(CodexSnapshot snapshot)
        {
            if (hintText != null) hintText.text = snapshot.Hint;
            if (entryRoot != null) entryRoot.Apply(snapshot.Entries);
        }

        /// <summary>刷新某个部位的品质 × 阶级数值表；rows 最多 15 行。</summary>
        public void ApplyTable(string title, string note, TierRow[] rows)
        {
            if (tableTitle != null) tableTitle.text = title;
            if (tableNote != null) tableNote.text = note;
            if (qualityLabels != null)
            {
                for (var i = 0; i < qualityLabels.Length; i++)
                {
                    var label = qualityLabels[i];
                    if (label == null) continue;
                    var visible = rows != null && i * 3 < rows.Length;
                    label.transform.parent.gameObject.SetActive(visible);
                    if (!visible) continue;
                    var quality = rows[i * 3].Quality;
                    label.text = GuxuUiArt.QualityName(quality);
                    label.color = QualityInk(quality);
                }
            }
            if (rowButtons != null)
            {
                for (var i = 0; i < rowButtons.Length; i++)
                {
                    if (rowButtons[i] == null) continue;
                    rowButtons[i].gameObject.SetActive(rows != null && i < rows.Length);
                }
            }

            if (rows == null) return;
            for (var i = 0; i < rows.Length; i++)
            {
                var color = QualityInk(rows[i].Quality);
                Set(rowNames, i, rows[i].Level > 0 ? rows[i].Level + "阶" : rows[i].Label, color);
                Set(rowAttack, i, rows[i].Attack, color);
                Set(rowHp, i, rows[i].Hp, color);
                Set(rowDefense, i, rows[i].Defense, color);
            }
        }

        static void Wire(Button[] target, System.Action<int> handler)
        {
            if (target == null || handler == null) return;
            for (var i = 0; i < target.Length; i++)
            {
                var index = i;
                if (target[i] == null) continue;
                target[i].onClick.RemoveAllListeners();
                GuxuUiAudio.AddButtonListener(target[i], () => handler(index));
            }
        }

        Color QualityInk(int quality)
        {
            var index = Mathf.Clamp(quality, 1, 5) - 1;
            return qualityTextColors != null && index < qualityTextColors.Length
                ? qualityTextColors[index] : new Color(.31f, .34f, .35f);
        }

        static void Set(Text[] target, int index, string value, Color color)
        {
            if (target == null || index < 0 || index >= target.Length || target[index] == null) return;
            target[index].text = value;
            target[index].color = color;
        }

        public struct EntryCell
        {
            public string Name;
            public bool Enabled;
        }

        public struct TierRow
        {
            public int Quality;
            public int Level;
            public string Label;
            public string Attack;
            public string Hp;
            public string Defense;
        }

        public struct CodexSnapshot
        {
            public string Hint;
            public EntryCell[] Entries;
        }
    }
}
