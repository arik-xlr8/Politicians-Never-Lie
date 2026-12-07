using System;
using System.Collections;
using System.Text;
using Fusion;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;
public sealed partial class LiveMcpBridge
{
    UnityWebRequest secretaryHttp;string secretaryJob;
    public void CancelSecretary(){secretaryJob=null;secretaryHttp?.Abort();}
    public void PrepareSecretary(PlayerRef owner,string id,int city,ElectionReportedVotes votes,int balance,SecretaryOpportunity choice,Action<string,string> complete)
    {CancelSecretary();secretaryJob=id;StartCoroutine(SecretaryExplanation(owner,id,city,votes,balance,choice,complete));}
    IEnumerator SecretaryExplanation(PlayerRef owner,string id,int city,ElectionReportedVotes votes,int balance,SecretaryOpportunity choice,Action<string,string> complete)
    {
        float limit=Time.realtimeSinceStartup+4.5f;
        while((busy||!Ready)&&Valid&&secretaryJob==id&&Time.realtimeSinceStartup<limit)yield return null;
        if(!Valid||busy||!Ready||secretaryJob!=id){complete(id,null);yield break;}
        yield return Publish();
        if(!Ready||!Valid||secretaryJob!=id||match.Phase!=MatchPhase.PhoneSpendingPending){complete(id,null);yield break;}
        bool ok=false;
        yield return Post("secretary-context",new {sessionId=session,preparationId=id,actor=owner.PlayerId,cityIndex=city,
            population=votes.Counted,firstVotes=votes.First,secondVotes=votes.Second,balance,usedMask=0,
            action=choice.Action,minBasisPoints=choice.MinBasisPoints,maxBasisPoints=choice.MaxBasisPoints,kind=(int)choice.Kind},null,(success,_)=>ok=success);
        if(!ok||!Valid||secretaryJob!=id||match.Phase!=MatchPhase.PhoneSpendingPending){complete(id,null);yield break;}
        using(var request=new UnityWebRequest("http://127.0.0.1:5166/api/commander/secretary-explain","POST"))
        {
            secretaryHttp=request;requests.Add(request);request.timeout=4;
            request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(new {preparationId=id})));
            request.downloadHandler=new DownloadHandlerBuffer();request.SetRequestHeader("Content-Type","application/json");
            request.SetRequestHeader("X-PNL-Host-Key",key);request.SetRequestHeader("Authorization","Bearer "+(owner==match.PlayerOne?credentials.one:credentials.two));
            yield return request.SendWebRequest();requests.Remove(request);secretaryHttp=null;
            string text=null;
            if(request.result==UnityWebRequest.Result.Success)try{var data=JObject.Parse(request.downloadHandler.text);if((string)data["preparationId"]==id)text=(string)data["explanation"];}catch(Exception){}
            if(Valid&&secretaryJob==id&&match.Phase==MatchPhase.PhoneSpendingPending)complete(id,text);
        }
    }
}
