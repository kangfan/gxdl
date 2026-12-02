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
 const string Active="GXDL.ExperiencePasswordQA", Root="Reference/ExperienceLogin20261202/validation-feedback";
 static GuxuExperiencePasswordQa(){EditorApplication.playModeStateChanged+=state=>{
  if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Active,false))EditorApplication.delayCall+=Run;
  if(state==PlayModeStateChange.EnteredEditMode&&SessionState.GetBool(Active,false)){
   SessionState.SetBool(Active,false);EditorApplication.delayCall+=()=>{
    GuxuFeedbackSocialReview.End();
    string fixture=File.ReadAllText("Reference/SubmissionFeedback20261117/social-review-session.txt").Trim();
    File.Copy(Path.Combine(fixture,"restored.txt"),Path.Combine(Root,"restored.txt"),true);
   };
  }
 };}
 [MenuItem("GXDL/Accounts/Verify Three Experience Passwords")]
 public static void Begin(){
  if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first");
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
   Check(!GuxuPhoneTestLogin.Enabled&&game.EntryStage==GuxuEntryStage.Login,"ordinary Play starts at login without PhoneTest switch");
   account.SetConsent(false);
   Login("","retry-password");Feedback("请输入账号","","retry-password");
   await Task.Delay(100);Check(Input("Account Username").isFocused,"empty username focuses username field");
   Login("gxdl_new","");Feedback("请输入密码","gxdl_new","");
   Login("非法账号","retry-password");Feedback("账号需为3至64位字母、数字或 ._@+-","非法账号","retry-password");
   account.LoginPassword("gxdl_new",new string('x',129));Check(account.Message=="密码过长","oversize password is validated before authentication");
   foreach(string profile in new[]{"new","mid","high"}){
    Login("gxdl_"+profile,"wrong");Check(!account.CanPlay&&account.SaveScope==""&&account.Message=="账号或密码不正确，请重新输入",profile+" wrong password rejected with generic credential message");
    Feedback("账号或密码不正确，请重新输入","gxdl_"+profile,"wrong");
   }
   await Task.Delay(100);Check(Input("Account Password").isFocused,"wrong password focuses password for immediate retry");
   ScreenCapture.CaptureScreenshot(Path.GetFullPath(Path.Combine(Root,"wrong-password.png")));await Task.Delay(200);
   Button("Account Consent").onClick.Invoke();Check(Input("Account Password").text=="wrong"&&Input("Account Username").text=="gxdl_high","consent toggle preserves entered credentials");
   Button("Account Sms Tab").onClick.Invoke();Button("Account Password Tab").onClick.Invoke();Check(Input("Account Password").text=="","switching login method clears password");
   account.SetConsent(false);
   Login("regular_account","ordinary_password");Check(!account.CanPlay&&account.Message.Contains("同意"),"ordinary password account still requires consent");
   Action observeBusy=()=>{if(account.IsBusy){
    Check(!Button("Account Password Login").interactable&&!Input("Account Password").interactable,"pending request disables submit and inputs");
    account.LoginPassword("gxdl_high","GxdlHigh123!");Check(account.IsBusy&&!account.CanPlay&&account.SaveScope=="","duplicate submission cannot switch identity during request");
   }};
   account.Changed+=observeBusy;
   account.SetConsent(true);Login("regular_account","ordinary_password");await Until(()=>!account.IsBusy);
   account.Changed-=observeBusy;
   Check(!account.CanPlay&&account.SaveScope==""&&account.Message!="账号或密码不正确，请重新输入","SDK unavailability is not mislabeled as bad credentials");
   Feedback(account.Message,"regular_account","ordinary_password");
   account.SetConsent(false);
   var flags=BindingFlags.Instance|BindingFlags.NonPublic;
   var paths=new System.Collections.Generic.HashSet<string>();
   foreach(string profile in new[]{"new","mid","high"}){
    string password=profile=="new"?"GxdlNew123!":profile=="mid"?"GxdlMid123!":"GxdlHigh123!";
    Login(" gxdl_"+profile+" ",password);
    Check(account.CanPlay&&account.SaveScope==GuxuExperienceAccounts.Scope(profile),profile+" actual password button grants isolated experience account");
    Check(account.Message=="体验账号登录成功",profile+" successful retry clears stale validation error");
    foreach(string field in new[]{"sdkReady","hasComplianceSession","initCallbackRegistered"})Check(!(bool)typeof(GuxuAccountSession).GetField(field,flags).GetValue(account),profile+" no SDK/compliance: "+field);
    Check(account.SocialBaseUrl=="http://127.0.0.1:18081"&&(string)typeof(GuxuAccountSession).GetField("experienceSocialUser",flags).GetValue(account)=="gxdl_"+profile,profile+" retains existing experience social credentials and endpoint");
    await Until(()=>game.EntryStage==GuxuEntryStage.Opening);game.SkipStory();await Until(()=>game.CanPlay);
    Check(GameRules.AccountScope==account.SaveScope&&paths.Add(GameRules.SavePath),profile+" Loading/opening/Home uses distinct save file");
    string marker="QA-"+profile+"-"+DateTime.UtcNow.Ticks;game.Rules.Save.nickname=marker;game.Rules.Store();
    account.Logout();await Until(()=>game.EntryStage==GuxuEntryStage.Login);
    Check(Input("Account Password").text=="",profile+" logout does not retain password");
    Login("gxdl_"+profile,password);await Until(()=>game.EntryStage==GuxuEntryStage.Opening);game.SkipStory();await Until(()=>game.CanPlay);
    Check(game.Rules.Save.nickname==marker,profile+" relogin keeps saved progress instead of regranting seed");
    account.Logout();await Until(()=>game.EntryStage==GuxuEntryStage.Login);
   }
   SessionState.SetBool("GXDL.Accounts.PhoneTest",true);Login("gxdl_mid","GxdlMid123!");
   Check(account.CanPlay&&account.SaveScope==GuxuExperienceAccounts.Scope("mid"),"PhoneTest mode password UI still uses experience login");
   account.Logout();SessionState.SetBool("GXDL.Accounts.PhoneTest",false);
   File.AppendAllText(Path.Combine(Root,"runtime.txt"),"RESULT PASS "+DateTimeOffset.Now.ToString("O")+"\n");
  }catch(Exception error){File.AppendAllText(Path.Combine(Root,"runtime.txt"),"RESULT FAIL "+error+"\n");Debug.LogException(error);}
  finally{EditorApplication.isPlaying=false;}
 }
}
