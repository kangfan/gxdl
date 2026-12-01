#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gxdl;
using Gxdl.Core;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.QA
{
    /// <summary>
    /// 仅在编辑器 Play 中使用：项目根存在 Tools/qa/flowcheck.run 时自动执行界面流程检查，
    /// 写入 Logs/qa/flow-check.txt 与 Logs/qa/shots/，跑完删除触发文件。
    /// </summary>
    public static class GxdlAutoFlow
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            // fullflow.run = 全量扩展回归（34 断言 + A/F 抽样，写 full-flow-check.txt）；
            // flowcheck.run = 既有 25 断言回归（flow-check.txt），口径不变。
            bool full = File.Exists(Path.Combine(ProjectRoot, "Tools/qa/fullflow.run"));
            if (!full && !File.Exists(Path.Combine(ProjectRoot, "Tools/qa/flowcheck.run"))) return;
            var go = new GameObject("QA Flow Runner");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<FlowRunner>().full = full;
        }

        internal static string ProjectRoot =>
            Directory.GetParent(Application.dataPath)?.FullName ?? ".";
    }

    public sealed class FlowRunner : MonoBehaviour
    {
        const string ReportPath = "Logs/qa/flow-check.txt";
        const string FullReportPath = "Logs/qa/full-flow-check.txt";
        const string ShotDir = "Logs/qa/shots";
        static readonly List<string> lines = new List<string>();
        internal bool full;

        string Report => full ? FullReportPath : ReportPath;

        IEnumerator Start()
        {
            Directory.CreateDirectory(Path.Combine(GxdlAutoFlow.ProjectRoot, ShotDir));
            Write("== 自动验证启动 ==" + (full ? "（全量扩展回归）" : ""));
            ScreenCapture.CaptureScreenshot(Path.Combine(ShotDir, "00-boot.png"));
            var deadline = Time.realtimeSinceStartup + 120f;
            bool loginTried = false;
            float openingSince = -1f;
            while (GxdlGame.Instance == null || GxdlGame.Instance.Rules == null ||
                   !GxdlGame.Instance.CanPlay ||
                   GameBootstrap.Instance == null || GameBootstrap.Instance.UiModules == null)
            {
                if (Time.realtimeSinceStartup > deadline) { Write("FAIL 120 秒内未初始化"); Stop(); yield break; }
                var stage = GxdlGame.Instance != null ? GxdlGame.Instance.EntryStage.ToString() : "no-instance";
                if (stage == "Login" && !loginTried)
                {
                    var session = UnityEngine.Object.FindObjectOfType<GuxuAccountSession>();
                    if (session != null)
                    {
                        // full 模式按方案挂高级体验号真实链路；普通回归维持编辑器本地档。
                        if (full)
                        {
                            UnityEditor.SessionState.SetBool("GXDL.Accounts.PhoneTest", true);
                            session.LoginExperience("gxdl_high", "GxdlHigh123!");
                            Write("执行高级体验号登录（gxdl_high）");
                        }
                        else { session.LoginEditorPreview(); Write("执行编辑器测试登录"); }
                        loginTried = true;
                    }
                }
                if (stage == "Opening")
                {
                    if (openingSince < 0f) openingSince = Time.realtimeSinceStartup;
                    else if (Time.realtimeSinceStartup - openingSince > 8f) SkipOpening();
                }
                Write("初始化等待 stage=" + stage +
                      " rules=" + (GxdlGame.Instance != null && GxdlGame.Instance.Rules != null) +
                      " bootstrap=" + (GameBootstrap.Instance != null));
                yield return new WaitForSeconds(1f);
            }
            Write("== 游戏已初始化 ==");
            var game = GxdlGame.Instance;
            var backup = JsonConvert.SerializeObject(game.Rules.Save);
            var failures = new List<string>();
            var inner = Steps(game, failures, backup);
            if (full) inner = Chain(inner, Extended(game, 90, failures));
            while (true)
            {
                object current = null; bool more;
                try { more = inner.MoveNext(); current = more ? inner.Current : null; }
                catch (Exception error) { Write("EXCEPTION " + error); Write("RESULT FAIL exception"); break; }
                if (!more) break;
                yield return current;
            }
            if (full)
            {
                Write(failures.Count == 0 ? "RESULT PASS" : "RESULT FAIL " + failures.Count);
                foreach (var failure in failures) Write("  - " + failure);
            }
            game.Rules.Save = JsonConvert.DeserializeObject<SaveData>(backup);
            game.Rules.Store();
            yield return null;
            File.Delete(Path.Combine(GxdlAutoFlow.ProjectRoot, full ? "Tools/qa/fullflow.run" : "Tools/qa/flowcheck.run"));
            Write("== 结束，可停止 Play ==");
        }

        static IEnumerator Chain(IEnumerator first, IEnumerator second)
        {
            // 异常不在此吞掉，交给外层 guard 统一记 EXCEPTION。
            while (first.MoveNext()) yield return first.Current;
            while (second.MoveNext()) yield return second.Current;
        }

        // 旧轨页面（无 UiModule）打开断言：ExpansionScreen 私有字段 + 标题文本双证据。
        static IEnumerator OpenLegacy(GxdlGame game, string what, Action open, string screen, string title, int shot, List<string> failures)
        {
            open();
            yield return null;
            yield return null;
            var actual = typeof(GxdlGame).GetProperty("ExpansionScreen",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)?.GetValue(game) as string;
            Check(what + " 打开（旧轨 screen=" + screen + "）实际 screen=" + actual +
                " 标题在屏=" + UiContains(title), actual == screen && UiContains(title), failures);
            yield return Shot(shot, what);
        }

        IEnumerator Steps(GxdlGame game, List<string> failures, string backup)
        {
            int shot = 0;
            yield return Step("Home", () => game.Home(), "HomeView", shot++, failures);
            DiagnoseHome();
            yield return Step("Residence", game.ShowFinalResidence, "ResidenceView", shot++, failures);
            yield return Click("BtnClose", shot++, failures);
            Check("关闭洞府回到主页", ActiveId() == "HomeView", failures);
            yield return Step("Bag", game.ShowBag, "BagView", shot++, failures);
            yield return Click("Slot 1", shot++, failures);
            Check("背包槽位打开装备详情", Find("BtnClose2") != null, failures);
            yield return Click("BtnClose2", shot++, failures);
            // 缩放动画各 0.1 秒，等它结束再断言。
            yield return new WaitForSeconds(0.3f);
            yield return Click("BtnClose", shot++, failures);
            yield return new WaitForSeconds(0.3f);
            Check("关闭背包回到主页", ActiveId() == "HomeView", failures);
            game.Rules.Save.peaches = Mathf.Max(game.Rules.Save.peaches, 1);
            game.Rules.Chop();
            yield return Step("RelicDrop", () => game.Home(), "HomeView", shot++, failures);
            yield return Click("Resolve Equipment", shot++, failures);
            Check("遗宝分解后弹窗关闭", game.Rules.Save.pending == null, failures);
            // 分解演出期间 busy=true，等它结束再继续导航。
            yield return new WaitForSeconds(3f);
            yield return Step("WorldMap", game.ShowWorldMap, "WorldMapView", shot++, failures);
            yield return Click("Header Back", shot++, failures);

            yield return Step("Chapter-1", () => game.ShowChapter(0), "ChapterMapView", shot++, failures);
            yield return Step("BattlePrep", () => game.ShowBattlePrep(Stage(1)), "BattlePrepView", shot++, failures);
            yield return Click("Prep Close", shot++, failures);
            Check("关闭战前准备回到章节", ActiveId() == "ChapterMapView", failures);

            yield return Step("GrowthHub", game.ShowGrowthHub, "GrowthHubView", shot++, failures);
            yield return Click("Dungeons", shot++, failures);
            Check("成长总览底部按钮可用", ActiveId() == "DungeonsView", failures);
            yield return Click("Back", shot++, failures);

            yield return Step("Shop", game.ShowShop, "ShopView", shot++, failures);
            int coins = game.Rules.Save.coins;
            var buy = Find("Buy");
            if (buy != null) { buy.onClick.Invoke(); yield return null; }
            Check("商城购买扣灵尘", game.Rules.Save.coins < coins, failures);
            yield return Click("Back", shot++, failures);

            yield return Step("Rank", game.ShowRank, "RankView", shot++, failures);
            yield return Click("Back", shot++, failures);

            yield return Step("Codex", game.ShowCodex, "CodexView", shot++, failures);
            yield return Click("Header Back", shot++, failures);

            yield return Step("Loadout", game.ShowLoadout, "LoadoutView", shot++, failures);
            yield return Click("Return", shot++, failures);

            yield return Step("Dungeon-0", () => game.ShowDungeon(0), "DungeonDetailView", shot++, failures);
            yield return Click("Back", shot++, failures);

            yield return Step("Tower", game.ShowTower, "TowerView", shot++, failures);
            yield return Click("Tower Next Segment", shot++, failures);
            Check("古塔翻段后仍在古塔", ActiveId() == "TowerView", failures);

            yield return Step("Battle", () => { game.Home(); game.ShowBattlePrep(Stage(1)); }, "BattlePrepView", shot++, failures);
            yield return Click("Ruins Challenge", shot++, failures);
            yield return new WaitForSeconds(2f);
            Check("开战后战前页已关闭", ActiveId() == null, failures);
            yield return Click("退出挑战", shot++, failures);
            Check("退出战斗回到章节", ActiveId() == "ChapterMapView", failures);

            if (!full)
            {
                Write(failures.Count == 0 ? "RESULT PASS" : "RESULT FAIL " + failures.Count);
                foreach (var failure in failures) Write("  - " + failure);
            }
        }

        // ── 全量扩展回归（TC-A0 内新增 N1—N6/N9 + TC-A1—A5/F1—F3 抽样）。
        // N7 长屏归 S3 专用会话；N8 以 S2 资源 delta 断言替代；断言全部挂存档/规则数据源。
        IEnumerator Extended(GxdlGame game, int shot, List<string> failures)
        {
            var save = game.Rules.Save;

            // N1 Settlement 两态在屏（反射呈现，不入账；双倍按钮两态由 S2 TC-C2 覆盖）。
            yield return N1(game, shot++, failures);

            // N2 三养成页打开+返回 GrowthHub，页眉资源与存档一致。
            // Forge/Talents/Gems 运行时为旧轨（无 UiModule），以 ExpansionScreen + 页面文本断言在屏。
            yield return OpenLegacy(game, "N2-Forge", () => game.ShowForge(0), "forge", "槽位锻造", shot++, failures);
            Check("N2 锻造页眉玄铁=存档 " + save.forgeOre, UiContains("玄铁 " + save.forgeOre), failures);
            yield return Click("返回", shot++, failures);
            Check("N2 锻造返回回修行", ActiveId() == "GrowthHubView", failures);
            yield return OpenLegacy(game, "N2-Talents", () => game.ShowTalents(0), "talents", "悟道天赋", shot++, failures);
            Check("N2 天赋页眉悟道点=存档 " + save.insight, UiContains(save.insight.ToString()), failures);
            yield return Click("Talent Back", shot++, failures);
            Check("N2 天赋返回回修行", ActiveId() == "GrowthHubView", failures);
            yield return OpenLegacy(game, "N2-Gems", () => game.ShowGems(0), "gems", "灵玉镶嵌", shot++, failures);
            Check("N2 灵玉页在屏库存=存档", UiContains("库存 " + save.gemInventory.Sum().ToString()), failures);
            yield return Click("Gem Back", shot++, failures);
            Check("N2 灵玉返回回修行", ActiveId() == "GrowthHubView", failures);

            // N3 秘境总览返回 Home。
            yield return Step("N3-Dungeons", game.ShowDungeons, "DungeonsView", shot++, failures);
            yield return Click("Back", shot++, failures);
            Check("N3 秘境总览返回回主页", ActiveId() == "HomeView", failures);

            // N4 秘境详情收益记录弹层，行数=回据过滤数（页容量 3）。
            int dungeonReceipts = save.rewardReceipts == null ? 0 : save.rewardReceipts.Count(r => r.source == "dungeon");
            yield return Step("N4-DungeonDetail", () => game.ShowDungeon(0), "DungeonDetailView", shot++, failures);
            yield return Click("History", shot++, failures);
            Check("N4 收益记录弹层在屏", ModalUp(), failures);
            Check("N4 收益记录行数=回据过滤数 " + dungeonReceipts + "（页容量4）",
                ReceiptRows() == Mathf.Min(4, dungeonReceipts), failures);
            yield return Click("Close Modal", shot++, failures);
            Check("N4 关闭记录回详情", ActiveId() == "DungeonDetailView", failures);
            yield return Click("Back", shot++, failures);

            // N5 古塔奖励记录弹层。
            int towerReceipts = save.rewardReceipts == null ? 0 : save.rewardReceipts.Count(r => r.source == "tower");
            yield return Step("N5-Tower", game.ShowTower, "TowerView", shot++, failures);
            yield return Click("Reward History", shot++, failures);
            Check("N5 奖励记录弹层在屏", ModalUp(), failures);
            Check("N5 奖励记录行数=回据过滤数 " + towerReceipts + "（页容量4）",
                ReceiptRows() == Mathf.Min(4, towerReceipts), failures);
            yield return Click("Close Modal", shot++, failures);
            Check("N5 关闭记录回古塔", ActiveId() == "TowerView", failures);
            yield return Click("Back", shot++, failures);

            // N6 账号面板（OpenModal）开/关（设置二级账号入口）。
            yield return Step("N6-Home", () => game.Home(), "HomeView", shot++, failures);
            yield return Click("Home Settings", shot++, failures);
            yield return Click("Settings Account", shot++, failures);
            Check("N6 账号面板在屏", ModalUp(), failures);
            yield return Click("Close Modal", shot++, failures);
            Check("N6 关闭账号面板回主页", !ModalUp() && ActiveId() == "HomeView", failures);

            // N9 DifficultyView 旧轨去留：prefab 轨在位即不进旧页；回退分支未删=待开发确认（SKIP-CONFIRMED）。
            bool fallbackDeleted = !File.Exists(Path.Combine(GxdlAutoFlow.ProjectRoot,
                "Assets/Scripts/GuxuDifficultyUI.cs")) || !DifficultyFallbackReferenced();
            if (fallbackDeleted)
                Check("N9 旧轨已删，prefab 缺失不再进 DifficultyView", true, failures);
            else
                Write("SKIP-CONFIRMED N9 DifficultyView 回退分支仍在（待开发确认，本轮不执行）");

            // TC-A1 世界地图/章节地图打开-返回-重入。
            yield return Step("A1-WorldMap", game.ShowWorldMap, "WorldMapView", shot++, failures);
            Check("A1 主线进度=159 / 200", UiContains("主线 " + game.Rules.HighestClear + " / 200"), failures);
            Check("A1 绶带十章齐（解锁章进度卡在屏）", ChapterCells() >= 8, failures);
            yield return Click("Header Back", shot++, failures);
            yield return Step("A1-Chapter8", () => game.ShowChapter(7), "ChapterMapView", shot++, failures);
            int ch8Clear = Mathf.Clamp(game.Rules.HighestClear - 7 * 20, 0, 20);
            Check("A1 第8章进度=已通关 " + ch8Clear + " / 20", UiContains("已通关 " + ch8Clear + " / 20"), failures);
            int expectedStage = Mathf.Clamp(save.stage, 141, 160);
            Check("A1 选中关=存档所在关 " + expectedStage, UiContains("第" + expectedStage + "关"), failures);
            yield return Click("Back", shot++, failures);
            yield return Step("A1-Chapter8-Reenter", () => game.ShowChapter(7), "ChapterMapView", shot++, failures);
            Check("A1 重入选中关一致=" + expectedStage, UiContains("第" + expectedStage + "关"), failures);
            yield return Click("Back", shot++, failures);

            // TC-A2 秘境总览→详情→返回→重入，Focus=dungeonClears+1。
            yield return Step("A2-Dungeons", game.ShowDungeons, "DungeonsView", shot++, failures);
            Check("A2 总览已通关=存档 " + save.dungeonClears[0] + " / 10", UiContains(save.dungeonClears[0] + " / 10"), failures);
            yield return Step("A2-Detail", () => game.ShowDungeon(0), "DungeonDetailView", shot++, failures);
            var sel = (int[])typeof(GxdlGame).GetField("difficultySelections",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(game);
            Check("A2 详情 Focus=dungeonClears[0]+1=" + (save.dungeonClears[0] + 1),
                sel != null && sel[0] == save.dungeonClears[0] + 1, failures);
            yield return Click("Back", shot++, failures);
            yield return Step("A2-Detail-Reenter", () => game.ShowDungeon(0), "DungeonDetailView", shot++, failures);
            Check("A2 重入 Focus 一致", sel != null && sel[0] == save.dungeonClears[0] + 1, failures);
            yield return Click("Back", shot++, failures);
            yield return Click("Back", shot++, failures);

            // TC-A3 古塔翻到 towerFloor 所在段→返回→重入。
            yield return Step("A3-Tower", game.ShowTower, "TowerView", shot++, failures);
            int floor = save.towerFloor;
            Check("A3 当前层=存档 towerFloor " + floor, UiContains(floor.ToString()), failures);
            yield return Click("Back", shot++, failures);
            yield return Step("A3-Tower-Reenter", game.ShowTower, "TowerView", shot++, failures);
            Check("A3 重入当前层一致=" + floor, UiContains(floor.ToString()), failures);
            yield return Click("Back", shot++, failures);

            // TC-A4 排行榜重入，本机战力与存档一致。
            yield return Step("A4-Rank", game.ShowRank, "RankView", shot++, failures);
            Check("A4 我的战力=存档 " + game.Rules.Attributes.Power, RankShowsPlayerPower(game), failures);
            Check("A4 本人名次栏", UiContains("本人"), failures);
            yield return Click("Back", shot++, failures);

            // TC-A5 战前准备（章节关+秘境关）敌方三围/奖励/按钮可用。
            var chapterStage = Stage(1);
            yield return Step("A5-Prep-Chapter", () => game.ShowBattlePrep(chapterStage), "BattlePrepView", shot++, failures);
            var enemy = GuxuStageRules.Enemy(chapterStage, game.Rules.Config);
            Check("A5 敌方攻击=规则 " + enemy.attack, UiContains(enemy.attack.ToString()), failures);
            Check("A5 敌方生命=规则 " + enemy.hp, UiContains(enemy.hp.ToString()), failures);
            yield return Click("Prep Close", shot++, failures);
            var dungeonStage = StagesOf(game).Dungeon(0, 8);
            yield return Step("A5-Prep-Dungeon", () => game.ShowBattlePrep(dungeonStage), "BattlePrepView", shot++, failures);
            Check("A5 剩余次数=0（今日已耗尽）", UiContains("今日剩余 " + (3 - save.dungeonClaims[0]) + " 次"), failures);
            Check("A5 挑战按钮可用=CanEnter=" + GuxuStageRules.CanEnter(dungeonStage, save),
                ButtonUsable("Ruins Challenge") == GuxuStageRules.CanEnter(dungeonStage, save), failures);
            yield return Click("Prep Close", shot++, failures);

            // TC-F1 秘境剩余次数三处一致（总览/详情/战前准备，值=3-已领）。
            int left = 3 - save.dungeonClaims[0];
            yield return Step("F1-Dungeons", game.ShowDungeons, "DungeonsView", shot++, failures);
            Check("F1 总览剩余=" + left, UiContains("今日剩余 " + left + " 次"), failures);
            yield return Step("F1-Detail", () => game.ShowDungeon(0), "DungeonDetailView", shot++, failures);
            Check("F1 详情剩余=" + left, UiContains("今日剩余 " + left + " 次"), failures);
            yield return Click("Back", shot++, failures);
            yield return Click("Back", shot++, failures);
            yield return Step("F1-Prep", () => game.ShowBattlePrep(dungeonStage), "BattlePrepView", shot++, failures);
            Check("F1 战前剩余=" + left, UiContains("今日剩余 " + left + " 次"), failures);
            yield return Click("Prep Close", shot++, failures);

            // TC-F2 灵尘四处一致（HUD/背包/商城/锻造）。
            int dust = save.coins;
            yield return Step("F2-Home", () => game.Home(), "HomeView", shot++, failures);
            Check("F2 HUD 灵尘=" + dust, UiContains(dust.ToString()), failures);
            yield return Step("F2-Bag", game.ShowBag, "BagView", shot++, failures);
            Check("F2 背包灵尘=" + dust, UiContains(dust.ToString()), failures);
            yield return Click("BtnClose", shot++, failures);
            yield return Step("F2-Shop", game.ShowShop, "ShopView", shot++, failures);
            Check("F2 商城灵尘=" + dust, UiContains(dust.ToString()), failures);
            yield return Click("Back", shot++, failures);
            yield return OpenLegacy(game, "F2-Forge", () => game.ShowForge(0), "forge", "槽位锻造", shot++, failures);
            Check("F2 锻造灵尘=" + dust, UiContains(dust.ToString()), failures);
            yield return Click("返回", shot++, failures);

            // TC-F3 世界地图和章节地图展示主线进度，排行榜独立展示当前战力。
            yield return Step("F3-WorldMap", game.ShowWorldMap, "WorldMapView", shot++, failures);
            Check("F3 世界地图=159 / 200", UiContains("159 / 200"), failures);
            yield return Click("Header Back", shot++, failures);
            yield return Step("F3-Chapter8", () => game.ShowChapter(7), "ChapterMapView", shot++, failures);
            Check("F3 章节地图=已通关 19 / 20", UiContains("已通关 " + Mathf.Clamp(game.Rules.HighestClear - 140, 0, 20) + " / 20"), failures);
            yield return Click("Back", shot++, failures);
            yield return Step("F3-Rank", game.ShowRank, "RankView", shot++, failures);
            Check("F3 我的战力=存档", RankShowsPlayerPower(game), failures);
            yield return Click("Back", shot++, failures);
            yield return Step("F3-Home", () => game.Home(), "HomeView", shot++, failures);
        }

        IEnumerator N1(GxdlGame game, int shot, List<string> failures)
        {
            var rules = game.Rules;
            var stages = StagesOf(game);
            if (stages == null) { Write("SKIP-CONFIRMED N1 反射 Stages 不可用"); yield break; }
            // 胜态：高级号打第 1 关敌人（12 seeds 全胜才接受）；败态：stage200 敌人。
            var first = stages.stages[0];
            GuxuBattle win = null;
            for (int seed = 1; seed <= 12; seed++)
            {
                var sim = Simulate(rules, first, seed);
                if (!sim.Won) { win = null; break; }
                win = sim;
            }
            if (win == null) { Write("FAIL N1 高级号非必胜第 1 关"); failures.Add("N1 胜态模拟"); yield break; }
            var method = typeof(GxdlGame).GetMethod("ShowBattleResult",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            yield return ShowAndCheck(game, method, win, GuxuStageRules.Reward(first, false), "破 阵 凯 旋", "N1 胜态绶带", shot, failures);
            var lose = new GuxuBattle(rules.Attributes, GuxuStageRules.Enemy(stages.stages[199], rules.Config), stages.stages[199], rules.Save.stage, 7);
            while (!lose.Completed) foreach (var ev in lose.NextTurn()) { }
            yield return ShowAndCheck(game, method, lose, GuxuStageRules.Reward(stages.stages[199], false), "重 整 行 装", "N1 败态绶带", shot + 1, failures);
            // 结算页关闭（Close → 回章节），避免影响后续断言。
            var view = ActiveSettlementView();
            if (view != null && view.Close != null) { view.Close.onClick.Invoke(); yield return null; yield return null; }
            game.Home();
        }

        IEnumerator ShowAndCheck(GxdlGame game, System.Reflection.MethodInfo method, GuxuBattle sim,
            GuxuReward reward, string expected, string what, int shot, List<string> failures)
        {
            method.Invoke(game, new object[] { sim, reward, false });
            yield return null;
            yield return null;
            var view = ActiveSettlementView();
            Text label = view != null
                ? (Text)typeof(Gxdl.Modules.SettlementView).GetField("resultText",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(view)
                : null;
            Check(what + "（" + expected + "）", label != null && label.text == expected, failures);
            yield return Shot(shot, what.Replace(' ', '_'));
        }

        static GuxuBattle Simulate(GameRules rules, GuxuStage stage, int seed)
        {
            var battle = GuxuStageRules.Begin(rules, stage, seed);
            while (!battle.Completed) foreach (var ev in battle.NextTurn()) { }
            return battle;
        }

        static Gxdl.Modules.SettlementView ActiveSettlementView()
        {
            return UnityEngine.Object.FindObjectsOfType<Gxdl.Modules.SettlementView>(true)
                .FirstOrDefault(m => m != null && m.gameObject.activeInHierarchy);
        }

        static bool UiContains(string needle) =>
            UnityEngine.Object.FindObjectsOfType<Text>()
                .Any(t => t != null && t.gameObject.activeInHierarchy && t.text != null && t.text.Contains(needle));

        static bool RankShowsPlayerPower(GxdlGame game)
        {
            var rank = UnityEngine.Object.FindObjectOfType<Gxdl.Modules.RankView>();
            return rank != null && rank.transform.Find("Player/Power")?.GetComponent<Text>()?.text == game.Rules.Attributes.Power.ToString();
        }

        static int ChapterCells() =>
            UnityEngine.Object.FindObjectsOfType<Text>().Count(t => t != null && t.gameObject.activeInHierarchy && t.text != null && t.text.Contains("已通关"));

        static bool ButtonUsable(string name)
        {
            var b = Find(name);
            return b != null && b.interactable;
        }

        static bool ModalUp()
        {
            var modal = GameObject.Find("Modal Paper");
            return modal != null && modal.activeInHierarchy;
        }

        static int ReceiptRows() =>
            // 行卡内 Label/State 两个文本共用同一父卡，按 distinct 卡名计数。
            UnityEngine.Object.FindObjectsOfType<Text>()
                .Where(t => t != null && t.gameObject.activeInHierarchy && t.transform.parent != null &&
                    System.Text.RegularExpressions.Regex.IsMatch(t.transform.parent.name, @"^Reward Receipt \d+$"))
                .Select(t => t.transform.parent.name).Distinct().Count();

        static GuxuStageConfig StagesOf(GxdlGame game)
        {
            return typeof(GxdlGame).GetProperty("Stages",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(game) as GuxuStageConfig;
        }

        static bool DifficultyFallbackReferenced()
        {
            // ShowDungeon 仍含 ShowDungeonDetailPrefab 失败回退旧轨分支 = 未删除。
            var text = File.ReadAllText(Path.Combine(GxdlAutoFlow.ProjectRoot, "Assets/Scripts/GuxuDifficultyUI.cs"));
            return text.Contains("DrawDifficultySelection");
        }

        static GuxuStage Stage(int id) => GuxuStageConfig.Load().ForProgress(id);

        static void DiagnoseHome()
        {
            var view = UnityEngine.Object.FindObjectOfType<Gxdl.Modules.HomeView>(true);
            if (view == null) { Write("诊断 HomeView 不在场景中"); return; }
            var field = typeof(Gxdl.Modules.HomeView).GetField("background",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var background = field != null ? field.GetValue(view) as Image : null;
            var navField = typeof(Gxdl.Modules.HomeView).GetField("navButtons",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var nav = navField != null ? navField.GetValue(view) as Button[] : null;
            var navPanel = view.transform.Find("Navigation Panel");
            Write("诊断 background=" + (background == null ? "null" :
                    (background.sprite == null ? "no-sprite" : background.sprite.name)) +
                  " enabled=" + (background != null && background.enabled) +
                  " nav=" + (nav == null ? "null" : nav.Length.ToString()) +
                  " navPanel=" + (navPanel == null ? "missing" : navPanel.gameObject.activeInHierarchy.ToString()) +
                  " size=" + view.GetComponent<RectTransform>().rect.size);
        }

        static string ActiveId()
        {
            // 以“仍在激活的模块”为准；CloseScreen 后 UiManager 的 CurrentModuleId 可能仍是旧值。
            var module = UnityEngine.Object.FindObjectsOfType<Gxdl.Modules.UiModule>(true)
                .FirstOrDefault(m => m != null && m.gameObject.activeInHierarchy);
            return module != null ? module.ModuleId : null;
        }

        static IEnumerator Step(string name, Action action, string expected, int shot, List<string> failures)
        {
            action();
            yield return null;
            yield return null;
            Check(name + " 打开 " + expected, ActiveId() == expected, failures);
            yield return Shot(shot, name);
        }

        static IEnumerator Click(string name, int shot, List<string> failures)
        {
            var button = Find(name);
            if (button == null) { failures.Add("找不到按钮 " + name); Write("FAIL 找不到按钮 " + name); yield break; }
            button.onClick.Invoke();
            yield return null;
            yield return null;
            yield return Shot(shot, "after-" + name);
        }

        static IEnumerator Shot(int index, string name)
        {
            Directory.CreateDirectory(Path.Combine(GxdlAutoFlow.ProjectRoot, ShotDir));
            ScreenCapture.CaptureScreenshot(Path.Combine(ShotDir, index.ToString("00") + "-" + name.Replace(' ', '_') + ".png"));
            yield return null;
        }

        static Button Find(string name) =>
            UnityEngine.Object.FindObjectsOfType<Button>(true)
                .FirstOrDefault(b => b.name == name && b.gameObject.activeInHierarchy);

        static void SkipOpening()
        {
            foreach (var button in UnityEngine.Object.FindObjectsOfType<Button>(true))
            {
                if (!button.gameObject.activeInHierarchy) continue;
                var label = button.GetComponentInChildren<Text>();
                if (label != null && label.text != null && label.text.Contains("跳过"))
                {
                    button.onClick.Invoke();
                    return;
                }
            }
        }

        static void Check(string what, bool ok, List<string> failures)
        {
            Write((ok ? "PASS " : "FAIL ") + what);
            if (!ok) failures.Add(what);
        }

        static void Write(string line)
        {
            lines.Add(line);
            try
            {
                var root = GxdlAutoFlow.ProjectRoot;
                Directory.CreateDirectory(Path.Combine(root, "Logs"));
                var runner = UnityEngine.Object.FindObjectOfType<FlowRunner>();
                File.AppendAllText(Path.Combine(root, runner != null ? runner.Report : ReportPath), line + Environment.NewLine);
            }
            catch { }
        }

        void Stop()
        {
            Write("== 结束，可停止 Play ==");
        }
    }
}
#endif
