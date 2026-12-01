using System;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.Modules
{
    /// <summary>显示已排序的本机战力记录与玩家自己的名次。</summary>
    public sealed class RankView : UiModule
    {
        public override string ModuleId => "RankView";

        [SerializeField] Button backButton;
        [SerializeField] UiList list;
        [SerializeField] Text playerRankText;
        [SerializeField] Text playerNameText;
        [SerializeField] Text playerPowerText;
        [SerializeField] Sprite[] medalSprites;

        public Button Back => backButton;
        public bool IsComplete => backButton && list && playerRankText && playerNameText && playerPowerText;

        public readonly struct RankRow
        {
            public RankRow(string nickname, int power, bool isPlayer = false)
            {
                Nickname = nickname;
                Power = power;
                IsPlayer = isPlayer;
            }

            public string Nickname { get; }
            public int Power { get; }
            public bool IsPlayer { get; }
        }

        public void Apply(RankRow[] rows)
        {
            list.SetCount(rows.Length, (row, index) =>
            {
                var data = rows[index];
                var medal = medalSprites != null && index < medalSprites.Length ? medalSprites[index] : null;
                row.GetComponent<UiRowView>().Apply(data.Nickname, value: data.Power.ToString(),
                    iconSprite: medal, selected: data.IsPlayer, index: (index + 1).ToString());
            });
            var playerIndex = Array.FindIndex(rows, row => row.IsPlayer);
            var player = rows[playerIndex];
            playerRankText.text = "第 " + (playerIndex + 1) + " 名";
            playerNameText.text = player.Nickname;
            playerPowerText.text = player.Power.ToString();

            list.Scroll.StopMovement();
            list.ScrollTo(0);
        }
    }
}
