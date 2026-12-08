using System;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

[Serializable]
public sealed class TacticalPlanDraft
{
    public string summary, operation, headline, reason;
    public double confidence;
    public int targetCityIndex;
    public string[] sources;
}

[Serializable]
public sealed class TacticalActionPlan
{
    public string proposalId, sessionId, phase;
    public int actor;
    public long revision;
    public DateTimeOffset expiresAt;
    public TacticalPlanDraft draft;

    public static int OperationBit(string op) => op == "propaganda_convoy" ? 1 : op == "smear_campaign" ? 2 : op == "false_flag_crisis" ? 4 : 0;

    public static string OperationLabel(string op) => op == "propaganda_convoy" ? "Propaganda Konvoyu"
        : op == "smear_campaign" ? "Medya Karalama / Puan Sabotajı"
        : op == "false_flag_crisis" ? "Sahte Bayrak / Kriz Operasyonu" : "Taktik Operasyon";

    public static TacticalActionPlan Parse(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw.Length > 12000) throw new FormatException("tactical_plan_limit");
        var root = JObject.Parse(raw, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
        var plan = root.ToObject<TacticalActionPlan>();
        if (plan == null || plan.draft == null ||
            string.IsNullOrWhiteSpace(plan.proposalId) || plan.proposalId.Length != 32 ||
            string.IsNullOrWhiteSpace(plan.sessionId) || plan.actor <= 0 || plan.revision <= 0 ||
            string.IsNullOrWhiteSpace(plan.phase) || OperationBit(plan.draft.operation) == 0 ||
            plan.draft.targetCityIndex < -1 || plan.draft.targetCityIndex > 2 ||
            string.IsNullOrWhiteSpace(plan.draft.summary) || plan.draft.summary.Length > 240 ||
            string.IsNullOrWhiteSpace(plan.draft.headline) || plan.draft.headline.Length < 10 || plan.draft.headline.Length > 200 ||
            string.IsNullOrWhiteSpace(plan.draft.reason) || plan.draft.reason.Length > 320 ||
            double.IsNaN(plan.draft.confidence) || plan.draft.confidence < 0 || plan.draft.confidence > 1)
            throw new FormatException("invalid_tactical_plan");
        if (plan.draft.sources == null) plan.draft.sources = Array.Empty<string>();
        return plan;
    }

    public static string Digest(string json)
    {
        using var sha = SHA256.Create();
        var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(json));
        var sb = new StringBuilder(bytes.Length * 2);
        for (int i = 0; i < bytes.Length; i++) sb.Append(bytes[i].ToString("x2"));
        return sb.ToString();
    }
}
