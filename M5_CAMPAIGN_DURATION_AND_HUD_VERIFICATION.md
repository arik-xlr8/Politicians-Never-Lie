# M5.1 — shorter campaign and private PartyCredits HUD

Status: **automated verification complete**, 2026-11-30. Physical two-PC/microphone acceptance remains manual. M5 only; no M6 packages, commits or pushes. Existing M1–M4, VoiceFix and earlier work were preserved.

## Approved behavior

| Contract | Before | M5.1 |
|---|---|---|
| Stage speeches per player per city | 3 | 1 |
| Alternating slots per city / campaign | 6 / 30 | 2 / 10 |
| Stage and simultaneous counterpropaganda maximum | 60 s | 90 s |
| STT segments per role per full slot | 4 × approximately 15 s | 6 × approximately 15 s |
| Review intervals per city | 5 × 30 s | 1 × 30 s |
| After final slot | Final evaluations → summary | Same; directly after slot 2, no extra review |
| Donation opportunities per player | 15 | 5 |
| Theoretical donation ceiling | 15,000 PC | 5,000 PC |
| Local balance display | Economy/phone panels | Persistent private top HUD beside timer |

Unchanged: five cities, independent random first speaker per city, 15-second preparation, 10-second summary, four both-player Ready gates and 3-second countdowns, early End Speech, 120-second atomic invalidation, first Overall initialization and later 80/20 updates, 100 NPCs, 6-metre influence radius/caps/formulas, election counting/spending/runoff, balcony and warehouse. Balcony remains **60 seconds**, runoff **30 seconds**. No AI model or rubric change.

At full speech durations, total stage-window time falls from 1,800 to 900 seconds; review time from 750 to 150 seconds. That removes 25 minutes of scheduled campaign time, excluding evaluations, early endings and player-controlled Ready waits. It is not a measured match duration.

## Implementation

- `Assets/Game/Scripts/Networking/MatchController.cs`: 90-second deadline, two slots; ten public validity entries. Existing finalization and city-transition branches already use `SpeechesPerCity`, so their authority and sequencing were retained.
- `Speech/RallyTranscriptLedger.cs`: bounded 90,000-ms/six-segment ledger. Ordering, authenticated ownership, final sealing and duplicate/stale rejection remain unchanged.
- `Speech/RallyMicrophone.cs`: only three M5 changes: six-segment queue limit, 91-second capture buffer (90 plus existing one-second margin), development segment counter. The shared voice reader, device ownership, overlap handling, STT service/model and cleanup are unchanged. Exact pre-M5 copy is in `Logs/M5/RallyMicrophone.cs.before`.
- `Networking/MatchController.Audience.cs`: six endpoint samples and six accepted audience segment indices. Influence formula, preview/atomic commit and rollback unchanged.
- `Networking/MatchController.AI.cs`, `Networking/RallyAudienceState.cs`, `AI/RallySpeechHistory.cs`: valid slots 0–1; ten owner history records (one stage plus one counter per city). No invented extra results.
- `Networking/FusionLauncher.UI.cs`: `/2` label; one stage/counter selector and one stage-summary row; read-only `match.OwnPartyCredits` card at `(932,20,160,102)` logical pixels, 16-pixel gap before the unchanged 148×102 timer. Assistant button fits the preceding gap with a two-line label. Removed redundant current-balance line from Economy; receipts/donation totals remain. The private phone menu retains its contextual balance/availability feedback.
- `Backend/PoliticalAI/Speech/SpeechEvaluator.cs`: identities accept slots 0–1 and segments 0–5; final transcript limit becomes 12,293 characters (six 2,048-byte segment maxima plus five spaces). Model, parsing, scoring and critical deadline are unchanged. Runoff ordinals 0–1 remain valid.
- `Backend/PoliticalAI/Live/LiveStateStore.cs`: public projection/event speech indices now bounded to −1..1; updated bridge contract documentation. No new public financial fields or MCP tools.
- Updated inherited campaign/history/timing fixtures, and added `Assets/Game/Editor/M5Checks.cs`, backend `M5Tests.cs` and the M5 live-projection regression.

The latest authoritative spec is at the repository root: [`Politicians_Never_Lie_Guncel_Gameplay_Spec_2026-11-29.md`](Politicians_Never_Lie_Guncel_Gameplay_Spec_2026-11-29.md). Its active rules and M5 addendum were updated. Older verification reports and recorded M4 outputs are historical evidence and were not rewritten to claim new results.

## RAG and M1–M4

Exactly five MCP tools remain. Only approved campaign/economy documents changed; the allowlist, live authorization, visibility filter, model tool selection, ActionPlan schema, Approve/Reject and authoritative execution gates are unchanged.

| Updated public document | Current source/chunk identifier |
|---|---|
| `Approved/campaign-v1.md` | `chunk-0001-d761ba3c4af4` |
| `Approved/economy-v1.md` | `chunk-0001-44662e204acb` |

Full paths, source lines and SHA256 values: [`Backend/PoliticalAI/KnowledgeBase/PUBLIC_RULES_INVENTORY.md`](Backend/PoliticalAI/KnowledgeBase/PUBLIC_RULES_INVENTORY.md). The corpus still contains 16 documents/16 chunks. The existing first-line M2 approval marker is preserved for parser compatibility; the content explicitly identifies the approved M5 revision. BM25 is rebuilt at backend startup: **restart the updated backend**. Old One-Click packages still contain the old rules and are not M5 packages.

No new real-Ollama campaign or M4 benchmark was run. M4's recorded model-quality limitations remain; source-hash assertions tied to its old source are historical, not a current M5 acceptance suite. Current deterministic backend tests exercise MCP SDK discovery/calls, live authorization, RAG, runtime Commander with controlled model responses, critical-work priority, schema validation, malformed/adversarial inputs and ActionPlan rejection paths.

## Actual verification evidence

| Check | Result / evidence |
|---|---|
| Backend | **144/144 passed**, zero skipped: `Logs/M5/tests/m5-backend-final144.trx` |
| Unity compile/full inherited focused chain | PASS: `Logs/M5/clean-builds.log`; M5 plus Task 1–9B, Ready, atomic timeout, immutable votes, phone/runoff/finale, UI/audio/animation, VoiceFix and M1–M3 checks |
| 90-second transcript bounds | Both independent roles, six segments, exact 90,000-ms final; early ends at 1, 15,000, 60,001, 75,000 and 89,999 ms; duplicate rejection and final sealing (`M5Checks`) |
| Long history | Six maximum-size Turkish transcript segments plus reasons round-trip through bounded private history chunks (`RallyPhaseGChecks`) |
| Five-city Overall/donations | 64 deterministic five-city simulations; ten awards, five valid stages per player, persistent six-axis 80/20, duplicate awards rejected, 495,000 immutable voters (`RallyCampaignChecks`) |
| Invalid turns / deadlines | Ten-slot fixture with five valid/five invalid slots; preview isolation, no invalid donation/Overall/influence/budget mutation, locked-vote immutability; 119/119.99/120/120+ boundary checks (`RallyPhaseFChecks`) |
| Live MCP | Both authenticated capabilities receive 90-second/slot-1 phase; obsolete slot 2 rejected; existing forged/stale/canary tests pass |
| Real Fusion campaign | **PASS on both processes**, `Logs/M5/network/b766a99c0d524cd5b876ebd8cb5fbbb3/` |
| Campaign accounting | Each peer observed slots `(0,0)…(4,1)`, five reviews, five summaries, four Ready gates, five owner stage receipts; no third slot. `Logs/M5/multiplayer-summary.json` |
| Host authority / lifecycle | Deterministic random first-speaker draw checked each city; stable player objects/role swaps, duplicate final completion rejected, old-city result rejected, client has no Host audience/locked-vote ledger; disconnect cancels and client shuts down |
| Balance | Host donations **3,494 → 3,194 PC**, Client **3,485 → 3,185 PC** after each authorized 300-PC purchase; distinct private receipts, no opponent balance in UI |
| Voice + STT | **PASS both peers**, `Logs/M5/voice/multiplayer-a0a7becc1feb414dbc8d1d09f8e6edc9/`: stage/counter roles swapped, near/far post-mixer audio, synthetic shared microphone plus local HTTP STT, failure recovery, duplicate/self/stale rejection, ACK recovery, disconnect and fresh-session cleanup |
| Clean artifacts | PASS: `Logs/M5/clean-artifacts.txt`; no temporary probe types, Release debug UI stripped, preserved timing constants and systems, only approved backend corpus |
| Final source preservation | `Logs/M5/final-preservation.json`: M3 assemblies and frozen M4 prompt corpus unchanged; microphone differs only in the three documented duration lines; all current game scripts match clean-build input |

The real network campaign uses controlled labeled evaluation records and accelerates phase timers; speech windows end early through the ordinary owner path. Each networked speech deadline is asserted to be exactly `90 × TickRate` ticks. Six-segment full-duration acceptance is automated at ledger/backend level, not a claim of an uninterrupted physical 90-second microphone test.

Voice fixture measured nonzero post-mixer peaks around 0.0565 for stage voice, and counter voice around 0.0568 near / 0.0342 far, with far attenuation gain around 0.458. It uses synthetic tones, not physical microphone/speaker acceptance. Approximately 59 FPS in those capped fixture samples is not a performance-headroom benchmark.

### Screenshots inspected

All four are actual Unity rendered captures from the passing two-process fixture:

- [Host rally, 1920×1080](Logs/M5/network/b766a99c0d524cd5b876ebd8cb5fbbb3/host-credits-rally.png): 600 PC, 90-second timer, counter role.
- [Client rally, 1366×768](Logs/M5/network/b766a99c0d524cd5b876ebd8cb5fbbb3/client-credits-rally.png): 611 PC, 90-second timer, stage role/End Speech.
- [Host purchased, 1920×1080](Logs/M5/network/b766a99c0d524cd5b876ebd8cb5fbbb3/host-credits-purchased.png): 3,194 PC, existing election presentation.
- [Client purchased, 1366×768](Logs/M5/network/b766a99c0d524cd5b876ebd8cb5fbbb3/client-credits-purchased.png): 3,185 PC; future cities remain “Not revealed”.

No overlap with timer, city/Overall panels, assistant or results area in final captures. Early screenshot review exposed assistant-button overlap; it was fixed and recaptured. Earlier fixture attempts are retained: missing player name prevented startup, then repeated simulated E presses closed the Client phone while awaiting acknowledgment. These were corrected in the removable driver, without weakening production validation.

## Economy assessment — no rebalance applied

Initial credits remain zero. Valid stage awards remain `round(5 × (quality + mean audience support))`, clamped 0–1000; counterpropaganda and invalid turns give no stage donation. Five successful stages now fund five election opportunities. Example only: quality 50 and mean support 50 on every stage would produce 2,500 PC; this is not a prediction of model output.

| Spending pattern across five cities | Cost |
|---|---:|
| Cheapest 300-PC choice each city | 1,500 PC |
| 500-PC choice each city | 2,500 PC |
| 800-PC choice each city | 4,000 PC |
| 1,200-PC choice each city | 6,000 PC (above new ceiling) |
| 2,000-PC choice each city | 10,000 PC (above new ceiling) |
| All five choices in one city | 4,800 PC |

Buying every choice in all cities costs 24,000 PC. The new maximum funds one complete 4,800-PC city bundle, versus three under the former ceiling. Existing one-of-each restrictions, effect ranges, diminishing counter influence and +10-point spending cap remain intact. Thus spending becomes materially scarcer, especially after invalid/silent speeches. Recommend measuring purchase distribution and unspent balances in final QA before considering a separately approved rebalance; none was implemented. Existing generic 15,000-PC ledger/receipt safety ceilings remain compatibility bounds, not new starting funds or earning opportunities.

## Clean deliverables

- Development: `D:\PNL_Distribution\M5.1\Development\PoliticiansNeverLie.exe`
- Release: `D:\PNL_Distribution\M5.1\Release\PoliticiansNeverLie.exe`
- Updated backend/RAG: `D:\PNL_Distribution\M5.1\BackendFinal\PoliticalAI.dll`
- Each Unity build contains `BUILD_INFO.txt` identifying M5.1 and `AUDIO_CREDITS.txt`. No verification drivers ship.
- Development gameplay assembly SHA256: `FD7607FBAA229805921363D11F9C22549C300D612578D74B7EC1B4101FB4600B`.
- Release gameplay assembly SHA256: `A6AE01B1DC6CAC19BF951B32279BFC550943D2B48ED08303AA617AFDA8427E6F`.

Prior One-Click, VoiceFix, M1, M2 and M3 build assemblies match their recorded hashes. Probe folders are test-only and must not be distributed as clean builds. This is not automatic packaging; copy the whole chosen Unity folder, not just its EXE. Run the updated backend on the Host with the existing documented localhost configuration and trusted bridge environment; retain local STT on each PC and local Ollama on the Host. See `Backend/PoliticalAI/Live/README.md` and existing deployment instructions. Do not combine one old six-slot client with an M5 Host.

## Reproduction and remaining manual checks

1. Backend: `dotnet test Backend/PoliticalAI/Tests/PoliticalAI.Tests.csproj --no-restore`.
2. Unity isolated checks: stage current sources with `Tools/Verification/Restore-FinalPerformance.py`; run `M5Checks.Verify` in `Logs/Task6/CleanProject` using Unity 6000.3.9f1 batch mode. Never inject drivers into production Assets.
3. Network fixture: `Tools/Verification/Stage-M5-Probe.py`, then `M5Checks.Probe -m5Output <new folder>`; run `Run-M5Campaign.ps1 -PlayerPath <probe exe>`. Controlled fixture sources: `M5CampaignSmokeProbe.cs` and `RallyVoiceSmokeProbe.cs`.
4. Voice: `Run-RallyVoiceSmoke.ps1 -Build <probe folder> -Output <absolute new evidence folder>`; no physical microphone claim.
5. Clean builds: restore again to remove probes, then `M5Checks.Deliverables -m5Output <new folder>`. Build method refuses overwriting an existing EXE. Inspect assemblies with `Verify-M5Artifacts.ps1`.
6. Physical two-PC QA: use the same M5 build on both PCs, updated Host backend and independent localhost STT. Speak through 15/60/75/90-second boundaries in both roles; check the final word and transcript ordering, simultaneous audible voice and role changes. Test early end and natural timeout, one review then summary, Ready reset, both display-name identities, private credits after each award/purchase, notebook/assistant/phone interactions and Tab at both resolutions. Verify M3 proposal approval/rejection using current RAG. Repeat disconnect/new-room cleanup.

No blocking M5 failure remains in the executed automated checks. Unity reported that native symbols were not uploaded because no Unity Cloud access token was present; local builds succeeded and cloud upload is not required. Unperformed: physical two-PC acceptance, physical 90-second capture, full real-Ollama campaign, and a new model-quality/latency benchmark. Longer final text may increase inference latency; the 120-second rule remains enforced rather than silently extended. Deferred Phase B semantic limitations and licensing/public-release concerns remain as previously documented. No gameplay economy, model, authority, audio transport or finale changes were made to address those limitations.
