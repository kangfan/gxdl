using UnityEngine;
using UnityEngine.UI;

namespace Gxdl {
public partial class GxdlGame {
 GuxuAccountSession accounts;
 bool accountGameOpen;
 InputField phoneInput,codeInput,usernameInput,passwordInput;
 string phoneDraft="",codeDraft="",usernameDraft="";
 bool showPasswordLogin=GuxuAccountConfig.LocalPasswordValidation;
 Text resendLabel;
 Button resendButton;
 const string EntryLoginArt="EntryOpeningRedesign/";
 const string EntryCinematicArt="Game/Guxu/Expansion/UI/EntryLoadingCinematicR02/";
 static readonly Color LoginInk=new Color(.12f,.24f,.23f);
 public bool CanPlay=>Rules!=null&&EntryStage==GuxuEntryStage.Ready&&(accounts==null||accounts.CanPlay&&accountGameOpen);
 void InitializeAccountSession(){
  if(!GuxuAccountSession.RequireLogin){GameRules.SelectAccount("");Rules=new GameRules(OriginalConfig.Load(),GameRules.ReadSave());EntryStage=GuxuEntryStage.Ready;Home();PlayOpeningIfNeeded();return;}
  accounts=gameObject.AddComponent<GuxuAccountSession>();accounts.Changed+=RenderAccountState;RenderAccountState();
 }
 void RenderAccountState(){
  if(accounts.CanPlay){
   if(EntryStage!=GuxuEntryStage.Login)return;
   phoneDraft=codeDraft=usernameDraft="";
   if(passwordInput)passwordInput.SetTextWithoutNotify("");
   BeginGameEntry(accounts.SaveScope);return;
  }
  string enteredPassword=passwordInput?passwordInput.text:"";
  bool saveProgress=accountGameOpen;CancelGameEntry();accountGameOpen=false;
  if(view)view.gameObject.SetActive(false);
  auto=false;StopAllCoroutines();busy=false;battle=false;resolvingDrop=false;storyGeneration++;
  if(storyController){storyController.gameObject.SetActive(false);Destroy(storyController.gameObject);storyController=null;}
  if(saveProgress){try{Rules.Store();}catch(System.Exception error){Debug.LogWarning("[Accounts] Could not save progress: "+error.GetType().Name);}}
  Rules=null;
  if(phoneInput)phoneDraft=phoneInput.text;if(codeInput)codeDraft=codeInput.text;
  if(usernameInput)usernameDraft=usernameInput.text;
  if(passwordInput)passwordInput.SetTextWithoutNotify("");
  phoneInput=codeInput=usernameInput=passwordInput=null;resendLabel=null;resendButton=null;
  Clear();ExpansionScreen="login";
  var sceneArt=GuxuUiArt.Optional(EntryLoginArt+"login-background")??GuxuUiArt.Optional("screen-login")??Sprite("Game/Guxu/Final/background");
  var backdrop=Art(sceneArt,view,0,0,750,1334,false);backdrop.name="Account Login Background";
  backdrop.gameObject.AddComponent<Gxdl.Modules.UiViewportBackground>().ConfigureCoverAspect(sceneArt.rect.width/sceneArt.rect.height);
  LoginAccent("login-title-sweep",view,145,16,460,115);
  var title=Txt("古墟大陆",view,48,27,654,127,99,Color.white);title.name="Account Title";
  title.gameObject.AddComponent<GuxuGoldTitle>();
  var titleShadow=title.gameObject.AddComponent<Shadow>();titleShadow.effectColor=new Color(.19f,.09f,.045f,.58f);titleShadow.effectDistance=new Vector2(1.2f,-2.1f);
  var motto=Txt("一符破古封 · 一剑问前尘",view,205,141,340,42,24,cream);motto.name="Account Subtitle";
  LoginDivider(view,153,158,56,9);LoginDivider(view,541,158,56,9);
  var mottoShadow=motto.gameObject.AddComponent<Shadow>();mottoShadow.effectColor=new Color(.04f,.10f,.14f,.9f);mottoShadow.effectDistance=new Vector2(2,-2);
  var footer=Rect("Account Footer Shade",view,0,1004,750,330).gameObject;
  footer.AddComponent<GuxuStoryShade>();footer.AddComponent<Gxdl.Modules.UiViewportBackground>().ConfigureBottomGradient(1004);

  const float panelHeight=666;
  var panel=Rect("Account Login",view,40,337,670,panelHeight);
  LoginImage("panel",panel,0,0,670,panelHeight);
  bool newPanel=GuxuUiArt.Optional(EntryLoginArt+"login-panel",true)!=null;
  var surfaceInk=newPanel?LoginInk:cream;
  Txt("账号登录",panel,194,50,282,53,39,surfaceInk).name="Account Panel Title";
  LoginDivider(panel,105,72,107,10);LoginDivider(panel,458,72,107,10);

  const float agreementY=541;
  var consent=Btn("",panel,78,agreementY,211,51,()=>{accounts.SetConsent(!accounts.Consented);RenderAccountState();},null,Color.clear);
  consent.name="Account Consent";consent.interactable=!accounts.IsBusy;
  Img("",consent.transform,9,14,23,23,surfaceInk);
  Img("",consent.transform,11,16,19,19,newPanel?new Color(.64f,.78f,.74f):new Color(.10f,.22f,.22f));
  if(accounts.Consented){
   var check=Img("",consent.transform,13,25,8,3,surfaceInk);check.rectTransform.localEulerAngles=new Vector3(0,0,-45);
   check=Img("",consent.transform,17,30,15,3,surfaceInk);check.rectTransform.localEulerAngles=new Vector3(0,0,49);
  }
  Txt("我已阅读并同意",consent.transform,44,0,167,51,23,surfaceInk,TextAnchor.MiddleLeft);
  var linkColor=newPanel?new Color(.04f,.35f,.32f):new Color(.42f,1,.95f);
  var terms=Btn("用户协议",panel,297,agreementY,131,51,()=>Application.OpenURL(accounts.Config.termsUrl),null,Color.clear,23);terms.name="Account Terms";terms.interactable=GuxuAccountConfig.Https(accounts.Config.termsUrl);terms.GetComponentInChildren<Text>().color=linkColor;
  Img("",terms.transform,20,39,91,1,linkColor);
  Txt("和",panel,428,agreementY,33,51,22,surfaceInk);
  var privacy=Btn("隐私政策",panel,461,agreementY,132,51,()=>Application.OpenURL(accounts.Config.privacyUrl),null,Color.clear,23);privacy.name="Account Privacy";privacy.interactable=GuxuAccountConfig.Https(accounts.Config.privacyUrl);privacy.GetComponentInChildren<Text>().color=linkColor;
  Img("",privacy.transform,20,39,92,1,linkColor);
  bool feedback=accounts.Message!="请选择登录方式"&&!string.IsNullOrEmpty(accounts.Message);
  if(feedback&&!accounts.IsBusy)LoginAccent("login-status",panel,102,599,466,42,true);
  var status=Txt(feedback?accounts.Message:"",panel,119,598,432,45,22,accounts.IsBusy?surfaceInk:newPanel?new Color(.50f,.19f,.10f):cream);
  status.name="Account Login Status";status.resizeTextForBestFit=true;status.resizeTextMinSize=17;status.resizeTextMaxSize=22;
  if(accounts.CanCertify){
   Txt("实名认证和防沉迷验证完成后即可进入游戏",panel,48,133,564,80,26,surfaceInk);
   LoginButton("login","继续实名认证",panel,55,249,550,78,accounts.RetryCertification).name="Account Continue Certification";
   LoginButton("code","退出 / 切换账号",panel,55,354,550,72,accounts.Logout).name="Account Switch Login";
  }else{
   var tap=LoginButton("tap","TapTap 账号登录",panel,67,118,536,77,accounts.LoginTap,31);tap.name="Account Tap Login";tap.interactable=!accounts.IsBusy;
   LoginMethodTab(panel,53,"账号密码","Account Password Tab",true,surfaceInk);
   LoginMethodTab(panel,335,"手机验证码","Account Sms Tab",false,surfaceInk);
   if(showPasswordLogin){
    usernameInput=AccountInput("Account Username",panel,53,266,564,"请输入账号",64,false,false);
    usernameInput.contentType=InputField.ContentType.Standard;usernameInput.keyboardType=TouchScreenKeyboardType.ASCIICapable;usernameInput.SetTextWithoutNotify(usernameDraft);
    passwordInput=AccountInput("Account Password",panel,53,344,564,"请输入密码",128,true,false);
    passwordInput.contentType=InputField.ContentType.Password;
    passwordInput.SetTextWithoutNotify(enteredPassword);
    var login=LoginButton("login","账号密码登录",panel,64,436,542,78,()=>accounts.LoginPassword(usernameInput.text,passwordInput.text),34);
    login.name="Account Password Login";login.interactable=!accounts.IsBusy;
    usernameInput.interactable=passwordInput.interactable=!accounts.IsBusy;
   }else{
    phoneInput=AccountInput("Account Phone",panel,53,266,564,"请输入 11 位手机号码",11,false);phoneInput.SetTextWithoutNotify(phoneDraft);
    codeInput=AccountInput("Account Code",panel,53,344,364,"6 位验证码",6,true);codeInput.SetTextWithoutNotify(codeDraft);
    resendButton=LoginButton("code","获取验证码",panel,434,333,183,83,()=>accounts.SendCode(phoneInput.text.Trim()),23);resendButton.name="Account Send Code";
    resendLabel=resendButton.GetComponentInChildren<Text>();
    var phoneLogin=LoginButton("login","验证并登录",panel,64,436,542,78,()=>accounts.LoginPhone(phoneInput.text.Trim(),codeInput.text.Trim()),36);phoneLogin.name="Account Phone Login";phoneLogin.interactable=!accounts.IsBusy;
    phoneInput.interactable=codeInput.interactable=!accounts.IsBusy;
    if(!feedback)Txt("未注册的手机号验证成功后自动创建账号",panel,40,600,590,39,20,surfaceInk);
   }
  }
  DrawLoginNotices();
  Txt(GuxuExperienceAccounts.Enabled?"测试模式 · 三档体验账号跳过实名与防沉迷验证":"实名信息由登录平台的认证页面处理",view,65,1235,620,40,20,cream);
  if(showPasswordLogin&&!accounts.IsBusy&&!accounts.CanCertify&&feedback){
   var retryInput=accounts.Message=="请输入账号"||accounts.Message.StartsWith("账号需")?usernameInput:passwordInput;
   retryInput.ActivateInputField();
  }
 }
 void LoginMethodTab(Transform parent,float x,string label,string nodeName,bool password,Color textColor){
  bool selected=showPasswordLogin==password;
  var tab=Btn(label,parent,x,202,282,54,()=>{if(codeInput)codeInput.SetTextWithoutNotify("");if(passwordInput)passwordInput.SetTextWithoutNotify("");codeDraft="";showPasswordLogin=password;accounts.ResetLoginFeedback();},null,Color.clear,28);
  tab.name=nodeName;tab.interactable=!accounts.IsBusy&&!selected;
  tab.GetComponentInChildren<Text>().color=selected?textColor:Color.Lerp(textColor,new Color(.56f,.66f,.64f),.45f);
  if(selected)LoginDivider(tab.transform,61,49,160,6);
 }
 Image LoginAccent(string key,Transform parent,float x,float y,float width,float height,bool sliced=false){
  var sprite=Resources.Load<Sprite>(EntryCinematicArt+key);
  if(!sprite)return null;
  var image=Art(sprite,parent,x,y,width,height,false);image.name=key;
  if(sliced)image.pixelsPerUnitMultiplier=sprite.rect.height/height;
  return image;
 }
 void LoginDivider(Transform parent,float x,float y,float width,float height){
  if(!LoginAccent("login-divider",parent,x,y,width,height))LoginImage("divider",parent,x,y,width,height);
 }
 InputField AccountInput(string name,Transform parent,float x,float y,float width,string hint,int length,bool code,bool showIcon=true){
  const float height=61;
  var background=LoginAccent("login-input-soft",parent,x,y,width,height,true)??LoginImage("input-normal",parent,x,y,width,height);background.name=name;background.raycastTarget=true;
  bool jadeInput=GuxuUiArt.Optional(EntryLoginArt+"login-input",true)!=null||GuxuUiArt.Optional("ui23-input-field")!=null;
  if(showIcon){
   if(!LoginAccent(code?"login-shield-icon":"login-phone-icon",background.transform,28,15,31,31))LoginImage(code?"shield":"phone",background.transform,28,14,29,34);
   Img("",background.transform,84,14,1,34,new Color(.92f,.81f,.58f,.70f));
  }
  float left=showIcon?101:36;
  var text=Txt("",background.transform,left,0,width-left-18,height,27,jadeInput?cream:new Color(.19f,.25f,.31f),TextAnchor.MiddleLeft);text.supportRichText=false;
  var placeholder=Txt(hint,background.transform,left,0,width-left-18,height,25,jadeInput?new Color(.85f,.91f,.88f):new Color(.36f,.40f,.44f),TextAnchor.MiddleLeft);
  var input=background.gameObject.AddComponent<InputField>();input.textComponent=text;input.placeholder=placeholder;input.characterLimit=length;
  input.targetGraphic=background;input.transition=jadeInput?Selectable.Transition.ColorTint:Selectable.Transition.SpriteSwap;
  if(input.transition==Selectable.Transition.SpriteSwap)input.spriteState=new SpriteState{highlightedSprite=LoginSprite("input-focus"),selectedSprite=LoginSprite("input-focus"),pressedSprite=LoginSprite("input-focus"),disabledSprite=LoginSprite("input-normal")};
  input.contentType=InputField.ContentType.IntegerNumber;input.keyboardType=code?TouchScreenKeyboardType.NumberPad:TouchScreenKeyboardType.PhonePad;
  input.lineType=InputField.LineType.SingleLine;return input;
 }
 Sprite LoginSprite(string key){
  string path="Game/Guxu/Expansion/UI/Login/"+key;if(sprites.TryGetValue(path,out var known)&&known)return known;
  var texture=Resources.Load<Texture2D>(path);if(!texture)throw new System.InvalidOperationException("Missing login slice: "+key);
  Vector4 border=key.StartsWith("input-")?new Vector4(27,26,27,26):key.StartsWith("code-")?new Vector4(31,26,31,26):Vector4.zero;
  var result=UnityEngine.Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,border);result.name="Login/"+key;return sprites[path]=result;
 }
 Image LoginImage(string key,Transform parent,float x,float y,float width,float height){
  var redesign=key=="panel"?"login-panel":key.StartsWith("input-")?"login-input":null;
  if(redesign!=null){
   var current=GuxuUiArt.Optional(EntryLoginArt+redesign,true);
   if(current){var part=Art(current,parent,x,y,width,height,false);part.name="Login Art "+key;return part;}
  }
  var replacement=key=="panel"?GuxuUiArt.Optional("ui23-panel-dark",true):key.StartsWith("input-")?GuxuUiArt.Optional("ui23-input-field",true):null;
  var image=Art(replacement??LoginSprite(key),parent,x,y,width,height,false);if(replacement)image.pixelsPerUnitMultiplier=key=="panel"?2*replacement.rect.width/512f:replacement.rect.height/height;image.name="Login Art "+key;return image;
 }
 Button LoginButton(string kind,string label,Transform parent,float x,float y,float width,float height,System.Action action,int size=26){
  bool primary=kind=="login";
  var sprite=(kind=="code"&&width<=220?Resources.Load<Sprite>(EntryCinematicArt+"login-secondary-short"):null)??GuxuUiArt.Optional(EntryLoginArt+(primary?"login-primary":"login-secondary"),true)??GuxuUiArt.Optional(primary?"ui23-button-primary":"ui23-button-secondary",true);
  var image=sprite?Art(sprite,parent,x,y,width,height,false):LoginImage(kind+"-normal",parent,x,y,width,height);image.raycastTarget=true;if(sprite)image.pixelsPerUnitMultiplier=sprite.rect.height/height;
  var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;button.transition=Selectable.Transition.ColorTint;
  GuxuUiAudio.AddButtonListener(button, ()=>action());string text=label.Length>0?label:kind=="tap"?"平台账号登录":"验证并登录";
  if(sprite||label.Length>0||kind=="tap"){
   var rendered=Txt(text,image.transform,16,0,width-32,height,size,primary?new Color(.30f,.14f,.045f):cream);
   if(kind=="tap"&&LoginAccent("login-platform-icon",image.transform,(width-rendered.preferredWidth)*.5f-30,(height-38)*.5f,38,38))
    rendered.rectTransform.anchoredPosition+=new Vector2(26,0);
  }
  return button;
 } void UpdateAccountUI(){MonitorGameEntry();if(accounts&&resendLabel&&resendButton){int remaining=accounts.ResendSeconds;resendLabel.text=remaining>0?remaining+"秒后重发":"获取验证码";resendButton.interactable=!accounts.IsBusy&&remaining==0;}}
 void DrawAccountEntry(){if(accounts&&CanPlay)SealButton("账号",view,590,165,120,45,ShowAccountPanel).name="Account Settings";}
 void ShowAccountPanel(){if(!CanPlay||busy)return;auto=false;var p=OpenModal("账号",410);
#if UNITY_EDITOR
  string status="编辑器测试，已跳过账号与实名验证";
#else
  string status="已完成本次实名认证与防沉迷检查";
#endif
  if(GuxuExperienceAccounts.Profile(accounts.SaveScope)!=null)status="本地体验账号，已跳过实名与防沉迷验证";
  else if(GuxuPhoneTestLogin.Enabled)status="真机测试账号，未进行短信与实名验证";
  Txt(accounts.DisplayName+"\n"+status,p,45,110,590,120,27,ink);SealButton("退出 / 切换账号",p,155,280,370,70,accounts.Logout);}
}
}




