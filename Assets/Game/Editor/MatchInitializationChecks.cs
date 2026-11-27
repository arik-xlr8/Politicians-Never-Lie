using System;
using System.Linq;
using Fusion;
using Fusion.Editor;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class MatchInitializationChecks
{
    public const string PrefabPath = "Assets/Game/Prefabs/MatchController.prefab";
    public const string ScenePath = "Assets/Game/Scenes/MainMenu.unity";

    [MenuItem("Tools/Political Mayhem/Task 1/Run checks")]
    public static void RunChecks()
    {
        for (int seed = 0; seed < 256; seed++)
        {
            var cities = MatchCityGenerator.Generate(new System.Random(seed));
            Require(cities.Length == 5 && cities.Select(c => c.CityId).Distinct().Count() == 5,
                "City order must be a permutation of all five cities.");
            foreach (var city in cities)
            {
                Require(city.Voters == MatchCityGenerator.Population(city.CityId), "Population changed.");
                int[] percentages = { city.Communism, city.Capitalism, city.Liberalism,
                    city.Socialism, city.Democrat, city.Fascist };
                Require(percentages.All(p => p >= 0 && p <= 100) && percentages.Sum() == 100,
                    "Invalid ideological distribution.");
            }
        }
        var prefab = AssetDatabase.LoadAssetAtPath<NetworkObject>(PrefabPath);
        Require(prefab != null && prefab.GetComponent<MatchController>() != null, "Match prefab missing.");
        Require(prefab.NetworkedBehaviours.Count(behaviour => behaviour is MatchController) == 1,
            "Match prefab must be baked with exactly one MatchController.");
        Require(NetworkProjectConfig.Global.PrefabTable.GetId(
            NetworkObjectGuid.Parse(AssetDatabase.AssetPathToGUID(PrefabPath))).IsValid,
            "Match prefab must be registered in Fusion's prefab table.");
        Require(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == ScenePath), "MainMenu is not in build scenes.");
        Require(MatchController.LobbyCountdownSeconds == 5 && MatchController.PreparationSeconds == 15,
            "Approved phase durations changed.");
        Debug.Log("TASK1 CHECKS PASSED: 256 city orders / 1280 distributions, fixed populations, prefab baking/registration, build scene, durations.");
    }

    [MenuItem("Tools/Political Mayhem/Task 1/Build Windows verification player")]
    public static void BuildWindows()
    {
        RunChecks();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Builds/Task1/PoliticiansNeverLie.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development
        });
        Require(report.summary.result == BuildResult.Succeeded, "Task 1 player build failed.");
        Debug.Log("TASK1 BUILD PASSED: " + report.summary.outputPath);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
