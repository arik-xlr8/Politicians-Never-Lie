> **Phase 1.5 current runtime:** OpenAI Responses replaces all local LLM inference. See `Backend/PoliticalAI/OpenAI/README.md` and `PHASE_1_5_OPENAI_API_MIGRATION_VERIFICATION.md`. Earlier provider/setup descriptions below are historical; do not start Ollama for this version.

# M1 live-state bridge

M1 is read-only. It adds no agent UI, tool execution, approval flow or gameplay inference. The existing CommanderService and BM25 index are retained. Knowledge content is still explicitly marked technical TEST DATA; game-rule completion belongs to M2.

## Trust path

`Client or Host MatchController.RequestLiveTool → Fusion source-authenticated RPC → Host LiveMcpBridge → localhost:5166/api/live/query → official MCP SDK → /mcp → typed public DTO → targeted Fusion response`.

- The Client never calls its localhost backend, receives a backend token, or chooses a player identity. Its only inputs are `LiveMatchTool` and an optional knowledge query.
- The Host validates `RpcInfo.Source`, current roster membership, transcript-session identity, increasing request ID and a per-player one-second rate limit. A public API request has a ten-second read deadline; this is unrelated to the unchanged **120-second critical gameplay evaluation deadline**.
- Response bytes are split into 300-byte pieces to fit Fusion's actual 512-byte RPC limit. Assembly validates session/request/part order/count and a 12,000-byte result ceiling. The query uses strictly decoded UTF-8, at most 300 bytes across Fusion (500 characters at the local MCP boundary).
- Only State Authority constructs `Projection`. It copies current city demographics, public names/Overall, phase/role/timer fields and up to 16 observed phase changes. It does not serialize MatchController, transcripts, NPCs, ledgers, budgets or purchases. No candidate vote counts are exported in M1, including already-public counts: this is a deliberately narrower permission surface, not fabricated election data.
- Snapshots publish at most once per second while two named participants are present. Requests and publishing are serialized by the Host bridge; concurrent requests may return a bounded `live_state_unavailable` response and can be retried. Timers are sampled, not client-authoritative clocks. Events are observed public phase transitions, not an exhaustive audit log.

## Bootstrap and authentication

**M6.1 portable startup:** the packaged Host now creates a process-local random key if none is configured, before creating a match/bridge, and its supervisor passes that environment to the owned backend. No manual shell step is needed for packaged players. Explicit preconfigured keys remain respected. The supervisor verifies authenticated `GET /api/live/health` with deployment contract `M6.1`, so an old or foreign-key backend cannot pass as compatible. It never kills an incompatible existing service. The Client package has no backend/key provisioning. The manual developer setup below remains applicable to unpackaged builds/Editor sessions; it is not the M6 player installation procedure.

Set the **same fresh, random 64-hex-character `PNL_MCP_HOST_KEY` environment variable only on the designated Host backend and Host game processes**. Do not put it in source, command-line arguments, player preferences, deployment.json, screenshots or Client packages. With no key, the bridge is disabled and live/MCP endpoints fail closed; existing gameplay and speech endpoints continue unchanged.

Example in a new Host PowerShell session (adjust executable path to a clean build compiled from M1):

```powershell
$bytes = New-Object byte[] 32
$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$rng.Dispose()
$env:PNL_MCP_HOST_KEY = ([BitConverter]::ToString($bytes)).Replace('-', '')
$backendDir = Join-Path $PWD 'Backend\PoliticalAI'
$backendDll = Join-Path $backendDir 'bin\Debug\net9.0\PoliticalAI.dll'
# Build first: dotnet build Backend/PoliticalAI/PoliticalAI.csproj
# Start only if localhost:5166 is free; do not start a duplicate backend.
$backend = Start-Process dotnet -ArgumentList ('"' + $backendDll + '"') -WorkingDirectory $backendDir -WindowStyle Hidden -PassThru
$game = Start-Process 'D:\PNL_Distribution\M1\Release\PoliticiansNeverLie.exe' -PassThru
$env:PNL_MCP_HOST_KEY = $null
```

The processes inherit the key before it is removed from the shell. Keep their normal STT/Ollama setup: each PC's STT is localhost:8765; PoliticalAI and Ollama remain on the designated Host. Client needs neither the key nor an MCP/backend service. This does not patch or rebuild One-Click distributions. An already-running Unity Editor does not inherit a subsequently set environment variable; use a fresh process for the Host test.

`/api/live/open` authenticates the Host key and binds a fresh GUID session to the two actual Fusion PlayerIds. Backend-generated random capabilities are unique per player and session. Only the Host receives them. `/api/live/publish` and `/api/live/close` also require the Host key. `/api/live/query`, every MCP HTTP request (including discovery) and `/api/commander/ask` require a valid capability. Public tool methods additionally require an exact `X-PNL-Revision` header; no identity/session parameters are accepted in tool schemas. Stateless official MCP transport rechecks authentication on every request, avoiding cross-player MCP session reuse.

All bridge/MCP/Commander access is loopback-only. Origin, forwarding headers and nonlocal Host headers are rejected. The existing speech endpoint is not migrated or otherwise changed. Capabilities authenticate a trusted local gateway, not arbitrary desktop users: compromise of the Host OS, environment, backend or game process is outside this trust boundary. No claim of protecting private Host memory from the Host itself is made.

## Revision/lifecycle rules

- Positive increasing snapshot revisions; duplicates and older revisions rejected.
- Session ID cannot be reopened in a backend lifetime; at most 1,024 sessions before service restart. New session rotates capabilities and discards prior state. Closed/foreign session publishes fail.
- A snapshot expires five seconds after backend receipt. No client-provided time extends freshness.
- MCP tool invocation and query completion both check revision/session. A revoked or superseded response cannot leave the gateway as a valid result.
- Disconnect cancellation stops serving and closes the live session. Destroyed Runner/game processes cannot continue publishing; abrupt shutdown is bounded by the five-second freshness lease. A new session immediately invalidates old capabilities. No persistent snapshot file is written.
- All ingestion DTOs reject unmapped members; bodies are limited to 16 KiB and nesting depth 12. Roster, names, phase enum, indices, finite scores, city population and 100% demographics are validated. Phase events have no arbitrary free-text field.
- Names and retrieved text remain untrusted data. No tool performs a gameplay action. Existing Commander mock guards remain for legacy fixtures; live evidence must instead match the authenticated caller's session and pinned revision. Legacy mock tools exist only in the excluded test assembly and are never registered in production.

## Five tool contracts

All game tools accept `{}` and use typed structured outputs with SDK-generated output schemas. Common envelope: `sessionId` (32-character nonsecret GUID), positive `revision`.

| Tool | Result | Bounds / source |
|---|---|---|
| `get_current_city_public` | `CityResult`: nullable `city {index,name,population,percentages}` | index 0–4; approved city identity/population; six finite 0–100 axes summing to 100; explicit null before city selection |
| `get_public_overall_profiles` | `ProfilesResult`: two `players {networkId,name,established,overall}` | authenticated roster, cosmetic 2–20 character names; six 0–100 public scores; established flag distinguishes no history |
| `get_match_phase` | `PhaseResult`: `phase {name,speaker,counterpropagandist,remainingSeconds,speechIndex}` | allowlisted current phase, roster identity or 0/no role; 0–120 sampled seconds; speech index -1–5 |
| `get_public_recent_events` | `EventsResult`: `events[] {sequence,kind,cityIndex,speechIndex,phase}` | at most 16 increasing observed phase changes; no private event text |
| `search_game_knowledge` | `{query}` → existing `KnowledgeSearchResult` / `KnowledgePassage[]` | nonempty query ≤500 characters at MCP; ≤3 BM25 passages, document/chunk IDs/line ranges, explicit TEST DATA/untrusted markers |

Axis field names here are `communist`, `capitalist`, `liberal`, `socialist`, `democrat`, `fascist`. This new public projection does not alter the separate existing speech-evaluation API or scoring rubric. The captured official SDK inventory is `Logs/M1/m1-tool-inventory.json`.

## Reproduction

1. `dotnet test Backend/PoliticalAI/Tests/PoliticalAI.Tests.csproj --no-restore --logger "trx;LogFileName=m1-backend.trx" --results-directory Logs/M1`
2. Copy production scripts into the existing disposable clone using `Tools/Verification/Restore-FinalPerformance.py`; copy **only** `Tools/Verification/LiveMcpSmokeProbe.cs` into that clone's Game scripts. Never add it to production Assets.
3. Unity batch invocation: `-projectPath <isolated clone> -executeMethod LiveMcpChecks.Probe -oneClickOutput <new probe folder> -batchmode -nographics -quit -logFile <new log>`.
4. Run `Tools/Verification/Run-LiveMcpSmoke.ps1 -Build <probe folder>` with localhost:5166 free. It generates a temporary in-memory key, starts the actual backend and two Fusion players, removes the key from the Client environment, exercises the five tools and writes JSON evidence. Microphone and real AI evaluation are disabled in this fixture; no LLM calls occur.
5. Fixture uses controlled public Overall/advance setup to avoid full campaigns, then the real Ready gate and new-session lifecycle. It is **not** a five-city gameplay acceptance test or physical two-PC test.
6. Remove probe drivers from the clone via Restore-FinalPerformance.py before compiling a clean build. Preserve existing verified packages.

For a future physical two-PC check, compile both peers from the same M1 source, configure the Host key as above, and invoke `RequestLiveTool` / subscribe to `LiveToolCompleted` from a development-only harness or debugger. Compare public city/name/Overall/phase changes across peers; disconnect/rejoin and verify old requests stop working. M1 intentionally adds no player-facing Commander panel. Three-tool LLM planning, complete game KB, ActionPlan validation, approval UI and impactful actions remain outside M1.
