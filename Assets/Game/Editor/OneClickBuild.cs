using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class OneClickBuild
{
    public static void Verify()
    {
        WarehouseFallBuild.Verify();
        if(AIManager.CriticalTimeoutSeconds!=120||MatchController.RoleTransitionSeconds!=30)throw new Exception("Timing changed");
        foreach(var code in new[]{"ready-host","ready-client","already-running","client-package","port-STT","dependency-error","startup-timeout","warming"})
            if(LocalDeployment.Friendly(code).Contains(code))throw new Exception("Technical service state leaked");
        Debug.Log("ONE CLICK CHECK PASS: friendly status mapping; unchanged Task1-9B/visual/audio/privacy regression chain.");
    }
    public static void Release(){Verify();Build(false);}
    public static void Probe(){Build(true);}
    static void Build(bool probe)
    {
        if(!probe&&Directory.GetFiles("Assets/Game","*SmokeProbe.cs",SearchOption.AllDirectories).Any())throw new Exception("Test driver present");
        var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-oneClickOutput");if(i<0)throw new Exception("Explicit output required");
        string target=args[i+1];if(File.Exists(target+"/PoliticiansNeverLie.exe"))throw new Exception("Do not overwrite prior build");
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{MatchInitializationChecks.ScenePath},target=BuildTarget.StandaloneWindows64,locationPathName=target+"/PoliticiansNeverLie.exe",options=BuildOptions.None});
        if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Build failed");
        File.WriteAllText(target+"/BUILD_INFO.txt",RallyBuildInfo.Version+" / Release\nTemporary probe: "+probe+"\nPRIVATE LOCAL TEST ONLY\n");
        File.Copy("VISUAL_PHASE_4_AUDIO_CREDITS.txt",target+"/AUDIO_CREDITS.txt",true);
        Debug.Log("ONE CLICK BUILD PASS "+target);
    }
}
