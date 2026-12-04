using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class AssistantChecks
{
    public static void Verify()
    {
        LiveMcpChecks.Verify();
        foreach (MatchPhase phase in Enum.GetValues(typeof(MatchPhase)))
            if (MatchController.AssistantAllowed(phase) != (phase == MatchPhase.Lobby || phase == MatchPhase.CityPreparation || phase == MatchPhase.RoleTransition || phase == MatchPhase.RallyComplete || phase == MatchPhase.WaitingForBothPlayersReady)) throw new Exception("Assistant admission changed");
        foreach (var size in new[] { new Vector2Int(1920,1080),new Vector2Int(1366,768) })
        {
            float scale=FusionLauncher.HudScale(size.x,size.y);
            if(FusionLauncher.HudContent.xMax*scale>size.x||FusionLauncher.HudContent.yMax*scale>size.y)throw new Exception("Assistant layout out of bounds");
        }
        var rpc=File.ReadAllText("Assets/Game/Scripts/Networking/MatchController.Assistant.cs");
        var ui=File.ReadAllText("Assets/Game/Scripts/Networking/FusionLauncher.Assistant.cs");
        var bridge=File.ReadAllText("Assets/Game/Scripts/Networking/LiveMcpBridge.Assistant.cs");
        foreach(string forbidden in new[]{"cityVoteSnapshots","audienceState","OwnPartyCredits","OwnPhone","politicalProgress","RPC_Buy","SubmitEvaluation"})
            if((rpc+ui+bridge).Contains(forbidden))throw new Exception("Private/mutation dependency "+forbidden);
        if(!rpc.Contains("info.Source")||!rpc.Contains("[RpcTarget]")||!rpc.Contains("bytes.Length > 18000")||!ui.Contains("richText = false")||ui.Contains("#if"))throw new Exception("Assistant boundary missing");
        Debug.Log("M2 UNITY PASS: prior full regression chain, read-only transport, safe admission, normal Release UI, bounded responsive layout, no private ledger dependency.");
    }
    static string Output()
    {
        var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-m2Output");if(i<0)throw new Exception("Explicit new output required");return args[i+1];
    }
    public static void Probe(){Verify();Build(Output(),false,true);}
    public static void Deliverables(){Verify();string root=Output();Build(root+"/Development",true,false);Build(root+"/Release",false,false);}
    static void Build(string output,bool development,bool probe)
    {
        if(!probe&&Directory.GetFiles("Assets/Game","*SmokeProbe.cs",SearchOption.AllDirectories).Any())throw new Exception("Temporary driver present");
        if(File.Exists(output+"/PoliticiansNeverLie.exe"))throw new Exception("Preserve previous builds");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{MatchInitializationChecks.ScenePath},target=BuildTarget.StandaloneWindows64,
            locationPathName=output+"/PoliticiansNeverLie.exe",options=development?BuildOptions.Development:BuildOptions.None});
        if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("M2 build failed");
        File.WriteAllText(output+"/BUILD_INFO.txt","CSE377 M2 / "+(development?"Development":"Release")+"\nTemporary verification driver: "+probe+"\nPrivate local testing; previous gameplay version: "+RallyBuildInfo.Version+"\n");
        File.Copy("VISUAL_PHASE_4_AUDIO_CREDITS.txt",output+"/AUDIO_CREDITS.txt",true);
        Debug.Log("M2 BUILD PASS "+output);
    }
}
