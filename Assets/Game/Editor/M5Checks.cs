using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class M5Checks
{
    public static void Verify()
    {
        ActionPlanChecks.Verify();
        if (MatchController.SpeechesPerCity != 2 || MatchController.SpeechSeconds != 40 ||
            RallyTranscriptLedger.MaxSegments != 3 || RallySpeechHistory.Capacity != 6) throw new Exception("M5 bounds");
        foreach (int end in new[] { 1, 14999, 15000, 15001, 29999, 30000, 30001, 39999, 40000 })
        {
            var ledger = new RallyTranscriptLedger("fixture", 2, 1, 100, 1, 2); ledger.Close(end);
            int count = (end + 14999) / 15000;
            for (int i = 0; i < count; i++) foreach (int player in new[] { 1, 2 })
            {
                var role = player == 1 ? TranscriptRole.Speaker : TranscriptRole.Counterpropagandist;
                int stop = Math.Min(end, (i + 1) * 15000);
                if (!ledger.AcceptPart(player, role, i, stop, 0, 0, 1, "player" + player + "/" + i, end) ||
                    ledger.AcceptPart(player, role, i, stop, 0, 0, 1, "duplicate", end)) throw new Exception("Segment bounds/dedup");
            }
            if (!ledger.Seal(1, count, TranscriptStatus.Complete) || !ledger.Seal(2, count, TranscriptStatus.Complete) ||
                !ledger.Ready || ledger.TextFor(1).Contains("player2")) throw new Exception("Independent final streams");
        }
        var rect = FusionLauncher.HudCreditsCard;
        foreach (var size in new[] { new Vector2Int(1920,1080), new Vector2Int(1366,768) })
        {
            float scale = FusionLauncher.HudScale(size.x, size.y);
            if (rect.Overlaps(FusionLauncher.HudTimerCard) || rect.Overlaps(FusionLauncher.HudRoleCard) || rect.Overlaps(FusionLauncher.HudAssistantButton) ||
                rect.yMax > FusionLauncher.HudContent.y || rect.xMax * scale > size.x || rect.xMax + 16 != FusionLauncher.HudTimerCard.x)
                throw new Exception("Credits HUD geometry");
        }
        string ui = File.ReadAllText("Assets/Game/Scripts/Networking/FusionLauncher.UI.cs");
        if (!ui.Contains("GUILayout.Label(Dollars(match.OwnPartyCredits), cityHeading)")) throw new Exception("HUD owner source");
        Debug.Log("M5 PASS: two slots / 40 seconds; three independent STT segments, early tails, duplicate rejection; owner-only credits HUD at both resolutions; inherited gameplay and M1-M3 security regressions.");
    }
    static string Output() { var a=Environment.GetCommandLineArgs(); int i=Array.IndexOf(a,"-m5Output"); if(i<0)throw new Exception("New output required"); return a[i+1]; }
    public static void Probe() { Verify(); Build(Output(), true, true); }
    public static void Deliverables() { Verify(); Build(Output()+"/Development",true,false); Build(Output()+"/Release",false,false); }
    static void Build(string output, bool development, bool probe)
    {
        if (!probe && Directory.GetFiles("Assets/Game","*SmokeProbe.cs",SearchOption.AllDirectories).Any()) throw new Exception("Temporary driver present");
        if (File.Exists(output+"/PoliticiansNeverLie.exe")) throw new Exception("Preserve previous build");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes=new[]{MatchInitializationChecks.ScenePath}, target=BuildTarget.StandaloneWindows64,
            locationPathName=output+"/PoliticiansNeverLie.exe", options=development?BuildOptions.Development:BuildOptions.None });
        if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("M5 build failed");
        File.WriteAllText(output+"/BUILD_INFO.txt","M5.1 / "+(development?"Development":"Release")+"\nTemporary verification driver: "+probe+"\n90-second, two-slot campaign; private PartyCredits HUD. Local test build.\n");
        File.Copy("VISUAL_PHASE_4_AUDIO_CREDITS.txt",output+"/AUDIO_CREDITS.txt",true);
        Debug.Log("M5 BUILD PASS "+output);
    }
}
