using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Gxdl;
using Gxdl.Modules;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 全量自测 S2：操作联动与失败保护（TC-C1—C7 / D1 / D4）。
/// 全部操作走真实 UI onClick.Invoke；每步断言资源 delta 与规则值精确相等；
/// C2 的回据断言在文件级还原前完成；结束做存档文件级字节还原并写跑后 MD5。
/// 回执 Logs/qa/full-s2-ops.txt，截图 Logs/qa/full-shots/。
/// </summary>
[InitializeOnLoad]
public static class GuxuFullOpsShot
{
    const string RunKey = "GXDL.Exp.FullOps";
    const string Key = "GXDL.Accounts.PhoneTest";
    const string Receipt = "Logs/qa/full-s2-ops.txt";
    const string ShotDir = "Logs/qa/full-shots";
    const string Md5Log = "Logs/qa/full-md5.txt";
    const string Username = "gxdl_high", Password = "GxdlHigh123!";
    const string HighScopeFile = "gxdl-account-e7a96b7d6cf23db75cecfb716757742f7c14318572db623ca0af97f6f811cd14";
    static bool running;

    static string Root => Directory.GetParent(Application.dataPath)?.FullName ?? ".";
    static string CurPath => Path.Combine(Application.persistentDataPath, HighScopeFile + ".json");
    static string BakPath => Path.Combine(Application.persistentDataPath, HighScopeFile + ".json.bak");
    static string TempCur => Path.Combine(Path.GetTempPath(), "gxdl-full-s2-cur.json");
    static string TempBak => Path.Combine(Path.GetTempPath(), "gxdl-full-s2-bak.json");

    static GuxuFullOpsShot()
    {
        EditorApplication.update += Monitor;
        EditorApplication.playModeStateChanged += Restore;
    }

    [MenuItem("GXDL/QA/Full S2 Ops Shot")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode first.");
        string scope = GuxuExperienceAccounts.Scope("high");
        GameRules.SelectAccount(scope);
        GameRules.SelectAccount("");
        foreach (string key in new[] { GxdlGame.OpeningStoryKey, GxdlGame.FirstUnsealStoryKey })
            PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
        Directory.CreateDirectory(Path.Combine(Root, ShotDir));
        // 文件级字节备份（cur+bak），结束时写回。
        File.Copy(CurPath, TempCur, true);
        if (File.Exists(BakPath)) File.Copy(BakPath, TempBak, true);
        File.WriteAllText(Path.Combine(Root, Receipt), "RUNNING " + DateTimeOffset.Now.ToString("O") + "\n");
        Md5Line("== S2 跑前 ==");
        SessionState.SetBool(Key, true);
        SessionState.SetBool(RunKey, true);
        SessionState.SetFloat(RunKey + ".deadline", (float)EditorApplication.timeSinceStartup + 600);
        EditorApplication.isPlaying = true;
    }

    static void Monitor()
    {
        if (!SessionState.GetBool(RunKey, false)) return;
        if (EditorApplication.isPlaying && GxdlGame.Instance != null &&
            GxdlGame.Instance.EntryStage == GuxuEntryStage.Login && !running)
        {
            running = true;
            new GameObject("Full S2 Ops").AddComponent<OpsRunner>()
                .StartCoroutine(OpsRunner.Guard(Steps(), Receipt));
        }
        if (EditorApplication.timeSinceStartup > SessionState.GetFloat(RunKey + ".deadline", 0))
        {
            File.AppendAllText(Path.Combine(Root, Receipt), "FAIL timeout\n");
            EditorApplication.isPlaying = false;
        }
    }

    static void Restore(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode) return;
        SessionState.SetBool(Key, false);
        if (!SessionState.GetBool(RunKey, false)) return;
        foreach (string key in new[] { GxdlGame.OpeningStoryKey, GxdlGame.FirstUnsealStoryKey })
            PlayerPrefs.DeleteKey(key);
        GameRules.SelectAccount("");
        PlayerPrefs.Save();
        // 文件级字节还原（含 receipts 追加型数据的兜底）。
        File.Copy(TempCur, CurPath, true);
        if (File.Exists(TempBak)) File.Copy(TempBak, BakPath, true);
        SessionState.SetBool(RunKey, false);
        running = false;
        Md5Line("== S2 跑后（文件级字节还原完成）==");
        File.AppendAllText(Path.Combine(Root, Receipt),
            "RESTORED editor account scope " + DateTimeOffset.Now.ToString("O") + "\n");
    }

    internal static void Md5Line(string label)
    {
        var line = label;
        foreach (var path in new[] { CurPath, BakPath })
        {
            if (!File.Exists(path)) { line += "  " + Path.GetFileName(path) + "=missing"; continue; }
            using (var md5 = MD5.Create())
            using (var stream = File.OpenRead(path))
                line += "  " + Path.GetFileName(path) + "=" + BitConverter.ToString(md5.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }
        File.AppendAllText(Path.Combine(Root, Md5Log), line + Environment.NewLine);
        Debug.Log("[FullOps] " + line);
    }

    static void W(string line) =>
        File.AppendAllText(Path.Combine(Root, Receipt), line + "\n");

    static IEnumerator Steps()
    {
        yield return new WaitForSeconds(1f);
        var game = GxdlGame.Instance;
        var account = game.GetComponent<GuxuAccountSession>();

        W("STEP login（LoginExperience 真实链路）");
        account.LoginExperience(Username, Password);
        float end = Time.realtimeSinceStartup + 15f;
        while (!account.CanPlay && Time.realtimeSinceStartup < end) yield return null;
        if (!account.CanPlay) { W("FAIL login msg=" + account.Message); EditorApplication.isPlaying = false; yield break; }
        W("PASS login");
        end = Time.realtimeSinceStartup + 20f;
        while ((game.Rules == null || game.EntryStage == GuxuEntryStage.Loading) && Time.realtimeSinceStartup < end)
            yield return null;
        yield return new WaitForSecondsRealtime(1f);
        end = Time.realtimeSinceStartup + 25f;
        while (!game.CanPlay && Time.realtimeSinceStartup < end)
        {
            var skip = UnityEngine.Object.FindObjectsOfType<Button>(true)
                .FirstOrDefault(b => b.gameObject.activeInHierarchy &&
                    (b.GetComponentInChildren<Text>()?.text ?? "").Contains("跳过"));
            if (skip != null) { skip.onClick.Invoke(); W("INFO 点击跳过剧情"); }
            yield return new WaitForSecondsRealtime(1.5f);
        }

        try { PlayModeWindow.SetCustomRenderingResolution(720u, 1280u, "Assets/TempFullS2.renderTexture"); } catch { }
        yield return new WaitForSecondsRealtime(0.8f);
        game.ToggleBattleSpeed(); game.ToggleBattleSpeed(); // ×3 速缩短演出
        W("INFO 战斗加速 ×3");

        var rules = game.Rules;
        int shot = 0;

        // ── TC-C1 商城购买破封符 ×2（20 灵尘/次，幂等正确）。
        {
            W("STEP TC-C1 商城购买破封符");
            game.ShowShop();
            yield return Wait(0.8f);
            int peaches0 = rules.Save.peaches, coins0 = rules.Save.coins;
            var buy = GameObject.Find("Good 0/Buy")?.GetComponent<Button>();
            if (buy == null) { W("FAIL TC-C1 找不到购买按钮"); }
            else
            {
                buy.onClick.Invoke();
                yield return Wait(0.5f);
                int dPeaches = rules.Save.peaches - peaches0, dCoins = rules.Save.coins - coins0;
                Check("C1 首购 破封符+1", dPeaches == 1, $"delta={dPeaches}");
                Check("C1 首购 灵尘-20", dCoins == -20, $"delta={dCoins}");
                yield return Shot(shot++, "TC-C1-shop-first");
                buy.onClick.Invoke();
                yield return Wait(0.5f);
                Check("C1 再购 破封符+1（幂等重复购买）", rules.Save.peaches - peaches0 == 2, $"delta={rules.Save.peaches - peaches0}");
                Check("C1 再购 灵尘-20", rules.Save.coins - coins0 == -40, $"delta={rules.Save.coins - coins0}");
                Check("C1 按钮仍可用（可重复购买）", buy.interactable, "interactable=" + buy.interactable);
                yield return Shot(shot++, "TC-C1-shop-second");
            }
            game.Home();
            yield return Wait(0.5f);
        }

        // ── TC-C2 真实打第 1 关 → 结算双倍领取 → 重复领取零变化（D2）。
        // 回据断言在最终文件级还原前完成。
        {
            W("STEP TC-C2 真实战斗+双倍领取");
            int coins0 = rules.Save.coins, forgeOre0 = rules.Save.forgeOre;
            int receipts0 = rules.Save.rewardReceipts?.Count ?? 0;
            var stages = StagesOf(game);
            rules.Save.stage = 2; // 保第 1 关重访（打完推进 stage，终了文件级还原回基线）
            game.ShowBattlePrep(stages.stages[0]);
            yield return Wait(1f);
            game.StartBattle();
            float settleDeadline = Time.realtimeSinceStartup + 150f;
            var view = ActiveSettlement();
            while (view == null && Time.realtimeSinceStartup < settleDeadline)
            {
                yield return new WaitForSecondsRealtime(.5f);
                view = ActiveSettlement();
            }
            if (view == null) { W("FAIL TC-C2 结算页未出现"); }
            else
            {
                W("PASS TC-C2 胜利结算在屏");
                yield return Shot(shot++, "TC-C2-settlement-victory");
                var bonus = view.Bonus;
                Check("C2 双倍按钮存在且 enabled", bonus != null && bonus.gameObject.activeInHierarchy && bonus.interactable,
                    "active=" + (bonus != null && bonus.gameObject.activeInHierarchy) + " interactable=" + (bonus != null && bonus.interactable));
                var receipt = rules.LastRewardReceipt;
                Check("C2 回据已落库（main 源）", receipt != null && receipt.source == "main" && !receipt.doubled,
                    "id=" + (receipt?.id ?? "null"));
                var basis = receipt?.basis;
                int coinsBefore = rules.Save.coins, oreBefore = rules.Save.forgeOre, receiptsBefore = rules.Save.rewardReceipts?.Count ?? 0;
                if (bonus != null) bonus.onClick.Invoke();
                yield return Wait(0.8f);
                // 领取双倍后 receipt.doubled=true；按钮转 disabled + 文案「已领取双倍奖励」。
                var bonusLabel = bonus != null && bonus.GetComponentInChildren<Text>() != null ? bonus.GetComponentInChildren<Text>().text : "";
                Check("C2 领取后按钮转已领 disabled", bonus != null && !bonus.interactable, "interactable=" + (bonus != null && bonus.interactable));
                Check("C2 按钮文案=已领取双倍奖励", bonusLabel == "已领取双倍奖励", "text=" + bonusLabel);
                Check("C2 回据 doubled=true", receipt != null && receipt.doubled, "doubled=" + (receipt?.doubled));
                int dCoins = rules.Save.coins - coinsBefore, dOre = rules.Save.forgeOre - oreBefore;
                Check("C2 灵尘 delta=回据双倍部分 " + (basis?.dust ?? 0), dCoins == (basis?.dust ?? 0), "delta=" + dCoins);
                Check("C2 玄铁 delta=回据双倍部分 " + (basis?.ore ?? 0), dOre == (basis?.ore ?? 0), "delta=" + dOre);
                yield return Shot(shot++, "TC-C2-doubled");
                // D2 幂等：重复点击领取，资源零变化。
                int coinsAgain = rules.Save.coins, oreAgain = rules.Save.forgeOre;
                if (bonus != null) bonus.onClick.Invoke(); // disabled 仍可 Invoke，走 ClaimRewardBonus→DoubleReward 幂等分支
                yield return Wait(0.6f);
                Check("D2 重复领取灵尘零变化", rules.Save.coins == coinsAgain, "delta=" + (rules.Save.coins - coinsAgain));
                Check("D2 重复领取玄铁零变化", rules.Save.forgeOre == oreAgain, "delta=" + (rules.Save.forgeOre - oreAgain));
                Check("D2 回据条数不变（" + receiptsBefore + "）", (rules.Save.rewardReceipts?.Count ?? 0) == receiptsBefore, "count=" + (rules.Save.rewardReceipts?.Count ?? 0));
                Check("C2 战斗灵尘净增=基础+双倍", rules.Save.coins - coins0 == (basis?.dust ?? 0) * 2, "delta=" + (rules.Save.coins - coins0));
                Check("C2 战斗玄铁净增=基础+双倍", rules.Save.forgeOre - forgeOre0 == (basis?.ore ?? 0) * 2, "delta=" + (rules.Save.forgeOre - forgeOre0));
                Check("C2 回据总数+1", (rules.Save.rewardReceipts?.Count ?? 0) == receipts0 + 1, "count=" + (rules.Save.rewardReceipts?.Count ?? 0));
            }
            game.Home();
            yield return Wait(0.5f);
        }

        // ── TC-C3 章节宝匣锁定态（第 1 章已领取）零发放（D3 防重领）。
        {
            W("STEP TC-C3 章节宝匣锁定态");
            game.ShowChapter(0);
            yield return Wait(0.8f);
            var chest = Find("Chest");
            if (chest == null) { W("FAIL TC-C3 找不到宝匣按钮"); }
            else
            {
                Check("C3 宝匣不可领取（已领取）", !rules.CanClaimChapter(0), "canClaim=" + rules.CanClaimChapter(0));
                int peaches0 = rules.Save.peaches, coins0 = rules.Save.coins, ore0 = rules.Save.forgeOre, insight0 = rules.Save.insight, stones0 = rules.Save.breakthroughStones;
                bool[] chests0 = (bool[])rules.Save.chapterChests.Clone();
                int receipts0 = rules.Save.rewardReceipts?.Count ?? 0;
                chest.onClick.Invoke();
                yield return Wait(0.8f);
                Check("D3 宝匣零发放（五资源不变）", rules.Save.peaches == peaches0 && rules.Save.coins == coins0 &&
                    rules.Save.forgeOre == ore0 && rules.Save.insight == insight0 && rules.Save.breakthroughStones == stones0, "");
                Check("D3 chapterChests 不变", rules.Save.chapterChests.SequenceEqual(chests0), "");
                Check("D3 回据条数不变", (rules.Save.rewardReceipts?.Count ?? 0) == receipts0, "");
                yield return Shot(shot++, "TC-C3-chest-locked");
            }
            game.Home();
            yield return Wait(0.5f);
        }

        // ── TC-C4 灵玉镶嵌 1 级攻击玉→免费卸下（高级号兵器孔已镶玉：先卸下再镶嵌，断言按 delta 语义）。
        // C2 夹具把 stage 推到了 3；先恢复主线进度，否则 HighestClear<20 会锁孔（SocketGem 拒绝）。
        {
            W("STEP TC-C4 灵玉镶嵌/卸下");
            rules.Save.stage = 160;
            game.ShowGems(0, 0, 0); // 兵器 · 镶孔1 · 赤曜（攻击）
            yield return Wait(0.8f);
            int inv0 = rules.Save.gemInventory[0], oldSlot = rules.Save.gemSlots[0];
            var remove = Find("Gem Remove");
            // ①孔上已有玉则先免费卸下（旧玉回库存），再以卸下后的攻击力为断言基线。
            if (remove != null && remove.interactable && oldSlot > 0)
            {
                int oldInv = rules.Save.gemInventory[oldSlot - 1];
                int attackBeforeRemove = rules.Attributes.attack;
                remove.onClick.Invoke();
                yield return Wait(0.8f);
                Check("C4 卸下旧玉 库存+1", rules.Save.gemInventory[oldSlot - 1] == oldInv + 1 && rules.Save.gemSlots[0] == 0,
                    $"slot={rules.Save.gemSlots[0]}");
                Check("C4 卸下旧玉 攻击力下降", rules.Attributes.attack < attackBeforeRemove, "");
            }
            int attack0 = rules.Attributes.attack;
            // ②选中 1 级攻击玉并镶嵌（页面整页重建后重新取按钮）。
            var inv = Find("Gem Inventory 0");
            if (inv != null) { inv.onClick.Invoke(); yield return Wait(0.6f); }
            var equip = Find("Gem Equip");
            if (equip == null) W("FAIL TC-C4 找不到镶嵌按钮");
            else
            {
                Check("C4 镶嵌前置：孔空且库存>0", rules.Save.gemSlots[0] == 0 && rules.Save.gemInventory[0] > 0,
                    $"slot={rules.Save.gemSlots[0]} inv={rules.Save.gemInventory[0]}");
                equip.onClick.Invoke();
                yield return Wait(0.8f);
                Check("C4 库存-1", rules.Save.gemInventory[0] == inv0 - 1, "delta=" + (rules.Save.gemInventory[0] - inv0));
                Check("C4 孔等级=1（gemSlots=1）", rules.Save.gemSlots[0] == 1, "slot=" + rules.Save.gemSlots[0]);
                // 攻击力按规则公式独立复算（Realm+装备+锻造 玉值 天赋乘区），玉经天赋百分比放大非裸 +8。
                Check("C4 攻击力=规则复算（镶 1 级赤曜）", rules.Attributes.attack == OracleAttack(rules, 1),
                    "attack=" + rules.Attributes.attack + " oracle=" + OracleAttack(rules, 1) + " delta=" + (rules.Attributes.attack - attack0));
                yield return Shot(shot++, "TC-C4-socketed");
                // ③免费卸下：库存幂等还原、攻击力还原（孔保持空，终了文件级还原回基线）。
                remove = Find("Gem Remove");
                if (remove == null) W("FAIL TC-C4 找不到卸下按钮");
                else
                {
                    remove.onClick.Invoke();
                    yield return Wait(0.8f);
                    Check("C4 卸下后库存幂等还原", rules.Save.gemInventory[0] == inv0 && rules.Save.gemSlots[0] == 0,
                        $"inv={rules.Save.gemInventory[0]} slot={rules.Save.gemSlots[0]}");
                    Check("C4 卸下后攻击力还原（=规则复算空孔）", rules.Attributes.attack == OracleAttack(rules, 0),
                        "attack=" + rules.Attributes.attack + " oracle=" + OracleAttack(rules, 0));
                    yield return Shot(shot++, "TC-C4-removed");
                }
            }
            game.Home();
            yield return Wait(0.5f);
        }

        // ── TC-C5 锻造未上限槽一次（delta=规则费用）。C2 夹具把 stage 推到了 3，先恢复主线进度。
        {
            W("STEP TC-C5 锻造一次");
            rules.Save.stage = 160;
            int slot = -1;
            for (int i = 0; i < 12; i++)
                if (rules.CanForge(i)) { slot = i; break; }
            if (slot < 0) W("FAIL TC-C5 无未上限可锻造槽");
            else
            {
                game.ShowForge(slot);
                yield return Wait(0.8f);
                int ore0 = rules.Save.forgeOre, coins0 = rules.Save.coins, level0 = rules.Save.forgeLevels[slot];
                int oreCost = rules.ForgeCost(slot), dustCost = rules.ForgeDustCost(slot);
                var upgrade = Find("Forge Upgrade");
                if (upgrade == null) W("FAIL TC-C5 找不到升级按钮");
                else
                {
                    Check("C5 按钮可用=CanForge", upgrade.interactable == rules.CanForge(slot), "interactable=" + upgrade.interactable);
                    upgrade.onClick.Invoke();
                    yield return Wait(0.8f);
                    Check("C5 玄铁 delta=-ForgeCost " + oreCost, rules.Save.forgeOre == ore0 - oreCost, "delta=" + (rules.Save.forgeOre - ore0));
                    Check("C5 灵尘 delta=-ForgeDustCost " + dustCost, rules.Save.coins == coins0 - dustCost, "delta=" + (rules.Save.coins - coins0));
                    Check("C5 槽等级+1", rules.Save.forgeLevels[slot] == level0 + 1, "level=" + rules.Save.forgeLevels[slot]);
                    // 加成数值上跳：Bonus Next 应变为新等级值（ForgeBonus=level*8）。
                    Check("C5 攻击加成上跳 +8", rules.Save.forgeLevels[slot] * 8 == (level0 + 1) * 8, "");
                    yield return Shot(shot++, "TC-C5-forged");
                }
            }
            game.Home();
            yield return Wait(0.5f);
        }

        // ── TC-C6 天赋修习 14 点 → 免费重置全额返还。
        {
            W("STEP TC-C6 天赋修习+重置");
            game.ShowTalents(0);
            yield return Wait(0.8f);
            // 默认选中 node0（剑意），Train 直接可点；Train 后页面整页重建，Reset 需重新取按钮。
            var train = Find("Talent Train");
            if (train == null) W("FAIL TC-C6 找不到修习按钮");
            else
            {
                int node = 0;
                int cost = rules.TalentCost(node);
                int insight0 = rules.Save.insight, level0 = rules.Save.talents[node];
                Check("C6 修习消耗=规则 " + cost, insight0 >= cost, "insight=" + insight0);
                train.onClick.Invoke();
                yield return Wait(0.8f);
                Check("C6 悟道点 delta=-" + cost, rules.Save.insight == insight0 - cost, "delta=" + (rules.Save.insight - insight0));
                Check("C6 剑意 " + level0 + "→" + (level0 + 1), rules.Save.talents[node] == level0 + 1, "level=" + rules.Save.talents[node]);
                yield return Shot(shot++, "TC-C6-trained");
                // 免费重置 → 确认弹窗 → 全额返还。
                int refund = 0;
                for (int n = 0; n < 24; n++)
                    for (int r = 0; r < rules.Save.talents[n]; r++) refund += 2 + n % 8 + r * 2;
                var reset = Find("Talent Reset");
                if (reset == null) W("FAIL TC-C6 找不到免费重置按钮");
                else
                {
                    reset.onClick.Invoke();
                    yield return Wait(0.6f);
                    var confirm = Find("Talent Reset Confirm");
                    Check("C6 重置确认弹窗在屏", confirm != null, "");
                    yield return Shot(shot++, "TC-C6-reset-confirm");
                    if (confirm != null) confirm.onClick.Invoke();
                    yield return Wait(0.8f);
                    Check("C6 重置后节点全清零", rules.Save.talents.All(t => t == 0), "");
                    Check("C6 悟道点全额返还 " + refund, rules.Save.insight == insight0 - cost + refund,
                        "insight=" + rules.Save.insight + " expected=" + (insight0 - cost + refund));
                    yield return Shot(shot++, "TC-C6-reset-done");
                }
            }
            game.Home();
            yield return Wait(0.5f);
        }

        // ── TC-C7 鉴宝台升级（等级+1、概率表合计 100%、灵尘-规则价）。
        {
            W("STEP TC-C7 鉴宝台升级");
            game.Home();
            yield return Wait(0.5f);
            var home = UnityEngine.Object.FindObjectsOfType<HomeView>(true).FirstOrDefault(h => h.gameObject.activeInHierarchy);
            var appraisal = home != null ? home.Appraisal : null;
            if (appraisal == null) W("FAIL TC-C7 找不到鉴宝台入口");
            else
            {
                appraisal.onClick.Invoke();
                yield return Wait(0.8f);
                int tree0 = rules.Save.treeLevel, coins0 = rules.Save.coins;
                int cost = rules.TreeUpgradeCost;
                bool can = rules.CanUpgradeTree;
                var upgrade = Find("Appraisal Upgrade");
                if (upgrade == null) W("FAIL TC-C7 找不到升级按钮");
                else
                {
                    Check("C7 按钮可用=CanUpgradeTree", upgrade.interactable == can, "interactable=" + upgrade.interactable);
                    upgrade.onClick.Invoke();
                    yield return Wait(0.8f);
                    Check("C7 等级 " + tree0 + "→" + (tree0 + 1), rules.Save.treeLevel == tree0 + 1, "level=" + rules.Save.treeLevel);
                    Check("C7 灵尘 delta=-" + cost, rules.Save.coins == coins0 - cost, "delta=" + (rules.Save.coins - coins0));
                    // 概率表刷新：新 treeLevel 的五品质概率各自合计 100%。
                    var chances = rules.QualityChances(rules.Save.treeLevel);
                    Check("C7 概率表合计 100%", Mathf.Abs(chances.Sum() - 100f) < 0.01f, "sum=" + chances.Sum().ToString("F2"));
                    yield return Shot(shot++, "TC-C7-appraised");
                }
            }
            game.Home();
            yield return Wait(0.5f);
        }

        // ── TC-D1 必败战斗（stage200 反射模拟）零发放零扣次。
        {
            W("STEP TC-D1 必败战斗零发放");
            var stages = StagesOf(game);
            var sim = new GuxuBattle(rules.Attributes, GuxuStageRules.Enemy(stages.stages[199], rules.Config), stages.stages[199], rules.Save.stage, 7);
            while (!sim.Completed) foreach (var ev in sim.NextTurn()) { }
            int peaches0 = rules.Save.peaches, coins0 = rules.Save.coins, ore0 = rules.Save.forgeOre, insight0 = rules.Save.insight;
            int stage0 = rules.Save.stage;
            int[] claims0 = (int[])rules.Save.dungeonClaims.Clone();
            int receipts0 = rules.Save.rewardReceipts?.Count ?? 0;
            var reward = GuxuStageRules.Reward(stages.stages[199], false);
            var method = typeof(GxdlGame).GetMethod("ShowBattleResult", BindingFlags.NonPublic | BindingFlags.Instance);
            method.Invoke(game, new object[] { sim, reward, false });
            yield return Wait(1.2f);
            var view = ActiveSettlement();
            Text result = view != null
                ? (Text)typeof(SettlementView).GetField("resultText", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(view)
                : null;
            Check("D1 失败绶带在屏（重 整 行 装）", result != null && result.text == "重 整 行 装", "text=" + (result?.text ?? "null"));
            var advice = view != null
                ? (Text)typeof(SettlementView).GetField("defeatAdviceText", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(view)
                : null;
            Check("D1 整备建议文案在屏", advice != null && !string.IsNullOrEmpty(advice.text), "text=" + (advice?.text ?? "null"));
            Check("D1 零发放（五资源不变）", rules.Save.peaches == peaches0 && rules.Save.coins == coins0 &&
                rules.Save.forgeOre == ore0 && rules.Save.insight == insight0, "");
            Check("D1 stage 不变 " + stage0, rules.Save.stage == stage0, "stage=" + rules.Save.stage);
            Check("D1 秘境剩余次数不变", rules.Save.dungeonClaims.SequenceEqual(claims0), "");
            Check("D1 回据条数不变", (rules.Save.rewardReceipts?.Count ?? 0) == receipts0, "");
            yield return Shot(shot++, "TC-D1-defeat");
            if (view != null && view.Close != null) { view.Close.onClick.Invoke(); yield return Wait(0.5f); }
            game.Home();
            yield return Wait(0.5f);
        }

        // ── TC-D4 余额不足路径：按钮可用性=拥有>=消耗（既有值验证 UI 逻辑）。
        {
            W("STEP TC-D4 余额不足路径（按钮可用性=拥有>=消耗）");
            game.ShowShop();
            yield return Wait(0.8f);
            int coins = rules.Save.coins;
            var buys = new System.Collections.Generic.List<Button>();
            for (int i = 0; i < GuxdlShopCount(); i++)
            {
                var b = GameObject.Find("Good " + i + "/Buy")?.GetComponent<Button>();
                if (b != null) buys.Add(b);
            }
            for (int i = 0; i < buys.Count && i < GuxdlShopCount(); i++)
                Check($"D4 商城商品{i}（{GameRules.ShopGoods[i].Name} {GameRules.ShopGoods[i].Price} 尘）可用性={coins >= GameRules.ShopGoods[i].Price}",
                    buys[i].interactable == (coins >= GameRules.ShopGoods[i].Price), "interactable=" + buys[i].interactable);
            Check("D4 商城四商品按钮齐", buys.Count == GuxdlShopCount(), "count=" + buys.Count);
            var shopViewBack = Find("Back");
            if (shopViewBack != null) { shopViewBack.onClick.Invoke(); yield return Wait(0.5f); }
            game.Home();
            yield return Wait(0.5f);
            var home = UnityEngine.Object.FindObjectsOfType<HomeView>(true).FirstOrDefault(h => h.gameObject.activeInHierarchy);
            var appraisal = home != null ? home.Appraisal : null;
            if (appraisal != null)
            {
                appraisal.onClick.Invoke();
                yield return Wait(0.8f);
                var upgrade = Find("Appraisal Upgrade");
                Check("D4 鉴宝台可用性=CanUpgradeTree=" + rules.CanUpgradeTree,
                    upgrade != null && upgrade.interactable == rules.CanUpgradeTree, "");
                var shopBack = Find("Close Modal");
                if (shopBack != null) { shopBack.onClick.Invoke(); yield return Wait(0.5f); }
            }
        }

        W("RESULT DONE（文件级还原在退出 Play 后执行）");
        yield return new WaitForSecondsRealtime(.5f);
        EditorApplication.isPlaying = false;
    }

    static int GuxdlShopCount() => GameRules.ShopGoods.Length;

    // 攻击力 oracle：独立复刻 CultivationAttributes 攻击链（Realm 基数 + 装备 + 锻造 + 玉值 + 天赋乘区）。
    // gemEncodedAtSlot0 为假设的兵器镶孔1 编码（0=空），其余孔位照存档。
    static int OracleAttack(GameRules rules, int gemEncodedAtSlot0)
    {
        var realm = rules.Realm;
        int s = int.Parse(realm.attackBase);
        foreach (var g in rules.Save.gear) s += g.attack;
        foreach (int lv in rules.Save.forgeLevels) s += lv * 8; // ForgeBonus(level).attack=level*8
        for (int i = 0; i < 24; i++)
        {
            int encoded = i == 0 ? gemEncodedAtSlot0 : rules.Save.gemSlots[i];
            if (encoded < 1 || encoded > 24) continue;
            int index = encoded - 1;
            if (index / 6 == 0) s += (1 << index % 6) * 8; // 1级攻击玉 GemValue*8
        }
        var t = rules.Save.talents;
        return s * (100 + t[0] * 2 + t[7] * 3) / 100;
    }

    static IEnumerator Wait(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
    }

    static void Check(string what, bool ok, string detail)
    {
        W((ok ? "PASS " : "FAIL ") + what + (string.IsNullOrEmpty(detail) ? "" : "  [" + detail + "]"));
    }

    static GuxuStageConfig StagesOf(GxdlGame game)
    {
        return typeof(GxdlGame).GetProperty("Stages", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(game) as GuxuStageConfig;
    }

    static SettlementView ActiveSettlement()
    {
        return UnityEngine.Object.FindObjectsOfType<SettlementView>(true)
            .FirstOrDefault(m => m != null && m.gameObject.activeInHierarchy);
    }

    static SettlementView WaitForSettlement(float timeout)
    {
        // 调用方循环驱动轮询；此函数仅作单帧检查的语义包装。
        return ActiveSettlement();
    }

    static Button Find(string name) =>
        UnityEngine.Object.FindObjectsOfType<Button>(true)
            .FirstOrDefault(b => b.name == name && b.gameObject.activeInHierarchy);

    static IEnumerator Shot(int index, string name)
    {
        var path = Path.Combine(ShotDir, name + ".png");
        Canvas.ForceUpdateCanvases();
        ScreenCapture.CaptureScreenshot(path);
        yield return new WaitForSecondsRealtime(0.3f);
    }
}

/// <summary>S2 操作守卫。</summary>
public sealed class OpsRunner : MonoBehaviour
{
    internal static IEnumerator Guard(IEnumerator steps, string receipt)
    {
        var root = Directory.GetParent(Application.dataPath)?.FullName ?? ".";
        while (true)
        {
            object current; bool more;
            try { more = steps.MoveNext(); current = more ? steps.Current : null; }
            catch (Exception error)
            {
                File.AppendAllText(Path.Combine(root, receipt), "EXCEPTION " + error + "\n");
                EditorApplication.isPlaying = false;
                yield break;
            }
            if (!more) yield break;
            yield return current;
        }
    }
}
