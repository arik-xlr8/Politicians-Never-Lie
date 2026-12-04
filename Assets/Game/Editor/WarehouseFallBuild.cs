using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class WarehouseFallBuild
{
    static void Require(bool ok,string reason){if(!ok)throw new Exception(reason);}
    public static void Verify()
    {
        WarehouseFallChecks.Verify();
        FinalVisualUXChecks.PackageA();
        VisualPhase4Build.Verify();
        string secret="HTTP 500 at http://127.0.0.1:5166 token=PRIVATE_TEST_SENTINEL StackTrace";
        foreach(string output in new[]{PlayerStatusText.ConnectionError(secret),PlayerStatusText.EvaluationError(secret),
            PlayerStatusText.Readiness(false,secret),PlayerStatusText.Microphone("", "",secret),
            PlayerStatusText.Voice("Microphone error: "+secret),PlayerStatusText.Cancellation(secret)})
            Require(!output.Contains("PRIVATE_TEST_SENTINEL")&&!output.Contains("HTTP")&&!output.Contains("StackTrace")&&output.Length>10,"Technical error leaked or disappeared");
        Require(PlayerStatusText.Readiness(false,"Warming Ollama and checking two-player latency...").Contains("hazırlanıyor"),"Warmup status");
        Require(PlayerStatusText.Readiness(false,"Connection refused").Contains("Tekrar",StringComparison.OrdinalIgnoreCase),"Readiness failure/retry");
        Require(PlayerStatusText.Evaluation("timeout",true,false)==AIManager.TimeoutMessage,"Approved timeout message");
        Require(PlayerStatusText.Evaluation("bad JSON",true,false)==AIManager.FailureMessage,"Invalid-turn message");
        Require(PlayerStatusText.Microphone("Opening microphone — wait for MIC LIVE","Local STT ready","").Contains("bekleyin"),"False live cue");
        Require(PlayerStatusText.Microphone("MIC LIVE — speak now","Local STT ready","").StartsWith("MİKROFON AÇIK"),"Live cue removed");
        Require(PlayerStatusText.Microphone("Not recording","STT unavailable: path","").Contains("kullanılamıyor"),"Service failure hidden");
        Require(PlayerStatusText.ConnectionError("Connection failed: GameNotFound").Contains("bulunamadı"),"Room error hidden");
        foreach(MatchPhase phase in Enum.GetValues(typeof(MatchPhase)))
            Require(!string.IsNullOrEmpty(FusionLauncher.PhaseLabel(phase))&&!FusionLauncher.PhaseLabel(phase).Contains("STT"),"Raw phase label "+phase);
        string ui=File.ReadAllText("Assets/Game/Scripts/Networking/FusionLauncher.UI.cs");
        Require(!ui.Contains("Brief(match.AIState")&&!ui.Contains("Brief(error")&&!ui.Contains("Brief(view.error"),"Raw normal UI error bypass");
        Require(ui.Contains("PlayerStatusText.Voice")&&ui.Contains("PlayerStatusText.Microphone")&&ui.Contains("DrawSetupDiagnosticOverlay"),"Status boundary not wired");
        Require(ui.Contains("RallyBuildInfo.Label")&&ui.Contains("showVerboseDiagnostics"),"Development diagnostics removed");
        foreach(string name in new[]{"CommanderClient","SpeechEvaluationClient"})
            Require(File.ReadAllText("Assets/Game/Scripts/AI/"+name+".cs").Replace("\r", "").Contains("#if UNITY_EDITOR || DEVELOPMENT_BUILD\n    private void OnGUI()"),"Legacy overlay in release");
        Debug.Log("WAREHOUSE FALL PASS: safe status/error mapping, exact transcripts, all phases, diagnostic gates, UI geometry, Task1-9B deterministic and audio/animation checks.");
    }
    public static void Verification(){Verify();Build("WarehouseFallVerification",false,true);Build("WarehouseFallDevVerification",true,true);}
    public static void VerificationRelease()=>Build("WarehouseFallVerification2",false,true);
    public static void Deliverables(){Verify();Build("WarehouseFallDevelopment",true,false);Build("WarehouseFallRelease",false,false);}
    static void Build(string folder,bool development,bool probes)
    {
        Require(probes||!Directory.GetFiles("Assets/Game","*SmokeProbe*.cs",SearchOption.AllDirectories).Any(),"Temporary probe present");
        string path="Builds/"+folder;
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{MatchInitializationChecks.ScenePath},target=BuildTarget.StandaloneWindows64,locationPathName=path+"/PoliticiansNeverLie.exe",options=development?BuildOptions.Development:BuildOptions.None});
        Require(report.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded,"Build failed");
        File.WriteAllText(path+"/BUILD_INFO.txt",RallyBuildInfo.Version+"\nConfiguration: "+(development?"Development":"Release")+"\nLOCAL TEST BUILD. Audio provenance audit incomplete; not a public release.\nTemporary probes: "+probes);
        File.Copy("VISUAL_PHASE_4_AUDIO_CREDITS.txt",path+"/AUDIO_CREDITS.txt",true);
        Debug.Log("WAREHOUSE FALL BUILD PASS "+folder+" seconds="+report.summary.totalTime.TotalSeconds);
    }
}

