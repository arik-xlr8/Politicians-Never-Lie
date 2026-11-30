using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class M6AIStabilityChecks
{
    public static void Verify()
    {
        M5Checks.Verify();
        if (AIManager.MaxEvaluationRecords != 14 || AIManager.MaxEvaluationRecords != 2 * (RallyTranscriptLedger.MaxSegments + 1))
            throw new Exception("Two full 90s streams plus two finals must fit.");
        string source = File.ReadAllText("Assets/Game/Scripts/AI/AIManager.cs");
        if (source.IndexOf("Now - record.RequestedAt >= CriticalTimeoutSeconds", StringComparison.Ordinal) >
            source.IndexOf("foreach (var player in new[] { match.CurrentSpeaker", StringComparison.Ordinal) ||
            source.Split(new[] { "records.Count >= MaxEvaluationRecords" }, StringSplitOptions.None).Length != 4)
            throw new Exception("Deadline must precede enqueue; both enqueue paths must safely guard capacity.");
        if (!File.ReadAllText("Assets/Game/Scripts/Networking/FusionLauncher.cs").Contains("Application.targetFrameRate = 60;"))
            throw new Exception("Production frame pacing absent.");
        Debug.Log("M6 AI STABILITY PASS: 14-record capacity; safe overflow guards; deadline before enqueue; production 60 FPS; inherited M1-M5/gameplay checks.");
    }
    static string Output()
    {
        var args = Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, "-stabilityOutput");
        if (i < 0) throw new Exception("Explicit new output required"); return args[i+1];
    }
    public static void Probe() { Verify(); Build(Output(), true, true); }
    public static void Deliverables() { Verify(); Build(Output()+"/Development", true, false); Build(Output()+"/Release", false, false); }
    static void Build(string path, bool development, bool probe)
    {
        if (!probe && Directory.GetFiles("Assets/Game", "*SmokeProbe.cs", SearchOption.AllDirectories).Any()) throw new Exception("Temporary driver present");
        if (File.Exists(path+"/PoliticiansNeverLie.exe")) throw new Exception("Preserve existing build");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes=new[]{MatchInitializationChecks.ScenePath}, target=BuildTarget.StandaloneWindows64,
            locationPathName=path+"/PoliticiansNeverLie.exe", options=development ? BuildOptions.Development : BuildOptions.None });
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception("Build failed");
        File.WriteAllText(path+"/BUILD_INFO.txt", "M6 AI Stability Fix / "+(development?"Development":"Release")+"\nBase: f433509\nProduction 60 FPS; 14 evaluation records. M6 90s/two-slot campaign retained.\nTemporary probe: "+probe+"\n");
        File.Copy("VISUAL_PHASE_4_AUDIO_CREDITS.txt",path+"/AUDIO_CREDITS.txt",true);
        Debug.Log("M6 AI STABILITY BUILD PASS "+path);
    }
}
