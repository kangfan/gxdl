using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Gxdl;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class GuxuExperiencePasswordQa {
 const string Active="GXDL.ExperiencePasswordQA", Root="Reference/DeviceLocalLogin20261203";
 static GuxuExperiencePasswordQa(){EditorApplication.playModeStateChanged+=state=>{
  if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Active,false))EditorApplication.delayCall+=Run;
  if(state==PlayModeStateChange.EnteredEditMode&&SessionState.GetBool(Active,false)){
   SessionState.SetBool(Active,false);EditorApplication.delayCall+=()=>{
    GuxuFeedbackSocialReview.End();
    string endpoint=SessionState.GetString(Active+".endpoint","");GuxuPhoneApi.EditorTestBaseUrl=endpoint.Length==0?null:endpoint;
    string fixture=File.ReadAllText("Reference/SubmissionFeedback20261117/social-review-session.txt").Trim();
    File.Copy(Path.Combine(fixture,"restored.txt"),Path.Combine(Root,"restored.txt"),true);
   };
  }
 };}
 [MenuItem("GXDL/Accounts/Verify Three Experience Passwords")]
 public static void Begin(){
  if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first");
  if(!File.Exists(Root+"/fixture.json"))throw new InvalidOperationException("Start Reference/DeviceLocalLogin20261203/fixture.py first");
  SessionState.SetString(Active+".endpoint",GuxuPhoneApi.EditorTestBaseUrl??"");
  Directory.CreateDirectory(Root);File.WriteAllText(Path.Combine(Root,"runtime.txt"),"RUNNING "+DateTimeOffset.Now.ToString("O")+"\n");
  GuxuFeedbackSocialReview.Begin();
  SessionState.SetBool("GXDL.Accounts.PhoneTest",false);SessionState.SetBool(Active,true);
 }
 static void Check(bool value,string message){if(!value)throw new Exception(message);File.AppendAllText(Path.Combine(Root,"runtime.txt"),"PASS "+message+"\n");}
 static async Task Until(Func<bool> ready){double end=EditorApplication.timeSinceStartup+40;while(!ready()){if(EditorApplication.timeSinceStartup>end)throw new TimeoutException();await Task.Delay(50);}}
 static Button Button(string name)=>UnityEngine.Object.FindObjectsOfType<Button>().Single(b=>b.name==name&&b.gameObject.activeInHierarchy);
 static InputField Input(string name)=>UnityEngine.Object.FindObjectsOfType<InputField>().Single(b=>b.name==name&&b.gameObject.activeInHierarchy);
 static void Feedback(string expected,string username,string password){
  var status=UnityEngine.Object.FindObjectsOfType<Text>().Single(t=>t.name=="Account Login Status"&&t.gameObject.activeInHierarchy);
  Check(status.text==expected&&status.enabled&&status.canvasRenderer.GetAlpha()>0,"visible login feedback: "+expected);
  Check(GxdlGame.Instance.EntryStage==GuxuEntryStage.Login,"failed validation stays at login");
  Check(Input("Account Username").text==username&&Input("Account Password").text==password,"failed validation preserves entered username and password for editing");
  Check(Input("Account Password").contentType==InputField.ContentType.Password&&(password.Length==0||Input("Account Password").textComponent.text!=password),"password remains masked");
 }
 static void Login(string username,string password){
  var tab=Button("Account Password Tab");if(tab.interactable)tab.onClick.Invoke();
  Input("Account Username").text=username;Input("Account Password").text=password;Button("Account Password Login").onClick.Invoke();
 }
 static async void Run(){
  try{
   await Until(()=>GxdlGame.Instance&&GxdlGame.Instance.GetComponent<GuxuAccountSession>());
   var game=GxdlGame.Instance;var account=game.GetComponent<GuxuAccountSession>();
   GuxuPhoneApi.EditorTestBaseUrl=(string)Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Root+"/fixture.json"))["url"];
   account.Config.phoneApiBaseUrl=GuxuPhoneApi.EditorTestBaseUrl;
   Check(GuxuAccountConfig.LocalPasswordValidation,"explicit local password mode enabled");
   Check(GuxuAccountConfig.Load().ValidateForBuild()==null,"ordinary Android local-mode build configuration passes without server or SDK credentials");
   Check(GuxuAccountConfig.Load().Validate()!=null,"TapTap/SMS SDK validation still rejects missing real credentials");
   Check(new GuxuAccountConfig{ageRating=0}.ValidateForBuild()!=null&&new GuxuAccountConfig{ageRating=8,androidPackageName=""}.ValidateForBuild()!=null,"local build still rejects invalid age rating and missing package");
   Check(!GuxuPhoneTestLogin.Enabled&&game.EntryStage==GuxuEntryStage.Login,"ordinary Play starts at login without PhoneTest switch");
   foreach(var legacy in new[]{new[]{"gxdl_new","GxdlNew123!"},new[]{"gxdl_mid","GxdlMid123!"},new[]{"gxdl_high","GxdlHigh123!"}}){
    Login(legacy[0],legacy[1]);Check(!account.CanPlay&&account.Message=="该账号不存在","legacy account no longer exists: "+legacy[0]);
    Login(legacy[0],"123456");Check(!account.CanPlay,"legacy username is not an alias: "+legacy[0]);
   }
   account.SetConsent(false);
   Login("","retry-password");Feedback("请输入账号","","retry-password");
   await Task.Delay(100);Check(Input("Account Username").isFocused,"empty username focuses username field");
   Login("gxdl001","");Feedback("请输入密码","gxdl001","");
   Login("非法账号","retry-password");Feedback("账号需为3至64位字母、数字或 ._@+-","非法账号","retry-password");
   account.LoginPassword("gxdl001",new string('x',129));Check(account.Message=="密码过长","oversize password is validated before authentication");
   foreach(string profile in new[]{"new","mid","high"}){
    Login((profile=="new"?"gxdl001":profile=="mid"?"gxdl002":"gxdl003"),"wrong");Check(!account.CanPlay&&account.SaveScope==""&&account.Message=="密码错误，请重新输入",profile+" wrong password gets precise local password feedback");
    Feedback("密码错误，请重新输入",(profile=="new"?"gxdl001":profile=="mid"?"gxdl002":"gxdl003"),"wrong");
    Login((profile=="new"?"gxdl001":profile=="mid"?"gxdl002":"gxdl003"),profile=="new"?"GxdlNew123!":profile=="mid"?"GxdlMid123!":"GxdlHigh123!");Check(!account.CanPlay,profile+" new username rejects previous password");
    Login((profile=="new"?"gxdl001":profile=="mid"?"gxdl002":"gxdl003"),"wrong");
   }
   await Task.Delay(100);Check(Input("Account Password").isFocused,"wrong password focuses password for immediate retry");
   ScreenCapture.CaptureScreenshot(Path.GetFullPath(Path.Combine(Root,"wrong-password.png")));await Task.Delay(200);
   Button("Account Consent").onClick.Invoke();Check(Input("Account Password").text=="wrong"&&Input("Account Username").text=="gxdl003","consent toggle preserves entered credentials");
   Button("Account Sms Tab").onClick.Invoke();Button("Account Password Tab").onClick.Invoke();Check(Input("Account Password").text=="","switching login method clears password");
   account.SetConsent(false);
   foreach(string username in new[]{"regular_account","gxdl_unknown","GXDL_HIGH"}){
    Login(username,"123456");Check(!account.CanPlay&&account.SaveScope==""&&account.Message=="该账号不存在","unknown account rejected locally: "+username);
    Feedback(account.Message,username,"123456");
   }
   account.SetConsent(false);
   var flags=BindingFlags.Instance|BindingFlags.NonPublic;
   account.LoginExperience("unknown","123456");Check(!account.CanPlay&&account.Message=="该账号不存在","direct experience login reports unknown account consistently");
   account.LoginExperience("gxdl001","wrong");Check(!account.CanPlay&&account.Message=="密码错误，请重新输入","direct experience login reports wrong password consistently");
   var paths=new System.Collections.Generic.HashSet<string>();
   foreach(string profile in new[]{"new","mid","high"}){
    string password="123456";
    Login(" "+(profile=="new"?"gxdl001":profile=="mid"?"gxdl002":"gxdl003")+" ",password);
    Check(account.CanPlay&&account.SaveScope==GuxuExperienceAccounts.Scope(profile),profile+" actual password button grants isolated experience account");
    Check(account.Message=="体验账号登录成功",profile+" successful retry clears stale validation error");
    foreach(string field in new[]{"sdkReady","hasComplianceSession","initCallbackRegistered"})Check(!(bool)typeof(GuxuAccountSession).GetField(field,flags).GetValue(account),profile+" no SDK/compliance: "+field);
    Check(string.IsNullOrEmpty(account.SocialToken)&&string.IsNullOrEmpty(account.ServerUserId),profile+" local login does not exchange a server or social session");
    account.LoginPassword("gxdl003","123456");Check(account.SaveScope==GuxuExperienceAccounts.Scope(profile),profile+" duplicate submit after success cannot replace current identity");
    await Until(()=>game.EntryStage==GuxuEntryStage.Opening);game.SkipStory();await Until(()=>game.CanPlay);
    Check(GameRules.AccountScope==account.SaveScope&&paths.Add(GameRules.SavePath),profile+" Loading/opening/Home uses distinct save file");
    Check(account.SaveScope==GuxuAccountConfig.Hash("device-test:experience:v1:"+profile),profile+" account scope unchanged by username replacement");
    string fixture=File.ReadAllText("Reference/SubmissionFeedback20261117/social-review-session.txt").Trim();
    string prior=Path.Combine(fixture,account.SaveScope,Path.GetFileName(GameRules.SavePath));
    if(File.Exists(prior)){
     var original=Newtonsoft.Json.JsonConvert.DeserializeObject<SaveData>(File.ReadAllText(prior));
     Check(game.Rules.Save.nickname==original.nickname&&game.Rules.Save.stage==original.stage&&game.Rules.Save.level==original.level,profile+" new username loads prior nickname and progress without migration");
    }
    string marker="本地"+profile;Check(game.Rules.Rename(marker,out _),profile+" existing local nickname save works with local login");
    account.Logout();await Until(()=>game.EntryStage==GuxuEntryStage.Login);
    Check(Input("Account Password").text=="",profile+" logout does not retain password");
    Login((profile=="new"?"gxdl001":profile=="mid"?"gxdl002":"gxdl003"),password);await Until(()=>game.EntryStage==GuxuEntryStage.Opening);game.SkipStory();await Until(()=>game.CanPlay);
    Check(game.Rules.Save.nickname==marker,profile+" relogin keeps saved progress instead of regranting seed");
    Check(UnityEngine.Object.FindObjectsOfType<Gxdl.Modules.HomeView>().Single(h=>h.gameObject.activeInHierarchy).IdentityText.text==marker,profile+" local nickname appears after relogin");
    account.Logout();await Until(()=>game.EntryStage==GuxuEntryStage.Login);
   }
   SessionState.SetBool("GXDL.Accounts.PhoneTest",true);Login("gxdl002","123456");
   Check(account.CanPlay&&account.SaveScope==GuxuExperienceAccounts.Scope("mid"),"PhoneTest mode password UI still uses experience login");
   account.Logout();SessionState.SetBool("GXDL.Accounts.PhoneTest",false);
   await Task.Delay(200);Check(File.ReadAllLines(Root+"/requests.jsonl").Length==0,"all password validation and login attempts produce zero authentication or social HTTP requests");
   File.AppendAllText(Path.Combine(Root,"runtime.txt"),"RESULT PASS "+DateTimeOffset.Now.ToString("O")+"\n");
  }catch(Exception error){File.AppendAllText(Path.Combine(Root,"runtime.txt"),"RESULT FAIL "+error+"\n");Debug.LogException(error);}
  finally{EditorApplication.isPlaying=false;}
 }
}
