using System;
using System.Linq;
using Fusion;
using UnityEngine;

public partial class FusionLauncher
{
    private RallyWarehouse warehouse;
    // Only already-public, finalized results survive disposal of the network session.
    private CompletedMatchView completedMatch;
    private bool returningToMenu;
    private sealed class CompletedMatchView
    {
        public string Winner, Loser, First, Second;
        public int FirstWins, SecondWins;
        public string[] Cities;
    }
    public void EnsureWarehouse() { if (warehouse == null) warehouse = new GameObject("Warehouse theatre").AddComponent<RallyWarehouse>(); }
    private void UpdateWarehousePresentation()
    {
        if (match == null || !match.IsUsable) return;
        if (match.InWarehouse) { EnsureWarehouse(); warehouse.Present(match,localPlayer?.ViewCamera); }
        CaptureCompletedMatch();
    }
    private void CaptureCompletedMatch()
    {
        if (completedMatch != null || match == null || !match.IsUsable || match.Phase != MatchPhase.MatchComplete) return;
        var loser = match.ElectionWinner == match.PlayerOne ? match.PlayerTwo : match.PlayerOne;
        completedMatch = new CompletedMatchView {
            Winner=PlayerLabel(match.ElectionWinner), Loser=PlayerLabel(loser), First=PlayerLabel(match.PlayerOne), Second=PlayerLabel(match.PlayerTwo),
            FirstWins=match.FirstCitiesWon,SecondWins=match.SecondCitiesWon,
            Cities=Enumerable.Range(0,5).Select(i => (i+1)+". "+CityLabel(i)+" / "+PlayerLabel(match.ElectionResults[i].Winner)+" wins / "+
                match.ElectionResults[i].FinalFirst.ToString("N0")+" : "+match.ElectionResults[i].FinalSecond.ToString("N0")).ToArray()
        };
        SelectPanel(RallyHudPanel.None); balconyVoice?.StopVoice(); rallyMicrophone?.StopCaptureAndDiscard();
        match.AcknowledgeMatchComplete();
    }
    private bool HandleWarehouseKey()
    {
        if (match == null || !match.InWarehouse) return false;
        if (gameplayCaptured && Time.frameCount > uiToggleFrame && selectedPanel == RallyHudPanel.None && !showDebug && !showAITools &&
            match.CanActivateWarehouse(runner.LocalPlayer)) match.ActivateLocalWarehouse();
        return true;
    }
    private string WarehousePrompt() => match.Phase == MatchPhase.WarehouseAction ? "Scripted theatre / no combat / no change to results" :
        runner.LocalPlayer != match.ElectionWinner ? "Observe the finale / Mouse: look / Tab: results" :
        match.CanActivateWarehouse(runner.LocalPlayer) ? "E: Activate prop pistol / one theatrical finale" : "Approach the marked prop pistol / E to activate / Tab: FPS or results";
    private void DrawWarehouseCard()
    {
        Card(HudContent);
        GUILayout.Label("WAREHOUSE THEATRE", blueCaption);
        GUILayout.Label(FittedContent("Winner: "+PlayerLabel(match.ElectionWinner),heading,880),heading);
        GUILayout.Label(WarehousePrompt(),caption); GUILayout.Space(14);
        GUILayout.Label(match.Phase==MatchPhase.WarehouseAction ? "BANG! Cut! Everybody go home. A fictional, non-graphic stage gag." :
            "Tab returns to the room. The winner approaches the prop and presses E. The observer can look around but cannot move or activate it.");
        GUILayout.Label("No combat, additional scoring or changes to the election. The finale continues automatically if the prop is not activated.",muted);
        GUILayout.EndArea();
    }
    private void DrawWarehouseFade()
    {
        if (match == null || !match.IsUsable || match.Phase != MatchPhase.WarehouseAction) return;
        float elapsed=(match.Runner.Tick.Raw-match.WarehouseActionTick)/(float)match.Runner.TickRate;
        if (elapsed < 3) return;
        var previous=GUI.color; GUI.color=new Color(0,0,0,Mathf.Clamp01((elapsed-3)/2));
        GUI.DrawTexture(new Rect(0,0,HudWidth,HudHeight),Texture2D.whiteTexture);GUI.color=previous;
        var style=new GUIStyle(heading){alignment=TextAnchor.MiddleCenter,normal={textColor=Color.white}};
        GUI.Label(new Rect(120,300,1040,120),"CUT! EVERYBODY GO HOME.\nThe election result is final.",style);
    }
    private void DrawCompletedMatch()
    {
        Card(new Rect(200,70,880,580));
        GUILayout.Label("MATCH COMPLETE",greenCaption);
        GUILayout.Label(FittedContent("Winner: "+completedMatch.Winner,heading,830),heading);
        GUILayout.Label(FittedContent("Runner-up: "+completedMatch.Loser,caption,830),caption);
        GUILayout.Space(12);
        GUILayout.Label(FittedContent(completedMatch.First+"  "+completedMatch.FirstWins+" cities / "+completedMatch.Second+"  "+completedMatch.SecondWins+" cities",greenCaption,830),greenCaption);
        GUILayout.Space(18);
        foreach(var city in completedMatch.Cities) { GUILayout.Label(FittedContent(city,caption,830),caption);GUILayout.Space(12); }
        GUILayout.Space(16);GUILayout.Label("Five finalized city results. The match has concluded.",muted);
        bool canReturn=runner==null || !runner.IsRunning || (match!=null && match.CanReturnFromComplete);
        if(!canReturn)GUILayout.Label("Synchronizing the completed result with the other player...",muted);
        if(ActionButton(returningToMenu?"Returning...":"Return to main menu","return-menu",!stopping && canReturn))ReturnToMainMenu();
        GUILayout.EndArea();
    }
    private async void ReturnToMainMenu()
    {
        CaptureCompletedMatch();
        if (completedMatch == null || stopping || (runner != null && runner.IsRunning && (match == null || !match.CanReturnFromComplete))) return;
        stopping = returningToMenu = true;
        var departing=runner;
        CleanupRallyPresentation();
        try { if(departing!=null) await departing.Shutdown(); }
        catch(Exception ex) { Debug.LogWarning("Completed-session shutdown: "+ex.Message); }
        finally
        {
            if(departing!=null) { departing.RemoveCallbacks(this); Destroy(departing.gameObject); }
            if(runner==departing)runner=null;
            match=null;completedMatch=null;sessionConnected=locallyCancelled=connecting=false;
            stopping=returningToMenu=false;error=null;status="Not connected";
            SelectPanel(RallyHudPanel.None);historyCity=-1;historyOrdinal=0;historyCounter=false;uiPhase=null;
        }
    }
}
