using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
public static class Phase5DBuild
{
    static string Output(){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,"-phase5dOutput");if(i<0)throw new Exception("Explicit output required");return a[i+1];}
    public static void Verify(){Phase5CChecks.Verify();foreach(var code in new[]{"idle","openai_key_missing","microphone-permission","microphone-missing"})if(LocalDeployment.Friendly(code).Contains(code))throw new Exception("Internal state leaked");Debug.Log("PHASE5D CHECK PASS: inherited deterministic chain; friendly platform statuses; gameplay preserved.");}
    public static void Windows(){Verify();Build(BuildTarget.StandaloneWindows64,false);}
    public static void Mac(){Verify();Build(BuildTarget.StandaloneOSX,false);}
    public static void Probe(){Verify();Build(BuildTarget.StandaloneWindows64,true);}
    static void Build(BuildTarget target,bool probe)
    {
        if(!probe&&Directory.GetFiles("Assets/Game","*SmokeProbe*.cs",SearchOption.AllDirectories).Any())throw new Exception("Temporary driver present");
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,target))throw new Exception("Build support missing");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
        PlayerSettings.bundleVersion="5.0.1";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,"com.politiciansneverlie.game");
        if(target==BuildTarget.StandaloneOSX){PlayerSettings.SetArchitecture(NamedBuildTarget.Standalone,1);PlayerSettings.iOS.microphoneUsageDescription="Konuşmanızı diğer oyuncuya iletmek ve bu bilgisayarda Türkçe yazıya çevirmek için mikrofon kullanılır.";}
        string path=Output()+(target==BuildTarget.StandaloneOSX?"/PoliticiansNeverLie.app":"/PoliticiansNeverLie.exe");
        if(File.Exists(path)||Directory.Exists(path))throw new Exception("Previous build protected");
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{MatchInitializationChecks.ScenePath},target=target,locationPathName=path,options=probe?BuildOptions.Development:BuildOptions.None});
        if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Build failed");
        Debug.Log("PHASE5D BUILD PASS "+target+" probe="+probe+" path="+path);
    }
}
