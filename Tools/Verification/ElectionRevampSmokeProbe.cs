#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;using System.IO;using System.Linq;using System.Reflection;using System.Collections.Generic;using Fusion;using Newtonsoft.Json;using UnityEngine;
// Isolated real-Fusion fixture. Controlled state only; never shipped.
public sealed class ElectionRevampSmokeProbe:MonoBehaviour
{
 const BindingFlags H=BindingFlags.Instance|BindingFlags.NonPublic;
 FusionLauncher ui;MatchController m;NetworkRunner n;string role,mode,dir,phase,original;float start,entered;bool done;RallyEvaluationTicket abandoned;
 readonly HashSet<string> once=new HashSet<string>();int cash,option;string offerId;
 static string Arg(string k){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,k);return i<0?null:a[i+1];}
 static object Get(object o,string k)=>o.GetType().GetField(k,H).GetValue(o);
 static void Put(object o,string k,object v)=>o.GetType().GetField(k,H).SetValue(o,v);
 static object Call(object o,string k,params object[] a)=>o.GetType().GetMethod(k,H).Invoke(o,a);
 void Set(string k,object v)=>typeof(MatchController).GetProperty(k).SetValue(m,v);
 string Scoped(string k)=>(m!=null&&m.ElectionCityIndex>=0?m.ElectionCityIndex+"/":"")+k;
 bool Once(string k)=>once.Add(Scoped(k));void Need(bool v,string why){if(!v)throw new Exception(why);}
 void Log(string t)=>File.AppendAllText(Path.Combine(dir,role+"-result.txt"),t+"\n");
 void Signal(string k){File.WriteAllText(Path.Combine(dir,role+"-"+Scoped(k).Replace("/","-")),"ok");}bool Both(string k)=>File.Exists(Path.Combine(dir,"host-"+Scoped(k).Replace("/","-")))&&File.Exists(Path.Combine(dir,"client-"+Scoped(k).Replace("/","-")));
 Dictionary<int,RallyCityVoteSnapshot> Votes=>(Dictionary<int,RallyCityVoteSnapshot>)Get(m,"cityVoteSnapshots");
 string Fingerprint()=>JsonConvert.SerializeObject(new{m.FirstOverall,m.SecondOverall,balances=((RallyPoliticalProgress)Get(m,"politicalProgress")).Balances});
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot(){if(Arg("-revampRole")!=null)new GameObject("REMOVABLE ELECTION REVAMP").AddComponent<ElectionRevampSmokeProbe>();}
 void Start(){role=Arg("-revampRole");mode=Arg("-revampMode");dir=Arg("-revampOutput");start=Time.realtimeSinceStartup;Application.runInBackground=true;Application.targetFrameRate=60;
  ui=FindFirstObjectByType<FusionLauncher>();Put(ui,"playerName",role=="host"?"Çağrı Öztürk":"Şule İpek");Put(ui,"roomName",Arg("-revampRoom"));Log("CONTROLLED FIXTURE / real Fusion / no physical mic or paid API: "+mode);Call(ui,"StartConnection",role=="host"?GameMode.Host:GameMode.Client);}
 void Update(){if(!done)try{Check();}catch(Exception e){Finish(false,e.ToString());}}
 void Check(){Need(Time.realtimeSinceStartup-start<160,"deadline");var mic=ui.GetComponent<RallyMicrophone>();if(mic!=null){mic.StopCaptureAndDiscard();mic.enabled=false;}n=Get(ui,"runner") as NetworkRunner;if(n==null||!n.IsRunning)return;
  if(m==null){m=n.GetAllBehaviours<MatchController>().FirstOrDefault();if(m==null)return;if(role=="host"){m.Evaluator.enabled=false;Call(m.Evaluator,"StopRequests");Call(m,"ReportAIReadiness",true,"CONTROLLED fixture");}}
  if(!m.IsUsable)return;Need(m.Phase!=MatchPhase.Cancelled,"unexpected cancellation "+m.CancellationReason);
  if(role=="client")Need(Votes.Count==0&&Get(m,"phoneLedger")==null&&Get(m,"audienceState")==null&&((SecretaryCallView[])Get(m,"secretaryOffers")).All(o=>o==null),"private state leaked");
  string key=m.ElectionCityIndex+"/"+m.Phase;if(key!=phase){phase=key;entered=Time.realtimeSinceStartup;Log("PHASE "+key);}float age=Time.realtimeSinceStartup-entered;
  if(Arg("-revampUI")!=null&&age>1&&Once("capture/"+key)){if(m.CanSkipCampaign)Call(ui,"ReleaseGameplayInput");StartCoroutine(Shot(key.Replace("/","-")));}
  if(m.Phase==MatchPhase.Lobby){if(m.CanSetReady(n.LocalPlayer)&&!m.ReadyFor(n.LocalPlayer))m.SetLocalReady(true);return;}
  if(m.Phase==MatchPhase.CityPreparation&&mode!="prep"){if(m.CanReadyForTransition(n.LocalPlayer))m.ReadyForTransition();return;}
  if(m.CanSkipCampaign&&(m.Phase==MatchPhase.CityPreparation||m.Phase==MatchPhase.RallySpeech||m.Phase==MatchPhase.AwaitingFinalEvaluation)){
   if(m.Phase==MatchPhase.RallySpeech&&!n.TryGetPlayerObject(n.LocalPlayer,out _))return;
   if(role=="host"&&Once("seed")){
    var p=(RallyPoliticalProgress)Get(m,"politicalProgress");p.Balances[0]=p.Balances[1]=mode=="funds"?0:2400;
    if(mode!="prep"&&mode!="speech"){
     var c=m.Cities[0];int first=mode=="funds"?60:49;Votes.Add(0,new RallyCityVoteSnapshot(c.CityId,c.Voters,first,Enumerable.Range(0,100).Select(x=>x<first?0:1).ToArray()));
     Set("FirstOverall",new RallyPublicOverall{Established=true,Communist=40,Democrat=70});Set("SecondOverall",new RallyPublicOverall{Established=true,Socialist=90,Democrat=20});
     Set("CurrentCityIndex",1);Set("CurrentSpeechIndex",0);Set("Phase",MatchPhase.AwaitingFinalEvaluation);Set("FinalEvaluationPending",(NetworkBool)true);Set("PhaseTimer",TickTimer.CreateFromSeconds(n,120));
     abandoned=m.EvaluationTicket;Log("SEED completed city0 immutable + pending city1 atomic turn");
    }
    original=Fingerprint();Signal("seed");
   }
   if(!File.Exists(Path.Combine(dir,"host-seed")))return;
   if(role=="host"&&age>.5f&&Once("one")){m.SetLocalSkipApproval(true);Signal("one");}
   if(age>1.2f&&Once("one-check")){Need(!m.CampaignSkipped,"one player advanced");Signal("one-check");}
   if(role=="host"&&age>1.5f&&Both("one-check")&&Once("cancel")){m.SetLocalSkipApproval(false);Signal("cancel");}
   if(age>2&&Once("cancel-check")){Need(!m.SkipApproved(m.PlayerOne),"cancel not synchronized");Signal("cancel-check");}
   if(role=="host"&&age>2.5f&&Both("cancel-check")&&Once("approve")){
    m.SetLocalSkipApproval(true);Call(m,"RPC_SkipElection","forged",m.CurrentCityIndex,m.CurrentSpeechIndex,m.Phase,m.ReadyRevision,99,(NetworkBool)false,default(RpcInfo));
    Call(m,"RPC_SkipElection",m.TranscriptSession.ToString(),m.CurrentCityIndex,m.CurrentSpeechIndex,m.Phase,m.ReadyRevision,2,(NetworkBool)false,default(RpcInfo));Signal("approve");}
   if(role=="client"&&age>3.2f&&File.Exists(Path.Combine(dir,"host-approve"))&&Once("two")){Need(m.SkipApproved(m.PlayerOne),"stale/forged changed vote");m.SetLocalSkipApproval(true);m.SetLocalSkipApproval(true);}
   return;
  }
  if(m.Phase==MatchPhase.ElectionCounting){
   Need(m.CampaignSkipped&&!m.FirstSkipApproval&&!m.SecondSkipApproval,"skip not synchronized/reset");
   Need(n.TryGetPlayerObject(n.LocalPlayer,out var avatar)&&avatar.IsValid,"early skip avatar missing");
   if(role=="host"&&m.ElectionCityIndex==0&&Once("locked")){
    Need(Votes.Count==3&&Votes.Values.Sum(v=>v.Population)==345000,"three locked populations");Need(Fingerprint()==original,"skip changed Overall/money");Need(!m.TryCompleteFinalEvaluation(abandoned),"late result accepted");
    Need(Votes.Count(v=>v.Value.IsAggregateOnly)==(mode=="prep"||mode=="speech"?3:2),"lost preserved snapshot/fabricated NPCs");
    if(mode!="prep"&&mode!="speech")Need(Votes[0].FirstNPCs==(mode=="funds"?60:49)&&m.SlotOutcome(1,0)==RallySlotOutcome.Invalid,"locked snapshot or invalid turn");Log("PASS SKIP_AUTH_CANCEL_DUPLICATE_STALE_AGGREGATE_PRIVACY_LATE_RESULTS");
   }
   if(age>.6f){Signal("count");if(role=="host"&&Both("count")&&Once("reveal")){Need(m.ElectionDurationTicks==30*n.TickRate,"30 seconds changed");Set("ElectionStartTick",n.Tick.Raw-m.ElectionDurationTicks);Set("PhaseTimer",TickTimer.CreateFromTicks(n,1));}}
   return;
  }
  if(m.Phase==MatchPhase.PhoneSpendingPending){Need(!m.PhaseTimer.IsRunning,"spending timer began before recommendation");Signal("pending");return;}
  if(m.Phase==MatchPhase.PhoneSpending){
   Need(m.PhaseTimer.TargetTick.Value-m.PhoneStartTick==15*n.TickRate,"15 seconds changed");bool trailing=(n.LocalPlayer==m.PlayerOne?m.ReportedVotes.First:m.ReportedVotes.Second)*2<m.ReportedVotes.Counted;
   if(age>.7f&&Once("offer")){
    Need(m.OwnSecretaryCallOpen==trailing,"only trailing player must receive offer");cash=m.OwnPartyCredits;
    if(trailing){var o=m.OwnSecretaryCall;offerId=o.Id;option=o.Action;Need(o.AiWording==(mode=="mcp")&&!string.IsNullOrEmpty(o.Text),"AI/fallback provenance");Need((bool)Get(ui,"secretaryCallVisible"),"offer not displayed");
     if(mode=="funds")Need(o.Kind==SecretaryAdviceKind.NoFunds&&option==-1,"funds explanation");
     Call(m,"RPC_DecideSecretaryCall","forged",m.ElectionCityIndex,m.PhoneStartTick,o.Id,(NetworkBool)true,default(RpcInfo));
    }Signal("offer");Log("OFFER trailing="+trailing+" cash="+cash+" option="+(trailing?option:-1));
   }
   if(age>1.5f&&Both("offer")&&Once("act")){
    if(trailing){Call(ui,"RespondSecretaryCall",mode!="funds");m.DecideSecretaryCall(mode!="funds");}
    else {Call(ui,"SelectPanel",RallyHudPanel.None);Call(ui,"HandlePhoneKey");} // physical bluff, no purchase
   }
   if(age>2.5f&&Once("check")){
    if(trailing){Need(m.OwnSecretaryStatus==(mode=="funds"?SecretaryCallStatus.Rejected:SecretaryCallStatus.Purchased),"decision missing");Need(m.OwnPartyCredits==cash-(mode=="funds"?0:PhoneSpendingLedger.Action(option).Cost),"double/wrong debit");}
    else Need(m.OwnPartyCredits==cash,"bluff charged leader");Signal("checked");Log("PASS PRIVATE_OFFER_RECEIPT_BEFORE_FULL15_FALLBACK_APPROVAL_BLuff");
   }
   return;
  }
  if(m.Phase==MatchPhase.CityResultDisplay){if(age>.3f){Need(!m.OwnSecretaryCallOpen,"late offer active");m.DecideSecretaryCall(true);if(role=="host"&&Once("next-city"))Set("PhaseTimer",TickTimer.CreateFromTicks(n,1));}return;}
  if(role=="host"&&m.Phase==MatchPhase.RunoffSpeech&&age>.4f&&Once("runoff"+m.CurrentSpeaker))Set("PhaseTimer",TickTimer.CreateFromTicks(n,1));
  if(role=="host"&&m.Phase==MatchPhase.RunoffEvaluation){var result=new RallyAIResult(60,Enumerable.Repeat(60,6).ToArray(),Enumerable.Repeat(60,5).ToArray(),"CONTROLLED",Enumerable.Repeat("CONTROLLED",6).ToArray(),"SIMULATED",0,0);Need(m.CompleteRunoff(m.CaptureTicket,result,1),"runoff gate");}
  if(m.Phase==MatchPhase.VictoryAnnouncement&&role=="host"&&age>.5f&&Once("victory"))Set("PhaseTimer",TickTimer.CreateFromTicks(n,1));
  if(m.InVictory){Need(m.FinalizedElectionCities==3&&m.FirstCitiesWon+m.SecondCitiesWon==3&&Math.Max(m.FirstCitiesWon,m.SecondCitiesWon)>=2,"three city majority");
   if(m.Phase==MatchPhase.BalconySpeech&&age>.5f&&n.LocalPlayer==m.ElectionWinner)m.EndLocalSpeech();
   if(m.Phase==MatchPhase.WarehouseInteraction){if(role=="host"&&age>.5f&&n.TryGetPlayerObject(m.ElectionWinner,out var winner))winner.GetComponent<NetworkCharacterController>().Teleport(RallyWarehouse.InteractionPoint+Vector3.back,Quaternion.identity);if(age>1)m.ActivateLocalWarehouse();}
   if(m.Phase==MatchPhase.WarehouseAction){Need(m.PhaseTimer.TargetTick.Value-m.WarehouseActionTick==6*n.TickRate,"finale duration");m.ActivateLocalWarehouse();}
   if(m.Phase==MatchPhase.MatchComplete&&age>.6f){Need(m.MatchCompleteTick-m.WarehouseActionTick==6*n.TickRate,"single finale");Signal("complete");if(Both("complete")){done=true;Log("PASS ELECTION_REVAMP_"+mode.ToUpperInvariant()+"_THREE_CITY_ELECTION_FINALE");StartCoroutine(Exit());}}
  }
 }
 System.Collections.IEnumerator Shot(string label){yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(dir,role+"-"+label+".png"));Log("SCREEN "+label+" "+Screen.width+"x"+Screen.height);}
 System.Collections.IEnumerator Exit(){Call(ui,"ReturnToMainMenu");float end=Time.realtimeSinceStartup+15;while((Get(ui,"runner")!=null||(bool)Get(ui,"stopping"))&&Time.realtimeSinceStartup<end)yield return null;if(Get(ui,"runner")!=null||Get(ui,"completedMatch")!=null){Log("FAIL menu cleanup");Application.Quit(1);}else{Log("PASS RETURN_MENU_CLEANUP");Application.Quit(0);}}
 void Finish(bool pass,string text){if(done)return;done=true;Log((pass?"PASS ":"FAIL ")+text);Application.Quit(pass?0:1);}
}
#endif