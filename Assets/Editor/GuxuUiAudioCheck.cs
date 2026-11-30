using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Gxdl;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
public static class GuxuUiAudioCheck {
 const string Root="Reference/UIAudio20261130";
 const string Active="GXDL.QA.UiAudio";
 const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
 static readonly List<string> results=new List<string>();
 static GuxuUiAudioCheck(){EditorApplication.playModeStateChanged+=state=>{
  if(!SessionState.GetBool(Active,false))return;
  if(state==PlayModeStateChange.EnteredPlayMode)EditorApplication.delayCall+=()=>GxdlGame.Instance.StartCoroutine(Guard());
  if(state==PlayModeStateChange.EnteredEditMode)Restore();
 };}
 [MenuItem("GXDL/QA/UI Audio")]
 public static void Run(){
  if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Run from Edit mode.");
  Directory.CreateDirectory(Root);
  var prefKeys=new[]{"Guxu.FinalArt.OpeningSeen.v1","Guxu.FinalArt.FirstUnsealSeen.v1"};
  File.WriteAllText(Root+"/before.json",JsonConvert.SerializeObject(new {
   prefs=prefKeys.Select(k=>new {key=k,exists=PlayerPrefs.HasKey(k),value=PlayerPrefs.GetInt(k)}),
   files=Directory.GetFiles(Application.persistentDataPath,"gxdl*").ToDictionary(p=>p,p=>Convert.ToBase64String(File.ReadAllBytes(p))),
   offline=SessionState.GetBool("GXDL.Accounts.OfflinePreview",false),scope=GameRules.AccountScope
  },Formatting.Indented));
  var assets=new List<object>();
  foreach(var path in Directory.GetFiles("Assets/Resources/Game/Guxu/Audio/UI").Where(p=>p.EndsWith(".ogg")||p.EndsWith(".mp3"))){
   var importer=(AudioImporter)AssetImporter.GetAtPath(path);
   var settings=importer.defaultSampleSettings;settings.loadType=AudioClipLoadType.DecompressOnLoad;
   settings.preloadAudioData=true;importer.defaultSampleSettings=settings;importer.SaveAndReimport();
   var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
   if(!clip||clip.length<=0)throw new Exception("Invalid clip "+path);
   assets.Add(new{path,length=clip.length,channels=clip.channels,frequency=clip.frequency});
  }
  File.WriteAllText(Root+"/audio-assets.json",JsonConvert.SerializeObject(assets,Formatting.Indented));
  SessionState.SetBool(Active,true);
  PlayerPrefs.SetInt(prefKeys[0],1);PlayerPrefs.Save();
  GuxuAccountChecks.PreviewGameplay();
 }
 static void Restore(){
  var before=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Root+"/before.json"));
  foreach(var p in before["prefs"]){string key=(string)p["key"];if((bool)p["exists"])PlayerPrefs.SetInt(key,(int)p["value"]);else PlayerPrefs.DeleteKey(key);}
  PlayerPrefs.Save();
  SessionState.SetBool("GXDL.Accounts.OfflinePreview",(bool)before["offline"]);
  GameRules.SelectAccount((string)before["scope"]);
  bool unchanged=true;
  foreach(var p in ((Newtonsoft.Json.Linq.JObject)before["files"]).Properties())unchanged &= File.Exists(p.Name)&&Convert.ToBase64String(File.ReadAllBytes(p.Name))==(string)p.Value;
  File.WriteAllText(Root+"/restored.txt",DateTimeOffset.Now+"\nOriginal saves unchanged="+unchanged+"; original two story preferences and account/preview state restored; Edit mode.");
  SessionState.SetBool(Active,false);
 }
 static void Check(bool ok,string label){results.Add((ok?"PASS ":"FAIL ")+label);File.WriteAllLines(Root+"/technical.txt",results);if(!ok)throw new Exception(label);}
 static IEnumerator Guard(){
  results.Clear();results.Add(DateTimeOffset.Now.ToString("O"));bool started=false;
  try{
   float deadline=Time.realtimeSinceStartup+20;
   while(!GxdlGame.Instance.CanPlay&&Time.realtimeSinceStartup<deadline)yield return null;
   Check(GxdlGame.Instance.CanPlay,"offline preview ready after health notice");
   typeof(GuxuUI23Review).GetMethod("BeginAt",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{Root+"/fixture","growth"});started=true;
   var routine=Checks();
   while(true){bool more;object current;try{more=routine.MoveNext();current=routine.Current;}catch(Exception e){results.Add("FAIL "+e);break;}if(!more){results.Add("ALL PASSED");break;}yield return current;}
  }finally{
   if(started)GuxuUI23Review.End();
   File.WriteAllLines(Root+"/technical.txt",results);
   EditorApplication.isPlaying=false;
  }
 }
 static int Count(GuxuUiAudio a)=>(int)typeof(GuxuUiAudio).GetProperty("PlayCount",Private).GetValue(a);
 static string Last(GuxuUiAudio a)=>(string)typeof(GuxuUiAudio).GetProperty("LastPlayed",Private).GetValue(a);
 static void Click(Button b,bool submit=false){
  if(submit)ExecuteEvents.Execute(b.gameObject,new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);
  else {
   var pointer=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
   var canvas=b.GetComponentInParent<Canvas>();
   if(canvas&&b.IsInteractable()){
    Canvas.ForceUpdateCanvases();var rect=(RectTransform)b.transform;
    pointer.position=RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,rect.TransformPoint(rect.rect.center));
    var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
    Check(hits.Count>0&&ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)==b.gameObject,"pointer raycast "+b.name);
   }
   ExecuteEvents.Execute(b.gameObject,pointer,ExecuteEvents.pointerDownHandler);
   ExecuteEvents.Execute(b.gameObject,pointer,ExecuteEvents.pointerUpHandler);
   ExecuteEvents.Execute(b.gameObject,pointer,ExecuteEvents.pointerClickHandler);
  }
 }
 static Button Button(string name)=>UnityEngine.Object.FindObjectsOfType<Button>().First(b=>b.name==name&&b.gameObject.activeInHierarchy);
 static IEnumerator Checks(){
  var g=GxdlGame.Instance;var audio=g.GetComponent<GuxuUiAudio>();
  yield return null;yield return new WaitForEndOfFrame();
  var source=(AudioSource)typeof(GuxuUiAudio).GetField("source",Private).GetValue(audio);
  Check(source&&!source.loop&&!source.playOnAwake&&source.spatialBlend==0&&!source.ignoreListenerVolume,"dedicated 2D non-looping source follows listener volume");
  foreach(var clip in Resources.LoadAll<AudioClip>("Game/Guxu/Audio/UI")){
   var samples=new float[clip.samples*clip.channels];Check(clip.GetData(samples,0)&&samples.Any(v=>Math.Abs(v)>.0001f),"decoded non-silent "+clip.name);
  }
  int before=Count(audio);g.Home();yield return new WaitForEndOfFrame();Check(Count(audio)==before,"Home refresh silent");
  var nav=Button("Tab 修行");Click(nav);yield return new WaitForEndOfFrame();Check(Count(audio)==before+1&&Last(audio)=="audio_tab_horizontal","real Home tab pointer plays once");
  before=Count(audio);Click(Button("Back"),true);yield return new WaitForEndOfFrame();Check(Count(audio)==before+1&&Last(audio)=="audio_returnbtn_click","Submit back overrides Home opening sound");
  g.ShowShop();yield return new WaitForEndOfFrame();
  var buy=Button("Buy");before=Count(audio);int money=g.Rules.Save.coins;Click(buy);yield return new WaitForEndOfFrame();
  Check(g.Rules.Save.coins<money&&Count(audio)==before+1&&Last(audio)=="audio_button_purchase","purchase success overrides click; one play");
  g.Rules.Save.coins=0;g.ShowShop();yield return new WaitForEndOfFrame();buy=Button("Buy");before=Count(audio);Click(buy);Click(buy,true);yield return new WaitForEndOfFrame();
  Check(!buy.interactable&&Count(audio)==before&&g.Rules.Save.coins==0,"disabled purchase pointer and submit silent; no debit");
  g.Rules.Save.coins=50000;g.ShowShop();yield return new WaitForEndOfFrame();buy=Button("Buy");
  var group=buy.gameObject.AddComponent<CanvasGroup>();group.interactable=false;before=Count(audio);Click(buy);Click(buy,true);yield return new WaitForEndOfFrame();
  Check(Count(audio)==before&&g.Rules.Save.coins==50000,"CanvasGroup prevents sound and action");UnityEngine.Object.Destroy(group);
  g.Home();g.Home();yield return new WaitForEndOfFrame();before=Count(audio);Click(Button("Tab 修行"));yield return new WaitForEndOfFrame();Check(Count(audio)==before+1,"reopen/rebind does not duplicate sound");
  var test=new GameObject("Audio QA Button",typeof(RectTransform),typeof(Button));var b=test.GetComponent<Button>();
  int actions=0;GuxuUiAudio.AddButtonListener(b,()=>actions++,GuxuUiAudio.Cue.Close);before=Count(audio);Click(b);yield return new WaitForEndOfFrame();Check(actions==1&&Count(audio)==before+1&&Last(audio)=="audio_button_cancel","close cue one play");
  b.onClick.RemoveAllListeners();GuxuUiAudio.AddButtonListener(b,()=>actions++,GuxuUiAudio.Cue.Tab);Click(b);yield return new WaitForEndOfFrame();Click(b);yield return new WaitForEndOfFrame();Check(Last(audio)=="audio_tab_horizontal_short","rapid tabs use short variation");
  before=Count(audio);GuxuUiAudio.Play(GuxuUiAudio.Cue.Click);GuxuUiAudio.Play(GuxuUiAudio.Cue.Home);yield return new WaitForEndOfFrame();Check(Count(audio)==before+1&&Last(audio)=="audio_home_show","opening and click coalesce");
  GuxuUiAudio.Play(GuxuUiAudio.Cue.Refresh);yield return new WaitForEndOfFrame();Check(Last(audio)=="audio_button_refresh","refresh cue");
  GuxuUiAudio.Play(GuxuUiAudio.Cue.Page);yield return new WaitForEndOfFrame();Check(Last(audio)=="audio_short_tab","pagination cue");
  GuxuUiAudio.Play(GuxuUiAudio.Cue.Dismantle);yield return new WaitForEndOfFrame();Check(Last(audio)=="audio_button_fire","dismantle cue");
  before=Count(audio);GuxuUiAudio.Play(GuxuUiAudio.Cue.Click);audio.enabled=false;yield return new WaitForEndOfFrame();Check(!source.isPlaying&&Count(audio)==before,"disable stops and clears pending playback");audio.enabled=true;
  UnityEngine.Object.Destroy(test);
 }
}
