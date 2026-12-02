using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Gxdl;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class GuxuLocalRenameQa {
 const string Root="Reference/LocalRename20261202", Phase="GXDL.LocalRenameQA.Phase", Fixture="GXDL.LocalRenameQA.Fixture", Review="GXDL.Feedback.SocialReview";
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static GuxuLocalRenameQa(){EditorApplication.playModeStateChanged+=state=>{
  int phase=SessionState.GetInt(Phase,0);
  if(state==PlayModeStateChange.EnteredPlayMode&&(phase==1||phase==2))EditorApplication.delayCall+=Run;
  if(state==PlayModeStateChange.EnteredEditMode&&phase>0)EditorApplication.delayCall+=()=>{
   if(SessionState.GetInt(Phase,0)==2)EditorApplication.isPlaying=true;else Restore();
  };
 };}
 [MenuItem("GXDL/Accounts/Verify Local Rename")]
 public static void Begin(){
  if(EditorApplication.isPlayingOrWillChangePlaymode||SessionState.GetInt(Phase,0)!=0)throw new InvalidOperationException("Stop Play and finish existing QA first");
  if(!File.Exists(Root+"/fixture.json"))throw new InvalidOperationException("Start Reference/LocalRename20261202/fixture.py first");
  Directory.CreateDirectory(Root);File.WriteAllText(Root+"/runtime.txt","RUNNING "+DateTimeOffset.Now.ToString("O")+"\n");
  GuxuFeedbackSocialReview.Begin();
  SessionState.SetString(Fixture,SessionState.GetString(Review,""));
  // Keep the fixture across one Play restart; this QA restores it after phase two or failure.
  SessionState.EraseString(Review);SessionState.SetBool("GXDL.Accounts.PhoneTest",false);SessionState.SetInt(Phase,1);
 }
 [MenuItem("GXDL/Accounts/End Local Rename QA")]
 public static void End(){SessionState.SetInt(Phase,3);if(EditorApplication.isPlaying)EditorApplication.isPlaying=false;else Restore();}
 static void Restore(){
  string fixture=SessionState.GetString(Fixture,"");if(string.IsNullOrEmpty(fixture)){SessionState.EraseInt(Phase);return;}
  SessionState.SetString(Review,fixture);GuxuFeedbackSocialReview.End();
  File.Copy(Path.Combine(fixture,"restored.txt"),Root+"/restored.txt",true);
  SessionState.EraseString(Fixture);SessionState.EraseInt(Phase);
 }
 static void Check(bool value,string label){if(!value)throw new Exception(label);File.AppendAllText(Root+"/runtime.txt","PASS "+label+"\n");}
 static async Task Until(Func<bool> ready){double deadline=EditorApplication.timeSinceStartup+45;while(!ready()){if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException();await Task.Delay(50);}}
 static void Invoke(GxdlGame game,string method,params object[] args)=>typeof(GxdlGame).GetMethod(method,Flags).Invoke(game,args);
 static Button Button(string name)=>UnityEngine.Object.FindObjectsOfType<Button>().Single(b=>b.name==name&&b.gameObject.activeInHierarchy);
 static InputField Input()=>UnityEngine.Object.FindObjectsOfType<InputField>().Single(i=>i.name=="Social Input"&&i.gameObject.activeInHierarchy);
 static string Status()=>UnityEngine.Object.FindObjectsOfType<Text>().Single(t=>t.name=="Rename Status"&&t.gameObject.activeInHierarchy).text;
 static string HomeName()=>UnityEngine.Object.FindObjectsOfType<Gxdl.Modules.HomeView>().Single(h=>h.gameObject.activeInHierarchy).IdentityText.text;
 static int Requests()=>File.ReadAllLines(Root+"/requests.jsonl").Length;
 static string Name(string profile)=>profile=="new"?"本地新手":profile=="mid"?"本地中级":"本地高级";
 static async Task Login(GxdlGame game,GuxuAccountSession account,string profile){
  if(account.CanPlay||account.CanCertify){game.CloseModal();account.Logout();await Until(()=>game.EntryStage==GuxuEntryStage.Login);}
  account.LoginPassword("gxdl_"+profile,profile=="new"?"GxdlNew123!":profile=="mid"?"GxdlMid123!":"GxdlHigh123!");
  await Until(()=>game.EntryStage==GuxuEntryStage.Opening);game.SkipStory();await Until(()=>game.CanPlay);
 }
 static void Rename(string value){Button("Home Rename").onClick.Invoke();Input().text=value;Button("保存昵称").onClick.Invoke();}
 static async void Run(){
  bool restart=false;
  try{
   GuxuPhoneApi.EditorTestBaseUrl=(string)JObject.Parse(File.ReadAllText(Root+"/fixture.json"))["url"];
   await Until(()=>GxdlGame.Instance&&GxdlGame.Instance.GetComponent<GuxuAccountSession>());
   var game=GxdlGame.Instance;var account=game.GetComponent<GuxuAccountSession>();
   if(SessionState.GetInt(Phase,0)==2){
    Check(game.EntryStage==GuxuEntryStage.Login,"fresh Play session starts at login after complete domain restart");
    foreach(string profile in new[]{"new","mid","high"}){await Login(game,account,profile);Check(game.Rules.Save.nickname==Name(profile)&&HomeName()==Name(profile),profile+" local nickname persists across complete Play restart");}
    File.AppendAllText(Root+"/runtime.txt","RESULT PASS "+DateTimeOffset.Now.ToString("O")+"\n");return;
   }
   Check(Requests()==0,"isolated endpoint starts with no network traffic");
   foreach(string profile in new[]{"new","mid","high"}){
    await Login(game,account,profile);int requests=Requests();string previous=game.Rules.Save.nickname;
    Button("Home Rename").onClick.Invoke();Check(Input().characterLimit==12&&Status().Contains("本机存档"),profile+" real rename panel shows local storage and input limit");
    Input().text="取消修改";game.CloseModal();Check(game.Rules.Save.nickname==previous,profile+" cancel keeps original nickname");
    Rename(Name(profile));Check(game.Rules.Save.nickname==Name(profile)&&HomeName()==Name(profile),profile+" local save immediately refreshes Home nickname");
    Check(GameRules.ReadSave().nickname==Name(profile),profile+" nickname written to current account file");
    Button("Home Rename").onClick.Invoke();Check(Input().text==Name(profile),profile+" reopening rename reads current name");game.CloseModal();
    game.ShowRank();Check(UnityEngine.Object.FindObjectsOfType<Text>().Any(t=>t.gameObject.activeInHierarchy&&t.text.Contains(Name(profile))),profile+" rank page uses local nickname");game.Home();
    Check(HomeName()==Name(profile),profile+" returning Home retains local nickname");
    Check(Requests()==requests&&string.IsNullOrEmpty(account.SocialToken),profile+" rename works without social session or network request");
   }
   string original=game.Rules.Save.nickname;
   foreach(string invalid in new[]{"","   ","a","abcdefghijklM","名 字","名\n字","<b>","昵称!","昵称😀"}){
    string before=File.ReadAllText(GameRules.SavePath);Check(!game.Rules.Rename(invalid,out string error)&&!string.IsNullOrEmpty(error),"invalid nickname rejected: "+invalid.Replace("\n","\\n"));
    Check(game.Rules.Save.nickname==original&&File.ReadAllText(GameRules.SavePath)==before,"invalid nickname changes neither memory nor disk");
   }
   Rename("");Check(Status()=="请输入新名称"&&game.Rules.Save.nickname==original,"empty name has visible feedback and leaves modal open");
   Input().text="非法!";Button("保存昵称").onClick.Invoke();Check(Status().Contains("2至12")&&Input().text=="非法!","invalid characters show editable retry feedback");game.CloseModal();
   foreach(string valid in new[]{"甲乙","Ab1234567890"," ＡＢ１２ "}){Rename(valid);Check(game.Rules.Save.nickname==valid.Normalize(System.Text.NormalizationForm.FormKC).Trim(),"valid 2/12 boundary or NFKC trimmed nickname persists");}
   string old=game.Rules.Save.nickname;byte[] bytes=File.ReadAllBytes(GameRules.SavePath);
   using(var locked=new FileStream(GameRules.SavePath,FileMode.Open,FileAccess.Read,FileShare.Read)){
    Rename("失败测试");Check(Status().Contains("本地保存失败")&&Input().text=="失败测试","write failure keeps rename open with retry feedback");
    Check(game.Rules.Save.nickname==old&&HomeName()==old&&File.ReadAllBytes(GameRules.SavePath).SequenceEqual(bytes),"write failure rolls back memory and preserves disk and Home");
   }
   Input().text=Name("high");Button("保存昵称").onClick.Invoke();Check(game.Rules.Save.nickname==Name("high")&&HomeName()==Name("high"),"save retry succeeds after disk lock is released");
   typeof(GxdlGame).GetField("socialBusy",Flags).SetValue(game,true);
   try{Button("Home Rename").onClick.Invoke();await Task.Delay(100);Check(Input().interactable&&Button("保存昵称").interactable,"unrelated social busy state does not block local rename");game.CloseModal();}
   finally{typeof(GxdlGame).GetField("socialBusy",Flags).SetValue(game,false);}
   Check(Requests()==0,"all local rename success/validation/retry actions made zero network requests");
   Invoke(game,"ShowSocial");await Until(()=>UnityEngine.Object.FindObjectsOfType<Text>().Any(t=>t.gameObject.activeInHierarchy&&t.text.Contains("联网昵称：服务器旧名")));
   Check(Requests()>=2,"explicit social opening still uses network authentication and snapshot");
   Check(game.Rules.Save.nickname==Name("high")&&GameRules.ReadSave().nickname==Name("high"),"server snapshot cannot overwrite local nickname");
   Check(UnityEngine.Object.FindObjectsOfType<Text>().Any(t=>t.gameObject.activeInHierarchy&&t.text==Name("high")),"social page displays local name and distinguishes online identity");
   game.CloseModal();int connectedRequests=Requests();Rename(Name("high"));Check(Requests()==connectedRequests,"local rename makes no network request even when social is connected");
   Button("Home Rename").onClick.Invoke();await Task.Delay(800);ScreenCapture.CaptureScreenshot(Path.GetFullPath(Root+"/local-rename.png"));await Task.Delay(200);game.CloseModal();
   foreach(string profile in new[]{"new","mid","high"}){await Login(game,account,profile);Check(game.Rules.Save.nickname==Name(profile)&&GameRules.ReadSave().nickname==Name(profile),profile+" relogin retains own nickname without cross-account overwrite");}
   File.AppendAllText(Root+"/runtime.txt","RESTARTING PLAY for persisted-name checks\n");restart=true;
  }catch(Exception error){File.AppendAllText(Root+"/runtime.txt","RESULT FAIL "+error+"\n");Debug.LogException(error);}
  finally{SessionState.SetInt(Phase,restart?2:3);EditorApplication.isPlaying=false;}
 }
}
