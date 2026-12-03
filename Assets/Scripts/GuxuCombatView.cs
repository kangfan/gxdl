using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Gxdl.Modules;
using PortableClickEffect;

namespace Gxdl {
public partial class GxdlGame {
 GuxuStageConfig stageConfig;
 GuxuStage selectedStage;
 GuxuStageConfig Stages=>stageConfig??(stageConfig=GuxuStageConfig.Load());
 public GuxuStage CurrentStage=>selectedStage??Stages.ForProgress(Rules.Save.stage);
 public GuxuBattle ActiveBattle {get;private set;}
 public int DisplayedPlayerShield {get;private set;}
 public int DisplayedEnemyShield {get;private set;}
 Image playerShieldBar,enemyShieldBar,combatBackdrop,combatSkillIcon,combatCooldownRing;Text battleWarning;
 RectTransform combatArena,combatLower;
 BattleHudView sharedBattleHud;
 ScreenClickEffect suspendedBattleClickEffect;
 Text combatPlayerStatus,combatEnemyStatus;
 int displayedDamageDone,displayedDamageTaken,displayedHealingDone;
 const float PlayerHealthWidth=270,EnemyHealthWidth=550;
 public bool IsRuinsRegionUnlocked(int index)=>index>=0&&index<10&&Rules.Save.stage>index*20;
 public void Adventure()=>ShowWorldMap();
 public void OpenRuinsRegion(int index)=>ShowChapter(index);
 public void StartBattle(){
  if(busy||!CanPlay)return;Rules.RefreshDaily(DateTime.UtcNow);var stage=CurrentStage;
  if(!GuxuStageRules.CanEnter(stage,Rules.Save)){Notify("该挑战尚未解锁");return;}
  if(stage.mode==1&&Rules.Save.dungeonClaims[stage.contentId]>=3){Notify("今日收益次数已用尽，明日再来");return;}
  auto=false;battle=true;busy=true;CloseScreen();Clear();ExpansionScreen="battle";hero=null;enemy=null;combatArena=null;combatLower=null;combatBackdrop=null;sharedBattleHud=null;displayedDamageDone=displayedDamageTaken=displayedHealingDone=0;DrawEncounterScene(stage);
  var clickEffect=FindObjectOfType<ScreenClickEffect>();
  if(clickEffect&&clickEffect.enabled){suspendedBattleClickEffect=clickEffect;clickEffect.enabled=false;}
  combatArena=Rect("Battle Arena",view,0,0,750,1334);
  SetBattleDrawOrder(combatArena.gameObject,-20);
  var simulation=GuxuStageRules.Begin(Rules,stage,Environment.TickCount);ActiveBattle=simulation;
  DisplayedPlayerShield=simulation.PlayerShield;DisplayedEnemyShield=simulation.EnemyShield;
  // 用户裁定：副本战斗角色改用主界面角色（zhujue_01 rig，攻击动作 start_01）；战斗界面优化：角色放大居中。
  var player=Img("Game/Guxu/Final/HomeHero/zhujue_01",combatArena,-5,450,420,420);player.preserveAspect=true;player.gameObject.AddComponent<GuxuCharacterMotion>().UseHomePose=true;
  var guardian=EncounterEnemy(stage,combatArena);player.transform.SetSiblingIndex(guardian.transform.GetSiblingIndex()+1);
  if((stage.mode==0||stage.mode==1)&&StartSharedBattleHud(simulation,player,guardian))return;
  var upperHaze=Rect("Battle Navigation Soft Backing",view,0,-65,750,300).gameObject.AddComponent<GuxuSoftVfx>();upperHaze.raycastTarget=false;upperHaze.color=new Color(.025f,.10f,.15f,.65f);
  HudText(stage.regionName+" · "+(stage.boss?"首领试炼":stage.dropBias),view,142,8,460,52,27,gold,TextAnchor.MiddleCenter).name="Battle Region";
  var exit=HudAction("退出挑战",view,18,0,116,88,()=>ExitCombat(stage));HudText("‹ 退出",exit.transform,0,8,116,52,27,cream,TextAnchor.MiddleCenter);
  var speed=HudAction("Battle Speed",view,606,0,138,88,ToggleBattleSpeed);HudText("×"+fightSpeed+" 加速",speed.transform,0,8,138,52,27,cream,TextAnchor.MiddleCenter);
  // 主界面语言顶部重排：金环圆头像 + 名字金字两侧金饰 + 血条 + 右对齐数值/状态。
  var enemyRim=Rect("Battle Enemy Portrait Rim",view,38,94,96,96).gameObject.AddComponent<GuxuPortraitDisc>();enemyRim.color=gold;enemyRim.raycastTarget=false;
  var enemyClip=Rect("Battle Enemy Portrait Mask",view,42,98,88,88).gameObject.AddComponent<GuxuPortraitDisc>();enemyClip.color=Color.white;enemyClip.raycastTarget=false;enemyClip.gameObject.AddComponent<Mask>().showMaskGraphic=true;
  var enemyPortrait=Art(guardian.sprite,enemyClip.transform,-2,-2,92,92);enemyPortrait.name="Battle Enemy Portrait";enemyPortrait.color=guardian.color;
  Art(GuxuUiArt.Optional("hud-flourish"),view,146,112,84,18,false);
  HudText(stage.guardianName,view,236,104,260,43,32,gold,TextAnchor.MiddleCenter).name="Battle Enemy Name";
  Art(GuxuUiArt.Optional("hud-flourish"),view,500,112,84,18,false);
  var right=HudText("",view,150,152,535,34,25,cream,TextAnchor.MiddleCenter);right.name="Enemy Health Value";
  BattleTrack(view,150,190,535,18);
  var rh=Img("",view,150,192,535,13,new Color(.95f,.72f,.28f));rh.name="Enemy Health Bar";
  enemyShieldBar=Img("",view,150,208,535*simulation.EnemyShield/simulation.Enemy.hp,6,new Color(.26f,.75f,.94f));enemyShieldBar.name="Enemy Shield Bar";
  var rs=HudText("",view,150,212,250,28,20,cream,TextAnchor.MiddleLeft);rs.name="Enemy Combat Status";
  // 回合行右侧独立位（与状态行左右分布，避免重叠）。
  var round=HudText("第 0 / "+stage.maxRounds+" 回合 · 第 1 / "+stage.waves+" 波",view,408,212,284,28,20,gold,TextAnchor.MiddleRight);round.name="Battle Round";
  // 事件/预警行：暗底胶囊 + 两端金饰。
  Img("",view,48,250,654,42,new Color(.02f,.07f,.09f,.62f)).name="Battle Event Backing";
  Art(GuxuUiArt.Optional("hud-flourish"),view,52,258,72,14,false);
  var eventLabel=HudText(stage.mechanic,view,128,254,544,34,22,cream,TextAnchor.MiddleCenter);eventLabel.name="Battle Event";
  Art(GuxuUiArt.Optional("hud-flourish"),view,626,258,72,14,false);
  Img("",view,38,288,674,44,new Color(.02f,.07f,.09f,.62f)).name="Battle Warning Backing";
  battleWarning=HudText("",view,45,292,660,38,24,new Color(1,.67f,.34f),TextAnchor.MiddleCenter);battleWarning.name="Boss Warning";
  combatLower=Rect("Battle Lower HUD",view,0,1054,750,280);
  var haze=Rect("Battle Controls Soft Backing",combatLower,-30,-5,810,310).gameObject.AddComponent<GuxuSoftVfx>();haze.raycastTarget=false;haze.color=new Color(.025f,.10f,.15f,.78f);
  HudPortrait(combatLower,48,8,78,"Battle Player Portrait");
  HudText("寻墟者",combatLower,149,4,125,38,28,gold);
  BattleTrack(combatLower,270,20,PlayerHealthWidth,18);
  var lh=Img("",combatLower,270,22,PlayerHealthWidth,13,new Color(.20f,.87f,.60f));lh.name="Player Health Bar";
  var left=HudText("",combatLower,570,9,174,38,24,cream);left.name="Player Health Value";
  playerShieldBar=Img("",combatLower,270,44,PlayerHealthWidth*simulation.PlayerShield/simulation.Player.hp,7,new Color(.26f,.75f,.94f));playerShieldBar.name="Player Shield Bar";
  Art(GuxuUiArt.Optional("effect-shield")??GuxuUiArt.BattlePrepSkill(1),combatLower,148,53,29,29).name="Player Shield Icon";
  var ls=HudText("",combatLower,185,52,530,36,24,cream);ls.name="Player Combat Status";
  combatPlayerStatus=ls;combatEnemyStatus=rs;
  var skillState=HudText("",combatLower,261,154,240,36,25,cream);skillState.name="Battle Skill State";
  Button skill=null,autoButton=null;
  skill=HudAction("Cast Skill",combatLower,132,96,366,132,()=>{QueueBattleSkill(simulation);RefreshBattleControls(simulation,skillState,skill,autoButton);});
  var seal=Art(GuxuUiArt.Optional("hud-skill-seal"),skill.transform,10,10,104,104);seal.name="Skill Seal Art";
  combatCooldownRing=Art(GuxuUiArt.Optional("state-selected"),combatLower,140,104,108,108);combatCooldownRing.name="Skill Cooldown Ring";combatCooldownRing.type=Image.Type.Filled;combatCooldownRing.fillMethod=Image.FillMethod.Radial360;combatCooldownRing.fillOrigin=2;combatCooldownRing.fillClockwise=false;
  string[] skillIcons={"effect-attack","effect-shield","effect-healing","effect-break"};
  combatSkillIcon=Art(GuxuUiArt.Optional(skillIcons[simulation.Skill])??GuxuUiArt.BattlePrepSkill(simulation.Skill),combatLower,154,114,80,80);combatSkillIcon.name="Battle Skill Icon";
  HudText(GameRules.SkillNames[simulation.Skill],combatLower,261,111,230,40,29,gold).name="Battle Skill Name";
  autoButton=HudToggle("Auto Skill","自动技能",combatLower,503,111,220,104,simulation.AutoSkill,()=>{AdjustAutoSkill(simulation);RefreshBattleControls(simulation,skillState,skill,autoButton);});
  Img("",combatLower,40,232,670,1,new Color(.79f,.68f,.40f,.55f));
  var brief=HudText("输出 0    承伤 0    治疗 0",combatLower,38,238,674,34,23,cream,TextAnchor.MiddleCenter);brief.name="Battle Statistics";
  fitExpandedPage=FitCombatPage;FitCombatPage();
  StartCoroutine(ShowExpansionBattle(simulation,player,guardian,left,right,ls,rs,lh,rh,round,eventLabel,skillState,skill,autoButton,brief));
 }
 void ExitCombat(GuxuStage stage){
  ActiveBattle=null;busy=false;battle=false;Clear();ReturnToEncounter(stage);
 }
 void ResumeBattleClickEffect(){
  if(suspendedBattleClickEffect)suspendedBattleClickEffect.enabled=true;
  suspendedBattleClickEffect=null;
 }
 void QueueBattleSkill(GuxuBattle simulation){
  Notify(simulation.QueueSkill()?"已准备，将在下一次出手释放":"技能冷却中或已准备");
 }
 void AdjustAutoSkill(GuxuBattle simulation){
  simulation.AutoSkill=!simulation.AutoSkill;Rules.Save.autoSkill=simulation.AutoSkill;Rules.Store();
 }
 bool StartSharedBattleHud(GuxuBattle simulation,Image player,Image guardian){
  var prefab=Resources.Load<GameObject>(UiScreens.BattleHud);
  var template=prefab?prefab.GetComponent<BattleHudView>():null;
  if(!template||!template.IsComplete)return false;
  sharedBattleHud=Instantiate(template,view,false);
  var hud=sharedBattleHud;var stage=simulation.Stage;
  string[] skillIcons={"effect-attack","effect-shield","effect-healing","effect-break"};
  var icon=GuxuUiArt.Optional(skillIcons[simulation.Skill])??GuxuUiArt.BattlePrepSkill(simulation.Skill);
  hud.SetAppearance(stage,guardian,GuxuUiArt.Portrait,icon,GameRules.SkillNames[simulation.Skill]);
  hud.SetVitality(simulation.PlayerHp,simulation.Player.hp,simulation.PlayerShield,simulation.PlayerStatus,
   simulation.EnemyHp,simulation.Enemy.hp,simulation.EnemyShield,simulation.EnemyStatus);
  hud.SetProgress(simulation.Round,stage.maxRounds,simulation.Wave,stage.waves);
  hud.SetSpeed(fightSpeed);
  GuxuUiAudio.AddButtonListener(hud.Exit,()=>ExitCombat(stage));
  GuxuUiAudio.AddButtonListener(hud.Speed,()=>{ToggleBattleSpeed();hud.SetSpeed(fightSpeed);});
  GuxuUiAudio.AddButtonListener(hud.Skill,()=>{QueueBattleSkill(simulation);RefreshBattleControls(simulation,null,hud.Skill,hud.AutoSkill);});
  GuxuUiAudio.AddButtonListener(hud.AutoSkill,()=>{AdjustAutoSkill(simulation);RefreshBattleControls(simulation,null,hud.Skill,hud.AutoSkill);});
  fitExpandedPage=FitCombatPage;FitCombatPage();
  StartCoroutine(ShowExpansionBattle(simulation,player,guardian,null,null,null,null,null,null,null,hud.Event,null,hud.Skill,hud.AutoSkill,null));
  return true;
 }
 void BattleTrack(Transform parent,float x,float y,float width,float height){
  Img("",parent,x,y,width,height,new Color(.02f,.07f,.09f,.82f));var frame=GuxuUiArt.Optional("hud-health-frame",true);if(frame){var art=Art(frame,parent,x-18,y+(height-38)*.5f,width+36,38,false);art.pixelsPerUnitMultiplier=1;art.name="HUD Health Frame";}
 }
 void FitCombatPage(){
  Canvas.ForceUpdateCanvases();float scale=Mathf.Min(root.rect.width/750f,root.rect.height/1334f),height=root.rect.height/scale;
  view.sizeDelta=new Vector2(750,height);view.anchorMin=view.anchorMax=new Vector2(.5f,.5f);view.pivot=new Vector2(0,1);view.anchoredPosition=new Vector2(-375,height*.5f)*scale;view.localScale=Vector3.one*scale;
  if(combatArena)combatArena.anchoredPosition=new Vector2(0,-(height-1334)*.5f);
  if(combatLower)combatLower.anchoredPosition=new Vector2(0,-(height-combatLower.rect.height));
  if(combatBackdrop&&combatBackdrop.sprite){var source=combatBackdrop.sprite.rect;float cover=Mathf.Max(750/source.width,height/source.height);var size=new Vector2(source.width,source.height)*cover;combatBackdrop.rectTransform.sizeDelta=size;combatBackdrop.rectTransform.anchoredPosition=new Vector2((750-size.x)*.5f,(size.y-height)*.5f);}
 }
 void ReturnToEncounter(GuxuStage stage){selectedStage=null;if(stage.mode==1)ShowDungeon(stage.contentId);else if(stage.mode==2)ShowTower();else ShowChapter(stage.region-1);}
 IEnumerator ShowExpansionBattle(GuxuBattle simulation,Image player,Image guardian,Text left,Text right,Text leftStatus,Text rightStatus,Image leftBar,Image rightBar,Text round,Text eventLabel,Text skillState,Button skill,Button autoButton,Text brief){
  int version=screenVersion;var motion=player.GetComponent<GuxuCharacterMotion>();var enemyMotion=guardian.GetComponent<GuxuEnemyMotion>();var bossMotion=enemyMotion as GuxuBossMotion;var contacts=view.gameObject.AddComponent<GuxuCombatContacts>();var sound=view.gameObject.AddComponent<GuxuBattleSound>();
  void Float(GuxuBattleEvent contact,string prefix)=>BattleFloat(contact,prefix,motion,enemyMotion);
  var hud=sharedBattleHud;string chargeNotice=string.Empty;
  if(!hud){left.text=simulation.PlayerHp+" / "+simulation.Player.hp;right.text=simulation.EnemyHp+" / "+simulation.Enemy.hp;}
  while(!simulation.Completed){
   if(!hud){leftStatus.text=simulation.PlayerStatus;rightStatus.text=simulation.EnemyStatus;}
   RefreshBattleControls(simulation,skillState,skill,autoButton);
   // A short decision window lets manual skill requests be queued between turns.
   yield return new WaitForSeconds(.55f/fightSpeed);if(version!=screenVersion)yield break;
   var events=simulation.NextTurn();if(!hud)round.text="第 "+simulation.Round+" / "+simulation.Stage.maxRounds+" 回合 · 第 "+simulation.Wave+" / "+simulation.Stage.waves+" 波";
   foreach(var e in events){
    if(version!=screenVersion)yield break;int speed=fightSpeed;bool heal=e.kind==GuxuBattleEventKind.Heal,shield=e.kind==GuxuBattleEventKind.Shield;
    bool warning=e.kind==GuxuBattleEventKind.Charge||e.kind==GuxuBattleEventKind.Phase,enemyAttack=IsEnemyAttack(e);
    if(hud){
     hud.SetProgress(e.round,simulation.Stage.maxRounds,e.wave,simulation.Stage.waves);
     if(e.kind==GuxuBattleEventKind.Charge)chargeNotice=e.label;
     if(e.kind==GuxuBattleEventKind.Wave)chargeNotice=string.Empty;
     hud.SetWarning(e.kind==GuxuBattleEventKind.Phase?e.label:chargeNotice);
    }else if(battleWarning)battleWarning.text=warning?e.label:simulation.Stage.boss&&e.round%3==2?"预警 · 下一回合敌方重击":"";
    if(!enemyAttack&&(!hud||!warning)){eventLabel.text=warning?"":(e.playerActor?"我方 · ":"敌方 · ")+e.label;if(!hud)eventLabel.color=cream;}
    if(e.kind==GuxuBattleEventKind.Wave){if(hud)UpdateCombatBars(e,left,right,leftBar,rightBar,simulation,speed);yield return new WaitForSeconds(.45f/speed);}
    else if(warning||e.kind==GuxuBattleEventKind.Break){UpdateCombatBars(e,left,right,leftBar,rightBar,simulation,speed);sound.Cue(2);yield return new WaitForSeconds(.4f/speed);}
    else if(heal||shield){UpdateCombatBars(e,left,right,leftBar,rightBar,simulation,speed);if(e.playerActor)RefreshBattleControls(simulation,skillState,skill,autoButton);AddDisplayedStatistics(e,brief);sound.Cue(1);Float(e,heal?"恢复 +":"护盾 +");yield return new WaitForSeconds(.45f/speed);}
    else if(e.playerActor&&(e.kind==GuxuBattleEventKind.Skill||e.kind==GuxuBattleEventKind.Combo)){
     int displayed=0;yield return contacts.PlayCombo(motion,guardian,speed,index=>{
      if(version!=screenVersion)return;
      if(e.avoidedDamage>0){
       if(index==0){
        Float(e,"-");
        if(e.kind==GuxuBattleEventKind.Skill)RefreshBattleControls(simulation,skillState,skill,autoButton);
       }
       return;
      }
      int part=GuxuCombatContacts.DamagePart(e.amount,index);displayed+=part;enemyMotion.Hit(speed);sound.Cue(0);
      var contact=e;contact.amount=part;contact.enemyHp=e.enemyHp+e.amount-displayed;
      Float(contact,"-");UpdateCombatBars(contact,left,right,leftBar,rightBar,simulation,speed);
      if(e.kind==GuxuBattleEventKind.Skill)RefreshBattleControls(simulation,skillState,skill,autoButton);
      AddDisplayedStatistics(contact,brief);
     });
    }else if(enemyAttack){
     bool heavy=simulation.Stage.boss&&e.kind==GuxuBattleEventKind.Attack&&e.round%3==0;
     var cadence=bossMotion?bossMotion.NextCadence(heavy):null;
     const string absorption=" · 护盾吸收";
     string action=heavy?"蓄力重击 · ":e.kind==GuxuBattleEventKind.Counter?"反击 · ":e.kind==GuxuBattleEventKind.Combo?"连击 · ":"";
     eventLabel.text="敌方 · "+action+enemyMotion.AttackName;
     if(!hud)eventLabel.color=cream;
     void Contact(GuxuBattleEvent contact){
      if(version!=screenVersion)return;
      if(contact.avoidedDamage>0){Float(contact,"-");return;}
      int absorbed=DisplayedPlayerShield-contact.playerShield;
      if(absorbed>0)eventLabel.text+=absorption+absorbed;
      motion.PlayHit(speed);
      UpdateCombatBars(contact,left,right,leftBar,rightBar,simulation,speed);
      AddDisplayedStatistics(contact,brief);sound.Cue(0);
      Float(contact,e.kind==GuxuBattleEventKind.Counter?"反击 -":"-");
     }
     if(bossMotion){
      int displayed=0;
      yield return bossMotion.PlayBossAttack(cadence,player,speed,hit=>{
       if(e.avoidedDamage>0&&hit>0)return;
       var contact=e;contact.amount=GuxuBossAnimations.DamagePart(e.amount,hit,cadence.impacts.Length);
       displayed+=contact.amount;contact.playerHp=e.playerHp+e.amount-displayed;Contact(contact);
      });
     }else yield return enemyMotion.PlayAttack(player,speed,heavy,_=>Contact(e));
    }else{
     bool heroStrike=e.playerActor&&e.kind!=GuxuBattleEventKind.Poison;
     void PresentContact(){
      if(version!=screenVersion)return;
      if(e.avoidedDamage>0){Float(e,"-");return;}
      if(heroStrike)enemyMotion.Hit(speed);
      UpdateCombatBars(e,left,right,leftBar,rightBar,simulation,speed);AddDisplayedStatistics(e,brief);sound.Cue(0);
      Float(e,e.kind==GuxuBattleEventKind.Poison?"蚀灵 -":e.kind==GuxuBattleEventKind.Counter?"反击 -":"-");
     }
     if(heroStrike)yield return contacts.PlayAttack(motion,guardian,speed,PresentContact);
     else{
      yield return new WaitForSeconds((e.kind==GuxuBattleEventKind.Poison?.18f:GuxuCharacterMotion.AttackImpact)/speed);
      if(version!=screenVersion)yield break;
      PresentContact();yield return new WaitForSeconds(.32f/speed);
     }
    }
    if(version!=screenVersion)yield break;UpdateCombatBars(e,left,right,leftBar,rightBar,simulation,speed);
    if(hud){
     if(!e.playerActor&&e.kind==GuxuBattleEventKind.Attack&&e.label.StartsWith("蓄力重击",StringComparison.Ordinal))chargeNotice=string.Empty;
     if(e.kind!=GuxuBattleEventKind.Charge)hud.SetWarning(chargeNotice);
    }else{leftStatus.text=e.playerStatus;rightStatus.text=e.enemyStatus;}
    RefreshBattleControls(simulation,skillState,skill,autoButton);
   }
  }
  if(version!=screenVersion)yield break;skill.interactable=false;
  if(simulation.Won)enemyMotion.Defeat();
  yield return new WaitForSeconds(.4f);if(version!=screenVersion)yield break;
  busy=false;battle=false;ActiveBattle=null;var reward=new GuxuReward();bool paid=simulation.Won&&GuxuStageRules.Settle(Rules,simulation,DateTime.UtcNow,out reward);if(paid)Rules.Store();
  ShowBattleResult(simulation,reward,paid);
 }
 static bool IsEnemyAttack(GuxuBattleEvent e)=>!e.playerActor&&
  (e.kind==GuxuBattleEventKind.Attack||e.kind==GuxuBattleEventKind.Combo||e.kind==GuxuBattleEventKind.Counter||e.kind==GuxuBattleEventKind.Skill);
 void RefreshBattleControls(GuxuBattle simulation,Text state,Button skill,Button automatic){
  int remaining=Math.Max(0,simulation.SkillCooldown-1);
  string label=simulation.SkillQueued?"已准备":remaining==0?"下次出手就绪":"冷却 "+remaining+" 回合";
  bool canCast=!simulation.AutoSkill&&simulation.CanQueueSkill;
  if(sharedBattleHud){sharedBattleHud.SetControls(label,canCast,simulation.AutoSkill,remaining,GameRules.SkillCooldownTurns);return;}
  state.text=label;skill.interactable=canCast;
  RefreshHudToggle(automatic,simulation.AutoSkill,"自动技能");
  if(combatCooldownRing){combatCooldownRing.enabled=remaining>0&&combatCooldownRing.sprite!=null;combatCooldownRing.fillAmount=remaining/(float)Math.Max(1,GameRules.SkillCooldownTurns-1);}
  if(combatSkillIcon)combatSkillIcon.color=remaining>0?new Color(.58f,.66f,.67f):Color.white;
 }
 void AddDisplayedStatistics(GuxuBattleEvent e,Text brief){
  // NextTurn already contains future hits; count only the amount presented at this contact.
  if(e.kind==GuxuBattleEventKind.Heal){if(e.playerActor)displayedHealingDone+=e.amount;}
  else if(e.kind==GuxuBattleEventKind.Attack||e.kind==GuxuBattleEventKind.Combo||e.kind==GuxuBattleEventKind.Counter||e.kind==GuxuBattleEventKind.Skill||e.kind==GuxuBattleEventKind.Poison){if(e.playerActor)displayedDamageDone+=e.amount;else displayedDamageTaken+=e.amount;}
  if(sharedBattleHud)sharedBattleHud.SetStatistics(displayedDamageDone,displayedDamageTaken,displayedHealingDone);
  else brief.text="输出 "+displayedDamageDone+"  承伤 "+displayedDamageTaken+"  治疗 "+displayedHealingDone;
 }
 static string UnlockMessage(int id)=>id==5?"新开放：槽位锻造 / 淬兵遗窟":id==8?"新开放：聚灵洞天 / 修为与突破石":id==10?"新开放：三系天赋 / 悟道幻境":id==15?"新开放：通天古塔":id==20?"新开放：灵玉镶嵌 / 灵玉秘境":id==40?"新开放：第二灵玉孔":"";
 void UpdateCombatBars(GuxuBattleEvent e,Text left,Text right,Image lb,Image rb,GuxuBattle sim,int speed){
  DisplayedPlayerShield=e.playerShield;DisplayedEnemyShield=e.enemyShield;
  if(sharedBattleHud){
   sharedBattleHud.SetVitality(e.playerHp,sim.Player.hp,e.playerShield,e.playerStatus,e.enemyHp,sim.Enemy.hp,e.enemyShield,e.enemyStatus);
   return;
  }
  left.text=e.playerHp+" / "+sim.Player.hp;right.text=e.enemyHp+" / "+sim.Enemy.hp;if(combatPlayerStatus)combatPlayerStatus.text=e.playerStatus;if(combatEnemyStatus)combatEnemyStatus.text=e.enemyStatus;UiFeedback.Bar(lb.rectTransform,PlayerHealthWidth*e.playerHp/sim.Player.hp,.12f/speed);UiFeedback.Bar(rb.rectTransform,EnemyHealthWidth*e.enemyHp/sim.Enemy.hp,.12f/speed);if(playerShieldBar)playerShieldBar.rectTransform.sizeDelta=new Vector2(PlayerHealthWidth*e.playerShield/sim.Player.hp,7);if(enemyShieldBar)enemyShieldBar.rectTransform.sizeDelta=new Vector2(EnemyHealthWidth*e.enemyShield/sim.Enemy.hp,6);}
 void BattleFloat(GuxuBattleEvent e,string prefix,GuxuCharacterMotion player,GuxuEnemyMotion enemy){
  bool dodge=e.avoidedDamage>0;
  int amount=dodge?e.avoidedDamage:e.amount;
  if(amount<=0)return;
  bool heal=e.kind==GuxuBattleEventKind.Heal,shield=e.kind==GuxuBattleEventKind.Shield;
  bool onPlayer=heal||shield?e.playerActor:!e.playerActor;
  bool critical=e.critical&&!heal&&!shield;
  bool special=dodge||critical;
  Color32 color=special?new Color32(255,224,100,255):heal?new Color32(85,255,141,255):
   shield?new Color32(101,222,248,255):new Color32(255,85,77,255);
  string label=(dodge?"闪避 +":critical?"暴击 +":prefix)+amount;
  var text=Txt(label,view,0,0,300,55,special?38:31,color,TextAnchor.MiddleLeft);
  if(special)text.text=label; // Keep the explicit combat-float terms through the shared UI wording rules.
  var head=view.InverseTransformPoint(onPlayer?player.HeadWorld:enemy.HeadWorld);
  var bounds=view.rect;
  const float margin=12,scalePeak=1.15f;
  float width=Mathf.Min(Mathf.Ceil(text.preferredWidth)+6,(bounds.width-margin*2)/scalePeak);
  float x=Mathf.Clamp(head.x+16,bounds.xMin+margin,bounds.xMax-margin-width*scalePeak);
  float y=Mathf.Clamp(head.y+24,bounds.yMin+36,bounds.yMax-36);
  text.rectTransform.pivot=new Vector2(0,.5f);
  text.rectTransform.sizeDelta=new Vector2(width,55);
  text.rectTransform.anchoredPosition=new Vector2(x-bounds.xMin,y-bounds.yMax);
  UiFeedback.Float(text,65,.65f/fightSpeed);
 }
}
}

