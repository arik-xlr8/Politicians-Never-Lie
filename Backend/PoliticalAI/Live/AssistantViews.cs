using System.Security.Cryptography;

namespace PoliticalAI.Live;

// One immutable PUBLIC evidence view per optional request, never a private ledger.
// Heartbeats must remain fresh and the same phase/city/turn must still be active.
// The random view key stays inside the backend's authenticated MCP connection.
public sealed class AssistantViews(LiveStateStore store, TimeProvider clock)
{
    readonly object gate = new();
    readonly Dictionary<string, View> views = [];
    sealed record View(LiveCaller Caller, SafeSnapshot Snapshot, DateTimeOffset Expires);
    public static bool Allowed(string phase) => phase is "Lobby" or "CityPreparation" or "SpeechPreparation" or "RallySpeech" or "RoleTransition" or "RallyComplete" or "WaitingForBothPlayersReady" or "ElectionCounting";
    public static bool TacticalAllowed(string phase) => Allowed(phase);
    public string Open(LiveCaller caller, bool phonePlan = false, bool forTactical = false)
    {
        var snapshot = store.Read(caller);
        bool phaseAllowed = forTactical
            ? TacticalAllowed(snapshot.Phase.Name)
            : phonePlan
                ? snapshot.Phase.Name == "ElectionCounting" && snapshot.Phase.RemainingSeconds >= 5
                : Allowed(snapshot.Phase.Name);
        if (!phaseAllowed) throw new LiveException(409, "assistant_phase_busy");
        lock (gate)
        {
            if (views.Count >= 2) throw new LiveException(429, "assistant_busy");
            string key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            views.Add(key, new(caller, snapshot, clock.GetUtcNow().AddSeconds(90)));
            return key;
        }
    }
    public SafeSnapshot Read(string key, LiveCaller caller)
    {
        var current = store.Read(caller);
        lock (gate)
        {
            if (!views.TryGetValue(key, out var v) || v.Caller != caller || clock.GetUtcNow() >= v.Expires)
                throw new LiveException(409, "assistant_view_expired");
            if (current.Phase.Name != v.Snapshot.Phase.Name || current.City != v.Snapshot.City ||
                current.Phase.SpeechIndex != v.Snapshot.Phase.SpeechIndex || !current.Players.SequenceEqual(v.Snapshot.Players))
                throw new LiveException(409, "assistant_state_changed");
            return v.Snapshot;
        }
    }
    public void Close(string key) { lock (gate) views.Remove(key); }
}
