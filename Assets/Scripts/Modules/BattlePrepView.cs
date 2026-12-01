using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.Modules
{
    /// <summary>
    /// 战前准备界面视图。只持有控件引用，
    /// 关卡、敌人、奖励、技能与评估数值一律由控制器按真实规则填入。
    /// </summary>
    public sealed class BattlePrepView : UiModule
    {
        public override string ModuleId => "BattlePrepView";

        [Header("标题与关闭")]
        [SerializeField] Text stageNameText;
        [SerializeField] Button closeButton;

        [Header("敌人信息")]
        [SerializeField] Text guardianText;
        [SerializeField] Text mechanicText;
        [SerializeField] Text waveText;
        [SerializeField] Text attackText;
        [SerializeField] Text hpText;
        [SerializeField] Text defenseText;

        [Header("奖励")]
        [SerializeField] Text rewardTitleText;
        [SerializeField] Text rewardLimitText;
        [SerializeField] GameObject[] rewardSlots;
        [SerializeField] Image[] rewardIcons;
        [SerializeField] Text[] rewardLabels;
        [SerializeField] Text[] rewardValues;
        [SerializeField] Text noRewardText;

        [Header("出战技能")]
        [SerializeField] Button[] skillButtons;
        [SerializeField] Image[] skillCards;
        [SerializeField] Text[] skillNameTexts;
        [SerializeField] Image[] skillIcons;
        [SerializeField] GameObject[] skillChecks;
        [SerializeField] Text skillDetailText;
        [SerializeField] Button autoSkillButton;
        [SerializeField] Text skillModeText;
        [SerializeField] Image autoSkillToggle;

        [Header("出战技能两态底图（换皮批次 C0）")]
        [SerializeField] Sprite skillCardNormal;
        [SerializeField] Sprite skillCardActive;
        [SerializeField] Sprite toggleOnSprite;
        [SerializeField] Sprite toggleOffSprite;

        [Header("评估")]
        [SerializeField] Text assessmentText;
        [SerializeField] Text powerText;
        [SerializeField] Text criticalText;
        [SerializeField] Text comboText;
        [SerializeField] Text counterText;

        [Header("底部动作")]
        [SerializeField] Button growthButton;
        [SerializeField] Button challengeButton;
        [SerializeField] Text challengeLabel;
        [SerializeField] GameObject challengeBlock;

        public Button Close => closeButton;

        public Button Growth => growthButton;

        public Button Challenge => challengeButton;

        public Button AutoSkill => autoSkillButton;

        /// <summary>四个技能位共用一套回调，索引即技能序号。</summary>
        public void BindSkillCallbacks(System.Action<int> handler)
        {
            if (skillButtons == null || handler == null) return;
            for (var i = 0; i < skillButtons.Length; i++)
            {
                if (skillButtons[i] == null) continue;
                var index = i;
                skillButtons[i].onClick.RemoveAllListeners();
                GuxuUiAudio.AddButtonListener(skillButtons[i], () => handler(index));
            }
        }

        /// <summary>按真实关卡、配装与存档刷新整页静态信息。</summary>
        public void Apply(Model model)
        {
            if (stageNameText != null) stageNameText.text = model.StageName ?? string.Empty;
            if (guardianText != null) guardianText.text = model.Guardian ?? string.Empty;
            if (mechanicText != null) mechanicText.text = model.Mechanic ?? string.Empty;
            if (waveText != null) waveText.text = model.WaveLabel ?? string.Empty;
            if (attackText != null) attackText.text = model.EnemyAttack ?? string.Empty;
            if (hpText != null) hpText.text = model.EnemyHp ?? string.Empty;
            if (defenseText != null) defenseText.text = model.EnemyDefense ?? string.Empty;

            if (rewardTitleText != null) rewardTitleText.text = model.RewardTitle ?? string.Empty;
            if (rewardLimitText != null)
            {
                rewardLimitText.text = model.RewardLimit ?? string.Empty;
                rewardLimitText.gameObject.SetActive(!string.IsNullOrEmpty(model.RewardLimit));
            }

            ApplyRewards(model.Rewards);
            if (noRewardText != null) noRewardText.gameObject.SetActive(model.Rewards == null || model.Rewards.Length == 0);

            // 技能名来自真实配置（GameRules.SkillNames），此前 prefab 路径从未填过。
            if (skillNameTexts != null)
            {
                for (var i = 0; i < skillNameTexts.Length; i++)
                {
                    if (skillNameTexts[i] != null)
                    {
                        skillNameTexts[i].text = i < GameRules.SkillNames.Length ? GameRules.SkillNames[i] : string.Empty;
                    }
                }
            }

            SetSkill(model.SelectedSkill);
            if (skillDetailText != null) skillDetailText.text = model.SkillDetail ?? string.Empty;
            SetSkillMode(model.AutoSkill);
            if (assessmentText != null) assessmentText.text = model.Assessment ?? string.Empty;

            if (powerText != null) powerText.text = model.Power ?? string.Empty;
            if (criticalText != null) criticalText.text = model.Critical ?? string.Empty;
            if (comboText != null) comboText.text = model.Combo ?? string.Empty;
            if (counterText != null) counterText.text = model.Counter ?? string.Empty;

            SetChallenge(model.CanChallenge, model.ChallengeLabel);
        }

        /// <summary>切换选中技能的高亮与卡底两态，不重建布局。</summary>
        public void SetSkill(int selected)
        {
            if (skillChecks == null) return;
            for (var i = 0; i < skillChecks.Length; i++)
            {
                if (skillChecks[i] != null) skillChecks[i].SetActive(i == selected);
            }

            if (skillCards != null)
            {
                for (var i = 0; i < skillCards.Length; i++)
                {
                    if (skillCards[i] != null)
                    {
                        skillCards[i].sprite = i == selected ? skillCardActive : skillCardNormal;
                        skillCards[i].enabled = skillCards[i].sprite != null;
                    }
                }
            }

            if (skillNameTexts != null)
            {
                for (var i = 0; i < skillNameTexts.Length; i++)
                {
                    if (skillNameTexts[i] != null)
                    {
                        // 浅玉卡保持深色文字，选中态由暖金卡底与角标共同标记。
                        skillNameTexts[i].color = i == selected
                            ? new Color(0.25f, 0.15f, 0.06f)
                            : new Color(0.12f, 0.23f, 0.23f);
                    }
                }
            }

            if (skillIcons == null) return;
            for (var i = 0; i < skillIcons.Length; i++)
            {
                if (skillIcons[i] != null)
                {
                    // 接入真实技能立绘后不再叠青色 tint，未选中略压暗即可。
                    skillIcons[i].color = Color.white;
                }
            }
        }

        /// <summary>自动/手动技能状态由控制器在切换后回填：文案 + 两态开关底图。</summary>
        public void SetSkillMode(bool auto)
        {
            if (skillModeText != null) skillModeText.text = auto ? "自动释放" : "手动释放";
            if (autoSkillToggle != null)
            {
                autoSkillToggle.sprite = auto ? toggleOnSprite : toggleOffSprite;
                autoSkillToggle.enabled = autoSkillToggle.sprite != null;
            }
        }

        /// <summary>挑战次数、解锁与按钮可用性由真实状态决定。</summary>
        public void SetChallenge(bool available, string label)
        {
            if (challengeButton != null) challengeButton.interactable = available;
            if (challengeLabel != null) challengeLabel.text = label ?? string.Empty;
            if (challengeBlock != null) challengeBlock.SetActive(!available);
        }

        /// <summary>奖励槽按实际产出逐个填入，多出的槽位隐藏。</summary>
        public void ApplyRewards(RewardCell[] rewards)
        {
            var count = rewards == null ? 0 : rewards.Length;
            var slots = rewardSlots == null ? 0 : rewardSlots.Length;
            for (var i = 0; i < slots; i++)
            {
                var show = i < count;
                if (rewardSlots[i] != null) rewardSlots[i].SetActive(show);
                if (!show) continue;

                LayoutReward(i, count);
                var cell = rewards[i];
                if (rewardIcons != null && i < rewardIcons.Length && rewardIcons[i] != null)
                {
                    rewardIcons[i].sprite = IconFor(cell.IconKind, cell.GemIndex);
                    rewardIcons[i].enabled = rewardIcons[i].sprite != null;
                }

                Set(rewardLabels, i, Combine(cell.Label, cell.Value));
            }
        }

        void LayoutReward(int index, int count)
        {
            var slot = (RectTransform)rewardSlots[index].transform;
            var icon = rewardIcons[index].rectTransform;
            var label = rewardLabels[index].rectTransform;
            bool compact = count > 3;
            float width = compact ? 208f : 624f / count;
            slot.anchoredPosition = new Vector2((compact ? index % 3 : index) * width, -(52f + (compact ? index / 3 * 66f : 0f)));
            slot.sizeDelta = new Vector2(width, compact ? 66f : 134f);
            icon.anchoredPosition = compact ? new Vector2(2, -4) : new Vector2((width - 80f) / 2f, -2f);
            icon.sizeDelta = compact ? new Vector2(54, 54) : new Vector2(80, 80);
            label.anchoredPosition = compact ? new Vector2(62, 0) : new Vector2(4, -84);
            label.sizeDelta = compact ? new Vector2(width - 66, 66) : new Vector2(width - 8, 44);
            rewardLabels[index].alignment = compact ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
        }
        static Sprite IconFor(int kind, int gemIndex)
        {
            return kind < 0 ? GuxuItemIcons.Gem(gemIndex + 1) : GuxuUiArt.BattlePrepReward(kind);
        }

        /// <summary>战前奖励槽是单行文本：「破封符 +5」由名称与数量拼成。</summary>
        static string Combine(string label, string value)
        {
            if (string.IsNullOrEmpty(value)) return label;
            return label + " " + value;
        }

        static void Set(Text[] target, int index, string value)
        {
            if (target == null || index < 0 || index >= target.Length) return;
            if (target[index] != null) target[index].text = value ?? string.Empty;
        }

        /// <summary>一条奖励的展示内容；图标类型与结算页保持同一套编号。</summary>
        public struct RewardCell
        {
            public string Label;
            public string Value;
            public int IconKind;
            public int GemIndex;
        }

        public struct Model
        {
            public string StageName;
            public string Guardian;
            public string Mechanic;
            public string WaveLabel;
            public string EnemyAttack;
            public string EnemyHp;
            public string EnemyDefense;
            public string RewardTitle;
            public string RewardLimit;
            public RewardCell[] Rewards;
            public int SelectedSkill;
            public string SkillDetail;
            public bool AutoSkill;
            public string Assessment;
            public string Power;
            public string Critical;
            public string Combo;
            public string Counter;
            public bool CanChallenge;
            public string ChallengeLabel;
        }
    }
}

