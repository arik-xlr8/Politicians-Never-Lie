using System;
using UnityEngine;

public partial class FusionLauncher
{
    private string tacticalBannerTag, tacticalBannerHeadline, tacticalBannerDetail;
    private int tacticalBannerStyle;
    private float tacticalBannerUntil;

    public void ShowTacticalBanner(string tag, string headline, string detail, int styleKind)
    {
        tacticalBannerTag = tag;
        tacticalBannerHeadline = headline;
        tacticalBannerDetail = detail;
        tacticalBannerStyle = styleKind;
        tacticalBannerUntil = Time.unscaledTime + 9f;
    }

    private void DrawTacticalBanner()
    {
        if (string.IsNullOrEmpty(tacticalBannerHeadline) || Time.unscaledTime > tacticalBannerUntil) return;
        float remaining = tacticalBannerUntil - Time.unscaledTime;
        float alpha = Mathf.Clamp01(remaining < 1f ? remaining : 1f);
        var rect = new Rect(190, 14, 900, 96);
        Color old = GUI.color;
        Color bg = tacticalBannerStyle == 1
            ? new Color(0.11f, 0.24f, 0.42f, 0.94f * alpha)
            : tacticalBannerStyle == 2
                ? new Color(0.38f, 0.22f, 0.05f, 0.94f * alpha)
                : new Color(0.45f, 0.07f, 0.09f, 0.95f * alpha);
        Color accent = tacticalBannerStyle == 1
            ? new Color(0.45f, 0.80f, 1.00f, alpha)
            : tacticalBannerStyle == 2
                ? new Color(1.00f, 0.78f, 0.30f, alpha)
                : new Color(1.00f, 0.42f, 0.42f, alpha);

        GUI.color = bg;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = accent;
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 4), Texture2D.whiteTexture);
        GUI.color = new Color(1f, 1f, 1f, alpha);

        var tagStyle = new GUIStyle(caption) { fontStyle = FontStyle.Bold, fontSize = 13, normal = { textColor = accent } };
        var headStyle = new GUIStyle(heading) { fontSize = 19, wordWrap = true, normal = { textColor = Color.white } };
        var detailStyle = new GUIStyle(muted) { fontSize = 13, wordWrap = true, normal = { textColor = new Color(0.94f, 0.95f, 0.97f, 1f) } };

        GUI.Label(new Rect(rect.x + 16, rect.y + 8, rect.width - 32, 20), "● " + tacticalBannerTag, tagStyle);
        GUI.Label(new Rect(rect.x + 16, rect.y + 28, rect.width - 32, 34), tacticalBannerHeadline, headStyle);
        GUI.Label(new Rect(rect.x + 16, rect.y + 64, rect.width - 32, 26), tacticalBannerDetail, detailStyle);
        GUI.color = old;
    }

    private void DrawTacticalPlan()
    {
        if (match == null) return;
        if (!string.IsNullOrEmpty(match.TacticalPlanStatus) && match.OwnTacticalPlan == null)
        {
            GUILayout.Label(match.TacticalPlanStatus, goldCaption);
            GUILayout.Space(6);
        }
        var plan = match.OwnTacticalPlan;
        if (plan == null || plan.draft == null) return;

        bool alreadyUsed = match.IsTacticalOpUsed(runner.LocalPlayer, plan.draft.operation);
        GUILayout.Label("TAKTİK OPERASYON ÖNERİSİ (MCP + HITL)", goldCaption);
        GUILayout.Label("Operasyon: " + TacticalActionPlan.OperationLabel(plan.draft.operation), heading);
        if (plan.draft.targetCityIndex >= 0 && plan.draft.targetCityIndex < MatchCityGenerator.CityCount && match.CitiesGenerated)
            GUILayout.Label("Hedef Şehir: " + CityLabel(plan.draft.targetCityIndex), caption);
        GUILayout.Label(plan.draft.summary, assistantBodyStyle);
        GUILayout.Space(4);
        GUILayout.Label("Manşet Önizleme: \"" + plan.draft.headline + "\"", blueCaption);
        GUILayout.Label("Gerekçe: " + plan.draft.reason + "  (Güven: " + plan.draft.confidence.ToString("0.00") + ")", muted);
        if (match.TacticalToolsUsed != null && match.TacticalToolsUsed.Length > 0)
            GUILayout.Label("MCP Araçları: " + string.Join(", ", match.TacticalToolsUsed), muted);
        if (alreadyUsed)
            GUILayout.Label("Bu operasyon türünü bu maçta zaten kullandınız.", warningCaption);

        GUILayout.Space(6);
        GUILayout.BeginHorizontal();
        bool canAct = !match.TacticalDecisionPending && MatchController.TacticalPlanAllowed(match.Phase) && !alreadyUsed;
        if (ActionButton("OPERASYONU BAŞLAT (ONAYLA)", "tactical-approve", canAct))
        {
            bool closingForCount = match.Phase == MatchPhase.ElectionCounting;
            match.DecideTacticalPlan(true);
            if (closingForCount) SelectPanel(RallyHudPanel.None);
        }
        GUILayout.Space(10);
        if (ActionButton("İPTAL / REDDET", "tactical-reject", !match.TacticalDecisionPending))
            match.DecideTacticalPlan(false);
        GUILayout.EndHorizontal();
        GUILayout.Space(10);
    }
}
