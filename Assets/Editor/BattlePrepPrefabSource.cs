using System;
using System.Collections.Generic;
using Gxdl.Modules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.EditorTools {
[InitializeOnLoad]
public static class BattlePrepPrefabSource {
 public const string PrefabPath="Assets/Resources/"+UiScreens.BattlePrep+".prefab";
 const string Art="Assets/Resources/Game/Guxu/Expansion/UI/BattlePrepR02/";
 static readonly Color Ink=new Color(.12f,.23f,.23f),Brown=new Color(.25f,.15f,.06f),Muted=new Color(.28f,.38f,.37f);
 static BattlePrepPrefabSource(){ScreenPrefabKit.Register("BattlePrep",Build);}
 [MenuItem("Gxdl/UI/生成/战前准备",priority=302)]
 public static void Generate(){Build();}
 static Sprite Skin(string key){var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"battle-prep-r02-"+key+".png");if(!sprite)throw new InvalidOperationException("Missing BattlePrep art "+key);return sprite;}
 static Image Pic(UiPrefabBuilder b,string parent,string name,float x,float y,float w,float h,string key,bool hit=false){var im=b.ImageNode(parent,name,x,y,w,h,Color.white);im.sprite=Skin(key);im.type=im.sprite.border.sqrMagnitude>0?Image.Type.Sliced:Image.Type.Simple;im.raycastTarget=hit;return im;}
 static Text Txt(UiPrefabBuilder b,string parent,string name,float x,float y,float w,float h,string text,int size,Color color,TextAnchor align=TextAnchor.MiddleCenter){var t=b.TextNode(parent,name,x,y,w,h,text,size,color,align);t.resizeTextForBestFit=true;t.resizeTextMinSize=Mathf.Max(20,size-4);t.resizeTextMaxSize=size;return t;}
 static Button Btn(UiPrefabBuilder b,string parent,string name,float x,float y,float w,float h,string key){var im=Pic(b,parent,name,x,y,w,h,key,true);var button=im.gameObject.AddComponent<Button>();button.targetGraphic=im;return button;}
 public static string Build(){
  using(var b=new UiPrefabBuilder("BattlePrepView",new Vector2(720,1280))){
   AnchorUtility.Apply(b.Root,AnchorPreset.Stretch,Vector2.zero,Vector2.zero);ScreenPrefabKit.AddRootComponents(b.Root);
   var viewport=b.AnchoredNode("","Backdrop",AnchorPreset.Stretch,Vector2.zero);var shade=viewport.gameObject.AddComponent<Image>();shade.color=Color.white;shade.raycastTarget=true;viewport.gameObject.AddComponent<UiViewportBackground>();
   var scene=b.AnchoredNode("Backdrop","Scene",AnchorPreset.Stretch,Vector2.zero);var sceneIm=scene.gameObject.AddComponent<Image>();sceneIm.sprite=Skin("bg");sceneIm.raycastTarget=false;var aspect=scene.gameObject.AddComponent<AspectRatioFitter>();aspect.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;aspect.aspectRatio=720f/1280;
   b.Node("","Header",0,0,720,135);var title=Txt(b,"Header","Title",180,8,360,42,"战前准备",30,new Color(.96f,.95f,.84f));var outline=title.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.04f,.13f,.18f,.8f);outline.effectDistance=new Vector2(1,-1);
   Pic(b,"Header","Title Plaque",145,56,430,65,"title");Txt(b,"Header/Title Plaque","Prep Stage",28,5,374,54,"",30,Brown);
   var close=b.ImageNode("Header","Prep Close",630,0,88,88,Color.clear);close.raycastTarget=true;close.gameObject.AddComponent<Button>().targetGraphic=close;Pic(b,"Header/Prep Close","Face",18,18,52,52,"close");Txt(b,"Header/Prep Close","Close Mark",18,18,52,52,"×",32,new Color(.98f,.95f,.78f));
   Pic(b,"","Prep Panel",26,143,668,944,"panel");
   b.Node("","Enemy",50,158,620,174);
   Txt(b,"Enemy","Prep Guardian",0,0,620,52,"",34,Brown);
   Txt(b,"Enemy","Prep Trait Label",0,65,122,50,"敌方特性",22,Muted,TextAnchor.MiddleLeft);
   Txt(b,"Enemy","Prep Mechanic",126,56,494,66,"",23,Ink,TextAnchor.MiddleLeft);
   for(int i=0;i<3;i++){string[] names={"Prep Enemy Attack","Prep Enemy HP","Prep Enemy Defense"};Pic(b,"Enemy","Stat "+i,i*210,123,200,44,"stat");Txt(b,"Enemy/Stat "+i,names[i],5,1,190,42,"",23,Ink);}
   Pic(b,"","Enemy Divider",54,331,612,18,"divider");
   b.Node("","Rewards",48,350,624,196);Pic(b,"Rewards","Prep Reward Ribbon",0,0,320,46,"section");Txt(b,"Rewards/Prep Reward Ribbon","Prep Reward Title",60,2,240,42,"",25,Brown,TextAnchor.MiddleLeft);
   Txt(b,"Rewards","Prep Reward Limit",340,0,282,46,"",23,Ink,TextAnchor.MiddleRight);
   for(int i=0;i<6;i++){string path="Rewards/Prep Reward Slot "+i;var slot=b.Node("Rewards","Prep Reward Slot "+i,i%3*208,52+i/3*66,208,66);var icon=b.ImageNode(path,"Icon",2,2,58,58,Color.white);icon.preserveAspect=true;icon.raycastTarget=false;Txt(b,path,"Label",64,0,142,66,"",22,Ink,TextAnchor.MiddleLeft);slot.gameObject.SetActive(false);}
   Txt(b,"Rewards","Prep No Reward",0,72,624,60,"本层首通奖励已领取",24,Muted);
   b.Node("","Skills",48,566,624,392);Pic(b,"Skills","Prep Skill Ribbon",0,0,280,44,"section");Txt(b,"Skills/Prep Skill Ribbon","Prep Skill Heading",60,1,190,42,"出战技能",26,Brown,TextAnchor.MiddleLeft);
   var mode=b.Node("Skills","Prep Auto Skill",426,-4,198,64);var modeIm=mode.gameObject.AddComponent<Image>();modeIm.color=Color.clear;modeIm.raycastTarget=true;mode.gameObject.AddComponent<Button>().targetGraphic=modeIm;Pic(b,"Skills/Prep Auto Skill","Toggle",0,16,80,32,"toggle-on");Txt(b,"Skills/Prep Auto Skill","Label",88,0,110,64,"",23,Ink);
   for(int i=0;i<4;i++){string path="Skills/Skill Choice "+i;Btn(b,"Skills","Skill Choice "+i,i%2*316,61+i/2*112,308,103,i==0?"card-active":"card");Pic(b,path,"Icon",18,13,78,78,"skill-"+(i+1));Txt(b,path,"Name",107,8,181,88,"",28,Ink);var selected=b.Node(path,"Selected",264,2,37,37);Txt(b,path+"/Selected","Check",0,0,37,37,"✓",28,Brown);selected.gameObject.SetActive(i==0);}
   Pic(b,"Skills","Detail Panel",0,293,624,98,"detail");Txt(b,"Skills/Detail Panel","Prep Skill Detail",22,9,580,80,"",23,Ink,TextAnchor.MiddleLeft);
   Pic(b,"","Power Divider",54,966,612,18,"divider");
   b.Node("","Power",48,990,624,88);Pic(b,"Power","Prep Power Band",0,8,270,64,"power");Txt(b,"Power","Prep Power Label",48,14,112,52,"基础战力",22,Brown);Txt(b,"Power","Prep Power",164,11,96,58,"",29,Ink);
   string[] traits={"Prep Critical","Prep Combo","Prep Counter"};for(int i=0;i<3;i++)Txt(b,"Power",traits[i],294+i*109,0,100,85,"",25,Ink);
   b.Node("","Actions",48,1114,624,100);Btn(b,"Actions","Prep Growth",0,12,250,88,"btn-jade");Txt(b,"Actions/Prep Growth","Label",14,0,222,88,"调整养成",28,new Color(.98f,.96f,.84f));Btn(b,"Actions","Ruins Challenge",274,0,350,100,"btn-gold");Txt(b,"Actions/Ruins Challenge","Challenge Caption",20,0,310,100,"开始挑战",32,Brown);
   var block=b.ImageNode("Actions/Ruins Challenge","Prep Challenge Block",0,0,350,100,new Color(.06f,.12f,.11f,.25f));block.sprite=Skin("btn-gold");block.type=Image.Type.Sliced;block.raycastTarget=false;block.transform.SetAsFirstSibling();block.gameObject.SetActive(false);
   string saved=b.Save(PrefabPath);Bind(saved);return saved;
  }
 }
 static void Bind(string path){var root=PrefabUtility.LoadPrefabContents(path);try{
  var view=root.GetComponent<BattlePrepView>()??root.AddComponent<BattlePrepView>();var so=new SerializedObject(view);
  Action<string,UnityEngine.Object> set=(field,value)=>so.FindProperty(field).objectReferenceValue=value;
  Func<string,Transform> node=p=>root.transform.Find(p)??throw new Exception("Missing node "+p);
  Action<string,string> text=(field,p)=>set(field,node(p).GetComponent<Text>());
  text("stageNameText","Header/Title Plaque/Prep Stage");set("closeButton",node("Header/Prep Close").GetComponent<Button>());
  text("guardianText","Enemy/Prep Guardian");text("mechanicText","Enemy/Prep Mechanic");set("waveText",null);
  text("attackText","Enemy/Stat 0/Prep Enemy Attack");text("hpText","Enemy/Stat 1/Prep Enemy HP");text("defenseText","Enemy/Stat 2/Prep Enemy Defense");
  text("rewardTitleText","Rewards/Prep Reward Ribbon/Prep Reward Title");text("rewardLimitText","Rewards/Prep Reward Limit");text("noRewardText","Rewards/Prep No Reward");
  text("skillDetailText","Skills/Detail Panel/Prep Skill Detail");set("autoSkillButton",node("Skills/Prep Auto Skill").GetComponent<Button>());text("skillModeText","Skills/Prep Auto Skill/Label");set("autoSkillToggle",node("Skills/Prep Auto Skill/Toggle").GetComponent<Image>());
  set("skillCardNormal",Skin("card"));set("skillCardActive",Skin("card-active"));set("toggleOnSprite",Skin("toggle-on"));set("toggleOffSprite",Skin("toggle-off"));
  set("assessmentText",null);text("powerText","Power/Prep Power");text("criticalText","Power/Prep Critical");text("comboText","Power/Prep Combo");text("counterText","Power/Prep Counter");set("growthButton",node("Actions/Prep Growth").GetComponent<Button>());set("challengeButton",node("Actions/Ruins Challenge").GetComponent<Button>());text("challengeLabel","Actions/Ruins Challenge/Challenge Caption");set("challengeBlock",node("Actions/Ruins Challenge/Prep Challenge Block").gameObject);
  foreach(string f in new[]{"rewardSlots","rewardIcons","rewardLabels","rewardValues"})so.FindProperty(f).arraySize=6;
  for(int i=0;i<6;i++){string p="Rewards/Prep Reward Slot "+i;so.FindProperty("rewardSlots").GetArrayElementAtIndex(i).objectReferenceValue=node(p).gameObject;so.FindProperty("rewardIcons").GetArrayElementAtIndex(i).objectReferenceValue=node(p+"/Icon").GetComponent<Image>();foreach(string f in new[]{"rewardLabels","rewardValues"})so.FindProperty(f).GetArrayElementAtIndex(i).objectReferenceValue=node(p+"/Label").GetComponent<Text>();}
  foreach(string f in new[]{"skillButtons","skillCards","skillNameTexts","skillIcons","skillChecks"})so.FindProperty(f).arraySize=4;
  for(int i=0;i<4;i++){string p="Skills/Skill Choice "+i;so.FindProperty("skillButtons").GetArrayElementAtIndex(i).objectReferenceValue=node(p).GetComponent<Button>();so.FindProperty("skillCards").GetArrayElementAtIndex(i).objectReferenceValue=node(p).GetComponent<Image>();so.FindProperty("skillNameTexts").GetArrayElementAtIndex(i).objectReferenceValue=node(p+"/Name").GetComponent<Text>();so.FindProperty("skillIcons").GetArrayElementAtIndex(i).objectReferenceValue=node(p+"/Icon").GetComponent<Image>();so.FindProperty("skillChecks").GetArrayElementAtIndex(i).objectReferenceValue=node(p+"/Selected").gameObject;}
  so.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.SaveAsPrefabAsset(root,path);AssetDatabase.SaveAssets();
 }finally{PrefabUtility.UnloadPrefabContents(root);}}
}
}
