using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;
using UnityEngine;

// Rally-only presentation transport. Reads RallyMicrophone's existing clip; no
// second Microphone.Start, STT dependency, gameplay RPC or authoritative mutation.
public sealed class RallyVoice : MonoBehaviour
{
    public const int Rate=16000, FrameSamples=1600, Magic=0x52564F49, MaxInFlight=4;
    FusionLauncher launcher; RallyMicrophone microphone; MatchController match;
    int epoch=-1, sequence, lastReceived=-1;
    bool remoteMuted;
    readonly Dictionary<int,float> outstanding=new Dictionary<int,float>();
    readonly List<int> expired=new List<int>(MaxInFlight);
    readonly float[] frame=new float[FrameSamples];
    readonly RallyVoiceBuffer buffer=new RallyVoiceBuffer();
    AudioSource speaker; AudioClip output; AudioLowPassFilter lowPass; AudioHighPassFilter highPass;
    float lastMixAt=-1, playbackGain, playbackLow, playbackHigh;
    public int ReceivedFrames {get;private set;}
    public int SentFrames {get;private set;}
    // Remote counter voice only: close conversation, then a faint distant voice.
    // No NPC radius, capture sample, transport or shared mixer parameter is changed.
    public static float DistanceGain(float distance) { float d=Mathf.Max(0,distance-1.5f)/3;return .004f+.296f/(1+d*d); }
    public static float Cutoff(float distance)=>Mathf.SmoothStep(9000,1800,Mathf.Clamp01((distance-1.5f)/22.5f));
    public static float HighCutoff(float distance)=>Mathf.SmoothStep(100,500,Mathf.Clamp01((distance-1.5f)/22.5f));
    public static float MixBlend(float elapsed)=>1-Mathf.Exp(-Mathf.Max(0,elapsed)/.12f);
    public static bool ValidPacket(int expected,int start,int seq,int last,int age,int rate,int size)=>
        expected==start&&seq>=0&&seq<1200&&seq>last&&age>=-rate&&age<=rate&&size==FrameSamples;
    void Awake(){launcher=GetComponent<FusionLauncher>();microphone=GetComponent<RallyMicrophone>();}
    bool Sync()
    {
        var current=launcher.ActiveMatch;
        if(current==null||!current.IsUsable||!current.SpeechWindowOpen){StopVoice();return false;}
        if(current!=match||epoch!=current.SpeechStartTick){StopVoice();match=current;epoch=current.SpeechStartTick;ReceivedFrames=SentFrames=0;if(microphone.IsMuted)SendMute(true);}
        return true;
    }
    bool Authorized(PlayerRef player)=>player!=PlayerRef.None&&(player==match.CurrentSpeaker||player==match.Counterpropagandist)&&
        (player==match.PlayerOne||player==match.PlayerTwo);
    void LateUpdate()
    {
        if(!Sync())return;
        expired.Clear();foreach(var p in outstanding)if(Time.realtimeSinceStartup-p.Value>.75f)expired.Add(p.Key);
        foreach(int id in expired)outstanding.Remove(id); // Lost acknowledgements cannot mute a turn forever.
        if(Authorized(match.Runner.LocalPlayer)&&outstanding.Count<MaxInFlight&&microphone.ReadVoiceFrame(frame))SendFrame(frame);
        UpdatePlayback();
    }
    bool SendFrame(float[] samples)
    {
        if(!Sync()||microphone.IsMuted||!Authorized(match.Runner.LocalPlayer)||outstanding.Count>=MaxInFlight||samples==null||samples.Length!=FrameSamples||sequence>=1200)return false;
        byte[] bytes=new byte[FrameSamples];
        for(int i=0;i<samples.Length;i++)bytes[i]=RallyVoiceCodec.Encode(samples[i]);
        int seq=sequence++;outstanding[seq]=Time.realtimeSinceStartup;
        Send(match.Runner,ReliableKey.FromInts(Magic,epoch,seq,match.Runner.Tick.Raw),bytes);SentFrames++;return true;
    }
    public void LocalMuteChanged(bool muted)
    {
        Array.Clear(frame,0,frame.Length);outstanding.Clear();
        if(Sync())SendMute(muted);
    }
    void SendMute(bool muted)
    {
        if(!Authorized(match.Runner.LocalPlayer)||sequence>=1200)return;
        // Reliable presentation-only marker shares the monotonic audio sequence.
        // It clears the receiver jitter buffer and rejects older in-flight PCM.
        Send(match.Runner,ReliableKey.FromInts(Magic,epoch,sequence++,match.Runner.Tick.Raw),new byte[]{(byte)(muted?1:0)});
    }
    void Send(NetworkRunner runner,ReliableKey key,ReadOnlySpan<byte> bytes)
    {
        var other=runner.LocalPlayer==match.PlayerOne?match.PlayerTwo:match.PlayerOne;
        if(other==PlayerRef.None)return;
        if(runner.IsServer)runner.SendReliableDataToPlayer(other,key,bytes);else runner.SendReliableDataToServer(key,bytes);
    }
    public void Receive(NetworkRunner runner,PlayerRef source,ReliableKey key,ReadOnlySpan<byte> data)
    {
        key.GetInts(out int magic,out int start,out int seq,out int sent);
        if(magic!=Magic&&magic!=-Magic)return;
        if(!Sync()||match.Runner!=runner||start!=epoch)return;
        var other=runner.LocalPlayer==match.PlayerOne?match.PlayerTwo:match.PlayerOne;
        // Client callback identifies the recipient; its connection is the Host.
        // On Host, always authenticate the actual callback sender.
        if(!runner.IsServer)source=other;
        if(source!=other||!Authorized(source))return;
        if(magic==-Magic){if(data.Length==1)outstanding.Remove(seq);return;}
        if(data.Length==1 && data[0]<=1)
        {
            if(seq<0||seq>=1200||seq<=lastReceived)return;
            lastReceived=seq;remoteMuted=data[0]==1;buffer.Clear();return;
        }
        if(seq<0||seq>=1200||data.Length!=FrameSamples)return;
        Send(runner,ReliableKey.FromInts(-Magic,start,seq,0),new byte[]{1});
        if(!ValidPacket(epoch,start,seq,lastReceived,runner.Tick.Raw-sent,runner.TickRate,data.Length))return;
        if(remoteMuted)return;
        lastReceived=seq;buffer.Enqueue(data);ReceivedFrames++;EnsurePlayback();UpdatePlayback();
    }
    void EnsurePlayback()
    {
        if(speaker!=null)return;
        var go=new GameObject("Remote rally voice");go.transform.SetParent(transform,false);
        speaker=go.AddComponent<AudioSource>();speaker.playOnAwake=false;speaker.loop=true;speaker.dopplerLevel=0;speaker.priority=0;
        // Distance gain is applied once below. Unity supplies directional panning,
        // not a second distance curve that silently reaches zero at arena edges.
        speaker.rolloffMode=AudioRolloffMode.Custom;speaker.minDistance=1;speaker.maxDistance=1000;
        speaker.SetCustomCurve(AudioSourceCurveType.CustomRolloff,AnimationCurve.Linear(0,1,1,1));
        lowPass=go.AddComponent<AudioLowPassFilter>();lowPass.lowpassResonanceQ=1;
        highPass=go.AddComponent<AudioHighPassFilter>();highPass.highpassResonanceQ=1;
        output=AudioClip.Create("Remote rally PCM",Rate,1,Rate,true,buffer.Read);
        speaker.clip=output;UpdatePlayback();speaker.Play();
    }
    void UpdatePlayback()
    {
        if(speaker==null||match==null)return;
        var runner=match.Runner;var other=runner.LocalPlayer==match.PlayerOne?match.PlayerTwo:match.PlayerOne;
        bool stage=other==match.CurrentSpeaker;float distance=0;
        if(runner.TryGetPlayerObject(other,out var remote)&&runner.TryGetPlayerObject(runner.LocalPlayer,out var own))
        {speaker.transform.position=remote.transform.position+Vector3.up*1.55f;distance=Vector3.Distance(remote.transform.position,own.transform.position);}
        speaker.spatialBlend=stage?0:1;lowPass.enabled=highPass.enabled=!stage;
        float now=Time.realtimeSinceStartup;
        float gain=stage?1:DistanceGain(distance), low=stage?16000:Cutoff(distance), high=stage?10:HighCutoff(distance);
        // Count elapsed time once even when Receive and LateUpdate share a frame.
        // Stage PA is restored immediately; counter-only changes settle smoothly.
        float blend=stage||lastMixAt<0?1:MixBlend(now-lastMixAt);lastMixAt=now;
        playbackGain=Mathf.Lerp(playbackGain,gain,blend);
        playbackLow=Mathf.Lerp(playbackLow,low,blend);playbackHigh=Mathf.Lerp(playbackHigh,high,blend);
        lowPass.cutoffFrequency=playbackLow;highPass.cutoffFrequency=playbackHigh;
        if(PresentationAudio.Instance!=null)PresentationAudio.Instance.BindVoice(speaker,playbackGain);else speaker.volume=playbackGain;
    }
    public void StopVoice()
    {
        if(epoch==-1&&match==null&&speaker==null&&output==null)return;
        if(speaker!=null){speaker.Stop();Destroy(speaker.gameObject);speaker=null;lowPass=null;highPass=null;}
        if(output!=null){Destroy(output);output=null;}
        lastMixAt=-1;playbackGain=playbackLow=playbackHigh=0;
        remoteMuted=false;buffer.Clear();Array.Clear(frame,0,frame.Length);outstanding.Clear();expired.Clear();match=null;epoch=-1;sequence=0;lastReceived=-1;
    }
    void OnDisable()=>StopVoice();
    void OnDestroy()=>StopVoice();
}

// Bounded half-second PCM jitter buffer. No files, local echo or backlog replay.
public sealed class RallyVoiceBuffer
{
    readonly float[] ring=new float[RallyVoice.Rate/2];readonly object gate=new object();int read,write,count;bool primed;
    public void Enqueue(ReadOnlySpan<byte> pcm)
    {
        if(pcm.Length!=RallyVoice.FrameSamples)return;
        lock(gate){if(count+RallyVoice.FrameSamples>ring.Length){read=write=count=0;primed=false;}
            for(int i=0;i<RallyVoice.FrameSamples;i++){ring[write]=RallyVoiceCodec.Decode(pcm[i]);write=(write+1)%ring.Length;count++;}}
    }
    public void Read(float[] data)
    {
        lock(gate){if(!primed&&count>=RallyVoice.FrameSamples*2)primed=true;
            for(int i=0;i<data.Length;i++){if(primed&&count>0){data[i]=ring[read];ring[read]=0;read=(read+1)%ring.Length;count--;}else{data[i]=0;primed=false;}}}
    }
    public void Clear(){lock(gate){Array.Clear(ring,0,ring.Length);read=write=count=0;primed=false;}}
}

// Standard 8-bit mu-law companding halves network bandwidth (16 KB/s per
// speaker) without touching the original microphone samples used by Whisper.
public static class RallyVoiceCodec
{
    public static byte Encode(float value)
    {
        if(float.IsNaN(value)||float.IsInfinity(value))value=0;
        int sample=(int)(Mathf.Clamp(value,-1,1)*32767),sign=sample<0?0x80:0;
        sample=Math.Min(Math.Abs(sample),32635)+132;
        int exponent=7;for(int mask=0x4000;(sample&mask)==0&&exponent>0;mask>>=1)exponent--;
        return (byte)~(sign|(exponent<<4)|((sample>>(exponent+3))&15));
    }
    public static float Decode(byte value)
    {
        int bits=(~value)&255,sample=(((bits&15)<<3)+132)<<((bits>>4)&7);
        sample-=132;return ((bits&128)!=0?-sample:sample)/32768f;
    }
}
