using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Gxdl;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[InitializeOnLoad] public static class GuxuSocialClientQa {
 const string Active="GXDL.SocialClientQA.Run",Auto="GXDL.SocialClientQA.Auto";
 static GuxuSocialClientQa(){EditorApplication.playModeStateChanged+=state=>{
  if(state==PlayModeStateChange.EnteredPlayMode&&!string.IsNullOrEmpty(SessionState.GetString(Active,"")))EditorApplication.delayCall+=()=>new GameObject("Social Client QA").AddComponent<GuxuSocialClientQaRunner>().Begin(SessionState.GetString(Active,""),SessionState.GetBool(Auto,false));
  if(state==PlayModeStateChange.EnteredEditMode&&!string.IsNullOrEmpty(SessionState.GetString(Active,""))){string run=SessionState.GetString(Active,"");SessionState.EraseString(Active);GuxuFeedbackSocialReview.End();File.WriteAllText(Path.Combine(run,"editor-ended.txt"),DateTimeOffset.Now.ToString("O")+"\nStopped; existing social preview fixture restored account saves, prefs and GameView.");}
 };}
 [MenuItem("GXDL/QA/Social Client/Begin Preview")] public static void Preview(){Start(false);}
 [MenuItem("GXDL/QA/Social Client/Run Integration")] public static void Run(){Start(true);}
 static void Start(bool automatic){
  if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)throw new InvalidOperationException("Stop Play and wait for compilation");
  string run=File.ReadAllText("Reference/ClientServerIntegration20261127/active-run.txt").Trim();
  if(!File.Exists(Path.Combine(run,"fixture.json")))throw new InvalidOperationException("Start the isolated social-client-server.cjs first");
  SessionState.SetString(Active,run);SessionState.SetBool(Auto,automatic);GuxuFeedbackSocialReview.Begin();
 }
 [MenuItem("GXDL/QA/Social Client/Use Player A")] public static async void A(){await UnityEngine.Object.FindObjectOfType<GuxuSocialClientQaRunner>().Switch(0);}
 [MenuItem("GXDL/QA/Social Client/Use Player B")] public static async void B(){await UnityEngine.Object.FindObjectOfType<GuxuSocialClientQaRunner>().Switch(1);}
 [MenuItem("GXDL/QA/Social Client/Use Player C")] public static async void C(){await UnityEngine.Object.FindObjectOfType<GuxuSocialClientQaRunner>().Switch(2);}
 [MenuItem("GXDL/QA/Social Client/End Preview")] public static void End(){GuxuFeedbackSocialReview.End();}
}

public sealed class GuxuSocialClientQaRunner:MonoBehaviour {
 const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
 string run,url;JObject fixture;GxdlGame game;GuxuAccountSession account;int passed;
 string LogPath=>Path.Combine(run,"client-tests.txt");
 object Field(string name)=>typeof(GxdlGame).GetField(name,Flags).GetValue(game);
 void Invoke(string method,params object[] args)=>typeof(GxdlGame).GetMethod(method,Flags).Invoke(game,args);
 bool Busy=>(bool)Field("socialBusy");
 Button FindButton(string name)=>FindObjectsOfType<Button>().FirstOrDefault(b=>b.name==name&&b.gameObject.activeInHierarchy);
 InputField FindInput(string name)=>FindObjectsOfType<InputField>().First(i=>i.name==name&&i.gameObject.activeInHierarchy);
 string History=>FindObjectsOfType<Text>().FirstOrDefault(t=>t.name=="Chat History")?.text??"";
 void Check(bool ok,string name){File.AppendAllText(LogPath,(ok?"PASS ":"FAIL ")+name+"\n");if(!ok)throw new Exception(name);passed++;}
 async Task Until(Func<bool> condition,string name,int timeout=20000){var until=DateTime.UtcNow.AddMilliseconds(timeout);while(!condition()){if(!this||DateTime.UtcNow>until)throw new TimeoutException(name);await Task.Delay(50);}}
 async Task Settle(){await Task.Delay(150);await Until(()=>!Busy,"request settled");await Task.Delay(150);}
 async Task Click(string name){var button=FindButton(name);if(!button||!button.interactable)throw new Exception("Button unavailable: "+name);button.onClick.Invoke();await Settle();}
 async Task PointerDuringPoll(string name){
  await Control("delay");await Until(()=>Busy,"automatic poll begins",7000);
  var button=FindButton(name);Check(button&&button.interactable,name+" remains interactable during background poll");
  var rect=(RectTransform)button.transform;var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(button.GetComponentInParent<Canvas>().worldCamera,rect.TransformPoint(rect.rect.center)),button=PointerEventData.InputButton.Left};
  var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
  Check(hits.Count>0&&ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)==button.gameObject,name+" pointer raycast reaches button");
  ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerDownHandler);await Task.Delay(150);
  Check(Busy,"pointer held 150ms across in-flight background read");
  ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerClickHandler);
  await Task.Delay(2000);await Settle();
 }
 async Task<JObject> Control(string action,object value=null){
  using(var req=new UnityWebRequest(url+"/qa/control","POST")){
   req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(new{action,value})));req.downloadHandler=new DownloadHandlerBuffer();req.SetRequestHeader("Authorization","Bearer "+(string)fixture["controlKey"]);req.SetRequestHeader("Content-Type","application/json");
   var op=req.SendWebRequest();while(!op.isDone)await Task.Yield();if(req.responseCode!=200)throw new Exception("QA control failed");return JObject.Parse(req.downloadHandler.text);
  }
 }
 async Task<GuxuPhoneReply> Peer(int index){var c=fixture["credentials"][index];return await GuxuPhoneApi.Request(url,"experience",new{username=(string)c["username"],password=(string)c["password"]});}
 async Task<JObject> PeerCall(int index,string action,object body){var peer=await Peer(index);try{return await GuxuSocialApi.Request(url,peer.accessToken,action,body);}finally{await GuxuPhoneApi.Request(url,"logout",new{},peer.accessToken);}}
 string Id(int i)=>(string)fixture["users"][i]["userId"];
 public async void Begin(string directory,bool automatic){
  run=directory;fixture=JObject.Parse(File.ReadAllText(Path.Combine(run,"fixture.json")));url=(string)fixture["baseUrl"];GuxuPhoneApi.EditorTestBaseUrl=url;
  try{
   await Until(()=>GxdlGame.Instance!=null&&GxdlGame.Instance.GetComponent<GuxuAccountSession>()!=null,"game bootstrap");game=GxdlGame.Instance;account=game.GetComponent<GuxuAccountSession>();
   if(!automatic){await Switch(0);return;}
   File.WriteAllText(LogPath,"Social client integration "+DateTimeOffset.Now.ToString("O")+"\nExisting experience login + UnityWebRequest + isolated SQLite service. No production authentication test.\n");
   await Tests();File.AppendAllText(LogPath,"RESULT PASS "+passed+" assertions\n");
  }catch(Exception error){File.AppendAllText(LogPath,"RESULT FAIL "+error+"\n");Debug.LogError("Social client QA failed: "+error.Message);}
 }
 public async Task Switch(int index){
  if(account.CanPlay||account.CanCertify){game.CloseModal();account.Logout();await Until(()=>game.EntryStage==GuxuEntryStage.Login,"return login");}
  if(!FindObjectsOfType<InputField>().Any(i=>i.name=="Experience Username"))await Click("Account Login Mode");
  var c=fixture["credentials"][index];FindInput("Experience Username").text=(string)c["username"];FindInput("Experience Password").text=(string)c["password"];
  await Click("Experience Login");
  await Until(()=>{if(game.IsStoryPlaying)game.SkipStory();return game.CanPlay;},"loading/opening",40000);
  Invoke("ShowSocial");await Settle();await Until(()=>FindButton("世界聊天")!=null,"social connected");
 }
 async Task Rename(string name){await Click("改名");FindInput("Social Input").text=name;await Click("保存昵称");}
 async Task Friends(){game.CloseModal();Invoke("ShowSocial");await Settle();}
 async Task Request(string name){await Friends();FindInput("Social Input").text=name;await Click("搜索");await Click("申请好友");}
 async Task Tests(){
  await Switch(0);Check(account.ServerUserId==Id(0)&&!string.IsNullOrEmpty(account.SocialToken),"existing experience login obtains real server session");
  await Rename("联调甲改名");Check(game.Rules.Save.nickname=="联调甲改名","rename confirmed server nickname saved");
  Check(FindObjectsOfType<Gxdl.Modules.HomeView>().First().IdentityText.text=="联调甲改名","Home nickname refreshed behind modal");
  await Friends();await Rename("联调乙");Check(game.Rules.Save.nickname=="联调甲改名"&&FindInput("Social Input").text=="联调乙","duplicate rename keeps saved name and input");
  await Request("联调乙");Check(FindButton("撤回")!=null,"request shows outgoing action");
  await Switch(1);Check(FindButton("拒绝")&&FindButton("接受"),"recipient sees accept and reject");await Click("拒绝");await Click("确认");
  Check(((JArray)(await PeerCall(0,"snapshot",new{}))["friends"]).Count==0,"reject updates both players");
  await Switch(0);await Request("联调乙");await Click("撤回");await Click("确认");Check(FindButton("撤回")==null,"cancel removes outgoing request");
  await Request("联调乙");await Switch(1);await Click("接受");Check(FindButton("私聊")!=null,"accept enables private chat");
  await Switch(0);await Click("私聊");FindInput("Chat Input").text="私聊测试<b>纯文字</b>";await Click("发送");Check(History.Contains("私聊测试<b>纯文字</b>"),"private send appears without rich text interpretation");
  Check(FindObjectsOfType<Text>().First(t=>t.name=="Chat History").supportRichText==false,"chat rich text disabled");
  Check(((JArray)(await PeerCall(1,"messages",new{target=Id(0)}))["messages"]).Count==1,"peer receives private message via real HTTP");
  FindInput("Chat Input").text="指针私聊等待轮询";await PointerDuringPoll("发送");Check(History.Contains("指针私聊等待轮询")&&FindInput("Chat Input").text=="","private pointer send queues behind poll and completes");
  bool denied=false;try{await PeerCall(2,"messages",new{target=Id(0)});}catch(GuxuAccountException e){denied=e.Status==403;}Check(denied,"third player cannot read private conversation");
  await Click("世界聊天");Check(History.Contains("历史世界消息64")&&!History.Contains("历史世界消息0\n"),"world loads latest page");
  await PointerDuringPoll("更早消息");Check(History.Contains("历史世界消息0")&&!FindButton("更早消息").interactable,"older world pointer action waits for poll then merges full history");
  Check(!History.Contains("私聊测试"),"private text never leaks to world");
  FindInput("Chat Input").text="世界广播甲";await Click("发送");Check(History.Contains("世界广播甲"),"world send refreshes immediately");
  FindInput("Chat Input").text="指针世界等待轮询";await PointerDuringPoll("发送");Check(History.Contains("指针世界等待轮询")&&FindInput("Chat Input").text=="","world pointer send queues behind poll and completes");
  await PeerCall(1,"worldsend",new{message="世界广播乙"});await Until(()=>History.Contains("世界广播乙"),"automatic poll",9000);Check(true,"world automatically receives peer message");
  game.CloseModal();await Task.Delay(300);long before=(long)(await Control("stats"))["requests"];await Task.Delay(4700);long after=(long)(await Control("stats"))["requests"];Check(before==after,"closing chat stops polling");
  await Friends();await Control("offline",true);await Rename("失败不保存");Check(game.Rules.Save.nickname=="联调甲改名"&&FindInput("Social Input").text=="失败不保存","offline rename keeps old name and draft");
  await Control("offline",false);await Click("保存昵称");Check(game.Rules.Save.nickname=="失败不保存","same rename draft can retry after reconnect");
  await Friends();await Rename("联调甲改名");await Friends();await Click("世界聊天");await Control("offline",true);FindInput("Chat Input").text="断线后重试";await Click("发送");Check(FindInput("Chat Input").text=="断线后重试","failed chat send preserves draft");await Control("offline",false);await Click("发送");Check(History.Contains("断线后重试")&&FindInput("Chat Input").text=="","retry succeeds and clears only sent draft");
  game.CloseModal();await Friends();await Control("delay");Invoke("ShowWorldChat");await Task.Delay(100);game.CloseModal();await Task.Delay(1800);Check(Field("modal")==null,"closed view is not reopened by delayed response");
  await Friends();account.RejectSocialToken(account.SocialToken);await Control("delay");Invoke("ShowSocial");await Task.Delay(100);game.CloseModal();await Task.Delay(1800);Check(Field("modal")==null,"closed view is not replaced by a delayed connection result");
  await Control("resetlimits");await Friends();await Click("世界聊天");
  for(int i=0;i<20;i++)await GuxuSocialApi.Request(url,account.SocialToken,"worldsend",new{message="限流样本"+i});
  FindInput("Chat Input").text="超额草稿";await Click("发送");Check(FindInput("Chat Input").text=="超额草稿"&&!FindButton("发送").interactable,"429 keeps draft and disables send during cooldown");
  await Switch(1);await Click("世界聊天");FindInput("Chat Input").text="换账号不继承限流";await Click("发送");Check(History.Contains("换账号不继承限流"),"account switch clears previous local cooldown");
  await Friends();await Click("删除");await Click("确认");Check(FindButton("私聊")==null,"delete removes friend UI");
  denied=false;try{await PeerCall(0,"messages",new{target=Id(1)});}catch(GuxuAccountException e){denied=e.Status==403;}Check(denied,"removed friend loses history access");
  await Control("resetlimits");await Switch(0);await Click("世界聊天");Check(History.Contains("世界广播甲"),"world data remains across account switches and reentry");
  await Control("expire");await Click("刷新");Check(string.IsNullOrEmpty(account.SocialToken),"expired server token is removed after 401");
  await Click("返回好友");Check(!string.IsNullOrEmpty(account.SocialToken)&&FindButton("世界聊天"),"explicit return reconnects existing experience identity");
  await Click("世界聊天");
  File.WriteAllText(Path.Combine(run,"ready-for-review.txt"),"Player A world chat ready. Use Social Client/Use Player B or C; End Preview restores all saves and prefs.\n");
 }
}
