using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

public static class VisualPhase4Build
{
    static void Require(bool ok,string reason){if(!ok)throw new Exception(reason);}
    public static void Verify()
    {
        var mixer=Resources.Load<AudioMixer>("Phase4Mixer");Require(mixer!=null,"Mixer missing");
        foreach(string name in new[]{"Master","Voice","Crowd","SFX","UI","Music"})Require(mixer.FindMatchingGroups(name).Length>0,"Mixer bus "+name);
        var files=Directory.GetFiles("Assets/Game/Audio/Curated/Resources/Phase4Audio","*.wav");Require(files.Length==17,"Curated clip count");
        foreach(var file in files){var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(file.Replace('\\','/'));Require(clip!=null&&clip.length>0&&clip.channels==1&&clip.frequency==24000,"Clip format "+file);}
        Require(Resources.Load<AudioClip>("Phase4Audio/shot").length<1.5f,"Multiple shot recording included");
        var data=Resources.Load<PoliticianMotionData>("PoliticianMotion");Require(data!=null&&data.Valid,"Motion missing");
        for(int v=0;v<2;v++)
        {
            int count=data.poses[v*48].vertexCount;
            for(int i=0;i<48;i++){var p=data.poses[v*48+i];Require(p!=null&&p.vertexCount==count&&p.bounds.size.y<2.6f,"Animation topology/bounds");}
            Require(!data.poses[v*48+16].vertices.SequenceEqual(data.poses[v*48+24].vertices),"Walk clip frozen");
        }
        Require(RallyAudienceState.Reaction(39)==1&&RallyAudienceState.Reaction(40)==0&&RallyAudienceState.Reaction(59)==0&&RallyAudienceState.Reaction(60)==2,"Reaction thresholds changed");
        Require(PresentationAudio.CountMilestone(749,1000)==2&&PresentationAudio.CountMilestone(1000,1000)==4,"Count cue maths");
        Require(!PresentationAudio.RallyAmbience(MatchPhase.ElectionCounting)&&PresentationAudio.Speaking(MatchPhase.BalconySpeech),"Ambience gating");
        Require(!PoliticianMotion.Walking(0,.016f,true)&&!PoliticianMotion.Walking(10,.016f,true)&&PoliticianMotion.Walking(.06f,.016f,true)&&!PoliticianMotion.Walking(.06f,.016f,false),"Footstep movement gating");
        Require(FusionLauncher.HudTimerCard.size==new Vector2(148,102),"HUD changed");
        Require(AIManager.CriticalTimeoutSeconds==120&&MatchController.RoleTransitionSeconds==30&&MatchController.SpeechesPerCity==6,"Gameplay constants changed");
        Debug.Log("PHASE4 FOCUSED CHECKS PASS: mixer, 17 clips, motion topology/walk, authoritative thresholds, milestones, ambience, footsteps, HUD/gameplay constants.");
    }
    public static void PrepareAndVerify(){VisualPhase4Assets.Prepare();Verify();}
    public static void Verification(){Verify();RenderMotion();Build("VisualPhase4Verification",true,true);}
    public static void RenderMotion()
    {
        var data=Resources.Load<PoliticianMotionData>("PoliticianMotion");
        for(int state=0;state<3;state++)
        {
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
            for(int v=0;v<2;v++)
            {
                var go=new GameObject("Motion preview "+v);go.transform.position=new Vector3(v==0?-.55f:.55f,0,0);
                go.AddComponent<MeshFilter>().sharedMesh=data.poses[v*48+state*16+5];
                go.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(PoliticianVisualChecks.Art+(v==0?"PoliticianA":"PoliticianB")+".mat");
            }
            PoliticianVisualChecks.Render("Logs/VisualPhase4/motion-"+state+".png",new Vector3(1.5f,1.2f,5),new Vector3(0,.9f,0),1280,900,1.04f);
        }
    }
    public static void Deliverables(){Verify();Build("VisualPhase4",true,false);Build("VisualPhase4Release",false,false);}
    static void Build(string folder,bool development,bool probes)
    {
        Require(probes||!Directory.GetFiles("Assets/Game","*SmokeProbe*.cs",SearchOption.AllDirectories).Any(),"Temporary probe present");
        string path="Builds/"+folder;
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{MatchInitializationChecks.ScenePath},target=BuildTarget.StandaloneWindows64,locationPathName=path+"/PoliticiansNeverLie.exe",options=development?BuildOptions.Development:BuildOptions.None});
        Require(report.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded,"Build failed");
        File.WriteAllText(path+"/BUILD_INFO.txt",RallyBuildInfo.Version+" / "+(development?"Development":"Release")+"\nLOCAL TEST BUILD. Audio provenance audit incomplete; not a public release.\nTemporary probes: "+probes);
        if(File.Exists("VISUAL_PHASE_4_AUDIO_CREDITS.txt"))File.Copy("VISUAL_PHASE_4_AUDIO_CREDITS.txt",path+"/AUDIO_CREDITS.txt",true);
        Debug.Log("PHASE4 BUILD PASS "+folder+" seconds="+report.summary.totalTime.TotalSeconds);
    }
}
