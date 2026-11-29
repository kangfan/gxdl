using System;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine.Networking;

namespace Gxdl {
public static class GuxuSocialApi {
 public static async Task<JObject> Request(string url,string token,string action,object payload,Func<bool> current=null){
  if(!GuxuAccountSession.SocialAddressAllowed(url)||string.IsNullOrEmpty(token))throw new GuxuAccountException("请连接账号服务后重试");
  using(var request=new UnityWebRequest(url.TrimEnd('/')+"/v1/social/"+action,"POST")){
   request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(payload)));request.downloadHandler=new DownloadHandlerBuffer();request.timeout=15;request.redirectLimit=0;
   request.SetRequestHeader("Content-Type","application/json");request.SetRequestHeader("Authorization","Bearer "+token);
   var operation=request.SendWebRequest();
   while(!operation.isDone){if(current!=null&&!current()){request.Abort();throw new OperationCanceledException();}await Task.Yield();}
   if(current!=null&&!current())throw new OperationCanceledException();
   JObject reply=null;try{reply=JObject.Parse(request.downloadHandler.text);}catch(JsonException){}
   if(request.result!=UnityWebRequest.Result.Success){
    string message=(string)reply?["message"];
    if(string.IsNullOrWhiteSpace(message)||message.Length>150||!System.Text.RegularExpressions.Regex.IsMatch(message,@"[\p{IsCJKUnifiedIdeographs}]")||System.Text.RegularExpressions.Regex.IsMatch(message,@"[A-Za-zＡ-Ｚａ-ｚ]"))message="社交服务连接失败，请稍后重试";
    throw new GuxuAccountException(message,Math.Max(0,Math.Min(86400,(int?)reply?["retryAfterSeconds"]??0)),request.responseCode);
   }
   if(reply==null)throw new GuxuAccountException("社交服务返回异常，请重试");
   return reply;
  }
 }
}
}
