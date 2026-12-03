using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl {
[RequireComponent(typeof(Image))]
public class GuxuEnemyMotion:MonoBehaviour {
 static readonly float[] NormalContact={.44f};
 static readonly float[] TowerBossContact={.57f};
 public string Identity {get;private set;}
 public string AttackName=>poses.name;
 public string State {get;private set;}="idle";
 public string MotionPhase {get;private set;}="idle";
 public bool IsAttacking=>State=="attack";
 public int FrameIndex=>PoseIndex;
 public string PoseAtlas {get;private set;}
 public int PoseIndex {get;private set;}
 public float AttackTime {get;private set;}
 public int SpriteChanges {get;private set;}
 public int ImpactCount {get;private set;}
 public string CurrentAttack=>IsAttacking?poses.name:string.Empty;
 public Vector3 GroundWorld=>visual.GroundWorld;
 public Vector3 HeadWorld=>visual.HeadWorld;
 protected Image Body {get;private set;}
 protected RectTransform Actor {get;private set;}
 protected Vector2 Origin {get;private set;}
 protected bool UsesApproach=>poses.approachDistance>0;
 GuxuEnemyPoseSet poses;
 GuxuEnemyPoseGraphic visual;
 Color baseColor;
 float idleStart,hitStart,hitDuration;
 int generation;

 public void Bind(string identity,bool inTower,Sprite portrait=null){
  Identity=identity;poses=GuxuEnemyPoses.Find(identity,inTower);
  if(!poses.Load())throw new InvalidOperationException("Incomplete creature pose set: "+identity);
  Body=GetComponent<Image>();
  if(portrait){Body.sprite=portrait;Body.color=Color.white;}
  Actor=Body.rectTransform;Origin=Actor.anchoredPosition;baseColor=Body.color;
  visual=new GuxuEnemyPoseGraphic(Body,poses,identity);poses.Retain();
  idleStart=Time.time;ShowPose(poses.idle,0);
 }
 void ShowPose(GuxuPoseAtlas atlas,int index){
  if(PoseAtlas!=atlas.texture||PoseIndex!=index)SpriteChanges++;
  visual.Show(atlas,index);PoseAtlas=atlas.texture;PoseIndex=index;
 }
 void LateUpdate(){
  if(visual==null||IsAttacking)return;
  if(State=="defeated"){visual.SyncColor();return;}
  float hit=hitDuration>0?Mathf.Clamp01((Time.time-hitStart)/hitDuration):1;
  State=hit<1?"hit":"idle";
  Actor.anchoredPosition=Origin+Vector2.right*(11*Mathf.Sin(hit*Mathf.PI));
  float cycle=Mathf.Repeat((Time.time-idleStart)/poses.idleDuration,1);
  ShowPose(poses.idle,Mathf.Min(poses.idle.Count-1,Mathf.FloorToInt(cycle*poses.idle.Count)));
 }
 public void Hit(float speed=1){
  if(State=="defeated")return;
  hitStart=Time.time;hitDuration=.20f/Mathf.Max(.1f,speed);
 }
 public void Defeat(){Cancel();State="defeated";}
 public virtual void Cancel(){visual?.BlendTransition(1);ResetPose();}
 void ResetPose(){
  generation++;
  if(visual==null)return;
  Actor.anchoredPosition=Origin;Body.color=baseColor;hitDuration=0;
  idleStart=Time.time;ShowPose(poses.idle,0);State="idle";MotionPhase="idle";
 }
 protected virtual void OnDisable()=>Cancel();
 void OnDestroy(){if(visual!=null)poses.Release();}
 public IEnumerator PlayAttack(Image target,float speed,bool heavy,Action<int> onImpact){
  var contacts=heavy?TowerBossContact:NormalContact;
  return Animate(target,speed,heavy?.90f:.76f,contacts,onImpact);
 }
 protected IEnumerator Animate(Image target,float speed,float duration,float[] impacts,Action<int> contact,Action<float> sample=null){
  if(!this||!isActiveAndEnabled||!target||!target.gameObject.activeInHierarchy)yield break;
  if(poses.entryBlend>0)visual.BeginTransition(poses.idle.Frame(0));
  ResetPose();int ticket=generation;
  State="attack";ImpactCount=0;AttackTime=0;
  const float returnTime=.155f;
  float travelTime=Mathf.Min(.155f,impacts[0]*.34f);
  float plantedAt=travelTime+Mathf.Min(.03f,impacts[0]*.06f);
  bool moving=UsesApproach;
  float returnEnd=duration+(moving?returnTime:0);
  Vector2 distance=Vector2.zero;
  if(moving){
   var arena=Actor.parent;
   var targetPoint=arena.InverseTransformPoint(target.rectTransform.TransformPoint(target.rectTransform.rect.center));
   var enemyPoint=arena.InverseTransformPoint(GroundWorld);
   float separation=targetPoint.x-enemyPoint.x;
   distance=Vector2.right*Mathf.Sign(separation)*Mathf.Min(poses.approachDistance,Mathf.Abs(separation)*.34f);
  }
  var frames=GuxuPoseTimeline.AttackTimes(poses.attack,poses.contactFrame,duration,impacts,moving?plantedAt:0);
  try{
   for(float elapsed=0;;elapsed+=Time.deltaTime*speed){
    if(!this||!isActiveAndEnabled||ticket!=generation||!target||!target.gameObject.activeInHierarchy)yield break;
    float t=Mathf.Min(elapsed,returnEnd);
    if(ImpactCount<impacts.Length)t=Mathf.Min(t,impacts[ImpactCount]);
    if(moving){
     float progress=Mathf.SmoothStep(0,1,t/travelTime)*(1-Mathf.SmoothStep(0,1,(t-duration)/returnTime));
     Actor.anchoredPosition=Origin+distance*progress;
     MotionPhase=t<travelTime?"approach":t<plantedAt?"plant":t<duration?"strike":"return";
    }else MotionPhase="strike";
    AttackTime=Mathf.Min(t,duration);ShowPose(poses.attack,GuxuPoseTimeline.FrameAt(frames,AttackTime));
    if(poses.entryBlend>0)visual.BlendTransition(t/poses.entryBlend);
    sample?.Invoke(AttackTime);
    if(ImpactCount<impacts.Length&&t>=impacts[ImpactCount]){
     int marker=ImpactCount++;contact?.Invoke(marker);
    }
    if(t>=returnEnd)break;
    yield return null;
   }
  }finally{if(this&&ticket==generation)Cancel();}
 }
}
}

