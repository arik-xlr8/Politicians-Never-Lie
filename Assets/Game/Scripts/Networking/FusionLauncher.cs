
using System;
using System.Linq;
using Fusion;
using UnityEngine;

public class FusionLauncher : MonoBehaviour
{
    private NetworkRunner runner;

    private string roomName = "PoliticalRoom01";
    private string status = "Not connected";
    private bool connecting = false;

    private async void StartConnection(GameMode mode)
    {
        if (connecting || runner != null)
            return;

        connecting = true;
        status = "Connecting...";

        runner = gameObject.AddComponent<NetworkRunner>();
        runner.ProvideInput = true;

        try
        {
            var result = await runner.StartGame(new StartGameArgs
            {
                GameMode = mode,
                SessionName = roomName,
                PlayerCount = 2,
                SceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>()
            });

            if (result.Ok)
            {
                status = "Connected: " + mode;
                Debug.Log("Photon connection successful!");
            }
            else
            {
                status = "Connection failed: " + result.ShutdownReason;
                Debug.LogError(status);

                Destroy(runner);
                runner = null;
            }
        }
        catch (Exception ex)
        {
            status = "Error: " + ex.Message;
            Debug.LogException(ex);

            if (runner != null)
            {
                Destroy(runner);
                runner = null;
            }
        }
        finally
        {
            connecting = false;
        }
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(
            new Rect(20, 20, 350, 230),
            GUI.skin.box
        );

        GUILayout.Label("POLITICIANS NEVER LIE");
        GUILayout.Label("Photon Fusion 2 - Multiplayer Test");

        GUILayout.Space(10);

        roomName = GUILayout.TextField(roomName);

        GUI.enabled = !connecting && runner == null;

        if (GUILayout.Button("CREATE ROOM (HOST)", GUILayout.Height(35)))
        {
            StartConnection(GameMode.Host);
        }

        if (GUILayout.Button("JOIN ROOM (CLIENT)", GUILayout.Height(35)))
        {
            StartConnection(GameMode.Client);
        }

        GUI.enabled = true;

        GUILayout.Space(10);

        GUILayout.Label("Status: " + status);

        if (runner != null && runner.IsRunning)
        {
            int playerCount = runner.ActivePlayers.Count();
            GUILayout.Label("Players: " + playerCount + "/2");
        }

        GUILayout.EndArea();
    }
}
