using Fusion;
using UnityEngine;

public partial class FusionLauncher
{
    private static string DecisionLabel(int method) => method == 1 ? "Final votes" : method == 2 ? "Runoff 50/50 score" : method == 3 ? "Campaign stage average" : "Draw";
    private void DrawFinalElectionCard()
    {
        var result = match.ElectionResults[match.ElectionCityIndex];
        Card(HudContent);
        GUILayout.Label("ELECTION NIGHT / FINAL POST-SPENDING VOTES", blueCaption);
        GUILayout.Label(CityLabel(match.ElectionCityIndex) + " / " + result.Population.ToString("N0") + " voters", heading);
        GUILayout.Space(8);
        DrawCandidateCount(PlayerLabel(match.PlayerOne), result.FinalFirst, result.Population, blueCaption);
        DrawCandidateCount(PlayerLabel(match.PlayerTwo), result.FinalSecond, result.Population, greenCaption);
        int delta = result.FinalFirst - result.BeforeFirst;
        GUILayout.Label("Before: " + result.BeforeFirst.ToString("N0") + " / " + (result.Population - result.BeforeFirst).ToString("N0") +
            "   |   Net change: " + delta.ToString("+0;-0;0") + " / " + (-delta).ToString("+0;-0;0") + " votes. Private purchases remain hidden.", muted);
        GUILayout.Space(8);
        if (match.IsRunoff)
        {
            GUILayout.Label("EXACT TIE / SEPARATE 30-SECOND RUNOFF SPEECHES", goldCaption);
            GUILayout.Label(FittedContent("Speaking " + (match.RunoffOrdinal + 1) + "/2: " + PlayerLabel(match.RunoffSpeaker), caption, 880), caption);
            GUILayout.Label(match.Phase == MatchPhase.RunoffSpeech ? "Wait for MIC LIVE, then speak. The other microphone stays inactive." : "Konuşma değerlendiriliyor. Tamamlanamayan değerlendirmeye puan verilmez.", muted);
        }
        else
        {
            GUILayout.Label(FittedContent("City winner: " + PlayerLabel(result.Winner), greenCaption, 880), greenCaption);
            GUILayout.Label("Decision: " + DecisionLabel(result.Method) + (result.FinalFirst == result.FinalSecond ? " (ballot totals remain tied)" : ""), muted);
        }
        if (result.FinalFirst == result.FinalSecond)
            GUILayout.Label("Runoff scores: " + RunoffScoreLabel(result.FirstRunoff, result.FirstRunoffStatus) + " / " + RunoffScoreLabel(result.SecondRunoff, result.SecondRunoffStatus) + "   |   50% quality + 50% city compatibility", muted);
        GUILayout.Label("CITIES WON: " + match.FirstCitiesWon + " / " + match.SecondCitiesWon + "   (city wins decide the election)", caption);
        GUILayout.Space(8);
        for (int i = 0; i < 5; i++)
        {
            var row = match.ElectionResults[i];
            string value = !row.Revealed ? "Not revealed" : row.Winner == PlayerRef.None ? "Runoff in progress" :
                PlayerLabel(row.Winner) + " wins / " + row.FinalFirst.ToString("N0") + " : " + row.FinalSecond.ToString("N0");
            GUILayout.Label(FittedContent((i + 1) + ". " + CityLabel(i) + " — " + value, muted, 885), muted);
        }
        GUILayout.Space(6);
        if (match.Phase == MatchPhase.ElectionNightComplete)
            GUILayout.Label(FittedContent("Election complete — " + PlayerLabel(match.ElectionWinner) + " wins. Victory celebration begins shortly.", greenCaption, 885), greenCaption);
        else if (match.Phase == MatchPhase.CityResultDisplay)
            GUILayout.Label(match.FinalizedElectionCities == 5 ? "All five winners locked. Election completes after this display." : "Next city count starts automatically after the timer.", muted);
        GUILayout.EndArea();
    }
    private static string RunoffScoreLabel(int score, int status) => score >= 0 ? (score / 200.0).ToString("F3") + "/100" : status == 0 ? "pending" : status == 3 ? "timeout / no score" : status == 4 ? "no transcript" : "failed / no score";
}
