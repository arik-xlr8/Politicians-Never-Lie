using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using Newtonsoft.Json;
using UnityEngine;

// TEST BUILD ONLY. Real Fusion peers and HTTP pipeline, controlled transcripts/results/clocks.
public sealed class RallyRunoffSmokeProbe : MonoBehaviour
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    FusionLauncher launcher; MatchController match; NetworkRunner runner;
    string role,folder,mode,phase,original; float began,entered; bool done,leaving;
    RallyEvaluationTicket? previousRunoff;
    readonly HashSet<string> once=new HashSet<string>();
    readonly Dictionary<int,string> finalized=new Dictionary<int,string>();
    static string Arg(string n){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,n);return i<0?null:a[i+1];}
    static object Field(object o,string n)=>o.GetType().GetField(n,Hidden|BindingFlags.Public).GetValue(o);
    static void Field(object o,string n,object v)=>o.GetType().GetField(n,Hidden|BindingFlags.Public).SetValue(o,v);
    static object Call(object o,string n,params object[] a)=>o.GetType().GetMethod(n,Hidden).Invoke(o,a);
    void Set(string n,object v)=>typeof(MatchController).GetProperty(n).SetValue(match,v);
    void Require(bool ok,string s){if(!ok)throw new Exception(s);}
    void Write(string s)=>File.AppendAllText(Path.Combine(folder,role+"-result.txt"),s+"\n");
    bool Once(string s)=>once.Add(s);
    Dictionary<int,RallyCityVoteSnapshot> Votes=>(Dictionary<int,RallyCityVoteSnapshot>)Field(match,"cityVoteSnapshots");
    Dictionary<int,AdjustedCityResult> Adjusted=>(Dictionary<int,AdjustedCityResult>)Field(match,"adjustedCityResults");
    string Fingerprint()=>JsonConvert.SerializeObject(new {votes=Votes.OrderBy(p=>p.Key).Select(p=>new{p.Key,p.Value.CityId,p.Value.Population,p.Value.FirstVotes,p.Value.SecondVotes,a=Enumerable.Range(0,100).Select(p.Value.Allegiance).ToArray()}),progress=typeof(RallyPoliticalProgress).GetFields(Hidden).Where(f=>f.Name!="Balances").ToDictionary(f=>f.Name,f=>f.GetValue(Field(match,"politicalProgress"))),first=match.FirstOverall,second=match.SecondOverall});
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){if(Arg("-runoffRole")!=null)new GameObject("REMOVABLE RUNOFF FIXTURE").AddComponent<RallyRunoffSmokeProbe>();}
    void Start()
    {
        role=Arg("-runoffRole");folder=Arg("-runoffOutput");mode=Arg("-runoffMode");began=Time.realtimeSinceStartup;
        Application.runInBackground=true;Application.targetFrameRate=60;
        launcher=FindFirstObjectByType<FusionLauncher>();Field(launcher,"playerName",role=="host"?"\u00c7a\u011fr\u0131 \u0130pek":"\u00d6zg\u00fcr \u015eule");Field(launcher,"roomName",Arg("-runoffRoom"));
        Write("CONTROLLED fixture: Fusion peers, synthetic snapshots/quality history/transcripts, actual HTTP parser, accelerated clocks; no physical microphone/Ollama.");
        Call(launcher,"StartConnection",role=="host"?GameMode.Host:GameMode.Client);
    }
    void Update(){if(!done)try{Check();}catch(Exception e){Finish(false,e.ToString());}}
    void Check()
    {
        Require(Time.realtimeSinceStartup-began<150,"Fixture deadline");
        var mic=launcher.GetComponent<RallyMicrophone>();if(mic!=null){mic.StopCaptureAndDiscard();mic.enabled=false;}
        runner=Field(launcher,"runner") as NetworkRunner;
        if(leaving&&runner==null){Finish(true,"Client clean shutdown");return;}
        if(runner==null||!runner.IsRunning)return;
        if(match==null){match=runner.GetAllBehaviours<MatchController>().FirstOrDefault();if(match==null)return;if(role=="host"){match.Evaluator.enabled=false;Call(match.Evaluator,"StopRequests");}}
        if(!match.IsUsable)return;
        if(match.Phase==MatchPhase.Cancelled)
        {
            Require(role=="host"&&File.Exists(Path.Combine(folder,"client-left"))&&match.CancellationReason.ToString().Contains("disconnected"),"Unexpected cancellation");
            Require(match.ElectionWinner==PlayerRef.None&&!match.PhaseTimer.IsRunning&&Fingerprint()==original,"Disconnect mutation/winner");
            Finish(true,"Disconnect cancels runoff/election; original campaign state intact");return;
        }
        if(role=="client")Require(Votes.Count==0&&Adjusted.Count==0&&Field(match,"phoneLedger")==null,"Host private data leaked");
        if(match.Phase==MatchPhase.Lobby){if(role=="host")Call(match,"ReportAIReadiness",true,"CONTROLLED");if(match.CanSetReady(runner.LocalPlayer)&&!match.ReadyFor(runner.LocalPlayer))match.SetLocalReady(true);return;}
        string key=match.Phase+"/"+match.ElectionCityIndex+"/"+match.RunoffOrdinal;
        if(phase!=key){phase=key;entered=Time.realtimeSinceStartup;Write("PHASE "+key+" tick="+runner.Tick.Raw+" deadline="+match.PhaseTimer.TargetTick);}
        float age=Time.realtimeSinceStartup-entered;
        if(role=="host"&&match.Phase==MatchPhase.StartingCountdown&&Once(key))Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));
        if(role=="host"&&match.Phase==MatchPhase.CityPreparation&&Once(key))Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));
        if(match.Phase==MatchPhase.RallySpeech)
        {if(!runner.TryGetPlayerObject(runner.LocalPlayer,out var avatar))return;File.WriteAllText(Path.Combine(folder,role+"-avatar"),avatar.Id.ToString());if(role=="host"&&File.Exists(Path.Combine(folder,"client-avatar"))&&Once("seed"))Seed();}
        if(role=="host"&&match.Phase==MatchPhase.RallyComplete&&age>.4f&&Once(key))Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));
        if(!match.InElectionRoom)return;
        int city=match.ElectionCityIndex;
        if(role=="host" && previousRunoff.HasValue && !match.MatchesRunoff(previousRunoff.Value))
        {
            Require(!(bool)Call(match,"CompleteRunoff",previousRunoff.Value,null,2),"Late runoff completion accepted");
            previousRunoff=null;
        }
        Require(match.CompletedCities==5&&match.CurrentCityIndex==4&&!match.CanSetReady(runner.LocalPlayer)&&!match.CanEndSpeech(runner.LocalPlayer),"Campaign mechanics reopened");
        Require(runner.TryGetPlayerObject(runner.LocalPlayer,out var own)&&own.Id.ToString()==File.ReadAllText(Path.Combine(folder,role+"-avatar"))&&own.InputAuthority==runner.LocalPlayer,"Identity lost");
        if(role=="host")Require(Fingerprint()==original,"Original snapshots/history/Overall mutated");
        for(int i=0;i<5;i++)
        {
            var r=match.ElectionResults[i];
            if(i>city)Require(!r.Revealed&&r.Population==0&&r.FinalFirst==0&&r.FinalSecond==0&&r.Winner==PlayerRef.None,"Future result leak");
            if(!r.Revealed)continue;
            Require(r.Population==match.Cities[i].Voters&&r.FinalFirst>=0&&r.FinalSecond>=0&&r.FinalFirst+r.FinalSecond==r.Population,"Final conservation");
            if(r.Winner==PlayerRef.None)continue;
            string json=JsonConvert.SerializeObject(r);
            if(finalized.TryGetValue(i,out var previous))Require(json==previous,"Final result changed");
            else {finalized.Add(i,json);Write("FINAL "+i+" method="+r.Method+" winner="+r.Winner.PlayerId+" votes="+r.FinalFirst+"/"+r.FinalSecond+" runoff="+r.FirstRunoff+"/"+r.SecondRunoff);}
        }
        if(match.Phase==MatchPhase.ElectionCounting&&role=="host"&&age>1&&Once(key))
        {Require(match.PhaseTimer.TargetTick.Value-match.ElectionStartTick==30*runner.TickRate,"Count not30s");Set("ElectionStartTick",runner.Tick.Raw-match.ElectionDurationTicks+2);Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));}
        if(match.Phase==MatchPhase.PhoneSpending)
        {
            if(Once(key+"duration"))Require(match.PhaseTimer.TargetTick.Value-match.PhoneStartTick==15*runner.TickRate,"Phone not15s");
            if(age>.2f&&Once(key+"open"))match.UseLocalPhone(true);
            if(city>0 && age>.5f && match.OwnPhoneStateAvailable)
                Require(match.OwnPartyCredits==(role=="host"?4500:4300) && Enumerable.Range(0,5).All(a=>!match.OwnPhonePurchased(a)),"Budget carry/purchase reset");
            if(age>.5f&&city==0&&match.PhoneInUseFor(runner.LocalPlayer)&&Once(key+"buy"))match.BuyLocalPhoneAction(role=="host"?0:1);
            if(age>1.3f&&role=="host"&&Once(key+"end"))
            {var ledger=Field(match,"phoneLedger");Field(ledger,"startTick",runner.Tick.Raw-15*runner.TickRate);Set("PhaseTimer",TickTimer.CreateFromTicks(runner,1));}
        }
        if(match.IsRunoff)
        {
            Require(match.LocalCaptureWindowOpen==(match.Phase==MatchPhase.RunoffSpeech&&runner.LocalPlayer==match.RunoffSpeaker&&!match.PhaseTimer.Expired(runner)),"Both microphones opened");
            if(role=="host")
            {
                match.Evaluator.enabled=true;
                if (city>=3 && Once("seed-draw-"+city))
                {
                    int seed=0; while(new System.Random(seed).Next(2)!=(city==3?0:1))seed++;
                    Field(match,"runoffDrawSeed",seed);
                }
            }
            if(match.Phase==MatchPhase.RunoffSpeech)
            {
                if(Once(key+"timer"))
                {Require(match.PhaseTimer.TargetTick.Value-match.RunoffStartTick==30*runner.TickRate,"Runoff not30s");if(role=="host")Field(match.Evaluator,"clock",(Func<float>)(()=>Time.realtimeSinceStartup));}
                if(age>.2f&&Once(key+"capture"))Capture("runoff-"+city+"-"+match.RunoffOrdinal);
                if(mode=="disconnect-runoff"&&city==1&&role=="client"&&age>.7f){Leave();return;}
                if(age>.8f&&role=="host"&&Once(key+"end")){Set("RunoffStartTick",runner.Tick.Raw-30*runner.TickRate+2);Field(match.RunoffTranscripts,"StartTick",match.RunoffStartTick);Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));}
            }
            else
            {
                if(Once(key+"submit"))
                {
                    var ticket=match.CaptureTicket; if(role=="host")previousRunoff=ticket;
                    // Both peers try; Host must reject listener impersonation.
                    match.SubmitLocalTranscript(ticket,match.TranscriptSession.ToString(),TranscriptRole.Speaker,0,15000,0,runner.LocalPlayer==match.RunoffSpeaker?"Birinci Turkce cumle.":"FORGED LISTENER");
                    if(runner.LocalPlayer==match.RunoffSpeaker)
                    {match.SubmitLocalTranscript(ticket,match.TranscriptSession.ToString(),TranscriptRole.Speaker,1,30000,0,"Ikinci Turkce cumle.");match.SealLocalTranscript(ticket,match.TranscriptSession.ToString(),2,TranscriptStatus.Complete);}
                }
                if(role=="host"&&city==3&&match.RunoffOrdinal==0&&Field(match.Evaluator,"runoffRecord") is RallyEvaluationRecord rec&&rec.Status==RallyAIStatus.Running&&Once(key+"timeout"))
                {Field(match.Evaluator,"clock",(Func<float>)(()=>Time.realtimeSinceStartup+120.01f));Write("SIMULATED request clock +120.01 seconds while HTTP pending");}
            }
        }
        if(match.Phase==MatchPhase.CityResultDisplay)
        {
            var r=match.ElectionResults[city];
            Require(match.FinalizedElectionCities==city+1&&match.FirstCitiesWon+match.SecondCitiesWon==city+1,"Finalized tally/order");
            Require(r.Method==(city==0?1:city==1?2:city==2?3:4),"Wrong tie ladder");
            if(city==1)Require(r.FirstRunoff==16000&&r.SecondRunoff==8000,"HTTP 50/50 evaluation wrong");
            if(city==3)Require(r.FirstRunoff==-1&&r.SecondRunoff==-1&&r.FirstRunoffStatus==3&&r.SecondRunoffStatus==2,"Failed/late AI fabricated score or wrong failure status");
            if(role=="host")Require(r.FinalFirst==Adjusted[city].FirstVotes&&r.BeforeFirst==Votes[city].FirstVotes,"Not actual post-spending result");
            if(age>.3f&&Once(key+"capture"))Capture("result-"+city);
            if(role=="host"&&age>1.1f&&Once(key+"end"))Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));
        }
        if(match.Phase==MatchPhase.ElectionNightComplete)
        {
            Require(finalized.Count==5&&match.FirstCitiesWon+match.SecondCitiesWon==5&&match.ElectionWinner==(match.FirstCitiesWon>match.SecondCitiesWon?match.PlayerOne:match.PlayerTwo),"Five-city winner boundary");
            Require(match.FirstCitiesWon==3 && match.SecondCitiesWon==2 && match.ElectionResults.ToArray().Sum(r=>r.FinalFirst)<match.ElectionResults.ToArray().Sum(r=>r.FinalSecond),"City wins vs popular vote rule");
            if(Once("complete")){Capture("complete");File.WriteAllText(Path.Combine(folder,role+"-complete"),JsonConvert.SerializeObject(match.ElectionResults.ToArray()));Write("PASS all five cities, real RPC/HTTP, fallback, privacy, immutable results and city-win winner");}
            if(role=="host"&&File.Exists(Path.Combine(folder,"client-complete")))Require(File.ReadAllText(Path.Combine(folder,"client-complete"))==File.ReadAllText(Path.Combine(folder,"host-complete")),"Peer final results mismatch");
            if(role=="client"&&age>2){Leave();return;}
        }
    }
    void Seed()
    {
        var progress=(RallyPoliticalProgress)Field(match,"politicalProgress");
        for(int city=0;city<5;city++)
        {
            match.CityFirstSpeakers.Set(city,match.PlayerOne);
            var audience=new RallyAudienceState(match.Cities[city],808+city,progress,city);
            for(int speech=0;speech<6;speech++)
            {
                int q=city==2?(speech%2==0?70:60):70;
                var r=new RallyAIResult(q,Enumerable.Repeat(q,6).ToArray(),Enumerable.Repeat(q,5).ToArray(),"CONTROLLED",Enumerable.Repeat("CONTROLLED",6).ToArray(),"llama3.1:8b",0,0);
                audience.ApplySegment("fixture/"+speech,speech%2,false,r,null);audience.CompleteStage(speech,speech%2,r);
            }
            int first=city==0?0:50;
            Votes.Add(city,new RallyCityVoteSnapshot(match.Cities[city].CityId,match.Cities[city].Voters,first,Enumerable.Range(0,100).Select(i=>i<first?0:1).ToArray()));
            if(city==4)Field(match,"audienceState",audience);
        }
        match.Transcripts?.Expire(TranscriptStatus.Cancelled);Set("CurrentCityIndex",4);Set("CompletedCities",4);Set("CurrentSpeechIndex",5);Set("Phase",MatchPhase.AwaitingFinalEvaluation);Call(match,"CompleteCampaignCity");
        progress.Balances[0]=4800;progress.Balances[1]=4800;original=Fingerprint();Write("PASS five immutable synthetic electorate snapshots and valid stage histories seeded");
    }
    void Capture(string name){ScreenCapture.CaptureScreenshot(Path.Combine(folder,role+"-"+name+".png"));Write("CAPTURE "+name+" "+Screen.width+"x"+Screen.height);}
    void Leave(){if(leaving)return;leaving=true;File.WriteAllText(Path.Combine(folder,"client-left"),"ok");Call(launcher,"LeaveSession");}
    void Finish(bool pass,string reason){if(done)return;done=true;Write((pass?"PASS ":"FAIL ")+reason);Application.Quit(pass?0:1);}
}
