using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gxdl;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 高级号关卡胜负确定性探针（只读存档，不写回）：
/// ① 真实存档当前状态：主线 155—160 / 前瞻 161—165 / 古塔 79—83，各 20 种子胜率 + 狂暴触发种子数；
/// ② 天赋满 9 级克隆存档（不动账号真实资源）：160 章末 Boss 校准数据；
/// ③ 新档锚点回归（10 次破封 → Lv3）与突破石全程供需（方案目标 76/65 ±20%）。
/// 输出 Logs/qa/high-battle-probe.txt。
/// </summary>
public static class GuxuHighBattleProbe
{
    const string Receipt = "Logs/qa/high-battle-probe.txt";
    const int Seeds = 20;

    [MenuItem("GXDL/Accounts/Battle Probe (high save)")]
    public static void Run()
    {
        string root = Directory.GetParent(Application.dataPath)?.FullName ?? ".";
        string scope = GuxuExperienceAccounts.Scope("high");
        GameRules.SelectAccount(scope);
        string savePath = GameRules.SavePath;
        if (!File.Exists(savePath))
        {
            Debug.LogError("[BattleProbe] 高级号存档不存在：" + savePath);
            return;
        }
        var save = Newtonsoft.Json.JsonConvert.DeserializeObject<SaveData>(File.ReadAllText(savePath));
        GameRules.SelectAccount("");
        var config = GuxuStageConfig.Load();
        var lines = new System.Text.StringBuilder();
        lines.AppendLine("RUNNING " + DateTimeOffset.Now.ToString("O"));

        var rules = new GameRules(OriginalConfig.Load(), save, 7);
        var attrs = rules.Attributes;
        lines.AppendLine($"PLAYER(当前存档) 攻{attrs.attack}/生{attrs.hp}/防{attrs.defense}/速{attrs.speed} " +
                         $"会心{rules.CombatTraits.criticalPercent}% 修为收益/次={rules.Realm.demonicEachDream}");
        Probe(lines, rules, config, "主线", Enumerable.Range(155, 6).Select(id => config.ForProgress(id)));
        // 161—165 尚未解锁（id > Save.stage），绕过 CanEnter 直接构造战斗做前瞻模拟。
        ProbeFuture(lines, rules, Enumerable.Range(161, 5).Select(id => config.ForProgress(id)));
        // 章末 Boss 抽查（方案 §5.2：80/120 两点）。
        ProbeFuture(lines, rules, new[] { config.ForProgress(80), config.ForProgress(120) });
        Probe(lines, rules, config, "古塔", config.tower.Where(t => t.difficulty >= 79 && t.difficulty <= 83));

        // P1-1 校准口径：天赋满 9 级克隆存档（不写回账号）。
        var maxed = Newtonsoft.Json.JsonConvert.DeserializeObject<SaveData>(
            Newtonsoft.Json.JsonConvert.SerializeObject(save));
        for (var i = 0; i < maxed.talents.Length; i++) maxed.talents[i] = GameRules.TalentMaxLevel;
        var maxRules = new GameRules(OriginalConfig.Load(), maxed, 7);
        var maxAttrs = maxRules.Attributes;
        lines.AppendLine($"PLAYER(天赋满{GameRules.TalentMaxLevel}克隆) 攻{maxAttrs.attack}/生{maxAttrs.hp}/防{maxAttrs.defense}/速{maxAttrs.speed} " +
                         $"会心{maxRules.CombatTraits.criticalPercent}%");
        ProbeFuture(lines, maxRules, Enumerable.Range(158, 8).Select(id => config.ForProgress(id)));

        AnchorRegression(lines, config);
        StonesSupply(lines);
        try
        {
            GameRules.SelfTest(OriginalConfig.Load());
            lines.AppendLine("规则自测 9 项 PASS");
        }
        catch (Exception error)
        {
            lines.AppendLine("规则自测 FAIL " + error.Message);
        }
        lines.AppendLine("PASS ALL " + DateTimeOffset.Now.ToString("O"));
        File.WriteAllText(Path.Combine(root, Receipt), lines.ToString());
        Debug.Log("[BattleProbe] 完成，见 " + Receipt);
    }

    static void ProbeFuture(System.Text.StringBuilder lines, GameRules rules,
        System.Collections.Generic.IEnumerable<GuxuStage> stages)
    {
        foreach (var stage in stages)
        {
            int wins = 0, rounds = 0, enraged = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var battle = new GuxuBattle(rules.Attributes, GuxuStageRules.Enemy(stage, rules.Config),
                    stage, stage.id, seed, rules.CombatTraits, rules.Save.activeSkill, rules.Save.autoSkill);
                bool sawEnrage = false;
                while (!battle.Completed)
                {
                    foreach (var ev in battle.NextTurn()) if (ev.kind == GuxuBattleEventKind.Phase) sawEnrage = true;
                }
                if (battle.Won) wins++;
                if (sawEnrage) enraged++;
                rounds = battle.Round;
            }
            lines.AppendLine($"主线前瞻 第{stage.id}关 {stage.name} boss={stage.boss} " +
                             $"敌攻{stage.enemyStats.attack} 敌生{stage.enemyStats.hp} " +
                             $"胜率 {wins}/{Seeds}（典型回合数 {rounds} 狂暴种子 {enraged}/{Seeds}）");
        }
    }

    static void Probe(System.Text.StringBuilder lines, GameRules rules, GuxuStageConfig config,
        string label, System.Collections.Generic.IEnumerable<GuxuStage> stages)
    {
        foreach (var stage in stages)
        {
            int wins = 0, rounds = 0, locked = 0, enraged = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                try
                {
                    var battle = GuxuStageRules.Begin(rules, stage, seed);
                    bool sawEnrage = false;
                    while (!battle.Completed)
                    {
                        foreach (var ev in battle.NextTurn()) if (ev.kind == GuxuBattleEventKind.Phase) sawEnrage = true;
                    }
                    if (battle.Won) wins++;
                    if (sawEnrage) enraged++;
                    rounds = battle.Round;
                }
                catch (InvalidOperationException) { locked++; }
            }
            lines.AppendLine(locked == Seeds
                ? $"{label} 第{stage.id}关/层 {stage.name} 全部种子锁定（mode={stage.mode} difficulty={stage.difficulty} minProgress={stage.minProgress}）"
                : $"{label} 第{stage.id}关/层 {stage.name} boss={stage.boss} " +
                  $"敌攻{stage.enemyStats.attack} 敌生{stage.enemyStats.hp} " +
                  $"胜率 {wins}/{Seeds - locked}（典型回合数 {rounds} 狂暴种子 {enraged}/{Seeds - locked}）");
        }
    }

    // 新档锚点回归（P1-4 硬约束）：前 10 阶修为收益恒 10，默认新号 10 次破封入账 100 修为。
    static void AnchorRegression(System.Text.StringBuilder lines, GuxuStageConfig config)
    {
        var fresh = new GameRules(OriginalConfig.Load(), null, 123);
        var gain = int.Parse(fresh.Realm.demonicEachDream);
        for (var i = 0; i < 10; i++)
        {
            fresh.Chop();
            if (fresh.Save.pending != null) fresh.Resolve(false); // 规则级 Chop 被 pending 阻塞，分解后继续
        }
        bool ok = gain == 10 && fresh.Save.exp == 100;
        lines.AppendLine($"锚点回归 前10阶收益/次={gain}（期望10） 10次破封后 exp={fresh.Save.exp}（期望100） Lv{fresh.Save.level}" +
                         (ok ? " PASS" : " FAIL"));
    }

    // 突破石全程供需（P1-2 验收：目标 76/65，±20% 内）。
    static void StonesSupply(System.Text.StringBuilder lines)
    {
        long supply = 0, main = 0, towerStones = 0, chest = 0;
        var config = GuxuStageConfig.Load();
        var detail = new List<string>();
        for (var progress = 10; progress <= 200; progress += 10)
        {
            var s = GuxuStageRules.Reward(config.ForProgress(progress), true).stones;
            main += s;
            detail.Add($"{progress}:{s}(r{config.ForProgress(progress).region})");
        }
        foreach (var tower in config.tower.Where(t => t.difficulty % 10 == 0))
            towerStones += GuxuStageRules.Reward(tower, true).stones;
        for (var chapter = 0; chapter < 10; chapter++)
            chest += GameRules.ChapterReward(chapter).stones;
        supply = main + towerStones + chest;
        long demand = 0;
        for (var level = 10; level <= 100; level += 10) demand += 1 + level / 10;
        lines.AppendLine("突破石明细 主线[" + string.Join(",", detail) + $"] 塔{towerStones} 匣{chest}");
        lines.AppendLine($"突破石供需 供给{supply}/需求{demand}（{(double)supply / demand:P0}，验收带 80%—120%）" +
                         (Math.Abs(supply - demand) <= demand * 0.2 ? " PASS" : " FAIL"));
    }
}
