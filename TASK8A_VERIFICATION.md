# Task 8A — Election night and live counting

Verified 2026-11-29. Build **8A.1**, Unity **6000.3.9f1**, Windows x64. Task 8A only. No commit or push.

## Scope and authoritative rules

Read `Political_Mayhem_Final_Gameplay_Spec.md`, `Politicians_Never_Lie_Guncel_Gameplay_Spec_2026-11-29.md`, and `GAMEPLAY_SPEC_COMPLIANCE_AUDIT.md`. The November 29 file is at the repository root, not `docs/`. Later approved rules take precedence: 30-second speech review, 120-second atomic AI invalidation, existing four city Ready gates, custom names, public demographics and private finances.

After the fifth city's existing 10-second summary, the Host automatically passes through `ElectionNightPending` into `ElectionCounting`. No additional Ready gate. The same two network avatars are positioned in a shared primitive election room, retaining their PlayerRefs, object IDs and input owners. Tab enables/disables the existing FPS control path there; it does not reopen speech capture.

The first city in the established campaign order counts for **30 seconds of Host simulation time**, then enters **`PhoneSpendingPending`**. This is an intentional Task 8A stopping point: no purchase, 15-second spending countdown, winner, tie-break or next-city advancement is implemented. The generic count model is verified against all five city snapshots/populations; runtime cannot proceed to city 2 until Task 8B supplies an authorized completed-spending transition. There is no debug button or production bypass to advance it.

## Implementation and privacy

- `ElectionCountPlan.cs`: copies the locked 100 NPC allegiances into Host-only memory and shuffles their order with a Host seed. Each NPC represents exactly population / 100 ballots. Prefix counts plus a partial batch reveal **integer ballots**, not separately interpolated percentages. No new vote decisions, Overall calculations or campaign effects occur.
- `MatchController.Election.cs`: validates all five immutable records against existing city IDs/populations; starts the Host timer; publishes only `ReportedVotes { Counted, First, Second }` for the current city. No snapshot array, ordering, seed, future candidate total, NPC profile or financial field is replicated. Final reported votes are exactly the saved pre-spending totals. No client mutation RPC exists.
- Existing enum values are retained; `ElectionCounting`, `PhoneSpendingPending` and `ElectionGuest` are appended. The campaign index stays at city 5; a separate election index selects the current count. Campaign and speech-history identities remain intact.
- `RallyElectionRoom.cs`, player/spawner and launcher integration reuse the existing avatars/controller and local scene. Election input uses its own epoch through the existing input field, rejecting late rally input. The room is removed on session cleanup. The old rally crowd is not drawn in election phases; its campaign logic and 100-NPC state are unchanged.
- `FusionLauncher.ElectionUI.cs` and small HUD hooks show both names, city population, timer, counted progress, current votes/percentages and all five city names in original order. Future results read “Not revealed.” Percentages use **reported ballots** as denominator; zero ballots display no percentage. The city demographics card follows the count city. Loading artwork stays off; private panels retain their existing owner-only sources.
- Disconnects use the existing cancellation path. Missing/inconsistent production records fail closed rather than generating votes. Existing development-only manual evaluation mode deliberately has no real snapshots and remains at its old pending checkpoint.

The earlier privacy test rejected any network property containing “Vote.” Its only new exception is the exact `ReportedVotes` name and `ElectionReportedVotes` type. New tests restrict that struct to three integer fields and verify the client has no snapshots, audience state or count plan. The trusted Host still holds private records, as in the existing architecture; this is not anti-cheat protection against a modified Host.

## Automated evidence

### Deterministic model and existing regressions — PASS

Source: `Assets/Game/Editor/RallyElectionChecks.cs`. Evidence: [clean-builds.log](Logs/Task8A/clean-builds.log).

**1,383,120 tick samples**: five populations × nine distributions (0, 1, 20, 49, 50, 51, 80, 99, 100 first-candidate NPCs) × 16 seeds × 1,921 ticks at 64 Hz.

- Populations remain İzmir 150,000; Konya 120,000; Silivri 90,000; Erzincan 75,000; Merkür 60,000 — total 495,000.
- At every sampled tick: nonnegative, monotonic candidate totals; `First + Second == Counted <= Population`; neither candidate exceeds its actual locked total.
- Same seed/input produces the same count; mixed fixtures exercise changing leads. Unanimous results are not forced to invent a competing lead.
- No full reveal before tick 1,920. At exactly tick 1,920 (30 seconds), true totals equal the original population. Before-start, after-deadline and signed tick-wrap cases pass.
- Original allegiance arrays remain unchanged. Invalid populations and inconsistent locked totals are rejected.
- Current-count-only public schema, no election RPC, loading-background exclusion and both resolution bounds pass.
- Existing Task 1–7 and Phase A–I/name/header regression chain passes, including city generation, 100 NPCs, counter cap/diminishing returns, 80/20 Overall, donation deduplication, five immutable snapshots, Ready timings, STT ledger, private history, 30-second review and exact 120-second invalidation checks.

These are focused model/source tests, not a rerun of a full AI campaign. No backend, model, scoring prompt, STT service, campaign generation or Ready implementation was modified.

### Two real Fusion peers on one PC — PASS

Removable fixture source: `Tools/Verification/RallyElectionSmokeProbe.cs`; runner: `Tools/Verification/Run-ElectionSmoke.ps1`. Real Host/Client sessions, Turkish custom names, 1920×1080 Host and 1366×768 Client. The fixture seeds five snapshots through the real NPC model and its lock operation, then enters the real fifth-city summary. It disables microphone capture and AI requests. It does **not** claim to replay 30 evaluated speeches.

Final complete run: [complete-9b533e3f066d40b39a848f6f0b85f9af](Logs/Task8A/network/complete-9b533e3f066d40b39a848f6f0b85f9af/host-result.txt), [Client evidence](Logs/Task8A/network/complete-9b533e3f066d40b39a848f6f0b85f9af/client-result.txt).

- Both peers received start/deadline/duration **613 / 2533 / 1920 ticks**, confirming the same 30-second interval.
- Original five snapshot identities, populations, every allegiance, public Overall and private political progress/finances remained unchanged throughout counting and disconnect.
- Both retained the same owned avatar IDs and Turkish names. Tab capture/release passed. Ready and End Speech were unavailable; stale final evaluation acknowledgement and unauthorized client transition calls were rejected.
- Host and Client both finished with **12,750 + 62,250 = 75,000**, matching the locked first-city result (Erzincan). No future snapshot or count plan existed on the Client.
- The fixture jumps the clock to the last two ticks after sampling live progress. This is accelerated-clock evidence, **not a measured 30-second wall-clock campaign run**.
- More than 18 seconds at `PhoneSpendingPending`: no spending timer, purchase, winner or city advancement. Both peers agreed on the final public tally. Client departure still cancelled the match; room cleanup passed.

Final movement/disconnect run: [disconnect-count-b324c5cdbd564e78814e6edb3cd1b79a](Logs/Task8A/network/disconnect-count-b324c5cdbd564e78814e6edb3cd1b79a/host-result.txt), [Client evidence](Logs/Task8A/network/disconnect-count-b324c5cdbd564e78814e6edb3cd1b79a/client-result.txt).

- Old rally epoch did not move election avatars. Valid owner input moved each avatar from z=76 to approximately **79.65 / 79.77**; UI-inactive input with a nonzero movement payload was blocked and avatars stopped. These are synthetic network inputs, not a physical keyboard test.
- Disconnect during live counting cancelled the Host match and cleared the timer, preserving all five records/progress and declaring no winner.
- Final successful peer logs contain no runtime exceptions. An earlier run exposed a **test-driver-only** read-after-shutdown race; adding an immediate return after initiating departure fixed it. The successful rerun above supersedes that failed fixture. An initial legacy privacy-name test was updated narrowly for the newly authorized public count, as explained above.

### Visual checks — PASS at both requested resolutions

Actual rendered player captures inspected:

- [1920×1080 live count](Logs/Task8A/network/complete-9b533e3f066d40b39a848f6f0b85f9af/host-counting.png)
- [1366×768 live count](Logs/Task8A/network/complete-9b533e3f066d40b39a848f6f0b85f9af/client-counting.png)
- [1920×1080 pending boundary](Logs/Task8A/network/complete-9b533e3f066d40b39a848f6f0b85f9af/host-phone-pending.png)
- [1366×768 pending boundary](Logs/Task8A/network/complete-9b533e3f066d40b39a848f6f0b85f9af/client-phone-pending.png)
- [Election room without HUD](Logs/Task8A/network/complete-9b533e3f066d40b39a848f6f0b85f9af/client-room-only.png)

Names, counts, timer, five-city indicator, footer and left panels are readable without overlap. Modern theme and previous loading image are preserved. The fixture does not populate public Overall from its seeded records, so its screenshots correctly show “not established”; production Overall values are retained, not cleared by this feature. The room is deliberately simple primitive geometry, not a final art pass.

## Clean deliverables

| Configuration | Location | Files | Bytes | Build time |
|---|---|---:|---:|---:|
| Development | `Builds/Task8A/PoliticiansNeverLie.exe` | 309 | 185,852,093 | 16.235 s |
| Release | `Builds/Task8ARelease/PoliticiansNeverLie.exe` | 189 | 118,268,319 | 20.094 s |

Both output folders are new. Copy the **entire folder**, not just the EXE. Version is 8A.1. The isolated temporary driver was removed before either clean build. Binary inspection confirms no smoke probes or editor checks in either Assembly-CSharp, 30-second election count, 30-second review, 120-second AI timeout, and diagnostics only in Development. Eight-second headless menu startup checks passed for both delivered players, with no runtime exceptions.

Assembly-CSharp SHA-256:

- Development: `d1d003a584a2adb68f6f24937d0836cee8f68e58bfec8c5a086e40bed3f228a6`
- Release: `026917be785a412400f8f9a3fbb35d4b267016fdecca77ff8fc0bf6c66049a96`

Evidence: [artifact manifest](Logs/Task8A/build-artifacts.json), [binary checks](Logs/Task8A/clean-binary-checks.txt), [startup](Logs/Task8A/clean-startup-results.txt), [source/preservation checks](Logs/Task8A/final-source-evidence.txt). All **8,449 previously verified build files** were SHA-256 checked unchanged. The artifact manifest serializer initially encountered a PowerShell variable collision; the variable was corrected and the manifest regenerated from verified copied files. No build binary changed as a result.

Changed source groups: new election model/controller/room/UI and editor checks; small hooks in MatchController, FusionLauncher/UI, RallyPlayer/Spawner, RallyArena, RallyCrowdRenderer; version identifier; narrow existing privacy-test update; standalone verification driver/runner. No new dependency or backend/service configuration change.

## Manual two-PC checklist and remaining limits

1. Transfer the complete `Builds/Task8ARelease` folder to the second Windows PC (LocalSend is suitable). Launch the same 8A.1 build on both. Do not mix older builds because the network state now includes election fields. Unity Hub and Ollama are not required on the Client PC.
2. Start each PC's existing independent localhost STT service on port 8765. On the designated Host PC, start existing Ollama `llama3.1:8b` and PoliticalAI at its existing loopback endpoint (`127.0.0.1:5166`). Keep services private; no public backend exposure is needed.
3. Enter names, create/join the same room, confirm AI readiness and Ready normally. Play the established five-city campaign and its four Ready gates. Do not use the development manual-evaluation bypass, which deliberately produces no valid election records.
4. After the last city summary, confirm both existing avatars enter the election room, both names match, and the first displayed city matches the original campaign order. Verify all six public demographics and retained public Overall/history; no opponent balance or future candidate totals should appear.
5. With a stopwatch, check one uninterrupted real **30-second** count. Confirm nondecreasing integer counts, two candidate counts summing to counted votes, and final count equal to population. The client may display the latest received Host snapshot slightly later due to network latency; it does not run its own ballot generator.
6. Test physical Tab/WASD/mouse, focus loss, opening/closing history/economy and returning to the count at both resolutions. No speech capture, Ready or End Speech should activate in the election room. Confirm the loading artwork stays hidden.
7. Wait beyond 15 seconds after the count: remain at `PhoneSpendingPending`, with no winner/purchases/next city. Disconnect either peer during counting or pending; the other must show cancellation, not a win.

No physical two-PC, real microphone, live Ollama campaign or adverse-network stress run was performed for Task 8A. Existing STT/AI behavior is preserved by untouched source and focused regression coverage; manual end-to-end hardware acceptance remains. The existing audit's separate voice-chat limitation is unchanged; STT is not peer voice transport. No unresolved failure remains in the focused automated checks. Cities 2–5 remain intentionally unrevealed until Task 8B provides the missing spending transition; no 8B/8C/9 functionality was added.
