using System;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.Modules
{
    public sealed class TowerView : UiModule
    {
        public override string ModuleId => "TowerView";

        [SerializeField] Button backButton, rewardButton, currentButton, previousButton, nextButton, challengeButton;
        [SerializeField] Text progressText, statusText, rewardLabel, segmentLabel, previousLabel, nextLabel;
        [SerializeField] ScrollRect scroll;
        [SerializeField] GameObject rewardWell;
        [SerializeField] Button[] floorButtons;
        [SerializeField] Image[] floorPlates, floorGlows, rewardIcons;
        [SerializeField] Text[] floorLabels, floorStates, floorTargets, rewardLabels;
        [SerializeField] Sprite floorStone, floorCleared, floorLocked, floorBoss;
        [SerializeField] Image enemyPortrait;
        [SerializeField] Text floorTitle, enemyName, conditionText, rewardCaption, challengeLabel;
        static readonly Color Warm = new Color(1f, .94f, .76f);
        static readonly Color Jade = new Color(.66f, .94f, .82f);

        public Button Back => backButton;
        public Button RewardHistory => rewardButton;
        public Button Current => currentButton;
        public Button Challenge => challengeButton;
        public bool IsComplete => backButton && rewardButton && currentButton && previousButton && nextButton &&
            challengeButton && progressText && statusText && rewardLabel && segmentLabel &&
            previousLabel && nextLabel && rewardWell && scroll && scroll.viewport && scroll.content && floorStone && floorCleared &&
            floorLocked && floorBoss && enemyPortrait && floorTitle && enemyName && conditionText && rewardCaption &&
            challengeLabel && Complete(floorButtons, 10) && Complete(floorPlates, 10) && Complete(floorGlows, 10) &&
            Complete(floorLabels, 10) && Complete(floorStates, 10) && Complete(floorTargets, 10) &&
            Complete(rewardIcons, 6) && Complete(rewardLabels, 6);

        public void BindActions(Action back, Action history, Action current, Action previous, Action next,
            Action challenge, Action<int> select)
        {
            Bind(backButton, back);
            Bind(rewardButton, history);
            Bind(currentButton, current);
            Bind(previousButton, previous);
            Bind(nextButton, next);
            Bind(challengeButton, challenge);
            for (int i = 0; i < floorButtons.Length; i++)
            {
                int index = i;
                Bind(floorButtons[index], () => select(index));
            }
        }

        public void SetHeader(string progress, string status)
        {
            progressText.text = progress;
            statusText.text = status;
        }

        public void SetRewardHistoryLabel(string value) => rewardLabel.text = value;

        public void SetFloors(FloorCell[] floors)
        {
            for (int i = 0; i < floors.Length; i++)
            {
                var floor = floors[i];
                floorButtons[i].name = "Tower Floor " + floor.Number;
                floorPlates[i].sprite = !floor.Unlocked ? floorLocked : floor.Cleared ? floorCleared : floor.Boss ? floorBoss : floorStone;
                floorLabels[i].text = "第" + floor.Number + "层";
                floorStates[i].text = (floor.Boss ? "首领 · " : "") + (floor.Cleared ? "已通关" : floor.Unlocked ? "可挑战" : "未解锁");
                floorTargets[i].transform.parent.gameObject.SetActive(floor.Current);
                floorGlows[i].color = floor.Current ? Warm : Jade;
                floorGlows[i].gameObject.SetActive(floor.Selected);
            }
        }

        public void SetSegment(string label, bool previousEnabled, bool nextEnabled)
        {
            segmentLabel.text = label;
            previousButton.interactable = previousEnabled;
            nextButton.interactable = nextEnabled;
            previousLabel.color = previousEnabled ? new Color(.08f, .22f, .23f) : new Color(.29f, .32f, .31f);
            nextLabel.color = nextEnabled ? new Color(.08f, .22f, .23f) : new Color(.29f, .32f, .31f);
        }

        public void SetDetail(DetailCell detail)
        {
            floorTitle.text = detail.Title;
            enemyName.text = detail.EnemyName;
            conditionText.text = detail.Condition;
            challengeLabel.text = detail.ChallengeLabel;
            challengeButton.interactable = detail.ChallengeEnabled;
            enemyPortrait.sprite = detail.Portrait;
            enemyPortrait.enabled = detail.Portrait;
            rewardCaption.text = detail.Rewards.Length > 0 ? "通关奖励" : "首通奖励已领取";
            rewardWell.SetActive(detail.Rewards.Length > 0);
            for (int i = 0; i < rewardIcons.Length; i++)
            {
                bool visible = i < detail.Rewards.Length;
                rewardIcons[i].transform.parent.gameObject.SetActive(visible);
                if (!visible) continue;
                var reward = detail.Rewards[i];
                rewardIcons[i].sprite = reward.IconKind < 0 ? GuxuItemIcons.Gem(reward.GemIndex) : GuxuUiArt.BattlePrepReward(reward.IconKind);
                rewardIcons[i].enabled = rewardIcons[i].sprite;
                rewardLabels[i].text = reward.Label;
            }
        }

        public void ScrollToFloor(int index)
        {
            Canvas.ForceUpdateCanvases();
            var content = scroll.content;
            var viewportHeight = scroll.viewport.rect.height;
            var range = Mathf.Max(0f, content.rect.height - viewportHeight);
            if (range == 0f) return;
            var row = (RectTransform)floorButtons[Mathf.Clamp(index, 0, floorButtons.Length - 1)].transform;
            var center = content.InverseTransformPoint(row.TransformPoint(row.rect.center));
            var offset = Mathf.Clamp(content.rect.yMax - center.y - viewportHeight * .55f, 0f, range);
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f - offset / range;
        }

        static void Bind(Button button, Action callback)
        {
            button.onClick.RemoveAllListeners();
            GuxuUiAudio.AddButtonListener(button, () => callback());
        }

        static bool Complete<T>(T[] fields, int count) where T : UnityEngine.Object
        {
            if (fields == null || fields.Length != count) return false;
            foreach (var field in fields) if (!field) return false;
            return true;
        }

        public struct FloorCell
        {
            public int Number;
            public bool Unlocked, Cleared, Selected, Boss, Current;
        }

        public struct DetailCell
        {
            public string Title, EnemyName, Condition, ChallengeLabel;
            public DifficultyView.RewardCell[] Rewards;
            public Sprite Portrait;
            public bool ChallengeEnabled;
        }
    }
}
