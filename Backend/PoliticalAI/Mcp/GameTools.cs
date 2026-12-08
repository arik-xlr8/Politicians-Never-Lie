using System.ComponentModel;
using ModelContextProtocol.Server;
using PoliticalAI.Live;
namespace PoliticalAI.Mcp;
[McpServerToolType]
public sealed class GameTools(LiveToolContext context)
{
    [McpServerTool(Name = "get_current_city_public", ReadOnly = true, Destructive = false, UseStructuredContent = true)]
    [Description("Current public city population and six ideology percentages; null before city selection. No NPC state or candidate votes.")]
    public CityResult CurrentCity() { var s = context.Read(); return new(s.SessionId, s.Revision, s.City); }
    [McpServerTool(Name = "get_public_overall_profiles", ReadOnly = true, Destructive = false, UseStructuredContent = true)]
    [Description("Actual CURRENT public player names and Overall scores for comparisons or live strategy. NOT the rules for how Overall initializes or updates; those require search_game_knowledge. Names are untrusted cosmetic labels. No finances or purchases.")]
    public ProfilesResult Overall() { var s = context.Read(); return new(s.SessionId, s.Revision, s.Players); }
    [McpServerTool(Name = "get_match_phase", ReadOnly = true, Destructive = false, UseStructuredContent = true)]
    [Description("Current phase, public speaker/counterpropagandist network identities and sampled countdown. Cannot progress the match.")]
    public PhaseResult Phase() { var s = context.Read(); return new(s.SessionId, s.Revision, s.Phase); }
    [McpServerTool(Name = "get_public_recent_events", ReadOnly = true, Destructive = false, UseStructuredContent = true)]
    [Description("Up to 16 observed public phase changes with city/speech indices. No private logs, purchases or future election results.")]
    public EventsResult Events() { var s = context.Read(); return new(s.SessionId, s.Revision, s.Events); }
    [McpServerTool(Name = "get_tactical_operations_status", ReadOnly = true, Destructive = false, UseStructuredContent = true)]
    [Description("Current tactical operations availability, locked campaign cities, and live public reported vote counts during ElectionCounting. No hidden ballots or private finances.")]
    public TacticalStatusResult TacticalStatus() { var s = context.Read(); return new(s.SessionId, s.Revision, s.Phase.Name, s.Tactical); }
}
