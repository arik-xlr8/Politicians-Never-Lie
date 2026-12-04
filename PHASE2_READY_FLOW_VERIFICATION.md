# Phase 2 — Ready-based game flow verification

4 December 2026. **IMPLEMENTED AND AUTOMATICALLY VERIFIED.** Physical two-PC microphone and visual acceptance remain manual. No commit, push, merge, provider change or gameplay rebalance.

## Baseline and isolation

- Baseline: `D:/PNL_Distribution/Phase1_5_OpenAI_v1/Source`, branch `revision/phase1-5-openai`, commit `32f670678e2cc277e714c5ce43338410faf38396` **plus its complete verified uncommitted Phase1/1.5 overlay**. Bare M6/Classic60 was not substituted.
- Read the complete `PHASE_1_5_OPENAI_API_MIGRATION_VERIFICATION.md`. Baseline Host and Client both have game DLL SHA256 `d2262fb6801d315f371bd0d7d74a05823fe5c65a7c6235d65989b01c31793a9d`.
- New branch `revision/phase2-ready-flow`; source `D:/PNL_Distribution/Phase2_ReadyFlow/Source`. `evidence/phase1-5-baseline-overlay.json` records 91 copied overlay/config files. Baseline overlay and previous package hashes remain unchanged. Academic, Classic60 and M6 distributions were not touched.
- Source hash comparison: only **three Unity runtime files** changed; 71 other runtime files unchanged. All art, scenes, prefabs, resources and project settings retain baseline bytes. Unity's orphan `.pdb.meta` deletion and newline-only ShaderGraph settings rewrite were restored after building; no meaningful configuration was reverted.

## Ready transitions

| Boundary | Previous passive wait | Phase 2 behavior |
|---|---|---|
| Lobby -> first preparation | 5 seconds after lobby Ready | Both lobby Ready plus genuine AI readiness enters preparation immediately |
| Preparation -> first speech | 15 seconds | Untimed preparation; both Ready start speech 1 |
| First speech -> second speech | 30-second result review | Required stage/counter evaluations must resolve atomically; untimed results review; both Ready start speech 2 |
| Second speech -> next city | 10-second summary, separate Ready gate, 3-second countdown | Untimed summary is the single exit gate; both Ready load the next preparation directly |
| Third city summary -> election | 10-second summary | Both Ready enter the existing election sequence |

There are **nine campaign gates**: preparation, first-slot review and summary for each of three cities (plus the existing initial lobby acknowledgment). The city summary and next-city gate are merged. Preparing the newly loaded city remains its own intentional gate before the next first speech. No `WaitingForBothPlayersReady`/`CityReadyCountdown` intermediate state is entered. Their serialized enum values remain reserved for compatibility, not reused for another meaning. Passive duration constants are zero and these phases use `TickTimer.None`.

Each Host-authorized request checks session, city, speech, phase, gate revision, authenticated Fusion source and active roster membership. The caller never supplies another player's identity. Both players must be present and Ready. Every gate clears readiness and advances its revision; starting a speech, entering a city, entering election and cancellation clear it. Old, duplicated, wrong-session or wrong-phase RPCs cannot ready the next gate.

**Ready during AI evaluation is rejected rather than buffered.** The player explicitly presses Ready after the result or invalid-turn decision. This avoids silently accepting approval before feedback is available. A pending outcome or `FinalEvaluationPending` cannot open a gate. Existing AI120, atomic stage/counter commit/discard, stale-response rejection and disconnect cancellation remain unchanged.

UI uses existing modern cards, compact semantic Ready button and custom names. Both statuses are visible on each gate. Speech review still opens the existing notebook; its Close button says `Close / Ready screen`. The Ready control is not drawn beneath notebooks, transcript modals, assistant/debug panels or phone menus. Existing Tab edge handling and input clearing remain; the button also respects the existing same-frame UI-toggle guard. No UI redesign.

## Preserved contracts

Three randomized cities: İzmir150000, Konya120000, Erzincan75000; total345000; all six permutations verified. Two slots per city, one30-second stage speech per player, six stage slots total. Two15-second STT segments per role and six evaluation records per slot. Early End Speech, 100 NPCs, public city ideologies, private finances, immutable votes, Overall80/20, donations and all election/spending/runoff/finale formulas are unchanged. Election counting30, phone15, balcony60, other active election/finale timers, AI120 and FPS60 remain.

`SpeechEvaluator.cs`, `SpeechRubric.cs`, `OpenAiResponses.cs` and `CommanderService.cs` are byte-identical to Phase1.5. Rubric SHA256 `e4d2ed244e29e1c946d1394700b9765e63c5cb8f7831477bb7894d0cf9e79a80`. Local Whisper, voice transport/attenuation and audio assets are unchanged. No Ollama runtime or fallback.

Only public campaign/timeout RAG descriptions were updated. The deployment compatibility marker is `Phase2.ReadyFlow.1` so the supervisor rejects an older backend carrying obsolete public rules. Provider/models/authentication are unchanged. Host backend alone reads the existing Windows User `OPENAI_API_KEY`; no key is requested, printed, stored or packaged. Client has no backend/key requirement.

## Actual verification

All evidence below is relative to `D:/PNL_Distribution/Phase2_ReadyFlow/evidence`.

| Test | Result and evidence |
|---|---|
| Backend tests | **162/162 passed**, `backend-phase2.trx`: OpenAI typed schema/failure/deadline, MCP/RAG authorization, approval, privacy and stale-state regressions |
| Unity compile/full inherited checks | PASS, `unity-clean-builds.log`: Task1–9B/visual/UI/VoiceFix/M1–M5 chain; passive assertions updated to the approved revision while active timing, population, voting and privacy checks retained; `Phase2ReadyChecks` allowlist and timing checks |
| Full actual Fusion campaign | PASS both peers, `campaign-campaign-9f4f9ff7684940dfb2f3d3b11cdb7c2e`: three cities, six speeches, nine gates; none/one/both Ready, duplicate requests, revision/session rejection, per-gate reset; AI barriers; three immutable snapshots totaling345000; three elections/purchases; majority winner; balcony, warehouse, MatchComplete. Controlled scoring and accelerated active clocks, not a full paid API campaign |
| Early direct RPC + summary disconnect | PASS, `campaign-disconnect-summary-8c56d6cd5fe8485f985194854978a55a`: direct premature Ready RPCs as well as local method rejection; summary preserves locked history; disconnect cancels without a winner |
| Atomic timeout, real peers + simulated clock | PASS, `ready-invalidation-timeout-042eb2704e3e4f8e81da810215f4a5fa`: valid first slot at119.99s; incomplete second slot stays Pending at119.99s and becomes Invalid at120s; partial stage final discarded; balances/Overall/NPC state unchanged; late result cannot commit; both Ready progress through summary to next preparation; disconnect still cancels |
| Backend failure | PASS, `ready-invalidation-service-f2c0fc9d8e8740629cb34b1e2546b1c1`: controlled HTTP502 fails only the atomic slot, own Invalid views on both peers, no surviving effects or frozen gate |
| Real OpenAI + packaged backend + Fusion | PASS, `packaging/real-fusion-82bbde8e5b1340b29dac63ea3b3435f6`: actual authoritative30-second slot, four segment and two final API evaluations, both peers Valid, premature Ready cannot bypass evaluation; authenticated service health and duplicate-package lease; supervisor stopped cleanly. Synthetic transcripts, not physical microphone speech |
| Voice/STT and fresh session | PASS, `multiplayer-30264fe996e24fb7af01b1df26136232`: Host↔Client, both roles, near/far, real PCM/Fusion/mixer playback; synthetic shared mic/STT; failure recovery; no self/duplicate/stale playback; role swap; disconnect and new two-peer lobby with no duplicate Runner. Stage gain1; counter gain~1 near/~0.457 far |
| Whisper unit tests | **11/11 passed**, `stt-tests.txt`: real local Small CPU INT8 generated silence plus boundaries/order/malformed WAV/cleanup. Expected error-case stderr causes PowerShell NativeCommandError formatting; unittest explicitly reports OK. No microphone recording or audio persistence |
| Portable service regression | PASS, `service-tests.txt`: local STT, protected backend access, old-version/foreign-key/occupied-port rejection, Client Host-selection rejection, retry, owned child/grandchild cleanup; two bounded real API readiness probes |
| Untouched clean Release startup | PASS both packages, `packaging/clean-startup/results.txt`: restricted PATH, no inherited gateway key, Turkish/space Client path, independent STT health, parent-exit cleanup |
| Compiled clean delivery | PASS, `packaging/compiled-package-checks.json`: Release=Host=Client DLL; constants3/30/2/2/6/120/60. `probe-isolation.json`: **1339 identical production methods**,161 probe-only methods; only generated script registry differs. No temporary drivers in Development/Release/Host/Client |
| Source/package integrity | PASS, `source-preservation.json`, `package-safety.json`, `post-test-integrity.json`:6158 delivered files, no unexplained key-pattern matches, no source/PDB/test-driver/Ollama payload; Client has no PoliticalAI. Three broad pattern matches in unchanged .NET CoreLib were verified against baseline hashes, not treated as secrets. Whisper runtime files are byte-identical; all new package hashes unchanged after tests |

Real API speech round-trip times: **4.673s mean, 4.250–5.059s range**, six evaluations. End of speech to both finals/Ready review: approximately9.4s. This includes actual HTTP time, not an independently measured provider compute time. Total successful calls this phase: **10** (6 scoring +4 small readiness probes), 7001 input tokens (6859 cached), 1451 output tokens. No full paid campaign or repeat scoring benchmark. These small samples are not a latency guarantee. See `api-metrics-summary.json` and sanitized usage JSONL files.

The initial temporary probe compile used an invalid assignment to Fusion's readonly RpcInfo.Source; switching the test driver to the SDK FromLocal constructor resolved it. One initial historical timeout fixture failed to connect because it predated required player names. The driver was corrected, Probe2 built, and both timeout/failure runs passed. It was not a gameplay failure. The successful full campaign and voice tests were not unnecessarily repeated; `packaging/original-probe-isolation.json` confirms their original probe production IL also matches the final clean build. Test screenshots from hidden batch windows were black and **are not claimed as visual evidence**; layout assertions and functional Tab/GUI eligibility checks passed, final visual readability remains manual.

## Deliverables

- Portable Host: `D:/PNL_Distribution/Phase2_ReadyFlow/Host/PoliticiansNeverLie.exe` —1147216970 bytes for the complete folder.
- Portable Client: `D:/PNL_Distribution/Phase2_ReadyFlow/Client/PoliticiansNeverLie.exe` —1039213842 bytes for the complete folder.
- Clean Development: `D:/PNL_Distribution/Phase2_ReadyFlow/Development/PoliticiansNeverLie.exe`.
- Clean Release: `D:/PNL_Distribution/Phase2_ReadyFlow/Release/PoliticiansNeverLie.exe`.
- Release/Host/Client `Assembly-CSharp.dll`: `c2cd39be7665f6e7ec59f8a8c55a0d5230bd3ce6de60808333bc6542f6dc5e10`.
- Temporary Probe/Probe2 and HostProbe fixtures exist only outside deliverable folders, under versioned verification/evidence locations. Four temporary script drivers and their metadata were moved out of Unity Assets before clean builds. No previous verified build was overwritten.

## Manual two-PC checklist and limitations

1. Transfer the **entire** new Host folder to PC1 and Client folder to PC2. Do not mix package versions. Host retains its Windows User API key; Client needs no key/Ollama/Unity/Python installation. Internet is required for Photon and Host OpenAI. Local STT remains localhost8765 per PC, backend localhost5166 on Host. Do not expose these services publicly.
2. Create/join the same room with distinct names. Once services are ready, both lobby Ready should open preparation immediately. Neither player Ready and just one Ready must hold preparation indefinitely; second Ready starts the30-second speech.
3. Speak simultaneously, verify clear amplified stage voice and near/far counter voice, exact STT history and early End Speech. While AI is pending, advancement must be unavailable. Once results appear, close the notebook/popup to reach Ready. Check Tab/cursor and movement at1920×1080 and1366×768.
4. Verify first-slot Ready starts speech2 without a review countdown. City-summary Ready must load the next preparation directly with both flags reset, with no extra Ready screen/countdown. Repeat all three cities. Third summary Ready goes to election night.
5. Confirm phone privacy, unchanged30-second count/15-second spending, winner-by-two-cities, balcony/warehouse/WIN and menu return. Disconnect at a gate must cancel; start a fresh session and check no stale Ready.
6. Check repeated clicking/keyboard activation cannot advance alone or carry to a later gate. Open transcript/assistant/debug panels and verify Ready cannot be clicked underneath. Manually inspect compact controls, public ideology/Overall and own-only results on both displays.
7. API quota, internet and provider outages remain external dependencies. Do not intentionally consume two-minute failures repeatedly; automated injected-clock evidence covers timeout semantics. If neither player confirms Ready, waiting is intentional. Physical two-PC/audio and interactive screenshot acceptance were **not** performed in this phase.

Existing audio licensing/provenance limitations remain unchanged; these are local test packages, not a public-release clearance. No remaining known automated gameplay failures. No next phase implemented.

## Changed files and reasons

- `MatchController.cs` and `.Campaign.cs`: replace passive timers with revisioned Host Ready gates, atomic evaluation barrier, merged summary/next-city exit and readiness cleanup.
- `FusionLauncher.UI.cs`: existing gate card for preparation/review/summary, statuses/compact Ready, notebook close guidance and click eligibility guard.
- Public campaign/timeout knowledge and current-spec/README headers: accurately describe the approved new flow; no scoring/advisor prompt redesign.
- Backend health + supervisor compatibility and tests: prevent reusing a Phase1.5 backend with old public rules. Security and provider implementation unchanged.
- Editor assertions: replace superseded passive-timer expectations; add `Phase2ReadyChecks`. Tools: focused fixtures, new isolated packager and compiled-delivery verifier.

Baseline-relative changed files (metadata-only editor rewrites restored):
- `Assets/Game/Editor/LiveMcpChecks.cs`
- `Assets/Game/Editor/MatchInitializationChecks.cs`
- `Assets/Game/Editor/OneClickBuild.cs`
- `Assets/Game/Editor/RallyCampaignChecks.cs`
- `Assets/Game/Editor/RallyCityReadyChecks.cs`
- `Assets/Game/Editor/RallyElectionChecks.cs`
- `Assets/Game/Editor/RallyPhaseGChecks.cs`
- `Assets/Game/Editor/RallyTurnChecks.cs`
- `Assets/Game/Editor/RevisionPhase1Checks.cs`
- `Assets/Game/Editor/VisualPhase4Build.cs`
- `Assets/Game/Scripts/Networking/FusionLauncher.UI.cs`
- `Assets/Game/Scripts/Networking/MatchController.Campaign.cs`
- `Assets/Game/Scripts/Networking/MatchController.cs`
- `Backend/PoliticalAI/KnowledgeBase/Approved/campaign-v1.md`
- `Backend/PoliticalAI/KnowledgeBase/Approved/timeout-v1.md`
- `Backend/PoliticalAI/Live/LiveEndpoints.cs`
- `Backend/PoliticalAI/Tests/LiveMcpTests.cs`
- `Politicians_Never_Lie_Guncel_Gameplay_Spec_2026-11-29.md`
- `README.md`
- `Tools/Deployment/Supervisor/ServiceSupervisor.cs`
- `Tools/Deployment/Test-RevisionPhase1RealFusion.ps1`
- `Tools/Deployment/Tests/Program.cs`
- `Tools/Verification/M6AIStabilitySmokeProbe.cs`
- `Tools/Verification/RallyPhaseFSmokeProbe.cs`
- `Tools/Verification/RallyVoiceSmokeProbe.cs`
- `Tools/Verification/RevisionCampaignSmokeProbe.cs`
- `Tools/Verification/Run-M6AIStability.ps1`
- `Tools/Verification/Run-RevisionCampaign.ps1`

New Phase2 entry points/report:
- `Assets/Game/Editor/Phase2ReadyChecks.cs`
- `Tools/Deployment/Assemble-Phase2.py`
- `Tools/Deployment/Verify-Phase2.ps1`
- `Tools/Verification/Run-Phase2Invalidation.ps1`
- `PHASE2_READY_FLOW_VERIFICATION.md`
