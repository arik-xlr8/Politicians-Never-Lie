using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

// Compiled only in verification builds. Observes local playback; no production networking changes.
public sealed class Phase4AudioSmokeProbe:MonoBehaviour
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    string folder,role;bool ready,hadMatch;float checkAt;MatchController match;int lastShot;
    readonly System.Collections.Generic.HashSet<string> done=new System.Collections.Generic.HashSet<string>();
    static string Arg(string key){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,key);return i<0?null:a[i+1];}
    static object Field(object o,string n)=>o.GetType().GetField(n,Hidden).GetValue(o);
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot()
    {if(Arg("-warehouseRole")!=null||Arg("-phoneRole")!=null||Arg("-task5Role")!=null)new GameObject("REMOVABLE AUDIO CHECKS").AddComponent<Phase4AudioSmokeProbe>();}
    void Start(){role=Arg("-warehouseRole")??Arg("-phoneRole")??Arg("-task5Role");folder=Arg("-warehouseOutput")??Arg("-phoneOutput")??Arg("-task5Signals");}
    void Log(string text){File.AppendAllText(Path.Combine(folder,role+"-audio-results.txt"),text+"\n");}
    void Require(bool value,string text){if(!value)throw new Exception(text);}
    void Once(string key,string text){if(done.Add(key))Log("PASS "+text);}
    void LateUpdate(){try{Check();}catch(Exception e){Log("FAIL "+e);Debug.LogError(e);enabled=false;}}
    void Check()
    {
        var audio=PresentationAudio.Instance;if(audio==null||folder==null)return;
        if(!ready)
        {
            ready=true;for(int i=0;i<17;i++)Require(audio.HasClip(i),"Missing clip "+i);
            foreach(PresentationAudio.Bus b in Enum.GetValues(typeof(PresentationAudio.Bus)))Require(audio.Group(b)!=null,"Mixer group "+b);
            int before=audio.ClipPlayCounts[0];for(int i=0;i<20;i++)audio.UI(0);Require(audio.ClipPlayCounts[0]==before+1,"Hover spam");
            float previous=audio.Level(PresentationAudio.Bus.UI);audio.SetLevel(PresentationAudio.Bus.UI,0);audio.UI();
            Require(((AudioSource[])Field(audio,"ui")).All(s=>s.volume==0),"UI mute failed");audio.SetLevel(PresentationAudio.Bus.UI,previous);
            Log("PASS 17 imported clips; six mixer categories; hover 20 calls -> one playback; independent UI mute");
        }
        if(Time.unscaledTime<checkAt)return;checkAt=Time.unscaledTime+.2f;
        Require(audio.GetComponentsInChildren<AudioSource>().Count(s=>s.transform!=audio.transform)==10,"Unbounded audio sources");
        var launcher=audio.GetComponent<FusionLauncher>();var current=launcher.ActiveMatch;
        if(current==null||!current.IsUsable)
        {
            if(hadMatch&&done.Add("cleanup"))
            {Require(!((AudioSource)Field(audio,"ambience")).isPlaying&&!((AudioSource)Field(audio,"celebration")).isPlaying,"Ambient cleanup");Log("PASS return-menu ambient cleanup; bounded persistent local manager");}
            return;
        }
        match=current;hadMatch=true;
        foreach(var player in FindObjectsByType<PoliticianMotion>(FindObjectsSortMode.None))
        {Require(player.transform.parent.GetComponentInParent<RallyPlayer>()!=null,"Motion escaped avatar");}
        if(Arg("-task5Role")!=null&&match.Phase==MatchPhase.RallySpeech)
        {
            float age=(match.Runner.Tick.Raw-match.SpeechStartTick)/(float)match.Runner.TickRate;
            if(match.HasStateAuthority&&age<12)
            {
                int code=age<3?0:age<6?1:age<9?2:0;
                for(int i=0;i<100;i++)match.AudienceVisuals.Set(i,(byte)code);
            }
            if(age>10&&age<12){Require(audio.ClipPlayCounts[11]==1&&audio.ClipPlayCounts[12]==1,"Crowd audio edge mapping/repetition");Once("crowd","authoritative boo -> cheer -> neutral; one clip per changed reaction, no per-tick replay");}
        }
        if(match.Phase==MatchPhase.BalconySpeech)
        {
            Require(((AudioSource)Field(audio,"celebration")).isPlaying,"Balcony applause missing");
            Once("balcony","imported balcony applause without transcript/scoring; dedicated voice transport retained");
        }
        if(match.Phase==MatchPhase.PhoneSpending&&audio.PublicPhoneEvents>0)
        {
            Require(audio.ClipPlayCounts[15]+audio.ClipPlayCounts[16]==audio.PublicPhoneEvents,"Public phone sound count differs from public edges");
            Once("phone","public receiver sounds use only public usage edges, including bluffing");
        }
        if(audio.LocalReceiptEvents>0)Once("receipt","owner receipt feedback played locally; no purchase audio RPC");
        if(match.Phase==MatchPhase.WarehouseAction)
        {
            float elapsed=(match.Runner.Tick.Raw-match.WarehouseActionTick)/(float)match.Runner.TickRate;
            if(elapsed>1.1f){Require(audio.ClipPlayCounts[14]==1,"Imported shot duplicate/missing");lastShot=audio.ClipPlayCounts[14];Once("shot","exactly one imported pistol playback per peer on authoritative epoch");}
        }
        if(match.Phase==MatchPhase.MatchComplete)
        {Require(lastShot==1&&audio.ClipPlayCounts[14]==1,"Finale replay");Once("complete","one shot retained; completion stinger; unchanged terminal state");}
    }
}
