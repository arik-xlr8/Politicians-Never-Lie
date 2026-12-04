using Fusion;
using UnityEngine;

public partial class FusionLauncher
{
    private static string DecisionLabel(int method) => method == 1 ? "Kesin oylar" : method == 2 ? "Eşitlik konuşması · 50/50 puan" : method == 3 ? "Kampanya konuşma ortalaması" : "Kura";
    private void DrawFinalElectionCard()
    {
        var result = match.ElectionResults[match.ElectionCityIndex];
        Card(HudContent);
        GUILayout.Label("SEÇİM GECESİ · KESİN SONUÇLAR", blueCaption);
        GUILayout.Label(CityLabel(match.ElectionCityIndex) + " / " + result.Population.ToString("N0") + " seçmen", heading);
        GUILayout.Space(8);
        DrawCandidateCount(PlayerLabel(match.PlayerOne), result.FinalFirst, result.Population, blueCaption);
        DrawCandidateCount(PlayerLabel(match.PlayerTwo), result.FinalSecond, result.Population, greenCaption);
        int delta = result.FinalFirst - result.BeforeFirst;
        GUILayout.Label("İlk sayım: " + result.BeforeFirst.ToString("N0") + " / " + (result.Population - result.BeforeFirst).ToString("N0") +
            "   ·   Net değişim: " + delta.ToString("+0;-0;0") + " / " + (-delta).ToString("+0;-0;0") + " oy. Özel satın almalar gizli kalır.", muted);
        GUILayout.Space(8);
        if (match.IsRunoff)
        {
            GUILayout.Label("EŞİTLİK · 30 SANİYELİK EK KONUŞMALAR", goldCaption);
            GUILayout.Label(FittedContent("Konuşan " + (match.RunoffOrdinal + 1) + "/2: " + PlayerLabel(match.RunoffSpeaker), caption, 880), caption);
            GUILayout.Label(match.Phase == MatchPhase.RunoffSpeech ? "Mikrofonun açılmasını bekle. Diğer oyuncunun kayıt mikrofonu kapalı kalır." : "Konuşma değerlendiriliyor. Tamamlanamayan değerlendirmeye puan verilmez.", muted);
        }
        else
        {
            GUILayout.Label(FittedContent("Şehir kazananı: " + PlayerLabel(result.Winner), greenCaption, 880), greenCaption);
            GUILayout.Label("Karar: " + DecisionLabel(result.Method) + (result.FinalFirst == result.FinalSecond ? " (oylar eşit kaldı)" : ""), muted);
        }
        if (result.FinalFirst == result.FinalSecond)
            GUILayout.Label("Eşitlik puanları: " + RunoffScoreLabel(result.FirstRunoff, result.FirstRunoffStatus) + " / " + RunoffScoreLabel(result.SecondRunoff, result.SecondRunoffStatus) + "   ·   %50 kalite + %50 şehir uyumu", muted);
        GUILayout.Label("KAZANILAN ŞEHİR: " + match.FirstCitiesWon + " / " + match.SecondCitiesWon + "   (seçimi kazanılan şehir sayısı belirler)", caption);
        GUILayout.Space(8);
        for (int i = 0; i < MatchCityGenerator.CityCount; i++)
        {
            var row = match.ElectionResults[i];
            string value = !row.Revealed ? "Açıklanmadı" : row.Winner == PlayerRef.None ? "Eşitlik çözülüyor" :
                PlayerLabel(row.Winner) + " kazandı · " + row.FinalFirst.ToString("N0") + " : " + row.FinalSecond.ToString("N0");
            GUILayout.Label(FittedContent((i + 1) + ". " + CityLabel(i) + " — " + value, muted, 885), muted);
        }
        GUILayout.Space(6);
        if (match.Phase == MatchPhase.ElectionNightComplete)
            GUILayout.Label(FittedContent("Seçim tamamlandı · " + PlayerLabel(match.ElectionWinner) + " kazandı. Kutlama başlıyor.", greenCaption, 885), greenCaption);
        else if (match.Phase == MatchPhase.CityResultDisplay)
            GUILayout.Label(match.FinalizedElectionCities == MatchCityGenerator.CityCount ? "Tüm şehir sonuçları kesinleşti. Seçim tamamlanıyor." : "Süre dolduğunda sıradaki şehrin sayımı başlar.", muted);
        GUILayout.EndArea();
    }
    private static string RunoffScoreLabel(int score, int status) => score >= 0 ? (score / 200.0).ToString("F3") + "/100" : status == 0 ? "bekleniyor" : status == 3 ? "zaman aşımı · puan yok" : status == 4 ? "metin yok" : "başarısız · puan yok";
}
