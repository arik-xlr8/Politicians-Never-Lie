using System;
using System.Linq;
using System.Reflection;
using Fusion;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallyAudienceChecks
{
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    private static RallyAIResult Fixture(int quality, int ideology) => new RallyAIResult(quality, Enumerable.Repeat(ideology, 6).ToArray(),
        Enumerable.Repeat(quality, 5).ToArray(), "UNIT TEST ONLY", Enumerable.Repeat("UNIT TEST ONLY", 6).ToArray(), "llama3.1:8b", 1, 1);
    [MenuItem("Tools/Political Mayhem/Task 6/Run checks")]
    public static void RunChecks()
    {
        RallyEvaluationChecks.RunChecks();
        for (int seed = 0; seed < 256; seed++)
        {
            var city = MatchCityGenerator.Generate(new System.Random(seed))[0];
            int[] distribution = { city.Communism, city.Capitalism, city.Liberalism, city.Socialism, city.Democrat, city.Fascist };
            var state = new RallyAudienceState(city, seed); var same = new RallyAudienceState(city, seed);
            for (int axis = 0; axis < 6; axis++)
            {
                Require(Enumerable.Range(0, 100).Sum(n => state.Profile(n, axis)) == distribution[axis] * 100, "Profile means differ from city.");
                Require(Enumerable.Range(0, 100).Count(n => state.Dominant(n) == axis) == distribution[axis], "Dominant profile counts differ from city.");
            }
            for (int npc = 0; npc < 100; npc++)
            {
                Require(Enumerable.Range(0, 6).Sum(a => state.Profile(npc, a)) == 100, "Invalid individual profile.");
                for (int a = 0; a < 6; a++) Require(state.Profile(npc, a) == same.Profile(npc, a), "Nondeterministic profile.");
                Require(RallyAudienceState.Position(npc).z < 4.1f && state.Visual(npc) == 0, "Audience placement/initial neutrality.");
            }
            var votes = state.Lock();
            Require(votes.FirstNPCs + votes.SecondNPCs == 100 && votes.FirstVotes + votes.SecondVotes == city.Voters, "Vote/population conservation failed.");
            for (int n = 0; n < 100; n++) Require(votes.Allegiance(n) == 0 || votes.Allegiance(n) == 1, "Abstention allowed.");
            Require(ReferenceEquals(votes, state.Lock()) && state.CompleteStage(0, 0, Fixture(100, 100)) == null, "Locked votes mutable.");
        }
        Require(RallyAudienceState.Reaction(0) == 1 && RallyAudienceState.Reaction(39.999) == 1 &&
            RallyAudienceState.Reaction(40) == 0 && RallyAudienceState.Reaction(59.999) == 0 && RallyAudienceState.Reaction(60) == 2, "Reaction thresholds.");
        var sampleCity = MatchCityGenerator.Generate(new System.Random(71))[0];
        var progression = new RallyPoliticalProgress();
        var model = new RallyAudienceState(sampleCity, 33, progression, 0);
        var before = Enumerable.Range(0, 100).Select(model.Visual).ToArray();
        Require(!model.HasOverall(0) && !model.HasOverall(1) && before.All(v => v == 0), "Fabricated initial scores.");
        model.ApplySegment("stage", 0, false, Fixture(100, 100), null);
        Require(Enumerable.Range(0, 100).All(n => model.Visual(n) == 2) && !model.HasOverall(0) && model.Balance(0) == 0, "Segment changed Overall/money.");
        Require(!model.ApplySegment("stage", 0, false, Fixture(0, 0), null) && model.Visual(0) == 2, "Duplicate changed response.");
        var first = model.CompleteStage(0, 0, Fixture(100, 100));
        Require(first.Earned == 1000 && model.Overall(0, 0) == 100 && model.CompleteStage(0, 0, Fixture(100, 100)) == null, "First Overall / duplicate donation.");
        model = new RallyAudienceState(MatchCityGenerator.Generate(new System.Random(71))[1], 34, progression, 1);
        var second = model.CompleteStage(0, 0, Fixture(0, 0));
        Require(Math.Abs(model.Overall(0, 0) - 50) < .00001 && second.Earned >= 0 && second.Earned <= 1000, "equal-weight update.");
        var silent = model.CompleteStage(1, 1, null);
        Require(silent.Earned == 0 && silent.Quality == -1 && !model.HasOverall(1), "Silence fabricated Overall or money.");
        var lowConsistency = new RallyAudienceState(sampleCity, 33);
        var consistencyReceipt = lowConsistency.CompleteStage(0, 0, Fixture(80, 100));
        Require(consistencyReceipt.Earned == 850 && lowConsistency.Overall(0, 0) == 100 && lowConsistency.Support(0, 0) == 90,
            "Consistency received an additional hidden penalty or changed ideology.");

        var counter = new RallyAudienceState(sampleCity, 33);
        Vector3 center = RallyAudienceState.Position(55);
        counter.ApplySegment("c0", 0, true, Fixture(100, 100), center);
        var recipients = Enumerable.Range(0, 100).Where(n => counter.CounterStrength(0, n) > 0).ToArray();
        Require(recipients.Length == 10 && !counter.HasOverall(0) && counter.Balance(0) == 0, "Counter cap / isolation.");
        foreach (int npc in recipients) Require((RallyAudienceState.Position(npc) - center).sqrMagnitude <= 36, "Counter exceeded radius.");
        int target = recipients[0]; double initial = counter.CounterStrength(0, target);
        counter.ApplySegment("c1", 0, true, Fixture(100, 100), center);
        Require(Math.Abs(counter.CounterStrength(0, target) - initial * 1.5) < .00001, "Second exposure not half.");
        counter.ApplySegment("c2", 0, true, Fixture(100, 100), center);
        Require(Math.Abs(counter.CounterStrength(0, target) - initial * 1.75) < .00001, "Third exposure not quarter.");
        counter.ApplySegment("other", 1, true, Fixture(100, 100), center);
        Require(counter.CounterStrength(1, target) > 0, "Both players cannot influence same NPC.");
        for (int n = 0; n < 100; n++) counter.ApplySegment("move" + n, n % 2, true, Fixture(100, 100), RallyAudienceState.Position(n));
        for (int player = 0; player < 2; player++)
        {
            Require(counter.Recipients(player) <= 10, "City-wide recipient cap reset.");
            int difference = Enumerable.Range(0, 100).Count(n => counter.Choice(n) == player && counter.Choice(n, player) != player);
            Require(difference <= 10, "Binary vote influence exceeds +10pp.");
        }
        var boundary = new RallyAudienceState(sampleCity, 33);
        boundary.ApplySegment("outside", 0, true, Fixture(100, 100), RallyAudienceState.Position(0) + Vector3.left * 6.001f);
        Require(boundary.CounterStrength(0, 0) == 0, "Outside 6m affected NPC.");
        boundary.ApplySegment("edge", 0, true, Fixture(100, 100), RallyAudienceState.Position(0) + Vector3.left * 6);
        Require(boundary.CounterStrength(0, 0) > 0, "Exactly 6m rejected.");
        var noPosition = new RallyAudienceState(sampleCity, 33);
        noPosition.ApplySegment("missing", 0, true, Fixture(100, 100), null);
        Require(noPosition.Recipients(0) == 0 && noPosition.Visual(0) == 0, "Missing endpoint fabricated influence.");

        // A valid neutral/protest exposure consumes decay; duplicates, missing
        // positions and out-of-radius segments must not consume it for this NPC.
        var decay = new RallyAudienceState(sampleCity, 33);
        Vector3 edge = RallyAudienceState.Position(0) + Vector3.left * 6;
        decay.ApplySegment("neutral", 0, true, Fixture(50, 50), edge);
        Require(decay.Recipients(0) == 0 && decay.CounterStrength(0, 0) == 0, "Neutral exposure reserved a recipient.");
        Require(!decay.ApplySegment("neutral", 0, true, Fixture(100, 100), edge), "Duplicate counter accepted.");
        decay.ApplySegment("absent", 0, true, Fixture(100, 100), null);
        decay.ApplySegment("far", 0, true, Fixture(100, 100), edge + Vector3.left);
        decay.ApplySegment("positive", 0, true, Fixture(100, 100), edge);
        Require(Math.Abs(decay.CounterStrength(0, 0) - 5) < .00001, "Neutral/missing/outside/duplicate decay accounting.");
        decay.ApplySegment("protest", 0, true, Fixture(0, 0), edge);
        decay.ApplySegment("positiveAgain", 0, true, Fixture(100, 100), edge);
        Require(Math.Abs(decay.CounterStrength(0, 0) - 6.25) < .00001, "Protest exposure did not consume decay.");

        // Exercise the binary cap after stage strength changes, near ties,
        // saturation and overlapping actors; final recipient history cannot reset.
        for (int seed = 0; seed < 64; seed++)
        {
            var capped = new RallyAudienceState(sampleCity, seed);
            for (int n = 0; n < 100; n++)
                for (int p = 0; p < 2; p++)
                    capped.ApplySegment("counter/" + p + "/" + n, p, true, Fixture(100, 100), RallyAudienceState.Position(n));
            foreach (int quality in new[] { 0, 49, 50, 51, 99, 100 })
            {
                capped.ApplySegment("stageA/" + quality, 0, false, Fixture(quality, quality), null);
                capped.ApplySegment("stageB/" + quality, 1, false, Fixture(quality, quality), null);
                for (int p = 0; p < 2; p++)
                {
                    int flips = Enumerable.Range(0, 100).Count(n => capped.Choice(n) != capped.Choice(n, p));
                    Require(flips <= 10 && capped.Recipients(p) == 10, "Counter cap failed after stage replacement/tie/clamp.");
                    Require(Enumerable.Range(0, 100).All(n => capped.CounterStrength(p, n) <= 20.000001 && capped.Support(p, n) <= 100),
                        "Geometric series or support became unbounded.");
                }
            }
            var locked = capped.Lock();
            Require(!capped.ApplySegment("afterLock", 0, true, Fixture(100, 100), edge) && ReferenceEquals(locked, capped.Lock()),
                "Post-lock segment changed votes.");
        }

        var secret = typeof(MatchController).GetField("audienceState", BindingFlags.Instance | BindingFlags.NonPublic);
        Require(secret != null && secret.IsPrivate, "Secret audience exposed as public field.");
        foreach (var member in typeof(MatchController).GetProperties())
            // Task 8A intentionally publishes only the current already-counted ballots.
            if (member.GetCustomAttribute<NetworkedAttribute>() != null &&
                !(member.Name == "ReportedVotes" && member.PropertyType == typeof(ElectionReportedVotes)))
                Require(!new[] { "Balance", "Credit", "Vote", "Profile", "Seed", "Support", "Allegiance" }.Any(s => member.Name.Contains(s)), "Secret globally replicated: " + member.Name);
        var rpc = typeof(MatchController).GetMethod("RPC_OwnDonation", BindingFlags.Instance | BindingFlags.NonPublic);
        Require(rpc.GetCustomAttribute<RpcAttribute>().Sources == RpcSources.StateAuthority &&
            rpc.GetParameters()[0].GetCustomAttribute<RpcTargetAttribute>() != null, "Donation receipt RPC is not Host-only / owner-targeted.");
        Require(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/RallyCrowd.shader") != null, "Crowd shader missing.");
        Debug.Log("TASK6 CHECKS PASSED: 256 deterministic populations, exact city profiles, reactions, 6m endpoints, geometric decay, hard +10pp cap, Overall equal-weight, consistency once, donations once, private state, locked 100-voter snapshots.");
    }
    [MenuItem("Tools/Political Mayhem/Task 6/Build Windows development player")]
    public static void BuildWindows() => Build(BuildOptions.Development, "Builds/Task6/PoliticiansNeverLie.exe");
    [MenuItem("Tools/Political Mayhem/Task 6/Build Windows release player")]
    public static void BuildRelease() => Build(BuildOptions.None, "Builds/Task6Release/PoliticiansNeverLie.exe");
    public static void BuildVerification() => Build(BuildOptions.Development, "Builds/Task6Verification/PoliticiansNeverLie.exe");
    public static void BuildVisualVerification() => Build(BuildOptions.Development, "Builds/Task6VisualVerification/PoliticiansNeverLie.exe");
    private static void Build(BuildOptions options, string path)
    {
        PrepareRendering();
        RunChecks();
        bool previousTiming = PlayerSettings.enableFrameTimingStats;
        try
        {
            if (path.Contains("Verification")) PlayerSettings.enableFrameTimingStats = true;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MatchInitializationChecks.ScenePath },
                target = BuildTarget.StandaloneWindows64, locationPathName = path, options = options });
            Require(report.summary.result == BuildResult.Succeeded, "Task 6 build failed.");
        }
        finally { PlayerSettings.enableFrameTimingStats = previousTiming; }
        Debug.Log("TASK6 BUILD PASSED: " + System.IO.Path.GetFullPath(path));
    }
    public static void PrepareRendering()
    {
        const string path = "Assets/Resources/RallyCrowd.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
        // A referenced instancing material keeps the runtime instancing variant
        // in ordinary builds without changing global shader stripping settings.
        var material = new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/RallyCrowd.shader")) { enableInstancing = true };
        AssetDatabase.CreateAsset(material, path); AssetDatabase.SaveAssets();
    }
}
