using UnityEngine;
using UnityEngine.Audio;

// Local playback only. No network messages, microphone capture or gameplay writes.
public sealed partial class PresentationAudio : MonoBehaviour
{
    public enum Bus { Master, Voice, Crowd, SFX, UI, Music }
    public static PresentationAudio Instance { get; private set; }
    static readonly string[] Names={"Master","Voice","Crowd","SFX","UI","Music"};
    static readonly float[] Defaults={.85f,1,.3f,.45f,.35f,.2f};
    readonly float[] levels=new float[6];
    readonly AudioSource[] effects=new AudioSource[4], ui=new AudioSource[2];
    readonly AudioClip[] clips=new AudioClip[17];
    static readonly string[] ClipNames={"hover","click","open","close","confirm","error","tick","result","victory","step0","step1","cheer","boo","ambience","shot","pickup","replace"};
    AudioSource ambience, celebration, reaction, music;
    AudioMixer mixer; readonly AudioMixerGroup[] groups=new AudioMixerGroup[6];
    readonly System.Collections.Generic.Dictionary<AudioSource,Bus> sourceBuses=new System.Collections.Generic.Dictionary<AudioSource,Bus>();
    readonly System.Collections.Generic.Dictionary<AudioSource,float> strengths=new System.Collections.Generic.Dictionary<AudioSource,float>();
    float ambientGain, celebrationGain, duck=1, hoverAt; int effectIndex, uiIndex;
    public int PlayedEvents { get; private set; }
    public int[] ClipPlayCounts { get; }=new int[17];
    public float VoiceGain => levels[0]*levels[1];
    public float Level(Bus bus)=>levels[(int)bus];
    public void SetLevel(Bus bus,float value) { levels[(int)bus]=Mathf.Clamp01(value);PlayerPrefs.SetFloat("PNL.Audio."+bus,levels[(int)bus]);RefreshMix(); }
    public void ResetLevels(){for(int i=0;i<Defaults.Length;i++)SetLevel((Bus)i,Defaults[i]);}
    public AudioMixerGroup Group(Bus bus)=>groups[(int)bus];
    public bool HasClip(int id)=>id>=0&&id<clips.Length&&clips[id]!=null;
    AudioSource Source(string label,Bus bus,bool spatial=false)
    {
        var go=new GameObject(label);go.transform.SetParent(transform,false);
        var s=go.AddComponent<AudioSource>();s.playOnAwake=false;s.spatialBlend=spatial?1:0;s.dopplerLevel=0;
        s.minDistance=2;s.maxDistance=20;s.rolloffMode=AudioRolloffMode.Linear;s.priority=bus==Bus.UI?100:160;
        s.outputAudioMixerGroup=Group(bus);sourceBuses[s]=bus;strengths[s]=0;return s;
    }
    void Awake()
    {
        Instance=this;launcher=GetComponent<FusionLauncher>();
        mixer=Resources.Load<AudioMixer>("Phase4Mixer");
        for(int i=0;i<6;i++) { levels[i]=Mathf.Clamp01(PlayerPrefs.GetFloat("PNL.Audio."+(Bus)i,Defaults[i]));
            if(mixer!=null){var g=mixer.FindMatchingGroups(Names[i]);if(g.Length>0)groups[i]=g[0];} }
        for(int i=0;i<clips.Length;i++)clips[i]=Resources.Load<AudioClip>("Phase4Audio/"+ClipNames[i]);
        for(int i=0;i<effects.Length;i++)effects[i]=Source("SFX pool "+i,Bus.SFX,true);
        for(int i=0;i<ui.Length;i++)ui[i]=Source("Local UI "+i,Bus.UI);
        ambience=Source("Rally murmur",Bus.Crowd);celebration=Source("Balcony applause",Bus.Crowd);
        reaction=Source("Public crowd reaction",Bus.Crowd);music=Source("Short stinger",Bus.Music);
        ambience.clip=clips[13];ambience.loop=true;celebration.clip=clips[11];celebration.loop=true;
    }
    float Gain(Bus bus)=>levels[0]*levels[(int)bus];
    void Play(AudioSource s,int id,float strength,bool spatial,Vector3 at)
    {
        if(s==null||!HasClip(id))return;
        var bus=sourceBuses[s];strengths[s]=strength;
        s.Stop();s.spatialBlend=spatial?1:0;s.transform.position=at;s.volume=strength*Gain(bus);s.clip=clips[id];s.Play();
        PlayedEvents++;ClipPlayCounts[id]++;
    }
    void RefreshMix()
    { foreach(var item in sourceBuses)if(item.Key!=ambience&&item.Key!=celebration)item.Key.volume=strengths[item.Key]*Gain(item.Value); }
    public void UI(int id=1)
    {
        if(id==0){if(Time.unscaledTime<hoverAt)return;hoverAt=Time.unscaledTime+.12f;}
        Play(ui[uiIndex++%ui.Length],id,id==0?.35f:.65f,false,Vector3.zero);
    }
    public void Effect(int id,Vector3 at,float strength=1)=>Play(effects[effectIndex++%effects.Length],id,strength*duck,true,at);
    void Stinger(int id)=>Play(music,id,duck,false,Vector3.zero);
    void Loop(AudioSource source,float target,ref float gain)
    {
        gain=Mathf.MoveTowards(gain,target,Time.unscaledDeltaTime*.45f);source.volume=gain*Gain(Bus.Crowd);
        if(gain>.001f&&!source.isPlaying&&source.clip!=null)source.Play();
        if(gain<=.001f&&source.isPlaying)source.Stop();
    }
    public void BindVoice(AudioSource source, float distanceGain=1) { source.outputAudioMixerGroup=Group(Bus.Voice);source.volume=VoiceGain*Mathf.Clamp01(distanceGain);source.priority=0; }
    public void ResetSession()
    {
        SetSecretaryRingtone(false);
        foreach(var s in effects)s.Stop();reaction.Stop();music.Stop();ambience.Stop();celebration.Stop();
        ambientGain=celebrationGain=0;match=null;phase=null;milestone=0;reactionCode=0;receipt=-1;
        phone[0]=phone[1]=false;observed=false;
    }
    void OnDestroy(){if(Instance==this)Instance=null;PlayerPrefs.Save();}
}
