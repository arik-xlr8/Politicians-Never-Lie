#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using Fusion;
using Newtonsoft.Json;
using UnityEngine;

// Temporary deterministic two-process fixture. Never included in deliverables.
public sealed class SecretaryCallSmokeProbe:MonoBehaviour
{
    const BindingFlags Hidden=BindingFlags.NonPublic|BindingFlags.Instance;
    FusionLauncher launcher;MatchController match;NetworkRunner runner;
    string role,mode,folder,phase,original,ownOfferId;float began,entered;bool done,leaving;
    readonly HashSet<string> once=new HashSet<string>();
    static string Arg(string n){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,n);return i<0?null:a[i+1];}
    static object Get(object o,string n)=>o.GetType().GetField(n,Hidden).GetValue(o);
    static void Put(object o,string n,object v)=>o.GetType().GetField(n,Hidden).SetValue(o,v);
    static object Call(object o,string n,params object[] a)=>o.GetType().GetMethod(n,Hidden).Invoke(o,a);
    void Set(string n,object v)=>typeof(MatchController).GetProperty(n).SetValue(match,v);
    void Need(bool b,string s){if(!b)throw new Exception(s);}
    bool Once(string s)=>once.Add(s);
    void Write(string s)=>File.AppendAllText(Path.Combine(folder,role+"-result.txt"),s+"\n");
    void Signal(string s,string v="ok"){var p=Path.Combine(folder,role+"-"+s);if(!File.Exists(p)){File.WriteAllText(p+".tmp",v);File.Move(p+".tmp",p);}}
    bool Both(string s)=>File.Exists(Path.Combine(folder,"host-"+s))&&File.Exists(Path.Combine(folder,"client-"+s));
    Dictionary<int,RallyCityVoteSnapshot> Votes=>(Dictionary<int,RallyCityVoteSnapshot>)Get(match,"cityVoteSnapshots");
    PhoneSpendingLedger Ledger=>(PhoneSpendingLedger)Get(match,"phoneLedger");
    string Fingerprint()=>JsonConvert.SerializeObject(new{votes=Votes.OrderBy(v=>v.Key).Select(v=>new{v.Key,v.Value.CityId,v.Value.Population,v.Value.FirstVotes,v.Value.SecondVotes}),match.FirstOverall,match.SecondOverall});
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot(){if(Arg("-secretaryRole")!=null)new GameObject("REMOVABLE SECRETARY FIXTURE").AddComponent<SecretaryCallSmokeProbe>();}
    void Start()
    {
        role=Arg("-secretaryRole");mode=Arg("-secretaryMode");folder=Arg("-secretaryOutput");began=Time.realtimeSinceStartup;
        Application.runInBackground=true;Application.targetFrameRate=60;
        launcher=FindFirstObjectByType<FusionLauncher>();Put(launcher,"playerName",role=="host"?"\u00c7a\u011fr\u0131 \u00d6zt\u00fcrk":"\u015eule \u0130pek");Put(launcher,"roomName",Arg("-secretaryRoom"));
        Write("CONTROLLED real Fusion / no microphone or API; "+mode);Call(launcher,"StartConnection",role=="host"?GameMode.Host:GameMode.Client);
    }
    void Update(){if(!done)try{Check();}catch(Exception e){Finish(false,e.ToString());}}
    void Decide(bool yes,string id=null,string session=null,int? city=null,int? tick=null)
    {Call(match,"RPC_DecideSecretaryCall",session??match.TranscriptSession.ToString(),city??match.ElectionCityIndex,tick??match.PhoneStartTick,id??ownOfferId,(NetworkBool)yes,default(RpcInfo));}
    void Place(bool far)
    {
        foreach(var p in new[]{match.PlayerOne,match.PlayerTwo})if(runner.TryGetPlayerObject(p,out var o))
            o.GetComponent<NetworkCharacterController>().Teleport(far?new Vector3(p==match.PlayerOne?-2:2,.05f,73):RallyElectionRoom.Seat(p==match.PlayerOne?0:1),Quaternion.identity);
    }
    void Check()
    {
        Need(Time.realtimeSinceStartup-began<95,"fixture deadline");var mic=launcher.GetComponent<RallyMicrophone>();if(mic!=null){mic.StopCaptureAndDiscard();mic.enabled=false;}
        runner=Get(launcher,"runner") as NetworkRunner;
        if(leaving&&runner==null){Need(!PresentationAudio.Instance.SecretaryRinging&&!(bool)Get(launcher,"secretaryCallVisible"),"disconnect UI/audio cleanup");Finish(true,"DISCONNECT_CLIENT_CLEANUP");return;}
        if(runner==null||!runner.IsRunning)return;
        if(match==null){match=runner.GetAllBehaviours<MatchController>().FirstOrDefault();if(match==null)return;if(role=="host"){match.Evaluator.enabled=false;Call(match.Evaluator,"StopRequests");Call(match,"ReportAIReadiness",true,"CONTROLLED");}}
        if(!match.IsUsable)return;
        if(match.Phase==MatchPhase.Cancelled)
        {Need(mode=="disconnect"&&role=="host"&&match.CancellationReason.ToString().Contains("disconnected"),"unexpected cancel");Need(!PresentationAudio.Instance.SecretaryRinging&&!(bool)Get(launcher,"secretaryCallVisible"),"cancel ring/UI");Finish(true,"DISCONNECT_HOST_CANCELLATION");return;}
        if(role=="client")Need(Votes.Count==0&&Ledger==null&&Get(match,"audienceState")==null&&((SecretaryCallView[])Get(match,"secretaryOffers")).All(o=>o==null),"host private state leaked");
        if(match.Phase==MatchPhase.Lobby){if(match.CanSetReady(runner.LocalPlayer)&&!match.ReadyFor(runner.LocalPlayer))match.SetLocalReady(true);return;}
        var key=match.Phase.ToString();if(key!=phase){phase=key;entered=Time.realtimeSinceStartup;Write("PHASE "+key);}
        float age=Time.realtimeSinceStartup-entered;
        if(match.Phase==MatchPhase.CityPreparation){if(match.CanReadyForTransition(runner.LocalPlayer))match.ReadyForTransition();return;}
        if(match.Phase==MatchPhase.SpeechPreparation)return;
        if(match.Phase==MatchPhase.RallySpeech)
        {
            if(runner.TryGetPlayerObject(runner.LocalPlayer,out var o))Signal("avatar");
            if(role=="host"&&Both("avatar")&&Once("seed"))
            {
                for(int i=0;i<3;i++){int first=i==0?(mode=="large"?30:49):65;var c=match.Cities[i];Votes.Add(i,new RallyCityVoteSnapshot(c.CityId,c.Voters,first,Enumerable.Range(0,100).Select(n=>n<first?0:1).ToArray()));}
                var p=(RallyPoliticalProgress)Get(match,"politicalProgress");p.Balances[0]=p.Balances[1]=mode=="funds"?299:2000;
                Set("CurrentCityIndex",2);Set("CurrentSpeechIndex",1);Set("CompletedCities",3);Set("PhaseTimer",TickTimer.None);Set("Phase",MatchPhase.ElectionNightPending);
                original=Fingerprint();Write("SEEDED public close49/51, future65/35; no effects applied");
            }return;
        }
        if(role=="host")Need(Fingerprint()==original,"original votes/Overall mutated");
        if(match.Phase==MatchPhase.ElectionCounting)
        {
            Need(match.OwnSecretaryCall==null&&!PresentationAudio.Instance.SecretaryRinging,"call before authorized phase");
            if(age>1&&Once("default")){Need((bool)Get(launcher,"electionUiHidden"),"default TV obscured");Capture("default-tv");Signal("count");}
            if(role=="host"&&Both("count")&&age>2&&Once("reveal")){Need(match.PhaseTimer.TargetTick.Value-match.ElectionStartTick==30*runner.TickRate,"count duration");Set("ElectionStartTick",runner.Tick.Raw-match.ElectionDurationTicks);Set("PhaseTimer",TickTimer.CreateFromTicks(runner,1));}return;
        }
        if(match.Phase==MatchPhase.PhoneSpending)
        {
            Need(match.PhaseTimer.TargetTick.Value-match.PhoneStartTick==15*runner.TickRate,"spending timer changed");
            if(role=="host"&&Once("far"))Place(mode!="race");
            if(mode=="large"||mode=="funds")
            {
                if(age>2){Need(match.OwnSecretaryCall==null&&!PresentationAudio.Instance.SecretaryRinging,"unjustified call");Signal("checked");if(Both("checked"))Finish(true,"NO_OPPORTUNITY_NO_CALL");}return;
            }
            if(age>.7f&&Once("offered"))
            {
                Need(match.OwnSecretaryCallOpen&&(bool)Get(launcher,"secretaryCallVisible"),"missing offer");var offer=match.OwnSecretaryCall;ownOfferId=offer.Id;
                Need(offer.Action==0&&offer.RequiredVotes==match.Cities[0].Voters/100+1,"wrong cheapest/gap");
                Need(offer.DefendingLead==(runner.LocalPlayer==match.PlayerTwo),"wrong owner recommendation");
                Need(!(bool)Get(launcher,"gameplayCaptured")&&Cursor.lockState==CursorLockMode.None,"call input not released");
                Need(PresentationAudio.Instance.SecretaryRinging,"ring not playing");
                var audio=(AudioSource)Get(PresentationAudio.Instance,"secretaryRing");Need(audio.outputAudioMixerGroup==PresentationAudio.Instance.Group(PresentationAudio.Bus.UI),"mixer routing");
                float prior=PresentationAudio.Instance.Level(PresentationAudio.Bus.UI);PresentationAudio.Instance.SetLevel(PresentationAudio.Bus.UI,0);Need(audio.volume==0,"mute ignored");PresentationAudio.Instance.SetLevel(PresentationAudio.Bus.UI,prior);
                Capture("incoming-"+mode);Signal("offer",ownOfferId);Write("OFFER own="+offer.DefendingLead+" action="+offer.Action+" cost300 range50..150 required="+offer.RequiredVotes);
                Decide(true,session:"forged");Decide(true,city:1);Decide(true,tick:match.PhoneStartTick-1);Decide(true,id:new string('0',32));
            }
            if(age>1.8f&&Both("offer")&&Once("forged-owner"))
            {var other=File.ReadAllText(Path.Combine(folder,(role=="host"?"client":"host")+"-offer"));Need(other!=ownOfferId,"shared private offer identity");Decide(true,id:other);}
            if(age>2.4f&&Once("forged-rejected")){Need(match.OwnPartyCredits==2000&&!match.OwnPhonePurchased(0)&&match.OwnSecretaryCallOpen,"forged request spent");Write("PASS FORGED_SESSION_CITY_TICK_TOKEN_OTHER_OWNER");}
            if(mode=="disconnect"&&age>3&&role=="client"&&!leaving){leaving=true;Call(launcher,"LeaveSession");return;}
            if(mode=="expired"||mode=="disconnect")return;
            if(mode=="race")
            {
                if(age>2.7f&&Once("race-open"))match.UseLocalPhone(true);
                if(age>3&&match.PhoneInUseFor(runner.LocalPlayer)&&Once("race-buy"))match.BuyLocalPhoneAction(0);
                if(age>3.7f&&match.OwnPhonePurchased(0)&&Once("race-approve")){Call(launcher,"RespondSecretaryCall",true);Decide(true);}
                if(age>4.7f&&Once("race-check")){Need(match.OwnSecretaryStatus==SecretaryCallStatus.AlreadyPurchased&&match.OwnPartyCredits==1700,"desk/mobile race double spent");Signal("checked");Write("PASS DESK_FIRST_MOBILE_REPLAY_300_ONLY");}
            }
            else if(mode=="reject")
            {
                if(age>3&&Once("reject")){Call(launcher,"RespondSecretaryCall",false);Decide(true);}
                if(age>3.7f&&Once("reject-check")){Need(match.OwnSecretaryStatus==SecretaryCallStatus.Rejected&&match.OwnPartyCredits==2000&&!match.OwnPhonePurchased(0),"reject changed money/mask");Write("PASS REJECT_ZERO_CHANGE_REPLAY_REJECTED");}
                if(role=="host"&&age>4&&Once("near"))Place(false);
                if(age>4.5f&&Once("desk-open"))Need((bool)Call(launcher,"HandlePhoneKey"),"physical E interaction");
                if(age>5&&match.PhoneInUseFor(runner.LocalPlayer)&&Once("desk-buy"))match.BuyLocalPhoneAction(0);
                if(age>6&&match.OwnPhonePurchased(0)&&Once("desk-check")){Need(match.OwnPartyCredits==1700,"physical cost");Call(launcher,"ClosePhoneMenu",false);Signal("checked");Write("PASS REJECT_THEN_DESK_PURCHASE");}
            }
            else
            {
                if(age>3&&Once("accept")){Need(!match.NearOwnPhone(runner.LocalPlayer),"not testing mobile away from desk");Call(launcher,"RespondSecretaryCall",true);Decide(true);Decide(true);}
                if(age>4&&Once("accepted"))
                {
                    Need(match.OwnSecretaryStatus==SecretaryCallStatus.Purchased&&match.OwnPhonePurchased(0)&&match.OwnPartyCredits==1700,"purchase missing/double charged");
                    Need(!PresentationAudio.Instance.SecretaryRinging&&!(bool)Get(launcher,"secretaryCallVisible")&&(bool)Get(launcher,"electionUiHidden"),"close ring/UI restore");
                    Signal("checked");Write("PASS MOBILE_ACCEPT_REMOTE_300_ONCE");Capture("accepted-tv");
                }
            }
            if(age>7&&Both("checked")&&Once("no-repeat"))
            {
                if(role=="host")Call(match,"OfferSecretaryCalls");Need(!match.OwnSecretaryCallOpen&&!PresentationAudio.Instance.SecretaryRinging,"same city rang again");Signal("wait-end");
            }
            return;
        }
        if(match.Phase==MatchPhase.CityResultDisplay||match.IsRunoff)
        {
            if(age<.2f)return;
            Need(!PresentationAudio.Instance.SecretaryRinging&&!(bool)Get(launcher,"secretaryCallVisible"),"phase expiry didn't stop call");
            if(Once("late")){Decide(true);match.DecideSecretaryCall(true);Signal("late");}
            if(age<1||!Both("late"))return;
            int expected=mode=="expired"?2000:1700;Need(match.OwnPartyCredits==expected,"late charge");
            if(role=="host")
            {
                Need(Ledger.IsLocked,"spending not locked");var effects=(int[])Get(Ledger,"effect");
                Need(mode=="expired"?effects.All(x=>x==0):effects.All(x=>x>=50&&x<=150),"wrong effects");
                var adjusted=(Dictionary<int,AdjustedCityResult>)Get(match,"adjustedCityResults");var r=adjusted[0];
                Need(r.FirstVotes+r.SecondVotes==r.Population,"population conservation");
                Write("VOTE_EVIDENCE "+JsonConvert.SerializeObject(new{original=Votes[0].FirstVotes,originalSecond=Votes[0].SecondVotes,effects,final=r.FirstVotes,finalSecond=r.SecondVotes,pop=r.Population}));
                Need(Fingerprint()==original,"snapshot mutation");
            }
            Finish(true,"SECRETARY_"+mode.ToUpperInvariant()+"_PRIVACY_TIMER_TRANSACTION_CLEANUP");
        }
    }
    void Capture(string name){StartCoroutine(Shot(name));}
    System.Collections.IEnumerator Shot(string name){yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(folder,role+"-"+name+".png"));Write("SCREEN "+name+" "+Screen.width+"x"+Screen.height);}
    void Finish(bool pass,string text){if(done)return;done=true;Write((pass?"PASS ":"FAIL ")+text);Application.Quit(pass?0:1);}
}
#endif


