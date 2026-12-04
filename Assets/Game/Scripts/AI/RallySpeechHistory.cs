using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;

// Owner-only presentation history. Never applies scores or changes gameplay.
public static class RallySpeechHistory
{
    public const int Capacity = MatchCityGenerator.CityCount * MatchController.SpeechesPerCity, MaxPayloadBytes = 65536, PartBytes = 180, MaxParts = 512;

    public static int SpeechIndex(int ordinal, bool firstSpeaker, bool counter)
    {
        if (ordinal < 0 || ordinal >= MatchController.SpeechesPerCity / 2) throw new ArgumentOutOfRangeException(nameof(ordinal));
        return ordinal * 2 + (firstSpeaker != counter ? 0 : 1);
    }
    public static bool Terminal(RallyEvaluationView view) => view != null && view.final &&
        (view.status == "Complete" || view.status == "Empty" || view.status == "Invalid" || view.status == "Failed" || view.status == "Cancelled");

    public static string Status(RallyEvaluationView view, RallySlotOutcome outcome, bool started, bool ended)
    {
        if (view != null && Terminal(view))
        {
            if (view.status == "Complete") return "Tamamlandı";
            if (view.status == "Empty") return "Tamamlandı · Sessizlik";
            if (view.status == "Invalid") return "Geçersiz · Değerlendirme / metin hatası";
            return "Başarısız";
        }
        if (outcome == RallySlotOutcome.Invalid) return "Geçersiz · Ayrıntılar bekleniyor";
        if (outcome == RallySlotOutcome.Valid) return "Sonuç bekleniyor";
        return !started ? "Başlamadı" : ended ? "Değerlendirme bekleniyor" : "Devam ediyor";
    }

    public static bool Store(List<RallyEvaluationView> history, RallyEvaluationView view, int owner)
    {
        if (!Terminal(view) || view.player != owner || view.city < 0 || view.city >= MatchCityGenerator.CityCount || view.speech < 0 || view.speech >= MatchController.SpeechesPerCity ||
            (view.role != "Speaker" && view.role != "Counterpropagandist") || history.Count >= Capacity ||
            history.Exists(v => v.city == view.city && v.speech == view.speech)) return false;
        // Detach from mutable incoming/segment objects. A terminal slot is never replaced.
        var copy = JsonConvert.DeserializeObject<RallyEvaluationView>(JsonConvert.SerializeObject(view));
        if (copy.status != "Complete")
        { copy.quality = -1; copy.criteria = copy.ideology = null; copy.reasons = null; copy.summary = null; }
        history.Add(copy);
        return true;
    }

    public static List<string> Parts(RallyEvaluationView view)
    {
        string json = JsonConvert.SerializeObject(view);
        if (Encoding.UTF8.GetByteCount(json) > MaxPayloadBytes) throw new FormatException("Owner history exceeds its bounded display payload.");
        var parts = new List<string>(); var part = new StringBuilder(); int bytes = 0;
        for (int i = 0; i < json.Length; i++)
        {
            int length = char.IsHighSurrogate(json[i]) && i + 1 < json.Length && char.IsLowSurrogate(json[i + 1]) ? 2 : 1;
            string token = json.Substring(i, length); i += length - 1;
            int count = Encoding.UTF8.GetByteCount(token);
            if (bytes + count > PartBytes) { parts.Add(part.ToString()); part.Clear(); bytes = 0; }
            part.Append(token); bytes += count;
        }
        if (part.Length > 0) parts.Add(part.ToString());
        return parts;
    }
}
