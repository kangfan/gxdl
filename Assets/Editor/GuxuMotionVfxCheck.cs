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
using UnityEngine.UI;
public static class GuxuMotionVfxCheck {
 static readonly List<string> notes=new List<string>();static int assertions,peak;static bool running,cinematic;static string reportName="motion-technical",reportRoot="Reference/MotionVfx20261111/technical/";
 const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
 [MenuItem("GXDL/QA/Motion Technical")]
 public static void Begin()=>Start(Check(),"motion-technical");
 [MenuItem("GXDL/QA/Motion Contact HUD")]
 public static void BeginContact()=>Start(ContactCheck(),"motion-contact-hud");
 [MenuItem("GXDL/QA/Cinematic Technical")]
 public static void BeginCinematic()=>Start(Check(),"cinematic-technical",true);
 [MenuItem("GXDL/QA/Cinematic Contact HUD")]
 public static void BeginCinematicContact()=>Start(ContactCheck(),"cinematic-contact-hud",true);
 static void Start(IEnumerator check,string report,bool useCinematic=false){if(running||!Application.isPlaying||!GxdlGame.Instance.CanPlay)throw new Exception("Start offline preview first");if(useCinematic)GuxuUI23Review.BeginCinematic();else GuxuUI23Review.BeginMotion();cinematic=useCinematic;reportRoot=useCinematic?"Reference/MotionVfxCinematic20261111/technical/":"Reference/MotionVfx20261111/technical/";notes.Clear();assertions=peak=0;reportName=report;running=true;new GameObject("Motion Technical Runner").AddComponent<GuxuAccountCheckRunner>().StartCoroutine(Guard(check));}
 static void Require(bool ok,string message){assertions++;if(!ok)throw new Exception(message);notes.Add("PASS "+message);}
 static IEnumerator Guard(IEnumerator routine){float capture=Time.captureDeltaTime;var stack=new Stack<IEnumerator>();stack.Push(routine);bool pass=false,restored=false;try{while(stack.Count>0){bool more;object value=null;try{more=stack.Peek().MoveNext();if(more)value=stack.Peek().Current;}catch(Exception e){notes.Add("FAIL "+e);Debug.LogException(e);yield break;}if(!more){(stack.Pop() as IDisposable)?.Dispose();continue;}if(value is IEnumerator child)stack.Push(child);else yield return value;}pass=true;}finally{Time.captureDeltaTime=capture;while(stack.Count>0)(stack.Pop() as IDisposable)?.Dispose();try{GuxuUI23Review.End();restored=true;}catch(Exception e){notes.Add("RESTORE ERROR "+e);Debug.LogException(e);}running=false;string report=DateTime.UtcNow.ToString("O")+" "+(pass&&restored?"PASS":"FAIL")+" "+assertions+" assertions\nSession: "+GuxuUI23Review.ActiveOutput+"\nPeak actual particles sampled: "+peak+"\nRestore verified: "+restored+"\n"+string.Join("\n",notes);File.WriteAllText(GuxuUI23Review.ActiveOutput+"/"+reportName+".txt",report);File.WriteAllText(reportRoot+reportName+".txt",report);}}
 static IEnumerator Action(string action,string name="",string scenario="",int height=1334)=>GuxuUI23Review.Run(new GuxuUI23Review.Command{action=action,name=name,scenario=scenario,height=height});
 static IEnumerator Pointer(string name)=>(IEnumerator)typeof(GuxuIterationCheck).GetMethod("Click",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{name,0});
 static T Find<T>() where T:UnityEngine.Object=>UnityEngine.Object.FindObjectOfType<T>();
 static GuxuParticleFx[] AllParticles()=>UnityEngine.Object.FindObjectsOfType<GuxuParticleFx>(true);
 static void SamplePeak(){peak=Math.Max(peak,AllParticles().Where(p=>p.System).Sum(p=>p.System.particleCount));}
 static IEnumerator ContactCheck(){
  yield return Action("scenario",scenario:"finalboss");yield return Action("size",height:1334);var game=GxdlGame.Instance;game.StartBattle();yield return null;
  int initialShield=game.DisplayedEnemyShield;bool consistent=true,changed=false,sawContact=false;double end=Time.realtimeSinceStartupAsDouble+4;
  var hud=Find<Gxdl.Modules.BattleHudView>();Require(hud&&hud.IsComplete,"finalboss uses shared battle HUD");
  var left=GameObject.Find("Player Shield Value").GetComponent<Text>();var right=GameObject.Find("Enemy Shield Value").GetComponent<Text>();
  var bar=GameObject.Find("Enemy Shield Bar").GetComponent<Image>();
  while(Time.realtimeSinceStartupAsDouble<end){
   yield return new WaitForEndOfFrame();
   consistent&=left.text=="护盾 "+game.DisplayedPlayerShield&&right.text=="护盾 "+game.DisplayedEnemyShield;
   consistent&=Mathf.Abs(bar.fillAmount-Mathf.Clamp01((float)game.DisplayedEnemyShield/game.ActiveBattle.Enemy.hp))<.01f;
   changed|=game.DisplayedEnemyShield!=initialShield;var combo=Find<GuxuCombatContacts>();sawContact|=combo&&combo.ImpactCount>0;SamplePeak();yield return null;
  }
  Require(initialShield>0&&changed,"real finalboss battle consumed shield at a visible event contact");Require(sawContact,"actual hero combo contacts occurred");Require(consistent,"every sampled contact keeps shield bar and text on the displayed event snapshot");Require(AllParticles().Length==0,"battle shields display without particles");yield return Action("inspect");
  game.Home();yield return null;Require(!Find<GuxuCombatContacts>(),"exiting actual combat removes contact sequencer");
 }
 static IEnumerator Check(){
  var game=GxdlGame.Instance;
  foreach(string key in new[]{"particle-cloud","particle-wisp"}){string path="Assets/Resources/Game/Guxu/Vfx/"+key+".png";var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);Require(texture&&texture.width<=256&&texture.height<=128,"bounded production texture "+key);Require(!importer.mipmapEnabled&&importer.alphaIsTransparency&&importer.wrapMode==TextureWrapMode.Clamp&&importer.GetDefaultPlatformTextureSettings().maxTextureSize==256,"particle alpha/clamp/256 importer "+key);}
  GuxuCombatContacts.ValidateContract();GuxuCharacterMotion.ValidateContract();Require(true,"existing Spine continuity/cloth/feet and exact combo damage contracts");
  if(cinematic){var data=JsonUtility.FromJson<GuxuCastFrames.Data>(Resources.Load<TextAsset>(GuxuCastFrames.ResourcePath).text);Require(data.frames.Length>=16&&data.releaseFrame>=0&&data.releaseFrame<data.frames.Length,"approved original-character pose archive intact");foreach(var f in data.frames){var texture=Resources.Load<Texture2D>(f.key);var importer=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/"+f.key+".png");Require(texture&&texture.width==512&&texture.height==768&&importer.GetDefaultPlatformTextureSettings().maxTextureSize==1024,"native512x768 action frame preserved outside particle256 rule: "+f.key);Require(new[]{f.palm,f.leftFoot,f.rightFoot}.All(a=>a.Length==2&&a.All(v=>v>=0&&v<=1)),"actual normalized frame anchors "+f.key);}}
  var anchors=JsonConvert.DeserializeObject<Dictionary<string,float[]>>(Resources.Load<TextAsset>("Game/Guxu/Vfx/FootAnchors").text);Require(anchors.Count==5&&anchors.All(p=>p.Value.Length==2&&p.Value.All(v=>v>=0&&v<=1)),"5 static alpha foot anchors in bounds");
  foreach(var boss in GuxuBossAnimations.All){GuxuBossAnimations.Validate(boss);foreach(var cadence in boss.normalCadences.Concat(new[]{boss.heavyCadence}))Require(Enumerable.Range(0,cadence.impacts.Length).Sum(i=>GuxuBossAnimations.DamagePart(997,i,cadence.impacts.Length))==997,boss.key+" exact precomputed amount partition");}
  foreach(int height in new[]{1334,1624}){
   yield return Action("scenario",scenario:"ordinary-unseal");yield return Action("size",height:height);yield return new WaitForSeconds(.15f);Require(AllParticles().Length==0,"Home has no foot cloud systems at "+height);SamplePeak();yield return Action("inspect");
  }
  yield return Action("size",height:1334);
  if(cinematic){var source=Find<GuxuCharacterMotion>();source.PlayUnseal();yield return new WaitForSeconds(.2f);Require(source.AnimationSource=="whole-character-frames"&&!source.Graphic.gameObject.activeSelf,"cast owns visible frame renderer before interruption");source.PlayAttack();yield return null;Require(source.AnimationSource=="Spine"&&source.CurrentClip=="attack"&&source.Graphic.gameObject.activeSelf,"attack interruption replaces frames with active Spine");source.PlayUnseal();yield return new WaitForSeconds(.2f);source.PlayLibraryAction("library_idle",1,true);yield return null;Require(source.AnimationSource=="Spine"&&source.CurrentClip=="library_idle"&&source.Graphic.gameObject.activeSelf,"library interruption replaces frames with active Spine");source.ResetPose();}
  foreach(string mode in new[]{"ordinary-unseal","first-unseal"}){
   yield return Action("scenario",scenario:mode);var r=game.Rules;int tokens=r.Save.peaches;var animation=Find<GuxuAnimation>();yield return Pointer("Unseal");string pending=JsonConvert.SerializeObject(r.Save.pending);game.Chop();Require(r.Save.peaches==tokens-1&&pending==JsonConvert.SerializeObject(r.Save.pending),mode+" duplicate press does not double charge/drop");
   bool visible=true,sawFrames=false;var indices=new HashSet<int>();double deadline=Time.realtimeSinceStartupAsDouble+5;while(animation&&animation.RuneContactAt<0&&Time.realtimeSinceStartupAsDouble<deadline){visible&=animation.StoneVisible;var source=Find<GuxuCharacterMotion>();if(source.AnimationSource=="whole-character-frames"){sawFrames=true;indices.Add(source.CurrentFrame);}SamplePeak();yield return null;}
   if(cinematic)Require(sawFrames&&indices.Count>=8,"actual visible whole-character frames and frame metadata through "+mode);
   Require(animation&&visible&&animation.ReleaseAt>=0&&animation.RuneContactAt>animation.ReleaseAt,mode+" stone stays visible through real casting and flight");Require(Mathf.Abs(animation.RuneContactAt-animation.FractureAt)<=.0001f,mode+" same-frame rune contact/fracture timestamp");Require(UnityEngine.Object.FindObjectsOfType<GuxuStoneShard>().Length>0&&!animation.StoneVisible,mode+" actual fragments replace whole stone at impact");
   game.SkipCurrentUnseal();deadline=Time.realtimeSinceStartupAsDouble+5;while(animation&&animation.IsPlaying&&Time.realtimeSinceStartupAsDouble<deadline)yield return null;Require(!animation||!animation.IsPlaying,"ordinary recovery completes before unlock");Require(r.Save.peaches==tokens-1&&r.Save.pending!=null,mode+" reveal preserves one pending real drop");if(mode=="first-unseal")Require(PlayerPrefs.GetInt(GxdlGame.FirstUnsealStoryKey)==1,"ordinary completion records one-time first weapon policy");
   yield return Action("inspect");
  }
  foreach(float cancelAt in new[]{.12f,.82f,1.20f}){
   yield return Action("scenario",scenario:"ordinary-unseal");yield return Pointer("Unseal");yield return new WaitForSeconds(cancelAt);string pending=JsonConvert.SerializeObject(game.Rules.Save.pending);int tokens=game.Rules.Save.peaches;game.Home();yield return null;yield return null;Require(AllParticles().Length==0&&UnityEngine.Object.FindObjectsOfType<GuxuStoneShard>(true).Length==0,"page cancel cleans transient native particles/shards at "+cancelAt);Require(game.Rules.Save.peaches==tokens&&JsonConvert.SerializeObject(game.Rules.Save.pending)==pending,"cancel preserves already-paid pending drop at "+cancelAt);}
  yield return Action("scenario",scenario:"finalboss");game.StartBattle();game.StopAllCoroutines();yield return null;
  var actor=Find<GuxuCharacterMotion>();var sequence=Find<GuxuCombatContacts>();var bossMotion=Find<GuxuBossMotion>();var foe=bossMotion.GetComponent<Image>();
  foreach(float speed in new[]{1f,2f}){
   var hits=new List<int>();var times=new List<float>();float start=Time.time;sequence.StartCoroutine(sequence.PlayCombo(actor,foe,speed,i=>{hits.Add(i);times.Add((Time.time-start)*speed);}));double deadline=Time.realtimeSinceStartupAsDouble+5;
   while(sequence.IsPlaying&&Time.realtimeSinceStartupAsDouble<deadline){SamplePeak();yield return null;}
   Require(hits.SequenceEqual(new[]{0,1,2}),"exact ordered combo contacts x"+speed);Require(times.Zip(new[]{.6f,1.6f,2.67f},(a,b)=>Mathf.Abs(a-b)<.13f).All(ok=>ok),"Spine/contact clock x"+speed);Require(!sequence.IsPlaying&&AllParticles().Length==0,"combo clock finishes without leaving visual effects x"+speed);
  }
  var slowHits=new List<int>();var slowFrames=new List<int>();float previousDelta=Time.captureDeltaTime,previousMaximum=Time.maximumDeltaTime;try{Time.maximumDeltaTime=2.5f;Time.captureDeltaTime=2.4f;sequence.StartCoroutine(sequence.PlayCombo(actor,foe,1,i=>{slowHits.Add(i);slowFrames.Add(Time.frameCount);}));for(int i=0;i<5&&sequence.IsPlaying;i++)yield return null;}finally{Time.captureDeltaTime=previousDelta;Time.maximumDeltaTime=previousMaximum;}
  Require(slowHits.SequenceEqual(new[]{0,1,2})&&slowFrames[0]==slowFrames[1],"fixed-step synthetic slow frame crosses two markers once, then flushes third once (not realtime performance)");
  int cancelled=0;sequence.StartCoroutine(sequence.PlayCombo(actor,foe,1,i=>cancelled++));yield return new WaitForSeconds(.8f);sequence.Cancel();actor.ResetPose();yield return new WaitForSeconds(.5f);Require(cancelled==1&&!sequence.IsPlaying,"combo cancellation prevents delayed contacts");
  foreach(string scenario in new[]{"finalboss","motion-poison"}){
   yield return Action("scenario",scenario:scenario);game.StartBattle();game.StopAllCoroutines();yield return null;bossMotion=Find<GuxuBossMotion>();actor=Find<GuxuCharacterMotion>();var target=actor.GetComponent<Image>();var contacts=new List<int>();var cadence=bossMotion.Definition.heavyCadence;yield return bossMotion.PlayBossAttack(cadence,target,2,i=>contacts.Add(i));Require(contacts.SequenceEqual(Enumerable.Range(0,cadence.impacts.Length)),scenario+" heavy attack exact ordered markers");Require(!bossMotion.IsAttacking&&AllParticles().Length==0,"Boss returns idle without particles "+scenario);SamplePeak();yield return Action("inspect");
  }
  var scene=GameObject.Find("Battle Arena").transform.parent;Require(scene.GetComponentsInChildren<ParticleSystem>(true).Length==0,"no combat emitters before result");
  typeof(GxdlGame).GetMethod("ShowBattleResult",Private).Invoke(game,new object[]{game.ActiveBattle,new GuxuReward(),false});yield return null;yield return new WaitForSeconds(.25f);Require(scene.GetComponentsInChildren<ParticleSystem>(true).Length==0,"result has no battle particles");yield return Action("inspect");
  game.Home();yield return null;yield return new WaitForSeconds(.3f);Require(AllParticles().Length==0,"reentry returns without foot clouds or accumulated transient systems");SamplePeak();
 }
}

