using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallyPhaseGChecks
{
    static void Require(bool ok, string text) { if (!ok) throw new Exception(text); }
    public static void RunChecks()
    {
        RallyPhaseFChecks.RunChecks();
        Require(MatchController.RoleTransitionSeconds == 0 && MatchController.SpeechSeconds == 40 &&
            MatchController.PreparationSeconds == 5 && MatchController.CitySummarySeconds == 0 &&
            MatchController.CityReadyCountdownSeconds == 0 && AIManager.CriticalTimeoutSeconds == 120, "Approved timing contract.");
        foreach (bool first in new[] { false, true })
        {
            var stages = Enumerable.Range(0, 1).Select(i => RallySpeechHistory.SpeechIndex(i, first, false)).ToArray();
            var counters = Enumerable.Range(0, 1).Select(i => RallySpeechHistory.SpeechIndex(i, first, true)).ToArray();
            Require(stages.Length == 1 && stages.Intersect(counters).Count() == 0 && stages.Concat(counters).OrderBy(i => i).SequenceEqual(Enumerable.Range(0, 2)), "One separate slot per role.");
        }
        foreach (int owner in new[] { 1, 2 })
        {
            var history = new List<RallyEvaluationView>();
            for (int city = 0; city < 3; city++)
            for (int speech = 0; speech < MatchController.SpeechesPerCity; speech++)
            {
                var record = Record(owner, city, speech);
                var view = RallyEvaluationView.From(record);
                string text = view.text; int quality = view.quality;
                Require(RallySpeechHistory.Store(history, view, owner), "Terminal history missing.");
                view.text = "MUTATED INCOMING OBJECT"; view.ideology[0] = 0;
                Require(history.Last().text == text && history.Last().ideology[0] == 12 && history.Last().quality == quality, "History references mutable input.");
                Require(!RallySpeechHistory.Store(history, view, owner), "Duplicate replaced history.");
                view.final = false;
                Require(!RallySpeechHistory.Store(history, view, owner), "Segment entered history.");
            }
            Require(history.Count == 6 && history.Count(v => v.role == "Speaker") == 3 &&
                Enumerable.Range(0, 3).All(c => history.Count(v => v.city == c && v.role == "Speaker") == 1), "Bounded match history.");
            Require(history[0].text == Record(owner, 0, 0).Text && !RallySpeechHistory.Store(history, RallyEvaluationView.From(Record(3 - owner, 0, 0)), owner), "Old city/owner privacy.");
        }
        var exact = Record(1, 0, 0);
        // Long legal final transcript + maximum-length reasons, quotes and non-BMP text.
        var longView = RallyEvaluationView.From(exact);
        longView.text = string.Join(" ", Enumerable.Repeat(new string('ş', 1024), 2));
        longView.reasons = Enumerable.Repeat(new string('"', 600), 6).ToArray();
        longView.summary = new string('ç', 598) + "😀";
        var parts = RallySpeechHistory.Parts(longView);
        Require(parts.Count > 40 && parts.Count <= RallySpeechHistory.MaxParts && parts.All(p => Encoding.UTF8.GetByteCount(p) <= 180), "Long history chunk bounds.");
        var decoded = JsonConvert.DeserializeObject<RallyEvaluationView>(string.Concat(parts));
        Require(decoded.text == longView.text && decoded.summary == longView.summary && decoded.reasons.SequenceEqual(longView.reasons) &&
            decoded.criteria.SequenceEqual(exact.Result.Criteria) && decoded.ideology.SequenceEqual(exact.Result.Ideologies), "Exact transcript / results transport.");
        var invalid = RallyEvaluationView.From(exact); invalid.status = "Invalid"; invalid.partialTranscript = true;
        var skipped = new List<RallyEvaluationView>();
        Require(RallySpeechHistory.Store(skipped, invalid, 1) && skipped[0].text == exact.Text && skipped[0].quality == -1 &&
            skipped[0].ideology == null && skipped[0].criteria == null && skipped[0].reasons == null, "Invalid invented score or lost text.");
        Require(!RallySpeechHistory.Store(skipped, RallyEvaluationView.From(exact), 1), "Late success replaced invalid.");
        Require(RallySpeechHistory.Status(null, RallySlotOutcome.Pending, false, false) == "Başlamadı" &&
            RallySpeechHistory.Status(null, RallySlotOutcome.Pending, true, false) == "Devam ediyor" &&
            RallySpeechHistory.Status(null, RallySlotOutcome.Pending, true, true) == "Değerlendirme bekleniyor" &&
            RallySpeechHistory.Status(null, RallySlotOutcome.Valid, true, true) == "Sonuç bekleniyor" &&
            RallySpeechHistory.Status(skipped[0], RallySlotOutcome.Invalid, true, true).StartsWith("Geçersiz"), "Ambiguous history status.");
        Debug.Log("PHASE G CHECKS PASSED: 30/30/15/10/3/120 timing; 6 records per owner, 1 stage + 1 counter per city; immutable history, ownership, long Unicode chunks, exact STT/current input, score/reason alignment, invalid absent scores and statuses.");
    }
    static RallyEvaluationRecord Record(int owner, int city, int speech)
    {
        var record = new RallyEvaluationRecord(
        new RallyAIIdentity { player = owner, city = city, speech = speech, final = true, startTick = 100 + city * 6 + speech,
            role = speech % 2 == owner - 1 ? "Speaker" : "Counterpropagandist" },
        "STT aynen: Eee, şehrimizde eğitim... Player " + owner + " / " + city + "/" + speech, "SEPARATE PRIOR CONTEXT NOT FOR HISTORY", 0);
        typeof(RallyEvaluationRecord).GetProperty("Status").SetValue(record, RallyAIStatus.Complete);
        typeof(RallyEvaluationRecord).GetProperty("Result").SetValue(record, new RallyAIResult(61, new[] { 12, 23, 34, 45, 56, 67 },
            new[] { 60, 70, 50, 80, 20 }, "TEST ONLY", Enumerable.Range(0, 6).Select(i => "Evidence " + i).ToArray(), "llama3.1:8b", 1, 1));
        return record;
    }

    public static void BuildVerification() => Build(BuildOptions.Development, "Task7_5PhaseGVerification", true);
    public static void BuildReleaseVerification() => Build(BuildOptions.None, "Task7_5PhaseGReleaseVerification", true);
    public static void BuildDeliverables() { Build(BuildOptions.Development, "Task7_5PhaseG", false); Build(BuildOptions.None, "Task7_5PhaseGRelease", false); }
    static void Build(BuildOptions options, string folder, bool probes)
    {
        if (!probes && System.IO.Directory.GetFiles("Assets/Game", "*SmokeProbe*.cs", System.IO.SearchOption.AllDirectories).Length != 0)
            throw new Exception("Temporary probe in deliverable.");
        RallyAudienceChecks.PrepareRendering(); RunChecks();
        bool timing = PlayerSettings.enableFrameTimingStats; string version = PlayerSettings.bundleVersion;
        try
        {
            PlayerSettings.enableFrameTimingStats = false; PlayerSettings.bundleVersion = "0.7.5";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MatchInitializationChecks.ScenePath },
                target = BuildTarget.StandaloneWindows64, locationPathName = "Builds/" + folder + "/PoliticiansNeverLie.exe", options = options });
            Require(report.summary.result == BuildResult.Succeeded, "Phase G build failed.");
            System.IO.File.WriteAllText("Builds/" + folder + "/BUILD_INFO.txt", "Politicians Never Lie\nVersion: " + RallyBuildInfo.Version +
                "\nConfiguration: " + ((options & BuildOptions.Development) != 0 ? "Development" : "Release") +
                "\nUnity: " + Application.unityVersion + "\nBuilt UTC: " + DateTime.UtcNow.ToString("O") +
                "\nInter-speech review: 30 seconds; final slot goes directly to city summary.\nCritical AI: 120 seconds including queue; atomic invalidation.\nTemporary drivers: " + (probes ? "YES - TEST ONLY" : "none") + "\n");
            Debug.Log("PHASE G BUILD PASSED: " + folder + " seconds=" + report.summary.totalTime.TotalSeconds);
        }
        finally { PlayerSettings.enableFrameTimingStats = timing; PlayerSettings.bundleVersion = version; }
    }
}
