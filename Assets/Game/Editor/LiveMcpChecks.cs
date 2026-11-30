using System;
using System.IO;
using UnityEngine;

public static class LiveMcpChecks
{
    public static void Verify()
    {
        FinalCleanupBuild.Verify(); WarehouseFallChecks.Verify(); RallyVoiceChecks.Verify(); OneClickBuild.Verify();
        string bridge=File.ReadAllText("Assets/Game/Scripts/Networking/LiveMcpBridge.cs");
        foreach(string forbidden in new[]{"cityVoteSnapshots","audienceState","OwnPartyCredits","OwnPhone","politicalProgress","LocalEvaluation","Transcripts","AIManager","CallToolAsync"})
            if(bridge.Contains(forbidden))throw new Exception("Private/gameplay dependency in projection: "+forbidden);
        string rpc=File.ReadAllText("Assets/Game/Scripts/Networking/MatchController.LiveMcp.cs");
        if(!rpc.Contains("info.Source")||!rpc.Contains("RpcTargets.StateAuthority")||!rpc.Contains("[RpcTarget] PlayerRef target")||rpc.Contains("playerId"))throw new Exception("MCP network identity boundary");
        if(AIManager.CriticalTimeoutSeconds!=120||MatchController.RoleTransitionSeconds!=30||RallyAudienceState.Count!=100)throw new Exception("Gameplay constant changed");
        Debug.Log("M1 UNITY PASS: complete existing deterministic regression chain, VoiceFix checks, public projection source allowlist, authenticated source/target RPC guards.");
    }
    public static void Probe(){Verify();OneClickBuild.Probe();}
}
