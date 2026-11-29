using UnityEngine;
using UnityEngine.UI;
using Gxdl.Core;
using Gxdl.Modules;

namespace Gxdl {
// prefab 界面与旧构建之间的切换点。
// 旧方法一律「先试 prefab，失败回退旧构建」，迁移期间两条路径必须都能跑。
public partial class GxdlGame {
 // 当前交互页；透明弹层可保留来源页，整页切换统一收起缓存实例。
 Gxdl.Modules.UiModule activeModule;
 RectTransform activeModulePage;

 // 旧轨成长页只复用对应 prefab 的背景节点，内容及操作保持原构建方式。
 Image PrefabBackground(string path,string node){
  var prefab=Resources.Load<GameObject>(path);
  var source=prefab!=null?prefab.transform.Find(node):null;
  if(source==null||source.GetComponent<Image>()==null)return null;
  var image=Instantiate(source.gameObject,view,false).GetComponent<Image>();
  var rect=image.rectTransform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);rect.anchoredPosition=Vector2.zero;rect.sizeDelta=new Vector2(750,1334);
  return image;
 }

 /// <summary>开启一张 prefab 页面。宿主不可用或 prefab 缺失时返回 null，调用方回退旧构建。</summary>
 T OpenScreen<T>(string prefabPath,bool overlay=false) where T:Gxdl.Modules.UiModule{
  var bootstrap=GameBootstrap.Instance;
  if(bootstrap==null||bootstrap.UiModules==null)return null;
  // 先收起旧页再开新页，避免重入同一页时新实例被随后关闭。
  if(!overlay)CloseScreen();
  var module=bootstrap.UiModules.Open(prefabPath);
  if(module==null)return null;
  var view=module as T;
  if(view==null){bootstrap.UiModules.Close(module.ModuleId);return null;}
  activeModule=module;activeModulePage=(RectTransform)view.transform;
  // 背景在各自 prefab 内；透明弹层保留来源页，不由宿主补统一底图。
  activeModulePage.SetParent(root,false);
  activeModulePage.SetAsLastSibling();
  // FitPrefabPage 先将拉伸锚改为固定锚，再设设计尺寸，避免原父级尺寸被扣进 sizeDelta。
  FitPrefabPage(activeModulePage);
  activeModulePage.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,720f);
  activeModulePage.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,1280f);
  return view;
 }

 /// <summary>收起当前 prefab 页面。旧页面切换（Clear/Home）前必须先调用。</summary>
 void CloseScreen(){
  var manager=GameBootstrap.Instance!=null?GameBootstrap.Instance.UiModules:null;
  if(manager!=null)manager.CloseAllExcept(null);
  else if(activeModule!=null){activeModule.OnHide();activeModule.gameObject.SetActive(false);}
  activeModule=null;
  activeModulePage=null;
 }
}
}
