using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl {
public partial class GxdlGame {
 bool socialBusy;
 double socialRetryAt;
 int socialRateEpoch=-1;
 string socialRateScope;
 string PlayerNickname=>string.IsNullOrWhiteSpace(Rules.Save.nickname)?"寻墟者":Rules.Save.nickname;
 InputField SocialInput(Transform parent,float x,float y,float width,string hint,int limit,bool showIcon=true){
  var input=AccountInput("Social Input",parent,x,y,width,hint,limit,false,showIcon);
  input.contentType=InputField.ContentType.Standard;input.keyboardType=TouchScreenKeyboardType.Default;input.characterLimit=limit;
  input.textComponent.supportRichText=false;return input;
 }
 void ApplyServerNickname(JObject profile){
  string name=(string)profile?["nickname"];
  if(Rules==null)return;
  if(Rules.Save.nickname!=(name??"")){Rules.Save.nickname=name??"";Rules.Store();}
  if(activeModule is Gxdl.Modules.HomeView home&&home.IdentityText)home.IdentityText.text=PlayerNickname;
  else if(view){var identity=view.Find("Player HUD/Player Identity");if(identity&&identity.GetComponent<Text>())identity.GetComponent<Text>().text="等级"+Rules.Save.level+"  "+PlayerNickname;}
 }
 async Task<bool?> ConnectSocial(){
  if(!accounts||!CanPlay)return false;
  int epoch=accounts.SessionVersion,version=screenVersion;var origin=modal;
  bool connected;socialBusy=true;
  try{connected=await accounts.EnsureSocialSession();}finally{socialBusy=false;}
  if(!this||!CanPlay||accounts.SessionVersion!=epoch||screenVersion!=version||!ReferenceEquals(modal,origin))return null;
  return connected;
 }
 void ShowRename(){
  if(!CanPlay||busy||socialBusy)return;
  var p=OpenModal("修改昵称",464);
  var paper=p.Find("Modal Paper").GetComponent<Image>();
  paper.sprite=GuxuUiArt.Optional("Rename/rename-panel");
  paper.type=Image.Type.Simple;
  paper.color=paper.sprite?Color.white:new Color(.95f,.92f,.84f);
  paper.rectTransform.anchoredPosition=new Vector2(16,0);
  paper.rectTransform.sizeDelta=new Vector2(648,464);
  var heading=p.Find("Modal Header").GetComponent<Text>();
  heading.rectTransform.anchoredPosition=new Vector2(62,-36);
  heading.fontSize=34;
  if(paper.sprite)heading.color=cream;
  p.Find("Modal Separator").gameObject.SetActive(false);
  var close=p.Find("Close Modal").GetComponent<Image>();
  close.rectTransform.anchoredPosition=new Vector2(576,-12);
  close.rectTransform.sizeDelta=new Vector2(88,88);
  close.preserveAspect=true;
  Txt("请输入新名称",p,65,118,550,42,26,ink,TextAnchor.MiddleLeft).name="Rename Prompt";
  var input=SocialInput(p,63,167,554,"2至12个汉字、字母或数字",12,false);
  input.text=PlayerNickname;
  var status=Txt("",p,65,251,550,58,23,new Color(.49f,.21f,.14f),TextAnchor.MiddleLeft);
  status.name="Rename Status";
  input.onValueChanged.AddListener(_=>{if(!socialBusy)status.text="";});
  var save=SealButton("保存昵称",p,163,325,354,80,async()=>{
   if(socialBusy)return;
   var nickname=input.text;
   if(string.IsNullOrWhiteSpace(nickname)){status.text="请输入新名称";return;}
   status.text="正在保存……";
   var connected=await ConnectSocial();if(!connected.HasValue)return;
   if(!connected.Value){status.text="连接账号服务后可重试，昵称未修改。";return;}
   var reply=await SocialRequest("rename",new{nickname},status,true);if(reply==null)return;
   ApplyServerNickname(reply["profile"] as JObject);CloseModal();Notify("昵称已更新。");
  },true);
  CenterRenameButtonLabel(save);
  StartCoroutine(RenameControlState(p,input,save));
 }
 static void CenterRenameButtonLabel(Button button){
  var label=button.GetComponentInChildren<Text>();
  var rect=label.rectTransform;
  rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
  rect.offsetMin=rect.offsetMax=Vector2.zero;
  label.alignment=TextAnchor.MiddleCenter;
 }
 IEnumerator RenameControlState(RectTransform panel,InputField input,Button button){
  while(panel&&panel.gameObject.activeInHierarchy){
   input.interactable=button.interactable=!socialBusy;
   yield return null;
  }
 }
 async Task<JObject> SocialRequest(string action,object payload,Text status=null,bool silent=false){
  if(socialBusy)return null;
  if(!accounts||string.IsNullOrEmpty(accounts.SocialToken)){if(status)status.text="登录已失效，请返回重连";if(!silent)Notify("请连接账号服务后重试。");return null;}
  if(socialRateEpoch!=accounts.SessionVersion||socialRateScope!=accounts.SaveScope){socialRetryAt=0;socialRateEpoch=accounts.SessionVersion;socialRateScope=accounts.SaveScope;}
  if(Time.realtimeSinceStartupAsDouble<socialRetryAt){if(status)status.text="操作频繁，请稍后重试";if(!silent)Notify("操作频繁，请稍后重试。");return null;}
  var session=accounts;int epoch=session.SessionVersion,version=screenVersion;var origin=modal;string token=session.SocialToken;
  // Unity treats destroyed objects as null; reference identity detects a closed modal reliably.
  Func<bool> current=()=>this&&CanPlay&&accounts==session&&session.SessionVersion==epoch&&session.SocialToken==token&&screenVersion==version&&ReferenceEquals(modal,origin);
  socialBusy=true;if(status)status.text="正在同步……";
  try{
   var reply=await GuxuSocialApi.Request(session.SocialBaseUrl,token,action,payload,current);
   if(status)status.text="已连接 · 自动刷新";return reply;
  }catch(OperationCanceledException){return null;}
  catch(Exception error){
   if(!current())return null;
   var known=error as GuxuAccountException;
   string message=known?.Message??"社交服务连接失败，请稍后重试";
   if(status)status.text=message;
   if(!silent)Notify(message);
   if(known?.Status==429)socialRetryAt=Time.realtimeSinceStartupAsDouble+Math.Max(1,known.RetryAfterSeconds);
   if(known?.Status==401)session.RejectSocialToken(token);
   return null;
  }finally{socialBusy=false;}
 }
 async void ShowSocial(){
  if(!CanPlay||busy||!await WaitSocialIdle())return;
  var connected=await ConnectSocial();if(!connected.HasValue)return;
  if(!connected.Value){
   var unavailable=OpenModal("好友与聊天",460);
   Txt("当前未连接账号服务。\n连接后即可改名、添加好友和聊天。",unavailable,45,150,590,130,27,ink);
   SealButton("重试连接",unavailable,180,330,320,65,ShowSocial);return;
  }
  var reply=await SocialRequest("snapshot",new{});if(reply==null)return;
  ApplyServerNickname(reply["profile"] as JObject);DrawFriends(reply,0);
 }
 void DrawFriends(JObject data,int page){
  var p=OpenModal("好友与聊天",1140);var profile=data["profile"] as JObject;
  Txt(profile==null?"请先设置昵称":(string)profile["nickname"],p,45,145,400,50,27,ink,TextAnchor.MiddleLeft).supportRichText=false;
  SealButton("改名",p,465,140,165,65,ShowRename);
  var world=SealButton("世界聊天",p,45,230,265,65,ShowWorldChat);world.interactable=profile!=null;
  Txt("好友与世界频道相互独立",p,325,230,305,65,22,ink);
  var search=SocialInput(p,45,320,410,"输入完整昵称",12);
  SealButton("搜索",p,465,325,165,62,async()=>{
   var result=await SocialRequest("search",new{nickname=search.text});if(result==null)return;
   var players=result["players"] as JArray;
   if(players==null||players.Count==0){Notify("没有找到该昵称的玩家。");return;}
   var target=players[0];var box=OpenModal("搜索玩家",420);
   Txt((string)target["nickname"],box,45,150,590,80,30,ink).supportRichText=false;
   SealButton("申请好友",box,180,290,320,65,async()=>{if(await SocialRequest("request",new{target=(string)target["id"]})!=null)ShowSocial();},true);
  });
  var friends=data["friends"] as JArray??new JArray();page=Mathf.Clamp(page,0,Math.Max(0,(friends.Count-1)/5));int start=page*5;
  Txt("好友及申请 "+friends.Count+" / 100",p,45,410,590,40,24,ink,TextAnchor.MiddleLeft);
  for(int i=start;i<Math.Min(friends.Count,start+5);i++){
   var friend=friends[i];string id=(string)friend["id"];bool accepted=(int)friend["accepted"]==1,incoming=!accepted&&(string)friend["requester"]!=(string)profile?["id"];
   float y=470+(i-start)*100;
   Txt((string)friend["nickname"]+(accepted?"":incoming?" · 待接受":" · 已申请"),p,45,y,295,66,24,ink,TextAnchor.MiddleLeft).supportRichText=false;
   if(accepted)SealButton("私聊",p,350,y,125,66,()=>ShowPrivateChat(id,(string)friend["nickname"]));
   else if(incoming)SealButton("接受",p,350,y,125,66,async()=>{if(await SocialRequest("accept",new{target=id})!=null)ShowSocial();});
   string action=accepted?"remove":incoming?"reject":"cancel",label=accepted?"删除":incoming?"拒绝":"撤回";
   SealButton(label,p,490,y,140,66,()=>{
    var confirm=OpenModal("确认"+label,410);Txt(accepted?"移除后不能继续读取和发送私聊。":label+"该好友申请？",confirm,45,150,590,100,27,ink);
    SealButton("确认",confirm,180,295,320,65,async()=>{if(await SocialRequest(action,new{target=id})!=null)ShowSocial();});
   });
  }
  if(friends.Count==0)Txt("暂无好友，请搜索昵称发送申请。",p,45,500,590,80,27,ink);
  var prev=SealButton("上一页",p,45,1030,170,62,()=>DrawFriends(data,page-1));prev.interactable=page>0;
  SealButton("刷新",p,255,1030,170,62,ShowSocial);
  var next=SealButton("下一页",p,465,1030,170,62,()=>DrawFriends(data,page+1));next.interactable=start+5<friends.Count;
 }
 sealed class SocialChat {
  public string Target,Scope; public RectTransform Modal,Content; public Text History,Status; public ScrollRect Scroll; public InputField Input; public Button Older,Send;
  public int Epoch,Version;public long Oldest,Newest;public bool HasOlder,ActionPending;public readonly SortedDictionary<long,JObject> Messages=new SortedDictionary<long,JObject>();
 }
 async Task<bool> WaitSocialIdle(){
  if(!accounts||!CanPlay)return false;
  var session=accounts;int epoch=session.SessionVersion,version=screenVersion;var origin=modal;
  while(socialBusy){
   if(!this||!CanPlay||accounts!=session||session.SessionVersion!=epoch||version!=screenVersion||!ReferenceEquals(modal,origin))return false;
   await Task.Yield();
  }
  return this&&CanPlay&&accounts==session&&session.SessionVersion==epoch&&version==screenVersion&&ReferenceEquals(modal,origin);
 }
 bool ChatCurrent(SocialChat chat)=>this&&CanPlay&&accounts&&accounts.SessionVersion==chat.Epoch&&accounts.SaveScope==chat.Scope&&screenVersion==chat.Version&&modal&&modal==chat.Modal;
 void ShowWorldChat(){ShowChat(null,"世界聊天");}
 void ShowPrivateChat(string target,string nickname){ShowChat(target,"与 "+nickname+" 私聊");}
 async void ShowChat(string target,string title){
  if(!CanPlay||!await WaitSocialIdle())return;
  var reply=await SocialRequest(target==null?"worldmessages":"messages",new{target});if(reply==null)return;
  var p=OpenModal(title,1140);
  var chat=new SocialChat{Target=target,Modal=modal,Epoch=accounts.SessionVersion,Scope=accounts.SaveScope,Version=screenVersion};
  var viewport=Rect("Chat Viewport",p,45,240,590,520);viewport.gameObject.AddComponent<RectMask2D>();var hit=viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
  chat.Content=Rect("Chat Content",viewport,0,0,590,520);
  chat.History=Txt("",chat.Content,0,0,570,520,25,ink,TextAnchor.UpperLeft);chat.History.name="Chat History";chat.History.supportRichText=false;
  chat.Scroll=viewport.gameObject.AddComponent<ScrollRect>();chat.Scroll.viewport=viewport;chat.Scroll.content=chat.Content;chat.Scroll.horizontal=false;chat.Scroll.movementType=ScrollRect.MovementType.Clamped;
  chat.Status=Txt("已连接 · 自动刷新",p,45,775,590,48,22,ink);chat.Status.name="Chat Status";chat.Status.supportRichText=false;
  chat.Input=SocialInput(p,45,840,590,"输入消息，最多200字",200);chat.Input.name="Chat Input";
  chat.Older=SealButton("更早消息",p,45,145,265,65,async()=>await RefreshChat(chat,true));
  SealButton(target==null?"好友列表":"世界聊天",p,365,145,265,65,target==null?(Action)ShowSocial:ShowWorldChat);
  SealButton("返回好友",p,45,1030,170,65,ShowSocial);
  SealButton("刷新",p,255,1030,170,65,async()=>await RefreshChat(chat,false));
  chat.Send=SealButton("发送",p,465,1030,170,65,async()=>{
   if(!ChatCurrent(chat)||chat.ActionPending)return;
   chat.ActionPending=true;
   string draft=chat.Input.text;
   try{
    if(!await WaitSocialIdle()||!ChatCurrent(chat))return;
    var sent=await SocialRequest(chat.Target==null?"worldsend":"send",new{target=chat.Target,message=draft},chat.Status);
    if(sent==null||!ChatCurrent(chat))return;
    if(chat.Input.text==draft)chat.Input.text="";
    // Fetch from the previous cursor so other players' intervening messages are not skipped.
    await ReadChat(chat,false);
   }finally{chat.ActionPending=false;}
  },true);
  MergeChat(chat,reply,false,true);StartCoroutine(PollChat(chat));
 }
 async Task RefreshChat(SocialChat chat,bool older){
  if(!ChatCurrent(chat)||chat.ActionPending)return;
  chat.ActionPending=true;
  try{if(await WaitSocialIdle()&&ChatCurrent(chat))await ReadChat(chat,older);}
  finally{chat.ActionPending=false;}
 }
 async Task ReadChat(SocialChat chat,bool older){
  if(!ChatCurrent(chat)||socialBusy)return;
  if(older&&!chat.HasOlder)return;
  var input=new JObject();if(chat.Target!=null)input["target"]=chat.Target;
  input[older?"before":"after"]=older?chat.Oldest:chat.Newest;
  var reply=await SocialRequest(chat.Target==null?"worldmessages":"messages",input,chat.Status,true);
  if(reply==null||!ChatCurrent(chat))return;
  MergeChat(chat,reply,older,false);
 }
 void MergeChat(SocialChat chat,JObject reply,bool older,bool initial){
  bool bottom=initial||chat.Scroll.verticalNormalizedPosition<.08f;
  float position=chat.Scroll.verticalNormalizedPosition;
  var rows=reply["messages"] as JArray??new JArray();
  foreach(JObject row in rows){long id=(long)row["id"];chat.Messages[id]=row;chat.Newest=Math.Max(chat.Newest,id);chat.Oldest=chat.Oldest==0?id:Math.Min(chat.Oldest,id);}
  if(initial||older)chat.HasOlder=(bool?)reply["hasMore"]??false;
  chat.Older.interactable=chat.HasOlder;
  var text=new StringBuilder();
  foreach(var row in chat.Messages.Values){bool mine=(string)row["sender"]==accounts.ServerUserId;text.Append(mine?"我":(string)row["nickname"]).Append("：").Append((string)row["body"]).Append("\n\n");}
  chat.History.text=text.Length==0?"暂无消息。":text.ToString();
  Canvas.ForceUpdateCanvases();float height=Mathf.Max(520,chat.History.preferredHeight+20);
  chat.History.rectTransform.sizeDelta=new Vector2(570,height);chat.Content.sizeDelta=new Vector2(590,height);
  Canvas.ForceUpdateCanvases();chat.Scroll.verticalNormalizedPosition=older?1:bottom?0:position;
 }
 IEnumerator PollChat(SocialChat chat){
  double next=Time.realtimeSinceStartupAsDouble+4;
  while(ChatCurrent(chat)){
   // Background reads must not swallow a pointer press/release on an explicit action.
   chat.Send.interactable=!chat.ActionPending&&Time.realtimeSinceStartupAsDouble>=socialRetryAt;
   chat.Older.interactable=chat.HasOlder&&!chat.ActionPending;
   if(Time.realtimeSinceStartupAsDouble>=next&&!socialBusy&&!chat.ActionPending){var task=ReadChat(chat,false);while(!task.IsCompleted&&ChatCurrent(chat))yield return null;next=Time.realtimeSinceStartupAsDouble+4;}
   yield return null;
  }
 }
}
}
