using System;
using System.Linq;
using Fusion;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallyPrototypeChecks
{
    public const string PlayerPath = "Assets/Game/Prefabs/RallyPlayer.prefab";
    public const string ArenaPath = "Assets/Game/Prefabs/PrototypeRallyArena.prefab";

    [MenuItem("Tools/Political Mayhem/Task 2/Run checks")]
    public static void RunChecks()
    {
        MatchInitializationChecks.RunChecks();
        var player = AssetDatabase.LoadAssetAtPath<NetworkObject>(PlayerPath);
        Require(player != null, "Player prefab is missing.");
        Require(player.GetComponent<NetworkCharacterController>() != null &&
            player.GetComponent<CharacterController>() != null, "Player must use Fusion's CharacterController.");
        Require(player.GetComponent<NetworkTransform>() == null, "Do not add a second transform synchronizer.");
        Require(player.NetworkedBehaviours.Length == 2 &&
            player.NetworkedBehaviours.Count(b => b is RallyPlayer) == 1 &&
            player.NetworkedBehaviours.Count(b => b is NetworkCharacterController) == 1, "Player prefab is not baked correctly.");
        Require(NetworkProjectConfig.Global.PrefabTable.GetId(
            NetworkObjectGuid.Parse(AssetDatabase.AssetPathToGUID(PlayerPath))).IsValid, "Player prefab is not registered.");
        Require(player.GetComponentsInChildren<Camera>(true).Length == 1 &&
            !player.GetComponentInChildren<Camera>(true).enabled, "Player camera must be disabled until locally owned.");
        Require(player.GetComponentsInChildren<AudioListener>(true).Length == 1 &&
            !player.GetComponentInChildren<AudioListener>(true).enabled, "Player audio must be disabled until locally owned.");
        Require(player.GetComponentsInChildren<Renderer>(true).Length > 0, "Remote avatar is not visible.");
        var match = AssetDatabase.LoadAssetAtPath<NetworkObject>(MatchInitializationChecks.PrefabPath);
        Require(match.NetworkedBehaviours.Count(b => b is RallyPlayerSpawner) == 1, "Match needs exactly one player spawner.");
        var spawner = new SerializedObject(match.GetComponent<RallyPlayerSpawner>());
        Require(spawner.FindProperty("playerPrefab").objectReferenceValue == player, "Spawner has no player prefab reference.");
        var arena = AssetDatabase.LoadAssetAtPath<RallyArena>(ArenaPath);
        Require(arena != null && arena.StageSpawn != null && arena.AudienceSpawn != null, "Arena spawn points missing.");
        Require(arena.GetComponentsInChildren<Collider>(true).Length >= 8, "Arena barriers or ground missing.");
        Require(arena.GetComponentsInChildren<NetworkRunner>(true).Length == 0 &&
            player.GetComponentsInChildren<NetworkRunner>(true).Length == 0, "Prefabs must not create runners.");
        Require(RallyArena.ConstrainPosition(RallyRole.Speaker, arena.StageSpawn.position) == arena.StageSpawn.position,
            "Stage spawn is outside its bounds.");
        Require(RallyArena.ConstrainPosition(RallyRole.Audience, arena.AudienceSpawn.position) == arena.AudienceSpawn.position,
            "Audience spawn is outside its bounds.");
        var stageEdge = RallyArena.ConstrainPosition(RallyRole.Speaker, new Vector3(100, -100, -100));
        var audienceEdge = RallyArena.ConstrainPosition(RallyRole.Audience, new Vector3(-100, 100, 100));
        Require(stageEdge.x <= 5.7f && stageEdge.z >= 5.3f && stageEdge.y >= 1,
            "Stage recovery must keep the speaker on stage.");
        Require(audienceEdge.x >= -11.6f && audienceEdge.z <= 4.1f && audienceEdge.y <= 0.5f,
            "Audience recovery must keep the player out of the stage.");
        Debug.Log("TASK2 CHECKS PASSED: Task 1 checks, movement components, baked player registration, spawner wiring, cameras/audio, arena colliders/spawns, role bounds.");
    }

    [MenuItem("Tools/Political Mayhem/Task 2/Build Windows verification player")]
    public static void BuildWindows()
    {
        RunChecks();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { MatchInitializationChecks.ScenePath },
            locationPathName = "Builds/Task2/PoliticiansNeverLie.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development
        });
        Require(report.summary.result == BuildResult.Succeeded, "Task 2 build failed.");
        Debug.Log("TASK2 BUILD PASSED: " + report.summary.outputPath);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
