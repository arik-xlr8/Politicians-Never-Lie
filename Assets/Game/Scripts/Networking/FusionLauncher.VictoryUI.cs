using UnityEngine;

public partial class FusionLauncher
{
    private void DrawVictoryCard()
    {
        Card(HudContent);
        GUILayout.Label("SEÇİM ZAFERİ · ÜÇ ŞEHİR SONUCU",blueCaption);
        GUILayout.Label(FittedContent("Kazanan: " + PlayerLabel(match.ElectionWinner),heading,880),heading);
        var loser=match.ElectionWinner==match.PlayerOne?match.PlayerTwo:match.PlayerOne;
        GUILayout.Label(FittedContent("İkinci: " + PlayerLabel(loser),caption,880),caption);
        GUILayout.Space(8);
        GUILayout.Label(FittedContent(PlayerLabel(match.PlayerOne)+"  "+match.FirstCitiesWon+" şehir   ·   "+PlayerLabel(match.PlayerTwo)+"  "+match.SecondCitiesWon+" şehir",greenCaption,880),greenCaption);
        GUILayout.Label("Kazananı şehir sayısı belirler. Toplam oy sayısı bu sonucu değiştirmez.",muted);
        GUILayout.Space(12);
        for(int i=0;i<MatchCityGenerator.CityCount;i++)
        {
            var r=match.ElectionResults[i];
            GUILayout.Label(FittedContent((i+1)+". "+CityLabel(i)+"  /  "+PlayerLabel(r.Winner)+" wins  /  "+r.FinalFirst.ToString("N0")+" : "+r.FinalSecond.ToString("N0"),caption,880),caption);
            GUILayout.Space(5);
        }
        GUILayout.Space(12);
        GUILayout.Label(match.Phase==MatchPhase.VictoryAnnouncement?"Zafer balkonuna geçiliyor.":
            match.Phase==MatchPhase.BalconySpeech?"Kazananın 60 saniyesi var. Mikrofonun açılmasını bekle. Tab ile balkona dön.":
            "Balkon konuşması bitti. Son perdeye geçiliyor.",muted);
        GUILayout.Label("Seyirciler seni kutluyor. Bu konuşma puan, bağış veya oyları değiştirmez.",muted);
        GUILayout.EndArea();
    }
}
