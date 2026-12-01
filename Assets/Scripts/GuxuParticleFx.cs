using System;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl {
// Native renderers sit between a few scene canvases; the normal HUD/modal canvas stays above them.
public sealed class GuxuParticleFx:MonoBehaviour {
 public ParticleSystem System {get;private set;}
 public bool Persistent {get;private set;}
 public int PeakCount {get;private set;}
 public float Speed {get=>System.main.simulationSpeed;set{var m=System.main;m.simulationSpeed=value;}}
 float age,lifetime;
 static Material cloudMaterial,wispMaterial;
 public static void Sort(Transform node,int order){var c=node.GetComponent<Canvas>();if(!c)c=node.gameObject.AddComponent<Canvas>();c.overrideSorting=true;c.sortingOrder=order;}
 static Material Material(bool cloud){
  var known=cloud?cloudMaterial:wispMaterial;if(known)return known;
  var shader=Resources.Load<Shader>("Game/Guxu/Vfx/GuxuParticle");var texture=Resources.Load<Texture2D>("Game/Guxu/Vfx/particle-"+(cloud?"cloud":"wisp"));
  if(!shader||!texture)throw new InvalidOperationException("Missing native Guxu particle shader/texture.");
  var result=new Material(shader){name=cloud?"Guxu Cloud Particles":"Guxu Light Particles",mainTexture=texture};if(cloud)cloudMaterial=result;else wispMaterial=result;return result;
 }
 public static GuxuParticleFx Create(Transform parent,string label,bool cloud=false,int order=-10,bool persistent=false,float speed=1){
  var node=new GameObject(label);node.transform.SetParent(parent,false);var fx=node.AddComponent<GuxuParticleFx>();fx.Persistent=persistent;
  var ps=node.AddComponent<ParticleSystem>();fx.System=ps;ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
  var main=ps.main;main.playOnAwake=false;main.loop=true;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.scalingMode=ParticleSystemScalingMode.Hierarchy;main.maxParticles=persistent?40:96;main.startSpeed=0;main.startLifetime=1;main.startSize3D=true;main.startSizeX=1;main.startSizeY=1;main.startSizeZ=1;main.simulationSpeed=speed;
  var emission=ps.emission;emission.enabled=false;var shape=ps.shape;shape.enabled=false;
  var color=ps.colorOverLifetime;color.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.12f),new GradientAlphaKey(.75f,.48f),new GradientAlphaKey(0,1)});color.color=gradient;
  var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.65f),new Keyframe(.2f,1),new Keyframe(1,1.35f)));
  var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=Material(cloud);renderer.sortingOrder=order;renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.alignment=ParticleSystemRenderSpace.View;renderer.maxParticleSize=1;
  ps.Play();return fx;
 }
 public void Emit(Vector3 local,Vector3 velocity,Vector2 size,Color tint,float life,float rotation=0){
  var p=new ParticleSystem.EmitParams{position=local,velocity=velocity,startSize3D=new Vector3(size.x,size.y,1),startColor=tint,startLifetime=life,rotation=rotation};System.Emit(p,1);lifetime=Mathf.Max(lifetime,age+life+.08f);
 }
 public void EmitWorld(Vector3 world,Vector3 localVelocity,Vector2 size,Color tint,float life,float rotation=0)=>Emit(transform.InverseTransformPoint(world),localVelocity,size,tint,life,rotation);
 public static GuxuParticleFx Burst(Transform parent,Vector3 world,Color tint,int count=14,float strength=1,float speed=1,bool cloud=false){
  var fx=Create(parent,cloud?"Particle Impact Dust":"Particle Impact Sparks",cloud,-8,false,speed);fx.transform.position=world;
  for(int i=0;i<count;i++){float a=i*2.399963f;var direction=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);float v=(110+i*37%155)*strength;var size=cloud?new Vector2(125,64)*strength:new Vector2(13+i%3*5,38+i%4*9)*strength;fx.Emit(direction*(cloud?24:5),direction*v,size,tint,(cloud?.85f:.48f)+i%4*.075f,a*Mathf.Rad2Deg);}
  return fx;
 }
 public static GuxuParticleFx Impact(Transform parent,Vector3 world,Color tint,int count,float strength=1,float speed=1){
  var fx=Burst(parent,world,tint,count,strength,speed);
  // A moving ring and a separate translucent dust layer give the contact a visible wake.
  for(int i=0;i<20;i++){float a=i*Mathf.PI*2/20;var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a)*.65f,0);fx.Emit(d*25*strength,d*240*strength,new Vector2(24,65)*strength,tint,.65f,a*Mathf.Rad2Deg+90);}
  var dust=Create(fx.transform,"Particle Impact Cloud Wake",true,-9,false,speed);
  for(int i=0;i<8;i++){float a=i*Mathf.PI/4;var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a)*.5f,0);dust.Emit(d*18,d*90*strength,new Vector2(150,85)*strength,new Color(tint.r,tint.g,tint.b,.24f),.95f,a*Mathf.Rad2Deg);}
  fx.lifetime=Mathf.Max(fx.lifetime,1.15f);return fx;
 }
 public static Vector3 Body(Image image){var rect=image.rectTransform;return rect.TransformPoint(new Vector3(rect.rect.center.x,rect.rect.yMin+rect.rect.height*.62f,0));}
 void Update(){if(!System)return;PeakCount=Mathf.Max(PeakCount,System.particleCount);age+=Time.deltaTime*Speed;if(!Persistent&&age>lifetime&&System.particleCount==0)Destroy(gameObject);}
 void OnDisable(){if(System)System.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
}

}
