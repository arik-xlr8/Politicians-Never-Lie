using Fusion;
using UnityEngine;

public struct RallyPlayerInput : INetworkInput
{
    public Vector2 Move;
    public Vector2 LookDelta;
    public NetworkBool GameplayActive;
    public int SpeechStartTick;
}
