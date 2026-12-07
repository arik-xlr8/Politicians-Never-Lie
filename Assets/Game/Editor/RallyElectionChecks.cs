using System;
using System.Linq;
using System.Reflection;
using Fusion;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallyElectionChecks
{
    static void Require(bool ok, string reason) { if (!ok) throw new Exception(reason); }
    public static void RunChecks()
    {
        RallyFinalUIColorChecks.RunChecks();
        Require(MatchController.ElectionCountingSeconds == 30 && MatchController.RoleTransitionSeconds == 0 && AIManager.CriticalTimeoutSeconds == 120, "Gameplay timing changed");
        var cities = MatchCityGenerator.Generate(new System.Random(808));
        long samples = 0; bool reversal = false;
        foreach (var city in cities)
        foreach (int first in new[] { 0, 1, 20, 49, 50, 51, 80, 99, 100 })
        foreach (int seed in Enumerable.Range(0, 16))
        {
            var choices = Enumerable.Range(0, 100).Select(i => i < first ? 0 : 1).ToArray();
            var saved = new RallyCityVoteSnapshot(city.CityId, city.Voters, first, choices);
            var plan = new ElectionCountPlan(saved, seed); var repeat = new ElectionCountPlan(saved, seed);
            var previous = default(ElectionReportedVotes); int lead = 0;
            const int start = 17000, duration = 30 * 64;
            Require(plan.AtTick(start - 10, start, duration).Counted == 0, "Count before start");
            for (int tick = 0; tick <= duration; tick++)
            {
                var value = plan.AtTick(start + tick, start, duration); var same = repeat.AtTick(start + tick, start, duration);
                Require(value.Counted == value.First + value.Second && value.Counted <= city.Voters && value.First >= previous.First && value.Second >= previous.Second, "Impossible/nonmonotonic count");
                Require(value.First <= saved.FirstVotes && value.Second <= saved.SecondVotes, "Invented ballots");
                Require(value.Counted == (long)city.Voters * tick / duration && value.First == same.First && value.Second == same.Second, "Nondeterministic/time drift");
                if (tick < duration) Require(value.Counted < city.Voters, "Early full reveal");
                int next = Math.Sign(value.First - value.Second); if (lead != 0 && next != 0 && lead != next) reversal = true; if (next != 0) lead = next;
                previous = value; samples++;
            }
            Require(previous.First == saved.FirstVotes && previous.Second == saved.SecondVotes && previous.Counted == city.Voters, "Wrong locked final");
            Require(plan.AtTick(start + duration + 10000, start, duration).First == saved.FirstVotes, "Late count drift");
            Require(Enumerable.Range(0, 100).All(i => saved.Allegiance(i) == choices[i]), "Snapshot mutated");
            var wrap = plan.AtTick(unchecked(int.MaxValue - 100 + duration), int.MaxValue - 100, duration);
            Require(wrap.Counted == city.Voters, "Tick wrap");
        }
        Require(reversal, "Fixture did not exercise lead reversals");
        foreach (int badPopulation in new[] {0, -100, 101})
        {
            bool rejected = false;
            try { _ = new ElectionCountPlan(new RallyCityVoteSnapshot(0,badPopulation,50,Enumerable.Range(0,100).Select(i=>i<50?0:1).ToArray()),0); }
            catch (ArgumentException) { rejected = true; }
            Require(rejected,"Malformed population accepted");
        }
        bool mismatch = false;
        try { _ = new ElectionCountPlan(new RallyCityVoteSnapshot(0,10000,50,new int[100]),0); } catch (ArgumentException) { mismatch = true; }
        Require(mismatch,"Malformed locked totals accepted");
        var fields = typeof(ElectionReportedVotes).GetFields();
        Require(fields.Length == 3 && fields.All(f => f.FieldType == typeof(int)),"Unexpected public election data");
        foreach (var field in typeof(MatchController).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
            if (field.FieldType == typeof(ElectionCountPlan) || field.Name == "cityVoteSnapshots") Require(field.IsPrivate, "Private election data exposed");
        Require(!typeof(MatchController).GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Any(m=>m.Name.Contains("Election") && m.Name!="RPC_SkipElection" && Attribute.IsDefined(m,typeof(RpcAttribute))),"Client election mutation RPC");
        Require(!FusionLauncher.ShowLoadingBackground(false,true,MatchPhase.ElectionCounting,true) && !FusionLauncher.ShowLoadingBackground(false,true,MatchPhase.PhoneSpendingPending,true),"Loading image during election");
        foreach (var size in new[] {new Vector2Int(1920,1080),new Vector2Int(1366,768)})
        {
            float scale=FusionLauncher.HudScale(size.x,size.y);
            Require(FusionLauncher.HudContent.xMax*scale<=size.x && FusionLauncher.HudFooter.yMax*scale<=size.y && FusionLauncher.HudContent.x>FusionLauncher.HudCityProfile.xMax,"Election layout containment");
        }
        Debug.Log("TASK8A MODEL CHECKS PASSED: "+samples+" tick samples; three populations x nine distributions x 16 seeds; conservation/monotonicity/determinism/lead reversals/30s exact final/tick wrap/snapshot immutability/malformed rejection/public-only schema/1280 canvas at both resolutions. Prior Task1-7.5 checks passed.");
    }
    public static void BuildVerification() => Build(BuildOptions.Development, "Task8AVerification", true);
    public static void BuildReleaseVerification() => Build(BuildOptions.None, "Task8AReleaseVerification", true);
    public static void BuildDeliverables() { Build(BuildOptions.Development, "Task8A", false); Build(BuildOptions.None, "Task8ARelease", false); }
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
            Require(report.summary.result == BuildResult.Succeeded, "Task 8A build failed.");
            System.IO.File.WriteAllText("Builds/" + folder + "/BUILD_INFO.txt", "Politicians Never Lie\nVersion: " + RallyBuildInfo.Version +
                "\nConfiguration: " + ((options & BuildOptions.Development) != 0 ? "Development" : "Release") +
                "\nUnity: " + Application.unityVersion + "\nBuilt UTC: " + DateTime.UtcNow.ToString("O") +
                "\nInter-speech review: 30 seconds; final slot goes directly to city summary.\nCritical AI: 120 seconds including queue; atomic invalidation.\nTemporary drivers: " + (probes ? "YES - TEST ONLY" : "none") + "\n");
            Debug.Log("TASK8A BUILD PASSED: " + folder + " seconds=" + report.summary.totalTime.TotalSeconds);
        }
        finally { PlayerSettings.enableFrameTimingStats = timing; PlayerSettings.bundleVersion = version; }
    }
}
