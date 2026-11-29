# Task 8C — Final city results, runoff and election progression

Verified **2026-11-29**, version **8C.1**, Unity **6000.3.9f1**, Windows x64.

Task 8C is implemented and automatically verified. Physical two-PC/microphone acceptance remains manual. No Task 9 scenes, unrelated redesign, commit or push was performed.

## Rules and implementation

Read the complete `Political_Mayhem_Final_Gameplay_Spec.md`, root-level `Politicians_Never_Lie_Guncel_Gameplay_Spec_2026-11-29.md`, `GAMEPLAY_SPEC_COMPLIANCE_AUDIT.md`, `TASK8A_VERIFICATION.md` and `TASK8B_VERIFICATION.md`. Later approved revisions remain authoritative: 30-second campaign review, 120-second AI invalidation, existing Ready gates, custom names and privacy boundaries.

The Host now continues from `CityResultPending` using the **already calculated** Task 8B adjusted result. It validates identity/population/conservation, then publishes that city's before/final totals. It never recalculates NPC votes or reapplies campaign/phone influence. The original five locked snapshots and separate adjusted records remain intact.

The replicated `ElectionResults` array contains only deliberately revealed cities: before/final totals, population/city ID, stable Fusion winner identity, decision method, and runoff score/status. Unrevealed entries remain default/empty. It contains no balances, action selections, individual effects, seeds, transcripts or NPC profiles. Net before/after change is public only after spending locks. Owner-only phone receipts and finances are unchanged.

A strict final-vote lead finalizes a city directly. An exact tie starts two **separate 30-second** runoff speeches, in that city's original first-speaker order. Only the current runoff speaker's local recorder opens; the listener's authenticated transcript attempts are rejected. The ordinary campaign speaker/index/slots remain unchanged. There is no simultaneous counterpropaganda or early End Speech action during these fixed runoff windows.

Each finalized city winner is stored as `PlayerRef`, not a name. Finalized entries cannot be rewritten by later transitions/results. A synchronized **8-second result announcement** gives players time to read the winner before the next city's existing 30-second count. This is a presentation duration chosen where no final-result display duration was specified; it is not a Ready gate. Each new city repositions players by their phones, retains balances and starts fresh per-city purchase masks.

After all five results, `ElectionNightComplete` stores the match winner according to **cities won**, not popular votes. No balcony, warehouse or cinematic runs. Disconnect still cancels and clears the match winner, including after completion; completed city records remain historical records.

## Runoff evaluation and failure policy

The existing `RallyMicrophone` still performs in-memory microphone capture, overlapping approximately 15-second segments, local Whisper STT and bounded cleanup. Small capture-context hooks select the runoff ticket/window/duration; the recorder, audio processing, localhost endpoint and STT model are not recreated or changed.

Runoff transcripts use a separate Host ledger and authenticated RPCs keyed by session/city/ordinal/start tick. Only the current speaker can submit or seal. The unused listener stream is closed internally without scoring. Final delivery has the existing bounded 30-second allowance. Silence, microphone/STT failure or delivery expiry produces **no score**.

`AIManager.Runoff.cs` uses the same local `/api/speech/evaluate` endpoint, `llama3.1:8b`, prior speech context, strict identity/schema parser and `RallyEvaluationRecord.TryApply`. It evaluates the assembled final speech once; no provisional audience evaluation is needed in the runoff. No backend API/model/rubric change was made. The request clock starts before HTTP submission and includes queue waiting; at **120 seconds**, expiry wins and late results cannot apply. Cancellation aborts pending HTTP. No campaign evaluation event, history append, Overall update, donation or NPC mutation is emitted.

The exact comparison is:

`compatibility = Σ(city ideology percentage × speech ideology score) / 100`

`runoff score = 0.5 × speech quality + 0.5 × compatibility`

All six axes participate independently. Comparisons use the integer numerator `quality × 100 + Σ(percent × score)`, equivalent to score × 200, avoiding premature rounding. UI division by 200 is display-only.

The finite tie/failure ladder is:

1. If **both** runoff scores are valid and unequal, higher wins.
2. If tied, or one/both runoff scores are unavailable, compare each player's average **valid stage-speech quality from that city**, excluding absent/invalid values. Compare rational averages exactly by cross multiplication.
3. If both available averages are equal, or either has no valid history to compare, use the private Host-seeded draw fixed before either runoff speech.

Missing scores are never zero and never an automatic forfeit. An incomparable runoff pair skips to the approved campaign-average/draw fallback. A missing campaign average is not fabricated either. This documents the failure interpretation requested by Task 8C. Both speech opportunities still occur; there is no endless repeat runoff. The UI distinguishes pending, valid, timeout, failed and unavailable-transcript results. Tied ballot totals remain tied even when a runoff selects the city winner; no extra ballots are invented.

## Automated tests and measured evidence

### Focused model/regression chain — PASS

`Assets/Game/Editor/RallyRunoffChecks.cs`, invoked by both clean builds:

- **51,005** weighted-score cases across five city profiles, all quality values 0–100 and uniform ideological scores 0–100; separate mixed-axis calculation verifies all six weights.
- Exact-score precision, both winner directions, campaign-average fallback, missing runoff scores, exclusion of invalid history, and **1,000** deterministic seeded draws.
- Two 15-second transcript pieces assemble unchanged into a 30-second speech; listener impersonation rejected; only speaker completion is evaluated.
- **119.99 / 120 / 120.01 seconds** exercise accepted-before/deadline/after-deadline handling using the same evaluation record used by runoff HTTP.
- Host RPC ownership, public result schema and unchanged timing contracts.
- Existing Task 1–7.5 / 8A / 8B checks passed: including **1,383,120** progressive-count tick samples, **15,360** simultaneous phone purchase combinations, **2,500** effect-range samples, campaign/Ready simulations, immutable snapshots, private finances, Overall/donation rules, names/UI and focused STT checks (8 passed / 0 failed).

Evidence: `Logs/Task8C/verification-final-build.log` and `Logs/Task8C/clean-builds.log`. These are model/editor regressions, not another full microphone/Ollama campaign. Backend source and rubric were unchanged; no claim is made of a fresh real-model semantic calibration.

### Actual Fusion + controlled HTTP multiplayer — PASS

Final full run: `Logs/Task8C/network/complete-09fa60d8efe14749b0df37eed3aac810/`.

Two real Windows player processes, Host at **1920×1080**, Client at **1366×768**; actual Fusion RPCs, network identities, Host timers and local HTTP evaluation/parsing. Fixtures seeded synthetic immutable vote snapshots and valid campaign quality histories. Speech/count/spending/display clocks were accelerated after asserting their prescribed durations. This is **not** measured 30-second wall-clock speech capture.

| Campaign order in this fixture | Final votes: player 1 / player 2 | Winner | Decision |
|---|---:|---|---|
| Silivri | 180 / 89,820 | Player 2 | Post-spending vote lead; original first-candidate votes were 0 |
| Merkür | 30,000 / 30,000 | Player 1 | Runoff **80 / 40** |
| Konya | 60,000 / 60,000 | Player 1 | Runoff **60 / 60**, valid campaign quality averages **70 / 60** |
| İzmir | 75,000 / 75,000 | Player 1 | First runoff request timed out; second returned malformed JSON; equal history → seeded draw |
| Erzincan | 37,500 / 37,500 | Player 2 | Runoff **60 / 60**, equal campaign averages → seeded draw |

Final city tally **3–2 for Player 1**, despite popular votes **202,680 vs 292,320**. Both peers received byte-identical serialized final records. Total population remains **495,000**. The complete boundary was observed at Host tick 2108 / Client tick 2114 (replication delay).

Additional assertions passed:

- Five cities counted/spent/finalized in original order; one winner each; future records empty until reveal; previous finalized records immutable.
- Five original snapshots/all allegiances and campaign history/Overall fingerprints unchanged. No extra campaign stage/donation/NPC contribution from any runoff.
- First-city purchases charged exactly 300/500 PC; **4,500/4,300** remaining balances carried into later cities; purchase masks reset and remained private.
- Eight authorized final HTTP requests contained only the ordered speaker transcript; forged listener text never reached HTTP. Evidence: `Logs/Task8C/fake-http-final.jsonl` (synthetic test text only).
- Both runoff timers initialized to 1,920 ticks at 64 Hz, count to 1,920 and spending to 960. Only the active speaker had a capture window. Ordinary End Speech/Ready remained unavailable in election phases.
- A simulated request clock advanced **120.01 seconds while HTTP was pending**. It produced explicit timeout/no score, aborted the request and advanced. A malformed next response produced failed/no score. Delayed responses/stale completion tickets could not change later results.
- Owned avatar identities survived all five transitions. Client had no Host snapshot dictionary, adjusted-result dictionary or phone ledger. No opponent financial/purchase payload was added.

Separate live disconnect run: `Logs/Task8C/network/disconnect-runoff-3d622716675c4633bba25bda5eb74c54/`. Client left during the first runoff speech; Host cancelled, cleared the timer/winner and preserved original campaign records. Both peers shut down successfully. The full run also tested disconnect after ElectionNightComplete.

Each folder contains `host-result.txt`, `client-result.txt`, player logs and captures. Both final runner invocations exited successfully. The deliberately aborted timeout emits **Curl error 42: Callback aborted**, expected for the injected cancellation; no unexplained runtime exception was found.

### Visual verification

Inspected real player captures at both resolutions:

- [Client timeout/failed-result display, 1366×768](Logs/Task8C/network/complete-09fa60d8efe14749b0df37eed3aac810/client-result-3.png).
- [Host completed election, 1920×1080](Logs/Task8C/network/complete-09fa60d8efe14749b0df37eed3aac810/host-complete.png).
- Final run also records `host/client-runoff-<city>-<ordinal>.png`, each city's result and both complete screens. Earlier initial-run runoff captures were inspected for speaking-order/timer readability.

Modern panels, left public city/Overall information, names, count comparisons, five completed-city rows and final tally remain readable. Runoff listener status explicitly says its microphone is inactive. The fixture intentionally does not fabricate public Overall values, so screenshots show unestablished dashes. No loading artwork appears during election gameplay.

Initial issues corrected before delivery: two IMGUI GUIContent/string overload errors and an Editor test attempting to assign an internal setter directly. The first otherwise successful multiplayer run triggered an obsolete runner completion-message assertion; its matcher was corrected and the final run passed. No gameplay rule was changed to satisfy these fixture issues.

## Clean builds and preservation

| Configuration | Executable | Files | Bytes | Unity build time |
|---|---|---:|---:|---:|
| Development | `Builds/Task8C/PoliticiansNeverLie.exe` | 309 | 185,900,265 | 14.649s |
| Release | `Builds/Task8CRelease/PoliticiansNeverLie.exe` | 189 | 118,306,047 | 19.966s |

Both are new folders, version **8C.1**. Transfer the complete folder, not just the EXE. Assembly-CSharp SHA256:

- Development: `f1f2c7c5ab1c2c9464fbb0279b949c59938bba603b5b773e183f29dd1bb208ad`
- Release: `e2d5d1c2761db0ff9b3817240ce89a3d8c0a5681f6045efb912e518e391b2e03`

The temporary driver and meta were removed from isolated Assets before clean builds. Binary inspection excludes smoke probes and Editor checks from both deliverables; Development diagnostics are absent from Release. Embedded constants confirm AI 120s / campaign review 30s / count 30s / phone 15s / runoff 30s. Both clean players stayed running for an **8-second headless startup** check with no error/exception/warning matches.

Every shipped file was hash-checked against its build output. **All 9,445 previously existing build files remain unchanged**. Current C# files match the isolated build project. Evidence: `Logs/Task8C/build-artifacts.json`, `clean-binary-checks.txt`, `clean-startup-result.txt`, `preservation-check.json`, `clean-builds.log`.

## Source changes and reproduction

New runtime files: `ElectionFinalResult.cs`, `MatchController.Runoff.cs`, `AIManager.Runoff.cs`, `FusionLauncher.ResultsUI.cs` and metas. Small integration changes: MatchController phase/transcript routing, election-room phase eligibility, AIManager runoff dispatch, microphone capture-context selection, election HUD, player repositioning guards and build version. Phone accounting, campaign generation/Ready implementation, backend, scoring prompts/model, STT service/audio processing and NPC arithmetic were not changed.

Focused checks/builds: `RallyRunoffChecks.RunChecks` / `BuildDeliverables` in an isolated Unity project. Verification-only sources are outside game Assets: `Tools/Verification/RallyRunoffSmokeProbe.cs`, `Run-RunoffSmoke.ps1`, `RunoffFakeAI.py`. To reproduce the network fixture, temporarily copy the driver into isolated Assets, build with `RallyRunoffChecks.BuildVerification`, start `RunoffFakeAI.py <log-path>` on loopback port 5167, then run the PowerShell runner with `-Mode complete` or `-Mode disconnect-runoff`. The runner uses that test endpoint only in its process environment. Remove the temporary driver/meta before clean builds. Do not distribute verification players/logs as the game.

## Manual two-PC checklist and limitations

1. Send the entire `Builds/Task8CRelease` folder through LocalSend. Run **8C.1 on both PCs**; do not mix network versions. The Client requires neither Unity Hub nor Ollama.
2. On each PC run its existing local STT service on `127.0.0.1:8765` (Python 3.12, Whisper Small CPU INT8). Host only: existing Ollama `llama3.1:8b` and PoliticalAI on loopback `127.0.0.1:5166`. Do not use the fake test endpoint or expose backend services publicly.
3. Enter names, create/join, pass actual AI readiness and complete the normal campaign/Ready gates. Confirm existing microphone, history, private finances, 30-second review and 120-second invalidation behavior.
4. Verify each city follows campaign order: 30-second count, 15-second phone window, final before/after totals, winner, 8-second announcement and automatic next count. Check phone E/Tab/cursor/bluff interactions, compact purchases and persistent own balance on both machines.
5. At a tied city, verify one 30-second speaker at a time. **Wait for MIC LIVE**; the other PC must not record. Speak distinct Turkish sentences, compare recognized text in the local development diagnostics if needed, and confirm valid final evaluations. There is no text-entry gameplay bypass or forced-tie button in the clean build; deterministic tie coverage is supplied by the isolated test fixture.
6. Check that runoff produces no campaign history entry, Overall change or donation. A tied ballot count may legitimately retain 50/50 while the displayed runoff/average/draw decision selects a winner. Timeout/failure must show no score and must not cancel or deadlock the election.
7. Check Tab/FPS, physical E/mouse input, focus loss, long Turkish names and 1080p/768p readability during count, phones, runoff, result display and completed election. Confirm private panels never show opponent purchases/balance or unrevealed future votes.
8. After five winners, verify city-win tally and ElectionNightComplete, with no Task 9 scene. In a separate session disconnect during runoff/evaluation; the other peer must cancel with no match winner. Start a new session to check cleanup.

Remaining limits:

- No physical two-PC microphone, keyboard/mouse acceptance, full live Ollama campaign or adverse-network stress test was performed. The two-process fixture invokes authenticated transcript/input paths with synthetic text and controlled HTTP responses; it does not claim live speech accuracy or semantic scoring fairness.
- Final clean builds received binary/startup checks. Rendered multiplayer evidence uses the verification Development player with identical runtime source; a complete Release hardware campaign remains manual.
- Runoff delivery and deadline logic is bounded in code and focused tests; actual hardware/service contention still needs the manual checklist. The known deferred Phase B semantic-model issues and missing peer voice-chat transport remain unchanged. Local STT is not voice chat.
- Existing physical phone/avatar assets remain functional placeholders. Trusted Host privacy is not protection against a modified Host inspecting its own authoritative memory.
- No unresolved automated Task 8C failure remains. Task 9 ending scenes remain intentionally absent.
