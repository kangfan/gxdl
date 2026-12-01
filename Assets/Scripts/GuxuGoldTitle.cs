using UnityEngine;
using UnityEngine.UI;

namespace Gxdl {
public sealed class GuxuGoldTitle : BaseMeshEffect {
 static readonly Color Highlight=new Color(1f,.97f,.80f);
 static readonly Color Gold=new Color(.98f,.67f,.24f);

 public override void ModifyMesh(VertexHelper vertices){
  if(!IsActive()||vertices.currentVertCount==0)return;
  var vertex=new UIVertex();
  float low=float.PositiveInfinity,high=float.NegativeInfinity;
  for(int i=0;i<vertices.currentVertCount;i++){
   vertices.PopulateUIVertex(ref vertex,i);
   low=Mathf.Min(low,vertex.position.y);high=Mathf.Max(high,vertex.position.y);
  }
  for(int i=0;i<vertices.currentVertCount;i++){
   vertices.PopulateUIVertex(ref vertex,i);
   var tint=Color.Lerp(Gold,Highlight,Mathf.InverseLerp(low,high,vertex.position.y));
   vertex.color=(Color)vertex.color*tint;
   vertices.SetUIVertex(vertex,i);
  }
 }
}
}
