using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallyCampaignChecks
{
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static RallyAIResult Fixture(int score) => new RallyAIResult(score, Enumerable.Repeat(score, 6).ToArray(),
        Enumerable.Repeat(score, 5).ToArray(), "UNIT TEST ONLY", Enumerable.Repeat("UNIT TEST ONLY", 6).ToArray(), "SIMULATED", 0, 0);
    [MenuItem("Tools/Political Mayhem/Task 7/Run checks")]
    public static void RunChecks()
    {
        RallyAudienceChecks.RunChecks();
        Require(MatchController.CitySummarySeconds == 0 && MatchController.PreparationSeconds == 5 &&
            (int)MatchPhase.RallyComplete == 7 && (int)MatchPhase.ElectionNightPending == 8, "Campaign timing/serialized phases.");
        for (int seed = 0; seed < 64; seed++)
        {
            var cities = MatchCityGenerator.Generate(new System.Random(seed));
            var progression = new RallyPoliticalProgress();
            var snapshots = new List<RallyCityVoteSnapshot>();
            var frozen = new List<int[]>();
            var expected = new double[2]; var counts = new int[2]; var initialized = new bool[2]; var credits = new int[2];
            var awards = new HashSet<string>();
            for (int city = 0; city < 3; city++)
            {
                var audience = new RallyAudienceState(cities[city], seed + city, progression, city);
                for (int player = 0; player < 2; player++)
                    Require(audience.HasOverall(player) == initialized[player] && audience.Balance(player) == credits[player] &&
                        audience.Recipients(player) == 0 && audience.CounterStrength(player, 0) == 0, "Progress lost or counter cap not reset.");
                Require(Enumerable.Range(0, 100).All(n => audience.Visual(n) == 0), "New city retained reactions.");
                for (int speech = 0; speech < MatchController.SpeechesPerCity; speech++)
                {
                    int player = speech % 2, score = (seed + city * 13 + speech * 7) % 101;
                    double oldOverall = audience.Overall(player, 0);
                    audience.ApplySegment("counter/" + speech, player, true, Fixture(100), RallyAudienceState.Position(55));
                    Require(audience.Overall(player, 0) == oldOverall, "Counter changed persistent Overall.");
                    var receipt = audience.CompleteStage(speech, player, Fixture(score));
                    expected[player] = (expected[player] * counts[player] + score) / ++counts[player];
                    initialized[player] = true; credits[player] += receipt.Earned;
                    Require(receipt.City == city && receipt.Speech == speech && receipt.Balance == credits[player] &&
                        receipt.Earned >= 0 && receipt.Earned <= 1000 && awards.Add(city + "/" + speech), "Donation identity/bounds/persistence.");
                    for (int axis = 0; axis < 6; axis++) Require(Math.Abs(audience.Overall(player, axis) - expected[player]) < 1e-8,
                        "Overall reinitialized or equal-weight precision lost between cities.");
                    Require(audience.CompleteStage(speech, player, Fixture(100)) == null, "Duplicate award.");
                }
                snapshots.Add(audience.Lock()); frozen.Add(Enumerable.Range(0, 100).Select(audience.Lock().Allegiance).ToArray());
                Require(!audience.ApplySegment("late", 0, false, Fixture(100), null), "Locked old city accepted influence.");
                var accidentalRepeat = new RallyAudienceState(cities[city], seed, progression, city);
                Require(accidentalRepeat.CompleteStage(0, 0, Fixture(100)) == null, "Repeated city awarded duplicate donation.");
                for (int earlier = 0; earlier <= city; earlier++)
                    Require(Enumerable.Range(0, 100).All(n => snapshots[earlier].Allegiance(n) == frozen[earlier][n]), "Previous votes changed.");
            }
            Require(awards.Count == 6 && snapshots.Count == 3 && snapshots.Sum(s => s.FirstVotes + s.SecondVotes) == 345000 &&
                credits.All(v => v >= 0 && v <= 3000), "Campaign conservation/history/budget bounds.");
        }
        Debug.Log("TASK7 CHECKS PASSED: Task 1-6, 64 three-city simulations, persistent equal-weight/credits, city-keyed deduplication, counter reset, immutable 345000-voter history.");
    }
    [MenuItem("Tools/Political Mayhem/Task 7/Build Windows development player")]
    public static void BuildWindows() => Build(BuildOptions.Development, "Builds/Task7/PoliticiansNeverLie.exe");
    [MenuItem("Tools/Political Mayhem/Task 7/Build Windows release player")]
    public static void BuildRelease() => Build(BuildOptions.None, "Builds/Task7Release/PoliticiansNeverLie.exe");
    public static void BuildVerification() => Build(BuildOptions.Development, "Builds/Task7Verification/PoliticiansNeverLie.exe");
    private static void Build(BuildOptions options, string path)
    {
        RallyAudienceChecks.PrepareRendering(); RunChecks();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MatchInitializationChecks.ScenePath },
            target = BuildTarget.StandaloneWindows64, locationPathName = path, options = options });
        Require(report.summary.result == BuildResult.Succeeded, "Task 7 build failed.");
        Debug.Log("TASK7 BUILD PASSED: " + System.IO.Path.GetFullPath(path));
    }
}
