using System.Text.Json.Serialization;

namespace PoliticalAI.Live;

// This is an allowlist, not a serialization of the Host controller/ledger.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Ideology(double Communist, double Capitalist, double Liberal, double Socialist, double Democrat, double Fascist)
{
    public double[] Values() => [Communist, Capitalist, Liberal, Socialist, Democrat, Fascist];
}
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PublicCity(int Index, string Name, int Population, Ideology Percentages);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PublicProfile(int NetworkId, string Name, bool Established, Ideology Overall);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PublicPhase(string Name, int Speaker, int Counterpropagandist, double RemainingSeconds, int SpeechIndex);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PublicEvent(long Sequence, string Kind, int CityIndex, int SpeechIndex, string Phase);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PublicTacticalState(
    int CompletedCities,
    string[] LockedCityNames,
    int ElectionCityIndex,
    int CountedVotes,
    int TotalCityVotes,
    int FirstReportedVotes,
    int SecondReportedVotes,
    string[] AvailableOperations);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SafeSnapshot(string SessionId, long Revision, PublicCity? City, PublicProfile[] Players, PublicPhase Phase, PublicEvent[] Events, PublicTacticalState? Tactical = null);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record OpenSession(string SessionId, int PlayerOne, int PlayerTwo);
public sealed record SessionCredentials(string One, string Two);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CloseSession(string SessionId);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ToolQuery(string Tool, string? Query, long Revision);
public sealed record CityResult(string SessionId, long Revision, [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] PublicCity? City);
public sealed record ProfilesResult(string SessionId, long Revision, PublicProfile[] Players);
public sealed record PhaseResult(string SessionId, long Revision, PublicPhase Phase);
public sealed record EventsResult(string SessionId, long Revision, PublicEvent[] Events);
public sealed record TacticalStatusResult(string SessionId, long Revision, string Phase, [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] PublicTacticalState? Tactical);
public sealed record LiveCaller(string SessionId, int Player, string Token);
