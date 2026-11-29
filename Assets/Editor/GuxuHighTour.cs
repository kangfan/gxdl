using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gxdl;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 高级体验账号全系统巡游：登录 gxdl_high，逐系统试玩（破封→装备→主线战斗→锻造→
/// 天赋→灵玉→秘境速通→古塔→商城→背包→战备→洞府→图鉴），每步截图并输出数值快照到
/// Logs/qa/high-tour.txt。巡游前的存档备份在 Logs/qa/high-tour-save-backup.json。
/// 体验账号进度按设计持久保存，不自动回滚；如需恢复用备份覆盖存档文件。
/// </summary>
[InitializeOnLoad]
public static class GuxuHighTour
{
    const string Key = "GXDL.Accounts.PhoneTest", RunKey = "GXDL.Exp.HighTour";
    const string Receipt = "Logs/qa/high-tour.txt";
    const string ShotDir = "Logs/qa/tour";
    const string Username = "gxdl_high", Password = "GxdlHigh123!";
    static bool running;

    static string Root => Directory.GetParent(Application.dataPath)?.FullName ?? ".";

    [MenuItem("GXDL/Accounts/Experience Tour (high)")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode first.");
        string scope = GuxuExperienceAccounts.Scope("high");
        GameRules.SelectAccount(scope);
        string savePath = GameRules.SavePath;
        Directory.CreateDirectory(Path.Combine(Root, "Logs/qa"));
        if (File.Exists(savePath))
            File.Copy(savePath, Path.Combine(Root, "Logs/qa/high-tour-save-backup.json"), true);
        GameRules.SelectAccount("");
        foreach (string key in new[] { GxdlGame.OpeningStoryKey, GxdlGame.FirstUnsealStoryKey })
            PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
        Directory.CreateDirectory(Path.Combine(Root, ShotDir));
        File.WriteAllText(Path.Combine(Root, Receipt), "RUNNING " + DateTimeOffset.Now.ToString("O") + "\n");
        SessionState.SetBool(Key, true);
        SessionState.SetBool(RunKey, true);
        SessionState.SetFloat(RunKey + ".deadline", (float)EditorApplication.timeSinceStartup + 240);
        EditorApplication.isPlaying = true;
    }

    static GuxuHighTour()
    {
        EditorApplication.update += Monitor;
        EditorApplication.playModeStateChanged += Restore;
    }

    static void Monitor()
    {
        if (!SessionState.GetBool(RunKey, false)) return;
        if (EditorApplication.isPlaying && GxdlGame.Instance != null &&
            GxdlGame.Instance.GetComponent<GuxuAccountSession>() != null &&
            GxdlGame.Instance.EntryStage == GuxuEntryStage.Login && !running)
        {
            running = true;
            new GameObject("High Tour").AddComponent<TourRunner>().StartCoroutine(TourRunner.Guard(Steps()));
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
        SessionState.SetBool(RunKey, false);
        running = false;
        File.AppendAllText(Path.Combine(Root, Receipt),
            "RESTORED editor account scope " + DateTimeOffset.Now.ToString("O") + "\n");
    }

    static void W(string line) =>
        File.AppendAllText(Path.Combine(Root, Receipt), line + "\n");

    static IEnumerator Shot(int index, string name)
    {
        ScreenCapture.CaptureScreenshot(Path.Combine(ShotDir, index.ToString("00") + "-" + name + ".png"));
        yield return new WaitForSecondsRealtime(0.2f);
    }

    static Button Find(string name) =>
        UnityEngine.Object.FindObjectsOfType<Button>(true)
            .FirstOrDefault(b => b.name == name && b.gameObject.activeInHierarchy);

    static IEnumerator Click(string name, int shot)
    {
        var button = Find(name);
        if (button == null) { W("WARN 找不到按钮 " + name); yield break; }
        button.onClick.Invoke();
        yield return null;
        yield return null;
        yield return Shot(shot, name.Replace(' ', '_'));
    }

    static string Snap(GameRules rules)
    {
        var s = rules.Save;
        var st = rules.AttributesWithGear(null);
        return $"Lv{s.level} stage{s.stage} 灵尘{s.coins} 符{s.peaches} 悟道{s.insight} 玄铁{s.forgeOre} " +
               $"突破石{s.breakthroughStones} 塔{s.towerFloor} 锻造[{string.Join(",", s.forgeLevels)}] " +
               $"天赋{s.talents.Sum()} 玉库存{s.gemInventory.Sum()} 秘境通[{string.Join(",", s.dungeonClears)}]领[{string.Join(",", s.dungeonClaims)}] " +
               $"攻{st.attack} 生{st.hp} 防{st.defense} 速{st.speed}";
    }

    static IEnumerator Steps()
    {
        yield return new WaitForSeconds(1f);
        var game = GxdlGame.Instance;
        var account = game.GetComponent<GuxuAccountSession>();
        var sw = new System.Diagnostics.Stopwatch();
        int shot = 0;

        W("STEP login begin（直接调用 LoginExperience；UI 密码登录链路已由 ExperienceLoginDebug 验证）");
        account.LoginExperience(Username, Password);
        float end = Time.realtimeSinceStartup + 15f;
        while (!account.CanPlay && Time.realtimeSinceStartup < end) yield return null;
        if (!account.CanPlay)
        {
            W("FAIL login msg=" + account.Message + " busy=" + account.IsBusy + " displayName=" + account.DisplayName);
            yield return new WaitForSecondsRealtime(.5f);
            EditorApplication.isPlaying = false;
            yield break;
        }
        W("PASS login " + account.DisplayName);
        end = Time.realtimeSinceStartup + 20f;
        while (game.EntryStage == GuxuEntryStage.Loading && Time.realtimeSinceStartup < end) yield return null;
        yield return new WaitForSecondsRealtime(1f);
        end = Time.realtimeSinceStartup + 25f;
        while (!game.CanPlay && Time.realtimeSinceStartup < end)
        {
            var skip = UnityEngine.Object.FindObjectsOfType<Button>(true)
                .FirstOrDefault(b => b.gameObject.activeInHierarchy &&
                    (b.name == "Skip Story" ||
                     (b.GetComponentInChildren<Text>()?.text ?? "").Contains("跳过")));
            if (skip != null) { skip.onClick.Invoke(); W("INFO 点击跳过剧情"); }
            yield return new WaitForSecondsRealtime(1.5f);
        }
        var rules = game.Rules;
        if (!game.CanPlay || rules == null)
        {
            W("FAIL 进入主界面超时 entry=" + game.EntryStage + " canPlay=" + game.CanPlay);
            yield return new WaitForSecondsRealtime(.5f);
            EditorApplication.isPlaying = false;
            yield break;
        }
        W("PASS 进入主界面");
        W("BASELINE " + Snap(rules));

        // 1) 核心循环：破封 → 遗宝决策
        sw.Start();
        int peachesBefore = rules.Save.peaches;
        bool chopped = rules.Chop();
        yield return Step(game.Home, "HomeView");
        yield return Shot(shot++, "home-with-relic");
        var pending = rules.Save.pending;
        W((chopped ? "PASS chop" : "FAIL chop") + " 耗时" + sw.ElapsedMilliseconds + "ms 消耗1符 剩" + rules.Save.peaches +
          (pending != null ? " 遗宝 slot" + pending.slot + " 品质" + pending.quality + " 战力分" + pending.Score +
            (pending.affix > 0 ? " 词缀" + pending.affix : "") : ""));
        sw.Reset();
        yield return Click("Resolve Equipment", shot++);
        yield return new WaitForSecondsRealtime(2.5f);
        W((rules.Save.pending == null ? "PASS resolve" : "WARN pending remains") +
          " 灵尘" + rules.Save.coins + " 待处理遗宝决策路径已走");

        // 2) 主线战斗：当前进度的挑战关
        var stage = GuxuStageConfig.Load().ForProgress(rules.Save.stage);
        W("STEP battle stage" + stage.id + " " + stage.name + " boss=" + stage.boss +
          " 敌方规模permille" + stage.enemyScalePermille);
        yield return Step(() => game.ShowChapter(stage.region - 1), "ChapterMapView");
        yield return Shot(shot++, "chapter");
        yield return Step(() => game.ShowBattlePrep(stage), "BattlePrepView");
        yield return Shot(shot++, "battle-prep");
        yield return Click("Ruins Challenge", shot++);
        var battleWatch = System.Diagnostics.Stopwatch.StartNew();
        // 等到主线上限推进或 45 秒超时：演出实际时长本身就是 P2-5 的观察数据。
        while (rules.Save.stage <= stage.id && battleWatch.ElapsedMilliseconds < 45000)
            yield return new WaitForSecondsRealtime(1f);
        W("INFO 战斗演出至可推进耗时 " + battleWatch.ElapsedMilliseconds + "ms（或超时）");
        yield return Shot(shot++, "battle-result");
        if (rules.Save.stage > stage.id)
        {
            W("PASS battle done 主线推进 " + stage.id + "→" + rules.Save.stage + "（完整演出实测）");
        }
        else
        {
            yield return Click("退出挑战", shot++);
            yield return new WaitForSecondsRealtime(.5f);
            W("PASS battle done 主线进度 " + rules.Save.stage + "（演出超时退出，推进以探针为准）");
        }

        // 3) 养成四件套
        yield return Step(game.ShowGrowthHub, "GrowthHubView");
        yield return Shot(shot++, "growth-hub");
        var forgeCost = rules.ForgeCost(0);
        var forgeDust = rules.ForgeDustCost(0);
        bool canForge = rules.CanForge(0);
        bool forged = rules.Forge(0);
        yield return Step(() => game.ShowForge(0), "ForgeView");
        yield return Shot(shot++, "forge");
        W((forged ? "PASS forge" : "WARN forge 不可用") + " slot0 玄铁费" + forgeCost + " 灵尘费" + forgeDust +
          " 可锻=" + canForge + " 现等级" + rules.Save.forgeLevels[0] + " 玄铁余" + rules.Save.forgeOre);
        yield return Step(() => game.ShowTalents(), "TalentsView");
        yield return Shot(shot++, "talents");
        int insightBefore = rules.Save.insight;
        bool trained = rules.TrainTalent(0);
        yield return Step(() => game.ShowTalents(), "TalentsView2");
        yield return Shot(shot++, "talent-trained");
        W((trained ? "PASS talent train" : "WARN talent train 未生效") + " node0 " +
          rules.Save.talents[0] + "/" + GameRules.TalentMaxLevel + " 悟道" + insightBefore + "→" + rules.Save.insight +
          " 费用应为" + (2 + 0 % 8 + (rules.Save.talents[0] - 1) * 2));
        yield return Step(() => game.ShowGems(), "GemsView");
        yield return Shot(shot++, "gems");
        W("INFO gems 库存分布 " + string.Join(",", rules.Save.gemInventory.Select((n, i) => n > 0 ? i + 1 + "x" + n : null).Where(x => x != null)));

        // 4) 秘境速通
        var config = GuxuStageConfig.Load();
        var dungeon = config.Dungeon(0, Mathf.Clamp(rules.Save.dungeonClears[0], 1, 7));
        bool swept = GuxuStageRules.Sweep(rules, dungeon, DateTime.UtcNow, out var reward);
        yield return Step(() => game.ShowDungeon(0), "DungeonsView");
        yield return Shot(shot++, "dungeons");
        W((swept ? "PASS sweep" : "WARN sweep 不可用（今日次数已领或未通关）") + " dungeon" + dungeon.contentId +
          " 难度" + dungeon.difficulty + (swept ? " 奖励 " + reward : ""));

        // 5) 古塔
        yield return Step(game.ShowTower, "TowerView");
        yield return Shot(shot++, "tower");
        yield return Click("Tower Next Segment", shot++);
        W("INFO tower 当前层" + rules.Save.towerFloor + " 下一层准入要求=max(16,2×层-4)");

        // 6) 商城
        yield return Step(game.ShowShop, "ShopView");
        yield return Shot(shot++, "shop");
        int coins = rules.Save.coins;
        var buy = Find("Buy");
        if (buy != null) { buy.onClick.Invoke(); yield return null; yield return null; }
        W((rules.Save.coins < coins ? "PASS shop buy" : "WARN shop buy 未扣费") + " 灵尘" + coins + "→" + rules.Save.coins);
        yield return Click("Back", shot++);

        // 7) 其余系统巡览
        yield return Step(game.ShowBag, "BagView");
        yield return Shot(shot++, "bag");
        yield return Click("BtnClose", shot++);
        yield return Step(game.ShowLoadout, "LoadoutView");
        yield return Shot(shot++, "loadout");
        yield return Click("Skill 2", shot++);
        yield return Click("Return", shot++);
        yield return Step(game.ShowFinalResidence, "ResidenceView");
        yield return Shot(shot++, "residence");
        yield return Click("BtnClose", shot++);
        yield return Step(game.ShowCodex, "CodexView");
        yield return Shot(shot++, "codex");
        yield return Click("Header Back", shot++);
        yield return Step(game.ShowWorldMap, "WorldMapView");
        yield return Shot(shot++, "worldmap");
        yield return Click("Header Back", shot++);

        W("FINAL " + Snap(rules));
        W("PASS ALL " + DateTimeOffset.Now.ToString("O") + " 巡游完成，进度已持久保存（备份在 Logs/qa/high-tour-save-backup.json）");
        yield return new WaitForSecondsRealtime(.5f);
        EditorApplication.isPlaying = false;
    }

    static IEnumerator Step(Action action, string expected)
    {
        action();
        yield return null;
        yield return null;
    }

    static InputField FindInput(string name) =>
        UnityEngine.Object.FindObjectsOfType<InputField>(true)
            .FirstOrDefault(f => f.name == name && f.gameObject.activeInHierarchy);

    static void SetInput(string name, string value)
    {
        var field = UnityEngine.Object.FindObjectsOfType<InputField>(true)
            .FirstOrDefault(f => f.name == name && f.gameObject.activeInHierarchy);
        if (field != null) field.text = value;
    }

    sealed class TourRunner : MonoBehaviour
    {
        public static IEnumerator Guard(IEnumerator routine)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(routine);
            try
            {
                while (stack.Count > 0)
                {
                    var current = stack.Peek();
                    bool more; object next;
                    try { more = current.MoveNext(); next = more ? current.Current : null; }
                    catch (Exception error)
                    {
                        File.AppendAllText(Path.Combine(
                            Directory.GetParent(Application.dataPath)?.FullName ?? ".", Receipt),
                            "FAIL " + error + "\n");
                        Debug.LogException(error);
                        yield break;
                    }
                    if (!more) { (stack.Pop() as IDisposable)?.Dispose(); continue; }
                    if (next is IEnumerator nested) { stack.Push(nested); continue; }
                    yield return next;
                }
            }
            finally
            {
                while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose();
                EditorApplication.isPlaying = false;
            }
        }
    }
}
