using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace Gxdl {
[Serializable] public sealed class GuxuBossCadence {
 public float duration;
 public float[] impacts;
}

[Serializable] public sealed class GuxuBossDefinition {
 public string key,name,portrait,theme,effect;
 public float travel;
 public float[] tint;
 public GuxuBossCadence[] normalCadences;
 public GuxuBossCadence heavyCadence;
 [JsonIgnore] public Color Color=>new Color(tint[0],tint[1],tint[2],1);
 [JsonIgnore] Sprite portraitSprite;
 public Sprite Portrait(){
  if(!portraitSprite){
   var texture=Resources.Load<Texture2D>(portrait);
   if(!texture)throw new InvalidOperationException("Missing boss portrait: "+portrait);
   portraitSprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
   portraitSprite.name=key+"/portrait";
  }
  return portraitSprite;
 }
}

public static class GuxuBossAnimations {
 static Dictionary<string,GuxuBossDefinition> bosses;
 public static IEnumerable<GuxuBossDefinition> All {get{Load();return bosses.Values;}}
 static void Load(){
  if(bosses!=null)return;
  var file=Resources.Load<TextAsset>("Game/Guxu/BossAnimations");
  if(!file)throw new InvalidOperationException("Missing BossAnimations.json");
  var loaded=new Dictionary<string,GuxuBossDefinition>();
  foreach(var boss in JsonConvert.DeserializeObject<GuxuBossDefinition[]>(file.text)){
   Validate(boss);loaded.Add(boss.key,boss);
  }
  bosses=loaded;
 }
 public static GuxuBossDefinition Find(string key){Load();return key!=null&&bosses.TryGetValue(key,out var boss)?boss:null;}
 public static int DamagePart(int total,int index,int count){
  if(total<0||count<1||index<0||index>=count)throw new ArgumentOutOfRangeException();
  int part=total/count;return index==count-1?total-part*(count-1):part;
 }
 public static void Validate(GuxuBossDefinition boss){
  if(boss==null||string.IsNullOrEmpty(boss.key)||string.IsNullOrEmpty(boss.portrait)||
   boss.tint?.Length!=3||boss.normalCadences==null||boss.normalCadences.Length==0)
   throw new InvalidOperationException("Invalid boss definition");
  foreach(var cadence in boss.normalCadences)ValidateCadence(cadence);
  ValidateCadence(boss.heavyCadence);
 }
 static void ValidateCadence(GuxuBossCadence cadence){
  if(cadence==null||!(cadence.duration>0)||float.IsInfinity(cadence.duration)||cadence.impacts==null||cadence.impacts.Length==0)
   throw new InvalidOperationException("Invalid boss contact cadence");
  float previous=0;
  foreach(float impact in cadence.impacts){
   if(!(impact>previous&&impact<cadence.duration))throw new InvalidOperationException("Invalid boss contact time");
   previous=impact;
  }
 }
}
}
