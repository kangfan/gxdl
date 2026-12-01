using System;
using System.IO;
using UnityEditor;
using UnityEngine;
public sealed class GuxuFinalArtImporter:AssetPostprocessor {
 [Serializable] sealed class Atlas {public int width,height;public Entry[] entries;}
 [Serializable] sealed class Entry {public string key;public int x,y,width,height;}
 void OnPreprocessTexture(){
  if(assetPath.StartsWith("Assets/Resources/Game/Guxu/UI/")){
   var legacy=(TextureImporter)assetImporter;legacy.mipmapEnabled=false;legacy.npotScale=TextureImporterNPOTScale.None;legacy.wrapMode=TextureWrapMode.Clamp;legacy.maxTextureSize=System.IO.Path.GetFileName(assetPath).StartsWith("button-")?512:1024;ApplyBuildCompression(legacy);return;
  }
  // 两张整页背景（古塔底图 / 地图底图）不在 Final/Expansion/Vfx 目录内，单独纳入压缩。
  if(assetPath=="Assets/Resources/Game/Guxu/background.png"||assetPath=="Assets/Resources/Game/Guxu/Map/background.png"){
   var page=(TextureImporter)assetImporter;page.mipmapEnabled=false;page.npotScale=TextureImporterNPOTScale.None;page.maxTextureSize=2048;ApplyBuildCompression(page);return;
  }
  if(!assetPath.StartsWith("Assets/Resources/Game/Guxu/Final/")&&!assetPath.StartsWith("Assets/Resources/Game/Guxu/Expansion/")&&!assetPath.StartsWith("Assets/Resources/Game/Guxu/Vfx/"))return;
  var t=(TextureImporter)assetImporter;t.textureType=TextureImporterType.Default;t.alphaSource=TextureImporterAlphaSource.FromInput;t.alphaIsTransparency=true;t.mipmapEnabled=false;t.npotScale=TextureImporterNPOTScale.None;t.maxTextureSize=4096;t.textureCompression=TextureImporterCompression.Uncompressed;t.wrapMode=TextureWrapMode.Clamp;
  if(assetPath.StartsWith("Assets/Resources/Game/Guxu/Expansion/UI/HomeReskin/")){
   t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.maxTextureSize=1024;t.spritePixelsPerUnit=100;
  }
  // 秘境详情换皮切片（dungeon-detail-20261129 批次）：prefab 生成器按 Sprite 引用。
  if(Path.GetFileNameWithoutExtension(assetPath).StartsWith("dungeon-detail-")){
   t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=2048;
  }
  // 战前页重设计切片（battle-prep-reskin-20261130 批次）。
  if(Path.GetFileNameWithoutExtension(assetPath).StartsWith("battle-prep-")){
   t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=1024;
  }
  // 洞府/背包换皮切片：prefab 生成器按 Sprite 引用，必须以 Sprite 类型导入。
  string lowerAsset=assetPath.ToLowerInvariant();
  if(lowerAsset.Contains("/residence-")||lowerAsset.Contains("/relic-")||lowerAsset.Contains("/bag-")||lowerAsset.Contains("/gear-detail-")||lowerAsset.Contains("/gear-btn-")||lowerAsset.Contains("/shop-")||lowerAsset.Contains("/codex-")||lowerAsset.Contains("/growth-")||lowerAsset.Contains("/ruins-")||lowerAsset.Contains("/prep-")){
   t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=256;
  }
  if(assetPath.StartsWith("Assets/Resources/Game/Guxu/Vfx/"))t.maxTextureSize=assetPath.StartsWith("Assets/Resources/Game/Guxu/Vfx/Actions/")?1024:256;
  if(assetPath.StartsWith("Assets/Resources/Game/Guxu/Vfx/Actions/Video/")){
   t.textureCompression=TextureImporterCompression.CompressedHQ;t.compressionQuality=100;
   var android=t.GetPlatformTextureSettings("Android");android.overridden=true;android.maxTextureSize=1024;android.format=TextureImporterFormat.ASTC_6x6;android.compressionQuality=100;t.SetPlatformTextureSettings(android);
  }
  if(assetPath.StartsWith("Assets/Resources/Game/Guxu/Final/UI/"))t.maxTextureSize=assetPath.EndsWith("modal-panel.png")?512:1024;
  if(assetPath.StartsWith("Assets/Resources/Game/Guxu/Expansion/UI/ui23-"))t.maxTextureSize=assetPath.EndsWith("ui23-panel-modal.png")?512:256;
  if(assetPath.StartsWith("Assets/Resources/Game/Guxu/Expansion/UI/chapter-"))t.maxTextureSize=assetPath.EndsWith("chapter-map-segment.png")?1024:512;
  string name=Path.GetFileNameWithoutExtension(assetPath);
  if(assetPath.StartsWith("Assets/Resources/Game/Guxu/Expansion/UI/EntryLoadingCinematicR02/")){
   t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;
   t.maxTextureSize=name=="loading-background"?2048:512;
   if(name=="loading-track")t.spriteBorder=new Vector4(42,12,42,12);
   if(name=="login-input-soft"||name=="login-secondary-short"||name=="login-status")t.spriteBorder=new Vector4(22,13,22,13);
  }
  if(assetPath.StartsWith("Assets/Resources/Game/Guxu/Expansion/UI/RankingRedesign/")){
   t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;
   t.maxTextureSize=name=="rank-bg"?2048:name=="rank-panel"||name=="rank-player"||name=="rank-header"?1024:512;
  }
  // BattlePrep r02：独立背景保留原生尺寸，控件按批准图集九宫格导入。
  if(assetPath.StartsWith("Assets/Resources/Game/Guxu/Expansion/UI/BattlePrepR02/")){
   t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=name=="battle-prep-r02-bg"?2048:1024;t.spriteBorder=Vector4.zero;
   if(name=="battle-prep-r02-panel")t.spriteBorder=new Vector4(42,42,42,62);
   if(name=="battle-prep-r02-title")t.spriteBorder=new Vector4(70,20,70,20);
   if(name=="battle-prep-r02-section")t.spriteBorder=new Vector4(70,15,70,15);
   if(name=="battle-prep-r02-stat")t.spriteBorder=new Vector4(16,16,16,16);
   if(name=="battle-prep-r02-card")t.spriteBorder=new Vector4(32,32,32,32);
   if(name=="battle-prep-r02-card-active")t.spriteBorder=new Vector4(32,32,56,44);
   if(name=="battle-prep-r02-detail")t.spriteBorder=new Vector4(26,26,26,26);
   if(name=="battle-prep-r02-power")t.spriteBorder=new Vector4(74,18,74,18);
   if(name=="battle-prep-r02-btn-jade")t.spriteBorder=new Vector4(52,28,52,28);
   if(name=="battle-prep-r02-btn-gold")t.spriteBorder=new Vector4(56,30,56,30);
  }
  if(assetPath.StartsWith("Assets/Resources/Game/Guxu/Expansion/UI/ChapterExplorationRedesign/")){
   t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=name=="chapter-detail-light"?512:256;
   if(name=="chapter-btn-primary")t.spriteBorder=new Vector4(45,20,45,20);
   if(name=="chapter-detail-light")t.spriteBorder=new Vector4(48,40,48,40);
   if(name=="chapter-btn-secondary")t.spriteBorder=new Vector4(42,18,42,18);
  }
  if(assetPath.StartsWith("Assets/Resources/Game/Guxu/Expansion/UI/ChapterMapRedesign/")){
   t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=512;
   if(name=="chapter-btn-jade")t.spriteBorder=new Vector4(43,20,43,20);
   if(name=="chapter-btn-gold")t.spriteBorder=new Vector4(47,19,47,19);
   if(name=="chapter-progress")t.spriteBorder=new Vector4(42,18,42,18);
  }
  if(assetPath.StartsWith("Assets/Resources/Game/Guxu/Expansion/UI/Rename/")){
   t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;
   t.maxTextureSize=name=="rename-panel"?512:256;
  }
  if(assetPath.StartsWith("Assets/Resources/Game/Guxu/Expansion/UI/RawStoneUpgrade/")){
   t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;
   t.maxTextureSize=name=="raw-stone-panel"?1024:256;
  }
  if(assetPath.StartsWith("Assets/Resources/Game/Guxu/Expansion/UI/ShopReskin/")){
   t.maxTextureSize=name=="shop-row"||name=="shop-canopy"?1024:name=="shop-title"||name=="shop-balance"?512:256;
  }
  if(assetPath.StartsWith("Assets/Resources/Game/Guxu/Expansion/UI/GrowthHubRedesign/")){
   t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;
   t.maxTextureSize=name=="growth-card"||name=="growth-resource-bar"?1024:name=="growth-title"||name.StartsWith("growth-nav-")?512:256;
  }
  if(assetPath.StartsWith("Assets/Resources/Game/Guxu/Expansion/UI/LoadoutReskin/")){
   t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;
   t.maxTextureSize=name=="loadout-detail"?1024:name=="loadout-title"||name.StartsWith("loadout-card")||name=="loadout-divider"?512:256;
   if(name=="loadout-detail")t.spriteBorder=new Vector4(64,126,64,58);
  }
  if(name.StartsWith("codex-quality-")){
   t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;
   t.maxTextureSize=name=="codex-quality-panel"?1024:name=="codex-quality-title"||name=="codex-quality-separator"?512:256;
  }
  if(name=="home-bg"||name=="forge-environment"||name=="talent-environment"||name=="gem-workbench"){t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;}
  if(name=="ui-bg-fullscreen"){t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=2048;}
  // 章节地图/秘境详情换皮（批次 chapter-dungeon-20261126 + map-20261126）：Sprite 导入 + 按用途限尺寸 + 九宫格边框。
  // chapter-bg 在上面 chapter- 通用规则被压到 512，这里按整页底图抬高到 1024（720x1280）。
  if(name.StartsWith("chapter-bg-")){t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=1024;}
  if(name.StartsWith("map-")){
   t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=1024;
   if(name=="map-title-plate")t.spriteBorder=new Vector4(50,30,50,30);
   if(name=="map-panel-detail")t.spriteBorder=new Vector4(60,60,60,60);
   if(name=="map-btn-back")t.spriteBorder=new Vector4(30,18,30,18);
   if(name=="map-btn-secondary")t.spriteBorder=new Vector4(30,18,30,18);
   if(name=="map-btn-challenge")t.spriteBorder=new Vector4(40,30,40,30);
  }
  // 古塔/排行榜换皮（批次 tower-rank-20261126）：楼层铭牌异形切片 512、面板 1024 + 九宫格边框。
  // 注意 tower-tier 是运行时 Texture2D 立绘，沿用上面第 64 行规则，不进本分支。
  if(name.StartsWith("tower-floor-")){t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=512;}
  if(name.StartsWith("tower-panel-")){t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=1024;
   if(name=="tower-panel-side-list")t.spriteBorder=new Vector4(40,60,40,60);
   // 两端卷云饰实宽约 160px，边框必须完整包住饰件，否则拉伸时切花卷云（已实拍踩坑）。
   if(name=="tower-panel-detail-wide")t.spriteBorder=new Vector4(170,40,170,40);
  }
  // 古塔页 Boss 标记与选中光晕需在 prefab 生成器里持久引用，转 Sprite 导入；
  // 运行时 GuxuUiArt.Optional 仍按 Texture2D 读取，类型变更不影响旧轨。
  if(name=="chapter-node-boss"||name=="state-selected"){t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;}
  // 批次 lockplate-20261126（P2-1 锁定态铭牌）：异形切片原比例 Sprite 导入，最大边 512 已覆盖 338x200。
  if(name.StartsWith("chapter-node-lock-")){t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=512;}
  // 批次 batchc-20261126 C0 图集切片：prep-/reward- 新键按原生尺寸 Sprite 导入（无缩放规则），
  // 面板/横幅/行卡设九宫格边框；prep- 通用规则(256)之上按用途抬升上限。
  if(name.StartsWith("prep-")||name.StartsWith("reward-")){
   t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;
   if(name=="prep-modal-panel"){t.maxTextureSize=1024;t.spriteBorder=new Vector4(60,80,60,90);}
   else if(name=="prep-stat-bar"){t.maxTextureSize=1024;t.spriteBorder=new Vector4(60,20,60,20);}
   else if(name=="prep-skill-card"){t.maxTextureSize=1024;t.spriteBorder=new Vector4(40,26,40,30);}
   else if(name=="prep-skill-card-active"){t.maxTextureSize=1024;t.spriteBorder=new Vector4(40,34,40,30);}
   else if(name=="prep-power-plate"){t.maxTextureSize=1024;t.spriteBorder=new Vector4(70,24,70,24);}
   else if(name=="prep-chip"){t.maxTextureSize=256;t.spriteBorder=new Vector4(40,16,40,16);}
   else if(name=="prep-btn-close"||name=="prep-toggle-on"||name=="prep-toggle-off"||name=="prep-assess-line"){t.maxTextureSize=256;}
   else if(name.StartsWith("reward-")){t.maxTextureSize=1024;}
   if(name=="reward-modal-panel")t.spriteBorder=new Vector4(60,80,60,90);
   if(name=="reward-row-card"||name=="reward-row-card-claimed")t.spriteBorder=new Vector4(70,30,70,30);
   if(name=="reward-btn-scroll")t.spriteBorder=new Vector4(80,40,80,40);
   if(name=="reward-btn-claim")t.spriteBorder=new Vector4(80,36,80,36);
  }
  if(name.StartsWith("dungeon-node-")){t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=512;}
  if(name=="dungeon-btn-speed"){t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=256;t.spriteBorder=new Vector4(60,40,60,40);}
  if(name=="dungeon-tab-record"){t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=256;t.spriteBorder=new Vector4(40,24,40,24);}
  if(name=="shop-card"||name=="shop-footer-bar"||name=="codex-panel"||name=="codex-wide-card"||name=="codex-banner"||name.StartsWith("growth-card")||name.StartsWith("ruins-ch-")||name=="ruins-nav-bar"||name=="ruins-divider"||name=="prep-card"||name=="prep-divider"||name=="prep-title"){
   if(t.maxTextureSize<1024)t.maxTextureSize=1024;
  }
  if(name.StartsWith("talent-")&&name.Length==9&&char.IsDigit(name[7])&&char.IsDigit(name[8])||name.StartsWith("feedback-neutral-"))t.maxTextureSize=128;
  if(name.StartsWith("home-entry-"))t.maxTextureSize=256;
  if(assetPath.StartsWith("Assets/Resources/Game/Guxu/Expansion/Enemies/chapter-"))t.maxTextureSize=512;
  if(assetPath.StartsWith("Assets/Resources/Game/Guxu/Expansion/Scenes/"))t.maxTextureSize=2048;
  if(name.StartsWith("hud-"))t.maxTextureSize=256;
  if(name.StartsWith("effect-")||name=="talent-node-base")t.maxTextureSize=256;
  if(name=="talent-environment"||name=="battle-prep-panel"||name=="gem-workbench")t.maxTextureSize=2048;
  if(name=="gem-socket-base")t.maxTextureSize=256;
  if(name=="forge-environment")t.maxTextureSize=2048;
  if(name=="difficulty-path")t.maxTextureSize=1024;
  if(name=="difficulty-node")t.maxTextureSize=256;
  if(name=="tower-tier"||name=="loadout-altar")t.maxTextureSize=512;
 if(name.StartsWith("residence-btn-"))t.maxTextureSize=512;
 if(name.StartsWith("relic-btn-"))t.maxTextureSize=256;
 if(name=="relic-close")t.maxTextureSize=128;
 if(name=="close"){t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=128;}
 // 结算页换皮（批次 batchc1-20261126）：面板九宫格 border 64、统计框一图四用 border 30，其余原生尺寸显示。
 if(name=="panel-settlement"){t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=1024;t.spriteBorder=new Vector4(64,64,64,64);}
 if(name=="panel-stat-frame"){t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=256;t.spriteBorder=new Vector4(30,30,30,30);}
 if(name=="emblem-victory"||name=="emblem-defeat"||name=="title-result-victory"||name=="title-result-defeat"||name=="title-stage-scroll"){t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=1024;}
 if(name=="title-section"||name=="bg-unlock-banner"||name=="bg-double-banner"||name=="panel-chip-advice"){t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=256;}
 if(name=="btn-gold"){t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=256;t.spriteBorder=new Vector4(40,20,40,20);}
 if(name=="prep-btn-gold"){t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=256;t.spriteBorder=new Vector4(44,28,44,28);}
 if(name=="residence-panel"||name=="relic-modal-panel")t.maxTextureSize=1024;
 if(name=="residence-bg")t.maxTextureSize=2048;
 if(name=="residence-window"||name=="residence-plaque-title")t.maxTextureSize=512;
 if(name=="residence-plaque"||name=="residence-divider"||name=="residence-cloud")t.maxTextureSize=256;
 if(name=="residence-close")t.maxTextureSize=128;
 if(name=="bag-panel"||name=="gear-detail-panel")t.maxTextureSize=1024;
 if(name=="bag-slot"||name=="bag-badge"||name=="bag-divider"||name=="gear-detail-header")t.maxTextureSize=128;
 if(name=="bag-close"||name=="gear-detail-close")t.maxTextureSize=128;
 if(name.StartsWith("bag-btn-")||name.StartsWith("gear-btn-")||name=="bag-title"||name=="bag-header"||name=="gear-detail-iconbox")t.maxTextureSize=256;
  if(name.StartsWith("combat-")||name.StartsWith("settlement-")||name=="handbook-panel")t.maxTextureSize=512;
  // Portal v2（批次 batchc-20261126）：保 GUID 覆盖旧 384x384 内容，新原生 340-367 高需 Sprite 导入供 prefab 引用。
  if(name.StartsWith("dungeon-portal-")){t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.maxTextureSize=512;}
  if(name=="combat-skill-seal"||name=="combat-bar-frame"||name.StartsWith("state-")||name=="handbook-stat-tag"||name=="handbook-residence-insert")t.maxTextureSize=256;
  // Video 帧在上面已单独设 ASTC 1024/质量 100，不再覆盖。
  if(!assetPath.StartsWith("Assets/Resources/Game/Guxu/Vfx/Actions/Video/"))ApplyBuildCompression(t);
  if(assetPath!="Assets/Resources/"+Gxdl.GuxuItemIcons.Path+".png")return;
  var atlas=JsonUtility.FromJson<Atlas>(File.ReadAllText(System.IO.Path.ChangeExtension(assetPath,"json")));
  bool modern=atlas.width==903&&atlas.height==903&&atlas.entries.Length==90;
  if(!modern&&(atlas.width!=2172||atlas.height!=724||atlas.entries.Length!=84))throw new InvalidDataException("Unexpected item icon atlas dimensions or count.");
  t.maxTextureSize=modern?1024:4096;
  t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Multiple;t.spritePixelsPerUnit=100;
  var sheet=new SpriteMetaData[atlas.entries.Length];var names=new System.Collections.Generic.HashSet<string>();
  for(int i=0;i<sheet.Length;i++){
   var e=atlas.entries[i];if(!names.Add(e.key)||e.x<0||e.y<0||e.width<=0||e.height<=0||e.x+e.width>atlas.width||e.y+e.height>atlas.height||(modern&&(e.width!=125||e.height!=125)))throw new InvalidDataException("Invalid icon cell: "+e.key);
   sheet[i]=new SpriteMetaData{name=e.key,rect=new Rect(e.x,atlas.height-e.y-e.height,e.width,e.height),alignment=(int)SpriteAlignment.Center,pivot=new Vector2(.5f,.5f)};
  }
  // Unity 2022's importer still supports this serialized Sprite Editor sheet format.
#pragma warning disable CS0618
  t.spritesheet=sheet;
#pragma warning restore CS0618
 }
 // Default 仍保留 Uncompressed 以便编辑器像素级审图；Android 包统一 ASTC 6x6，把 RGBA32 的包体压到约 1/5。
 // 运行时没有任何 GetPixels/ReadPixels，压缩对玩法无影响；分辨率上限沿用各自规则，不额外降采样。
 internal static void ApplyBuildCompression(TextureImporter t){
  var android=t.GetPlatformTextureSettings("Android");
  android.overridden=true;android.maxTextureSize=t.maxTextureSize;android.format=TextureImporterFormat.ASTC_6x6;android.compressionQuality=50;android.allowsAlphaSplitting=false;
  t.SetPlatformTextureSettings(android);
 }
}

