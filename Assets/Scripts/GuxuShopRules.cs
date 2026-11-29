using UnityEngine;

namespace Gxdl
{
    public partial class GameRules
    {
        // 定价口径（数值方案 20261126 / P2-1）：商城价 = 对应资源最佳可重复获取行动的
        // "每次行动灵尘产出 ÷ 该资源产出" × 1.5—3 倍溢价带。
        //   破封符   折算 ≈9.2 尘/符（章末复打 55 尘 & 6 符）→ 20 尘（×2.2）
        //   玄铁×2   折算 ≈7.4 尘/铁（淬兵 d7 260 尘 & 71 铁）→ 12 尘（×1.6）
        //   悟道点×2 折算 ≈7.2 尘/点（幻境 d7 260 尘 & 36 点）→ 30 尘（×2.1）
        //   突破石   不适用折算带：P1-2 收敛后无重复副本来源，商城是唯一可重复渠道，
        //            按"应急阀"保留 150 尘/颗（全程 65 颗全额走商城 ≈9,750 尘，不干扰灵尘水槽）。
        public struct ShopGood
        {
            public string Name;
            public string Desc;
            public string Icon;
            public int Price;
            public GuxuReward Reward;
            // Each shop good exchanges a single resource type.
            public int Quantity => Reward.seals + Reward.ore + Reward.insight + Reward.stones;
        }

        public static readonly ShopGood[] ShopGoods =
        {
            new ShopGood { Name = "破封符", Desc = "破封一次，获得一件遗宝", Icon = "resource-seal", Price = 20,
                Reward = new GuxuReward { seals = 1 } },
            new ShopGood { Name = "玄铁", Desc = "锻造装备所需", Icon = "resource-ore", Price = 12,
                Reward = new GuxuReward { ore = 2 } },
            new ShopGood { Name = "悟道点", Desc = "修习天赋所需", Icon = "resource-insight", Price = 30,
                Reward = new GuxuReward { insight = 2 } },
            new ShopGood { Name = "突破石", Desc = "境界突破所需", Icon = "resource-stone", Price = 150,
                Reward = new GuxuReward { stones = 1 } },
        };

        public bool CanBuyShopGood(int index) =>
            index >= 0 && index < ShopGoods.Length && Save.coins >= ShopGoods[index].Price;

        /// <summary>先校验再扣费再发放；任一步失败都不改余额。</summary>
        public bool BuyShopGood(int index)
        {
            if (!CanBuyShopGood(index)) return false;
            var good = ShopGoods[index];
            Save.coins -= good.Price;
            Grant(good.Reward);
            return true;
        }
    }
}
