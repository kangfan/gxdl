using System;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.Modules
{
    public sealed class BattleHudView : UiModule
    {
        public override string ModuleId => "BattleHudView";

        [SerializeField] Text region, enemyName, speedLabel;
        [SerializeField] Button exit, speed, skill, autoSkill;
        [SerializeField] Image enemyPortrait, playerPortrait, skillIcon, cooldownRing, toggleTrack;
        [SerializeField] Image leftFlourish, rightFlourish, enemyShieldIcon, playerShieldIcon;
        [SerializeField] Sprite toggleOn, toggleOff;
        [SerializeField] RectTransform toggleThumb;
        [SerializeField] Text enemyHealth, enemyShield, enemyStatus, playerHealth, playerShield, playerStatus;
        [SerializeField] Image enemyHealthBar, enemyShieldBar, playerHealthBar, playerShieldBar;
        [SerializeField] Text round, wave, skillName, skillState, ordinaryEvent, warning;
        [SerializeField] GameObject warningRow;
        [SerializeField] Text damageDone, damageTaken, healingDone;

        public Button Exit => exit;
        public Button Speed => speed;
        public Button Skill => skill;
        public Button AutoSkill => autoSkill;
        public Text Event => ordinaryEvent;

        public bool IsComplete => region && enemyName && speedLabel && exit && speed && skill && autoSkill &&
            enemyPortrait && playerPortrait && skillIcon && cooldownRing && toggleTrack && toggleThumb && toggleOn && toggleOff &&
            leftFlourish && rightFlourish && enemyShieldIcon && playerShieldIcon &&
            enemyHealth && enemyShield && enemyStatus && playerHealth && playerShield && playerStatus &&
            enemyHealthBar && enemyShieldBar && playerHealthBar && playerShieldBar &&
            round && wave && skillName && skillState && ordinaryEvent && warning && warningRow &&
            damageDone && damageTaken && healingDone;

        public void SetAppearance(GuxuStage stage, Image guardian, Sprite portrait, Sprite abilityIcon, string abilityName)
        {
            region.text = stage.regionName;
            enemyName.text = stage.guardianName;
            enemyPortrait.sprite = guardian.sprite;
            enemyPortrait.color = guardian.color;
            playerPortrait.sprite = portrait;
            leftFlourish.sprite = rightFlourish.sprite = GuxuUiArt.Optional("hud-flourish");
            playerShieldIcon.sprite = enemyShieldIcon.sprite = GuxuUiArt.Optional("effect-shield");
            skillIcon.sprite = abilityIcon;
            skillName.text = abilityName;
            ordinaryEvent.text = stage.mechanic;
            SetWarning(string.Empty);
            SetStatistics(0, 0, 0);
        }

        public void SetVitality(int currentPlayer, int maxPlayer, int currentPlayerShield, string playerEffects,
            int currentEnemy, int maxEnemy, int currentEnemyShield, string enemyEffects)
        {
            SetVitals(playerHealth, playerHealthBar, playerShield, playerShieldBar, playerStatus,
                currentPlayer, maxPlayer, currentPlayerShield, playerEffects);
            SetVitals(enemyHealth, enemyHealthBar, enemyShield, enemyShieldBar, enemyStatus,
                currentEnemy, maxEnemy, currentEnemyShield, enemyEffects);
        }

        static void SetVitals(Text hp, Image hpBar, Text shield, Image shieldBar, Text effects,
            int health, int maximum, int protection, string status)
        {
            hp.text = health + " / " + maximum;
            shield.text = "护盾 " + protection;
            hpBar.fillAmount = Fraction(health, maximum);
            shieldBar.fillAmount = Fraction(protection, maximum);
            effects.text = StatusEffects(status);
        }

        static string StatusEffects(string status)
        {
            const string separator = " · ";
            int split = status?.IndexOf(separator, StringComparison.Ordinal) ?? -1;
            if (split < 0) return string.Empty;
            string details = status.Substring(split + separator.Length);
            int lastSeparator = details.LastIndexOf(separator, StringComparison.Ordinal);
            string last = lastSeparator < 0 ? details : details.Substring(lastSeparator + separator.Length);
            // Boss cadence is already covered by the mechanism line and the dedicated live warning.
            if (last == "重击每3回合" || last == "下回合重击")
                return lastSeparator < 0 ? string.Empty : details.Substring(0, lastSeparator);
            return details;
        }

        static float Fraction(int value, int max) => max <= 0 ? 0 : Mathf.Clamp01(value / (float)max);

        public void SetProgress(int currentRound, int maxRounds, int currentWave, int waves)
        {
            round.text = "第 " + currentRound + " / " + maxRounds + " 回合";
            wave.text = "第 " + currentWave + " / " + waves + " 波";
        }

        public void SetSpeed(int multiplier) => speedLabel.text = "×" + multiplier + " 加速";

        public void SetWarning(string value)
        {
            bool visible = !string.IsNullOrEmpty(value);
            warning.text = value;
            warningRow.SetActive(visible);
            ordinaryEvent.enabled = !visible;
        }

        public void SetControls(string label, bool canCast, bool automatic, int cooldown, int cooldownTurns)
        {
            skillState.text = label == "下次出手就绪" ? "就绪" : label;
            skillState.color = cooldown > 0 ? new Color32(250, 250, 241, 255) : new Color32(192, 240, 224, 255);
            skill.interactable = canCast;
            cooldownRing.enabled = cooldown > 0;
            cooldownRing.fillAmount = Fraction(cooldown, Mathf.Max(1, cooldownTurns - 1));
            skillIcon.color = cooldown > 0 ? new Color(.58f, .66f, .67f) : Color.white;
            toggleTrack.sprite = automatic ? toggleOn : toggleOff;
            var track = toggleTrack.rectTransform;
            float margin = track.rect.height * .10f;
            float thumbX = track.anchoredPosition.x + (automatic ? track.rect.width - toggleThumb.rect.width - margin : margin);
            toggleThumb.anchoredPosition = new Vector2(thumbX, toggleThumb.anchoredPosition.y);
        }

        public void SetStatistics(int done, int taken, int healed)
        {
            damageDone.text = "输出 " + done;
            damageTaken.text = "承伤 " + taken;
            healingDone.text = "治疗 " + healed;
        }
    }
}
