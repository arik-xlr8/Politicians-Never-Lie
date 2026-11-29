using UnityEngine;

public partial class FusionLauncher
{
    private RallyElectionRoom electionRoom;
    private int DisplayedCityIndex => match.InElectionRoom ? match.ElectionCityIndex : match.CurrentCityIndex;
    public void EnsureElectionRoom()
    {
        if (electionRoom == null) electionRoom = new GameObject("Election night room").AddComponent<RallyElectionRoom>();
    }
    private void DrawElectionCard()
    {
        if (match.ElectionResults[match.ElectionCityIndex].Revealed) { DrawFinalElectionCard(); return; }
        var votes = match.ReportedVotes;
        int population = match.Cities[match.ElectionCityIndex].Voters;
        bool complete = match.Phase != MatchPhase.ElectionCounting;
        Card(HudContent);
        GUILayout.Label("ELECTION NIGHT / PRE-SPENDING COUNT", blueCaption);
        GUILayout.Label(CityLabel(match.ElectionCityIndex) + " / " + population.ToString("N0") + " voters", heading);
        GUILayout.Space(10);
        GUILayout.Label(complete ? (match.Phase == MatchPhase.CityResultPending ? "Decisions locked / result pending" : "Private phone spending / 15 seconds") : "Counting locked campaign ballots...", complete ? greenCaption : goldCaption);
        GUILayout.Label(votes.Counted.ToString("N0") + " / " + population.ToString("N0") + " counted  (" + (100.0 * votes.Counted / population).ToString("F1") + "%)");
        var bar = GUILayoutUtility.GetRect(0, 18, GUILayout.ExpandWidth(true));
        Color old = GUI.color;
        GUI.color = SecondaryPanel; GUI.DrawTexture(bar, Texture2D.whiteTexture);
        bar.width *= (float)votes.Counted / population;
        GUI.color = CityBlue; GUI.DrawTexture(bar, Texture2D.whiteTexture); GUI.color = old;
        GUILayout.Space(16);
        DrawCandidateCount(PlayerLabel(match.PlayerOne), votes.First, votes.Counted, blueCaption);
        GUILayout.Space(10);
        DrawCandidateCount(PlayerLabel(match.PlayerTwo), votes.Second, votes.Counted, greenCaption);
        GUILayout.Space(18);
        GUILayout.Label("CAMPAIGN COUNT ORDER", caption);
        GUILayout.BeginHorizontal();
        for (int i = 0; i < MatchCityGenerator.CityCount; i++)
        {
            GUILayout.BeginVertical(GUILayout.Width(170));
            GUILayout.Label((i + 1) + ". " + CityLabel(i), i == match.ElectionCityIndex ? blueCaption : muted);
            GUILayout.Label(match.ElectionResults[i].Winner != Fusion.PlayerRef.None ? PlayerLabel(match.ElectionResults[i].Winner) : i == match.ElectionCityIndex ? (complete ? (match.Phase == MatchPhase.CityResultPending ? "Result pending" : "Phone phase") : "Counting") : "Not revealed", muted);
            GUILayout.EndVertical();
        }
        GUILayout.EndHorizontal(); GUILayout.Space(14);
        GUILayout.Label(complete ? (match.Phase == MatchPhase.CityResultPending ? "Spending is locked. Only the pre-spending count is shown; adjusted results have not been revealed. No winner declared." : PhonePrompt() + " Only the pre-spending count is shown. Phone use can be a bluff.") :
            "Percentages refer to reported votes. The full locked pre-spending totals are revealed at 30 seconds.", muted);
        GUILayout.EndArea();
    }
    private void DrawCandidateCount(string name, int votes, int counted, GUIStyle style)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(name, style, GUILayout.Width(430));
        GUILayout.Label(votes.ToString("N0") + " votes", GUILayout.Width(215));
        GUILayout.Label(counted > 0 ? (100.0 * votes / counted).ToString("F2") + "% reported" : "\u2014 / no votes counted", GUILayout.Width(220));
        GUILayout.EndHorizontal();
    }
}
