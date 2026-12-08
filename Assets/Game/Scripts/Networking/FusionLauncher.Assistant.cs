using System;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;

public partial class FusionLauncher
{
    string assistantQuestion = "Bu şehirde kendi genel profilimi koruyarak neye odaklanmalıyım?";
    bool assistantEvidence;
    string assistantCachedJson;
    AssistantDisplay assistantDisplay;
    GUIStyle assistantInputStyle, assistantBodyStyle;
    [Serializable] sealed class AssistantDisplay { public string answer, error; public long revision; public bool partial; public string[] sources, tools; public PhoneActionPlan plan; }
    private void DrawAssistant()
    {
        Card(HudContent);
        GUILayout.BeginHorizontal();
        if(SecretaryPortrait!=null)GUILayout.Label(SecretaryPortrait,GUILayout.Width(48),GUILayout.Height(48));
        GUILayout.Label("Sekreter", heading);
        if (ActionButton("Kapat", "close-panel")) SelectPanel(RallyHudPanel.None);
        GUILayout.EndHorizontal();
        GUILayout.Label("Kamusal bilgiye dayanan tavsiye · Telefon önerileri yalnızca açık onayla uygulanabilir", muted);
        GUILayout.Label("Kısa bir soru yazın", caption);
        if (assistantInputStyle == null) assistantInputStyle = new GUIStyle(hudSkin.textField) { richText = false, wordWrap = true };
        assistantQuestion = GUILayout.TextArea(assistantQuestion, 300, assistantInputStyle, GUILayout.Height(60));
        if (Encoding.UTF8.GetByteCount(assistantQuestion) > 300) GUILayout.Label("Bu soru fazla uzun. Lütfen biraz kısaltın.", muted);
        GUILayout.BeginHorizontal();
        if (match.Phase == MatchPhase.ElectionCounting)
        {
            if (ActionButton("⚡ Sahte Bayrak / Bomba Krizi", "tactical-preset-crisis"))
                assistantQuestion = CityLabel(match.ElectionCityIndex) + " sayımında rakip adına büyük bomba/kriz skandalı patlat, halkın güvenini sarsıp oyları bana kaydır!";
        }
        else if (MatchController.TacticalPlanAllowed(match.Phase))
        {
            if (ActionButton("🚚 Propaganda Konvoyu", "tactical-preset-convoy"))
                assistantQuestion = "Önceki şehre propaganda konvoyu yolla, rakibin yüzdesini ve puanını düşür.";
            GUILayout.Space(8);
            if (ActionButton("📰 Medya Karalama", "tactical-preset-smear"))
                assistantQuestion = "Rakibin konuşma puanını ve genel profilini düşürecek medya karalama operasyonu başlat.";
        }
        GUILayout.EndHorizontal();
        bool allowed = MatchController.AssistantAllowed(match.Phase);
        bool tacticalAllowed = MatchController.TacticalPlanAllowed(match.Phase);
        GUILayout.BeginHorizontal();
        if (ActionButton("Sor", "assistant-ask", allowed && !match.AssistantPending && !string.IsNullOrWhiteSpace(assistantQuestion) && Encoding.UTF8.GetByteCount(assistantQuestion) <= 300))
            match.AskAssistant(assistantQuestion);
        if (ActionButton("Taktik Operasyon (MCP)", "tactical-request", tacticalAllowed && !match.AssistantPending && !string.IsNullOrWhiteSpace(assistantQuestion) && Encoding.UTF8.GetByteCount(assistantQuestion) <= 300))
            match.RequestTacticalPlan(assistantQuestion);
        if (match.AssistantPending && ActionButton("Vazgeç", "assistant-cancel")) match.CancelAssistant();
        if (match.Phase == MatchPhase.ElectionCounting && ActionButton("Telefon Önerisi", "plan-request", !match.AssistantPending && (match.PhaseTimer.RemainingTime(runner) ?? 0) >= 5 && !string.IsNullOrWhiteSpace(assistantQuestion) && Encoding.UTF8.GetByteCount(assistantQuestion) <= 300)) match.RequestPhonePlan(assistantQuestion);
        if (ActionButton(assistantEvidence ? "Kaynakları Gizle" : "Kaynaklar", "assistant-evidence")) assistantEvidence = !assistantEvidence;
        GUILayout.EndHorizontal();
        if (match.AssistantPending) GUILayout.Label("Kamusal bilgiler ve oyun kuralları inceleniyor…", muted);
        else if (MatchController.PhonePlanPhase(match.Phase)) GUILayout.Label("Sayım sırasında telefon önerisi hazırlatabilirsiniz. Hazır olmazsa normal telefon seçenekleri kullanılabilir; harcama süresi uzatılmaz.", muted);
        else if (!allowed) GUILayout.Label("Konuşma değerlendirmesi öncelikli. Lobi, şehir hazırlığı, sonuç inceleme veya şehir özeti sırasında sorun.", muted);
        if (assistantCachedJson != match.AssistantReply)
        {
            assistantCachedJson = match.AssistantReply; assistantDisplay = null;
            if (!string.IsNullOrEmpty(assistantCachedJson))
                try { assistantDisplay = JsonConvert.DeserializeObject<AssistantDisplay>(assistantCachedJson); } catch (Exception) { }
        }
        if (assistantBodyStyle == null) assistantBodyStyle = new GUIStyle(hudSkin.label) { richText = false, wordWrap = true };
        var plain = assistantBodyStyle;
        panelScroll = GUILayout.BeginScrollView(panelScroll);
        DrawTacticalPlan();
        DrawPhonePlan();
        if (assistantDisplay != null)
        {
            if (!string.IsNullOrEmpty(assistantDisplay.error)) GUILayout.Label(AssistantError(assistantDisplay.error), plain);
            else if (assistantDisplay.plan == null)
            {
                GUILayout.Label("Yanıt, sorulduğu andaki kamusal duruma dayanır. Sonraki değişiklikler için yeniden sorun.", muted);
                if (assistantDisplay.partial) GUILayout.Label("Kısmi yanıt: model öneriyi güvenilir biçimde tamamlayamadı.", muted);
                GUILayout.Label((assistantDisplay.answer ?? "").Replace("Overall", "Genel Profil").Replace("PartyCredits", "oyun doları"), plain);
                if (assistantEvidence)
                {
                    GUILayout.Space(10); GUILayout.Label("Kanıt görünümü · kamusal anlık görüntü " + assistantDisplay.revision, caption);
                    foreach (string tool in assistantDisplay.tools ?? Array.Empty<string>()) GUILayout.Label(AssistantToolLabel(tool), plain);
                    foreach (string source in assistantDisplay.sources ?? Array.Empty<string>()) GUILayout.Label(source, plain);
                }
            }
        }
        GUILayout.EndScrollView(); GUILayout.EndArea();
    }
    internal static string AssistantError(string code) => code == "assistant_busy" ? "Konuşma değerlendirmesi veya başka bir sekreter isteği sürüyor. Daha sonra deneyin." :
        code == "assistant_unavailable" ? "Sekretere ulaşılamıyor. Odayı kuran oyuncu bağlantısını kontrol etsin." :
        code == "invalid_question" ? "Lütfen kısa ve boş olmayan bir soru girin." :
        "İstek tamamlanamadı veya maç durumu değişti. Uygun bir arada yeniden deneyebilirsiniz.";
    static string AssistantToolLabel(string tool) => tool == "get_current_city_public" ? "Mevcut şehrin kamusal demografisi" :
        tool == "get_public_overall_profiles" ? "İki oyuncunun kamusal genel profilleri" :
        tool == "get_match_phase" ? "Kamusal aşama ve rol bilgisi" :
        tool == "get_tactical_operations_status" ? "Taktik operasyon durumu ve canlı oy sayımı" :
        tool == "get_public_recent_events" ? "Kamusal son aşama değişiklikleri" : "Onaylı oyun kuralları";
}
