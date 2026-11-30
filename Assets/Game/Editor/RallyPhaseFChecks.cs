using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallyPhaseFChecks
{
    [MenuItem("Tools/Political Mayhem/Task 7.5 Phase F/Run checks")]
    public static void RunChecks()
    {
        RallyPerformanceChecks.RunChecks();
        foreach (var city in MatchCityGenerator.Generate(new System.Random(41)))
        {
            var expected = new[] { city.Communism, city.Capitalism, city.Liberalism, city.Socialism, city.Democrat, city.Fascist };
            Require(Enumerable.Range(0, 6).Select(i => FusionLauncher.CityPercentage(city, i)).SequenceEqual(expected) && expected.Sum() == 100,
                "HUD must read all six authoritative percentages without normalization.");
        }
        var go = new GameObject("TAB EDGE CHECK ONLY"); go.SetActive(false);
        try
        {
            var launcher = go.AddComponent<FusionLauncher>();
            var edge = typeof(FusionLauncher).GetMethod("ConsumeTabPress", BindingFlags.NonPublic | BindingFlags.Instance);
            bool Press(bool down) => (bool)edge.Invoke(launcher, new object[] { down });
            Require(!Press(false) && Press(true) && !Press(true) && !Press(true) && !Press(false) && Press(true), "Tab held/repeat toggled twice.");
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
        Debug.Log("PHASE F PASS: six public city values / 100%; non-overlapping left panel; Tab edge/repeat handling.");

        var progress = new RallyPoliticalProgress();
        var cities = MatchCityGenerator.Generate(new System.Random(5));
        var locked = new System.Collections.Generic.List<RallyCityVoteSnapshot>();
        int valid = 0, invalid = 0;
        for (int city = 0; city < 5; city++)
        {
            var state = new RallyAudienceState(cities[city], city + 200, progress, city);
            string priorVotes = JsonConvert.SerializeObject(locked.Select(v => Enumerable.Range(0, 100).Select(v.Allegiance).ToArray()));
            for (int turn = 0; turn < MatchController.SpeechesPerCity; turn++)
            {
                string before = Fingerprint(state, progress);
                var preview = state.PreviewTurn();
                preview.ApplySegment(turn + "/stage", turn % 2, false, Result(75), null);
                preview.ApplySegment(turn + "/counter", 1 - turn % 2, true, Result(100), RallyAudienceState.Position(45));
                preview.ApplySegment(turn + "/counter2", 1 - turn % 2, true, Result(100), RallyAudienceState.Position(45));
                Require(Fingerprint(state, progress) == before, "Provisional turn spent support, budget, exposure, Overall or money.");
                if (turn == 1)
                {
                    invalid++; // Discard entire stage/counter preview; no CompleteStage or substitute result.
                    Require(Fingerprint(state, progress) == before, "Invalid slot changed prior successful state.");
                }
                else
                {
                    var receipt = preview.CompleteStage(turn, turn % 2, Result(75));
                    Require(receipt != null && receipt.Earned > 0 && preview.CompleteStage(turn, turn % 2, Result(75)) == null,
                        "Valid commit/donation-once failed.");
                    state = preview; valid++;
                }
            }
            Require(JsonConvert.SerializeObject(locked.Select(v => Enumerable.Range(0, 100).Select(v.Allegiance).ToArray())) == priorVotes,
                "Later turn mutated a locked city.");
            locked.Add(state.Lock());
            bool rejected = false; try { state.PreviewTurn(); } catch (InvalidOperationException) { rejected = true; }
            Require(rejected, "Locked audience allowed a new turn.");
        }
        Require(valid == 5 && invalid == 5 && locked.Count == 5, "Five-city slot accounting changed.");
        Require(AIManager.CriticalTimeoutSeconds == 120 && AIManager.TimeoutMessage == "AI değerlendirmesi zaman aşımına uğradı — bu tur etkisiz.", "Approved timeout/message mismatch.");
        var identity = new RallyAIIdentity { requestId = "test", match = "test", city = 0, speech = 0, startTick = 1, player = 1, role = "Speaker" };
        foreach (float age in new[] { 119f, 119.99f, 120f, 120.01f })
        {
            var record = new RallyEvaluationRecord(identity, "TEST ONLY", "", 100);
            typeof(RallyEvaluationRecord).GetProperty("Status").SetValue(record, RallyAIStatus.Running);
            Require(record.TryApply(identity, Result(75), 100 + age) == (age < 120), "Deadline boundary mismatch.");
        }
        var invalidRecord = new RallyEvaluationRecord(identity, "TEST ONLY", "", 0);
        typeof(RallyEvaluationRecord).GetProperty("Status").SetValue(invalidRecord, RallyAIStatus.Invalid);
        Require(!invalidRecord.TryApply(identity, Result(75), 1) && RallyEvaluationView.From(invalidRecord).quality == -1,
            "Invalid slot accepted a late score or fabricated zero.");
        Debug.Log("PHASE F PASS: 10 atomic slots / 5 cities (5 valid, 5 invalid); support, exposure, cap budget, Overall, finances, immutable votes; 119/119.99/120/120+ deadlines; invalid late result rejected.");
        Debug.Log("PHASE F CHECKS PASSED");
    }
    public static string Fingerprint(RallyAudienceState state, RallyPoliticalProgress progress)
    {
        object Fields(object value) => value.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
            .Where(f => f.Name != "progress").ToDictionary(f => f.Name, f => f.GetValue(value));
        return JsonConvert.SerializeObject(new { audience = Fields(state), progress = Fields(progress) });
    }
    static RallyAIResult Result(int score) => new RallyAIResult(score, Enumerable.Repeat(score, 6).ToArray(), Enumerable.Repeat(score, 5).ToArray(),
        "TEST ONLY", Enumerable.Repeat("TEST ONLY", 6).ToArray(), "llama3.1:8b", 1, 1);
    static void Require(bool ok, string message) { if (!ok) throw new Exception(message); }
    public static void BuildVerification() => Build(BuildOptions.Development, "Task7_5PhaseFVerification", true);
    public static void BuildUIVerification() => Build(BuildOptions.Development, "Task7_5PhaseFUIVerification", true);
    public static void BuildReleaseVerification() => Build(BuildOptions.None, "Task7_5PhaseFReleaseVerification", true);
    public static void BuildDeliverables() { Build(BuildOptions.Development, "Task7_5PhaseF", false); Build(BuildOptions.None, "Task7_5PhaseFRelease", false); }
    static void Build(BuildOptions options, string folder, bool probes)
    {
        if (!probes && System.IO.Directory.GetFiles("Assets/Game", "*SmokeProbe*.cs", System.IO.SearchOption.AllDirectories).Length != 0)
            throw new Exception("Temporary probe in clean build.");
        RallyAudienceChecks.PrepareRendering(); RunChecks();
        bool timing = PlayerSettings.enableFrameTimingStats; string oldVersion = PlayerSettings.bundleVersion;
        try
        {
            PlayerSettings.enableFrameTimingStats = false; PlayerSettings.bundleVersion = "0.7.5";
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MatchInitializationChecks.ScenePath },
                target = BuildTarget.StandaloneWindows64, locationPathName = "Builds/" + folder + "/PoliticiansNeverLie.exe", options = options });
            Require(result.summary.result == BuildResult.Succeeded, "Phase F build failed.");
            System.IO.File.WriteAllText("Builds/" + folder + "/BUILD_INFO.txt", "Politicians Never Lie\nVersion: " + RallyBuildInfo.Version +
                "\nConfiguration: " + ((options & BuildOptions.Development) != 0 ? "Development" : "Release") + "\nUnity: " + Application.unityVersion +
                "\nBuilt UTC: " + DateTime.UtcNow.ToString("O") + "\nCritical AI deadline: 120s including queue; atomic invalid slot, no AI cancellation.\nTemporary drivers: " + (probes ? "YES - TEST ONLY" : "none") + "\n");
            Debug.Log("PHASE F BUILD PASSED: " + folder + " seconds=" + result.summary.totalTime.TotalSeconds);
        }
        finally { PlayerSettings.enableFrameTimingStats = timing; PlayerSettings.bundleVersion = oldVersion; }
    }
}
