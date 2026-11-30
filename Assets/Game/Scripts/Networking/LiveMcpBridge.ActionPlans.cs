using System;
using System.Collections;
using System.Text;
using Fusion;
using Newtonsoft.Json;
using UnityEngine.Networking;

public sealed partial class LiveMcpBridge
{
    internal bool PlanBindingValid(string boundSession,long boundRevision)=>Valid&&Ready&&session==boundSession&&boundRevision>0&&boundRevision<=revision;
    public void AskPhonePlan(PlayerRef caller,int request,string question)
    {
        if(!Valid||!Ready||match.Phase!=MatchPhase.ElectionCounting||assistantHttp!=null)
        {match.DeliverAssistant(caller,request,"{\"error\":\"assistant_unavailable\"}");return;}
        StartCoroutine(PhonePlanCall(caller,request,question));
    }
    IEnumerator PhonePlanCall(PlayerRef caller,int id,string question)
    {
        string active=session;int city=match.ElectionCityIndex;
        assistantCaller=caller;assistantRequest=id;assistantPhase=match.Phase;assistantCity=match.CurrentCityIndex;assistantSpeech=match.CurrentSpeechIndex;
        using(var request=new UnityWebRequest("http://127.0.0.1:5166/api/commander/propose-phone","POST"))
        {
            assistantHttp=request;requests.Add(request);
            request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(new {question})));
            request.downloadHandler=new DownloadHandlerBuffer();request.timeout=24;
            request.SetRequestHeader("Content-Type","application/json");request.SetRequestHeader("Authorization","Bearer "+(caller==match.PlayerOne?credentials.one:credentials.two));
            yield return request.SendWebRequest();
            string result="{\"error\":\"assistant_interrupted\"}";
            if(Valid&&active==session&&match.Phase==MatchPhase.ElectionCounting&&match.ElectionCityIndex==city)
            {
                if(request.result==UnityWebRequest.Result.Success)
                    try{result=match.RegisterPhonePlan(caller,id,request.downloadHandler.text,session,revision);}catch(Exception){result="{\"error\":\"invalid_plan\"}";}
                else if(request.responseCode==429)result="{\"error\":\"assistant_busy\"}";
                else if(request.responseCode==422)result="{\"error\":\"invalid_plan\"}";
                match.DeliverAssistant(caller,id,result);
            }
            requests.Remove(request);assistantHttp=null;
        }
    }
}
