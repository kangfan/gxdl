using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl {
public sealed class GuxuBossMotion:GuxuEnemyMotion {
 public GuxuBossDefinition Definition {get;private set;}
 int attackCursor;

 public void Bind(GuxuBossDefinition definition,bool inTower){
  Definition=definition;Bind(definition.key,inTower,definition.Portrait());
 }
 public GuxuBossCadence NextCadence(bool heavy){
  if(heavy)return Definition.heavyCadence;
  return Definition.normalCadences[attackCursor++%Definition.normalCadences.Length];
 }
 public IEnumerator PlayBossAttack(GuxuBossCadence cadence,Image target,float speed,Action<int> onImpact){
  return Animate(target,speed,cadence.duration,cadence.impacts,onImpact,t=>{
   float p=t/cadence.duration;
   float travel=Definition.travel*Mathf.SmoothStep(0,1,p/.4f)*(1-Mathf.SmoothStep(0,1,(p-.73f)/.27f));
   if(!UsesApproach)Actor.anchoredPosition=Origin+Vector2.left*travel;
  });
 }
}
}

