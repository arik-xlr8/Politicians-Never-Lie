using System;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallyEvaluationChecks
{
    [MenuItem("Tools/Political Mayhem/Task 5/Run checks")]
    public static void RunChecks()
    {
        RallySpeechChecks.RunChecks();
        Require(AIManager.CriticalTimeoutSeconds == 120, "Approved AI timeout changed.");
        var culture = System.Threading.Thread.CurrentThread.CurrentCulture;
        try
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("tr-TR");
            Require(Math.Abs(RallyAIResult.ReadyLatency("{\"ready\":true,\"provider\":\"openai\",\"model\":\"test-openai-model\",\"criticalTimeoutSeconds\":120,\"worstPairSeconds\":8.71}") - 8.71f) < .001f,
                "Turkish locale broke readiness parsing.");
        }
        finally { System.Threading.Thread.CurrentThread.CurrentCulture = culture; }
        var id = new RallyAIIdentity { requestId = Guid.NewGuid().ToString("N"), match = Guid.NewGuid().ToString("N"),
            city = 0, speech = 0, startTick = 10, player = 1, role = "Speaker", segment = 0 };
        var criteria = new JObject(); foreach (var key in RallyAIResult.CriterionNames) criteria[key] = 60;
        var ideologies = new JObject(); foreach (var key in RallyAIResult.IdeologyNames) ideologies[key] = 40;
        var reasons = new JObject(); foreach (var key in RallyAIResult.IdeologyNames) reasons[key] = "TEST FIXTURE ONLY";
        var root = new JObject { ["identity"] = JObject.FromObject(id), ["qualityScores"] = criteria,
            ["ideologyScores"] = ideologies, ["ideologyReasons"] = reasons, ["speechEffectiveness"] = 60,
            ["summary"] = "TEST FIXTURE ONLY", ["provider"] = "openai", ["model"] = "test-openai-model", ["isMock"] = false,
            ["latencySeconds"] = 1, ["inferenceSeconds"] = .8, ["final"] = false };
        var result = RallyAIResult.Parse(root.ToString(), id);
        Require(result.Quality == 60 && result.Ideologies.All(s => s == 40), "Scores changed.");
        foreach (var key in RallyAIResult.IdeologyNames)
        {
            var invalid = (JObject)root.DeepClone(); ((JObject)invalid["ideologyScores"]).Remove(key);
            Reject(() => RallyAIResult.Parse(invalid.ToString(), id), "Missing ideology accepted.");
        }
        var malformed = (JObject)root.DeepClone(); malformed["qualityScores"]["clarity"] = "60";
        Reject(() => RallyAIResult.Parse(malformed.ToString(), id), "String score accepted.");
        malformed["qualityScores"]["clarity"] = 101;
        Reject(() => RallyAIResult.Parse(malformed.ToString(), id), "Out-of-range score accepted.");
        malformed = (JObject)root.DeepClone(); malformed["isMock"] = true;
        Reject(() => RallyAIResult.Parse(malformed.ToString(), id), "Mock score accepted.");
        malformed = (JObject)root.DeepClone(); malformed["identity"]["player"] = 2;
        Reject(() => RallyAIResult.Parse(malformed.ToString(), id), "Cross-player result accepted.");
        malformed["identity"]["player"] = 1; malformed["identity"]["startTick"] = 11;
        Reject(() => RallyAIResult.Parse(malformed.ToString(), id), "Stale turn accepted.");
        var record = new RallyEvaluationRecord(id, "TEST FIXTURE", "", 0);
        typeof(RallyEvaluationRecord).GetProperty("Status").SetValue(record, RallyAIStatus.Running);
        Require(record.TryApply(id, result, 119.99f) && !record.TryApply(id, result, 119.99f), "Duplicate result accepted.");
        var timedOut = new RallyEvaluationRecord(id, "TEST FIXTURE", "", 0);
        typeof(RallyEvaluationRecord).GetProperty("Status").SetValue(timedOut, RallyAIStatus.Running);
        Require(!timedOut.TryApply(id, result, 120), "Late response accepted at deadline.");
        var empty = new RallyEvaluationRecord(id, " ", "", 0);
        Require(empty.Status == RallyAIStatus.Empty && empty.Result == null && empty.Succeeded, "Empty transcript fabricated scores.");
        Debug.Log("TASK5 CHECKS PASSED: Task 1-4 regression, strict scores/identity/finality, stale/duplicate rejection, exact 120-second deadline, explicit unscored silence.");
    }
    private static void Reject(Action action, string message) { bool rejected = false; try { action(); } catch { rejected = true; } Require(rejected, message); }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    [MenuItem("Tools/Political Mayhem/Task 5/Build Windows development player")]
    public static void BuildWindows() => Build(BuildOptions.Development, "Builds/Task5/PoliticiansNeverLie.exe");
    [MenuItem("Tools/Political Mayhem/Task 5/Build Windows release player")]
    public static void BuildRelease() => Build(BuildOptions.None, "Builds/Task5Release/PoliticiansNeverLie.exe");
    public static void BuildVerification() => Build(BuildOptions.Development, "Builds/Task5Verification/PoliticiansNeverLie.exe");
    private static void Build(BuildOptions options, string path)
    {
        RunChecks();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MatchInitializationChecks.ScenePath },
            target = BuildTarget.StandaloneWindows64, locationPathName = path, options = options });
        Require(report.summary.result == BuildResult.Succeeded, "Task 5 build failed.");
        Debug.Log("TASK5 BUILD PASSED: " + report.summary.outputPath);
    }
}
