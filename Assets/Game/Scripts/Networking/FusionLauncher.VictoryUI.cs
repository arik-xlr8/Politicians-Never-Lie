using UnityEngine;

public partial class FusionLauncher
{
    private void DrawVictoryCard()
    {
        Card(HudContent);
        GUILayout.Label("MATCH VICTORY / FIVE FINALIZED CITIES",blueCaption);
        GUILayout.Label(FittedContent("Winner: " + PlayerLabel(match.ElectionWinner),heading,880),heading);
        var loser=match.ElectionWinner==match.PlayerOne?match.PlayerTwo:match.PlayerOne;
        GUILayout.Label(FittedContent("Runner-up: " + PlayerLabel(loser),caption,880),caption);
        GUILayout.Space(8);
        GUILayout.Label(FittedContent(PlayerLabel(match.PlayerOne)+"  "+match.FirstCitiesWon+" cities   /   "+PlayerLabel(match.PlayerTwo)+"  "+match.SecondCitiesWon+" cities",greenCaption,880),greenCaption);
        GUILayout.Label("City wins decide the match. Popular votes do not override this result.",muted);
        GUILayout.Space(12);
        for(int i=0;i<5;i++)
        {
            var r=match.ElectionResults[i];
            GUILayout.Label(FittedContent((i+1)+". "+CityLabel(i)+"  /  "+PlayerLabel(r.Winner)+" wins  /  "+r.FinalFirst.ToString("N0")+" : "+r.FinalSecond.ToString("N0"),caption,880),caption);
            GUILayout.Space(5);
        }
        GUILayout.Space(12);
        GUILayout.Label(match.Phase==MatchPhase.VictoryAnnouncement?"Moving to the victory balcony after the countdown.":
            match.Phase==MatchPhase.BalconySpeech?"The winner has up to 60 seconds. Wait for MIC LIVE. Tab returns to the balcony view.":
            "Balcony speech complete. Moving to the warehouse theatre.",muted);
        GUILayout.Label("The audience celebrates regardless of the speech. No scoring, donations or vote changes.",muted);
        GUILayout.EndArea();
    }
}
