using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using Fusion.Sockets;
using UnityEngine;

// Removed from all deliverables. Synthetic samples, real Fusion and local HTTP STT fixture.
public sealed class MicrophoneMuteSmokeProbe:MonoBehaviour
{
 const BindingFlags H=BindingFlags.Instance|BindingFlags.NonPublic;
 FusionLauncher launcher;MatchController match;NetworkRunner runner;RallyMicrophone mic;RallyVoice voice;
 string role,folder;float began,at;int epoch=-1,turn;bool done,left,restarted;int sent,received;
 readonly HashSet<string> once=new HashSet<string>();
 static string Arg(string n){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,n);return i<0?null:a[i+1];}
 static object F(object o,string n)=>o.GetType().GetField(n,H).GetValue(o);
 static void F(object o,string n,object v)=>o.GetType().GetField(n,H).SetValue(o,v);
 static object C(object o,string n,params object[] a)=>o.GetType().GetMethod(n,H).Invoke(o,a);
 bool Once(string n)=>once.Add(epoch+"/"+n);
 void Need(bool b,string why){if(!b)throw new Exception(why);}
 void Log(string s)=>File.AppendAllText(Path.Combine(folder,role+"-result.txt"),s+"\n");
 void Mark(string s)=>File.WriteAllText(Path.Combine(folder,role+"-"+s),"ok");
 bool Both(string s)=>File.Exists(Path.Combine(folder,"host-"+s))&&File.Exists(Path.Combine(folder,"client-"+s));
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot(){if(Arg("-muteRole")!=null)new GameObject("REMOVABLE MUTE FIXTURE").AddComponent<MicrophoneMuteSmokeProbe>();}
 void Start(){role=Arg("-muteRole");folder=Arg("-muteFolder");began=Time.realtimeSinceStartup;Application.runInBackground=true;launcher=FindFirstObjectByType<FusionLauncher>();mic=launcher.GetComponent<RallyMicrophone>();voice=launcher.GetComponent<RallyVoice>();F(launcher,"playerName",role=="host"?"Çağrı":"Şule");F(launcher,"roomName",Arg("-muteRoom"));C(launcher,"StartConnection",role=="host"?GameMode.Host:GameMode.Client);Log("SIMULATED audio + controlled STT; actual two-process Fusion. No physical microphone.");}
 void Update(){if(!done)try{Check();}catch(Exception e){Finish(false,e.ToString());}}
 void Check(){
  Need(Time.realtimeSinceStartup-began<160,"Deadline");runner=F(launcher,"runner") as NetworkRunner;
  if(left){if(runner!=null||(bool)F(launcher,"stopping"))return;Need(!mic.IsMuted&&!mic.IsCapturing&&F(voice,"speaker")==null,"Disconnect cleanup");Mark("left");if(!Both("left"))return;if(role=="host"||File.Exists(Path.Combine(folder,"host-new"))){left=false;restarted=true;match=null;C(launcher,"StartConnection",role=="host"?GameMode.Host:GameMode.Client);}return;}
  if(runner==null||!runner.IsRunning)return;
  if(restarted&&role=="host")Mark("new");
  if(match==null){match=runner.GetAllBehaviours<MatchController>().FirstOrDefault();if(match==null)return;if(role=="host"){match.Evaluator.enabled=false;C(match.Evaluator,"StopRequests");}}
  if(!match.IsUsable)return;
  if(Once("phase-"+match.Phase))Log("PHASE "+match.Phase+" slot="+match.CurrentSpeechIndex+" submitted="+F(mic,"submitted"));
  if(turn==1 && match.Phase==MatchPhase.AwaitingFinalEvaluation && Once("diagnostic-"+(int)(Time.realtimeSinceStartup-at)/5))Log("DIAG submitted="+F(mic,"submitted")+" running="+F(mic,"requestRunning")+" failure="+F(mic,"failure")+" error="+mic.LastError+" ready="+(match.Transcripts==null?"client":match.Transcripts.Ready.ToString())+" outcome="+match.CurrentSlotOutcome);

  if(restarted){if(runner.ActivePlayers.Count()!=2||!match.HasDisplayName(match.PlayerTwo))return;Need(!mic.IsMuted&&!mic.IsCapturing&&match.Phase==MatchPhase.Lobby&&FindObjectsByType<NetworkRunner>(FindObjectsSortMode.None).Length==1,"Fresh default/session");Mark("fresh");if(Both("fresh"))Finish(true,"Fresh two-peer lobby: unmuted default, no duplicate capture/Runner");return;}
  if(match.Phase==MatchPhase.Cancelled){Need(role=="host"&&File.Exists(Path.Combine(folder,"client-disconnect")),"Unexpected cancel");mic.ResetMuteForSession();left=true;C(launcher,"LeaveSession");return;}
  if(match.Phase==MatchPhase.Lobby){if(role=="host")C(match,"ReportAIReadiness",true,"CONTROLLED");if(match.CanSetReady(runner.LocalPlayer)&&!match.ReadyFor(runner.LocalPlayer))match.SetLocalReady(true);return;}
  if(Arg("-muteUi")!=null && match.Phase==MatchPhase.CityPreparation){
   if(Time.frameCount%30==0)File.WriteAllText(Path.Combine(folder,role+"-ui-state.txt"),"muted="+mic.IsMuted+" captured="+F(launcher,"gameplayCaptured")+" cursor="+Cursor.lockState+" visible="+Cursor.visible+" size="+Screen.width+"x"+Screen.height+" phase="+match.Phase);
   string shot=Path.Combine(folder,role+"-capture-request");if(File.Exists(shot)){string name=File.ReadAllText(shot);File.Delete(shot);ScreenCapture.CaptureScreenshot(Path.Combine(folder,name+".png"));}
   if(File.Exists(Path.Combine(folder,"ui-done"))){Finish(true,"UI interaction observed; manual automation evidence stored");}return;
  }
  if(match.Phase==MatchPhase.CityPreparation){if(role=="host"){
   if(Once("fixture-first"))Log("FIXTURE initial current="+match.FirstSpeaker+" historical="+match.CityFirstSpeakers[match.CurrentCityIndex]+"; deterministic Host speaker set in BOTH public fields");
   typeof(MatchController).GetProperty("FirstSpeaker").SetValue(match,match.PlayerOne);
   match.CityFirstSpeakers.Set(match.CurrentCityIndex,match.PlayerOne);
  }match.ReadyForTransition();return;}
  if(match.Phase==MatchPhase.RoleTransition){Need(match.CurrentSpeechIndex==0,"Extra slot");if(Once("review")){Need((int)F(mic,"submitted")==2,"Partial final transcript count");Log("PASS partial permitted transcript, FINAL atomic controlled score, Ready barrier; no timer reset");Mark("review");}if(Both("review"))match.ReadyForTransition();return;}
  if(match.Phase==MatchPhase.RallyComplete){
   Need(mic.IsMuted,"Mute did not survive role completion");
   if(match.OwnEvaluationHistory.Any(v=>v.speech==1&&v.final&&v.status=="Empty")){
    Need(match.FirstOverall.CompletedSpeeches==1&&!match.SecondOverall.Established,"Empty stage changed Overall");
    if(Once("empty-log"))Log("PASS entirely muted early speech: Empty final; no STT HTTP, no AI requests/score, no extra donation/Overall; summary Ready reachable");Mark("empty");
    if(Both("empty")&&role=="client"){Mark("disconnect");left=true;C(launcher,"LeaveSession");}
   }return;
  }
  if(match.Phase==MatchPhase.AwaitingFinalEvaluation){
   if(Once("final-job")){F(mic,"captureStopped",true);C(mic,"QueueSegment",match.CaptureDurationMs);RecognizeNext();}
   if(!(bool)F(mic,"requestRunning")&&(int)F(mic,"submitted")== (turn==0?2:1)){
    if(Once("seal"))match.SealLocalTranscript(match.CaptureTicket,match.TranscriptSession.ToString(),turn==0?2:1,TranscriptStatus.Complete);
    if(role=="host"&&match.Transcripts.Ready){
     if(turn==0&&Once("score"))CompleteControlled();
     if(turn==1){C(match.Evaluator,"Update");Need(((System.Collections.ICollection)F(match.Evaluator,"requests")).Count==0,"Empty triggered API request");}
    }
   }return;
  }
  if(match.Phase!=MatchPhase.RallySpeech)return;
  if(epoch!=match.SpeechStartTick){
   Need(match.CityFirstSpeakers[match.CurrentCityIndex]==match.FirstSpeaker,"Fixture historical/current speaker mismatch");
   epoch=match.SpeechStartTick;turn=match.CurrentSpeechIndex;at=Time.realtimeSinceStartup;
   mic.enabled=false;mic.StopCaptureAndDiscard();
   F(mic,"match",match);F(mic,"ticket",match.CaptureTicket);F(mic,"session",match.TranscriptSession.ToString());F(mic,"role",runner.LocalPlayer==match.CurrentSpeaker?TranscriptRole.Speaker:TranscriptRole.Counterpropagandist);
   F(mic,"rate",16000);F(mic,"channels",1);F(mic,"lastPosition",0);F(mic,"queued",0);F(mic,"submitted",0);F(mic,"captureStartMs",0);F(mic,"windowStarted",true);F(mic,"captureStopped",false);F(mic,"failure",TranscriptStatus.Pending);
   mic.SetMuted(turn==1);((MicrophoneRoutingGate)F(mic,"routing")).BeginWindow();
   var samples=new float[31*16000];for(int i=0;i<samples.Length;i++)samples[i]=.08f*Mathf.Sin(2*Mathf.PI*(role=="host"?440:660)*i/16000);
   var clip=AudioClip.Create("Synthetic microphone",samples.Length,1,16000,false);clip.SetData(samples,0);F(mic,"clip",clip);F(mic,"samples",new float[samples.Length]);
   typeof(RallyMicrophone).GetProperty("CaptureStatus").SetValue(mic,"MIC LIVE — speak now");
   C(launcher,"ReleaseGameplayInput");Log("TURN "+turn+" role="+(runner.LocalPlayer==match.CurrentSpeaker?"stage":"counter")+" deadline="+match.SpeechDeadline.TargetTick);
  }
  float age=Time.realtimeSinceStartup-at;F(mic,"lastPosition",(int)(age*16000));
  if(turn==1){Need(mic.IsMuted&&!mic.ReadVoiceFrame(new float[1600])&&voice.SentFrames==0,"Full-muted role leaked");if(age>5&&match.CanEndSpeech(runner.LocalPlayer))match.EndLocalSpeech();return;}
  bool off=age>=3&&age<7?role=="host":age>=7&&age<11?role=="client":age>=11&&age<16;
  mic.SetMuted(off);mic.SetMuted(off); // Duplicate setter cannot requeue a control edge.
  if(age>2&&Once("duplex")){Need(voice.SentFrames>10&&voice.ReceivedFrames>10,"Initial duplex");Log("PASS initial both-direction audio");}
  foreach(int start in new[]{3,7,11}){
   if(age>start+1&&Once("snapshot"+start)){sent=voice.SentFrames;received=voice.ReceivedFrames;ScreenCapture.CaptureScreenshot(Path.Combine(folder,role+"-mute-"+start+".png"));}
   if(age>start+2.5f&&Once("check"+start)){
    bool peerOff=start==3?role=="client":start==7?role=="host":true;
    Need(off?voice.SentFrames==sent:voice.SentFrames>sent+5,"Local mute send/resume");
    Need(peerOff?voice.ReceivedFrames==received:voice.ReceivedFrames>received+5,"Remote mute/continued playback");
    var speaker=F(voice,"speaker") as AudioSource;Need(speaker!=null&&speaker.isPlaying&&!speaker.mute&&speaker.outputAudioMixerGroup==PresentationAudio.Instance.Group(PresentationAudio.Bus.Voice),"Mute changed receiver/mixer");
    if(peerOff){var pcm=new float[1600];((RallyVoiceBuffer)F(voice,"buffer")).Read(pcm);Need(pcm.All(x=>x==0),"Buffered remote speech leak");}
    Need(mic.IsCapturing&&FindObjectsByType<RallyMicrophone>(FindObjectsSortMode.None).Length==1,"Mic recreated/stopped");
    Log("PASS edge "+start+" localMuted="+off+" sent="+voice.SentFrames+" received="+voice.ReceivedFrames+" stable capture / unchanged remote mixer");
   }
  }
  if(age>16.3f&&Once("stt")){C(mic,"QueueSegment",15000);RecognizeNext();}
  if(age>18&&Once("resumed")){Need(!mic.IsMuted&&mic.LatestConfirmed=="Kontrollü ses.","STT resume/permitted partial: "+mic.LastError);Need((int)F(mic,"voiceOffset")>16*16000,"Voice replayed old samples");ScreenCapture.CaptureScreenshot(Path.Combine(folder,role+"-resumed.png"));Log("PASS shared filtered STT, resumed fresh voice cursor and both directions");}
  if(age>25&&match.CanEndSpeech(runner.LocalPlayer))match.EndLocalSpeech();
 }
 void RecognizeNext(){var q=F(mic,"jobs");var j=q.GetType().GetMethod("Dequeue").Invoke(q,null);if(turn==1)Need(j.GetType().GetField("Wav").GetValue(j)==null,"All muted produced WAV");mic.StartCoroutine((IEnumerator)C(mic,"Recognize",j));}
 void CompleteControlled(){
  var ai=match.Evaluator;var records=(List<RallyEvaluationRecord>)F(ai,"records");records.Clear();F(ai,"turnTick",match.SpeechStartTick);
  foreach(var player in new[]{match.PlayerOne,match.PlayerTwo}){
   var id=new RallyAIIdentity{requestId=Guid.NewGuid().ToString("N"),match=match.TranscriptSession.ToString(),city=match.CurrentCityIndex,speech=0,startTick=match.SpeechStartTick,player=player.PlayerId,role=player==match.CurrentSpeaker?"Speaker":"Counterpropagandist",segment=-1,final=true};
   var r=new RallyEvaluationRecord(id,match.Transcripts.TextFor(player.PlayerId),"",Time.realtimeSinceStartup){Status=RallyAIStatus.Complete,Result=new RallyAIResult(70,Enumerable.Repeat(70,6).ToArray(),Enumerable.Repeat(70,5).ToArray(),"SIMULATED",Enumerable.Repeat("SIMULATED",6).ToArray(),"SIMULATED",0,0)};records.Add(r);
  }
  Need(match.TryCompleteFinalEvaluation(match.EvaluationTicket),"Partial transcript atomic completion");
 }
 void Finish(bool ok,string why){done=true;Log((ok?"PASS ":"FAIL ")+why);StartCoroutine(Exit(ok));}
 IEnumerator Exit(bool ok){yield return new WaitForSeconds(1);Application.Quit(ok?0:1);}
}
