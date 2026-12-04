using System;

// Presentation boundary: never echo arbitrary backend/transport errors into normal UI.
// Exact speech transcripts and evaluation explanations are separate approved features.
public static class PlayerStatusText
{
    static bool Has(string value, string part) => value != null && value.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
    public static string Readiness(bool ready, string state)
    {
        if (ready) return "Yapay zekâ hazır.";
        if (string.IsNullOrEmpty(state) || Has(state,"warming") || Has(state,"refreshing") || Has(state,"pending"))
            return "Yapay zekâ hazırlanıyor...";
        return "Değerlendirme hizmeti hazır değil. Ev sahibi hizmeti kontrol edip tekrar deneyebilir.";
    }
    public static string Evaluation(string state, bool invalid, bool waiting)
    {
        if (invalid) return Has(state,"zaman aşımı") || Has(state,"timeout") ? AIManager.TimeoutMessage : AIManager.FailureMessage;
        if (waiting || Has(state,"Evaluating") || Has(state,"Runoff evaluation")) return "Konuşma değerlendiriliyor...";
        if (Has(state,"complete")) return "Konuşma değerlendirmesi tamamlandı.";
        return "Konuşma sonuçları geçmişte görüntülenebilir.";
    }
    public static string Microphone(string capture, string service, string error)
    {
        if (!string.IsNullOrEmpty(error)) return "Mikrofon veya konuşma hizmeti kullanılamıyor. Girişi ve yerel hizmeti kontrol edin.";
        if (Has(service,"unavailable")) return "Mikrofon konuşma hizmeti kullanılamıyor. Yerel hizmeti başlatın.";
        if (Has(capture,"MIC LIVE") && !Has(capture,"wait")) return "MİKROFON AÇIK • Şimdi konuşabilirsiniz";
        if (Has(capture,"Opening")) return "Mikrofon açılıyor — konuşma işaretini bekleyin.";
        if (Has(service,"Recognizing") || Has(capture,"flushing")) return "Konuşmanız yazıya aktarılıyor...";
        if (Has(service,"Checking")) return "Konuşma hizmeti kontrol ediliyor...";
        return "Mikrofon kapalı • Konuşma sıranızda açılacak";
    }
    public static string Voice(string state)
    {
        if (Has(state,"error")) return "Mikrofon kullanılamıyor. Sahne devam ediyor.";
        if (Has(state,"delayed")) return "Mikrofon açık • Ses bağlantısı gecikiyor";
        if (Has(state,"Opening")) return "Mikrofon açılıyor — konuşma işaretini bekleyin.";
        if (Has(state,"MIC LIVE")) return "MİKROFON AÇIK • Sesiniz diğer oyuncuya iletiliyor";
        if (Has(state,"Listening")) return "Kazananı dinliyorsunuz • Mikrofonunuz kapalı";
        return "Mikrofon kapalı";
    }
    public static string EvaluationError(string error) => Has(error,"zaman aşımı") || Has(error,"timeout") ?
        AIManager.TimeoutMessage : "Konuşma değerlendirilemedi. Bu tur puan veya kalıcı etki oluşturmadı.";
    public static string ConnectionError(string error)
    {
        if (string.IsNullOrEmpty(error)) return "";
        if (error.StartsWith("Player Name:",StringComparison.Ordinal)) return "Oyuncu adı 2–20 karakter olmalı; harf, rakam, boşluk veya kısa çizgi kullanın.";
        if (error == "Enter a room name.") return "Bir oda adı girin.";
        if (Has(error,"cancelled") || Has(error,"No winner")) return Cancellation(error);
        if (Has(error,"prefab") || Has(error,"build") || Has(error,"spawn")) return "Oyun sahnesi yüklenemedi. Oyunu yeniden başlatın.";
        if (Has(error,"GameNotFound")) return "Oda bulunamadı. Oda adını kontrol edip tekrar deneyin.";
        if (Has(error,"GameIsFull")) return "Oda dolu. Başka bir odaya katılın.";
        return "Odaya bağlanılamadı. Bağlantınızı ve oda adını kontrol edip tekrar deneyin.";
    }
    public static string Cancellation(string reason) => Has(reason,"disconnect") || Has(reason,"left") ?
        "Bir oyuncunun bağlantısı kesildi. Maç iptal edildi; kazanan belirlenmedi." :
        "Oyun devam ettirilemedi. Maç iptal edildi; kazanan belirlenmedi. Yeni bir oda açabilirsiniz.";
}
