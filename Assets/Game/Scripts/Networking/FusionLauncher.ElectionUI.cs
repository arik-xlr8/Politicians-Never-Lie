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
        GUILayout.Label("SEÇİM GECESİ · İLK SAYIM", blueCaption);
        GUILayout.Label(CityLabel(match.ElectionCityIndex) + " / " + population.ToString("N0") + " seçmen", heading);
        GUILayout.Space(10);
        GUILayout.Label(complete ? (match.Phase == MatchPhase.CityResultPending ? "Kararlar kilitlendi · Sonuç bekleniyor" : "Özel telefon görüşmesi · 15 saniye") : "Sandıklar sayılıyor...", complete ? greenCaption : goldCaption);
        GUILayout.Label(votes.Counted.ToString("N0") + " / " + population.ToString("N0") + " oy sayıldı  (" + (100.0 * votes.Counted / population).ToString("F1") + "%)");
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
        GUILayout.Label("SAYIM SIRASI", caption);
        GUILayout.BeginHorizontal();
        for (int i = 0; i < MatchCityGenerator.CityCount; i++)
        {
            GUILayout.BeginVertical(GUILayout.Width(170));
            GUILayout.Label((i + 1) + ". " + CityLabel(i), i == match.ElectionCityIndex ? blueCaption : muted);
            GUILayout.Label(match.ElectionResults[i].Winner != Fusion.PlayerRef.None ? PlayerLabel(match.ElectionResults[i].Winner) : i == match.ElectionCityIndex ? (complete ? (match.Phase == MatchPhase.CityResultPending ? "Sonuç bekleniyor" : "Telefon görüşmesi") : "Sayılıyor") : "Açıklanmadı", muted);
            GUILayout.EndVertical();
        }
        GUILayout.EndHorizontal(); GUILayout.Space(14);
        GUILayout.Label(complete ? (match.Phase == MatchPhase.CityResultPending ? "Kararlar kilitlendi. Ekranda ilk sayım var; kesin sonuç ve kazanan henüz açıklanmadı." : PhonePrompt() + " Ekranda ilk sayım var. Telefon kullanımı blöf olabilir.") :
            "Yüzdeler sayılan oylara aittir. İlk sayım 30 saniyede tamamlanır.", muted);
        GUILayout.EndArea();
    }
    private void DrawCandidateCount(string name, int votes, int counted, GUIStyle style)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(name, style, GUILayout.Width(430));
        GUILayout.Label(votes.ToString("N0") + " oy", GUILayout.Width(215));
        GUILayout.Label(counted > 0 ? (100.0 * votes / counted).ToString("F2") + "% sayılan oy" : "\u2014 · Henüz oy sayılmadı", GUILayout.Width(220));
        GUILayout.EndHorizontal();
    }
}
