using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Gxdl {
// UI requests are merged before playback, so a successful action replaces its click.
[DisallowMultipleComponent]
public sealed class GuxuUiAudio : MonoBehaviour {
 public enum Cue { Click, Close, Back, Home, Tab, Page, Refresh, Purchase, Dismantle }
 const string Path = "Game/Guxu/Audio/UI/";
 readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
 AudioSource source;
 string pending;
 int priority = -1;
 float lastTab = -10;
 internal string LastPlayed { get; private set; }
 internal int PlayCount { get; private set; }

 void Awake() {
  source = gameObject.AddComponent<AudioSource>();
  source.playOnAwake = false; source.loop = false; source.spatialBlend = 0; source.volume = .3f;
 }

 public static void AddButtonListener(Button button, UnityAction action, Cue? cue = null) {
  button.onClick.AddListener(() => { Click(button, cue); action?.Invoke(); });
 }

 public static void Click(Button button, Cue? cue = null) {
  if (!button || !button.IsActive() || !button.IsInteractable()) return;
  Play(cue ?? ButtonCue(button.name));
 }

 static Cue ButtonCue(string name) {
  switch (name) {
   case "Close": case "Close Modal": case "BtnClose": case "BtnClose2":
   case "Prep Close": case "Settlement Close": case "关闭": case "取消": return Cue.Close;
   case "Back": case "Header Back": case "Difficulty Back": case "Talent Back":
   case "Settlement Back": case "返回": case "返回主页": case "返回修行":
   case "返回好友": case "返回洞府": return Cue.Back;
   case "Previous": case "Next": case "上一页": case "下一页": return Cue.Page;
   case "刷新": return Cue.Refresh;
   case "Tab 战备": case "Tab 背包": case "Tab 寻墟": case "Tab 修行": case "Tab 图鉴": return Cue.Tab;
   default: return Cue.Click;
  }
 }

 public static void Play(Cue cue) {
  var game = GxdlGame.Instance;
  if (!game) return;
  var player = game.GetComponent<GuxuUiAudio>();
  if (player && player.isActiveAndEnabled) player.Request(cue);
 }

 void Request(Cue cue) {
  string key; int rank;
  switch (cue) {
   case Cue.Close: key="audio_button_cancel"; rank=20; break;
   case Cue.Back: key="audio_returnbtn_click"; rank=20; break;
   case Cue.Home: key="audio_home_show"; rank=10; break;
   case Cue.Tab: key=Time.unscaledTime-lastTab<.4f?"audio_tab_horizontal_short":"audio_tab_horizontal"; rank=20; break;
   case Cue.Page: key="audio_short_tab"; rank=20; break;
   case Cue.Refresh: key="audio_button_refresh"; rank=20; break;
   case Cue.Purchase: key="audio_button_purchase"; rank=40; break;
   case Cue.Dismantle: key="audio_button_fire"; rank=40; break;
   default: key="audio_home_click"; rank=0; break;
  }
  if(rank<priority)return;
  if(cue==Cue.Tab)lastTab=Time.unscaledTime;
  pending=key; priority=rank;
 }

 void LateUpdate() {
  if(pending==null)return;
  var key=pending; pending=null; priority=-1;
  if(!clips.TryGetValue(key,out var clip)) {
   clip=Resources.Load<AudioClip>(Path+key); clips[key]=clip;
   if(!clip)Debug.LogWarning("[Guxu UI Audio] Missing clip: "+key);
  }
  if(!clip)return;
  source.PlayOneShot(clip,key=="audio_home_show"?.67f:1f);
  LastPlayed=key; PlayCount++;
 }
 void OnDisable(){pending=null;priority=-1;if(source)source.Stop();}
 void OnDestroy(){if(source)Destroy(source);}
}
}
