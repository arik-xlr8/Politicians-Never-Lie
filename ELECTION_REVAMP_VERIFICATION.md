# ELECTION REVAMP VERIFICATION

Verified 2026-12-08. Release identifier **ElectionRevamp.1**, Unity product version **5.1.0**.

## Outcome and scope

The four requested changes are implemented: trailing-player Secretary advice, revised phone prices/effects and pre-timer delivery barrier, jointly approved early election, and removal of the player-name cursor tooltip. Clean unified Windows and Apple Silicon macOS Release packages were produced. Each package offers both Host and Client.

Windows automated verification passed, including actual two-process Fusion campaign/election/finale runs. The new Secretary path was exercised through the real MCP SDK and a controlled in-memory model response. **No paid OpenAI request, physical microphone/speaker acceptance, physical two-PC test, or native macOS execution was performed.** Mac build, dependency, protocol, archive and signature-integrity checks passed; native acceptance remains pending.

The latest user decision applies: **no central gateway and no shared API access**. Each Host supplies its own valid `OPENAI_API_KEY` through its process environment and pays for usage. Client needs no key and does not start PoliticalAI. The old exposed key was not retrieved, printed, copied or used. No key revocation was performed.

## Baseline and isolation

- Verified Phase 5D baseline: `8913d77db71a1c4c6c7556779f7a8ebaef68138a`.
- Isolated branch: `revision/election-revamp`; source: `D:\PNL_Distribution\ElectionRevamp\Source`.
- Read Phase 5D verification and retained its unified deployment architecture and Phase 5C Secretary presentation.
- Original C: project/worktree, academic deliverables and previous distributions were not replaced. Both Phase5D ZIP hashes were rechecked unchanged: `../Verification/prior-packages-preserved.json`.
- No commit, merge, push, public upload or repository visibility change.
- Unity-generated unrelated settings/metadata changes were restored; `../Verification/auto-import-cleanup.json` lists the 11 files. Product version 5.1.0 is intentional.

## Approved phone economy

Effects are percentage points of the entire city population, not percentages of current votes. Options retain their original identities and once-per-city restriction.

| Option | Price before → now | New effect |
|---|---:|---:|
| Çiğ köfte | $300 → $150 | +1–4 pp |
| Bedava çay | $500 → $250 | +3–7 pp |
| Akbil | $800 → $400 | +5–10 pp |
| Otobüs seferi | $1200 → $600 | +8–15 pp |
| Petrol haberi | $2000 → $1000 | +12–20 pp |

Cumulative phone cap is **+20 pp per player/city**, replacing +10. Host pre-samples bounded integer basis points so arrival/order cannot reroll effects. Transfers are netted, clamped to available opposing votes and conserve population; the original pre-spending snapshot is immutable. Counterpropaganda's separate +10 pp limit and specialization remain unchanged. No donation/source-of-money formula was modified.

Exact measured upper-bound example: seed **1375**, population 150,000, pre-spending **75,000 / 75,000**. One $1000 option-5 purchase produces **105,000 / 45,000**, exactly +20 pp, balance $0, original snapshot still 75,000 / 75,000 (`tier5-max.log`). The inherited ledger tests cover simultaneous purchase masks, order independence, limits, rounding, duplicates and conservation.

## Secretary and spending synchronization

1. Finish the existing 30-second public reveal; partial/future counts are not advice inputs.
2. Host determines the trailing identity from the fully disclosed count. An exact tie has no proactive call; both players can use the manual phone.
3. Deterministic Host selection chooses the cheapest eligible option whose maximum could close the public gap; otherwise the strongest affordable remaining option. No funds/exhausted/cap cases return an explanation without a purchasable action. No guaranteed win or invented probability.
4. Host prepares one offer and, where available, requests explanatory wording using genuine MCP evidence. Unity preparation budget is **6 seconds total**; backend inference budget is **4 seconds**, output bounded to 200 tokens/260 characters.
5. Failure/delay uses explicitly labeled rule-generated text. The pending call is canceled where possible; late phase/id/deadline results are discarded. Repeated explanation requests cannot produce repeated inference.
6. Offer is delivered only to its intended player. Host-local receipt or authenticated remote receipt acknowledgment satisfies the barrier. The other player's readiness is immediately satisfied if no offer is needed. Delivery retries every 0.35 seconds do not repeat model inference or purchases.
7. Only then does Host create the normal synchronized **full 15-second** spending window and bind offers/manual plans to its actual deadline. The timer is not consumed by AI preparation.
8. Approve revalidates identity, city, start tick, offer id, eligibility, balance and deadline; the offer is consumed before commit. Reject is free. Manual phone use and bluffing remain available; there is no automatic spending.

The AI deadline bounds wording preparation, not network delivery. A disconnected player still cancels the match under the existing rule. A connected modified peer that never acknowledges delivery can withhold the barrier; there is no new arbitrary network-timeout gameplay rule. Normal two-peer reliable delivery was tested.

## Genuine MCP and privacy boundary

`Backend/PoliticalAI/Live/SecretaryAdvice.cs` adds the sixth typed tool, **`get_election_advice_context`**, through the existing official MCP ASP.NET server. It is not a renamed REST endpoint. Existing five public/RAG tools and the manual advisor remain.

The Host publishes a short-lived, allowlisted preparation context through `/api/live/secretary-context`. The new tool requires the authenticated player's capability plus the matching preparation scope; callers cannot choose another player's identity. `/api/commander/secretary-explain` requires the Host credential and that player's bearer capability, invokes `McpClient.CallToolAsync`, then gives the returned evidence to the unchanged configured advisor model for wording only.

Model-facing evidence contains current disclosed counts, public phone rules, and only the requesting player's own authorized balance/used choices/legal recommendation. No future city results, hidden NPC data, opponent balance/purchases, sampled secret effect, bearer token or Host credential. Unknown/private fields, forged/non-trailing actors, incomplete counts, wrong session, stale phase, replay and unauthorized requests are rejected. No model-generated action bypasses Host validation or human approval.

Runtime proof: `../Verification/mcp-fixture.log` records exactly **3** calls across three cities (options 0, 4 and 1; zero-based). Actual Unity → Host bridge → authenticated MCP SDK → model-handler path ran. Only the model HTTP handler was replaced in memory with a controlled response. **This is not evidence of live OpenAI availability, semantic quality or latency.**

## Early election and vote derivation

The compact `DOĞRUDAN SEÇİME GEÇ` control is beside Sekreter in the rally HUD and accessible using existing Tab mode. A pending player may cancel; one vote cannot advance. Host validates RPC source identity, session, city, speech, phase, Ready revision and monotonic sequence. Duplicate/stale/foreign requests are rejected. Both valid approvals transition without a new Ready gate/countdown.

An unfinished atomic stage/counterpropaganda turn is invalidated and retired together: pending evaluation/transcript delivery stops, provisional audience changes are discarded, no fabricated scores or donations are produced, and late results cannot commit. Previously committed progress and locked city snapshots remain exact. Player spawning is safely ensured when skipping before the first normal rally spawn; this dependency was found and fixed during preparation-skip testing.

For each missing/unfinished city, once only, in Host-private storage:

- Let `w[i]` be its existing six public ideology percentages (sum 100), and `s[p,i]` the player's current six-axis Overall.
- Established nonzero profile compatibility is `C[p] = sum(w[i] * s[p,i])`.
- If only one profile is missing/all-zero, the missing profile uses **50 on every axis** for the same formula, regardless of seat.
- With usable profiles, initial share is `C[0] / (C[0] + C[1])`; zero combined compatibility uses 1/2. Multiply by population, round away from zero; candidate 2 is the exact remainder.
- If both profiles are missing/all-zero, derive a deterministic seed from session GUID + city ID, draw **100 unbiased coin outcomes**, and allocate that proportion of population. This has a 50% expected share and no fixed Host/first-player bonus. This is an aggregate ballot distribution, not synthetic NPC history.
- Apply the existing bounded city-aligned specialization transfer once, only to established nonzero profiles. Do not apply stage/counter bonuses again.

For illustration, equal compatibility gives 75,000 / 75,000 in İzmir before any applicable specialization. A 70:30 compatibility ratio gives 105,000 / 45,000 before that transfer. These are formula illustrations, distinct from the measured phone example above.

Generated snapshots are immutable aggregate records; they explicitly have no NPC allegiance history. Deterministically shuffled aggregate count batches reveal integer votes while keeping each counted total consistent. Future results remain Host-private until their normal current-city reveal. All three cities, phones, runoffs, majority winner, balcony, warehouse and WIN remain playable after a skip.

## Cursor fix and visible UI checks

The cause was the player name being placed in `GUIContent.tooltip` by the existing fitted name label and Overall name helpers. Only the unintended tooltip payload was removed; visible names and stable network identities remain.

Visible controlled test windows were authorized by the user. Real rendered screenshots were captured with Host **1920×1080** and Client **1366×768**. Inspected evidence under `../Verification/`:

- `campaign-mcp-df93c2d8062c4cb8b1b9223802e0e993/host--1-SpeechPreparation.png`
- `campaign-mcp-df93c2d8062c4cb8b1b9223802e0e993/client--1-SpeechPreparation.png`
- `campaign-mcp-df93c2d8062c4cb8b1b9223802e0e993/host-0-PhoneSpending.png`
- `campaign-mcp-df93c2d8062c4cb8b1b9223802e0e993/client-1-PhoneSpending.png`
- `campaign-funds-e27806a3829c48c3ab140ff38ce7c45f/client-0-PhoneSpending.png`

The new top button fits between Sekreter and own credits without overlapping; leading peer has no unsolicited call; AI-text and rule-only no-funds call panels are readable; future TV cities remain “AÇIKLANMADI”. At 1366×768 the right Secretary card intentionally occupies the right portion of the 3D view while the results TV remains visible. These are controlled Development captures, not a claim that a human manually clicked every Release button or physically tested microphones. Final hover/Tab/phone input acceptance is listed below.

## Automated verification evidence

All paths below are under `../Verification/`.

| Test | Actual result/evidence |
|---|---|
| Backend | **197 passed, 0 failed, 0 skipped**; `Backend/final.trx`, `backend-final.log` |
| Local STT | **11 passed**; `stt-tests-offline.log`; bundled Small CPU INT8, generated-silence real-engine responses 0.003/0.006 seconds, no physical speech claim |
| New early-vote models | **1024** profile/swap/count cases; **512** zero-profile seeds; conservation, symmetric neutral prior, deterministic progressive totals |
| Secretary deterministic selection | **12096** public-opportunity cases, **12003** exact-rounding cases; ties, large gaps, funds, masks, no private state |
| Phone ledger | **9216** simultaneous mask/population/extreme cases, **2500** range samples; exact top-tier maximum additionally measured |
| Existing gameplay/model chain | Unity Task1–9B/visual/audio/voice/STT/Ready/timeout/privacy checks passed in both Release build logs; 3 cities/345000 voters, two 40s slots, 5s prep, 120s invalid-turn and 30s election reveal retained |
| Normal actual Fusion campaign | `campaign-campaign-8916908c99c9418ca9c393122a0359d6`: both peers PASS, six stage slots, nine Ready barriers, 3 elections/purchases, balcony/warehouse/MatchComplete |
| Pending-AI skip + preserved locked city + real MCP | `campaign-mcp-df93c2d8062c4cb8b1b9223802e0e993`: both peers PASS and return-menu cleanup; auth/cancel/duplicate/stale/private/late-result checks |
| Client trailing/no funds + reject/bluff | `campaign-funds-e27806a3829c48c3ab140ff38ce7c45f`: both peers PASS, full 3-city election/finale and menu cleanup |
| Active speech skip + unestablished profiles | `campaign-speech-6297308a04554bab8858a562df5da827`: both peers PASS through finale/menu |
| Disconnect at city summary | `campaign-disconnect-summary-45a652270f074186a691d8efc0f01982`: Host cancellation with historical locks preserved, Client shutdown PASS |
| Real packaged Windows services | `services-final.log`, `ServicesFinal/`: keyless Client STT-only, missing-key Host rejection, configured-process Host health, role switch/reuse/foreign-port ownership/crash retry/cleanup PASS |
| Compiled preservation | `compiled-preservation.json`: 1478 methods/platform; platform gameplay methods match; no temporary drivers; changes outside approved type scope rejected |
| Mac static native/dependency checks | `mac-native.json`: 129 native files include ARM64, 403 non-system dependencies resolved, no Windows native payload; 463 managed CLR DLLs |
| Mac offline signature integrity | `mac-adhoc-hashes.json`: 137 slices, 70252 code pages, 7472 resource hashes PASS; no native Gatekeeper/notarization claim |
| Package integrity/security | `packages.json`, platform manifests, `large-artifact-security.json`: CRC/every file hash/modes verified; no credential-pattern findings; 9 large artifacts additionally scanned |

The service test's configured Host key was an explicit non-secret dummy fixture value; health/bootstrap performs no inference. It verifies process inheritance and routing, **not** validity/credit of any real key. Missing-key handling was exercised in the real packaged backend/supervisor; a fresh human Release-menu click-through remains manual.

Existing historical test log labels may mention superseded phases/timings; actual current assertions and Phase5C/ElectionRevamp checks enforce 40/5/120/30/15. Historical reports were not rewritten.

### Test harness issues retained transparently

Early test runs exposed harness problems: accelerating only the network phone timer while leaving the ledger deadline unchanged; converting a reflected Fusion `NetworkBool` directly to `bool`; testing asynchronous menu shutdown before `stopping` finished; and invoking a child service with a relative root. These were corrected in verification tooling. The preparation-skip run reached the full finale but its old menu assertion failed; later corrected speech/funds/MCP runs prove menu cleanup.

`run-skip-mcp2.log` contains a trailing PowerShell wrapper error **after both peers' completion and cleanup PASS**: it checked an unset/stale `$LASTEXITCODE` after another PowerShell script. The wrapper check was removed; peer result files and the three MCP handler assertions were independently aggregated in `final-evidence-summary.json`. The successful long scenario was not needlessly repeated. No outstanding gameplay failure was hidden by deleting evidence.

## Deployment and preserved systems

Host: bundled local STT + PoliticalAI, loopback only, existing Fusion authoritative routing. Client: bundled local STT only, no OpenAI-key check or backend start. Models, scoring rubric, microphone pipeline, voice/mute, crowd sounds, equal-weight Overall, specialization, donations, Ready flow, 40-second speeches/5-second preparation, 120-second AI invalidation, election timers, winner/finale and private boundaries remain, except the explicitly approved phone/skip changes.

`OpenAiCredentials.Read()` now reads only the backend process environment; it no longer falls back to the Windows user store. Missing Host key produces Turkish setup guidance and keeps the menu available. The supervisor strips the key from STT. No Ollama or gateway. Both packages include platform-native self-contained .NET services, Python 3.12, faster-whisper Small CPU INT8 and the local model. Unity Hub is unnecessary on the other PC/Mac.

Package files were scanned for credential-shaped material; the known .NET CoreLib culture-table false positive was verified by exact Microsoft runtime hash. **No old secret was read for an exact-value scan**; pattern scanning is bounded assurance, not a guarantee against every possible secret format. Ignored local Photon AppSettings is retained for connectivity and is not staged. Public-distribution asset licensing was not re-approved: inherited UNVERIFIED audio provenance remains a limitation.

## Changed files and reasons

Paths are relative to this Source. The exact 57-file list (including `.meta`, tests and packaging helpers) is in `../Verification/source-changes.json`.

| File/group | Purpose |
|---|---|
| `Assets/Game/Scripts/Networking/PhoneSpendingLedger.cs`, `FusionLauncher.PhoneUI.cs` | Only approved prices/ranges/cap and visible cap text |
| `SecretaryOpportunity.cs`, `MatchController.Secretary.cs`, `FusionLauncher.Secretary.cs` | Trailing-only legal selection, explicit no-purchase reasons, bounded preparation/receipt/approval and existing call UI |
| `MatchController.Phone.cs`, `MatchController.ActionPlans.cs`, `MatchController.cs` | Full15 timer after receipt; bind manual approval expiry to actual window; integrate preparation and cancellation |
| New `LiveMcpBridge.Secretary.cs`; backend `Live/SecretaryAdvice.cs`, `Live/LiveEndpoints.cs`, `Live/LiveStateStore.cs` | Authenticated scoped MCP context and single bounded explanatory request |
| New `MatchController.SkipElection.cs`, `FusionLauncher.SkipElection.cs`, `EarlyElectionVotes.cs` | Joint skip/cancel guards, atomic retirement, symmetric seeded aggregate ballots |
| `ElectionCountPlan.cs`, `RallyAudienceState.cs` | Immutable aggregate snapshot and progressive count support without fabricated NPC history |
| `RallyPlayerSpawner.cs` | Ensure existing player spawn path works when skip precedes normal rally spawning |
| `FusionLauncher.UI.cs` | Place skip control and remove only unintended name tooltips |
| `LocalDeployment.cs`, backend `OpenAI/OpenAiResponses.cs`, `Tools/Deployment/Supervisor/ServiceSupervisor.cs` | Clear Turkish missing-key guidance, process-env-only credential read and new service contract |
| Backend `Commander/PhonePlans.cs` | Allow the bounded pre-spending preparation interval while retaining actual window validation |
| Backend `KnowledgeBase/Approved/{phone,election,economy}-v1.md`, `docs/ELECTION_REVAMP_RULES.md` | Active approved rule text; historical verification files retained |
| `ProjectSettings/ProjectSettings.asset` | Release version 5.1.0 |
| `Assets/Game/Editor/ElectionRevampChecks.cs`, existing `Phase5CChecks`, `RallyElectionChecks`, `RallyPhoneChecks` | New deterministic models and adjusted approved expectations; no runtime drivers |
| Backend `Tests/{SecretaryRevampTests,AssistantTests,LiveMcpTests}.cs` | Genuine SDK/security/deadline tests and current RAG/tool inventory expectations |
| `Tools/Verification/ElectionRevamp*`, `Run-ElectionRevamp*`, `RevisionCampaignSmokeProbe.cs` | Controlled two-peer/real-MCP fixtures; old price assertion corrected; excluded from deliverables |
| `Tools/Deployment/{Assemble,Package,Scan,Verify}-ElectionRevamp*`, `ElectionRevampTests/` | Native packaging, lifecycle, security, dependency/signature and binary-preservation evidence |

## Deliverables

- Matching source worktree: `D:\PNL_Distribution\ElectionRevamp\Source` (uncommitted changes intentional).
- Windows Release: `D:\PNL_Distribution\ElectionRevamp\Windows\Game\PoliticiansNeverLie.exe`.
- Windows ZIP: `D:\PNL_Distribution\ElectionRevamp\Windows\Politicians_Never_Lie_Windows.zip` — **675725753 bytes**; unpacked game **1070679362 bytes**, 3073 files.
- macOS Release: `D:\PNL_Distribution\ElectionRevamp\macOS\Game\PoliticiansNeverLie.app`.
- macOS ZIP: `D:\PNL_Distribution\ElectionRevamp\macOS\Politicians_Never_Lie_macOS.zip` — **658586521 bytes**; unpacked game **1051615087 bytes**, 3754 files.
- Hashes: `../SHA256SUMS.txt`; package manifests/evidence: `../Verification/`.
- Setup: `../README_TR.md`, also inside each ZIP. Cross-platform matrix: `../Verification/CROSS_PLATFORM_RELEASE.md`.
- Exact changed-file hashes: `../Verification/source-changes.json`.

Release builds were made without the temporary drivers. Probe Development builds remain only in Staging for reproduction and are not deliverables or packaged. No earlier verified build was overwritten.

## Reproduction (no paid calls)

Run from this Source, with `OPENAI_API_KEY` cleared in the test process and TEMP/TMP directed to `D:\PNL_Distribution\ElectionRevamp\temp`:

```powershell
$env:OPENAI_API_KEY=''
$env:TEMP='D:\PNL_Distribution\ElectionRevamp\temp'; $env:TMP=$env:TEMP
$env:PNL_OPENAI_USAGE_LOG=''
dotnet test Backend/PoliticalAI/Tests/PoliticalAI.Tests.csproj
# Existing bundled offline model; never substitute a network-download fallback.
$env:PNL_STT_MODEL='D:\PNL_Distribution\ElectionRevamp\Windows\Game\Runtime\STT\model'
& 'D:\PNL_Distribution\ElectionRevamp\Windows\Game\Runtime\STT\python\python.exe' -m unittest discover -s Tools/SpeechToText -p 'test*.py'
# Actual packaged services; use a NEW evidence directory on rerun.
dotnet run --project Tools/Deployment/ElectionRevampTests -- 'D:\PNL_Distribution\ElectionRevamp\Windows\Game' 'D:\PNL_Distribution\ElectionRevamp\Verification\ServicesRerun'
```

`ElectionRevampChecks.Verify` / `VerifySinglePurchaseMaximum` are Unity Editor entry points. The retained `Staging/ProbeV5` supports `Tools/Verification/Run-ElectionRevampCampaign.ps1` and `Run-ElectionRevampSkip.ps1 -Mode speech|funds|prep`; MCP uses `Run-ElectionRevampMcp.ps1` plus the built controlled backend fixture. Visible windows require user consent. These scripts use real Photon and controlled inference, not a paid provider. Never copy probe components into a deliverable build. Package generators refuse to overwrite existing archives/builds; use a new versioned output for a rebuild.

## Remaining manual acceptance

1. Extract the complete Windows package; launch fresh with missing process key, choose Host, confirm Turkish instructions/menu access. Choose Client with no key and confirm connection to a valid Host. Verify no Client PoliticalAI process.
2. Configure a NEW restricted valid Host key using `README_TR.md`; separately authorize any paid test. Verify one real speech evaluation and one Secretary explanation, including quota/network failure fallback. Health alone does not prove model access.
3. On two physical devices, verify both voice directions, spatial attenuation, mute, simultaneous real Turkish STT and early speech end. No microphone was used in this task's automated windows.
4. Check both resolutions, Tab/FPS, mouse hover over names, no cursor name label, physical phone interaction, approve/reject/bluff and readable 15-second timer starting only after the call is available.
5. One skip approval must wait; cancel it; then approve both during speech/evaluation. Verify all three TV cities, confidential spending, majority/finale/WIN, menu return and fresh session. Disconnect during preparation/spending must use the existing cancellation path.
6. On Apple Silicon macOS 14+, verify ad-hoc application launch/Gatekeeper, microphone permission, Finder environment inheritance, native services, and all cross-platform pairings. There is no Developer ID/notarization and no physical Mac acceptance yet.

No measured live-API latency or physical cross-platform/audio acceptance is claimed. No remaining automated gameplay failure was found in the final scenarios. Stop at Election Revamp verification.
