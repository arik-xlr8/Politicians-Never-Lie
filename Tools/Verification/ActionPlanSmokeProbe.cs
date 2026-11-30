using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using Newtonsoft.Json.Linq;
using UnityEngine;

// Isolated test build only. Real Fusion peers -> Host bridge -> actual MCP SDK.
public sealed class ActionPlanSmokeProbe : MonoBehaviour
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    string role, folder, room, previousSession;
    FusionLauncher launcher; NetworkRunner runner; MatchController match;
    static string Arg(string n) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a,n); return i < 0 ? null : a[i+1]; }
    static object Field(object o,string n) => o.GetType().GetField(n,Hidden).GetValue(o);
    static object Call(object o,string n,params object[] args) => (o.GetType().GetMethod(n,Hidden|BindingFlags.Public) ?? throw new Exception("Missing fixture method "+n)).Invoke(o,args);
    void Set(string n,object v) => typeof(MatchController).GetProperty(n).SetValue(match,v);
    void Need(bool condition,string message) { if(!condition) throw new Exception(message); }
    void Log(string message) => File.AppendAllText(Path.Combine(folder,role+"-result.txt"),message+"\n");
    void Mark(string step) => File.WriteAllText(Path.Combine(folder,role+"-"+step),"ok");
    bool Both(string step) => File.Exists(Path.Combine(folder,"host-"+step)) && File.Exists(Path.Combine(folder,"client-"+step));
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if(Arg("-m3Role")!=null)new GameObject("REMOVABLE M3 FIXTURE").AddComponent<ActionPlanSmokeProbe>(); }
    void Start()
    {
        role=Arg("-m3Role");folder=Arg("-m3Folder");room=Arg("-m3Room");
        Application.runInBackground=true;Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
        launcher=FindFirstObjectByType<FusionLauncher>();
        launcher.GetType().GetField("playerName",Hidden).SetValue(launcher,role=="host"?"Çağrı":"Şule");
        StartCoroutine(Guard(Run()));
    }
    public static void Record(string raw)
    {
        string target=Arg("-m3Folder");
        if(target!=null)File.WriteAllText(Path.Combine(target,"model-response-"+Guid.NewGuid().ToString("N")+".json"),raw);
    }
    IEnumerator Guard(IEnumerator routine)
    {
        while(true){object next;try{if(!routine.MoveNext())break;next=routine.Current;}catch(Exception e){Log("FAIL "+e);Application.Quit(1);yield break;}yield return next;}
        Log("PASS COMPLETE M3 actual Fusion approvals, rejection, replay, privacy and lifecycle");Application.Quit(0);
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
    System.Collections.Generic.Dictionary<int,RallyCityVoteSnapshot> Votes => (System.Collections.Generic.Dictionary<int,RallyCityVoteSnapshot>)Field(match,"cityVoteSnapshots");
    RallyPoliticalProgress Progress=>(RallyPoliticalProgress)Field(match,"politicalProgress");
    string VotesHash()=>PhoneActionPlan.Digest(Newtonsoft.Json.JsonConvert.SerializeObject(Votes.Select(p=>new{p.Key,p.Value.CityId,p.Value.Population,p.Value.FirstVotes,p.Value.SecondVotes})));
    void FieldSet(object o,string name,object value)=>o.GetType().GetField(name,Hidden).SetValue(o,value);
    void ResetCounting()
    {
        Set("ElectionCityIndex",0);Set("ElectionStartTick",runner.Tick.Raw);Set("ElectionDurationTicks",30*runner.TickRate);
        Set("Phase",MatchPhase.ElectionCounting);Set("PhaseTimer",TickTimer.CreateFromSeconds(runner,30));
        Call(launcher,"EnsureElectionRoom");Need(match.GetComponent<RallyPlayerSpawner>().PositionPlayersForElection(),"election placement");
        FieldSet(match,"electionPlan",new ElectionCountPlan(Votes[0],52));FieldSet(match,"phoneLedger",null);FieldSet(match,"phoneLedgerCity",-1);
        ((System.Collections.IDictionary)Field(match,"adjustedCityResults")).Clear();((System.Collections.IDictionary)Field(match,"phonePlans")).Clear();
        Set("FirstPhoneInUse",(NetworkBool)false);Set("SecondPhoneInUse",(NetworkBool)false);Progress.Balances[0]=Progress.Balances[1]=4800;
    }
    void ApproveRaw(string json,bool approve)
    {
        var j=JObject.Parse(json);Call(match,"RPC_DecideActionPlan",match.TranscriptSession.ToString(),(string)j["plan"]["proposalId"],(string)j["digest"],(long)j["plan"]["revision"],(NetworkBool)approve,default(RpcInfo));
    }
    IEnumerator Run()
    {
        yield return Safe(Connect(""));
        if(role=="host")Call(match,"ReportAIReadiness",true,"CONTROLLED M3");match.SetLocalReady(true);
        yield return Safe(Wait(()=>match.Phase==MatchPhase.CityPreparation,"preparation"));Mark("prep");yield return Safe(Wait(()=>Both("prep"),"both preparation"));if(role=="host")Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));
        yield return Safe(Wait(()=>match.Phase==MatchPhase.RallySpeech&&runner.TryGetPlayerObject(match.PlayerOne,out var a)&&a!=null&&runner.TryGetPlayerObject(match.PlayerTwo,out var b)&&b!=null,"avatars"));
        Mark("spawn");yield return Safe(Wait(()=>Both("spawn"),"peer spawn"));
        if(role=="host")
        {
            for(int c=0;c<5;c++)Votes.Add(c,new RallyAudienceState(match.Cities[c],90+c,Progress,c).Lock());
            match.Transcripts.Expire(TranscriptStatus.Cancelled);Set("CurrentCityIndex",4);Set("CurrentSpeechIndex",5);Set("CompletedCities",5);
        }
        string original=role=="host"?VotesHash():"";
        for(int round=0;round<(Arg("-m3Lifecycle")!=null?0:9);round++)
        {
            string owner=round==1||round==3||round==7?"client":"host";
            if(role=="host"){ResetCounting();Mark("round"+round);}
            yield return Safe(Wait(()=>File.Exists(Path.Combine(folder,"host-round"+round))&&match.Phase==MatchPhase.ElectionCounting,"counting reset"));
            Call(launcher,"SelectPanel",RallyHudPanel.None);
            yield return new WaitForSeconds(1.5f);
            // Host also prepares local receiver before fixture delivery; injection runs below outside the wait.
            if(round>=2&&role==owner)
            {
                FieldSet(match,"assistantIsPlan",true);FieldSet(match,"assistantPending",100+round);FieldSet(match,"assistantPart",0);FieldSet(match,"assistantParts",0);
                ((System.Collections.IList)Field(match,"assistantBytes")).Clear();FieldSet(match,"assistantBegan",Time.unscaledTime);
                typeof(MatchController).GetProperty("OwnActionPlan").SetValue(match,null);Mark("await"+round);
            }
            if(round>=2&&role=="host")
            {
                yield return Safe(Wait(()=>File.Exists(Path.Combine(folder,owner+"-await"+round)),"assembly ready"));
                var body=JObject.Parse(File.ReadAllText(Path.Combine(folder,"pending-0.json")));var p=body["plan"];
                p["proposalId"]=Guid.NewGuid().ToString("N");p["sessionId"]=(string)Field(match.GetComponent<LiveMcpBridge>(),"session");
                p["actor"]=owner=="host"?match.PlayerOne.PlayerId:match.PlayerTwo.PlayerId;p["revision"]=match.GetComponent<LiveMcpBridge>().Revision;p["expiresAt"]=DateTimeOffset.UtcNow.AddSeconds(40);
                var target=owner=="host"?match.PlayerOne:match.PlayerTwo;
                string json=match.RegisterPhonePlan(target,100+round,body.ToString(),(string)p["sessionId"],match.GetComponent<LiveMcpBridge>().Revision);
                File.WriteAllText(Path.Combine(folder,"bound-"+round+".json"),json);match.DeliverAssistant(target,100+round,json);
            }
            if(role==owner)
            {
                if(round<2)
                {
                    float at=Time.realtimeSinceStartup;Need(match.RequestPhonePlan("En düşük maliyetli tek telefon seçeneğini öner. Bakiye bilinmiyor."),"real request");
                    yield return Safe(Wait(()=>!match.AssistantPending,"real plan",27));Log("Real plan seconds="+(Time.realtimeSinceStartup-at));
                }
                else yield return Safe(Wait(()=>!match.AssistantPending,"controlled plan",10));
                Need(match.OwnActionPlan!=null,"no valid plan: "+match.AssistantReply);
                File.WriteAllText(Path.Combine(folder,"pending-"+round+".json"),match.AssistantReply);Mark("plan"+round);
            }
            yield return Safe(Wait(()=>File.Exists(Path.Combine(folder,owner+"-plan"+round)),"peer plan",30));
            if(role=="host")
            {
                Need(VotesHash()==original&&Progress.Balances.All(x=>x==4800),"generation changed state");
                Set("ElectionDurationTicks",runner.Tick.Raw-match.ElectionStartTick+2);Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));
            }
            yield return Safe(Wait(()=>match.Phase==MatchPhase.PhoneSpending,"phone"));
            Need(match.PhaseTimer.TargetTick.Value-match.PhoneStartTick==15*runner.TickRate,"15s changed");
            Call(launcher,"SelectPanel",RallyHudPanel.None);
            if(role==owner&&round!=7)
            {
                Need((bool)Call(launcher,"HandlePhoneKey"),"physical E path");yield return Safe(Wait(()=>match.PhoneInUseFor(runner.LocalPlayer),"phone use"));
                FieldSet(launcher,"phonePlanReview",true);
                if(round<2){yield return new WaitForSeconds(.4f);ScreenCapture.CaptureScreenshot(Path.Combine(folder,role+"-approval.png"));yield return new WaitForSeconds(.3f);}
            }
            Mark("phone"+round);yield return Safe(Wait(()=>Both("phone"+round),"both phone"));
            string pending=File.ReadAllText(Path.Combine(folder,"pending-"+round+".json"));
            if(round==4&&role=="client"){ApproveRaw(pending,true);Mark("forged");}
            if(round==4){yield return Safe(Wait(()=>File.Exists(Path.Combine(folder,"client-forged")),"forged"));yield return new WaitForSeconds(.4f);}
            if(round==6&&role=="host")Progress.Balances[0]--; // controlled prerequisite change
            if(round==8&&role=="host")
            {
                var plans=(System.Collections.IDictionary)Field(match,"phonePlans");object p=plans[match.PlayerOne];p.GetType().GetField("ExpiresTick").SetValue(p,runner.Tick.Raw-1);
            }
            if(role==owner)
            {
                bool approve=round!=1&&round!=2&&round!=4;
                match.DecideActionPlan(approve);yield return Safe(Wait(()=>match.OwnActionPlan==null,"decision",4));
                string expected=round==1||round==2||round==4?"rejected":round==6?"state_changed":round==7?"phone_required":round==8?"proposal_missing":"executed";
                Need(match.ActionPlanStatus==expected||(round==8&&match.ActionPlanStatus=="stale"),"decision "+round+" "+match.ActionPlanStatus);
                ApproveRaw(pending,true);ApproveRaw(pending,true); // consumed replay cannot mutate
                Log("PASS case="+round+" decision="+match.ActionPlanStatus);Mark("decision"+round);
            }
            yield return Safe(Wait(()=>File.Exists(Path.Combine(folder,owner+"-decision"+round)),"peer decision",5));yield return new WaitForSeconds(.4f);
            if(role=="host")
            {
                bool executed=round==0||round==3||round==5;int seat=owner=="host"?0:1;
                int option=(int)JObject.Parse(pending)["plan"]["draft"]["actions"][0]["parameters"]["option"];
                var ledger=(PhoneSpendingLedger)Field(match,"phoneLedger");
                for(int p=0;p<2;p++)Need(Progress.Balances[p]==4800-(round==6&&p==0?1:0)-(executed&&p==seat?PhoneSpendingLedger.Action(option).Cost:0),"unexpected credits "+round);
                Need(ledger.Mask(seat)==(executed?1<<option:0),"purchase mask "+round);Need(VotesHash()==original,"immutable votes changed");
                File.WriteAllText(Path.Combine(folder,"state-"+round+".json"),Newtonsoft.Json.JsonConvert.SerializeObject(new{round,owner,before=new[]{4800,4800},after=Progress.Balances,mask=new[]{ledger.Mask(0),ledger.Mask(1)},votesUnchanged=true,expectedMutation=executed}));
                Log("PASS authoritative delta case="+round+" exactly-once="+executed);
            }
            if(role=="client")Need(Votes.Count==0&&Field(match,"phoneLedger")==null,"private ledger leaked");
            Mark("end"+round);yield return Safe(Wait(()=>Both("end"+round),"round barrier"));
        }
        if(role=="host"){ResetCounting();Mark("cleanup");}
        yield return Safe(Wait(()=>File.Exists(Path.Combine(folder,"host-cleanup"))&&match.Phase==MatchPhase.ElectionCounting,"cleanup count"));
        yield return new WaitForSeconds(1.5f);
        if(role=="host")
        {
            Need(match.RequestPhonePlan("Telefon öner"),"cancel request");match.CancelAssistant();yield return new WaitForSeconds(.5f);Need(!match.AssistantPending,"cancel pending");
            if(Arg("-m3Template")!=null)
            {
                InstallPendingTemplate();Need(match.OwnActionPlan!=null,"pending template missing");
                Set("Phase",MatchPhase.RoleTransition);Set("PhaseTimer",TickTimer.None);yield return null;yield return null;
                Need(match.OwnActionPlan==null&&((System.Collections.IDictionary)Field(match,"phonePlans")).Count==0,"phase cleanup");
                Log("PASS phase transition clears pending UI and Host plan without mutation");
                ResetCounting();yield return new WaitForSeconds(1.5f);InstallPendingTemplate();
                Need(match.OwnActionPlan!=null&&((System.Collections.IDictionary)Field(match,"phonePlans")).Count==1,"disconnect pending setup");
            }
            Log("PASS cancel suppresses pending request");Mark("cancelled");
        }
        yield return Safe(Wait(()=>File.Exists(Path.Combine(folder,"host-cancelled")),"cancel"));
        if(role=="client"){Call(launcher,"LeaveSession");yield return Safe(Wait(()=>Field(launcher,"runner")==null,"client cleanup"));Mark("left");}
        else
        {
            yield return Safe(Wait(()=>match.Phase==MatchPhase.Cancelled,"disconnect cancellation"));yield return null;
            Need(((System.Collections.IDictionary)Field(match,"phonePlans")).Count==0&&VotesHash()==original,"disconnect cleanup");Call(launcher,"LeaveSession");yield return Safe(Wait(()=>Field(launcher,"runner")==null,"host cleanup"));Mark("left");
        }
        yield return Safe(Wait(()=>Both("left")&&Field(launcher,"runner")==null&&!(bool)Field(launcher,"stopping"),"both fully stopped"));
        Need(FindObjectsByType<NetworkRunner>(FindObjectsSortMode.None).Length==0,"orphan runner");
        if(role=="client")yield return new WaitForSeconds(3);
        yield return Safe(Connect("new"));
        Need(match.OwnActionPlan==null&&!match.ActionPlanDecisionPending&&match.AssistantReply==null,"new session stale proposal");Mark("new");yield return Safe(Wait(()=>Both("new"),"new peer"));
        Log("PASS disconnect revokes pending plans; clean new session has no pending proposal or reply");
        Call(launcher,"LeaveSession");yield return Safe(Wait(()=>Field(launcher,"runner")==null&&!(bool)Field(launcher,"stopping"),"new shutdown"));
    }
    void InstallPendingTemplate()
    {
        var body=JObject.Parse(File.ReadAllText(Arg("-m3Template")));var p=body["plan"];var bridge=match.GetComponent<LiveMcpBridge>();
        p["proposalId"]=Guid.NewGuid().ToString("N");p["sessionId"]=(string)Field(bridge,"session");p["actor"]=match.PlayerOne.PlayerId;
        p["revision"]=bridge.Revision;p["expiresAt"]=DateTimeOffset.UtcNow.AddSeconds(40);
        string json=match.RegisterPhonePlan(match.PlayerOne,500,body.ToString(),(string)p["sessionId"],bridge.Revision);
        FieldSet(match,"assistantIsPlan",true);match.ReceivePhonePlan(json);
    }
}
