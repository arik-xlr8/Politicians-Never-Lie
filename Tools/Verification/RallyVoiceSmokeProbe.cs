using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using Fusion.Sockets;
using UnityEngine;

// Isolated test build only. Synthetic microphone clip, real Fusion PCM and
// production STT request/assembly with a controlled localhost HTTP fixture.
public sealed class RallyVoiceSmokeProbe:MonoBehaviour
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    FusionLauncher launcher;MatchController match;NetworkRunner runner;RallyMicrophone mic;RallyVoice voice;
    string role,folder;float began,turnAt,cancelAt=-1;int epoch=-1,turn=-1;bool done,leaving,restarted;float sourcePeak,listenerPeak;
    float previousGain=-1,previousAt;int smoothSamples;
    int renderFrames;float[] output=new float[1024];readonly HashSet<string> once=new HashSet<string>();
    static string Arg(string n){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,n);return i<0?null:a[i+1];}
    static object Field(object o,string n)=>o.GetType().GetField(n,Hidden).GetValue(o);
    static void Field(object o,string n,object v)=>o.GetType().GetField(n,Hidden).SetValue(o,v);
    static object Call(object o,string n,params object[] a)=>o.GetType().GetMethod(n,Hidden).Invoke(o,a);
    void Set(string n,object v)=>typeof(MatchController).GetProperty(n).SetValue(match,v);
    void Need(bool ok,string why){if(!ok)throw new Exception(why);}
    void Log(string s)=>File.AppendAllText(Path.Combine(folder,role+"-result.txt"),s+"\n");
    bool Once(string s)=>once.Add(epoch+"/"+s);
    void Mark(string s){File.WriteAllText(Path.Combine(folder,role+"-"+s),"ok");}
    bool Both(string s)=>File.Exists(Path.Combine(folder,"host-"+s))&&File.Exists(Path.Combine(folder,"client-"+s));
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot(){if(Arg("-voiceRole")!=null)new GameObject("REMOVABLE VOICE FIXTURE").AddComponent<RallyVoiceSmokeProbe>();}
    void Start()
    {
        role=Arg("-voiceRole");folder=Arg("-voiceFolder");began=Time.realtimeSinceStartup;
        Application.runInBackground=true;Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
        launcher=FindFirstObjectByType<FusionLauncher>();mic=launcher.GetComponent<RallyMicrophone>();voice=launcher.GetComponent<RallyVoice>();
        Field(launcher,"playerName",role=="host"?"Çağrı":"Şule");Field(launcher,"roomName",Arg("-voiceRoom"));
        Log("Controlled tones only; physical microphone disabled. Real Fusion and mixer playback.");
        Call(launcher,"StartConnection",role=="host"?GameMode.Host:GameMode.Client);
    }
    void Update(){if(!done)try{Check();}catch(Exception e){Finish(false,e.ToString());}}
    void Check()
    {
        Need(Time.realtimeSinceStartup-began<155,"Fixture timeout");runner=Field(launcher,"runner") as NetworkRunner;
        if(leaving)
        {
            if(runner!=null||(bool)Field(launcher,"stopping"))return;
            Need(Field(voice,"speaker")==null&&!mic.IsCapturing,"Voice/mic not cleaned after disconnect");Mark("left");
            if(!Both("left"))return;
            if(role=="host"||File.Exists(Path.Combine(folder,"host-ready")))
            {leaving=false;restarted=true;match=null;epoch=-1;Field(launcher,"roomName",Arg("-voiceRoom")+"-new");Call(launcher,"StartConnection",role=="host"?GameMode.Host:GameMode.Client);Mark("restarting");}
            return;
        }
        if(runner==null||!runner.IsRunning)return;
        if(restarted && role=="host" && !File.Exists(Path.Combine(folder,"host-ready")))Mark("ready");
        if(match==null){match=runner.GetAllBehaviours<MatchController>().FirstOrDefault();if(match==null)return;if(role=="host"){match.Evaluator.enabled=false;Call(match.Evaluator,"StopRequests");}}
        if(!match.IsUsable)return;
        if(restarted)
        {
            if(runner.ActivePlayers.Count()!=2||!match.HasDisplayName(match.PlayerTwo))return;
            Need(match.Phase==MatchPhase.Lobby&&Field(voice,"speaker")==null&&Field(voice,"epoch").Equals(-1)&&!mic.IsCapturing&&FindObjectsByType<NetworkRunner>(FindObjectsSortMode.None).Length==1,"Fresh session leaked audio/runner");
            Mark("fresh");if(Both("fresh"))Finish(true,"Fresh two-peer lobby, empty voice state, no duplicate Runner");return;
        }
        if(match.Phase==MatchPhase.Cancelled)
        {Need(role=="host"&&File.Exists(Path.Combine(folder,"client-disconnect")),"Unexpected cancellation");if(cancelAt<0)cancelAt=Time.realtimeSinceStartup;if(Time.realtimeSinceStartup-cancelAt<.25f)return;Need(Field(voice,"speaker")==null,"Cancel playback cleanup");Log("PASS disconnect still cancels; voice cleaned");leaving=true;Call(launcher,"LeaveSession");return;}
        if(match.Phase==MatchPhase.Lobby)
        {if(role=="host")Call(match,"ReportAIReadiness",true,"CONTROLLED");if(match.CanSetReady(runner.LocalPlayer)&&!match.ReadyFor(runner.LocalPlayer))match.SetLocalReady(true);return;}
        if(match.Phase==MatchPhase.CityPreparation)
        {if(role=="host")Set("FirstSpeaker",match.PlayerOne);match.ReadyForTransition();return;}
        if(match.Phase==MatchPhase.RoleTransition)
        {
            if(Time.realtimeSinceStartup-turnAt<21)return;
            Need(Field(voice,"speaker")==null,"Role transition old audio");
            match.ReadyForTransition();return;
        }
        if(match.Phase!=MatchPhase.RallySpeech)return;
        if(epoch!=match.SpeechStartTick)
        {
            epoch=match.SpeechStartTick;turn=match.CurrentSpeechIndex;turnAt=Time.realtimeSinceStartup;sourcePeak=listenerPeak=0;renderFrames=0;previousGain=-1;smoothSamples=0;
            mic.enabled=false;mic.StopCaptureAndDiscard();
            float[] samples=new float[61*16000];for(int i=0;i<samples.Length;i++)samples[i]=.08f*Mathf.Sin(2*Mathf.PI*(role=="host"?440:660)*i/16000);
            var clip=AudioClip.Create("Synthetic local mic",61*16000,1,16000,false);clip.SetData(samples,0);
            Field(mic,"clip",clip);Field(mic,"samples",new float[samples.Length]);Field(mic,"rate",16000);Field(mic,"channels",1);
            Field(mic,"match",match);Field(mic,"ticket",match.EvaluationTicket);Field(mic,"session",match.TranscriptSession.ToString());
            Field(mic,"role",runner.LocalPlayer==match.CurrentSpeaker?TranscriptRole.Speaker:TranscriptRole.Counterpropagandist);
            Field(mic,"windowStarted",true);Field(mic,"captureStopped",false);Field(mic,"failure",TranscriptStatus.Pending);
            Field(mic,"queued",0);Field(mic,"submitted",0);Field(mic,"captureStartMs",0);Field(mic,"lastPosition",0);
            var levels=(float[])Field(PresentationAudio.Instance,"levels");for(int i=0;i<levels.Length;i++)levels[i]=i<=1?1:0;Call(PresentationAudio.Instance,"RefreshMix");
            Log("TURN "+turn+" local="+(runner.LocalPlayer==match.CurrentSpeaker?"stage":"counter")+" shared synthetic microphone clip");
        }
        renderFrames++;float age=Time.realtimeSinceStartup-turnAt;Field(mic,"lastPosition",Math.Min(60*16000,(int)(age*16000)));
        if(role=="host")
        {
            if(runner.TryGetPlayerObject(match.CurrentSpeaker,out var a)&&runner.TryGetPlayerObject(match.Counterpropagandist,out var b))
            {a.GetComponent<NetworkCharacterController>().Teleport(new Vector3(0,1.05f,5.5f));Vector3 close=new Vector3(0,.05f,3.5f),mid=new Vector3(6,.05f,.5f),far=new Vector3(11,.05f,-11);
             b.GetComponent<NetworkCharacterController>().Teleport(age<5?close:age<6?Vector3.Lerp(close,mid,age-5):age<11?mid:Vector3.Lerp(mid,far,Mathf.Clamp01(age-11)));}
        }
        var speaker=Field(voice,"speaker") as AudioSource;
        if(speaker!=null)
        {
            speaker.GetOutputData(output,0);sourcePeak=Mathf.Max(sourcePeak,output.Max(x=>Mathf.Abs(x)));
            AudioListener.GetOutputData(output,0);listenerPeak=Mathf.Max(listenerPeak,output.Max(x=>Mathf.Abs(x)));
        }
        if(speaker!=null){
            if(previousGain>=0&&age-previousAt<.05f&&age>4&&age<15){
                Need(Mathf.Abs(speaker.volume-previousGain)<.025f,"Abrupt volume step during movement");
                if(runner.LocalPlayer==match.CurrentSpeaker)Need(speaker.volume<=previousGain+.001f,"Outward sweep became louder");smoothSamples++;
            }
            previousGain=speaker.volume;previousAt=age;
        }
        if(age>4&&Once("near"))CheckSound("near",speaker);
        if(age>7&&Once("reset-mid")){sourcePeak=listenerPeak=0;}
        if(age>10&&Once("medium"))CheckSound("medium",speaker);
        if(age>13&&Once("reset-far")){sourcePeak=listenerPeak=0;}
        if(age>15&&Once("far")){CheckSound("far",speaker);Need(smoothSamples>100,"Missing smooth movement samples");Log("PASS smooth outward sweep samples="+smoothSamples);}
        if(age>15.3f&&Once("stale"))
        {
            int received=voice.ReceivedFrames;var other=runner.LocalPlayer==match.PlayerOne?match.PlayerTwo:match.PlayerOne;
            voice.Receive(runner,other,ReliableKey.FromInts(RallyVoice.Magic,epoch-1,999,runner.Tick.Raw),new byte[1600]);
            voice.Receive(runner,other,ReliableKey.FromInts(RallyVoice.Magic,epoch,0,runner.Tick.Raw),new byte[1600]);
            voice.Receive(runner,other,ReliableKey.FromInts(RallyVoice.Magic,epoch,999,runner.Tick.Raw),new byte[3]);
            if(runner.IsServer)voice.Receive(runner,runner.LocalPlayer,ReliableKey.FromInts(RallyVoice.Magic,epoch,999,runner.Tick.Raw),new byte[1600]);
            Need(voice.ReceivedFrames==received,"Stale/duplicate/malformed/self accepted");Log("PASS stale/duplicate/malformed/self rejection");
        }
        if(age>16.2f&&Once("stt"))
        {Call(mic,"QueueSegment",15000);var jobs=Field(mic,"jobs");var job=jobs.GetType().GetMethod("Dequeue").Invoke(jobs,null);mic.StartCoroutine((IEnumerator)Call(mic,"Recognize",job));}
        if(age>18&&Once("stt-check"))
        {
            Need((int)Field(mic,"submitted")==1&&mic.LatestConfirmed=="Kontrollü ses.","Concurrent STT assembly failed: "+mic.LastError);
            Need(voice.SentFrames>80&&voice.ReceivedFrames>80,"Duplex PCM missing");
            int last=(int)Field(mic,"lastPosition");Call(mic,"Fail",TranscriptStatus.RecognitionFailed,"controlled unavailable STT");Need(mic.IsCapturing,"STT failure killed shared voice capture");
            ((Dictionary<int,float>)Field(voice,"outstanding"))[1000]=Time.realtimeSinceStartup-2;
            Log("PASS shared clip STT request/confirmed transcript while duplex PCM; STT failure retains voice; queued="+mic.SegmentIndex);Mark("stt-"+turn);
        }
        if(age>20&&Once("done"))
        {Log("THROUGHPUT sent="+voice.SentFrames+" received="+voice.ReceivedFrames+" fps="+(renderFrames/age)+" offset="+Field(mic,"voiceOffset")+" position="+Field(mic,"lastPosition")+" outstanding="+((Dictionary<int,float>)Field(voice,"outstanding")).Count);Need(!((Dictionary<int,float>)Field(voice,"outstanding")).ContainsKey(1000),"Expired ACK permanently blocked");Need(voice.SentFrames>180&&voice.ReceivedFrames>175,"Voice throughput too low after STT failure");Log("PASS expired ACK recovery; sent="+voice.SentFrames+" received="+voice.ReceivedFrames);Mark("turn-"+turn);}
        if(age>20.5f&&Both("turn-"+turn))
        {
            if(turn==0&&role=="host")Call(match,"TryInvalidateTurn",match.EvaluationTicket,"CONTROLLED voice fixture skips scoring");
            if(turn==1&&role=="client"){Mark("disconnect");leaving=true;Call(launcher,"LeaveSession");}
        }
    }
    void CheckSound(string range,AudioSource speaker)
    {
        Need(speaker!=null&&speaker.isPlaying&&!speaker.mute&&voice.ReceivedFrames>20,"No decoded playing voice");
        bool remoteStage=runner.LocalPlayer!=match.CurrentSpeaker;
        Need(speaker.spatialBlend==(remoteStage?0:1),"Wrong stage/counter spatial role");
        Need(speaker.outputAudioMixerGroup==PresentationAudio.Instance.Group(PresentationAudio.Bus.Voice),"Wrong mixer bus");
        Need(sourcePeak>.00001f&&listenerPeak>.00001f,"Muted PCM or post-mixer listener output "+sourcePeak+" / "+listenerPeak);
        Need(sourcePeak<.2f&&listenerPeak<.2f,"Unexpected clipping/duplicate output");
        Need(speaker.volume>=.004f&&speaker.volume<=1,"Silent/out of range voice gain");
        var filter=speaker.GetComponent<AudioLowPassFilter>();Need(filter.enabled==!remoteStage,"Lowpass role");
        var high=speaker.GetComponent<AudioHighPassFilter>();Need(high!=null&&high.enabled==!remoteStage,"Highpass role isolation");
        if(remoteStage)Need(speaker.volume==1&&filter.cutoffFrequency==16000&&high.cutoffFrequency==10,"Stage inherited counter settings");
        else if(range=="near")Need(speaker.volume>.27f&&speaker.volume<=.3f&&filter.cutoffFrequency>8800&&high.cutoffFrequency<110,"Close counter mix");
        else if(range=="medium")Need(speaker.volume>.05f&&speaker.volume<.065f&&filter.cutoffFrequency<8000&&high.cutoffFrequency>170,"Medium counter mix");
        else Need(speaker.volume<.0125f&&filter.cutoffFrequency<3000&&high.cutoffFrequency>450,"Far faint/thin counter mix");
        Need(FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Count(s=>s.gameObject.name=="Remote rally voice")==1,"Duplicate remote voice source");
        runner.TryGetPlayerObject(match.PlayerOne,out var p1);runner.TryGetPlayerObject(match.PlayerTwo,out var p2);
        Log("DISTANCE "+range+" metres="+Vector3.Distance(p1.transform.position,p2.transform.position)+" highpass="+high.cutoffFrequency);
        Log("PASS "+range+" remote="+(remoteStage?"stage":"counter")+" sourcePeak="+sourcePeak+" postMixerPeak="+listenerPeak+" gain="+speaker.volume+" cutoff="+filter.cutoffFrequency+" frames="+voice.ReceivedFrames+" sent="+voice.SentFrames+" fps="+(renderFrames/(Time.realtimeSinceStartup-turnAt))+" outstanding="+((Dictionary<int,float>)Field(voice,"outstanding")).Count);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder,role+"-turn"+turn+"-"+range+".png"));
    }
    void Finish(bool ok,string why){done=true;Log((ok?"PASS ":"FAIL ")+why);StartCoroutine(Exit(ok));}
    IEnumerator Exit(bool ok){yield return new WaitForSeconds(1);Application.Quit(ok?0:1);}
}
