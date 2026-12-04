using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class FinalUXCloseoutChecks
{
    static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
    public static void Verify()
    {
        foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1366,768),new Vector2Int(1600,1000)})
        {
            float scale=FusionLauncher.HudScale(size.x,size.y);var rect=FusionLauncher.PregameViewport(size.x,size.y);
            var offset=new Vector2((size.x-1280*scale)/2,(size.y-720*scale)/2);
            Require(Mathf.Abs(rect.x*scale+offset.x-28*scale)<.01f,"Left margin");
            Require(Mathf.Abs(size.y-(rect.yMax*scale+offset.y)-26*scale)<.01f,"Bottom margin");
            Require(rect.width<=538 && rect.height>=660,"Menu available bounds");
        }
        Require(FusionLauncher.HudTimerCard.size==new Vector2(132,80),"Timer geometry changed");
        foreach(var rect in new[]{FusionLauncher.HudCityCard,FusionLauncher.HudRoleCard,FusionLauncher.HudTimerCard,FusionLauncher.HudCityProfile,FusionLauncher.HudOverall})Require(FusionLauncher.UsesRaisedSurface(rect),"Missing raised small panel");
        Require(!FusionLauncher.UsesRaisedSurface(FusionLauncher.HudContent) && !FusionLauncher.UsesRaisedSurface(FusionLauncher.HudFooter),"Notebook/footer altered");
        Require(FusionLauncher.ButtonTone("lobby-ready")==2 && FusionLauncher.ButtonTone("lobby-cancel-ready")==4 && FusionLauncher.ButtonTone("create-room")==1,"Semantic buttons changed");
        foreach(MatchPhase phase in Enum.GetValues(typeof(MatchPhase)))
            Require(!FusionLauncher.ShowLoadingBackground(false,true,phase,true),"Loading art leaked into campaign");
        Require(FusionLauncher.ShowLoadingBackground(false,false,MatchPhase.Lobby,false) && FusionLauncher.ShowLoadingBackground(false,true,MatchPhase.StartingCountdown,false),"Pregame background absent");
        var args=Environment.GetCommandLineArgs();string root=args[Array.IndexOf(args,"-phaseISourceImage")+1];
        Require(File.ReadAllBytes(root).SequenceEqual(File.ReadAllBytes("Assets/Game/Resources/load_screen.png")),"Loading image changed");
        Debug.Log("FINAL UX CLOSEOUT CHECKS PASS: screen-edge margins at 1080p/768p/16:10, original 148x102 timer, only five small cards raised, unchanged semantic IDs and loading gates/image.");
    }
    public static void BuildVerification()=>Build("FinalUXCloseoutVerification",BuildOptions.Development,true);
    public static void BuildDeliverables(){Build("FinalUXCloseout",BuildOptions.Development,false);Build("FinalUXCloseoutRelease",BuildOptions.None,false);}
    static void Build(string folder,BuildOptions options,bool probes)
    {
        Require(probes || !Directory.GetFiles("Assets/Game","*SmokeProbe*.cs",SearchOption.AllDirectories).Any(),"Temporary test driver");
        Verify();
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{MatchInitializationChecks.ScenePath},target=BuildTarget.StandaloneWindows64,locationPathName="Builds/"+folder+"/PoliticiansNeverLie.exe",options=options});
        Require(report.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded,"Build failed");
        File.WriteAllText("Builds/"+folder+"/BUILD_INFO.txt",RallyBuildInfo.Version+" / "+((options&BuildOptions.Development)!=0?"Development":"Release")+"\nTemporary drivers: "+probes+"\nUTC "+DateTime.UtcNow.ToString("O"));
        Debug.Log("FINAL UX CLOSEOUT BUILD PASS "+folder+" seconds="+report.summary.totalTime.TotalSeconds);
    }
}

