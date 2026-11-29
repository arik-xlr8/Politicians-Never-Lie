# Task 8B — Secret Phone Spending Verification

Verified: 2026-11-29. Build identification: **8B.1**, Unity 6000.3.9f1, Windows x64.

Task 8B is implemented and automatically verified. Task 8C, subsequent city counting, winner declarations, runoff speeches and ending scenes are not implemented. No commit or push was performed.

## Scope and authoritative rules

Read `Political_Mayhem_Final_Gameplay_Spec.md`, the complete `Politicians_Never_Lie_Guncel_Gameplay_Spec_2026-11-29.md` (located at repository root), and `TASK8A_VERIFICATION.md`. Later approved revisions remain intact: 30-second speech review, 120-second atomic AI invalidation, custom names, public city demographics, private finances, immutable campaign snapshots and Host-authoritative Ready gates.

The state flow is now:

`ElectionCounting (30s) → PhoneSpendingPending → PhoneSpending (15s) → CityResultPending`

The Host starts and closes the spending window. At the deadline, decisions lock and the adjusted result is stored privately. The public screen explicitly continues showing the **pre-spending count** and says that the result is pending. It does not declare a winner or advance to another city. This is the intentional Task 8C boundary, not an indefinitely running spending timer.

## Implementation

Two primitive desk phones are placed beside the existing election-room player positions. Each player's own phone is immediately within the 1.8-unit interaction radius. Pressing E requests use from the Host; after acknowledgment, the private menu opens and releases the cursor. E, Tab or the Close phone / FPS button returns to FPS control. Leaving the phone panel, losing focus or ending the phase releases phone use. Host movement processing blocks movement/look while that player uses the phone.

The public cosmetic state raises the receiver and changes the phone label to IN USE. Opening a phone has no cost and no vote effect: both players can bluff. The opponent receives neither purchases nor balance nor sampled effects. Phone ownership uses existing PlayerRef identities; cosmetic display names do not authorize purchases.

| Action | Exact cost | Published possible advantage |
|---|---:|---:|
| Herkese çiğ köfte ısmarla | 300 PC | 0.5–1.5 percentage points |
| Seçmenlere bedava çay dağıt | 500 PC | 1–2 pp |
| Halka 30 TL Akbil dağıt | 800 PC | 1.5–3 pp |
| Ücretsiz otobüs seferi başlat | 1200 PC | 2–3.5 pp |
| Ülkede petrol bulduk de, medyaya yay | 2000 PC | 3–5 pp |

All five cost 4,800 PC. Each action is once per player per city. Purchases deduct exact costs from the existing Host-private campaign balance; balances persist and never become negative. The menu displays only its owner's balance, purchased/unavailable states and published ranges.

The Host validates RPC source identity, active roster, session identifier, election city, spending start tick, phase/deadline, physical proximity, phone-use state, action ID, duplicate mask and affordability. Clients cannot choose another purchaser's PlayerRef. Owner-targeted receipts contain only that owner's balance, purchase mask and status; monotonic receipt sequences reject stale updates. Sampled effects are absent even from these private receipts.

### Vote arithmetic and privacy

`PhoneSpendingLedger` is plain Host memory, not replicated state. A fresh private Host seed initializes deterministic sampling of all ten player/action outcomes before purchases, at 0.01-percentage-point precision. Consequently, network arrival order cannot change a player's sampled action effect. Each player's accumulated advantage is independently capped at 1,000 basis points (10 pp).

At the boundary, the net transfer is `population × (cappedFirst − cappedSecond) / 10000`. It is rounded once to the nearest whole ballot, with symmetric half-away-from-zero rounding, then clamped to valid candidate totals. The second total is the population minus the first. Equal advantages cancel. No NPC-sized rounding, additional voters or repeated campaign influence is introduced.

The original five `RallyCityVoteSnapshot` instances and their 100 NPC allegiances remain unchanged. Adjusted results are separate immutable `AdjustedCityResult` records in a private Host dictionary. Neither adjusted votes nor future-city results enter the public count state, menu, debug overlay or phone receipts.

## Actual automated evidence

### Model and regression checks

`Assets/Game/Editor/RallyPhoneChecks.cs` passes, including:

- **15,360** simultaneous purchase-mask cases: five city populations × three initial splits (0%, 50%, 100%) × 32 × 32 action masks. Checks exact charges, duplicates, reordered requests, cap, clamping, conservation and original snapshot immutability.
- **2,500** single-action range checks across 500 seeds and all five actions.
- Exact 15-second deadline: final valid tick accepted, deadline tick rejected; early close rejected; close idempotent; signed tick wrap handled.
- Invalid player/action IDs, insufficient funds, all-five cost of 4,800, new-city purchase-mask reset and balance persistence; zero-purchase bluff preserves votes and money.
- Fractional example: 75,000 population, 50/50 baseline and +0.55 pp produces **37,913 / 37,087**, with symmetric reverse case. Equal +10 pp effects cancel.
- Owner-targeted RPC schema, source authority, private storage, immutable adjusted result, phone reach and menu bounds.

The existing Task 1–7.5 and Task 8A regression chain also passes. This includes **1,383,120** deterministic counting tick samples; 64 five-city simulations; Ready gates; six speech slots; privacy; names; UI layouts; transcript ordering/duplicates; STT boundary checks; atomic 120-second AI invalidation; Overall 80/20; donation deduplication; and 30-second speech review. These are focused model/editor checks, not another live Ollama campaign. Phase C's focused STT checks reported 8 passed / 0 failed.

Evidence: `Logs/Task8B/clean-builds.log`, `editor-checks.log`, `verification-final-build.log`.

### Actual two-process Fusion checks

The temporary driver used actual Host/Client Fusion sessions, owned network avatars, authenticated RPCs and rendered Windows players. It seeded five real NPC-derived locked snapshots and known synthetic balances; microphone capture and Ollama were disabled. Earlier transitions/counting were accelerated; **the spending window ran for the full real 15 seconds**.

Final successful run: `Logs/Task8B/network/complete-18da885bde38464c8b86ee9bcf0b8aa4/`.

| Observation | Actual result |
|---|---|
| Host and Client deadline | Both recorded start tick 652 / deadline 1612 at 64 Hz: exactly 960 ticks = 15 seconds |
| Host close | Entered CityResultPending at tick 1612; Client observed it at tick 1615 (replication delay, not an extended purchase window) |
| Simultaneous purchases | Host purchased all five from 4,800 PC; Client purchased first three from 1,600 PC; both ended at zero |
| Private receipt distinction | Host mask 31; Client mask 7; each saw only own confirmed purchases/balance |
| Forged/repeated requests | Foreign session, future city, stale start, invalid IDs, out-of-range use and buy-without-use rejected; duplicates did not charge again |
| Insufficient funds | Remaining Client actions rejected without charge |
| Bluffing | Both raised receivers with unchanged budgets and no purchases |
| Input/cursor | Phone interaction methods opened private menus, released cursor, blocked synthetic network movement and returned to FPS through Tab handling |
| Phase end and late requests | Menus closed, phone flags cleared, decisions locked; late requests did not modify balances, snapshots or adjusted result |
| Result secrecy | Exactly one adjusted result on Host, none on Client; replicated pre-spending count unchanged; future cities unrevealed |
| Preserved state | Five original snapshots, prior history/Overall and public Overall fingerprint unchanged; legitimate spending was excluded from the balance fingerprint |
| Safe boundary | Stayed at CityResultPending for the observation period without next-city count/winner; subsequent Client disconnect cancelled the match |

A separate run disconnected during active phone use: `Logs/Task8B/network/disconnect-phone-98f29860070f41f8a6c7f8d932f57b02/`. Both-peer checks passed; Host cancelled, cleared phone flags/timer and retained original campaign snapshots. Both final runs have `host-result.txt` and `client-result.txt`; no exception/error/warning matches were found in their player logs.

### Visual evidence

Actual rendered captures were inspected at **1920×1080 (Host)** and **1366×768 (Client)**. The first capture exposed a clipped menu footer; it was fixed with bounded action rows and a dedicated close-button area, then rebuilt and rerun successfully. Use the final run above, not the earlier `complete-0c496ace...` captures.

- [Client private bluff menu, 1366×768](Logs/Task8B/network/complete-18da885bde38464c8b86ee9bcf0b8aa4/client-bluff-menu.png): all five actions, published ranges, own balance, status and Close phone / FPS fit.
- [Host purchased menu, 1920×1080](Logs/Task8B/network/complete-18da885bde38464c8b86ee9bcf0b8aa4/host-purchased-menu.png): purchased states, compact buttons and zero own balance. “Purchase unavailable” reflects the fixture's deliberately invalid final action request.
- [Client view of opponent's raised receiver](Logs/Task8B/network/complete-18da885bde38464c8b86ee9bcf0b8aa4/client-phone-room.png): visible opponent avatar, desk phone and public receiver state. The fixture temporarily suppressed the HUD only for this world-view capture.
- [Client result-pending screen](Logs/Task8B/network/complete-18da885bde38464c8b86ee9bcf0b8aa4/client-result-pending.png): pre-spending totals explicitly labeled; no adjusted outcome, winner or future result.

The left ideology/Overall panels, modern theme, names, history/economy controls and Tab behavior remain present. Blank Overall values in the fixture are intentional: it does not fabricate scored speeches.

## Clean deliverables

Both outputs were built after removing the temporary smoke driver and its meta from the isolated build project's Assets. Test source remains outside deliverable Assets under `Tools/Verification/`. Cecil inspection of both shipped Assembly-CSharp DLLs confirms no SmokeProbe/editor-check types; AI=120s, review=30s, counting=30s, phone=15s, version=8B.1. Development diagnostics exist only in Development. Both clean players stayed running for an 8-second headless startup check, with no exception/error/warning log matches.

| Output | Location | Files | Bytes | Unity build time |
|---|---|---:|---:|---:|
| Development | `Builds/Task8B/PoliticiansNeverLie.exe` | 309 | 185,873,549 | 15.670s |
| Release | `Builds/Task8BRelease/PoliticiansNeverLie.exe` | 189 | 118,284,863 | 20.109s |

Assembly-CSharp SHA256:

- Development: `45452637363674551f28d57ddfc7dd9166290d5bf59fc95bb35d017c410d0d61`
- Release: `1225570e2087a21c1d8820e9f00f4ac6324150a0bbacb49b23d52ea3b4e569e6`

Copy verification hashes every shipped file against its build output. **All 8,947 pre-existing build files remain byte-identical**, including Task 8A. Runtime/editor C# files in the isolated build project match current source. Evidence: `Logs/Task8B/build-artifacts.json`, `clean-binary-checks.txt`, `clean-startup-result.txt`, `preservation-check.json` and `clean-builds.log` (successful batch exit).

### Changed files relative to the Task 8B starting point

- Added `PhoneSpendingLedger.cs`, `MatchController.Phone.cs`, `FusionLauncher.PhoneUI.cs` and their meta files: Host-only spending/accounting, authenticated requests/private receipts, private phone UI.
- Updated `MatchController.cs` and `MatchController.Election.cs`: appended phases, tick processing, cancellation cleanup and election-room eligibility.
- Updated `RallyElectionRoom.cs`, `RallyPlayer.cs`: reachable placeholder phones/public receiver state and movement restriction while using them.
- Updated `FusionLauncher.cs`, `FusionLauncher.UI.cs`, `FusionLauncher.ElectionUI.cs`: E/Tab/focus/menu integration, compact action colors and safe pending display.
- Updated `RallyBuildInfo.cs` to 8B.1.
- Added `RallyPhoneChecks.cs`/meta and external `Tools/Verification/RallyPhoneSmokeProbe.cs`, `Run-PhoneSmoke.ps1`.

Existing Task 8A uncommitted work was preserved. No scoring prompts, AI model/backend, STT capture, campaign generation, Overall/donation formulas or Ready implementation were modified.

## Reproduction and manual two-PC checklist

Focused editor entry point: `RallyPhoneChecks.RunChecks`; clean build entry point: `RallyPhoneChecks.BuildDeliverables`. Use an isolated project and new output folders. For the network fixture only, temporarily copy `Tools/Verification/RallyPhoneSmokeProbe.cs` into the isolated Assets, invoke `RallyPhoneChecks.BuildVerification`, then run `Tools/Verification/Run-PhoneSmoke.ps1 -Mode complete` and `-Mode disconnect-phone`. Remove that driver and meta before any deliverable build. Never ship the verification executable.

1. Transfer the **entire** `Builds/Task8BRelease` folder through LocalSend to the second PC; include Data, DLLs and Mono folders, not just the EXE. Use 8B.1 on both peers. Keep previous builds separately.
2. Start each PC's existing independent local STT service on localhost port 8765. On the designated Host PC only, run existing Ollama `llama3.1:8b` and PoliticalAI at `127.0.0.1:5166`. Keep services private. The Client needs neither Unity Hub nor Ollama.
3. Enter distinct display names, create/join the same room and complete the campaign using existing speech/Ready controls. Confirm voice capture, the 30-second review, city transitions and private finance views as usual.
4. After the fifth summary, verify the shared election room and 30-second first-city count. Confirm both screens show the same 15-second phone countdown immediately afterward.
5. On each PC, press E beside its own phone. Verify own balance only, released cursor, readable five actions and no movement/look while interacting. Leave one player buying nothing while the other watches the lifted receiver; the cosmetic must not reveal a purchase.
6. Use E/Tab/Close to return to FPS and reopen during the window. Also check Escape, another panel, focus loss and regain. Verify physical key/click behavior and readability on both supported resolutions.
7. Buy affordable actions on both PCs at once. Confirm exact cost, one purchase per action, disabled purchased/unaffordable buttons, no negative balance and no opponent spending detail in history/economy/debug views.
8. At 15 seconds, verify menus/receiver state close, late clicks do nothing and the pending screen shows only pre-spending votes. No winner, adjusted result or next-city count should appear in Task 8B.
9. In a separate session, disconnect a player during phone use; verify the other peer cancels with no winner. Start a new session and confirm no previous phone state/balance receipt leaks into it.

## Limitations / remaining manual work

- Physical two-PC, manual E/Tab/mouse clicks, live microphone and real Ollama campaign testing were **not** performed for this task. The actual Fusion test used two processes on one PC, controlled fixtures and invoked input-handler methods; it is not a claim of physical keyboard/hardware verification.
- Final clean Development/Release players received startup/binary checks. Rendered multiplayer checks used the verification Development player with identical runtime source, before removal of the external driver. Release was not used for a full live campaign.
- No artificial packet-loss/high-latency stress campaign was run. The deadline is Host receipt time; a click sent too late to arrive before the deadline is rejected, even if a delayed client display still shows time remaining.
- Phones and raised receivers are functional primitives, not final art or hand animation. World labels foreshorten from side angles; the private action menu is the readable source of purchase information.
- Task 8C still must authorize adjusted-result disclosure and subsequent city progression. Ledger/reset behavior is tested for later cities, but this build intentionally cannot advance beyond the first CityResultPending boundary.
- Privacy follows the existing trusted-Host architecture; it is not protection against a modified Host inspecting its own authoritative memory. No new voice-chat system was added.

No unresolved automated Task 8B failure remains. The manual hardware/usability checks above remain outstanding.
