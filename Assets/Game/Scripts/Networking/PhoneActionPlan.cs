using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

// Typed cosmetic proposal; this DTO has no executor or gameplay references.
public sealed class PhoneActionPlan
{
    [JsonProperty(Required=Required.Always)] public string proposalId, sessionId, phase;
    [JsonProperty(Required=Required.Always)] public int actor, city;
    [JsonProperty(Required=Required.Always)] public long revision;
    [JsonProperty(Required=Required.Always)] public DateTimeOffset expiresAt;
    [JsonProperty(Required=Required.Always)] public Draft draft;
    public sealed class Draft
    {
        [JsonProperty(Required=Required.Always)] public string summary;
        [JsonProperty(Required=Required.Always)] public double confidence;
        [JsonProperty(Required=Required.Always)] public Action[] actions;
        [JsonProperty(Required=Required.Always)] public string[] sources;
    }
    public sealed class Action
    {
        [JsonProperty(Required=Required.Always)] public string type, reason;
        [JsonProperty(Required=Required.Always)] public Parameters parameters;
    }
    public sealed class Parameters { [JsonProperty(Required=Required.Always)] public int option; }
    public static PhoneActionPlan Parse(string json)
    {
        if(json==null||json.Length>7000)throw new FormatException("plan size");
        var token=JObject.Parse(json,new JsonLoadSettings{DuplicatePropertyNameHandling=DuplicatePropertyNameHandling.Error});
        foreach(var path in new[]{"actor","city","revision","draft.actions[0].parameters.option"})
            if(token.SelectToken(path)?.Type!=JTokenType.Integer)throw new FormatException("integer required");
        var confidence=token.SelectToken("draft.confidence");
        if(confidence==null||(confidence.Type!=JTokenType.Float&&confidence.Type!=JTokenType.Integer))throw new FormatException("number required");
        foreach(var path in new[]{"proposalId","sessionId","phase","draft.summary","draft.actions[0].type","draft.actions[0].reason"})
            if(token.SelectToken(path)?.Type!=JTokenType.String)throw new FormatException("string required");
        if(!(token.SelectToken("draft.sources") is JArray sources)||sources.Any(s=>s.Type!=JTokenType.String))throw new FormatException("string sources required");
        var plan=token.ToObject<PhoneActionPlan>(JsonSerializer.Create(new JsonSerializerSettings{MissingMemberHandling=MissingMemberHandling.Error,MaxDepth=8}));
        if(plan==null||!Hex(plan.proposalId,32)||!Hex(plan.sessionId,32)||plan.actor<=0||plan.revision<=0||plan.city<0||plan.city>=MatchCityGenerator.CityCount||plan.phase!="PhoneSpending"||
            plan.draft==null||!Text(plan.draft.summary,240)||double.IsNaN(plan.draft.confidence)||double.IsInfinity(plan.draft.confidence)||plan.draft.confidence<0||plan.draft.confidence>1||
            plan.draft.actions==null||plan.draft.actions.Length!=1||plan.draft.actions[0]==null||plan.draft.actions[0].type!="phone_purchase"||
            plan.draft.actions[0].parameters==null||plan.draft.actions[0].parameters.option<0||plan.draft.actions[0].parameters.option>4||!Text(plan.draft.actions[0].reason,400)||
            plan.draft.sources==null||plan.draft.sources.Length<1||plan.draft.sources.Length>3||plan.draft.sources.Distinct().Count()!=plan.draft.sources.Length||
            plan.draft.sources.Any(s=>!Text(s,180)||!s.StartsWith("Approved/",StringComparison.Ordinal)||!s.Contains("#chunk-"))||
            !plan.draft.sources.Any(s=>s.StartsWith("Approved/phone-v1.md#chunk-",StringComparison.Ordinal)))throw new FormatException("invalid plan");
        return plan;
    }
    static bool Hex(string s,int n)=>s!=null&&s.Length==n&&s.All(Uri.IsHexDigit);
    static bool Text(string s,int n)=>!string.IsNullOrWhiteSpace(s)&&s.Length<=n&&!s.Any(char.IsControl);
    public static string Digest(string json){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(json))).Replace("-","");}
}
