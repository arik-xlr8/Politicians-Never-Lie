using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class M6Build
{
    public static void Deliverables()
    {
        M5Checks.Verify();
        if(Directory.GetFiles("Assets/Game","*SmokeProbe.cs",SearchOption.AllDirectories).Any())throw new Exception("Temporary driver present");
        string output="D:/PNL_Distribution/M6";
        foreach(bool development in new[]{true,false})
        {
            string path=output+(development?"/Development":"/staging/GameRelease");
            if(File.Exists(path+"/PoliticiansNeverLie.exe"))throw new Exception("Preserve existing build");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{MatchInitializationChecks.ScenePath},target=BuildTarget.StandaloneWindows64,
                locationPathName=path+"/PoliticiansNeverLie.exe",options=development?BuildOptions.Development:BuildOptions.None});
            if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("M6 build failed");
            File.WriteAllText(path+"/BUILD_INFO.txt","M6.1 / "+(development?"Development":"Release")+"\nM5 gameplay unchanged; authenticated portable MCP startup. No temporary driver.\n");
            File.Copy("VISUAL_PHASE_4_AUDIO_CREDITS.txt",path+"/AUDIO_CREDITS.txt",true);
            Debug.Log("M6 BUILD PASS "+path);
        }
    }
}
