using System;
using System.Linq;
using System.Reflection;
using Fusion;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallyRunoffChecks
{
    static void Require(bool ok, string reason) { if (!ok) throw new Exception(reason); }
    static RallyAIResult Assessment(int quality, params int[] axes) => new RallyAIResult(quality, axes, Enumerable.Repeat(quality,5).ToArray(), "fixture", Enumerable.Repeat("fixture",6).ToArray(), "llama3.1:8b",0,0);
    public static void RunChecks()
    {
        RallyPhoneChecks.RunChecks();
        Require(MatchController.RunoffSpeechSeconds == 30 && AIManager.CriticalTimeoutSeconds == 120, "Runoff timing");
        int samples = 0;
        foreach (var city in MatchCityGenerator.Generate(new System.Random(19)))
        for (int q=0;q<=100;q++) for (int ideology=0;ideology<=100;ideology++)
        {
            int score = ElectionRunoffRules.Score(Assessment(q, Enumerable.Repeat(ideology,6).ToArray()),city);
            Require(score == 100*(q+ideology),"50/50 weighted score"); samples++;
        }
        var mixed = new MatchCityData { Communism=10,Capitalism=20,Liberalism=30,Socialism=15,Democrat=20,Fascist=5 };
        Require(ElectionRunoffRules.Score(Assessment(71,10,20,30,40,50,60), mixed)==10400,"All six axes weighted / precision");
        int method;
        Require(ElectionRunoffRules.Choose(10001,10000,new[]{0},new[]{100},1,out method)==0 && method==2,"Precise runoff supersedes history");
        Require(ElectionRunoffRules.Choose(10000,10001,new[]{100},new[]{0},1,out method)==1 && method==2,"Second runoff winner");
        Require(ElectionRunoffRules.Choose(10000,10000,new[]{80,60},new[]{69},1,out method)==0 && method==3,"Campaign average fallback");
        Require(ElectionRunoffRules.Choose(null,19999,new[]{80},new[]{79},1,out method)==0 && method==3,"Missing runoff fabricated score/automatic win");
        Require(ElectionRunoffRules.Choose(null,null,new[]{-1,50},new[]{60,-1},1,out method)==1 && method==3,"Only valid campaign quality");
        for(int seed=0;seed<1000;seed++)
        {
            int winner=ElectionRunoffRules.Choose(10000,10000,new[]{60,80},new[]{70},seed,out method);
            Require(method==4 && winner==ElectionRunoffRules.Choose(null,null,Array.Empty<int>(),Array.Empty<int>(),seed,out method),"Deterministic finite fallback");
        }
        var ledger=new RallyTranscriptLedger("runoff",2,1,100,10,20);
        Require(!ledger.AcceptPart(20,TranscriptRole.Speaker,0,15000,0,0,1,"forged",15000),"Listener submits speaker text");
        Require(ledger.AcceptPart(10,TranscriptRole.Speaker,0,15000,0,0,1,"Birinci parca.",15000),"First segment");
        ledger.Close(30000); Require(ledger.Seal(20,0,TranscriptStatus.MicrophoneFailed),"Nonparticipating stream");
        Require(ledger.AcceptPart(10,TranscriptRole.Speaker,1,30000,0,0,1,"Ikinci parca.",30000) && ledger.Seal(10,2,TranscriptStatus.Complete) && ledger.Ready,"Runoff ordered final delivery");
        Require(ledger.TextFor(10)=="Birinci parca. Ikinci parca.","Exact runoff STT assembly");
        var identity=new RallyAIIdentity { requestId="runoff",match="session",city=0,speech=0,startTick=10,player=1,role="Speaker",segment=-1,final=true };
        foreach(float elapsed in new[]{119.99f,120f,120.01f})
        {
            var r=new RallyEvaluationRecord(identity,"speech","",0); typeof(RallyEvaluationRecord).GetProperty("Status").SetValue(r,RallyAIStatus.Running);
            Require(r.TryApply(identity,Assessment(70,70,70,70,70,70,70),elapsed)==(elapsed<120),"Runoff request deadline including queue");
        }
        foreach(string name in new[]{"RPC_RunoffPart","RPC_RunoffSeal"})
        {
            var rpc=typeof(MatchController).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic);
            Require(rpc.GetCustomAttribute<RpcAttribute>().Targets==RpcTargets.StateAuthority && !rpc.GetParameters().Any(p=>p.ParameterType==typeof(PlayerRef)),"Runoff RPC source ownership");
        }
        Require(typeof(ElectionFinalResult).GetFields().All(f=>f.FieldType==typeof(int)||f.FieldType==typeof(NetworkBool)||f.FieldType==typeof(PlayerRef)),"Unexpected result payload");
        Require(!typeof(ElectionFinalResult).GetFields().Any(f=>new[]{"balance","purchase","seed","text"}.Any(w=>f.Name.ToLowerInvariant().Contains(w))),"Private result leak");
        Debug.Log("TASK8C CHECKS PASSED: "+samples+" weighted score cases; 1000 seeded fallbacks; exact ties/missing scores/history; 30s transcript ownership/order; 119.99/120/120.01 deadlines; public schema; all prior regressions.");
    }
    public static void BuildVerification() => Build(BuildOptions.Development, "Task8CVerification", true);
    public static void BuildReleaseVerification() => Build(BuildOptions.None, "Task8CReleaseVerification", true);
    public static void BuildDeliverables() { Build(BuildOptions.Development, "Task8C", false); Build(BuildOptions.None, "Task8CRelease", false); }
    static void Build(BuildOptions options, string folder, bool probes)
    {
        if (!probes && System.IO.Directory.GetFiles("Assets/Game", "*SmokeProbe*.cs", System.IO.SearchOption.AllDirectories).Length != 0)
            throw new Exception("Temporary probe in deliverable.");
        RallyAudienceChecks.PrepareRendering();
        AssetDatabase.ImportAsset("Assets/Game/Resources/load_screen.jpg", ImportAssetOptions.ForceUpdate);
        RunChecks();
        bool timing = PlayerSettings.enableFrameTimingStats; string version = PlayerSettings.bundleVersion;
        try
        {
            PlayerSettings.enableFrameTimingStats = false; PlayerSettings.bundleVersion = "0.8.0";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MatchInitializationChecks.ScenePath },
                target = BuildTarget.StandaloneWindows64, locationPathName = "Builds/" + folder + "/PoliticiansNeverLie.exe", options = options });
            Require(report.summary.result == BuildResult.Succeeded, "Task 8C build failed.");
            System.IO.File.WriteAllText("Builds/" + folder + "/BUILD_INFO.txt", "Politicians Never Lie\nVersion: " + RallyBuildInfo.Version +
                "\nConfiguration: " + ((options & BuildOptions.Development) != 0 ? "Development" : "Release") +
                "\nUnity: " + Application.unityVersion + "\nBuilt UTC: " + DateTime.UtcNow.ToString("O") +
                "\nInter-speech review: 30 seconds; final slot goes directly to city summary.\nCritical AI: 120 seconds including queue; atomic invalidation.\nTemporary drivers: " + (probes ? "YES - TEST ONLY" : "none") + "\n");
            Debug.Log("TASK8C BUILD PASSED: " + folder + " seconds=" + report.summary.totalTime.TotalSeconds);
        }
        finally { PlayerSettings.enableFrameTimingStats = timing; PlayerSettings.bundleVersion = version; }
    }
}
