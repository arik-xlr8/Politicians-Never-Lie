using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Fusion;
public class M6AIStabilitySmokeProbe:MonoBehaviour
{
 const BindingFlags H=BindingFlags.Instance|BindingFlags.NonPublic;
 FusionLauncher launcher;NetworkRunner runner;MatchController match;string role,folder,lastPhase;float begin,nextSample;int sent;bool ready,sealedStream,done;
 readonly Dictionary<string,string> statuses=new Dictionary<string,string>();
 static string Arg(string n){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,n);return i<0?null:a[i+1];}
 static object Field(object o,string n)=>o.GetType().GetField(n,H).GetValue(o);
 static void SetField(object o,string n,object v)=>o.GetType().GetField(n,H).SetValue(o,v);
 static object Call(object o,string n,params object[] args)=>o.GetType().GetMethod(n,H).Invoke(o,args);
 void Log(string s)=>File.AppendAllText(Path.Combine(folder,role+"-result.txt"),DateTime.UtcNow.ToString("O")+" "+s+"\n");
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot(){if(Arg("-aiDiagRole")!=null)new GameObject("REMOVABLE CONTROLLED M6 AI FIXTURE").AddComponent<M6AIStabilitySmokeProbe>();}
 void Start(){role=Arg("-aiDiagRole");folder=Arg("-aiDiagFolder");begin=Time.realtimeSinceStartup;if(Arg("-aiDiagCap")=="60")Application.targetFrameRate=60;launcher=FindFirstObjectByType<FusionLauncher>();SetField(launcher,"playerName",role=="host"?"DiagnosticHost":"DiagnosticClient");SetField(launcher,"roomName",Arg("-aiDiagRoom"));Log("Synthetic text, "+(Arg("-aiDiagReal")=="1"?"REAL packaged PoliticalAI/OpenAI":"CONTROLLED HTTP scores")+" and actual Fusion, no physical microphone; targetFPS="+Application.targetFrameRate+" vsync="+QualitySettings.vSyncCount);Call(launcher,"StartConnection",role=="host"?GameMode.Host:GameMode.Client);}
 void Update(){if(done)return;try{Check();}catch(Exception e){done=true;Log("FAIL "+e);Application.Quit(1);}}
 void Check(){if(Time.realtimeSinceStartup-begin>600)throw new Exception("Diagnostic overall deadline");runner=Field(launcher,"runner") as NetworkRunner;if(runner==null||!runner.IsRunning)return;if(match==null)match=runner.GetAllBehaviours<MatchController>().FirstOrDefault();if(match==null||!match.IsUsable)return;
 var mic=launcher.GetComponent<RallyMicrophone>();mic.enabled=false;mic.StopCaptureAndDiscard();
 string phase=match.Phase.ToString();if(phase!=lastPhase){Log("PHASE "+phase+" ai="+match.AIState);lastPhase=phase;}
 if(role=="host"&&match.Evaluator!=null)foreach(var r in match.Evaluator.Records){string id=r.Identity.requestId;string status=r.Status.ToString();if(!statuses.TryGetValue(id,out var prev)||prev!=status){statuses[id]=status;Log("REQUEST p="+r.Identity.player+" segment="+r.Identity.segment+" final="+r.Identity.final+" status="+status+" queueAge="+(Time.realtimeSinceStartup-r.RequestedAt).ToString("F3")+" inference="+(r.Result?.InferenceSeconds??0)+" textChars="+r.Text.Length+" contextChars="+r.Context.Length+" error="+r.Error);}}
 if(Time.realtimeSinceStartup>nextSample){nextSample=Time.realtimeSinceStartup+5;Log("FRAME fps="+(1/Time.smoothDeltaTime).ToString("F1")+" phase="+phase);}
 if(match.Phase==MatchPhase.Lobby){if(!ready&&match.AIReady&&match.CanSetReady(runner.LocalPlayer)){ready=true;match.SetLocalReady(true);}return;}
 if(match.Phase==MatchPhase.Cancelled)throw new Exception("Unexpected cancellation");
 if(match.Phase==MatchPhase.RallySpeech||match.Phase==MatchPhase.AwaitingFinalEvaluation){
 int elapsed=match.Phase==MatchPhase.RallySpeech?(int)((runner.Tick.Raw-match.SpeechStartTick)*1000L/runner.TickRate):match.SpeechDurationMs;
 while(sent<RallyTranscriptLedger.MaxSegments&&elapsed>=Math.Min((sent+1)*15000,RallyTranscriptLedger.MaxDurationMs)){
 string text=Texts[(sent+(role=="host"?0:1))%Texts.Length];
 match.SubmitLocalTranscript(match.EvaluationTicket,match.TranscriptSession.ToString(),runner.LocalPlayer==match.CurrentSpeaker?TranscriptRole.Speaker:TranscriptRole.Counterpropagandist,sent,Math.Min((sent+1)*15000,RallyTranscriptLedger.MaxDurationMs),0,text);sent++;Log("SUBMIT segment="+sent+" textChars="+text.Length);
 }
 if(match.Phase==MatchPhase.AwaitingFinalEvaluation&&!sealedStream){sealedStream=true;match.SealLocalTranscript(match.EvaluationTicket,match.TranscriptSession.ToString(),sent,TranscriptStatus.Complete);Log("SEALED "+sent);}
 }
 if(match.Phase==MatchPhase.CityPreparation)match.ReadyForTransition();
 if(match.Phase==MatchPhase.AwaitingFinalEvaluation){if(match.CanReadyForTransition(runner.LocalPlayer))throw new Exception("Ready bypassed AI barrier");match.ReadyForTransition();}
 if(match.Phase==MatchPhase.RoleTransition){if(role=="host" && (match.Evaluator.Records.Count!=8 || match.Evaluator.Records.Any(r=>!r.Succeeded)))throw new Exception("Expected all 6 segments and both finals to succeed");done=true;Log((match.CurrentSlotOutcome==RallySlotOutcome.Valid?"PASS":"FAIL")+" full 40s dual-stream slot outcome="+match.CurrentSlotOutcome+" ai="+match.AIState);File.WriteAllText(Path.Combine(folder,role+"-done"),"ok");StartCoroutine(Exit());}
 }
 IEnumerator Exit(){float end=Time.realtimeSinceStartup+5;while(Time.realtimeSinceStartup<end&&!(File.Exists(Path.Combine(folder,"host-done"))&&File.Exists(Path.Combine(folder,"client-done"))))yield return null;yield return new WaitForSeconds(1);Application.Quit();}
 static readonly string[] Texts={
 "Degerli hemsehrilerim, sehrimizde yasayan herkesin kaliteli egitime, ulasima ve saglik hizmetlerine erisebilmesini istiyoruz. Belediye butcesinin her kalemini internetten yayinlayacagiz. Her mahallede halkin katilabilecegi acik toplantilar yapacagiz. Otobus seferlerini ihtiyacin yuksek oldugu saatlerde artiracagiz.",
 "Kaynaklari israf etmeden once mevcut ihtiyaclari olcecek, sonra sonucunu halka aciklayacagiz. Esnafimizin ruhsat islemlerini kolaylastiracagiz. Yoksul ailelere verilen desteklerin hangi olcutlerle dagitildigini duyuracagiz. Elestiriye acik bir belediye yonetimi kuracagiz.",
 "Rakibimin vaatlerini finanse edecek kaynaklari aciklamadigini dusunuyorum. Butcemizin sinirlari vardir. Harcamalari once bagimsiz bir denetimden gecirmeliyiz. Ozel girisimcilerin rekabet etmesini destekliyorum, ancak kamu ihalelerinde kayirmaciliga izin vermemeliyiz.",
 "Mahalle toplantilarinda herkes dusuncesini ozgurce soyleyebilmeli. Kararlarin gerekcesini ve maliyetini yayinlayacagiz. Yatirimlari oncelikle ihtiyaci en fazla olan mahallelerde yapacagiz. Boylece kamu kaynaklarini daha adil kullanacak ve belediyeyi halka hesap verir hale getirecegiz."};
}
