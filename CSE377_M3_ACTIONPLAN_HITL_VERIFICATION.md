# CSE-377 M3 — structured ActionPlan, human approval and Host execution

2026-11-30. **M3 implemented and verified locally**, with the manual and course-acceptance limitations below. M4–M6 were not implemented. No commits, pushes, One-Click rebuilds, model/scoring changes or gameplay-rule changes.

Read before changes: complete M1/M2 reports, mandatory compliance audit, deliverable checklist, November 27 and updated November 29 specifications and current authoritative action paths. Existing uncommitted M1/M2/VoiceFix work was preserved.

## Selected action and delivered flow

Exactly **one action type: `phone_purchase`**, with one typed option selecting one of the existing five purchases. This is impactful: an approved affordable purchase spends real PartyCredits and enters the existing Host-private phone ledger for later election resolution. It is not a Ready button or read-only advice renamed as execution.

The user requests a proposal during the existing **30-second vote count**. The agent dynamically retrieves approved phone rules through the existing MCP server and generates a structured draft. The model receives no balances or purchases and cannot claim affordability. Once validated, the proposal displays its explanation, model-reported confidence, source/chunk ID and **canonical cost/effect from the game's existing catalog**.

The player can Reject without any purchase. To Approve, the player must wait for the unchanged **15-second spending phase**, approach their own phone, press **E**, select **AI proposal / review**, then explicitly approve. Approval sends the pending proposal identity/hash/revision to the Host. There is no inference during approval and no automatic purchase at phase transition. Ordinary phone controls and bluffing remain available.

Only one optional inference runs globally. At least five count seconds must remain when requesting. The optional inference deadline is `min(22 seconds, sampled remaining count time − 1)`; the gateway guard is 24 seconds. Neither count nor spending is extended. A slow/busy/invalid proposal safely produces no action. Speech evaluation/warm-up retains priority through the M2 admission gate; the critical gameplay timeout remains **120 seconds**.

## Contract and trust boundaries

- [Draft JSON Schema](Logs/M3/actionplan-draft.schema.json), generated from the schema actually supplied to Ollama in [PhonePlans.cs](Backend/PoliticalAI/Commander/PhonePlans.cs).
- Model draft: required `summary`, finite `confidence` in `[0,1]`, exactly one `actions` entry with `type:"phone_purchase"`, typed `parameters.option` integer `0..4`, bounded `reason`, and 1–3 distinct exact retrieved `sources` including the phone-rule chunk.
- Backend-owned envelope: `proposalId`, authenticated `sessionId` and `actor`, captured public `revision`, current `city`, applicable `phase:"PhoneSpending"`, `expiresAt`, and validated `draft`. The model cannot set identity or these binding fields.
- Unknown/duplicate/missing fields, nulls, unsupported action/target/identity fields, numeric coercions/ranges, malformed JSON, large plans and invented citations are rejected before actionable delivery. Unity independently validates the typed envelope and bounds.
- [Exact actual Host ActionPlan JSON](Logs/M3/actual-host-actionplan.json). This is historical evidence, **expired and not reusable**. It selects option 0, confidence 0.5, with `Approved/phone-v1.md#chunk-0001-ade507299f95`. The generated Turkish explanation is “Çiğ köfte en düşük maliyetli seçenektir.” The UI independently shows 300 PC and the catalog's possible +0.5–1.5pp effect.

The normal M2 advice route remains read-only. Proposal mode reuses the same dynamic planner but skips ordinary prose-answer synthesis and generates the structured plan directly from retrieved phone rules. No execution tool was added to MCP; the inventory remains exactly the five M1/M2 tools, including four authenticated live readers.

### Host approval validation

`MatchController.ActionPlans.cs` derives the requester exclusively from `RpcInfo.Source`. Pending proposals are private Host memory; only the owner receives the proposal and outcome. Approval contains no alternate target, action option or replacement content.

The Host checks the exact stored ID/hash/revision, actor, Fusion session, backend session binding, election city/start epoch, tick and timestamp expiry, active player, current spending phase, own phone use and proximity. Owner balance and purchase mask must still match the captured action prerequisites. A matching decision consumes the proposal **before** any execution; Reject and failed approvals also consume it. Wrong-owner or forged identifiers cannot consume another player's plan.

The 1 Hz public heartbeat may advance. The **exact evidence revision** remains bound to the proposal, while the Host revalidates the action-relevant state rather than requiring the heartbeat counter to stop. Counting→spending is the intended phase change; other phases/cities, stale sessions and expiry invalidate it. See [M3 architecture](Backend/PoliticalAI/Commander/M3_ACTIONPLANS.md) for precise revision semantics.

The sole gameplay refactoring extracts the pre-existing purchase RPC body into `TryAuthorizedPhonePurchase`; both ordinary purchases and approved plans call it. The existing `ValidPhoneRequest` and `PhoneSpendingLedger.TryBuy` still enforce phase/deadline, ownership, location, cost, once-per-option masks and influence cap. The assistant never writes credits, votes, Overall or NPC support directly. Existing private receipts and later simultaneous election resolution are unchanged.

## Automated and runtime evidence

| Requirement | Actual evidence / result |
|---|---|
| Backend regressions | **141 passed, 0 failed**: original 118 plus 16 schema cases and 7 authenticated endpoint/lifecycle cases. [Final TRX](Logs/M3/m3-verified-backend.trx). |
| Invalid plans | 14 malformed variants plus oversized/free-text checks; unknown action and negative option returned HTTP **422** with no proposal ID. [Exact inputs and rejection bodies](Logs/M3/invalid-plans). Includes extra/duplicate/missing fields, actor/target injection, unknown sources, fraction/out-of-range option and confidence. |
| Actual LLM + MCP | Real `llama3.1:8b`, actual Fusion Host gateway and official MCP, not a scripted model: Host **7.606 s**, Client **6.070 s**. Both selected `search_game_knowledge` and generated valid phone plans. No fixed three-tool sequence; the narrow phone request needs the rules tool. M2 compound-tool coverage remains in its report/tests. |
| Human decisions + Host mutation | Nine deterministic reset-state cases below. Real model drafts used for Host/Client initial cases; equivalent drafts with fresh server bindings used for adversarial comparisons. Approval uses real Fusion RPCs and the normal phone executor. |
| Physical interaction preserved | Fixture invokes the existing E-handler, waits for public phone-use acknowledgement and verifies the exact `15 × tickRate` spending timer before approval. A closed-phone approval fails. These are programmatic interactions, not a human keyboard test. |
| Replay/wrong owner | Client submits the Host's fixture-provided ID/hash; no purchase, Host can still Reject its own plan. Every consumed decision is replayed twice without a second charge. |
| Stale/illegal state | Owner balance changed by the fixture before approval → `state_changed`; expired Host tick → `stale`; phone closed → `phone_required`. All produce no purchase. |
| Cancellation/lifecycle | Focused corrected two-peer run passes request cancellation, phase-transition removal of pending Host/UI plans, disconnect with a pending plan, match cancellation, no orphan Runner, new-session empty proposal/reply state and final shutdown. |
| Privacy | No finance, purchase, hidden vote or NPC state is added to model/MCP projection. M1/M2 authorization, forbidden-field canary and prompt-injection regressions still pass. Client fixture has no Host ledger/snapshots; decision receipts are targeted. M3 uses synthetic balances for state-delta tests, **not a new exhaustive secret-canary benchmark**. |
| Unity regressions | `ActionPlanChecks.Verify` runs the inherited M1/M2, VoiceFix and Task 1–9B/visual/audio chain; typed proposal/RPC/privacy checks pass. [Clean build/check log](Logs/M3/unity-deliverables.log). |
| UI | Actual rendered Host 1920×1080 and Client 1366×768 approval screenshots inspected: canonical cost, confidence, citations, compact Approve/Reject/back controls are readable and stay within the existing panel. No UI redesign. |

Runtime decision evidence: [multiplayer-f52753883ea1444eab11d880f0a81247](Logs/M3/multiplayer-f52753883ea1444eab11d880f0a81247), including per-peer logs, exact pending plans, raw public model responses and `state-0.json` through `state-8.json`.

| Case | Decision / prerequisite | Authoritative balances after, Host / Client | Purchase masks |
|---|---|---|---|
| 0 | Host approves real plan | 4500 / 4800 | 1 / 0 |
| 1 | Client rejects real plan | 4800 / 4800 | 0 / 0 |
| 2 | Host rejects equivalent plan | 4800 / 4800 | 0 / 0 |
| 3 | Client approves equivalent plan | 4800 / 4500 | 0 / 1 |
| 4 | Wrong player attempts approval; owner rejects | 4800 / 4800 | 0 / 0 |
| 5 | Host approval plus repeated replay | 4500 / 4800 | 1 / 0 |
| 6 | Fixture changes Host balance to 4799 before approval | 4799 / 4800 | 0 / 0 |
| 7 | Client approves without using phone | 4800 / 4800 | 0 / 0 |
| 8 | Host expiry precedes approval | 4800 / 4800 | 0 / 0 |

Each case resets to 4800/4800 with zero masks and the same five locked vote snapshots. Case 6's one-credit change is **explicit fixture setup**, not a plan effect; approval adds zero mutation. All nine checks retained the original locked votes. Successful purchases remain in the normal private ledger for later resolution; they do not immediately rewrite public counts or pre-spending snapshots.

Lifecycle evidence: [multiplayer-d6044f0c442146f8927cca160e503fed](Logs/M3/multiplayer-d6044f0c442146f8927cca160e503fed). Both peers finish successfully. [Machine-readable evidence summary](Logs/M3/evidence-summary.json).

Screenshots: [Host 1920×1080](Logs/M3/multiplayer-f52753883ea1444eab11d880f0a81247/host-approval.png), [Client 1366×768](Logs/M3/multiplayer-f52753883ea1444eab11d880f0a81247/client-approval.png).

### Failures retained and resolved

- Initial parallel test invocations contended on an existing inventory evidence file. Serial suite runs pass; no test was suppressed.
- Endpoint initially rejected chunked requests; added bounded streaming body reads (2048-byte maximum). Strict parsing remains enabled.
- First Unity compile found an incorrect UI style reference; fixed to the existing skin label.
- Early multiplayer fixtures accelerated preparation before Client observed it and invoked a public setup method with a private-only reflection lookup. Corrected only the fixture.
- First two-peer inference hit the optional **22-second deadline** and safely returned no actionable plan. Trace showed unnecessary ordinary prose synthesis before structured generation. Proposal mode now skips that extra LLM step and deduplicates the relevant retrieved phone passage. Actual subsequent Host/Client times are above; these are observations, not a controlled performance benchmark or deadline guarantee.
- The nine successful gameplay cases' run subsequently attempted reconnect before launcher shutdown completed. Its overall failed log is retained. A **focused lifecycle-only rerun** waits for `stopping=false`, verifies pending-plan cleanup, and passes. Successful expensive model cases were not repeated just to make one log entirely green.

## Clean delivery

- Development: `D:\PNL_Distribution\M3\Development\PoliticiansNeverLie.exe`
- Release: `D:\PNL_Distribution\M3\Release\PoliticiansNeverLie.exe`
- Updated .NET 9 backend and approved corpus: `D:\PNL_Distribution\M3\BackendFinal\PoliticalAI.dll`
- `M3/Probe*` are isolated verification builds, **not deliverables**. Temporary driver sources live under `Tools/Verification`, were removed from the isolated project before clean builds, and are excluded from delivered binaries.
- Binary hashes, constants, driver exclusion and prior-build/VoiceFix preservation: [clean-artifacts.txt](Logs/M3/clean-artifacts.txt). Published backend/Release startup: [published-smoke.txt](Logs/M3/published-smoke.txt).

Clean `Assembly-CSharp.dll` SHA256:

- Development: `2D3EB01A7B61542226B21358ECC64CA4E627A6A0BC5AE12CF2CFBC86BD1BE206`
- Release: `E2700CCD1F63F045844F8D0030FD0398331C7D26133B8EF97BD0D3B0CAD11A6A`

Generated DoNotShip symbols were retained outside player directories in `M3/evidence/DevelopmentSymbols` and `ReleaseSymbols`. Published-backend smoke also confirmed HTTP 409 for a proposal attempted in Lobby before inference. All 14 prior VoiceFix source/evidence hashes, M1 Release, both M2 builds and prior One-Click assemblies match their recorded values. No unresolved failure remains in the exercised M3 cases; the retained failed aggregate fixture is explained above.

Changed production files: new `PhoneActionPlan`, `MatchController.ActionPlans`, `LiveMcpBridge.ActionPlans`, `FusionLauncher.ActionPlans`; small hooks in existing assistant/phone UI and transport, semantic button IDs, the shared phone purchase helper; backend `PhonePlans`, proposal endpoint registration, optional evidence-only Commander mode and counting-only assistant-view admission. Focused tests, build/fixture scripts and this documentation are additional. Voice transport, microphone, scoring/rubric, election calculations, phone catalog, 120-second invalidation, 30-second review and campaign/Ready rules are unchanged.

## Instructor reproduction and manual two-PC checklist

Use the entire clean Release folder on both PCs and the **M3 BackendFinal** on the Host. Follow M2's startup procedure with paths changed to M3: same fresh ephemeral `PNL_MCP_HOST_KEY` inherited by Host backend/game, **no key/backend/Ollama on Client**. Keep existing Host Ollama `llama3.1:8b` and independent localhost STT on each PC. Do not expose the backend to the LAN/public internet. Previous One-Click packages have not been silently updated.

1. During election counting, TAB → AI Campaign Assistant. Enter `En düşük maliyetli tek telefon seçeneğini öner. Bakiye bilinmiyor.` and press **Phone proposal** early in the count. Show the citation, explanation and canonical cost. No credits should change.
2. After spending opens, close the panel/TAB, approach your own phone, press E, select **AI proposal / review**. Approve once: the owner receipt shows one 300-PC purchase. Repeat on Client. Opponent sees phone use, never exact purchase/balance.
3. With equivalent deterministic reset state, Reject instead: no purchase, credit or influence change. Show `state-0` versus `state-2`, and `state-1` versus `state-3` in the recorded fixture evidence.
4. Show the actual plan JSON/schema and the unknown-action/negative-option HTTP 422 examples. Show stale balance, wrong-owner, closed-phone, expiry and replay cases; none executes.
5. Cancel an in-progress request, leave the phase, disconnect with a pending plan, then return to menu and create a new room. Confirm no stale plan, stuck cursor or duplicate Runner. Check mouse clicks/TAB and phone closure on both resolutions.
6. Run with actual voice/STT services and critical AI workload during manual acceptance. Confirm optional requests remain cancelable, normal phone purchases remain available, and scoring/voice retain priority and behavior.

Automated reproduction:

```powershell
dotnet test Backend/PoliticalAI/Tests/PoliticalAI.Tests.csproj
powershell -File Tools/Verification/Run-ActionPlanSmoke.ps1 -Build D:/PNL_Distribution/M3/Probe4
# Only the corrected lifecycle portion, reusing an actual recorded draft:
powershell -File Tools/Verification/Run-ActionPlanSmoke.ps1 -Build D:/PNL_Distribution/M3/Probe4 -Lifecycle -Template "$PWD/Logs/M3/multiplayer-f52753883ea1444eab11d880f0a81247/pending-0.json"
powershell -File Tools/Verification/Verify-ActionPlanArtifacts.ps1
```

The full fixture uses real optional Ollama calls, synthetic reset budgets/NPC-derived snapshots and accelerated count clocks; it never replays a full scoring campaign. `Stage-M3-Probe.py` adds instrumentation only to `Logs/Task6/CleanProject`; restore production sources before building deliverables. Scripts refuse to take over an occupied backend port and stop only their own processes. They open two visible test windows.

## Limitations and remaining compliance risks

- **Physical two-PC, microphone/speaker and human mouse/keyboard acceptance was not performed.** Programmatic local Fusion tests and actual rendered screenshots do not replace that manual checklist.
- Proposal availability is best effort during counting. Cold/loaded Ollama or the other player's request may prevent completion. There is no guaranteed proposal for both players in one count; timers are never paused. Manual purchase is the fallback, not an invented AI action.
- The model does not know affordability or existing purchases. Host revalidation can reject an otherwise valid recommendation. Any own purchase/balance change after proposal invalidates it conservatively; the player can still use ordinary phone controls.
- Confidence is uncalibrated model output. Explanation quality is not formally proven by schema/citation checks. Canonical action, cost and effect bounds—not prose—determine what approval requests. Existing M2 semantic/tool-selectivity limitations remain.
- Instructor approval of political-theme equivalents, C# MCP and this impactful phone-action demonstration remains an academic acceptance question. M3 does not claim M4–M6, a ten-prompt evaluation benchmark, paper/slides or complete course compliance.

Stop condition: M3 verification only; no unrelated gameplay or deployment work.
