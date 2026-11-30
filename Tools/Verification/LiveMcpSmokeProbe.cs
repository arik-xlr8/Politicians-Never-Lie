using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using Newtonsoft.Json.Linq;
using UnityEngine;

// Isolated test build only. Real Fusion peers -> Host bridge -> actual MCP SDK.
public sealed class LiveMcpSmokeProbe : MonoBehaviour
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    string role, folder, room, previousSession;
    FusionLauncher launcher; NetworkRunner runner; MatchController match;
    static string Arg(string n) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a,n); return i < 0 ? null : a[i+1]; }
    static object Field(object o,string n) => o.GetType().GetField(n,Hidden).GetValue(o);
    static object Call(object o,string n,params object[] args) => o.GetType().GetMethod(n,Hidden).Invoke(o,args);
    void Set(string n,object v) => typeof(MatchController).GetProperty(n).SetValue(match,v);
    void Need(bool condition,string message) { if(!condition) throw new Exception(message); }
    void Log(string message) => File.AppendAllText(Path.Combine(folder,role+"-result.txt"),message+"\n");
    void Mark(string step) => File.WriteAllText(Path.Combine(folder,role+"-"+step),"ok");
    bool Both(string step) => File.Exists(Path.Combine(folder,"host-"+step)) && File.Exists(Path.Combine(folder,"client-"+step));
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if(Arg("-m1Role")!=null)new GameObject("REMOVABLE M1 FIXTURE").AddComponent<LiveMcpSmokeProbe>(); }
    void Start()
    {
        role=Arg("-m1Role");folder=Arg("-m1Folder");room=Arg("-m1Room");
        Application.runInBackground=true;Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
        launcher=FindFirstObjectByType<FusionLauncher>();
        launcher.GetType().GetField("playerName",Hidden).SetValue(launcher,role=="host"?"Çağrı":"Şule");
        StartCoroutine(Guard(Run()));
    }
    IEnumerator Guard(IEnumerator routine)
    {
        while(true){object next;try{if(!routine.MoveNext())break;next=routine.Current;}catch(Exception e){Log("FAIL "+e);Application.Quit(1);yield break;}yield return next;}
        Log("PASS COMPLETE real Fusion to Host to MCP; cleanup/new session");Application.Quit(0);
    }
    IEnumerator Wait(Func<bool> condition,string why,float timeout=40)
    { float end=Time.realtimeSinceStartup+timeout;while(!condition()){Need(Time.realtimeSinceStartup<end,why);yield return null;} }
    IEnumerator Connect(string suffix)
    {
        launcher.GetType().GetField("roomName",Hidden).SetValue(launcher,room+suffix);
        Call(launcher,"StartConnection",role=="host"?GameMode.Host:GameMode.Client);
        yield return Safe(Wait(()=>{runner=Field(launcher,"runner") as NetworkRunner;return runner!=null&&runner.IsRunning;},"runner"));
        yield return Safe(Wait(()=>{match=runner.GetAllBehaviours<MatchController>().FirstOrDefault();return match!=null&&match.IsUsable;},"match"));
        if(role=="host"){match.Evaluator.enabled=false;Call(match.Evaluator,"StopRequests");}
        yield return Safe(Wait(()=>match.HasDisplayName(match.PlayerOne)&&match.HasDisplayName(match.PlayerTwo),"names"));
        if(role=="client")Need(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("PNL_MCP_HOST_KEY")),"Client received Host credential");
    }
    // Nested exceptions must bubble without treating successful subroutines as process completion.
    IEnumerator Safe(IEnumerator routine)
    { while(true){object next;try{if(!routine.MoveNext())yield break;next=routine.Current;}catch(Exception e){Log("FAIL "+e);Application.Quit(1);yield break;}yield return next;} }
    IEnumerator ReadAll(string stage)
    {
        for(int i=0;i<5;i++)
        {
            string result=null;Action<int,string> got=(_,json)=>result=json;match.LiveToolCompleted+=got;
            float end=Time.realtimeSinceStartup+20;
            do
            {
                result=null;yield return new WaitForSeconds(role=="host"?1.15f:1.35f);
                int id=match.RequestLiveTool((LiveMatchTool)i,i==4?"Ollama Photon "+new string('ş',130):"");Need(id>0,"Request busy");
                yield return Safe(Wait(()=>result!=null,"MCP response",7));
                Need(Time.realtimeSinceStartup<end,"MCP tool unavailable: "+result);
            }while(JObject.Parse(result)["error"]!=null);
            match.LiveToolCompleted-=got;
            File.WriteAllText(Path.Combine(folder,role+"-"+stage+"-tool"+i+".json"),result);
            Need(!result.Contains("847193")&&!result.Contains("PartyCredits")&&!result.Contains("futureCityVotes")&&!result.Contains("isMock\":true"),"private/mock leak");
            var j=JObject.Parse(result);
            if(i<4)
            {
                Need((long)j["revision"]>0,"revision");string sid=(string)j["sessionId"];
                if(stage=="new")Need(sid!=previousSession,"Old session reused");else previousSession=sid;
            }
            if(i==0){if(match.CurrentCityIndex<0)Need(j["city"].Type==JTokenType.Null,"Fake lobby city");else Need((string)j["city"]["name"]==MatchCityGenerator.CityName(match.Cities[match.CurrentCityIndex].CityId)&& (int)j["city"]["population"]==match.Cities[match.CurrentCityIndex].Voters,"Wrong live city");}
            if(i==1){Need((string)j["players"][0]["name"]=="Çağrı"&&(string)j["players"][1]["name"]=="Şule","Names");if(stage=="speech"||stage=="city2")Need((float)j["players"][0]["overall"]["communist"]==47,"Overall not live");}
            if(i==2){Need((string)j["phase"]["name"]==match.Phase.ToString(),"Phase not live");if(stage=="speech")Need((int)j["phase"]["speaker"]==match.CurrentSpeaker.PlayerId,"Speaker identity");}
            if(i==3)Need(j["events"].Count()>0,"Events absent");
            if(i==4)Need(j["passages"].Count()>0,"BM25 missing");
            Log("PASS "+stage+" tool="+i+" bytes="+result.Length);
        }
        Mark(stage);yield return Safe(Wait(()=>Both(stage),"peer stage "+stage));
    }
    IEnumerator Run()
    {
        yield return Safe(Connect(""));yield return Safe(ReadAll("lobby"));
        if(role=="host")Call(match,"ReportAIReadiness",true,"CONTROLLED M1");
        match.SetLocalReady(true);
        yield return Safe(Wait(()=>match.Phase==MatchPhase.CityPreparation,"preparation"));
        if(role=="host")Set("PhaseTimer",TickTimer.CreateFromSeconds(runner,115));
        yield return Safe(ReadAll("prep"));
        if(role=="host")
        {
            Set("FirstOverall",new RallyPublicOverall{Established=true,Communist=47,Capitalist=22,Liberal=31,Socialist=25,Democrat=63,Fascist=2,CompletedSpeeches=1});
            typeof(MatchController).GetField("ownBalance",Hidden).SetValue(match,847193);
            Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));
        }
        yield return Safe(Wait(()=>match.Phase==MatchPhase.RallySpeech,"speech"));yield return Safe(ReadAll("speech"));
        if(role=="host") { Set("CompletedCities",1);Set("Phase",MatchPhase.WaitingForBothPlayersReady);Set("PhaseTimer",TickTimer.None); }
        yield return Safe(Wait(()=>match.Phase==MatchPhase.WaitingForBothPlayersReady,"Ready boundary"));match.ReadyForNextCity();
        yield return Safe(Wait(()=>match.CurrentCityIndex==1&&match.Phase==MatchPhase.CityPreparation,"next city"));
        if(role=="host")Set("PhaseTimer",TickTimer.CreateFromSeconds(runner,115));
        yield return Safe(ReadAll("city2"));
        int replies=0;Action<int,string> handler=(_,__)=>replies++;match.LiveToolCompleted+=handler;
        Call(match,"RPC_RequestLiveTool",match.TranscriptSession.ToString(),1,(byte)0,new byte[0],default(RpcInfo));
        Call(match,"RPC_RequestLiveTool","stale-session",999,(byte)0,new byte[0],default(RpcInfo));
        yield return new WaitForSeconds(1.5f);Need(replies==0,"Replay accepted");match.LiveToolCompleted-=handler;Log("PASS duplicate/stale RPC rejection");
        if(role=="client"){Call(launcher,"LeaveSession");Mark("left");}
        else {yield return Safe(Wait(()=>match.Phase==MatchPhase.Cancelled,"disconnect cancellation"));yield return Safe(Wait(()=>match.GetComponent<LiveMcpBridge>().Status=="closed","bridge revocation",8));Log("PASS disconnect cancellation and bridge revocation");Call(launcher,"LeaveSession");Mark("left");}
        yield return Safe(Wait(()=>Field(launcher,"runner")==null&&!(bool)Field(launcher,"stopping")&&Both("left"),"cleanup"));
        Need(FindObjectsByType<NetworkRunner>(FindObjectsSortMode.None).Length==0,"orphan runner");
        if(role=="client")yield return new WaitForSeconds(3);
        yield return Safe(Connect("-new"));yield return Safe(ReadAll("new"));
        Call(launcher,"LeaveSession");yield return Safe(Wait(()=>Field(launcher,"runner")==null,"final cleanup"));
    }
}
