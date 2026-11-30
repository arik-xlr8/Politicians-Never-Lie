using System;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;

public partial class FusionLauncher
{
    string assistantQuestion = "Bu şehrin dağılımı ve mevcut Overall profillerine göre tutarlı konuşmak için hangi kuralları kullanmalıyım?";
    bool assistantEvidence;
    string assistantCachedJson;
    AssistantDisplay assistantDisplay;
    GUIStyle assistantInputStyle, assistantBodyStyle;
    [Serializable] sealed class AssistantDisplay { public string answer, error; public long revision; public bool partial; public string[] sources, tools; public PhoneActionPlan plan; }
    private void DrawAssistant()
    {
        Card(HudContent);
        GUILayout.BeginHorizontal(); GUILayout.Label("AI Campaign Assistant", heading);
        if (ActionButton("Close", "close-panel")) SelectPanel(RallyHudPanel.None);
        GUILayout.EndHorizontal();
        GUILayout.Label("Kamusal bilgiye dayanan tavsiye · Telefon önerileri yalnızca açık onayla uygulanabilir", muted);
        GUILayout.Label("Kısa bir soru yazın", caption);
        if (assistantInputStyle == null) assistantInputStyle = new GUIStyle(hudSkin.textField) { richText = false, wordWrap = true };
        assistantQuestion = GUILayout.TextArea(assistantQuestion, 300, assistantInputStyle, GUILayout.Height(60));
        if (Encoding.UTF8.GetByteCount(assistantQuestion) > 300) GUILayout.Label("Bu soru fazla uzun. Lütfen biraz kısaltın.", muted);
        bool allowed = MatchController.AssistantAllowed(match.Phase);
        GUILayout.BeginHorizontal();
        if (ActionButton("Ask", "assistant-ask", allowed && !match.AssistantPending && !string.IsNullOrWhiteSpace(assistantQuestion) && Encoding.UTF8.GetByteCount(assistantQuestion) <= 300))
            match.AskAssistant(assistantQuestion);
        if (match.AssistantPending && ActionButton("Cancel", "assistant-cancel")) match.CancelAssistant();
        if (match.Phase == MatchPhase.ElectionCounting && ActionButton("Phone proposal", "plan-request", !match.AssistantPending && (match.PhaseTimer.RemainingTime(runner) ?? 0) >= 5 && !string.IsNullOrWhiteSpace(assistantQuestion) && Encoding.UTF8.GetByteCount(assistantQuestion) <= 300)) match.RequestPhonePlan(assistantQuestion);
        if (ActionButton(assistantEvidence ? "Hide evidence" : "Evidence", "assistant-evidence")) assistantEvidence = !assistantEvidence;
        GUILayout.EndHorizontal();
        if (match.AssistantPending) GUILayout.Label("Kamusal bilgiler ve oyun kuralları inceleniyor…", muted);
        else if (MatchController.PhonePlanPhase(match.Phase)) GUILayout.Label("Sayım sırasında telefon önerisi hazırlatabilirsiniz. Hazır olmazsa normal telefon seçenekleri kullanılabilir; harcama süresi uzatılmaz.", muted);
        else if (!allowed) GUILayout.Label("Konuşma değerlendirmesi öncelikli. Lobi, sonuç inceleme veya şehirler arası Ready sırasında sorun.", muted);
        if (assistantCachedJson != match.AssistantReply)
        {
            assistantCachedJson = match.AssistantReply; assistantDisplay = null;
            if (!string.IsNullOrEmpty(assistantCachedJson))
                try { assistantDisplay = JsonConvert.DeserializeObject<AssistantDisplay>(assistantCachedJson); } catch (Exception) { }
        }
        if (assistantBodyStyle == null) assistantBodyStyle = new GUIStyle(hudSkin.label) { richText = false, wordWrap = true };
        var plain = assistantBodyStyle;
        panelScroll = GUILayout.BeginScrollView(panelScroll);
        DrawPhonePlan();
        if (assistantDisplay != null)
        {
            if (!string.IsNullOrEmpty(assistantDisplay.error)) GUILayout.Label(AssistantError(assistantDisplay.error), plain);
            else if (assistantDisplay.plan == null)
            {
                GUILayout.Label("Yanıt, sorulduğu andaki kamusal duruma dayanır. Sonraki değişiklikler için yeniden sorun.", muted);
                if (assistantDisplay.partial) GUILayout.Label("Kısmi yanıt: model öneriyi güvenilir biçimde tamamlayamadı.", muted);
                GUILayout.Label(assistantDisplay.answer ?? "", plain);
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
    internal static string AssistantError(string code) => code == "assistant_busy" ? "Konuşma değerlendirmesi veya başka bir asistan isteği sürüyor. Daha sonra deneyin." :
        code == "assistant_unavailable" ? "Kampanya asistanına ulaşılamıyor. Host üzerindeki yerel asistan hizmetini kontrol edin." :
        code == "invalid_question" ? "Lütfen kısa ve boş olmayan bir soru girin." :
        "İstek tamamlanamadı veya maç durumu değişti. Uygun bir arada yeniden deneyebilirsiniz.";
    static string AssistantToolLabel(string tool) => tool == "get_current_city_public" ? "Mevcut şehrin kamusal demografisi" :
        tool == "get_public_overall_profiles" ? "İki oyuncunun kamusal Overall profilleri" :
        tool == "get_match_phase" ? "Kamusal aşama ve rol bilgisi" :
        tool == "get_public_recent_events" ? "Kamusal son aşama değişiklikleri" : "Onaylı oyun kuralları";
}
