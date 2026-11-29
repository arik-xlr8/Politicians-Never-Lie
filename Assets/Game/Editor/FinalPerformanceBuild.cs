using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
public static class FinalPerformanceBuild
{
    public static void Profile(){var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-perfBuildName");Build(i<0?"FinalPerformanceBaseline":args[i+1],false,true);}
    public static void Diagnostic()=>Build("FinalPerformanceDiagnosticFinal",true,true);
    public static void Profiles(){Build("FinalPerformanceConfirm",false,true);Build("FinalPerformanceDiagnostic",true,true);}
    public static void Deliverables(){WarehouseFallBuild.Verify();Build("FinalPerformanceDevelopment",true,false);Build("FinalPerformanceRelease",false,false);}
    static void Build(string name,bool development,bool profile){
        if(!profile&&Directory.GetFiles("Assets/Game","*SmokeProbe*.cs",SearchOption.AllDirectories).Any())throw new Exception("Temporary drivers present");
        bool timing=PlayerSettings.enableFrameTimingStats;
        try{
            if(profile)PlayerSettings.enableFrameTimingStats=true;
            string path="Builds/"+name;
            var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{MatchInitializationChecks.ScenePath},target=BuildTarget.StandaloneWindows64,locationPathName=path+"/PoliticiansNeverLie.exe",options=development?BuildOptions.Development:BuildOptions.None});
            if(r.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Build failed");
            File.WriteAllText(path+"/BUILD_INFO.txt",RallyBuildInfo.Version+"\nConfiguration: "+(development?"Development":"Release")+"\nTemporary profiling driver: "+profile+"\nLOCAL TEST ONLY; audio provenance audit incomplete.");
            File.Copy("VISUAL_PHASE_4_AUDIO_CREDITS.txt",path+"/AUDIO_CREDITS.txt",true);
            Debug.Log("FINAL PERFORMANCE BUILD PASS "+name+" seconds="+r.summary.totalTime.TotalSeconds);
        }finally{PlayerSettings.enableFrameTimingStats=timing;}
    }
}
