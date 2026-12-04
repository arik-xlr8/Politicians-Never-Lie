using System;
using System.Collections.Generic;
using System.Linq;
using Fusion;
using Fusion.Sockets;
using UnityEngine;

// Dedicated in-memory balcony audio stream, never gameplay RPCs, STT or persisted audio.
// Two peers: winner-only on the balcony; duplex in the warehouse. Bounded two-packet
// acknowledgement window prevents an unbounded reliable-stream backlog on a slow connection.
public sealed class BalconyVoice : MonoBehaviour
{
    public const int Rate=16000, FrameSamples=1600, Magic=0x39415643;
    const int Capacity=Rate/2;
    FusionLauncher launcher; MatchController match; AudioClip input, output; AudioSource speaker;
    string device; int epoch=-1, offset, sequence, lastReceived=-1; bool attempted;
    bool remoteMuted;
    bool LocalMuted => GetComponent<RallyMicrophone>()?.IsMuted == true;
    float openedAt; readonly float[] frame=new float[FrameSamples];
    readonly float[] ring=new float[Capacity]; readonly object gate=new object(); int read,write,count;
    readonly HashSet<int> outstanding=new HashSet<int>();
    public string Status { get; private set; }="Balcony microphone inactive";
    public int ReceivedFrames { get; private set; }
    void Awake() { launcher=GetComponent<FusionLauncher>(); }
    void Update()
    {
        if(speaker!=null)PresentationAudio.Instance?.BindVoice(speaker);
        match=launcher.ActiveMatch;
        if(match==null || !match.IsUsable || !match.FinaleVoiceOpen) { StopVoice(); return; }
        if(epoch!=match.FinaleVoiceEpoch) { StopVoice();epoch=match.FinaleVoiceEpoch;ReceivedFrames=0;if(LocalMuted)SendMute(true); }
        bool winner=match.CanSendFinaleVoice(match.Runner.LocalPlayer);
        if(match.InWarehouse)EnsurePlayback();
        if(!winner) { Status="Listening to the winner / your microphone is inactive";EnsurePlayback();return; }
        if(!attempted)
        {
            attempted=true;
            try
            {
                GetComponent<RallyMicrophone>()?.StopCaptureAndDiscard();
                if(Environment.GetCommandLineArgs().Contains("-rallyNoMicrophone"))throw new InvalidOperationException("Microphone disabled by launch option");
                if(!Application.HasUserAuthorization(UserAuthorization.Microphone)||Microphone.devices.Length==0)throw new InvalidOperationException("Microphone permission/device unavailable");
                device=GetComponent<RallyMicrophone>()?.SelectedDevice;
                Status="Opening balcony microphone / wait for MIC LIVE";openedAt=Time.realtimeSinceStartup;
                input=Microphone.Start(device,false,61,Rate);
                if(input==null||input.channels!=1||input.frequency!=Rate)throw new InvalidOperationException("Microphone format unavailable");
            }
            catch(Exception e) { Fail(e.Message); }
        }
        if(input==null)return;
        try
        {
            int position=Microphone.GetPosition(device);
            if(position>0)Status=outstanding.Count<2?"MIC LIVE / finale voice (no STT or AI)":"MIC LIVE / audio connection delayed";
            if(position==0&&Time.realtimeSinceStartup-openedAt>2)throw new InvalidOperationException("Microphone produced no samples");
            if(position>0&&!Microphone.IsRecording(device))throw new InvalidOperationException("Microphone stopped");
            // Retain sample zero at startup. If network stalls, drop old audio instead of replaying it late.
            if(LocalMuted){offset=position;Array.Clear(frame,0,frame.Length);Status="Microphone muted";return;}
            if(position-offset>FrameSamples*3)offset=position-FrameSamples;
            if(position-offset>=FrameSamples && outstanding.Count<2)
            {
                if(!input.GetData(frame,offset))throw new InvalidOperationException("Microphone read failed");
                offset+=FrameSamples;SendFrame(frame);
            }
        }
        catch(Exception e) { Fail(e.Message); }
    }
    void Fail(string reason) { ReleaseInput();Status="Microphone error: "+reason+". The finale timer continues."; }
    bool SendFrame(float[] samples)
    {
        if(LocalMuted||match==null||!match.FinaleVoiceOpen||!match.CanSendFinaleVoice(match.Runner.LocalPlayer)||outstanding.Count>=2||samples.Length!=FrameSamples)return false;
        byte[] bytes=new byte[FrameSamples*2];
        for(int i=0;i<samples.Length;i++) { short n=(short)(Mathf.Clamp(samples[i],-1,1)*32767);bytes[i*2]=(byte)n;bytes[i*2+1]=(byte)(n>>8); }
        int id=sequence++;outstanding.Add(id);
        Send(match.Runner,ReliableKey.FromInts(Magic,match.FinaleVoiceEpoch,id,match.Runner.Tick.Raw),bytes);
        return true;
    }
    public void LocalMuteChanged(bool muted)
    {
        if(input!=null) { try { offset=Math.Max(offset,Microphone.GetPosition(device)); } catch { } }
        Array.Clear(frame,0,frame.Length);outstanding.Clear();
        if(match!=null && match.IsUsable && match.FinaleVoiceOpen)SendMute(muted);
    }
    void SendMute(bool muted)
    {
        if(!match.CanSendFinaleVoice(match.Runner.LocalPlayer)||sequence>=600)return;
        Send(match.Runner,ReliableKey.FromInts(Magic,match.FinaleVoiceEpoch,sequence++,match.Runner.Tick.Raw),new byte[]{(byte)(muted?1:0)});
    }
    void Send(NetworkRunner runner,ReliableKey key,ReadOnlySpan<byte> bytes)
    {
        if(runner.IsServer)runner.SendReliableDataToPlayer(match.PlayerOne==runner.LocalPlayer?match.PlayerTwo:match.PlayerOne,key,bytes);
        else runner.SendReliableDataToServer(key,bytes);
    }
    public static bool ValidPacket(int expectedEpoch,int packetEpoch,int seq,int last,int ageTicks,int tickRate,int size) =>
        packetEpoch==expectedEpoch&&seq>=0&&seq<600&&seq>last&&ageTicks>=-tickRate&&ageTicks<=2*tickRate&&size==FrameSamples*2;
    public void Receive(NetworkRunner runner,PlayerRef source,ReliableKey key,ReadOnlySpan<byte> data)
    {
        var current=launcher.ActiveMatch;
        if(current==null||!current.IsUsable||current.Runner!=runner||!current.FinaleVoiceOpen)return;
        match=current;key.GetInts(out int magic,out int start,out int seq,out int sent);
        if(start!=match.FinaleVoiceEpoch)return;
        var other=runner.LocalPlayer==match.PlayerOne?match.PlayerTwo:match.PlayerOne;
        // On the client Fusion reports the local recipient for Host-to-client data.
        // The transport connection is the Host; only the server uses callback PlayerRef as sender.
        if(!runner.IsServer)source=other;
        if(source!=other)return;
        if(magic==-Magic)
        { if(match.CanSendFinaleVoice(runner.LocalPlayer)&&data.Length==1)outstanding.Remove(seq);return; }
        if(magic!=Magic||!match.CanSendFinaleVoice(source))return;
        if(data.Length==1 && data[0]<=1)
        {
            if(seq<0||seq>=600||seq<=lastReceived)return;
            if(epoch!=start){StopVoice();epoch=start;ReceivedFrames=0;}
            lastReceived=seq;remoteMuted=data[0]==1;
            lock(gate){Array.Clear(ring,0,ring.Length);read=write=count=0;}return;
        }
        if(seq<0||seq>=600||data.Length!=FrameSamples*2)return;
        // Acknowledge even discarded late/duplicate audio so the bounded sender can recover.
        Send(runner,ReliableKey.FromInts(-Magic,start,seq,0),new byte[]{1});
        if(!ValidPacket(match.FinaleVoiceEpoch,start,seq,lastReceived,runner.Tick.Raw-sent,runner.TickRate,data.Length))return;
        if(epoch!=start) { StopVoice();epoch=start;ReceivedFrames=0; }
        if(remoteMuted)return;
        lastReceived=seq;EnsurePlayback();
        lock(gate)
        {
            if(count+FrameSamples>Capacity) { read=write=count=0; }
            for(int i=0;i<FrameSamples;i++) { ring[write]=(short)(data[i*2]|data[i*2+1]<<8)/32768f;write=(write+1)%Capacity;count++; }
        }
        ReceivedFrames++;
    }
    void EnsurePlayback()
    {
        if(output!=null)return;
        output=AudioClip.Create("Live balcony voice",Rate,1,Rate,true,FillAudio);
        speaker=gameObject.AddComponent<AudioSource>();speaker.clip=output;speaker.loop=true;speaker.spatialBlend=0;speaker.volume=1;PresentationAudio.Instance?.BindVoice(speaker);speaker.Play();
    }
    void FillAudio(float[] data)
    {
        lock(gate)for(int i=0;i<data.Length;i++)
        { if(count>0) { data[i]=ring[read];ring[read]=0;read=(read+1)%Capacity;count--; }else data[i]=0; }
    }
    void ReleaseInput() { if(input==null)return;Microphone.End(device);Destroy(input);input=null;Array.Clear(frame,0,frame.Length); }
    public void StopVoice()
    {
        if(epoch==-1 && input==null && output==null && !attempted)return;
        ReleaseInput();if(speaker!=null){speaker.Stop();Destroy(speaker);speaker=null;}if(output!=null){Destroy(output);output=null;}
        lock(gate){Array.Clear(ring,0,ring.Length);read=write=count=0;}
        outstanding.Clear();remoteMuted=false;epoch=-1;offset=sequence=0;lastReceived=-1;attempted=false;Status="Balcony microphone inactive";
    }
    void OnDisable()=>StopVoice();
    void OnDestroy()=>StopVoice();
}
