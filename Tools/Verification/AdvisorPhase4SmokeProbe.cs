using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using Newtonsoft.Json.Linq;
using UnityEngine;

// Isolated test build only. Real Fusion peers -> Host bridge -> actual MCP SDK.
public sealed class AdvisorPhase4SmokeProbe : MonoBehaviour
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
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if(Arg("-m2Role")!=null)new GameObject("REMOVABLE M2 FIXTURE").AddComponent<AdvisorPhase4SmokeProbe>(); }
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
        if(role=="host")
        {
            Set("FirstOverall",new RallyPublicOverall{Established=true,Communist=10,Capitalist=20,Liberal=30,Socialist=40,Democrat=50,Fascist=0,CompletedSpeeches=1});
            Set("SecondOverall",new RallyPublicOverall{Established=true,Communist=55,Capitalist=15,Liberal=20,Socialist=25,Democrat=10,Fascist=5,CompletedSpeeches=1});
            typeof(MatchController).GetField("ownBalance",Hidden).SetValue(match,847193);
        }
        yield return Safe(Wait(()=>match.FirstOverall.Established && match.SecondOverall.Established,"public Overall"));
        Mark("prepared");yield return Safe(Wait(()=>Both("prepared"),"preparation sync"));
        if(role=="host")
        {
            File.WriteAllText(Path.Combine(folder,"public-city1.json"),Newtonsoft.Json.JsonConvert.SerializeObject(Call(match.GetComponent<LiveMcpBridge>(),"Projection",1L)));
            if(Arg("-phase4Resume")==null) yield return Safe(Ask("personal","Bu şehirde mevcut Overall profilimi koruyarak neye odaklanmalıyım? Şehir dağılımını ve Overall güncelleme kuralını birlikte değerlendir.",new[]{"get_current_city_public","get_public_overall_profiles","search_game_knowledge"}));
            Mark("personal");
        }
        else
        {
            yield return Safe(Wait(()=>File.Exists(Path.Combine(folder,"host-personal")),"Host advice",100));
            if(Arg("-phase4Resume")==null) yield return Safe(Ask("personal","30 saniyelik konuşmamı bu şehirde kendi Overall profilime uygun nasıl yapılandırmalıyım?",new[]{"get_current_city_public","get_public_overall_profiles","search_game_knowledge"}));
            Mark("personal");
        }
        yield return Safe(Wait(()=>Both("personal"),"personal advice",100));
        Need(match.Phase==MatchPhase.CityPreparation&&match.FirstOverall.Communist==10&&match.SecondOverall.Communist==55,"advice mutated state");
        if(role=="host")Need((int)Field(match,"ownBalance")==847193,"finance mutation");
        Call(launcher,"SelectPanel",RallyHudPanel.None);match.ReadyForTransition();
        yield return Safe(Wait(()=>match.Phase==MatchPhase.RallySpeech,"Ready despite advisor"));
        Need(match.AssistantReply==null,"old advice remained current");
        Mark("stage-observed");yield return Safe(Wait(()=>Both("stage-observed"),"both observed speech"));
        // Controlled completed-turn fixture, no paid speech evaluation. Exercises own-feedback allowlist.
        if(role=="host")
        {
            match.SlotOutcomes.Set(match.CurrentCityIndex*MatchController.SpeechesPerCity+match.CurrentSpeechIndex,(byte)RallySlotOutcome.Valid);Set("Phase",MatchPhase.RoleTransition);
            var records=(System.Collections.Generic.List<RallyEvaluationRecord>)Field(match.Evaluator,"records"); records.Clear();
            foreach(var player in new[]{match.PlayerOne,match.PlayerTwo}) {
                var id=new RallyAIIdentity{requestId=Guid.NewGuid().ToString("N"),match=match.TranscriptSession.ToString(),city=match.CurrentCityIndex,speech=match.CurrentSpeechIndex,startTick=match.SpeechStartTick,player=player.PlayerId,role=player==match.CurrentSpeaker?"Speaker":"Counterpropagandist",segment=-1,final=true};
                var record=new RallyEvaluationRecord(id,"CONTROLLED transcript not sent to advisor", "",Time.realtimeSinceStartup);
                record.Status=RallyAIStatus.Complete;record.Result=new RallyAIResult(62,new[]{10,20,30,40,50,0},new[]{60,70,40,80,50},player==match.PlayerOne?"Somut vaatleri gerekçelendirmek geliştirilebilir.":"OPPONENT_PRIVATE_FEEDBACK_CANARY",new string[6],"CONTROLLED",0,0);records.Add(record);
            }
        }
        yield return Safe(Wait(()=>match.Phase==MatchPhase.RoleTransition,"review feedback"));
        if(role=="host"){
            if(Arg("-phase4Resume")==null) yield return Safe(Ask("feedback","Son değerlendirmemden ne öğrenebilirim? 30 saniyelik konuşmada neyi geliştirmeliyim?",new[]{"search_game_knowledge"}));
            Need(match.AssistantReply==null || !match.AssistantReply.Contains("OPPONENT_PRIVATE_FEEDBACK_CANARY"),"other feedback leaked");Mark("feedback");
        }
        yield return Safe(Wait(()=>File.Exists(Path.Combine(folder,"host-feedback")),"feedback reply",100));
        if(role=="host"){
            Set("CurrentSpeechIndex",1); match.SlotOutcomes.Set(1,(byte)RallySlotOutcome.Valid); Set("CompletedCities",1); Set("Phase",MatchPhase.RallyComplete);
            Set("SecondOverall",new RallyPublicOverall{Established=true,Communist=25,Capitalist=15,Liberal=20,Socialist=65.4f,Democrat=30,Fascist=5,CompletedSpeeches=2});
        }
        yield return Safe(Wait(()=>match.Phase==MatchPhase.RallyComplete,"summary"));
        Call(launcher,"SelectPanel",RallyHudPanel.None);match.ReadyForTransition();
        yield return Safe(Wait(()=>match.CurrentCityIndex==1&&match.Phase==MatchPhase.CityPreparation,"real next-city Ready"));
        if(role=="host")File.WriteAllText(Path.Combine(folder,"public-city2.json"),Newtonsoft.Json.JsonConvert.SerializeObject(Call(match.GetComponent<LiveMcpBridge>(),"Projection",1L)));
        if(role=="client"){
            yield return Safe(Ask("city2","Şimdiki şehir dağılımı ve benim güncel Overall profilim arasındaki fark ne; tutarlılığımı korumak için neye odaklanayım?",new[]{"get_current_city_public","get_public_overall_profiles","search_game_knowledge"}));
            Need(match.AssistantReply.Contains(MatchCityGenerator.CityName(match.Cities[1].CityId)),"stale city"); Mark("city2");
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
