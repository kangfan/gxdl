using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Gxdl;
using Gxdl.Modules;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gxdl.EditorTools
{
    // Only the Editor fixture writes its random account file; production callbacks remain unchanged.
    [InitializeOnLoad]
    public static class LoadoutReskinCheck
    {
        const string Evidence = "Reference/LoadoutRedesign20261129-r01/";
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static GxdlGame game;
        static GameRules originalRules;
        static string fixturePath;
        static int previousSizeIndex = -1;
        static bool checking;

        static LoadoutReskinCheck()
        {
            EditorApplication.playModeStateChanged += state => { if (state == PlayModeStateChange.ExitingPlayMode) Close(); };
            AssemblyReloadEvents.beforeAssemblyReload += Close;
        }

        [MenuItem("Gxdl/QA/Open Loadout Reskin Preview")]
        public static void Open()
        {
            Require(EditorApplication.isPlaying && GxdlGame.Instance != null && GxdlGame.Instance.CanPlay, "Enter gameplay through the existing Editor login first");
            Require(game == null, "Preview is already open");
            game = GxdlGame.Instance;
            originalRules = game.Rules;
            var scope = GameRules.AccountScope;
            GameRules isolated;
            try
            {
                GameRules.SelectAccount(Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"));
                var save = JsonConvert.DeserializeObject<SaveData>(JsonConvert.SerializeObject(originalRules.Save));
                isolated = new GameRules(originalRules.Config, save, 123);
                fixturePath = GameRules.SavePath;
            }
            finally { GameRules.SelectAccount(scope); }
            typeof(GxdlGame).GetProperty("Rules").GetSetMethod(true).Invoke(game, new object[] { isolated });
            var window = EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));
            previousSizeIndex = (int)window.GetType().GetProperty("selectedSizeIndex").GetValue(window);
            game.ShowLoadout();
            Log("OPEN isolated copy of current player; original storage path untouched");
        }

        public static LoadoutView Page => UnityEngine.Object.FindObjectsOfType<LoadoutView>().Single(v => v.gameObject.activeInHierarchy);
        public static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, Private).GetValue(owner);

        public static void Click(Button button)
        {
            Require(button != null && button.gameObject.activeInHierarchy, "Button is not visible");
            Canvas.ForceUpdateCanvases();
            var canvas = button.GetComponentInParent<Canvas>();
            var rect = button.GetComponent<RectTransform>();
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var point = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
            var pointer = new PointerEventData(EventSystem.current) { position = point, button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Require(hits.Count > 0, "No raycast hit: " + button.name);
            var hit = hits[0].gameObject;
            Require(hit.transform == button.transform || hit.transform.IsChildOf(button.transform), "Button blocked by " + hit.name);
            ExecuteEvents.ExecuteHierarchy(hit, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(hit, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.ExecuteHierarchy(hit, pointer, ExecuteEvents.pointerClickHandler);
        }

        [MenuItem("Gxdl/QA/Check Loadout Reskin Preview")]
        public static void Check()
        {
            Require(game != null && !checking, "Open preview first or wait for running check");
            checking = true;
            game.StartCoroutine(Guard(Steps()));
        }

        static IEnumerator Guard(IEnumerator steps)
        {
            while (true)
            {
                bool next = false;
                Exception error = null;
                try { next = steps.MoveNext(); } catch (Exception exception) { error = exception; }
                if (error != null) { Log("FAIL " + error); Debug.LogException(error); checking = false; yield break; }
                if (!next) { checking = false; yield break; }
                yield return steps.Current;
            }
        }

        static IEnumerator Steps()
        {
            for (int skill = 0; skill < GameRules.SkillNames.Length; skill++)
            {
                var before = JsonConvert.SerializeObject(game.Rules.Save);
                Click(Field<Button[]>(Page, "skillButtons")[skill]);
                yield return new WaitForSecondsRealtime(.2f);
                Require(JsonConvert.SerializeObject(game.Rules.Save) == before, "Browsing changed player state");
                Verify(skill);
                var equip = Field<Button>(Page, "equipButton");
                Require(equip.interactable == (game.Rules.Save.activeSkill != skill), "Equip availability disagrees with save");
                Click(equip);
                yield return new WaitForSecondsRealtime(.2f);
                Require(game.Rules.Save.activeSkill == skill, "Equip did not update save");
                Verify(skill);
                Require(!Field<Button>(Page, "equipButton").interactable, "Equipped skill remains actionable");
                if (File.Exists(fixturePath)) Require(JsonConvert.DeserializeObject<SaveData>(File.ReadAllText(fixturePath)).activeSkill == skill, "Equip was not stored");
            }
            bool auto = game.Rules.Save.autoSkill;
            for (int i = 0; i < 2; i++)
            {
                Click(Field<Button>(Page, "autoButton"));
                yield return new WaitForSecondsRealtime(.2f);
                Require(game.Rules.Save.autoSkill == (i == 0 ? !auto : auto), "Automatic mode did not toggle once");
                Require(Field<Text>(Page, "autoLabel").text.Contains(game.Rules.Save.autoSkill ? "开" : "关"), "Automatic label is stale");
                VerifyLabels();
                Require(JsonConvert.DeserializeObject<SaveData>(File.ReadAllText(fixturePath)).autoSkill == game.Rules.Save.autoSkill, "Mode was not stored");
            }
            Click(Page.Return);
            yield return new WaitForSecondsRealtime(.2f);
            Require(UnityEngine.Object.FindObjectsOfType<GrowthHubView>().Any(v => v.gameObject.activeInHierarchy), "Return did not open cultivation");
            game.ShowLoadout();
            yield return new WaitForSecondsRealtime(.2f);
            Verify(game.Rules.Save.activeSkill);
            Click(Page.Challenge);
            yield return new WaitForSecondsRealtime(.2f);
            Require(UnityEngine.Object.FindObjectsOfType<WorldMapView>().Any(v => v.gameObject.activeInHierarchy), "Challenge did not open world map");
            game.ShowBattlePrep(GuxuStageConfig.Load().ForProgress(1));
            yield return new WaitForSecondsRealtime(.2f);
            var prep = UnityEngine.Object.FindObjectsOfType<BattlePrepView>().Single(v => v.gameObject.activeInHierarchy);
            Require(Field<Text>(prep, "skillDetailText").text == GameRules.SkillDetails[game.Rules.Save.activeSkill], "Battle preparation skill differs from equipped skill");
            Require(Field<Text>(prep, "skillModeText").text.Contains(game.Rules.Save.autoSkill ? "自动" : "手动"), "Battle preparation mode differs");
            Click(prep.Close);
            yield return new WaitForSecondsRealtime(.2f);
            game.ShowLoadout();
            yield return new WaitForSecondsRealtime(.2f);
            Verify(game.Rules.Save.activeSkill);
            Log("PASS " + Screen.width + "x" + Screen.height + ": four skills, browse without mutation, equip/disabled/Store, mode toggle/Store, cultivation return/reentry, world map and battle-prep state agreement, text bounds and hit areas");
        }

        public static void Verify(int selected)
        {
            var page = Page;
            Require(Field<Text>(page, "selectedName").text == GameRules.SkillNames[selected], "Wrong selected name");
            Require(Field<Text>(page, "selectedDetail").text == GameRules.SkillDetails[selected], "Wrong rule description");
            var icons = Field<Image[]>(page, "skillIcons");
            Require(Field<Image>(page, "selectedIcon").sprite == icons[selected].sprite, "Wrong detail icon");
            for (int i = 0; i < GameRules.SkillNames.Length; i++)
            {
                Require(Field<Text[]>(page, "skillNames")[i].text == GameRules.SkillNames[i] && icons[i].sprite != null, "Wrong skill binding");
                Require(Field<Image[]>(page, "skillRings")[i].gameObject.activeSelf == (i == selected), "Wrong selection marker");
                Require(Field<Image[]>(page, "skillEquippedFlags")[i].gameObject.activeSelf == (i == game.Rules.Save.activeSkill), "Wrong equipped marker");
            }
            foreach (var text in page.GetComponentsInChildren<Text>())
                if (!string.IsNullOrEmpty(text.text)) Require(text.preferredHeight <= text.rectTransform.rect.height + 2f, "Clipped text: " + text.name);
            foreach (var button in page.GetComponentsInChildren<Button>())
                Require(button.GetComponent<RectTransform>().rect.height >= 88f, "Small hit area: " + button.name);
            VerifyLabels();
        }

        public static void VerifyLabels()
        {
            var page = Page;
            foreach (var button in new[] { page.Return, page.Challenge, Field<Button>(page, "equipButton"), Field<Button>(page, "autoButton") }.Concat(Field<Button[]>(page, "skillButtons")))
            {
                var text = (button.transform.Find("Label") ?? button.transform.Find("Name")).GetComponent<Text>();
                var rect = text.rectTransform;
                var parent = button.GetComponent<RectTransform>();
                Require(rect.anchorMin == Vector2.zero && rect.anchorMax == Vector2.one && rect.offsetMin == Vector2.zero && rect.offsetMax == Vector2.zero, "Button label does not fill its button: " + button.name);
                Require((rect.rect.size - parent.rect.size).sqrMagnitude < .01f && text.alignment == TextAnchor.MiddleCenter, "Button label is not centered at equal size: " + button.name);
            }
        }

        [MenuItem("Gxdl/QA/Close Loadout Reskin Preview")]
        public static void Close()
        {
            if (game != null) typeof(GxdlGame).GetProperty("Rules").GetSetMethod(true).Invoke(game, new object[] { originalRules });
            if (previousSizeIndex >= 0)
            {
                var window = EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));
                window.GetType().GetProperty("selectedSizeIndex").SetValue(window, previousSizeIndex);
            }
            if (!string.IsNullOrEmpty(fixturePath)) foreach (var suffix in new[] { "", ".tmp", ".bak" }) if (File.Exists(fixturePath + suffix)) File.Delete(fixturePath + suffix);
            game = null; originalRules = null; fixturePath = null; previousSizeIndex = -1; checking = false;
        }

        static void Log(string message) { Directory.CreateDirectory(Evidence); File.AppendAllText(Evidence + "technical-check.txt", DateTime.UtcNow.ToString("O") + " " + message + Environment.NewLine); Debug.Log("[LoadoutReskin] " + message); }
        static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException("[LoadoutReskin] " + message); }
    }
}
