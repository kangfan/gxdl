using System;
using System.Linq;
using Gxdl.Modules;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl
{
    public partial class GxdlGame
    {
        // —— 商城 ——

        bool ShowShopPrefab()
        {
            if (Gxdl.Core.GameBootstrap.Instance == null || Gxdl.Core.GameBootstrap.Instance.UiModules == null) return false;
            CloseScreen();
            var page = OpenScreen<Gxdl.Modules.ShopView>(Gxdl.Modules.UiScreens.Shop);
            if (page == null) return false;
            if (page.Back != null) GuxuUiAudio.AddButtonListener(page.Back, Home);
            page.BindBuy(BuyShopItem);
            RefreshShopPage(page);
            return true;
        }

        void RefreshShopPage(Gxdl.Modules.ShopView page)
        {
            if (page == null) return;
            var cells = new Gxdl.Modules.ShopView.GoodCell[GameRules.ShopGoods.Length];
            for (var i = 0; i < cells.Length; i++)
            {
                var good = GameRules.ShopGoods[i];
                cells[i] = new Gxdl.Modules.ShopView.GoodCell
                {
                    Name = good.Name,
                    Desc = good.Desc,
                    Icon = good.Icon,
                    Price = good.Price,
                    Quantity = good.Quantity,
                    Affordable = Rules.CanBuyShopGood(i)
                };
            }
            page.Apply(Rules.Save.coins, cells);
        }

        void BuyShopItem(int index)
        {
            if (busy || !CanPlay) return;
            if (!Rules.CanBuyShopGood(index))
            {
                Notify("灵尘不足");
                RefreshShopPage(activeModule as Gxdl.Modules.ShopView);
                return;
            }
            if (!Rules.BuyShopGood(index)) return;
            GuxuUiAudio.Play(GuxuUiAudio.Cue.Purchase);
            Rules.Store();
            RefreshHomeBalances();
            RefreshShopPage(activeModule as Gxdl.Modules.ShopView);
            var good = GameRules.ShopGoods[index];
            Notify("已购买 " + good.Name + " ×" + good.Quantity);
        }

        public void ShowShop()
        {
            if (busy || !CanPlay) return;
            auto = false; battle = false; Clear(); ExpansionScreen = "shop"; Rules.EnsureExpansion();
            if (ShowShopPrefab()) return;
            // 旧构建回退：prefab 缺失时用简单弹窗保证功能可验证。
            var p = OpenModal("商城", 640);
            Txt("灵尘 " + Rules.Save.coins, p, 45, 100, 590, 40, 26, ink);
            for (var i = 0; i < GameRules.ShopGoods.Length; i++)
            {
                var index = i;
                var good = GameRules.ShopGoods[index];
                float y = 165 + index * 110;
                Txt(good.Name + " ×" + good.Quantity + " · " + good.Price + " 灵尘", p, 45, y, 380, 90, 27, ink);
                var buy = SealButton(good.Price + " 灵尘", p, 440, y + 10, 200, 64, () => { BuyShopItem(index); CloseModal(); });
                if (buy) buy.interactable = Rules.CanBuyShopGood(index);
            }
        }

        // —— 排行榜 ——

        static readonly RankView.RankRow[] simulatedRivals =
        {
            new RankView.RankRow("云崖剑主", 178600), new RankView.RankRow("太微观星客", 141800),
            new RankView.RankRow("栖霞真人", 110240), new RankView.RankRow("踏霄游侠", 85300),
            new RankView.RankRow("忘川渡者", 64200), new RankView.RankRow("玄霜道友", 49860),
            new RankView.RankRow("听松隐士", 37620), new RankView.RankRow("南山炼师", 27680),
            new RankView.RankRow("白石散人", 21500), new RankView.RankRow("照月居士", 17350),
            new RankView.RankRow("逐云行者", 13900), new RankView.RankRow("丹丘旧客", 11200),
            new RankView.RankRow("青竹问道", 8240), new RankView.RankRow("落星剑客", 6100),
            new RankView.RankRow("清溪旅人", 4480), new RankView.RankRow("寒潭渔叟", 3160),
            new RankView.RankRow("松风小徒", 2260), new RankView.RankRow("溪山初客", 1480),
            new RankView.RankRow("白露寻石", 1090), new RankView.RankRow("竹间学徒", 820)
        };

        bool ShowRankPrefab(Action returnTo, RankView.RankRow[] rows)
        {
            if (Gxdl.Core.GameBootstrap.Instance == null || Gxdl.Core.GameBootstrap.Instance.UiModules == null) return false;
            var page = OpenScreen<RankView>(UiScreens.Rank);
            if (page == null) return false;
            if (!page.IsComplete)
            {
                CloseScreen();
                return false;
            }
            page.Back.onClick.RemoveAllListeners();
            GuxuUiAudio.AddButtonListener(page.Back, () => returnTo());
            page.Apply(rows);
            return true;
        }

        RankView.RankRow[] RankRows(string nickname, int power) => simulatedRivals
            .Append(new RankView.RankRow(nickname, power, true))
            .OrderByDescending(row => row.Power)
            .ThenByDescending(row => row.IsPlayer)
            .ToArray();

        void ShowPersonalRecord()
        {
            var save = Rules.Save;
            var mainTotal = Stages.stages.Length;
            var towerTotal = Stages.tower.Length;
            var panel = OpenModal("个人记录", 590);
            var rows = new[]
            {
                ("基础战力", Rules.Attributes.Power.ToString(), "境界 " + Rules.Realm.displayName + " · 等级 " + save.level),
                ("主线进度", "第 " + Rules.HighestClear + " / " + mainTotal + " 关", save.stage > mainTotal ? "主线已通关" : "当前挑战第 " + save.stage + " 关"),
                ("通天古塔", "第 " + Mathf.Max(0, save.towerFloor - 1) + " / " + towerTotal + " 层", save.towerFloor > towerTotal ? "百层已通关" : "下一层第 " + save.towerFloor + " 层")
            };
            for (var i = 0; i < rows.Length; i++)
            {
                var (label, value, detail) = rows[i];
                var y = 146 + i * 119;
                Txt(label, panel, 45, y, 205, 88, 28, ink);
                Txt(value, panel, 250, y, 380, 48, 30, ink);
                Txt(detail, panel, 250, y + 48, 380, 40, 22, ink);
            }
        }

        public void ShowRank() => ShowRank(Home);

        void ShowRank(Action returnTo)
        {
            if (busy || resolvingDrop || !CanPlay) return;
            auto = false; battle = false; Clear(); ExpansionScreen = "rank"; Rules.EnsureExpansion();
            var rows = RankRows(PlayerNickname, Rules.Attributes.Power);
            if (ShowRankPrefab(returnTo, rows)) return;
            var p = OpenModal("排行榜", 760);
            var close = p.Find("Close Modal").GetComponent<Button>();
            close.onClick.RemoveAllListeners();
            GuxuUiAudio.AddButtonListener(close, () => { CloseModal(); returnTo(); });
            Txt("名次      昵称                         基础战力", p, 45, 130, 590, 36, 23, ink);
            var viewport = Rect("Rank List", p, 45, 171, 590, 485);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<UiRaycast>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.viewport = viewport;
            scroll.content = Rect("Rows", viewport, 0, 0, 590, rows.Length * 52f);
            scroll.movementType = ScrollRect.MovementType.Clamped;
            for (var i = 0; i < rows.Length; i++)
            {
                var y = i * 52f;
                var label = rows[i].Nickname + (rows[i].IsPlayer ? "（我）" : string.Empty);
                Txt((i + 1).ToString(), scroll.content, 0, y, 82, 52, 25, ink);
                Txt(label, scroll.content, 88, y, 300, 52, 24, ink, TextAnchor.MiddleLeft).supportRichText = false;
                Txt(rows[i].Power.ToString(), scroll.content, 395, y, 190, 52, 24, ink, TextAnchor.MiddleRight);
                if (rows[i].IsPlayer) Txt("我的名次 · 第 " + (i + 1) + " 名", p, 45, 678, 590, 48, 29, ink);
            }
        }

        // —— 聊天：复用现有好友与私聊界面，只做入口与不可用状态提示 ——

        public void ShowChat()
        {
            ShowSocial();
        }
    }
}
