using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public enum RallyAIStatus { Queued, Running, Complete, Empty, Failed, Cancelled, Invalid }

[Serializable]
public sealed class RallyAIIdentity
{
    public string requestId, match, role;
    public int city, speech, startTick, player, segment;
    public bool final;
    public bool Same(RallyAIIdentity other) => other != null && requestId == other.requestId && match == other.match &&
        city == other.city && speech == other.speech && startTick == other.startTick && player == other.player &&
        role == other.role && segment == other.segment && final == other.final;
}

public sealed class RallyAIResult
{
    public readonly int Quality;
    public readonly int[] Ideologies, Criteria;
    public readonly string Summary, Model;
    public readonly string[] Reasons;
    public readonly float BackendSeconds, InferenceSeconds;
    public RallyAIResult(int quality, int[] ideologies, int[] criteria, string summary, string[] reasons,
        string model, float backend, float inference)
    { Quality = quality; Ideologies = ideologies; Criteria = criteria; Summary = summary; Reasons = reasons; Model = model; BackendSeconds = backend; InferenceSeconds = inference; }

    public static readonly string[] IdeologyNames = { "communism", "capitalism", "liberalism", "socialism", "democrat", "fascist" };
    public static readonly string[] CriterionNames = { "argumentQuality", "persuasiveness", "concretePromises", "politicalConsistency", "clarity" };
    public static JObject Object(string json)
    {
        if (json == null || json.Length > 32768) throw new FormatException("Oversized AI response.");
        return JObject.Parse(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
    }
    public static float ReadyLatency(string json)
    {
        var value = Object(json); var latency = value["worstPairSeconds"];
        string readyProvider = (string)value["provider"];
        if (value["ready"]?.Type != JTokenType.Boolean || !(bool)value["ready"] ||
            value["criticalTimeoutSeconds"]?.Type != JTokenType.Integer || (int)value["criticalTimeoutSeconds"] != (int)AIManager.CriticalTimeoutSeconds ||
            ((readyProvider != "openai" && readyProvider != "gemini") || string.IsNullOrWhiteSpace((string)value["model"])) || latency == null ||
            (latency.Type != JTokenType.Float && latency.Type != JTokenType.Integer)) throw new FormatException("AI readiness response invalid.");
        float seconds = (float)latency; // Numeric JSON conversion is independent of Turkish decimal separators.
        if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0 || seconds >= AIManager.CriticalTimeoutSeconds)
            throw new FormatException("AI readiness check exceeded the approved deadline.");
        return seconds;
    }
    public static RallyAIResult Parse(string json, RallyAIIdentity expected)
    {
        var root = Object(json);
        int Score(JToken token)
        {
            if (token == null || token.Type != JTokenType.Integer || (long)token < 0 || (long)token > 100)
                throw new FormatException("Missing or invalid AI score.");
            return (int)token;
        }
        string Text(JToken token)
        {
            if (token == null || token.Type != JTokenType.String || string.IsNullOrWhiteSpace((string)token) || ((string)token).Length > 600)
                throw new FormatException("Missing AI explanation.");
            return (string)token;
        }
        var identity = root["identity"] as JObject;
        if (identity == null || !new[] { "requestId", "match", "role" }.All(k => identity[k]?.Type == JTokenType.String) ||
            !new[] { "city", "speech", "startTick", "player", "segment" }.All(k => identity[k]?.Type == JTokenType.Integer) ||
            identity["final"]?.Type != JTokenType.Boolean || !expected.Same(identity.ToObject<RallyAIIdentity>()))
            throw new FormatException("AI response identity mismatch.");
        string resultProvider = (string)root["provider"];
        if (root["isMock"]?.Type != JTokenType.Boolean || (bool)root["isMock"] ||
            root["final"]?.Type != JTokenType.Boolean || (bool)root["final"] != expected.final ||
            ((resultProvider != "openai" && resultProvider != "gemini") || string.IsNullOrWhiteSpace((string)root["model"]))) throw new FormatException("Unverified AI response.");
        var criteria = CriterionNames.Select(k => Score(root["qualityScores"]?[k])).ToArray();
        var ideologies = IdeologyNames.Select(k => Score(root["ideologyScores"]?[k])).ToArray();
        var reasons = IdeologyNames.Select(k => Text(root["ideologyReasons"]?[k])).ToArray();
        int quality = Score(root["speechEffectiveness"]);
        int weighted = (int)Math.Round(criteria[0] * .25 + criteria[1] * .25 + criteria[2] * .20 + criteria[3] * .20 + criteria[4] * .10, MidpointRounding.AwayFromZero);
        if (weighted != quality) throw new FormatException("Quality aggregate mismatch.");
        float Seconds(string name)
        {
            var token = root[name];
            if (token == null || (token.Type != JTokenType.Float && token.Type != JTokenType.Integer)) throw new FormatException("Missing AI latency.");
            float value = (float)token;
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0 || value >= AIManager.CriticalTimeoutSeconds) throw new FormatException("Invalid AI latency.");
            return value;
        }
        return new RallyAIResult(quality, ideologies, criteria, Text(root["summary"]), reasons,
            (string)root["model"], Seconds("latencySeconds"), Seconds("inferenceSeconds"));
    }
}

public sealed class RallyEvaluationRecord
{
    public readonly RallyAIIdentity Identity;
    public readonly string Text, Context;
    public readonly float RequestedAt;
    public RallyAIStatus Status { get; internal set; }
    public RallyAIResult Result { get; internal set; }
    public float Latency { get; internal set; }
    public string Error { get; internal set; }
    public bool ReusedSegment { get; internal set; }
    public bool AvailableTranscriptOnly { get; internal set; }
    public RallyEvaluationRecord(RallyAIIdentity identity, string text, string context, float now)
    { Identity = identity; Text = text; Context = context; RequestedAt = now; Status = string.IsNullOrWhiteSpace(text) ? RallyAIStatus.Empty : RallyAIStatus.Queued; }
    public bool Succeeded => Status == RallyAIStatus.Complete || Status == RallyAIStatus.Empty;
    public bool TryApply(RallyAIIdentity current, RallyAIResult result, float now)
    {
        if (!Identity.Same(current) || Status != RallyAIStatus.Running || result == null || now - RequestedAt >= AIManager.CriticalTimeoutSeconds) return false;
        Result = result; Latency = now - RequestedAt; Status = RallyAIStatus.Complete; return true;
    }
}

// Presentation only, privately delivered by the host to the owning player.
[Serializable]
public sealed class RallyEvaluationView
{
    public int player, segment, speech, city, startTick;
    public string role, text, status, error, summary;
    public bool final, partialTranscript;
    public float latency;
    public int quality;
    public int[] ideology, criteria;
    public string[] reasons;
    public static RallyEvaluationView From(RallyEvaluationRecord record) => new RallyEvaluationView {
        player = record.Identity.player, segment = record.Identity.segment, speech = record.Identity.speech,
        city = record.Identity.city, startTick = record.Identity.startTick, role = record.Identity.role, status = record.Status.ToString(),
        partialTranscript = record.AvailableTranscriptOnly,
        text = record.Text,
        error = record.Error, final = record.Identity.final, latency = record.Latency, summary = record.Result?.Summary,
        quality = record.Result?.Quality ?? -1, ideology = record.Result?.Ideologies, criteria = record.Result?.Criteria,
        reasons = record.Result?.Reasons };
}
