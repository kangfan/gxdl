using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;
namespace Gxdl {
public static class GuxuVfxAnchors {
 public static Vector3 Foot(Image image){
  if(image.TryGetComponent<GuxuEnemyMotion>(out var motion))return motion.GroundWorld;
  var r=image.rectTransform;var sprite=image.sprite;if(!sprite)return r.TransformPoint(new Vector3(r.rect.center.x,r.rect.yMin,0));
  var anchor=GuxuVfxAnchors.ForSprite(sprite);float scale=Mathf.Min(r.rect.width/sprite.rect.width,r.rect.height/sprite.rect.height);var size=sprite.rect.size*scale;
  return r.TransformPoint(r.rect.center+new Vector2((anchor.x-.5f)*size.x,(anchor.y-.5f)*size.y));
 }
 static Dictionary<string,float[]> anchors;
 public static Vector2 ForSprite(Sprite sprite){
  if(anchors==null)anchors=JsonConvert.DeserializeObject<Dictionary<string,float[]>>(Resources.Load<TextAsset>("Game/Guxu/Vfx/FootAnchors").text);
  string key=sprite.texture.name+"/0";
  if(anchors.TryGetValue(key,out var p))return new Vector2(p[0],p[1]);
  return new Vector2(.5f,0);
 }
}
}
