using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl {
[Serializable]
public sealed class GuxuPoseAtlas {
 public string texture, continuationTexture;
 public string[] extraTextures;
 public float[] ground;
 public float scale;
 public int[] frames;
 public float[] frameTimes;
 [JsonIgnore] Sprite[] sprites;
 int owners;

 public bool Load(){
  if(sprites!=null)return true;
  var paths=new List<string>{texture,continuationTexture};
  if(extraTextures!=null)paths.AddRange(extraTextures);
  var atlases=paths.ConvertAll(Resources.Load<Texture2D>).ToArray();
  if(Array.Exists(atlases,atlas=>!atlas||atlas.width!=720||atlas.height!=1280)||ground?.Length!=2||scale<=0)return false;
  int count=atlases.Length*6;
  if(frames?.Length!=count||new HashSet<int>(frames).Count!=count||Array.Exists(frames,frame=>frame<0||frame>=count))return false;
  if(frameTimes!=null){
   if(frameTimes.Length!=count||frameTimes[0]!=0)return false;
   for(int i=1;i<count;i++)if(!(frameTimes[i]>frameTimes[i-1])||float.IsInfinity(frameTimes[i]))return false;
  }
  sprites=new Sprite[frames.Length];
  for(int i=0;i<frames.Length;i++){
   int cell=frames[i]%6;
   var atlas=atlases[frames[i]/6];
   sprites[i]=Sprite.Create(atlas,new Rect(cell%2*360,atlas.height-(cell/2*427+426),360,426),
    Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
   sprites[i].name=texture+"/pose-"+i;
  }
  return true;
 }
 public Sprite Frame(int index)=>sprites[index];
 public int Count=>frames.Length;
 public void Retain()=>owners++;
 public void Release(){
  if(--owners!=0)return;
  foreach(var sprite in sprites)UnityEngine.Object.Destroy(sprite);
  sprites=null;
 }
}

[Serializable]
public sealed class GuxuEnemyPoseSet {
 public string name;
 public float[] sourceGround;
 public GuxuPoseAtlas idle, attack;
 public int contactFrame;
 public float entryBlend;
 public float approachDistance;
 public float idleDuration=1.8f;
 public bool Load()=>!string.IsNullOrEmpty(name)&&sourceGround?.Length==2&&idleDuration>0&&
  idle!=null&&idle.Load()&&attack!=null&&attack.Load()&&contactFrame>0&&contactFrame<attack.Count-1;
 public void Retain(){idle.Retain();attack.Retain();}
 public void Release(){idle.Release();attack.Release();}
}

public static class GuxuEnemyPoses {
 static Dictionary<string,GuxuEnemyPoseSet> expedition,tower;
 static Dictionary<string,float[]> headAnchors;
 public static GuxuEnemyPoseSet Find(string key,bool inTower=false){
  var definitions=inTower?(tower??(tower=LoadCatalog("EnemySingleAttack"))):
   (expedition??(expedition=LoadCatalog("StableEnemyAttacks")));
  if(!definitions.TryGetValue(key,out var poses))throw new InvalidOperationException("Missing enemy poses: "+key);
  return poses;
 }
 static Dictionary<string,GuxuEnemyPoseSet> LoadCatalog(string folder){
  var config=Resources.Load<TextAsset>("Game/Guxu/Expansion/"+folder+"/PoseSets");
  if(!config)throw new InvalidOperationException("Missing enemy pose catalog: "+folder);
  return JsonConvert.DeserializeObject<Dictionary<string,GuxuEnemyPoseSet>>(config.text);
 }
 internal static Vector2 HeadPosition(string key,GuxuPoseAtlas idle){
  if(headAnchors==null){
   var config=Resources.Load<TextAsset>("Game/Guxu/Expansion/CombatHeadAnchors");
   if(!config)throw new InvalidOperationException("Missing combat head anchors");
   headAnchors=JsonConvert.DeserializeObject<Dictionary<string,float[]>>(config.text);
  }
  return headAnchors.TryGetValue(key,out var point)&&point?.Length==2
   ?new Vector2(point[0],point[1]):new Vector2(180,idle.ground[1]*.25f);
 }
}

public sealed class GuxuEnemyPoseGraphic {
 readonly Image source, image;
 Image transition;
 Color transitionTint;
 readonly Vector2 foot,head;
 readonly float pixelsToUnits;
 public Vector3 GroundWorld=>source.rectTransform.TransformPoint(new Vector3(foot.x,-foot.y,0));
 public Vector3 HeadWorld=>source.rectTransform.TransformPoint(head);
 public GuxuEnemyPoseGraphic(Image source,GuxuEnemyPoseSet poses,string identity){
  this.source=source;
  var sourceRect=source.rectTransform.rect.size;
  var original=source.sprite.rect.size;
  pixelsToUnits=Mathf.Min(sourceRect.x/original.x,sourceRect.y/original.y);
  var rendered=original*pixelsToUnits;
  foot=(sourceRect-rendered)*.5f+new Vector2(poses.sourceGround[0]*rendered.x,poses.sourceGround[1]*rendered.y);
  // Register the head by the idle pose, rather than the bounds of an attack with a raised weapon.
  var idle=poses.idle;
  var anchor=GuxuEnemyPoses.HeadPosition(identity,idle);
  head=new Vector2(foot.x,-foot.y)+new Vector2(anchor.x-idle.ground[0],idle.ground[1]-anchor.y)*(pixelsToUnits*idle.scale);
  var node=new GameObject("Enemy Articulated Pose",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
  node.transform.SetParent(source.transform,false);
  image=node.GetComponent<Image>();image.raycastTarget=false;image.enabled=false;
  image.rectTransform.anchorMin=image.rectTransform.anchorMax=image.rectTransform.pivot=new Vector2(0,1);
 }
 public void Show(GuxuPoseAtlas atlas,int frame){
  var sprite=atlas.Frame(frame);
  float scale=pixelsToUnits*atlas.scale;
  image.rectTransform.sizeDelta=sprite.rect.size*scale;
  image.rectTransform.anchoredPosition=new Vector2(foot.x-atlas.ground[0]*scale,atlas.ground[1]*scale-foot.y);
  image.sprite=sprite;image.color=source.color;image.enabled=true;source.enabled=false;
 }
 public void SyncColor()=>image.color=source.color;
 public void BeginTransition(Sprite neutral){
  if(image.sprite==neutral)return;
  if(!transition){
   var node=new GameObject("Enemy Idle Transition",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
   node.transform.SetParent(image.transform.parent,false);
   transition=node.GetComponent<Image>();transition.raycastTarget=false;
   transition.rectTransform.anchorMin=transition.rectTransform.anchorMax=transition.rectTransform.pivot=new Vector2(0,1);
  }
  transition.rectTransform.position=image.rectTransform.position;
  transition.rectTransform.sizeDelta=image.rectTransform.sizeDelta;
  transition.sprite=image.sprite;transitionTint=transition.color=image.color;transition.enabled=true;
 }
 public void BlendTransition(float progress){
  if(!transition||!transition.enabled)return;
  Color color=transitionTint;color.a*=1-Mathf.Clamp01(progress);
  transition.color=color;if(progress>=1)transition.enabled=false;
 }
}

public static class GuxuPoseTimeline {
 // Contacts split the timing curve into segments without changing the simulation's authored hit times.
 public static float[] AttackTimes(GuxuPoseAtlas atlas,int contactFrame,float duration,float[] impacts,float plantedAt){
  int count=atlas.Count;
  var times=new float[count];
  float first=impacts[0],last=impacts[impacts.Length-1];
  var authored=atlas.frameTimes;
  float recoveryEnd=authored==null?duration-Mathf.Min(.09f,(duration-last)*.4f):duration-Mathf.Min(.02f,(duration-last)*.15f);
  for(int i=1;i<=contactFrame;i++)times[i]=Mathf.Lerp(plantedAt,first,authored==null?i/(float)contactFrame:authored[i]/authored[contactFrame]);
  // Later pulses in the same hit keep the landed attack pose and its contact effect.
  for(int i=contactFrame+1;i<count;i++)times[i]=Mathf.Lerp(last,recoveryEnd,authored==null?(i-contactFrame)/(float)(count-1-contactFrame):
   (authored[i]-authored[contactFrame])/(authored[count-1]-authored[contactFrame]));
  return times;
 }
 public static int FrameAt(float[] times,float elapsed){
  int frame=0;while(frame+1<times.Length&&elapsed>=times[frame+1])frame++;
  return frame;
 }
}
}
