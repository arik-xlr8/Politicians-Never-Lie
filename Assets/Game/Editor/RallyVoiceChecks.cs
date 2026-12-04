using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

public static class RallyVoiceChecks
{
    static void Require(bool ok,string why){if(!ok)throw new Exception(why);}
    public static void Verify()
    {
        Require(RallyVoice.ValidPacket(100,100,2,1,10,60,1600),"Valid PCM");
        Require(!RallyVoice.ValidPacket(100,99,2,1,10,60,1600)&&!RallyVoice.ValidPacket(100,100,1,1,10,60,1600)&&
            !RallyVoice.ValidPacket(100,100,2,1,61,60,1600)&&!RallyVoice.ValidPacket(100,100,2,1,0,60,1599)&&
            !RallyVoice.ValidPacket(100,100,1200,1,0,60,1600),"Stale/duplicate/age/size/sequence bounds");
        float previous=.3f, low=9000, high=100;
        for(int i=0;i<=600;i++){
            float d=i*.1f,g=RallyVoice.DistanceGain(d),l=RallyVoice.Cutoff(d),h=RallyVoice.HighCutoff(d);
            Require(g<=previous+.00001f&&g>=.004f&&g<=.30001f,"Counter attenuation monotonic/bounded");
            Require(l<=low+.01f&&h>=high-.01f&&l>=1800&&h<=500&&h<l,"Monotonic mild band-pass");previous=g;low=l;high=h;
        }
        Require(Math.Abs(RallyVoice.DistanceGain(1.5f)-.3f)<.00001f&&RallyVoice.DistanceGain(8)<.06f&&RallyVoice.DistanceGain(20)<.012f,"Close/mid/far dominance");
        Require(RallyVoice.Cutoff(30)==1800&&RallyVoice.HighCutoff(30)==500,"Far band-pass limits");
        Require(RallyVoice.MixBlend(0)==0&&RallyVoice.MixBlend(-1)==0&&Math.Abs(RallyVoice.MixBlend(.12f)-.63212f)<.0001f,"120ms exponential smoothing");
        float g60=.3f,g120=.3f;
        for(int i=0;i<60;i++)g60=Mathf.Lerp(g60,.01f,RallyVoice.MixBlend(1f/60));
        for(int i=0;i<120;i++)g120=Mathf.Lerp(g120,.01f,RallyVoice.MixBlend(1f/120));
        Require(Math.Abs(g60-g120)<.000001f&&g60<.0101f,"Frame-rate independent settling");
        for(int i=-32767;i<=32767;i++){float x=i/32767f;Require(Math.Abs(RallyVoiceCodec.Decode(RallyVoiceCodec.Encode(x))-x)<.021f,"Mu-law error bound");}
        Require(RallyVoiceCodec.Decode(RallyVoiceCodec.Encode(0))==0&&RallyVoiceCodec.Decode(RallyVoiceCodec.Encode(float.NaN))==0,"Silence/non-finite codec");
        var buffer=new RallyVoiceBuffer();byte[] pcm=new byte[1600];for(int i=0;i<1600;i++)pcm[i]=RallyVoiceCodec.Encode(.25f);
        var samples=new float[1600];buffer.Enqueue(pcm);buffer.Read(samples);Require(samples.All(x=>x==0),"Jitter prebuffer");
        buffer.Enqueue(pcm);buffer.Read(samples);Require(samples.All(x=>Math.Abs(x-.25f)<.01f),"PCM decode");
        buffer.Clear();buffer.Read(samples);Require(samples.All(x=>x==0),"No stale audio after cleanup");
        for(int i=0;i<100;i++)buffer.Enqueue(pcm);buffer.Read(samples);Require(samples.All(x=>!float.IsNaN(x)),"Bounded overflow");
        string voice=File.ReadAllText("Assets/Game/Scripts/Networking/RallyVoice.cs");
        Require(!voice.Contains("Microphone.Start(")&&!voice.Contains("Microphone.End(")&&!voice.Contains("[Rpc("),"Second mic or gameplay RPC");
        string mixer=AssetDatabase.GetAssetPath(Resources.Load<AudioMixer>("Phase4Mixer"));
        string yaml=File.ReadAllText(mixer);Require(!yaml.Contains("m_Mute: 1")&&!yaml.Contains("m_Solo: 1"),"Mixer muted/solo");
        Require(!yaml.Contains(": -80")||yaml.Contains("m_SuspendThreshold: -80"),"Mixer attenuation");
        Debug.Log("RALLY VOICE CHECKS PASS: framing/auth-boundary helpers, jitter decode/cleanup/overflow, 601 attenuation samples, no second mic/gameplay RPC, mixer unmuted.");
    }
    public static void Probe(){Verify();Build("Probe",false,true);}
    public static void Deliverables(){OneClickBuild.Verify();Verify();Build("Development",true,false);Build("Release",false,false);}
    static void Build(string name,bool dev,bool probes)
    {
        if(!probes&&Directory.GetFiles("Assets/Game","*SmokeProbe*.cs",SearchOption.AllDirectories).Any())throw new Exception("Temporary driver present");
        var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-voiceOutput");if(i<0)throw new Exception("Output required");
        string path=Path.Combine(args[i+1],name);if(File.Exists(Path.Combine(path,"PoliticiansNeverLie.exe")))throw new Exception("Preserve previous build");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{MatchInitializationChecks.ScenePath},target=BuildTarget.StandaloneWindows64,
            locationPathName=Path.Combine(path,"PoliticiansNeverLie.exe"),options=dev?BuildOptions.Development:BuildOptions.None});
        if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Voice build failed");
        File.WriteAllText(Path.Combine(path,"BUILD_INFO.txt"),RallyBuildInfo.Version+" / "+name+"\nTemporary probes: "+probes+"\nPrivate local test; audio provenance notices apply.\n");
        File.Copy("VISUAL_PHASE_4_AUDIO_CREDITS.txt",Path.Combine(path,"AUDIO_CREDITS.txt"));
        Debug.Log("VOICE BUILD PASS "+path+" seconds="+report.summary.totalTime.TotalSeconds);
    }
}
