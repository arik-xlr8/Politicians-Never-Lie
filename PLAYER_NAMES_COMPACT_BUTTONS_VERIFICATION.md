# Player Names & Compact Buttons — verification

Completed 2026-11-29. Version **7.5I.3**, Unity **6000.3.9f1**, Windows x64.

## Delivered behavior

- `Player Name` appears before the Create room (Host) and Join room (Client) actions. Both use the same validated input. Invalid input stops connection before a runner is created.
- Names are trimmed and normalized to Unicode NFC, then limited to 2–20 UTF-16 characters. Turkish letters, letters/digits, ordinary spaces, apostrophes, hyphens, dots and underscores are accepted. A letter or digit is required. Markup, brackets, controls, bidirectional overrides, zero-width characters, malformed surrogates and emoji are rejected. Raw input is bounded at 128 characters before normalization.
- The Host stores two public `NetworkString<_32>` names. Registration uses Fusion-authenticated `RpcInfo.Source`, has no client-supplied target PlayerRef, checks active roster membership and Lobby phase, and accepts only the first valid name. Repeated registration and later rename attempts cannot overwrite either identity.
- Duplicate names are allowed and distinguished by fixed `[1]` / `[2]` seat badges. Those brackets cannot be typed into a name. Display names never replace PlayerRef, numeric evaluation ownership or any gameplay identity.
- Lobby Ready requires the player's name to have registered. Normal registration retries every 0.5 seconds until replicated; this does not change Ready countdowns or campaign rules. The input locks during connection and the match.
- Names appear in lobby/Ready statuses, role/speaker information, inter-city Ready, own speech results/history, public Overall headings/profile evidence and the Host's disconnect message. Owner-only results remain owner-only. Narrow header/Overall labels use ellipses and a full-name hover tooltip; full labels remain in wider panels.
- The local choice survives leaving/disconnecting and creating/joining another room in the same running application. Network name bindings reset with the new match. Names are not persisted to disk across application restarts.
- Action buttons use measured label width plus 14 px padding on each side and a 2 px rounding allowance; vertical padding is 8 px, with a 36 px minimum logical height. Multi-line history controls grow in height. Inputs, cards and score areas retain their intended widths. Existing blue/teal/coral/neutral colors, selected/hover/pressed states and corner radii remain intact.

## Focused automated results

| Check | Actual result |
| --- | --- |
| Name validation | PASS: trimming, NFC `I` + combining dot → `İ`, Turkish characters, 20-character name, hyphen/apostrophe; empty/one/21-character, markup, forged seat suffix, control/bidi/zero-width/surrogate/emoji rejection |
| Client source authority | PASS: raw invalid RPCs and premature Ready rejected by Host; test-supplied forged local `RpcInfo.Source` could not write the Host's name; valid name bound to the real sending client |
| Immutability and duplicates | PASS: both peers used `Çağrı İpek Öztürk Şü`, saw the same names with distinct seats; repeated rename attempts during every observed phase had no effect |
| Lifecycle | PASS: distinct `İpek Çığ Öşü` and 20 `W` characters synchronized in Release; disconnect/new room preserved local input but reset old peer name, session binding, Ready and history |
| Campaign continuity | PASS: six first-city slots, summary, explicit Ready gate/countdown, next-city preparation and one next-city slot; names remained stable on both peers |
| Privacy / invalid turns | PASS: owner-only transcripts/history/results/donations; client lacks host-private audience and vote snapshots; simulated 119.99 s pending / 120 s invalid; partial and late results cannot leave permanent effects |
| Existing input handlers | PASS: programmatic UI/FPS toggle and input clearing through lobby, countdown, preparation, speech, evaluation, review, summary and Ready; unauthorized End Speech rejected; authorized/duplicate End Speech exercised |
| Compact layout | PASS: actual GUIStyle measurements fit labels, rendered at 1920×1080 and 1366×768; selected history navigation and Ready screenshots inspected |
| Prior regression chain | PASS: Task 1–7 and Phase A/D/E/F/G/H/I/header checks, including 64 five-city simulations, four Ready boundaries, immutable snapshots, 80/20 Overall, voting/influence limits, private state and 30/120-second constants |

The campaign fixture used **two real Fusion processes on this PC**, Host at 1920×1080 and Client at 1366×768, D3D11 windowed rendering. It used controlled HTTP evaluation responses and simulated failure clocks, with microphones disabled. The first review elapsed normally for 30 seconds; later review clocks were advanced only after confirming the same 30-second target tick on both peers. This is not a new live microphone/Ollama or physical two-PC test.

Evidence:

- [Development build/check log](Logs/PlayerNamesCompact/build-verification.log).
- [Campaign Host results](Logs/PlayerNamesCompact/campaign/4e5ce1da8ff6476eaae9058bd96af2fd/host-results.txt) and [Client results](Logs/PlayerNamesCompact/campaign/4e5ce1da8ff6476eaae9058bd96af2fd/client-results.txt): seven owner records each; valid/invalid outcomes agree; disconnect still cancels and prior locked city remains intact.
- [Release lifecycle Host](Logs/PlayerNamesCompact/lifecycle/86205d78414543f38453a2fab4c8055c/host-result.txt) and [Client](Logs/PlayerNamesCompact/lifecycle/86205d78414543f38453a2fab4c8055c/client-result.txt): both reached `PASS lifecycle complete`.
- [Release verification build log](Logs/PlayerNamesCompact/build-release-verification-final.log).

The first isolated lifecycle build failed because its test driver tried to assign the readonly `RpcInfo.Source` field directly. The driver now constructs that deliberately forged test metadata via boxed reflection. The corrected Release verification build and both-peer lifecycle run passed. No production change was needed for this test-only compilation issue.

### Measured button sizes

Logical HUD units (the established 1280×720 layout scales to the screen):

| Label | Width × height |
| --- | --- |
| Ready | 74 × 36 |
| Create room | 114 × 36 |
| Join room | 96 × 36 |
| End speech | 110 × 36 |
| My counterpropaganda | 185 × 36 |
| Counterpropaganda 3 / Skipped • AI / transcript failure | 231 × 51 |

The button wrapper still uses `GUILayout.Button` with its original enable conditions, frame guard, focus IDs and callbacks. Programmatic action tests are not physical mouse click evidence.

## Visual evidence

58 campaign and 8 lifecycle screenshots were captured. Representative inspected images:

- [1920×1080 initial name input and compact connection actions](Logs/PlayerNamesCompact/campaign/4e5ce1da8ff6476eaae9058bd96af2fd/host-initial-menu.png).
- [1366×768 duplicate Turkish names in lobby](Logs/PlayerNamesCompact/campaign/4e5ce1da8ff6476eaae9058bd96af2fd/client-names-lobby.png).
- [1366×768 active rally, speaker name, compact footer and unchanged left panels](Logs/PlayerNamesCompact/campaign/4e5ce1da8ff6476eaae9058bd96af2fd/client-compact-rally.png).
- [1920×1080 named history and compact selected navigation](Logs/PlayerNamesCompact/campaign/4e5ce1da8ff6476eaae9058bd96af2fd/host-city0-slot2-history.png).
- [1920×1080 inter-city Ready names/button](Logs/PlayerNamesCompact/campaign/4e5ce1da8ff6476eaae9058bd96af2fd/host-ready.png).
- [1366×768 maximum-width name and Turkish peer name in Release](Logs/PlayerNamesCompact/lifecycle/86205d78414543f38453a2fab4c8055c/client-registered-lobby.png).
- [1920×1080 fresh session with retained local names](Logs/PlayerNamesCompact/lifecycle/86205d78414543f38453a2fab4c8055c/host-new-session-lobby.png).

No card overlap or clipped button label was observed in these images. Long names intentionally abbreviate in the fixed-size header/Overall columns; badges and full labels are visible in the lobby/Ready panels, with full-name tooltips available in interactive mode. The pre-game image remains visible in menu/lobby captures and absent in gameplay/Ready captures.

## Clean deliverables

| Configuration | New output folder | Build time | Packaged files / bytes |
| --- | --- | --- | --- |
| Development | [Builds/PlayerNamesCompact](Builds/PlayerNamesCompact/) | 25.77 s | 309 / 185,835,090 |
| Release | [Builds/PlayerNamesCompactRelease](Builds/PlayerNamesCompactRelease/) | 19.18 s | 189 / 118,255,169 |

Run `PoliticiansNeverLie.exe` from the **complete folder**. Both computers must use this matching version because the public Fusion state now includes names. Previous build folders were not overwritten.

- [Clean build log](Logs/PlayerNamesCompact/build-clean.log): both builds succeeded; Unity exited successfully.
- [Binary inspection](Logs/PlayerNamesCompact/clean-binary-checks.txt): no smoke probes/editor checks in either build; Release excludes development diagnostics; compiled AI timeout = 120, review = 30.
- [Artifact manifest](Logs/PlayerNamesCompact/build-artifacts.json): all 498 packaged files hash-verified against isolated build outputs; `DoNotShip` directories excluded.
- [Source comparison](Logs/PlayerNamesCompact/clone-source-comparison.json): all 43 project C# files match the isolated build source; no temporary probe in either Assets/Game tree.
- [Clean startup](Logs/PlayerNamesCompact/clean-startup-result.txt): both clean executables ran eight seconds headlessly without unexpected exit, detected exception or probe startup, then were deliberately stopped. Rendering evidence comes from verification builds, not this headless check.

Assembly-CSharp SHA-256:

- Development: `7ea276897429bb32f13e604dab35b05defb50f9a07efb12b06a019eb06d427a7`
- Release: `f18e00585fb7ffebf812f6bbf3b8c7bef572ebc46a748372e346a86643538e9c`

## Changed files and preservation

Existing runtime files changed:

- `FusionLauncher.cs`: pre-connection validation, frozen local name registration, cleanup and named disconnect message.
- `FusionLauncher.UI.cs`: name field, presentation labels/tooltips and measured button sizing.
- `MatchController.cs`: fresh name initialization and name-registration prerequisite for lobby Ready.
- `RallyBuildInfo.cs`: version identification.

Added runtime files: `RallyDisplayName.cs`, `MatchController.Names.cs` and their Unity metadata. Added verification files: `RallyPlayerNamesChecks.cs`/metadata, Tools-only `RallyPlayerNamesSmokeProbe.cs`, `RallyNamesLifecycleSmokeProbe.cs`, `Run-PlayerNamesLifecycleSmoke.ps1`, and this report. Temporary drivers were copied only into the isolated verification project and removed before clean builds.

[Scope audit](Logs/PlayerNamesCompact/scope-audit.json) compares 196 pre-task files: only the four existing runtime files above changed, with none missing. Backend/model/rubric, STT, other match partials, NPCs, voting/donations, source image/import settings and project settings remain unchanged. The approved loading resource remains `Assets/Game/Resources/load_screen.jpg` (the prior user-approved `load_screen.jfif` image), SHA-256 `d08c7d6e56cf55ed01b3d43177fe1cef50cbd90f058b8653cede7d2437f4a8cb`.

[Previous-build preservation](Logs/PlayerNamesCompact/prior-build-preservation.json): all **7,453** previously present build files match their pre-task hashes. No gameplay timeout, review period, scoring, network ownership, city progression or privacy rule was changed.

## Remaining manual checks / limitations

No unresolved automated test failure remains. Physical keyboard/mouse use, hover tooltips, unusual DPI settings and a real second Windows PC remain manual acceptance items:

1. Transfer the complete new Release folder to both PCs. Keep each PC's localhost STT service and the existing designated Host PoliticalAI/Ollama setup. No new dependency or Client Ollama installation is required.
2. Before connecting, type `Çağrı İpek` on one PC and `İpek Çığ Öşü` on the other. Test empty, one-letter, over-20-character and `<b>name</b>` inputs: a clear validation error should block connection. Create/Join the same room with valid names.
3. Confirm both names on both peers, correct `(you)`/seat badges, Ready status and speaker name. Repeat in a new session with duplicate names. Verify full long names in the lobby and full-name tooltips over abbreviated header/Overall labels.
4. At both requested resolutions, physically hover/click Ready, Create/Join, End Speech and each history selector. Confirm semantic colors, focus/pressed/disabled states, spacing and readable targets. Confirm unauthorized End Speech remains unavailable.
5. Use Tab to enter/leave interactive UI; type in the pre-connection name field, edit with Backspace, alt-tab away/back, and use history controls. Confirm no movement/look or unintended speech/Ready action while interacting.
6. Complete a city, confirm both names remain correct through summary/Ready and next preparation. Disconnect: the match must still cancel. Create a fresh room without retyping the name; old peer/Ready/history data must be absent.

No live microphone, scoring model comparison, expensive full five-city Ollama campaign or manual two-PC hardware test was performed in this task. Unicode validation supports the requested Turkish alphabet; emoji and combining sequences that do not normalize to accepted letters are intentionally outside this name policy. Names are cosmetic labels, not verified real-world identities. Test-only `*Verification` builds under Logs must not be distributed.

No Task 8, unrelated refactor, commit or push.
