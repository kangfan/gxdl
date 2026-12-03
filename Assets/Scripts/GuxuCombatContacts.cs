using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl {
// Play the hero's movement and poses around the contacts of one precomputed event.
public sealed class GuxuCombatContacts:MonoBehaviour {
 const float StepDuration=.155f;
 static readonly float[] SingleImpact={GuxuCharacterMotion.AttackImpact};
 static readonly float[] ComboImpacts={GuxuCharacterMotion.ComboImpact1,GuxuCharacterMotion.ComboImpact2,GuxuCharacterMotion.ComboImpact3};
 public bool IsPlaying {get;private set;}
 public int ImpactCount {get;private set;}
 GuxuCharacterMotion activeActor;
 Vector2 origin;
 int generation;

 public static int DamagePart(int total,int index)=>GuxuBossAnimations.DamagePart(total,index,ComboImpacts.Length);
 public void Cancel(){generation++;StopAllCoroutines();RestoreActor();}
 void OnDisable()=>Cancel();

 public IEnumerator PlayAttack(GuxuCharacterMotion actor,Image target,float speed,Action onImpact)=>
  Play(actor,target,speed,SingleImpact,_=>onImpact?.Invoke());
 public IEnumerator PlayCombo(GuxuCharacterMotion actor,Image target,float speed,Action<int> onImpact)=>
  Play(actor,target,speed,ComboImpacts,onImpact);

 IEnumerator Play(GuxuCharacterMotion actor,Image target,float speed,float[] impacts,Action<int> onImpact){
  if(IsPlaying||!actor||!target)yield break;
  var actorRect=(RectTransform)actor.transform;
  var arena=actorRect.parent;
  var targetRect=target.rectTransform;
  Vector3 targetFoot=target.TryGetComponent<GuxuEnemyMotion>(out var enemy)?enemy.GroundWorld:targetRect.TransformPoint(targetRect.rect.center);
  float gap=arena.InverseTransformPoint(targetFoot).x-arena.InverseTransformPoint(actor.FeetWorld).x;
  // Keep most of the gap clear for the two bodies; cap movement on a wide stage.
  float step=Mathf.Sign(gap)*Mathf.Min(actorRect.rect.width*.22f,Mathf.Abs(gap)*.36f);
  origin=actorRect.anchoredPosition;activeActor=actor;
  speed=Mathf.Clamp(speed,.1f,5);IsPlaying=true;ImpactCount=0;
  int ticket=++generation,nextPose=0;
  bool combo=impacts.Length>1;
  bool repeat=combo&&actor.UseHomePose;
  float swingContact=actor.UseHomePose?GuxuCharacterMotion.HomeSwingContact:combo?impacts[0]:GuxuCharacterMotion.AttackImpact;
  float firstRate=swingContact/(impacts[0]-StepDuration);
  string clip=combo&&!repeat?actor.ComboClip:actor.AttackClip;
  float clipDuration=actor.Graphic.Skeleton.Data.FindAnimation(clip).Duration;
  float lastPoseStart=repeat?impacts[impacts.Length-1]-swingContact:StepDuration;
  float returnStart=Mathf.Max(lastPoseStart+clipDuration/(repeat?1:firstRate),impacts[impacts.Length-1]);
  float completedAt=returnStart+StepDuration;
  try{
   for(float elapsed=0;;elapsed+=Time.deltaTime*speed){
    if(!CanContinue(actor,target,ticket))yield break;
    float travel=Mathf.SmoothStep(0,1,elapsed/StepDuration)*
     (1-Mathf.SmoothStep(0,1,(elapsed-returnStart)/StepDuration));
    actorRect.anchoredPosition=origin+Vector2.right*(step*travel);

    // The Home rig has one short authored swing, so repeat it for the later combo contacts.
    while(nextPose<(repeat?impacts.Length:1)&&elapsed>=(nextPose==0?StepDuration:impacts[nextPose]-swingContact)){
     actor.PlayBattleAttack(combo&&!repeat,speed*(nextPose==0?firstRate:1));
     nextPose++;
    }
    while(ImpactCount<impacts.Length&&elapsed>=impacts[ImpactCount]){
     int contact=ImpactCount++;onImpact?.Invoke(contact);
     if(!CanContinue(actor,target,ticket))yield break;
    }
    if(elapsed>=completedAt)break;
    yield return null;
   }
  }finally{if(this&&ticket==generation)RestoreActor();}
 }
 bool CanContinue(GuxuCharacterMotion actor,Image target,int ticket)=>
  this&&isActiveAndEnabled&&ticket==generation&&actor&&actor.isActiveAndEnabled&&target&&target.gameObject.activeInHierarchy;
 void RestoreActor(){
  if(activeActor){
   ((RectTransform)activeActor.transform).anchoredPosition=origin;
   if(activeActor.isActiveAndEnabled)activeActor.PlayBattleIdle();
  }
  activeActor=null;IsPlaying=false;
 }

 public static void ValidateContract(){
  for(int total=0;total<1000;total++)if(DamagePart(total,0)+DamagePart(total,1)+DamagePart(total,2)!=total)
   throw new InvalidOperationException("Combo multiplied event damage.");
  if(!(ComboImpacts[0]<ComboImpacts[1]&&ComboImpacts[1]<ComboImpacts[2]&&ComboImpacts[2]<GuxuCharacterMotion.ComboDuration))
   throw new InvalidOperationException("Combo timing order invalid.");
 }
}
}
