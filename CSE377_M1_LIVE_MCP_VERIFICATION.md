# CSE-377 M1 — Live MCP game-state verification

Date: 2026-11-30. **M1 implemented and automatically verified.** No M2–M6, gameplay actions, approval UI, gameplay LLM calls, commits or pushes. This does not declare overall CSE-377 compliance: the instructor's C# MCP/theme acceptance and the later mandatory agent requirements remain separate.

Read before changes: `CSE377_MUST_COMPLIANCE_AUDIT.md` and `CSE377_DELIVERABLE_CHECKLIST.md`. Existing uncommitted VoiceFix.1 work was preserved.

## Delivered behavior

The production MCP server now exposes **exactly five distinct tools**, four reading authenticated live match projections and one retaining real BM25 retrieval. Three original mock tools were removed from production registration. Their fixtures were relocated to `Backend/PoliticalAI/Tests/LegacyMockGameTools.cs`, excluded by the existing production csproj, so prior regression coverage and mock safety checks remain available.

| Tool | Input | Typed structured output / actual source |
|---|---|---|
| `get_current_city_public` | `{}` | `CityResult`: current Host city index/name/population/six public percentages, or explicit `city:null` before selection |
| `get_public_overall_profiles` | `{}` | `ProfilesResult`: both stable network IDs, cosmetic names, established flags and six public Overall axes |
| `get_match_phase` | `{}` | `PhaseResult`: public phase, applicable speaker/counter identity, sampled phase/speech countdown and speech index |
| `get_public_recent_events` | `{}` | `EventsResult`: up to 16 observed public phase transitions with sequence/city/speech/phase |
| `search_game_knowledge` | `{query:string}` | Existing `KnowledgeSearchResult`: real BM25 passages, document/chunk IDs and source lines; still explicitly technical TEST DATA, not completed gameplay KB |

Official SDK-discovered input **and output** schemas: [m1-tool-inventory.json](Logs/M1/m1-tool-inventory.json). Full bounds, contracts, trust model, startup and reproduction instructions: [Live bridge README](Backend/PoliticalAI/Live/README.md).

### Host/client and privacy boundary

Both peers use `MatchController.RequestLiveTool`. Fusion sends the request to State Authority; the authenticated `RpcInfo.Source` determines the caller. There is no caller-selectable player ID. Only the Host contacts localhost PoliticalAI and holds bootstrap/session credentials. Client does **not** need an MCP service or Host credential and does not treat its localhost as the Host.

Host-generated state is an explicit allowlist, not serialized MatchController/ledger state. No NPC ideology/allegiance/support, transcript, balance, purchase or candidate vote total enters the projection. Future city election results are unavailable. M1 deliberately does not expose even currently public candidate vote counts; the recent-events tool supplies public phase history instead.

The backend requires a fresh Host process environment key, generates separate player/session capabilities, validates roster and positive monotonic revisions, expires snapshots after five seconds, rejects unknown DTO members, and checks freshness/revision again on tool delivery. MCP transport is stateless and authenticated on every HTTP request. Direct unauthenticated MCP/Commander access, forged selectors, Origin/proxy spoofing and stale session/revision requests fail closed. Nothing is persisted to a live-state file.

The existing CommanderService remains present and can consume authenticated live evidence through its SDK connection; a scripted-model integration test verifies that path. Its mock guard was not blindly removed: legacy test results still require explicit mock markers, while live results require authenticated matching session/revision. No runtime agent panel or inference invocation was added.

## Actual test evidence

| Check | Result / evidence |
|---|---|
| Backend compile and full focused suite | **104 passed, 0 failed, 0 skipped**: 11 live MCP cases, 29 speech cases, 25 Commander, 15 knowledge, 12 synthesis and 12 legacy RAG cases. [TRX](Logs/M1/m1-backend.trx). No real LLM calls. |
| Official MCP SDK discovery | Exactly five registered tools; all have object inputs and generated output schemas. Both player capabilities successfully invoke tools. |
| State updates | SDK tests change city, phase, Overall and events between revisions and observe updated values for both identities. No old 12,500 budget/mock constants are returned as live state. Lobby explicitly returns null city. |
| Authorization | Unauthenticated `/mcp`, `/api/live/query`, `/api/commander/ask`, wrong Host key, forged bearer, nonlocal/browser/proxy headers rejected. Tool argument `playerId` and extra gateway identity fields rejected. |
| Replay/lifecycle | Duplicate/older revisions, foreign session publish, stale revision query, six-second expired snapshot, closed session capability, repeated session open and old-session publish after a new open rejected. Simulated clock used. |
| Canary/malformed-input tests | Finance, hidden NPC ideology, future votes and private purchase canary fields rejected at ingestion; nested finance field, invalid percentages, oversized body/query rejected. Previously accepted public data remains clean. These are boundary tests, not an LLM adversarial benchmark. |
| Existing Commander integration | Real authenticated MCP + scripted model consumes `get_match_phase` and returns non-mock live evidence. Existing mock/RAG injection and synthesis regressions still pass. |
| Unity compile / existing deterministic checks | **PASS** in isolated clone. [Unity log](Logs/M1/unity-checks-probe4.log): Tasks 1–9B, city Ready, transcript/privacy, 120-second invalidation, 30-second review, election/phone/runoff, visual/audio checks and VoiceFix checks. No complete Ollama campaign rerun. |
| Real two-process multiplayer | **PASS Host and Client**, actual Fusion session and actual backend/SDK, **25 tool results per peer / 50 total** across lobby, preparation, speech, City 2 and a new session. See evidence below. |
| Binary / preservation | Clean Release has M1 bridge and preserved voice/finale types, no smoke/test drivers or profiling wrappers, Release diagnostics compiled out; gameplay constants retained. Production backend contains no legacy mock/test class. [Binary check](Logs/M1/clean-binary-checks.txt). |

### Two-process evidence and measurements

Successful run: `Logs/M1/multiplayer-e6d675051a8c4431befae8fc36bf8fec/`.

- [Host result](Logs/M1/multiplayer-e6d675051a8c4431befae8fc36bf8fec/host-result.txt), [Client result](Logs/M1/multiplayer-e6d675051a8c4431befae8fc36bf8fec/client-result.txt), [summary](Logs/M1/multiplayer-summary.json).
- Both ran on the local RTX 3070 machine in separate Windows processes, Host 1920×1080 and Client 1366×768. This was a protocol/state test, **not physical two-PC acceptance or a visual/performance benchmark**.
- Actual generated first city: **Erzincan, 75,000 voters**, demographics `37/4/3/39/9/8`. Next city: **İzmir, 150,000 voters**, `33/11/14/18/11/13`. Both sum to 100 and match the actual authoritative Cities array.
- Actual public names: **Çağrı / Şule**. Fixture changed Host public Overall to `47/22/31/25/63/2`; both peers obtained those values from MCP. This is controlled test setup, not a claimed speech score or change to scoring rules.
- All five tools worked in each of the five checkpoints. Host/client JSON was equal after excluding intentionally differing snapshot revision and sampled remaining time. RAG replies of 1,042 characters, including a long Turkish query, passed multi-part byte transport.
- The Host's private finance canary `847193` was absent from all 50 outputs. Other private categories are excluded by the source allowlist and backend nested/unmapped-field canary tests. No claim that every private Unity ledger was individually poisoned in the multiplayer fixture.
- Duplicate and stale-session Fusion RPCs produced no extra response. Actual inter-city Ready transition worked. Client departure still cancelled the Host match and revoked the bridge. A new two-peer lobby had a different backend session and clean Runner lifecycle; Client never inherited the Host key.
- **50 actual MCP tool handler samples:** mean **0.93 ms**, maximum **18.10 ms**, measured from official server logs. These are handler timings, **not end-to-end network latency, FPS or LLM latency**.
- Zero speech-evaluation or Ollama chat calls. Fixture disables physical microphone and points gameplay AI at an unused local endpoint, then disables the evaluator. No physical voice/STT acceptance is claimed.

The fixture seeds a public Overall profile and a completed-city boundary to avoid replaying six speeches or expensive AI campaigns. The subsequent Ready gate, next-city initialization, network requests, disconnect and new session use real production code.

### Problems found and corrected during verification

1. SDK default null omission removed the pre-city `city` field. Added explicit null serialization and a lobby contract regression.
2. Initial response chunks exceeded Fusion's real **512-byte RPC limit** on long RAG output. Replaced them with **300-byte chunks**, bounded query bytes, strict UTF-8 decode, 12,000-byte total assembly limit, part/request/session checks and a ten-second read-request fail-safe. The final two-process run verified long Turkish query/response transport. Gameplay timers were untouched.

Earlier failing runs remain under `Logs/M1/multiplayer-03a1ce0dc6ee46d9a3fb057ae15e3099` and `multiplayer-47e75c95d8e14c4795949e8996b39a7d`; they are not counted as passes.

## Build and source delivery

- **Clean Unity Release:** `D:\PNL_Distribution\M1\Release\PoliticiansNeverLie.exe`.
- Unity 6000.3.9f1 Windows x64, successful build/exit 0: [build log](Logs/M1/unity-clean-release.log).
- `Assembly-CSharp.dll` SHA256: `6E2562E28A0547D6012A7482BA8BA78D62B6005DD83DDCB945D8B229D0499ACB`.
- Unity's generated DoNotShip symbols were preserved separately at `D:\PNL_Distribution\M1\evidence\ReleaseSymbols`; clean build metadata identifies the M1 integration.
- Runtime gameplay version label remains `VoiceFix.1`; identify this M1 test artifact by its directory/hash/report. No unrelated UI/build-label change was made.
- Temporary Probe/Probe2/Probe3/Probe4 folders are **verification-only, not deliverables**. Production Assets never contained the smoke probe. The isolated clone was restored without probes before the clean Release build.
- Existing VoiceFix Development/Release and One-Click Host/Client game DLL hashes match their previous verified values: [preserved-builds.json](Logs/M1/preserved-builds.json). The 14 pre-existing VoiceFix source/report/test files are byte-for-byte unchanged: [voice-source-preservation.json](Logs/M1/voice-source-preservation.json). Large distribution packages were not rebuilt.

Changes are confined to the new `LiveMcpBridge`, `MatchController.LiveMcp` partial, one Spawned attachment, backend `Live/` contracts/store/auth/gateway, the four replacement game tools, RAG authorization/structured output, minimal Commander live-context support, and focused tests/docs. The existing speech-evaluation API, rubric, model and gameplay implementations are unchanged.

## Remaining limitations and manual checks

- **Startup configuration is required:** Host backend and Host game must inherit the same fresh `PNL_MCP_HOST_KEY`; Client must not receive it. Without it, M1 is disabled/fails closed while existing gameplay stays functional. Follow the bridge README. Prior One-Click packages have not been silently updated.
- Live projection begins only after two registered named players are present. No fabricated lobby city/profile is substituted. Snapshots are sampled at up to 1 Hz; countdowns are sampled phase/speech timers (zero when no phase timer applies), and events are a bounded observed history.
- Busy simultaneous read requests may receive `live_state_unavailable`; callers retry after the one-second rate limit. Graceful disconnect closes the session; abrupt process destruction relies on the five-second freshness lease. A new session immediately invalidates old capabilities. This assumes a trusted Host OS/process, not protection from a compromised Host.
- Read-only public facts are intentionally narrower than the game's full UI. No vote-count or finance tool is added. No model-side identity parameter exists.
- M2 game-knowledge content, live compound LLM demonstrations, ActionPlans, Approve/Reject and the full course evaluation corpus remain deferred. The scripted-model test is **not** a real-LLM agent demonstration.
- Physical two-PC acceptance remains manual: use the same M1 source/build on both PCs; configure key only on Host, join normally, invoke the read API from a development harness/debugger on each peer, compare city/phase/public Overall, exercise Ready and disconnect/rejoin, and verify Client works without a backend/key. Continue using each PC's existing local STT and Host Ollama. No player-facing agent panel was added in M1.

Reproduction commands and temporary fixture setup are in [Live bridge README](Backend/PoliticalAI/Live/README.md). No unresolved failure remains in the exercised M1 automated checks. No commits or pushes were performed.
