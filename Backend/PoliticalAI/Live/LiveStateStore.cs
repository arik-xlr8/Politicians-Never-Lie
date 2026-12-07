using System.Security.Cryptography;
using System.Text;

namespace PoliticalAI.Live;

// One local Host session. Capabilities never leave the trusted Host process.
public sealed class LiveStateStore(TimeProvider clock, IConfiguration configuration)
{
    readonly object gate = new();
    readonly string key = configuration["PNL_MCP_HOST_KEY"] ?? "";
    readonly HashSet<string> used = [];
    OpenSession? session;
    SessionCredentials? credentials;
    SafeSnapshot? snapshot;
    DateTimeOffset received;
    public const int MaxAgeSeconds = 5;
    public bool HostAuthorized(string value) => key.Length >= 64 && value.Length == key.Length &&
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(value));
    static string Token() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public SessionCredentials Open(OpenSession request)
    {
        lock (gate)
        {
            if (!Guid.TryParseExact(request.SessionId, "N", out _) || request.PlayerOne <= 0 || request.PlayerTwo <= 0 || request.PlayerOne == request.PlayerTwo)
                throw new LiveException(400, "invalid_roster");
            if (used.Contains(request.SessionId)) throw new LiveException(409, "replayed_session");
            // Bound lifetime history; restart the local service after 1024 matches.
            if (used.Count >= 1024) throw new LiveException(503, "session_limit");
            used.Add(request.SessionId); session = request; snapshot = null;
            return credentials = new(Token(), Token());
        }
    }
    public void Close(string id)
    {
        lock (gate) { if (session?.SessionId != id) throw new LiveException(409, "stale_session"); session = null; credentials = null; snapshot = null; }
    }
    public LiveCaller Authorize(string token)
    {
        lock (gate)
        {
            if (session is null || credentials is null || token.Length != 64) throw new LiveException(401, "unauthorized");
            int player = token == credentials.One ? session.PlayerOne : token == credentials.Two ? session.PlayerTwo : 0;
            if (player == 0) throw new LiveException(401, "unauthorized");
            return new(session.SessionId, player, token);
        }
    }
    public SafeSnapshot Read(LiveCaller caller, long? revision = null)
    {
        lock (gate)
        {
            if (Authorize(caller.Token) != caller) throw new LiveException(401, "unauthorized");
            if (snapshot is null || clock.GetUtcNow() - received > TimeSpan.FromSeconds(MaxAgeSeconds)) throw new LiveException(409, "stale_snapshot");
            if (revision.HasValue && revision != snapshot.Revision) throw new LiveException(409, "stale_revision");
            return snapshot;
        }
    }
    // Called only after existing Host-key middleware authenticated the narrow publication route.
    public SafeSnapshot ReadHost(string id)
    {lock(gate){if(session?.SessionId!=id||snapshot==null||clock.GetUtcNow()-received>TimeSpan.FromSeconds(MaxAgeSeconds))throw new LiveException(409,"stale_snapshot");return snapshot;}}
    public void Publish(SafeSnapshot value)
    {
        lock (gate)
        {
            if (session is null || value.SessionId != session.SessionId) throw new LiveException(409, "stale_session");
            if (value.Revision <= (snapshot?.Revision ?? 0)) throw new LiveException(409, "stale_revision");
            Validate(value, session);
            // JSON input owns these arrays; no callers may mutate stored instances.
            snapshot = value; received = clock.GetUtcNow();
        }
    }
    public static readonly string[] Phases = "Lobby StartingCountdown CityPreparation RallySpeech Cancelled AwaitingFinalEvaluation RoleTransition RallyComplete ElectionNightPending WaitingForBothPlayersReady CityReadyCountdown ElectionCounting PhoneSpendingPending PhoneSpending CityResultPending RunoffSpeech RunoffEvaluation CityResultDisplay ElectionNightComplete VictoryAnnouncement BalconySpeech WarehouseFinalPending WarehouseInteraction WarehouseAction MatchComplete SpeechPreparation".Split(' ');
    static void Validate(SafeSnapshot s, OpenSession roster)
    {
        bool Scores(Ideology? i) => i is not null && i.Values().All(v => double.IsFinite(v) && v >= 0 && v <= 100);
        bool Member(int p) => p == 0 || p == roster.PlayerOne || p == roster.PlayerTwo;
        bool Name(string? n) => n is { Length: >= 2 and <= 20 } && n.All(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_' or '.' or '\'');
        if (s.Players is not { Length: 2 } || s.Players[0] is null || s.Players[1] is null ||
            s.Players[0].NetworkId != roster.PlayerOne || s.Players[1].NetworkId != roster.PlayerTwo ||
            s.Players.Any(p => !Name(p.Name) || !Scores(p.Overall)) ||
            s.Phase is null || !Phases.Contains(s.Phase.Name) || !Member(s.Phase.Speaker) || !Member(s.Phase.Counterpropagandist) ||
            !double.IsFinite(s.Phase.RemainingSeconds) || s.Phase.RemainingSeconds is < 0 or > 120 || s.Phase.SpeechIndex is < -1 or > 1 ||
            s.Events is null || s.Events.Length > 16 || s.Events.Any(e => e is null || e.Sequence <= 0 || e.Sequence > s.Revision ||
                e.Kind != "phase_changed" || e.CityIndex is < -1 or > 2 || e.SpeechIndex is < -1 or > 1 || !Phases.Contains(e.Phase)) ||
            !s.Events.Select(e => e.Sequence).SequenceEqual(s.Events.Select(e => e.Sequence).Distinct().Order()))
            throw new LiveException(400, "invalid_projection");
        if (s.City is {} c && (c.Index is < 0 or > 2 || !new[] { "İzmir", "Konya", "Erzincan" }.Contains(c.Name) ||
            c.Population != (c.Name switch { "İzmir" => 150000, "Konya" => 120000, "Erzincan" => 75000, _ => -1 }) ||
            !Scores(c.Percentages) || Math.Abs(c.Percentages.Values().Sum() - 100) > .001)) throw new LiveException(400, "invalid_city");
    }
}
public sealed class LiveException(int status, string code) : Exception(code) { public int Status => status; public string Code => Message; }
