using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace Gxdl {
public static class GuxuExperienceAccounts {
 public static bool Enabled {
  get {
   if(GuxuAccountConfig.LocalPasswordValidation)return true;
#if UNITY_EDITOR
   return true;
#else
   return GuxuPhoneTestLogin.Enabled;
#endif
  }
 }
 const string AccountsResource="Game/ExperienceAccounts/accounts";
 sealed class AccountEntry { public string username,password,profile; }
 static AccountEntry[] LoadAccounts(){
  var asset=Resources.Load<TextAsset>(AccountsResource);
  return ParseAccounts(!asset?null:asset.text);
 }
 static AccountEntry[] ParseAccounts(string json){
  if(string.IsNullOrWhiteSpace(json))throw new InvalidDataException("本地体验账号配置缺失，请重新安装完整客户端");
  const string invalid="本地体验账号配置错误，请重新安装完整客户端";
  Newtonsoft.Json.Linq.JArray rows;
  try{rows=Newtonsoft.Json.Linq.JArray.Parse(json);}
  catch(JsonException error){throw new InvalidDataException(invalid,error);}
  if(rows.Count!=3)throw new InvalidDataException(invalid);
  var entries=new AccountEntry[3];int index=0;
  var users=new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
  var profiles=new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
  foreach(var row in rows){
   if(!(row is Newtonsoft.Json.Linq.JObject item)||item["username"]?.Type!=Newtonsoft.Json.Linq.JTokenType.String||item["password"]?.Type!=Newtonsoft.Json.Linq.JTokenType.String||item["profile"]?.Type!=Newtonsoft.Json.Linq.JTokenType.String)throw new InvalidDataException(invalid);
   var entry=new AccountEntry{username=(string)item["username"],password=(string)item["password"],profile=(string)item["profile"]};
   if(!System.Text.RegularExpressions.Regex.IsMatch(entry.username,@"\A[A-Za-z0-9._@+\-]{3,64}\z")||string.IsNullOrEmpty(entry.password)||entry.password.Length>128||
    (entry.profile!="new"&&entry.profile!="mid"&&entry.profile!="high")||!users.Add(entry.username)||!profiles.Add(entry.profile))throw new InvalidDataException(invalid);
   entries[index++]=entry;
  }
  return entries;
 }
 public static void ValidateConfiguration(){LoadAccounts();}
 public static bool IsUsername(string username){
  if(!Enabled)return false;
  foreach(var entry in LoadAccounts())if(entry.username==username)return true;
  return false;
 }
 public static string Identity(string profile)=>"device-test:experience:v1:"+profile;
 public static string Scope(string profile)=>GuxuAccountConfig.Hash(Identity(profile));
 public static string Authenticate(string username,string password){
  if(!Enabled)return null;
  foreach(var entry in LoadAccounts())if(entry.username==username&&entry.password==password)return entry.profile;
  return null;
 }
 public static string Profile(string scope){
  if(!Enabled)return null;
  foreach(string profile in new[]{"new","mid","high"})if(Scope(profile)==scope)return profile;
  return null;
 }
 public static string Label(string profile)=>profile=="new"?"新手体验账号":profile=="mid"?"中级体验账号":"高级体验账号";
 public static GameRules LoadRules(OriginalConfig config){
  string profile=Profile(GameRules.AccountScope);
  if(profile==null)return new GameRules(config,GameRules.ReadSave());
  if(File.Exists(GameRules.SavePath)){
   var existing=GameRules.ReadSave();
   if(existing==null)throw new InvalidDataException("体验账号存档损坏，已保留原文件，请恢复备份后重试。");
   return new GameRules(config,existing);
  }
  // An interrupted first write must be recovered deliberately, never replaced by a fresh grant.
  if(Directory.Exists(Path.GetDirectoryName(GameRules.SavePath))&&Directory.GetFiles(Path.GetDirectoryName(GameRules.SavePath),Path.GetFileName(GameRules.SavePath)+".*").Length>0)throw new InvalidDataException("体验账号存在未恢复的存档文件，保留原文件供恢复。");
  SaveData initial=null;
  if(profile!="new"){
   var asset=Resources.Load<TextAsset>("Game/ExperienceAccounts/"+profile);
   if(!asset)throw new InvalidDataException("Missing experience account: "+profile);
   initial=JsonConvert.DeserializeObject<SaveData>(asset.text);GameRules.ValidateSave(initial);
   if(initial.rewardReceipts!=null)foreach(var receipt in initial.rewardReceipts)if(receipt.accountScope!=GameRules.AccountScope)throw new InvalidDataException("Experience receipt scope mismatch");
   initial.rewardDay=GameRules.Day(DateTime.UtcNow);
  }
  var rules=new GameRules(config,initial);rules.EnsureExpansion();rules.Store();return rules;
 }
}
}
