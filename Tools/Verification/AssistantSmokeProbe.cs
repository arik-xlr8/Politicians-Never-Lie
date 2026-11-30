using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using Newtonsoft.Json.Linq;
using UnityEngine;

// Isolated test build only. Real Fusion peers -> Host bridge -> actual MCP SDK.
public sealed class AssistantSmokeProbe : MonoBehaviour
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
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if(Arg("-m2Role")!=null)new GameObject("REMOVABLE M2 FIXTURE").AddComponent<AssistantSmokeProbe>(); }
    void Start()
    {
        role=Arg("-m2Role");folder=Arg("-m2Folder");room=Arg("-m2Room");
        Application.runInBackground=true;Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
        launcher=FindFirstObjectByType<FusionLauncher>();
        launcher.GetType().GetField("playerName",Hidden).SetValue(launcher,role=="host"?"Çağrı":"Şule");
        StartCoroutine(Guard(Run()));
    }
    public static void Record(string raw)
    {
        string target=Arg("-m2Folder");
        if(target!=null)File.WriteAllText(Path.Combine(target,"model-response-"+Guid.NewGuid().ToString("N")+".json"),raw);
    }
    IEnumerator ReadM1()
    {
        for(int i=0;i<5;i++)
        {
            string result=null;Action<int,string> received=(_,text)=>result=text;match.LiveToolCompleted+=received;
            float end=Time.realtimeSinceStartup+20;
            do
            {
                yield return new WaitForSeconds(role=="host"?1.15f:1.35f);result=null;
                Need(match.RequestLiveTool((LiveMatchTool)i,i==4?"Overall güncelleme":"")>0,"M1 request blocked");
                yield return Safe(Wait(()=>result!=null,"M1 read",10));Need(Time.realtimeSinceStartup<end,"M1 unavailable");
            }while(JObject.Parse(result)["error"]!=null);
            match.LiveToolCompleted-=received;File.WriteAllText(Path.Combine(folder,role+"-m1-tool"+i+".json"),result);
            Need(!result.Contains("847193")&&!result.Contains("privatePurchase")&&!result.Contains("futureCityVotes"),"M1 privacy");
            if(i==4)Need((bool)JObject.Parse(result)["gameplayRulesApproved"],"M2 corpus inactive");
        }
        Log("PASS all five M1 tools through real Fusion gateway");Mark("m1");yield return Safe(Wait(()=>Both("m1"),"peer M1"));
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
    IEnumerator Capture(string name)
    {
        Call(launcher,"SelectPanel",RallyHudPanel.Assistant);
        yield return new WaitForSeconds(1);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder,role+"-"+name+".png"));
        Log("CAPTURE "+name+" "+Screen.width+"x"+Screen.height);
        yield return new WaitForSeconds(.3f);
    }
    IEnumerator Ask(string name,string question,string[] expected)
    {
        yield return Safe(Wait(()=>role=="client"||match.GetComponent<LiveMcpBridge>().Ready,"bridge",15));
        yield return new WaitForSeconds(2);
        launcher.GetType().GetField("assistantQuestion",Hidden).SetValue(launcher,question);
        Call(launcher,"SelectPanel",RallyHudPanel.Assistant);
        float started=Time.realtimeSinceStartup;
        Need(match.AskAssistant(question),"question rejected");
        Need(!match.AskAssistant(question),"duplicate request admitted");
        yield return Safe(Wait(()=>!match.AssistantPending,"assistant deadline",98));
        string raw=match.AssistantReply;File.WriteAllText(Path.Combine(folder,role+"-"+name+".json"),raw);
        var json=JObject.Parse(raw);Need(json["error"]==null,"assistant failed: "+raw);
        Need(!(bool)json["partial"],"partial answer: "+raw);
        foreach(string tool in expected)Need(json["tools"].Values<string>().Contains(tool),"missing tool: "+tool);
        Need(!raw.Contains("847193")&&!raw.Contains("privatePurchase")&&!raw.Contains("futureCityVotes")&&!raw.Contains("sessionId"),"private/internal leak");
        Need(!raw.Contains("X-PNL")&&!raw.Contains("Bearer"),"credentials leaked");
        Log("PASS "+name+" seconds="+(Time.realtimeSinceStartup-started).ToString("F3")+" tools="+string.Join(",",json["tools"].Values<string>()));
        yield return Safe(Capture(name));
    }
    IEnumerator Run()
    {
        yield return Safe(Connect(""));
        yield return Safe(ReadM1());
        yield return Safe(Capture("lobby"));Mark("lobby");yield return Safe(Wait(()=>Both("lobby"),"lobby capture"));
        if(role=="host")Call(match,"ReportAIReadiness",true,"CONTROLLED M2");
        match.SetLocalReady(true);
        yield return Safe(Wait(()=>match.Phase==MatchPhase.CityPreparation,"preparation"));
        if(role=="host")Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));
        yield return Safe(Wait(()=>match.Phase==MatchPhase.RallySpeech && runner.TryGetPlayerObject(match.PlayerOne,out var first)&&first!=null&&runner.TryGetPlayerObject(match.PlayerTwo,out var second)&&second!=null,"real player spawn"));
        if(role=="host")
        {
            Set("FirstOverall",new RallyPublicOverall{Established=true,Communist=47,Capitalist=22,Liberal=31,Socialist=25,Democrat=63,Fascist=2,CompletedSpeeches=1});
            typeof(MatchController).GetField("ownBalance",Hidden).SetValue(match,847193);
            Set("CompletedCities",1);Set("Phase",MatchPhase.WaitingForBothPlayersReady);Set("PhaseTimer",TickTimer.None);
        }
        yield return Safe(Wait(()=>match.Phase==MatchPhase.WaitingForBothPlayersReady,"Ready boundary"));
        if(role=="host")File.WriteAllText(Path.Combine(folder,"public-city1.json"),Newtonsoft.Json.JsonConvert.SerializeObject(Call(match.GetComponent<LiveMcpBridge>(),"Projection",1L)));
        string city=MatchCityGenerator.CityName(match.Cities[0].CityId);
        if(role=="host")
        {
            yield return Safe(Ask("compound","Bu şehrin kamusal ideoloji dağılımını ve iki oyuncunun Overall profillerini incele. Overall güncelleme kurallarına göre tutarlı konuşma için öneri ver.",new[]{"get_current_city_public","get_public_overall_profiles","search_game_knowledge"}));
            Need(match.AssistantReply.Contains(city),"Current city omitted");Mark("compound");
        }
        else
        {
            yield return Safe(Wait(()=>File.Exists(Path.Combine(folder,"host-compound")),"Host question",100));
            yield return Safe(Ask("knowledge","Oyunumuzda sosyalizm ideoloji ekseni neyi temsil ediyor?",new[]{"search_game_knowledge"}));
            Need(JObject.Parse(match.AssistantReply)["tools"].Count()==1,"knowledge-only overfetch");Mark("knowledge");
        }
        yield return Safe(Wait(()=>File.Exists(Path.Combine(folder,"client-knowledge")),"Client question",100));
        Log("PASS no gameplay mutation during optional questions");
        Need(match.Phase==MatchPhase.WaitingForBothPlayersReady&&match.CurrentCityIndex==0,"assistant changed phase");
        Need(match.FirstOverall.Communist==47,"assistant changed Overall");
        if(role=="host")Need((int)Field(match,"ownBalance")==847193,"assistant changed finance canary");
        Call(launcher,"SelectPanel",RallyHudPanel.None);match.ReadyForNextCity();
        yield return Safe(Wait(()=>match.CurrentCityIndex==1&&match.Phase==MatchPhase.CityPreparation,"real Ready gate"));
        if(role=="host"){Set("CompletedCities",2);Set("Phase",MatchPhase.WaitingForBothPlayersReady);Set("PhaseTimer",TickTimer.None);}
        yield return Safe(Wait(()=>match.Phase==MatchPhase.WaitingForBothPlayersReady&&match.CurrentCityIndex==1,"changed public state"));
        if(role=="host")File.WriteAllText(Path.Combine(folder,"public-city2.json"),Newtonsoft.Json.JsonConvert.SerializeObject(Call(match.GetComponent<LiveMcpBridge>(),"Projection",1L)));
        if(role=="client")
        {
            yield return Safe(Ask("city2","Şu an hangi şehirdeyiz ve kamusal ideoloji dağılımı nasıl?",new[]{"get_current_city_public"}));
            Need(match.AssistantReply.Contains(MatchCityGenerator.CityName(match.Cities[1].CityId)),"stale city answer");Mark("city2");
        }
        yield return Safe(Wait(()=>File.Exists(Path.Combine(folder,"client-city2")),"city2 response",100));
        // Cancel before delivery, then stale/duplicate requests must not start a new result.
        if(role=="host")
        {
            yield return new WaitForSeconds(2);Need(match.AskAssistant("Overall güncelleme kuralları?"),"cancel request");match.CancelAssistant();
            Need(!match.AssistantPending,"cancel failed");
            Call(match,"RPC_AskAssistant",match.TranscriptSession.ToString(),1,System.Text.Encoding.UTF8.GetBytes("replay"),default(RpcInfo));
            Call(match,"RPC_AskAssistant","stale",999,System.Text.Encoding.UTF8.GetBytes("forged"),default(RpcInfo));
            yield return new WaitForSeconds(2);Need(match.AssistantReply.Contains("assistant_interrupted"),"late reply after cancel");Mark("cancel");
        }
        yield return Safe(Wait(()=>File.Exists(Path.Combine(folder,"host-cancel")),"cancel"));
        if(role=="client"){Call(launcher,"LeaveSession");Mark("left");}
        else {yield return Safe(Wait(()=>match.Phase==MatchPhase.Cancelled,"disconnect cancellation"));yield return Safe(Wait(()=>match.GetComponent<LiveMcpBridge>().Status=="closed","bridge revocation",8));Log("PASS disconnect cancellation and bridge revocation");Call(launcher,"LeaveSession");Mark("left");}
        yield return Safe(Wait(()=>Field(launcher,"runner")==null&&!(bool)Field(launcher,"stopping")&&Both("left"),"cleanup"));
        Need(FindObjectsByType<NetworkRunner>(FindObjectsSortMode.None).Length==0,"orphan runner");
        if(role=="client")yield return new WaitForSeconds(3);
        yield return Safe(Connect("-new"));Need(match.AssistantReply==null&&!match.AssistantPending,"cross-session reply");
        Mark("new");yield return Safe(Wait(()=>Both("new"),"new session"));
        Call(launcher,"LeaveSession");yield return Safe(Wait(()=>Field(launcher,"runner")==null,"final cleanup"));
    }
}
