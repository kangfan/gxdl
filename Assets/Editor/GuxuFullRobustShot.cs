using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Gxdl;
using Gxdl.Modules;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 全量自测 S3：中断恢复/双比例/收尾（TC-G1/G2/G3/E1/H1）。
/// G1 modal 叠层顺序、G2 战斗中退出、G3 Toast 期导航、E1 八页双比例关键词断言、
/// H1 分账号 MD5（跑前/跑后，fd22b 只读列席）。文件级字节还原 + 存档零漂移。
/// 回执 Logs/qa/full-s3-robust.txt，截图 Logs/qa/full-shots/。
/// </summary>
[InitializeOnLoad]
public static class GuxuFullRobustShot
{
    const string RunKey = "GXDL.Exp.FullRobust";
    const string Key = "GXDL.Accounts.PhoneTest";
    const string Receipt = "Logs/qa/full-s3-robust.txt";
    const string ShotDir = "Logs/qa/full-shots";
    const string Username = "gxdl_high", Password = "GxdlHigh123!";
    const string HighScopeFile = "gxdl-account-e7a96b7d6cf23db75cecfb716757742f7c14318572db623ca0af97f6f811cd14";
    const string AltScopeFile = "gxdl-account-fd22b182bf4094d5b6a9c54c9700cc073594b49ca127a4e2c43b518b600d3f91";
    static bool running;

    static string Root => Directory.GetParent(Application.dataPath)?.FullName ?? ".";
    static string CurPath => Path.Combine(Application.persistentDataPath, HighScopeFile + ".json");
    static string BakPath => Path.Combine(Application.persistentDataPath, HighScopeFile + ".json.bak");
    static string AltPath => Path.Combine(Application.persistentDataPath, AltScopeFile + ".json");
    static string TempCur => Path.Combine(Path.GetTempPath(), "gxdl-full-s3-cur.json");
    static string TempBak => Path.Combine(Path.GetTempPath(), "gxdl-full-s3-bak.json");

    static GuxuFullRobustShot()
    {
        EditorApplication.update += Monitor;
        EditorApplication.playModeStateChanged += Restore;
    }

    [MenuItem("GXDL/QA/Full S3 Robust Shot")]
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
        File.Copy(CurPath, TempCur, true);
        if (File.Exists(BakPath)) File.Copy(BakPath, TempBak, true);
        File.WriteAllText(Path.Combine(Root, Receipt), "RUNNING " + DateTimeOffset.Now.ToString("O") + "\n");
        GuxuFullOpsShot.Md5Line("== S3/H1 跑前（high 主账号 + fd22b 对照只读）==");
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
            new GameObject("Full S3 Robust").AddComponent<OpsRunner>()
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
        File.Copy(TempCur, CurPath, true);
        if (File.Exists(TempBak)) File.Copy(TempBak, BakPath, true);
        SessionState.SetBool(RunKey, false);
        running = false;
        GuxuFullOpsShot.Md5Line("== S3/H1 跑后（文件级字节还原完成；fd22b 本会话未写入）==");
        File.AppendAllText(Path.Combine(Root, Receipt),
            "RESTORED editor account scope " + DateTimeOffset.Now.ToString("O") + "\n");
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

        try { PlayModeWindow.SetCustomRenderingResolution(720u, 1280u, "Assets/TempFullS3.renderTexture"); } catch { }
        yield return new WaitForSecondsRealtime(0.8f);

        var rules = game.Rules;
        int shot = 0;

        // ── TC-G1 弹窗叠层：奖励明细叠在奖励记录上，逐层关闭回正确宿主。
        {
            W("STEP TC-G1 modal 叠层顺序");
            game.ShowDungeon(0);
            yield return Wait(0.8f);
            var history = Find("History");
            if (history == null) W("FAIL G1 找不到收益记录入口");
            else
            {
                history.onClick.Invoke();
                yield return Wait(0.8f);
                Check("G1 奖励记录层在屏", ModalUp(), "");
                yield return Shot(shot++, "TC-G1-history");
                var row = Find("Reward Receipt 0");
                if (row == null) W("INFO G1 无回据行卡（跳过明细层）");
                else
                {
                    row.onClick.Invoke();
                    yield return Wait(0.8f);
                    Check("G1 奖励明细层叠在记录上", ModalUp(), "");
                    yield return Shot(shot++, "TC-G1-receipt");
                    var close = Find("Close Modal");
                    if (close != null) { close.onClick.Invoke(); yield return Wait(0.6f); }
                    // 明细关闭后回到记录层（ShowRewardReceipt back=ShowRewardHistory）。
                    Check("G1 关明细回记录", ModalUp() && Find("Reward Receipt 0") != null, "");
                    yield return Shot(shot++, "TC-G1-back-to-history");
                    close = Find("Close Modal");
                    if (close != null) { close.onClick.Invoke(); yield return Wait(0.6f); }
                    Check("G1 关记录回详情", !ModalUp(), "");
                }
            }
            var back = Find("Back");
            if (back != null) { back.onClick.Invoke(); yield return Wait(0.4f); }
            back = Find("Back");
            if (back != null) { back.onClick.Invoke(); yield return Wait(0.4f); }
            game.Home();
            yield return Wait(0.4f);
        }

        // ── TC-G2 战斗中退出：回章节、无结算残留、资源与次数零变化。
        {
            W("STEP TC-G2 战斗中退出");
            var stages = StagesOf(game);
            int peaches0 = rules.Save.peaches, coins0 = rules.Save.coins, ore0 = rules.Save.forgeOre, stage0 = rules.Save.stage;
            int[] claims0 = (int[])rules.Save.dungeonClaims.Clone();
            int receipts0 = rules.Save.rewardReceipts?.Count ?? 0;
            game.ShowChapter(0);
            yield return Wait(0.8f);
            game.ShowBattlePrep(stages.stages[0]);
            yield return Wait(0.8f);
            var challenge = Find("Ruins Challenge");
            if (challenge == null) W("FAIL G2 找不到开战按钮");
            else
            {
                challenge.onClick.Invoke();
                yield return Wait(2.5f);
                var exit = Find("退出挑战");
                Check("G2 战斗 HUD 在屏（退出按钮可用）", exit != null && exit.gameObject.activeInHierarchy, "");
                yield return Shot(shot++, "TC-G2-in-battle");
                if (exit == null) W("FAIL G2 找不到退出挑战");
                else
                {
                    exit.onClick.Invoke();
                    yield return Wait(1f);
                    Check("G2 退出后回章节", ActiveId() == "ChapterMapView", "module=" + ActiveId());
                    Check("G2 无结算残留", ActiveSettlement() == null, "");
                    Check("G2 资源与次数零变化", rules.Save.peaches == peaches0 && rules.Save.coins == coins0 &&
                        rules.Save.forgeOre == ore0 && rules.Save.stage == stage0 &&
                        rules.Save.dungeonClaims.SequenceEqual(claims0) &&
                        (rules.Save.rewardReceipts?.Count ?? 0) == receipts0, "");
                    yield return Shot(shot++, "TC-G2-exited");
                }
            }
            game.Home();
            yield return Wait(0.4f);
        }

        // ── TC-G3 Toast 期导航：购买后立即返回，busy 拦截、资源已扣不回滚。
        {
            W("STEP TC-G3 Toast 期导航");
            game.ShowShop();
            yield return Wait(0.8f);
            int coins0 = rules.Save.coins, peaches0 = rules.Save.peaches;
            var buy = GameObject.Find("Good 0/Buy")?.GetComponent<Button>(); // 破封符行
            var back = Find("Back");
            if (buy == null || back == null) W("FAIL G3 找不到购买/返回按钮");
            else
            {
                buy.onClick.Invoke();
                back.onClick.Invoke(); // 紧接返回（toast 1.3s 内）
                yield return Wait(1.5f);
                Check("G3 灵尘已扣且不回滚", rules.Save.coins == coins0 - 20, "delta=" + (rules.Save.coins - coins0));
                Check("G3 破封符已入账", rules.Save.peaches == peaches0 + 1, "delta=" + (rules.Save.peaches - peaches0));
                Check("G3 页面回到主页", ActiveId() == "HomeView", "module=" + ActiveId());
                yield return Shot(shot++, "TC-G3-after-nav");
            }
            game.Home();
            yield return Wait(0.4f);
        }

        // ── TC-E1 双比例抽样 8 页，各 720×1280 与 720×1600，关键词完整断言。
        {
            W("STEP TC-E1 双比例抽样 8 页（关键词全部由存档/规则数据驱动）");
            int left = 3 - rules.Save.dungeonClaims[0];
            int ch8Clear = Mathf.Clamp(rules.HighestClear - 140, 0, 20);
            var enemy = GuxuStageRules.Enemy(StagesOf(game).stages[0], rules.Config);
            var pages = new (string name, Action open, string[] keywords)[]
            {
                ("worldmap", () => game.ShowWorldMap(), new[] { "主线 " + rules.HighestClear + " / 200" }),
                ("chapter", () => game.ShowChapter(7), new[] { "已通关 " + ch8Clear + " / 20" }),
                ("dungeon", () => game.ShowDungeon(0), new[] { "今日剩余 " + left + " 次" }),
                ("tower", () => game.ShowTower(), new[] { rules.Save.towerFloor.ToString() }),
                ("rank", () => game.ShowRank(), new[] { "本人", rules.Attributes.Power.ToString() }),
                ("battleprep", () => game.ShowBattlePrep(StagesOf(game).stages[0]), new[] { enemy.attack.ToString() }),
                ("forge", () => game.ShowForge(0), new[] { "槽位锻造", "玄铁 " + rules.Save.forgeOre }),
                ("codex", () => game.ShowCodex(), new[] { "图鉴" }),
            };
            foreach (var pageSize in new uint[] { 1280u, 1600u })
            {
                try { PlayModeWindow.SetCustomRenderingResolution(720u, pageSize, "Assets/TempFullS3.renderTexture"); } catch { }
                yield return Wait(0.8f);
                foreach (var page in pages)
                {
                    page.open();
                    yield return Wait(1f);
                    foreach (var keyword in page.keywords)
                        Check($"E1 {page.name} @{pageSize} 关键词「{keyword}」完整", UiContains(keyword), "");
                    yield return Shot(shot++, $"TC-E1-{page.name}-{pageSize}");
                }
                // battleprep 关闭回章节后继续下一页导航；统一回主页再开下一页。
                game.Home();
                yield return Wait(0.4f);
                if (pageSize == 1280u)
                {
                    // 1280 轮从 battleprep 出来后可能停在战前页，Home 已处理；1600 轮同理。
                }
            }
            try { PlayModeWindow.SetCustomRenderingResolution(0u, 0u, null); } catch { }
            W("INFO E1 双比例完成，渲染分辨率已还原");
            game.Home();
            yield return Wait(0.4f);
        }

        // ── TC-H1 收尾 MD5（high 主账号跑后 + fd22b 对照零漂移）。
        W("INFO H1 MD5 由退出 Play 后的字节还原 + Md5Line 收尾写出");
        W("RESULT DONE（文件级还原在退出 Play 后执行）");
        yield return new WaitForSecondsRealtime(.5f);
        EditorApplication.isPlaying = false;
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

    static string ActiveId()
    {
        var module = UnityEngine.Object.FindObjectsOfType<UiModule>(true)
            .FirstOrDefault(m => m != null && m.gameObject.activeInHierarchy);
        return module != null ? module.ModuleId : null;
    }

    static bool ModalUp()
    {
        var modal = GameObject.Find("Modal Paper");
        return modal != null && modal.activeInHierarchy;
    }

    static bool UiContains(string needle) =>
        UnityEngine.Object.FindObjectsOfType<Text>()
            .Any(t => t != null && t.gameObject.activeInHierarchy && t.text != null && t.text.Contains(needle));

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
