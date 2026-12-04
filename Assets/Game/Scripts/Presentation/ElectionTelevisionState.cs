using Fusion;
using UnityEngine;

// Public presentation only. No host snapshots, ledger, purchases, balances or AI inputs.
public sealed class ElectionTelevisionState
{
    public string Title, Status, First, Second, Progress, Scoreboard, Cities;
    public int FirstVotes, SecondVotes, Counted;
    public float Fraction;

    public static ElectionTelevisionState Format(string city, int population, string firstName, string secondName,
        ElectionReportedVotes reported, ElectionFinalResult result, string status, int firstWon, int secondWon)
    {
        bool final = result.Revealed;
        int counted = final ? result.Population : reported.Counted;
        int first = final ? result.FinalFirst : reported.First;
        int second = final ? result.FinalSecond : reported.Second;
        string Percent(int votes) => counted > 0 ? (100.0 * votes / counted).ToString("F1") + "%" : "--";
        return new ElectionTelevisionState {
            Title = city + "  /  " + population.ToString("N0") + " seçmen",
            Status = status,
            First = firstName + "\n" + first.ToString("N0") + " oy · " + Percent(first),
            Second = secondName + "\n" + second.ToString("N0") + " oy · " + Percent(second),
            Progress = final ? "KESİN ŞEHİR OYLARI" : counted.ToString("N0") + " / " + population.ToString("N0") + " sayıldı · " + (population > 0 ? 100.0 * counted / population : 0).ToString("F1") + "%",
            Scoreboard = "KAZANILAN ŞEHİR    " + firstName + "  " + firstWon + "    :    " + secondWon + "  " + secondName,
            FirstVotes = first, SecondVotes = second, Counted = counted,
            Fraction = population > 0 ? Mathf.Clamp01((float)counted / population) : 0
        };
    }

    public static string CityStatus(int index, int current, ElectionFinalResult result, string winner)
    {
        // Even an accidentally populated future record cannot pass this display boundary.
        if (index > current || !result.Revealed) return index == current ? "CANLI" : "AÇIKLANMADI";
        return result.Winner == PlayerRef.None ? "EŞİTLİK KONUŞMASI" : winner;
    }

    public static ElectionTelevisionState Read(MatchController match)
    {
        if (match == null || !match.IsUsable || !match.InElectionRoom || !match.CitiesGenerated || match.ElectionCityIndex < 0 || match.ElectionCityIndex >= MatchCityGenerator.CityCount) return null;
        int current = match.ElectionCityIndex;
        var result = match.ElectionResults[current];
        string seconds = Mathf.CeilToInt(match.PhaseTimer.RemainingTime(match.Runner) ?? 0) + " sn";
        string status = match.Phase == MatchPhase.ElectionCounting ? "CANLI SAYIM · " + seconds :
            match.Phase == MatchPhase.PhoneSpending ? "ÖZEL TELEFON · " + seconds + " · İLK SAYIM" :
            match.Phase == MatchPhase.PhoneSpendingPending || match.Phase == MatchPhase.CityResultPending ? "KARARLAR BEKLENİYOR · İLK SAYIM" :
            result.Revealed && result.Winner == PlayerRef.None ? "EŞİTLİK KONUŞMASI SÜRÜYOR" :
            result.Revealed ? "ŞEHİR KAZANANI · " + match.DisplayLabelFor(result.Winner) : "SEÇİM GECESİ";
        var view = Format(MatchCityGenerator.CityName(match.Cities[current].CityId), match.Cities[current].Voters,
            match.DisplayLabelFor(match.PlayerOne), match.DisplayLabelFor(match.PlayerTwo), match.ReportedVotes, result, status,
            match.FirstCitiesWon, match.SecondCitiesWon);
        var rows = new string[MatchCityGenerator.CityCount];
        for (int i = 0; i < MatchCityGenerator.CityCount; i++)
        {
            var row = i <= current ? match.ElectionResults[i] : default;
            string winner = row.Revealed && row.Winner != PlayerRef.None ? match.DisplayLabelFor(row.Winner) : "";
            rows[i] = (i + 1) + ". " + MatchCityGenerator.CityName(match.Cities[i].CityId) + "  /  " + CityStatus(i, current, row, winner);
        }
        view.Cities = string.Join("\n", rows);
        return view;
    }
}
