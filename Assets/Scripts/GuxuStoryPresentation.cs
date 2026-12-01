using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl {
// Story state is independent from the equipment save. Cinematics never grant or consume rewards.
public partial class GxdlGame {
 public static string OpeningStoryKey=>"Guxu.FinalArt.OpeningSeen.v1"+GameRules.AccountScope;
 public static string FirstUnsealStoryKey=>"Guxu.FinalArt.FirstUnsealSeen.v1"+GameRules.AccountScope;
 public bool IsStoryPlaying=>storyController!=null;
 public bool NeedsFirstUnsealStory=>false;
 Gxdl.Modules.StoryOverlayController storyController;
 bool storySkip;
 int storyGeneration;

 public void PlayOpeningIfNeeded(){
  if(!CanPlay||IsStoryPlaying||busy||battle||modal!=null||Rules.Save.pending!=null||PlayerPrefs.GetInt(OpeningStoryKey,0)!=0)return;
  StartCoroutine(PlayStory(false));
 }
 public void ReplayOpening(){
  if(!CanPlay||IsStoryPlaying||busy||battle)return;
  CloseModal();StartCoroutine(PlayStory(false));
 }
 public void SkipStory(){if(IsStoryPlaying)storySkip=true;}
 public IEnumerator PlayFirstUnsealStory(){yield break;}

 IEnumerator PlayStory(bool firstSeal,Action<Gxdl.Modules.StoryOverlayController> onCompleted=null){
  if(IsStoryPlaying)yield break;
  GuxuStoryData.ValidateTimeline(firstSeal);
  string completionKey=firstSeal?FirstUnsealStoryKey:OpeningStoryKey;
  int version=screenVersion,lastTick=Time.frameCount;
  bool priorBusy=busy,keepCurtain=false;
  busy=true;auto=false;storySkip=false;
  var shots=firstSeal?GuxuStoryData.FirstSeal:GuxuStoryData.Opening;
  var controller=Gxdl.Modules.StoryOverlayController.Create(root);
  if(controller==null||!controller.View||!controller.View.Incoming||!controller.View.RootFade){
   if(controller)Destroy(controller.gameObject);busy=priorBusy;yield break;
  }
  storyController=controller;
  var overlay=controller.transform as RectTransform;
  // The prefab owns its stretched layout; the legacy fitter collapses its zero sizeDelta.
  // Independent lifetime guard also cleans up when a caller stops all game coroutines.
  var lifetime=overlay.gameObject.AddComponent<GuxuStoryLifetime>();
  lifetime.Bind(
   ()=>this&&isActiveAndEnabled&&version==screenVersion&&controller==storyController&&Time.frameCount-lastTick<=3,
   ()=>{if(controller!=storyController)return;storyController=null;storySkip=false;if(version==screenVersion)busy=priorBusy;});
  try{
   controller.Prepare(shots,SkipStory);
   controller.View.SetHeader(firstSeal?"遗宝初现":"序章 · 遗石初鸣");
   var tick=controller.Play(
    ()=>storySkip||version!=screenVersion||!overlay||controller!=storyController,
    !firstSeal,onCompleted!=null);
   while(tick.MoveNext()){lastTick=Time.frameCount;yield return tick.Current;}
   bool accepted=version==screenVersion&&overlay&&controller==storyController&&(storySkip||!controller.IsPlaying);
   if(accepted){
    PlayerPrefs.SetInt(completionKey,1);PlayerPrefs.Save();
    keepCurtain=onCompleted!=null&&!storySkip;
    onCompleted?.Invoke(keepCurtain?controller:null);
   }
  }finally{
   if(controller&&keepCurtain)lifetime.enabled=false;
   else if(controller){controller.gameObject.SetActive(false);Destroy(controller.gameObject);}
   if(controller==storyController){storyController=null;storySkip=false;if(version==screenVersion)busy=priorBusy;}
  }
 }
}

public static class GuxuStoryData {
 public sealed class Shot {
  public readonly string atlas,title,speaker,subtitle;
  public readonly int cell,motion;
  public readonly float duration, dissolve;
  public readonly Vector3 cameraFrom,cameraTo;
  public readonly Vector2 focus;
  public Shot(string a,int c,float d,string t,string s,string body,int m=0,Vector3? from=null,Vector3? to=null,Vector2? light=null,float dissolve=.65f){
   atlas=a;cell=c;duration=d;title=t;speaker=s;subtitle=body;motion=m;this.dissolve=dissolve;
   cameraFrom=from??new Vector3(-16,12,1.06f);cameraTo=to??new Vector3(16,-15,1.13f);focus=light??new Vector2(.5f,.44f);
  }
 }
 public static readonly Shot[] Opening={
  new Shot("entry-opening-city",-1,3.8f,"云上仙城","旁白","很久以前，这片大陆的城池，建在云上。",0,new Vector3(0,-33,1.10f),new Vector3(-11,14,1.16f)),
  new Shot("entry-r02-gate",-1,3.5f,"天门魔潮","旁白","人们推开天门，等来的却是无尽魔潮。",1,new Vector3(10,-12,1.08f),new Vector3(-28,29,1.18f),new Vector2(.508f,.570f),.36f),
  new Shot("entry-r02-fall",-1,4.0f,"崩落封石","旁白","仙宫坠落，传承断绝。万千遗宝，封入古石。",2,new Vector3(-17,38,1.16f),new Vector3(-40,-28,1.11f),new Vector2(.731f,.365f),.44f),
  new Shot("entry-r02-arrival",-1,4.2f,"千年之后","旁白","千年之后，一位寻墟者，踏入了这片遗址。",3,new Vector3(12,-28,1.15f),new Vector3(-10,16,1.08f),new Vector2(.458f,.445f),.98f),
  new Shot("entry-r02-letter",-1,4.7f,"青崖留信","青崖 · 留信","若我未归，便去沉剑遗庭。\n试着解开古石的封印，那是我留下的线索。",4,new Vector3(-54,0,1.05f),new Vector3(-64,9,1.10f),new Vector2(.849f,.570f),.60f),
  new Shot("opening-seeker",1,4.6f,"阿篆苏醒","阿篆 / 寻墟者","阿篆：总算有人来了。你师父青崖呢？\n寻墟者：我来找他。",5,new Vector3(30,4,1.10f),new Vector3(-29,3,1.12f),dissolve:.52f),
  new Shot("entry-opening-sealed-stone",-1,5.2f,"遗石初鸣","阿篆","这是他留给你的古石。\n贴上符咒，试着解开他留下的秘密吧。",6,new Vector3(14,-12,1.07f),new Vector3(-10,22,1.17f),new Vector2(.738f,.615f),.82f)
 };
 public static readonly Shot[] FirstSeal={
  new Shot("opening-seeker",2,1.5f,"贴符破封","","符文亮起，飞剑沿石面运行。",4),
  new Shot("first-seal",0,2,"石壳裂开","","古石崩裂，青光涌出。",2),
  new Shot("first-seal",1,1.5f,"遗宝显现","","一柄带着旧剑鸣的断剑缓缓升起。",3),
  new Shot("first-seal",2,1.5f,"记忆闪回","师父 · 残留声音","别来归墟……门还没有——",3),
  new Shot("opening-seeker",3,1.5f,"确认遗宝","主角 / 阿篆","主角：这是师父的剑。\n阿篆：他从不离身的……怎么会被封在这里？"),
  new Shot("first-seal",3,2,"守剑傀儡苏醒","阿篆","退后！先做准备，它还能伤人！",1)
 };
 static string ResourcePath(string name)=>"Game/Guxu/Final/Story/"+name;
 public static IEnumerable<string> OpeningResourcePaths(){
  var loaded=new HashSet<string>();
  foreach(var shot in Opening)if(loaded.Add(shot.atlas))yield return ResourcePath(shot.atlas);
 }
 public static Texture2D Texture(string name){
  var texture=Resources.Load<Texture2D>(ResourcePath(name));
  if(!texture)throw new InvalidOperationException("Missing story art: "+name);
  return texture;
 }
 public static Rect Cell(int index,int width,int height){
  if(index<0||index>3||width<4||height<4)throw new ArgumentOutOfRangeException(nameof(index));
  // Half-pixel inset prevents bilinear sampling from bleeding into the adjacent scene.
  float x=(index%2)*.5f,y=(1-index/2)*.5f;
  return new Rect(x+.5f/width,y+.5f/height,.5f-1f/width,.5f-1f/height);
 }
 public static Rect ShotUv(Shot shot, Texture texture)=>shot.cell<0?new Rect(0,0,1,1):Cell(shot.cell,texture.width,texture.height);
 public static Vector3 CameraPose(Shot shot,float elapsed){
  float p=Mathf.Clamp01(elapsed/shot.duration),ease=Mathf.SmoothStep(0,1,p);
  switch(shot.motion){
   case 1:ease=Mathf.Pow(p,1.8f);break;
   case 2:ease=1-Mathf.Pow(1-p,2.2f);break;
   case 3:ease=Mathf.SmoothStep(0,1,(p-.12f)/.88f);break;
   case 4:ease=Mathf.SmoothStep(0,1,(p-.25f)/.48f);break;
   case 5:ease=Mathf.SmoothStep(0,1,(p-.34f)/.50f);break;
   case 6:ease=Mathf.SmoothStep(0,1,p/.66f);break;
  }
  var pose=Vector3.Lerp(shot.cameraFrom,shot.cameraTo,ease);
  if(shot.motion==0)pose.y+=Mathf.Sin(p*Mathf.PI)*7;
  if(shot.motion==2){float shake=Mathf.Exp(-elapsed*5f)*2.5f;pose.x+=Mathf.Sin(elapsed*31)*shake;pose.y+=Mathf.Cos(elapsed*29)*shake;}
  return pose;
 }
 public static void Validate(){
  ValidateTimeline(false);ValidateTimeline(true);
 }
 public static void ValidateTimeline(bool firstSeal)=>ValidateShots(firstSeal?FirstSeal:Opening,firstSeal?10:30);
 static void ValidateShots(Shot[] shots,float expected){
  float total=0;
  foreach(var shot in shots){
   if(shot.duration<=0||shot.dissolve<=0||shot.dissolve>=shot.duration||shot.cell< -1||shot.cell>3||string.IsNullOrEmpty(shot.subtitle))throw new InvalidOperationException("Invalid story shot.");
   var texture=Texture(shot.atlas);
   int minWidth=shot.cell<0?720:1024,minHeight=shot.cell<0?1280:1536;
   if(texture.width<minWidth||texture.height<minHeight)throw new InvalidOperationException("Story art resolution too small: "+shot.atlas);
   total+=shot.duration;
  }
  if(Mathf.Abs(total-expected)>.001f)throw new InvalidOperationException("Story timeline duration drifted.");
 }
}

public sealed class GuxuStoryLifetime : MonoBehaviour {
 Func<bool> valid;Action cancel;
 public void Bind(Func<bool> isValid,Action onCancel){valid=isValid;cancel=onCancel;}
 void Update(){
  if(valid==null||valid())return;
  var callback=cancel;valid=null;cancel=null;callback?.Invoke();gameObject.SetActive(false);Destroy(gameObject);
 }
}
}


