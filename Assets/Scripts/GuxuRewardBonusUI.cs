using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl {
public partial class GxdlGame {
 bool RewardMatches(GuxuRewardReceipt r,string source)=>r.accountScope==GameRules.AccountScope&&(r.source==source||source=="main"&&r.source=="chapter");
 string RewardHistoryLabel(string source,string caption="▷ 奖励加倍"){int count=Rules.Save.rewardReceipts?.Count(r=>RewardMatches(r,source)&&!r.doubled)??0;return caption+(count>0?" "+count:"");}
 void RewardHistoryButton(Transform parent,string source,float x,float y,float width){
  var b=SealButton(RewardHistoryLabel(source),parent,x,y,width,48,()=>ShowRewardHistory(source,0));b.name="Reward History "+source;
 }
 void RefreshRewardHistoryButtons(){
  if(activeModule is Gxdl.Modules.TowerView tower) tower.SetRewardHistoryLabel(RewardHistoryLabel("tower","奖励记录"));
  const string prefix="Reward History ";
  foreach(var button in view.GetComponentsInChildren<Button>())if(button.name.StartsWith(prefix))button.GetComponentInChildren<Text>().text=RewardHistoryLabel(button.name.Substring(prefix.Length));
 }
 // 批次 batchc-20261126 目标2：收益记录/奖励明细换用 reward 族切片（方案一最小换皮）。
 // 仍走旧轨 modal 层（750 基准，9:16 视口整体缩放 0.96），数据源 rewardReceipts/DoubleReward 不变。
 // 行卡原生 673×162 单列，每页 5→4 行（原生尺寸放不下 5 行）。
 void ShowRewardHistory(string source,int page){
  var rows=Rules.Save.rewardReceipts?.Where(r=>RewardMatches(r,source)).Reverse().OrderBy(r=>r.doubled).ToArray()??new GuxuRewardReceipt[0];int pages=Math.Max(1,(rows.Length+3)/4);page=Mathf.Clamp(page,0,pages-1);
  var p=OpenRewardModal("奖励记录",920);
  Txt("基础奖励已到账 · 双倍入口当前点击即领",p,44,122,612,36,20,new Color(.82f,.88f,.94f)).name="Reward History Hint";
  if(rows.Length==0)Txt("暂无可加倍的奖励记录",p,44,380,612,60,28,new Color(.82f,.88f,.94f));
  foreach(var r in rows.Skip(page*4).Take(4).Select((value,index)=>new{value,index})){
   string id=r.value.id;
   var row=RewardRowCard(p,13,152+r.index*168,r.value.doubled,()=>ShowRewardReceipt(id,()=>ShowRewardHistory(source,page)));row.name="Reward Receipt "+r.index;
   // R6：normal/claimed 两态切片按存档真实领取态切换；claimed 银卷轴心仍为深绿，文字保持浅色。
   // 文本居中且收进卷轴安全区（避开两端轴头装饰约 75px）。
   Txt(r.value.label,row.transform,75,14,523,84,26,cream,TextAnchor.MiddleCenter).name="Row Label";
   var state=Txt(r.value.doubled?"已领取双倍奖励":"▷ 额外领取一份",row.transform,75,64,523,52,22,r.value.doubled?new Color(.85f,.92f,.95f):new Color(1f,.88f,.58f),TextAnchor.MiddleCenter);state.name="Row State";
   if(!r.value.doubled){var outline=state.gameObject.AddComponent<UnityEngine.UI.Outline>();outline.effectColor=new Color(0f,0f,0f,.6f);outline.effectDistance=new Vector2(1.2f,-1.2f);}
  }
  var previous=RewardPagingButton("‹ 上页",p,60,836,()=>ShowRewardHistory(source,page-1));previous.name="Reward Previous";previous.interactable=page>0;
  var next=RewardPagingButton("下页 ›",p,510,836,()=>ShowRewardHistory(source,page+1));next.name="Reward Next";next.interactable=page<pages-1;
 }
 void ShowRewardReceipt(string id,Action back=null){
  var receipt=Rules.FindRewardReceipt(id);if(receipt==null){Notify("奖励记录已失效或账号已变化");return;}
  var p=OpenRewardModal("奖励明细",680);
  Txt(receipt.label,p,44,100,612,58,30,cream).name="Reward Receipt Source";
  Txt("基础已到账\n"+receipt.basis,p,44,170,612,124,24,new Color(.82f,.88f,.94f),TextAnchor.MiddleLeft).name="Reward Receipt Base";
  Txt(receipt.doubled?"额外已领取\n"+receipt.basis:"点击后额外获得\n"+receipt.basis,p,44,306,612,124,24,new Color(.82f,.88f,.94f),TextAnchor.MiddleLeft).name="Reward Receipt Extra";
  var claimImage=RewardArt("reward-btn-claim",p,3,444,693,144);claimImage.raycastTarget=true;
  var claim=claimImage.gameObject.AddComponent<Button>();claim.targetGraphic=claimImage;
  GuxuUiAudio.AddButtonListener(claim, ()=>ClaimRewardBonus(id,()=>ShowRewardReceipt(id,back)));claim.name="Reward Double";
  Txt(receipt.doubled?"已领取双倍奖励":"双倍奖励 · 点击即领",claimImage.transform,0,34,693,76,30,receipt.doubled?inkSoft:new Color(.18f,.09f,.02f));
  claim.interactable=!receipt.doubled;
  if(back!=null){var close=p.Find("Close Modal").GetComponent<Button>();close.onClick.RemoveAllListeners();GuxuUiAudio.AddButtonListener(close, ()=>{CloseModal();back();});}
 }
 // reward 族弹层骨架：reward-modal-panel（678×939 九宫格纵向拉伸）+ 圆形关闭钮，结构与 OpenModal 同名兼容。
 RectTransform OpenRewardModal(string title,float height){
  CloseModal();modal=Rect("Modal",root,0,0,750,1334);FitPage(modal);
  var shade=Img("",modal,0,0,750,1334,new Color(.01f,.05f,.07f,.78f));shade.name="Full Canvas Modal Shade";shade.raycastTarget=true;
  shade.rectTransform.anchorMin=shade.rectTransform.anchorMax=shade.rectTransform.pivot=new Vector2(.5f,.5f);shade.rectTransform.anchoredPosition=Vector2.zero;FitModalShade();
  float y=(1334-height)*.5f;var panel=Rect(title,modal,25,y,700,height);
  var art=RewardArt("reward-modal-panel",panel,0,0,700,height);art.name="Modal Paper";art.type=Image.Type.Sliced;art.pixelsPerUnitMultiplier=2.5f;
  var header=Txt(title,panel,44,50,612,48,30,cream,TextAnchor.MiddleCenter);
  header.name="Modal Header";
  var outline=header.gameObject.AddComponent<UnityEngine.UI.Outline>();
  outline.effectColor=new Color(0f,0f,0f,.65f);outline.effectDistance=new Vector2(1.5f,-1.5f);
  var closeSprite=RewardArt("close",panel,570,14,88,98);closeSprite.raycastTarget=true;
  var close=closeSprite.gameObject.AddComponent<Button>();close.targetGraphic=closeSprite;
  GuxuUiAudio.AddButtonListener(close, CloseModal);close.name="Close Modal";UiFeedback.Pop(panel);return panel;
 }
 Image RewardArt(string key,Transform parent,float x,float y,float w,float h){
  var image=Img("",parent,x,y,w,h);var sprite=GuxuUiArt.Optional(key);if(sprite!=null){image.sprite=sprite;image.type=Image.Type.Sliced;}return image;
 }
 Button RewardPagingButton(string label,RectTransform p,float x,float y,Action action){
  var image=RewardArt("map-btn-secondary",p,x,y,180,56);image.raycastTarget=true;
  var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;GuxuUiAudio.AddButtonListener(b, ()=>action());
  Txt(label,image.transform,0,0,180,56,22,cream);return b;
 }
 Button RewardRowCard(Transform p,float x,float y,bool claimed,Action action){
  var image=RewardArt(claimed?"reward-row-card-claimed":"reward-row-card",p,x,y,673,162);image.raycastTarget=true;
  var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;GuxuUiAudio.AddButtonListener(b, ()=>action());return b;
 }
 void ClaimRewardBonus(string id,Action refresh){
  if(!CanPlay)return;
  try{if(!Rules.DoubleReward(id)){refresh();Notify("该奖励已领取或已失效");return;}Rules.Store();RefreshHomeBalances();RefreshRewardHistoryButtons();refresh();Notify("已领取双倍奖励");}
  catch(OverflowException){Notify("资源数量已达上限，本次未领取");}
 }
}
}
