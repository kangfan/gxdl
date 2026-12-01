using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Gxdl;
using Gxdl.Modules;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
public static class BattlePrepRedesignCheck {
 const string Root="Reference/BattlePrepRedesign20261130-r02";
 const string Active="GXDL.QA.BattlePrepR02";
 const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
 static readonly List<string> lines=new List<string>();
 static string output;
 static BattlePrepRedesignCheck(){EditorApplication.playModeStateChanged+=s=>{
  if(!SessionState.GetBool(Active,false))return;
  if(s==PlayModeStateChange.EnteredPlayMode)EditorApplication.delayCall+=()=>GxdlGame.Instance.StartCoroutine(SessionState.GetBool(Active+".Review",false)?ReviewStart():Guard());
  if(s==PlayModeStateChange.EnteredEditMode)Restore();
 };}
 [MenuItem("GXDL/QA/Battle Prep R02")]
 public static void Run(){Start(false);}
 [MenuItem("GXDL/QA/Battle Prep R02 Review Begin")]
 public static void BeginReview(){Start(true);}
 [MenuItem("GXDL/QA/Battle Prep R02 Review End")]
 public static void EndReview(){GuxuUI23Review.End();EditorApplication.isPlaying=false;}
 static void Start(bool review){
  if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Start from Edit");
  output=Root+(review?"/experience-":"/technical-")+DateTime.Now.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(output);SessionState.SetString(Active+".Output",output);SessionState.SetBool(Active+".Review",review);
  var keys=new[]{GxdlGame.OpeningStoryKey,GxdlGame.FirstUnsealStoryKey};
  File.WriteAllText(output+"/editor-before.json",JsonConvert.SerializeObject(new{scope=GameRules.AccountScope,offline=SessionState.GetBool("GXDL.Accounts.OfflinePreview",false),prefs=keys.Select(k=>new{key=k,exists=PlayerPrefs.HasKey(k),value=PlayerPrefs.GetInt(k)}),files=Directory.GetFiles(Application.persistentDataPath,"gxdl*").ToDictionary(p=>p,p=>Convert.ToBase64String(File.ReadAllBytes(p)))},Formatting.Indented));
  PlayerPrefs.SetInt(GxdlGame.OpeningStoryKey,1);PlayerPrefs.Save();SessionState.SetBool(Active,true);GuxuAccountChecks.PreviewGameplay();
 }
 static IEnumerator ReviewStart(){
  float end=Time.realtimeSinceStartup+25;while(!GxdlGame.Instance.CanPlay&&Time.realtimeSinceStartup<end)yield return null;
  output=SessionState.GetString(Active+".Output","");
  if(!GxdlGame.Instance.CanPlay){File.WriteAllText(output+"/review-error.txt","Preview not ready");EditorApplication.isPlaying=false;yield break;}
  typeof(GuxuUI23Review).GetMethod("BeginAt",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{output+"/fixture","growth"});
  File.WriteAllText(Root+"/latest-experience.txt",Path.GetFullPath(output));
 }
 static void Restore(){
  RemoveTestSizes();
  output=SessionState.GetString(Active+".Output","");var b=JObject.Parse(File.ReadAllText(output+"/editor-before.json"));
  foreach(var p in b["prefs"]){string k=(string)p["key"];if((bool)p["exists"])PlayerPrefs.SetInt(k,(int)p["value"]);else PlayerPrefs.DeleteKey(k);}PlayerPrefs.Save();
  SessionState.SetBool("GXDL.Accounts.OfflinePreview",(bool)b["offline"]);GameRules.SelectAccount((string)b["scope"]);
  var same=((JObject)b["files"]).Properties().All(p=>File.Exists(p.Name)&&Convert.ToBase64String(File.ReadAllBytes(p.Name))==(string)p.Value);
  File.WriteAllText(output+"/restored.json",JsonConvert.SerializeObject(new{at=DateTimeOffset.Now,originalSavesUnchanged=same,prefsRestored=true,scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,dirty=UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty,playing=EditorApplication.isPlaying},Formatting.Indented));SessionState.SetBool(Active,false);
 }
 static IEnumerator Guard(){
  output=SessionState.GetString(Active+".Output","");lines.Clear();lines.Add(DateTimeOffset.Now.ToString("O"));bool fixture=false;var stack=new Stack<IEnumerator>();
  try{
   float end=Time.realtimeSinceStartup+25;while(!GxdlGame.Instance.CanPlay&&Time.realtimeSinceStartup<end)yield return null;
   if(!GxdlGame.Instance.CanPlay)throw new Exception("Preview not ready");
   typeof(GuxuUI23Review).GetMethod("BeginAt",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{output+"/fixture","growth"});fixture=true;
   stack.Push(Checks());
   while(stack.Count>0){bool more;object current=null;try{more=stack.Peek().MoveNext();if(more)current=stack.Peek().Current;}catch(Exception e){lines.Add("FAIL "+e);break;}if(!more){(stack.Pop() as IDisposable)?.Dispose();continue;}if(current is IEnumerator nested)stack.Push(nested);else yield return current;}
   if(!lines.Any(l=>l.StartsWith("FAIL")))lines.Add("ALL PASSED");
  }finally{
   while(stack.Count>0)(stack.Pop() as IDisposable)?.Dispose();if(fixture)GuxuUI23Review.End();File.WriteAllLines(output+"/technical.txt",lines);File.WriteAllText(Root+"/latest-technical.txt",Path.GetFullPath(output));EditorApplication.isPlaying=false;
  }
 }
 static void Check(bool ok,string label){lines.Add((ok?"PASS ":"FAIL ")+label);File.WriteAllLines(output+"/technical.txt",lines);if(!ok)throw new Exception(label);}
 static BattlePrepView Page()=>UnityEngine.Object.FindObjectOfType<BattlePrepView>();
 static T Field<T>(BattlePrepView p,string name)=>(T)typeof(BattlePrepView).GetField(name,Private).GetValue(p);
 static IEnumerator Click(Button button,bool expectEnabled=true){
  yield return null;Canvas.ForceUpdateCanvases();Check(button&&button.IsActive(),"active button "+button?.name);
  var r=(RectTransform)button.transform;var ptr=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(button.GetComponentInParent<Canvas>().worldCamera,r.TransformPoint(r.rect.center)),button=PointerEventData.InputButton.Left};
  var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(ptr,hits);
  if(expectEnabled)Check(button.IsInteractable()&&hits.Count>0&&ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)==button.gameObject,"raycast "+button.name);
  else Check(!button.IsInteractable(),"disabled "+button.name);
  var audio=GxdlGame.Instance.GetComponent<GuxuUiAudio>();int plays=(int)typeof(GuxuUiAudio).GetProperty("PlayCount",Private).GetValue(audio);string clicked=button.name;
  ExecuteEvents.Execute(button.gameObject,ptr,ExecuteEvents.pointerDownHandler);yield return null;ExecuteEvents.Execute(button.gameObject,ptr,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(button.gameObject,ptr,ExecuteEvents.pointerClickHandler);yield return new WaitForSecondsRealtime(.12f);
  int after=(int)typeof(GuxuUiAudio).GetProperty("PlayCount",Private).GetValue(audio);string cue=(string)typeof(GuxuUiAudio).GetProperty("LastPlayed",Private).GetValue(audio);Check(expectEnabled?after>plays:after==plays,"audio " +clicked+(expectEnabled?" "+cue:" suppressed"));if(clicked=="Prep Close")Check(cue=="audio_button_cancel","close audio preserved");
 }
 static void AssertPage(GxdlGame g,GuxuStage stage,string label){
  var p=Page();var m=(BattlePrepView.Model)typeof(GxdlGame).GetMethod("BattlePrepModel",Private).Invoke(g,new object[]{stage});
  Check(p&&Field<Text>(p,"stageNameText").text==m.StageName&&Field<Text>(p,"guardianText").text==m.Guardian&&Field<Text>(p,"mechanicText").text==m.Mechanic,label+" target and mechanic");
  Check(Field<Text>(p,"attackText").text==m.EnemyAttack&&Field<Text>(p,"hpText").text==m.EnemyHp&&Field<Text>(p,"defenseText").text==m.EnemyDefense,label+" enemy stats");
  Check(Field<Text>(p,"rewardTitleText").text==m.RewardTitle&&Field<Text>(p,"rewardLimitText").text==m.RewardLimit,label+" reward title and limit");
  var slots=Field<GameObject[]>(p,"rewardSlots");var labels=Field<Text[]>(p,"rewardLabels");Check(slots.Count(x=>x.activeSelf)==m.Rewards.Length&&m.Rewards.Select((c,i)=>labels[i].text==(string.IsNullOrEmpty(c.Value)?c.Label:c.Label+" "+c.Value)).All(x=>x),label+" real reward cells");
  Check(Field<Text>(p,"powerText").text==m.Power&&Field<Text>(p,"criticalText").text==m.Critical&&Field<Text>(p,"comboText").text==m.Combo&&Field<Text>(p,"counterText").text==m.Counter,label+" power and traits");
  Check(Field<Text>(p,"skillDetailText").text==m.SkillDetail&&Field<Text>(p,"skillModeText").text==(m.AutoSkill?"自动释放":"手动释放")&&p.Challenge.interactable==m.CanChallenge&&Field<Text>(p,"challengeLabel").text==m.ChallengeLabel,label+" skill mode and availability");
  var checks=Field<GameObject[]>(p,"skillChecks");Check(checks.Count(x=>x.activeSelf)==1&&checks[m.SelectedSkill].activeSelf,label+" single selection");
 }
 public static void RemoveTestSizes(){
  var asm=typeof(Editor).Assembly;var type=asm.GetType("UnityEditor.GameViewSizes");var sizes=typeof(ScriptableSingleton<>).MakeGenericType(type).GetProperty("instance").GetValue(null);
  var current=type.GetProperty("currentGroupType",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(sizes);var group=type.GetMethod("GetGroup").Invoke(sizes,new[]{current});var gt=group.GetType();
  int built=(int)gt.GetMethod("GetBuiltinCount").Invoke(group,null),total=(int)gt.GetMethod("GetTotalCount").Invoke(group,null);
  for(int i=total-1;i>=built;i--){var size=gt.GetMethod("GetGameViewSize").Invoke(group,new object[]{i});var label=(string)size.GetType().GetProperty("baseText").GetValue(size);if(label.StartsWith("BattlePrep R02 "))gt.GetMethod("RemoveCustomSize").Invoke(group,new object[]{i});}
 }
 public static void SetSize(int width,int height){
  var asm=typeof(Editor).Assembly;var type=asm.GetType("UnityEditor.GameViewSizes");var sizes=typeof(ScriptableSingleton<>).MakeGenericType(type).GetProperty("instance").GetValue(null);
  var current=type.GetProperty("currentGroupType",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(sizes);
  var group=type.GetMethod("GetGroup").Invoke(sizes,new[]{current});
  var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),new object[]{Enum.ToObject(asm.GetType("UnityEditor.GameViewSizeType"),1),width,height,"BattlePrep R02 "+width+"x"+height});group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});
  var window=EditorWindow.GetWindow(asm.GetType("UnityEditor.GameView"));window.GetType().GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(window,(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1);window.Focus();
 }
 public static void Capture(string path){
  Canvas.ForceUpdateCanvases();var cam=Camera.main;var old=cam.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(Screen.width,Screen.height,24);
  try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var im=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);im.Apply();File.WriteAllBytes(path,im.EncodeToPNG());UnityEngine.Object.Destroy(im);}finally{cam.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);}
 }
 static IEnumerator Checks(){
  var g=GxdlGame.Instance;var r=g.Rules;var stages=GuxuStageConfig.Load();r.Save.towerFloor=1;r.Save.autoSkill=true;r.Save.dungeonClaims[0]=0;r.Save.dungeonClears[0]=0;
  foreach(var stage in new[]{stages.stages[199],stages.Dungeon(0,1),stages.tower[0]}){
   g.Home();if(stage.mode==0)g.ShowChapter(9);else if(stage.mode==1)g.ShowDungeon(0);else g.ShowTower();
   g.ShowBattlePrep(stage);yield return new WaitForSecondsRealtime(.2f);var p=Page();AssertPage(g,stage,"mode "+stage.mode+" initial");
   for(int skill=0;skill<4;skill++){yield return Click(Field<Button[]>(p,"skillButtons")[skill]);Check(r.Save.activeSkill==skill,"mode "+stage.mode+" selected "+skill);AssertPage(g,stage,"mode "+stage.mode+" skill "+skill);}
   bool auto=r.Save.autoSkill;yield return Click(p.AutoSkill);Check(r.Save.autoSkill!=auto,"toggle saved");yield return Click(Field<Button[]>(p,"skillButtons")[1]);AssertPage(g,stage,"toggle then skill");
   yield return Click(p.Close);Check(!p.gameObject.activeInHierarchy,"close prep");g.ShowBattlePrep(stage);yield return new WaitForSecondsRealtime(.15f);AssertPage(g,stage,"reopen");
  }
  var main=stages.stages[199];r.Save.firstClears[199]=false;g.ShowChapter(9);g.ShowBattlePrep(main);yield return new WaitForSecondsRealtime(.2f);AssertPage(g,main,"main first");Capture(output+"/main-first.png");
  r.Save.firstClears[19]=false;g.ShowChapter(0);g.ShowBattlePrep(stages.stages[19]);yield return null;AssertPage(g,stages.stages[19],"maximum six rewards");Check(Field<GameObject[]>(Page(),"rewardSlots").Count(x=>x.activeSelf)==6,"six reward fixture");Capture(output+"/six-rewards.png");
  r.Save.firstClears[199]=true;g.ShowBattlePrep(main);yield return null;AssertPage(g,main,"main repeat");
  r.Save.towerFloor=2;g.ShowTower();g.ShowBattlePrep(stages.tower[0]);yield return null;AssertPage(g,stages.tower[0],"tower no reward");Check(Field<GameObject[]>(Page(),"rewardSlots").All(x=>!x.activeSelf),"no fabricated tower reward");
  r.Save.dungeonClaims[0]=3;g.ShowDungeon(0);g.ShowBattlePrep(stages.Dungeon(0,1));yield return null;AssertPage(g,stages.Dungeon(0,1),"exhausted dungeon");var save=JsonConvert.SerializeObject(r.Save);yield return Click(Page().Challenge,false);Check(g.ActiveBattle==null&&JsonConvert.SerializeObject(r.Save)==save,"disabled challenge no battle or debit");Capture(output+"/dungeon-exhausted.png");
  r.Save.dungeonClaims[0]=0;g.ShowChapter(0);g.ShowBattlePrep(stages.stages[0]);yield return null;yield return Click(Page().Growth);Check(g.ExpansionScreen=="growth","growth navigation");g.ShowChapter(0);g.ShowBattlePrep(stages.stages[0]);yield return null;
  r.Save.autoSkill=false;g.ShowBattlePrep(stages.stages[0]);yield return null;yield return Click(Field<Button[]>(Page(),"skillButtons")[1]);yield return Click(Page().Challenge);Check(g.ActiveBattle!=null&&g.ActiveBattle.Skill==1&&!g.ActiveBattle.AutoSkill,"real combat retains skill and mode");
  yield return Click(UnityEngine.Object.FindObjectsOfType<Button>().Single(b=>b.name=="退出挑战"&&b.gameObject.activeInHierarchy));yield return new WaitForSecondsRealtime(.3f);Check(g.ActiveBattle==null,"battle exit");
  foreach(var size in new[]{new Vector2Int(750,1334),new Vector2Int(750,1624),new Vector2Int(2048,1536),new Vector2Int(375,667)}){
   SetSize(size.x,size.y);yield return new WaitForSecondsRealtime(.3f);g.ShowChapter(9);g.ShowBattlePrep(main);yield return new WaitForSecondsRealtime(.2f);Check(Screen.width==size.x&&Screen.height==size.y,"actual viewport "+size);
   yield return Click(Field<Button[]>(Page(),"skillButtons")[1]);AssertPage(g,main,"viewport "+size);
   var corners=new Vector3[4];foreach(var b in Page().GetComponentsInChildren<Button>()){((RectTransform)b.transform).GetWorldCorners(corners);Check(corners.All(c=>{var v=RectTransformUtility.WorldToScreenPoint(Camera.main,c);return v.x>=-1&&v.y>=-1&&v.x<=Screen.width+1&&v.y<=Screen.height+1;}),"button visible "+size+" "+b.name);}
   Capture(output+"/runtime-"+size.x+"x"+size.y+".png");
  }
 }
}

