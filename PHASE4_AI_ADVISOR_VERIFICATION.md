# Phase 4 — Context-Aware AI Campaign Advisor

**Status: VERIFIED (automated/local); physical two-PC microphone and visible UI acceptance remain manual.**
Date: 2026-12-04. No commits, pushes or merges. Phase 4 only.

## Baseline and preservation

- Source: `D:/PNL_Distribution/Phase3_Audio/Source`, branch `revision/phase3-spatial-voice`, Git base `32f670678e2cc277e714c5ce43338410faf38396` **plus its complete 110-entry uncommitted overlay**. The bare commit is not the playable baseline.
- Isolated source: `D:/PNL_Distribution/Phase4_AIAdvisor/Source`, branch `revision/phase4-ai-advisor`; overlay retained.
- Original Phase 3 Host/Client game DLL SHA256: `d2ea61be30288053c2196a633717d828aba037c40c7de2964c3176e1ca19f9be`.
- 4767 baseline source files remain byte-identical. Exactly 15 existing files changed, listed below. VoiceFix/Phase 3 voice, audio assets, STT, OpenAI speech evaluator/prompts/model configuration, campaign/Ready/election/finale code and rules are unchanged.
- Full original Host/Client file manifests were checked after packaging. STT unit testing created 75 Python bytecode cache files in the old Host interpreter; **no original files changed**. Only those verified new caches were removed, restoring the exact original manifest (`stt-cache-restoration.json`). All previous packages/builds preserved.

## Demonstrated issues and changes

1. The advisor admission list still used the retired inter-city waiting phase and omitted Phase 2 `CityPreparation` / `RallyComplete`. These current Ready phases now accept optional advice; lobby and speech review remain available. No Ready transition code changed. Active speech/evaluation remains prioritized.
2. The existing retry replaced the system message and lost authenticated requester identity. Retry now retains the original identity and context; it no longer demands every number from every source.
3. Baseline replies used headings, large score lists and little practical speech structure. Live synthesis now requests **2–4 natural Turkish sentences, at most 120 words/1200 characters**, a relevant city/profile trade-off and a short argument/promise/conclusion structure, not an automatically written speech. Length is checked, with one bounded repair and transparent failure instead of substitute advice.
4. A fresh Host projection is acknowledged before inference. The request carries its expected revision. Phase/city/speech/Overall changes cancel or reject inference; displayed old advice is cleared. The backend frozen view also rejects changed city demographics/profiles and expired heartbeats. Ready never waits for the advisor.
5. Context selects `self` from the authenticated caller, not text/name/model arguments. It supplies current city, all six public demographic values, own established Overall and phase. Unestablished Overall is null, not six zero scores.
6. The Host may attach **only the caller's final, Complete evaluation from the current atomically Valid turn**: city/slot/role, quality, five criteria and summary. No full transcript, other-player feedback, private ledger, finances, purchases or NPC data are copied. New context fields additionally require the Host gateway key. Missing/invalid/currently unavailable feedback remains null. Historical feedback across retired cities is deliberately not reconstructed.
7. Float Overall display precision is one decimal, matching the practical HUD presentation; e.g. stored `65.4000015258789` becomes `65.4` in advisor display context. Numeric validation accepts Turkish `65,4` as the same value and rejects unsupported `65,5`. No stored scores or MCP DTOs change.
8. Compact advice hides inline source identifiers and the appended source list; existing optional Evidence panel retains citations and actual dynamic tool names. Only advisor wording changed in the UI.
9. Backend/supervisor compatibility is `Phase4.Advisor.1`, preventing an older local backend from silently lacking the new context contract. Existing OpenAI Responses integration and both model IDs are byte-identical to Phase 3.

## Runtime trust and scheduling

`Local Ask → authenticated Fusion RPC source → trusted Host projection/own-feedback allowlist → loopback PoliticalAI → authenticated MCP SDK tools + OpenAI synthesis → targeted owner-only Fusion reply`.

- Same five typed MCP tools; no extra tools or action mechanics. Dynamic calls were observed (city + public Overall + knowledge for strategy). Tool selectors cannot supply player identity.
- Names, user questions, summaries and retrieved passages remain untrusted data. Planner sees completion receipts, not retrieval instructions; synthesis has no tools.
- No hidden individual NPC data, support/vote snapshots, finances or phone choices in the projection/context. Feedback remains request-private and is not added to public MCP state.
- One optional backend admission lease. Critical scoring cancels optional inference immediately; repeated clicks/RPCs cannot start duplicate advice. Existing 90-second optional deadline, 5-second live-state TTL and 120-second critical timeout retained. Max five MCP tool invocations, 400 planning output tokens/call and 480 synthesis output tokens/call, at most one synthesis repair.
- Public-state heartbeat is not paid inference. Paid requests occur only when Ask is activated; no automatic city/Ready inference.
- `OPENAI_API_KEY` is read by existing Host backend environment integration only. No key was printed, written to source or packaged. Client has no PoliticalAI backend, Ollama or local LLM.

## Real OpenAI results and cost

Nine bounded advisor questions total: **two baseline + seven after**, all non-partial. No real full campaign scoring benchmark was rerun. API-backed controlled HTTP fixtures and actual Fusion transport tests are distinguished below. Speech results used for the feedback test were explicitly controlled fixtures, not live microphone scoring.

| Case | End-to-end latency | Distinct MCP tools |
|---|---:|---:|
| Before (controlled HTTP context) / one | 8.512 s | 3 |
| Before (controlled HTTP context) / two | 7.192 s | 3 |
| After (same HTTP context) / one | 6.748 s | 3 |
| After (same HTTP context) / two | 6.256 s | 3 |
| No Overall/history (controlled HTTP context) / one | 8.345 s | 3 |
| Actual Fusion / host personal | 5.544 s | 3 |
| Actual Fusion / client personal | 6.630 s | 3 |
| Actual Fusion / host feedback | 5.364 s | 1 |
| Actual Fusion / client city2 | 6.428 s | 3 |

Measured successful Responses calls: **43**; input **57,111**, including **26,251 cached**, output **3,552** tokens. All used unchanged `gpt-6-luna`.

Calculated usage cost: **US$0.005125**. This is a token-based estimate, not an invoice/account balance query. Rates: $0.10/M uncached input, $0.01/M cached input, $0.50/M output ([official model pricing](https://developers.openai.com/api/docs/models/gpt-6-luna)); maximum generated output includes reasoning where applicable ([Responses reference](https://developers.openai.com/api/reference/resources/responses/methods/create)). Existing integration uses reasoning disabled. Raw usage metadata and answers: `evidence/real-api-summary.json` and referenced JSONL files. Cancelled requests may be billed by a provider even without a returned usage record; no extra successful metered calls were observed here.

### Same context before/after

Controlled İzmir public distribution `[10,20,15,25,25,5]`; Host Overall `[10,20,30,40,50,0]`. Same exact question and context, separate real API calls.

Before (8.512s):

> - **Durum:** İzmir’de şehir dağılımı sosyalist ve demokrat %25, kapitalist %20, liberal %15, komünist %10, faşist %5. Mevcut Overall profiliniz liberal 30, sosyalist 40, demokrat 50, kapitalist 20, komünist 10, faşist 0; bunlar bağımsız puanlardır, şehir yüzdeleriyle aynı ölçüm değildir.
> - **Öneri:** Şehirde sosyalist ve demokrat eksenlerine odaklanın; özellikle mevcut profilinizde daha yüksek olan demokrat puanını korumak temkinli bir tercihtir. Sonraki geçerli sahne konuşması her Overall eksenini %80 önceki puan ve %20 yeni konuşma puanıyla günceller; tutarlı, şehir dağılımına uyarlanmış söylem kullanın.
> - **Belirsizlik:** Şehir dağılımı aday desteği değildir; tek bir eksene odaklanmak kazanmayı garanti etmez.

After (6.748s):

> İzmir’de demokrat ve sosyalist seçmen oranları eşit biçimde %25; mevcut Overall’ında demokrat puanın 50, sosyalist puanın 40, bu nedenle demokrat odaklı bir mesaj profilinle uyumlu olurken sosyalist konulara da yer verebilirsin. Şehir dağılımı aday desteği değildir; mevcut profilini korumak için ani zıt vaatlerden kaçın, çünkü sonraki geçerli konuşmalarda her yeni puan Overall’ı yalnızca %20 etkiler.

Client equivalent: before listed all six city and profile values and stated no speech structure was supplied; after gave a short argument/promise/conclusion structure while correctly retaining the caller's communist Overall 55 and city socialist/democrat 25% values. This is suggested structure, not a new scoring rule.

### Actual Fusion state evidence

- Two real networked processes, Host 1920×1080 and Client 1366×768, same PC. Actual randomized city projection and authenticated player identities. **Public Overall and final feedback were deliberately injected only by removable verification drivers.** They are not production constants.
- Initial actual city: İzmir `[19,16,40,3,20,2]`; Host Çağrı Overall democrat 50, Client Şule communist 55/liberal 20. Distinct personalized advice:

> İzmir’de liberal dağılımı %40, demokrat dağılımı %20; bunlar oy oranı değil, şehirdeki ideolojik dağılımlardır. Demokrat Overall puanın 50 ile profilde güçlü bir uyum noktası; bu eksene odaklanıp mevcut çizgini korumak temkinli bir seçim olur. Sonraki geçerli konuşmalar Overall’ı %80 önceki puan ve %20 yeni konuşma puanıyla günceller; bu nedenle ani bir yön değişikliği yerine tutarlı mesajlar kullan.

> İzmir’de liberal eksen %40 ile en geniş kesim; Overall profilinde komünist puanın 55, liberal puanın 20 olduğundan, tutarlı kalırken liberal seçmene hitap eden somut ve anlaşılır bir öneriye odaklan. 30 saniyelik konuşmanı güçlü bir argüman, uygulanabilir bir vaat ve bunu neden önemsediğini açıklayan kısa bir sonuçla kur; bu bir önerilen yapıdır, puan garantisi değildir.

- Changed actual city in the resumed fixture: Erzincan `[16,0,30,12,11,31]`; Client Overall changed to socialist 65.4. Response correctly used the new city, demographic order and new decimal score:

> Erzincan’da en büyük gruplar faşist (%31) ve liberal (%30); sosyalist payı %12. Profilinde sosyalist Overall 65,4 ile öne çıkarken liberal 20 ve faşist 5, bu yüzden tutarlılığı korumak için sosyalist çizgide somut vaatlere odaklanıp liberal seçmenlere hitap eden gerekçeler ekleyebilirsin; faşist gruba yönelirken önceki profilinle çelişen vaatlerden kaçın.

- Own final feedback used criterion scores 60/70/40/80/50, correctly advising improvement to concrete promises and clarity. The opponent's private feedback canary was absent. No quality/donation/Overall mutation occurred.
- No-history fixture explicitly said Overall had not formed and no prior evaluation was available; it did not invent history or treat null as zero.
- Evidence: `multiplayer-5932726519414adc9d396623e0ac00ca` (two successful personal questions), `multiplayer-24eeda530adf4373bda573493a01f04b` (successful feedback question), `multiplayer-acfb2acbabb44b5ea03ad9b720a9481d` (changed city/Overall, cancel/replay, disconnect/new session and complete run).
- These answers support useful grounding in this small set, **not semantic perfection or guaranteed optimal strategy**. Numerical evidence checks cannot prove every natural-language relationship/interpretation. No invented numeric claim was observed in the nine accepted answers; unsupported-number rejection is separately tested.

## Automated and multiplayer verification

| Check | Actual result / evidence |
|---|---|
| Backend/MCP/OpenAI adapter/ActionPlan/speech regression suite | **170/170 passed**, `evidence/backend-final/*.trx` |
| New advisor cases | Current three Ready phases; Host-only strict feedback schema; forged caller/extra fields; stale revision; requester identity survives repair; null profile; numeric formatting and unsupported values; phase/city/Overall cancellation |
| Existing security/scheduling | Anonymous/forged HTTP and tool selectors rejected; source/chunk citations; injection separation; critical evaluation preemption, duplicates, cancellation, expiry, disconnect; phone approval path unchanged |
| Unity compile/full inherited check chain | Probe and clean Dev/Release all exit 0; Task 1–9B, M1–M5, Phase 2/3, privacy, voice, UI geometry and active timing checks in `unity-deliverables.log` |
| Full controlled Fusion campaign | Both peers PASS: three cities, six speeches, **nine Ready gates**, simultaneous evaluation barriers, invalid/stale guards, three election counts/purchases, majority, balcony, warehouse fall and MatchComplete. `campaign-campaign-558b06562e354fcd9ad26e2ed171bd06` |
| Actual advisor Fusion transport | All five tools readable through Host; private replies; repeat Ask blocked; real city transition updates; cancellation/replay rejected; disconnect cancellation/bridge revocation; no orphan runner; clean new session |
| STT | **11/11 passed** with real local Whisper Small CPU INT8 for generated silence and controlled malformed/error fixtures; `stt-tests.txt`. No physical microphone or raw audio saved |
| Portable services | Owned STT/backend startup, health, authenticated reuse, foreign-key/occupied-port rejection, retry, Client Host-selection rejection, cleanup; `service-tests.txt` |
| Final clean package launch | Both Release packages with restricted PATH, offline local STT health, Turkish/space Client path, owned-helper cleanup; `packaging/clean-startup/results.txt` |
| Compiled artifacts | Three cities, 30s, two slots, two STT segments, six records, AI120 and FPS60. Only advisor-related production IL changes after compiler-generated-name normalization. 1358 production methods identical between probe and clean Development; probe-only additions removed |
| Privacy/package scan | 6158 files scanned; no unexplained credential pattern, `.env`, source/test driver, Ollama, GGUF or DoNotShip output. Known broad-pattern matches belong only to unchanged .NET framework binaries. Client backend absent |

### Verification harness corrections (not gameplay failures)

- First multiplayer runner used an invalid joined absolute output path; fixed before inference.
- First runtime sequence attempted to set read-only `CurrentSlotOutcome`; changed the **test driver** to the actual SlotOutcomes array. Both successful personal API questions were retained, not repeated.
- Next fixture advanced past RallySpeech before Client observed it; added an explicit peer-observed barrier. Successful feedback inference was retained, not repeated.
- Deployment test initially lacked its required directory argument; rerun with the correct argument passed.
- Compiled IL comparison initially treated generated lambda/type renumbering as logic changes. It now canonicalizes generated names by method/field shape while preserving opcodes/constants; strict checks pass.
- Test drivers exist only under Tools/evidence, not clean build Assets. Probe binaries are separate from deliverables.

## Deliverables

| Output | Path |
|---|---|
| Portable Host | `D:/PNL_Distribution/Phase4_AIAdvisor/Host` |
| Portable Client | `D:/PNL_Distribution/Phase4_AIAdvisor/Client` |
| Clean Development | `D:/PNL_Distribution/Phase4_AIAdvisor/Development` |
| Clean Release | `D:/PNL_Distribution/Phase4_AIAdvisor/Release` |
| Isolated source/report | `D:/PNL_Distribution/Phase4_AIAdvisor/Source/PHASE4_AI_ADVISOR_VERIFICATION.md` |
| Raw test evidence | `D:/PNL_Distribution/Phase4_AIAdvisor/evidence` |

Host: 3257 files, 1,147,238,236 bytes. Client: 2901 files, 1,039,220,772 bytes.
Shared Release/Host/Client game DLL SHA256: `c89b66463d4495575d077b2b2147ad788d252bbdcd43274e20d49a005b45d76e`.
Keep each folder intact. Launch `PoliticiansNeverLie.exe`. Host needs the already configured Windows user `OPENAI_API_KEY` and internet; Client needs no API key, Unity Hub, Python, .NET or Ollama install. Local STT is independent on each PC (localhost:8765); PoliticalAI is Host-only on localhost:5166. Do not expose these services to the internet or mix old/new running services.

## Changed files

Existing files relative to the isolated Source (only differences from Phase 3, not all earlier uncommitted work):

- `Assets/Game/Editor/AssistantChecks.cs`
- `Assets/Game/Editor/RevisionPhase1Checks.cs`
- `Assets/Game/Scripts/Networking/FusionLauncher.Assistant.cs`
- `Assets/Game/Scripts/Networking/LiveMcpBridge.Assistant.cs`
- `Assets/Game/Scripts/Networking/MatchController.Assistant.cs`
- `Backend/PoliticalAI/Commander/CommanderContracts.cs`
- `Backend/PoliticalAI/Commander/CommanderEndpoints.cs`
- `Backend/PoliticalAI/Commander/CommanderService.cs`
- `Backend/PoliticalAI/Commander/CommanderSynthesis.cs`
- `Backend/PoliticalAI/Live/AssistantViews.cs`
- `Backend/PoliticalAI/Live/LiveEndpoints.cs`
- `Backend/PoliticalAI/Tests/AssistantTests.cs`
- `Backend/PoliticalAI/Tests/LiveMcpTests.cs`
- `Tools/Deployment/Supervisor/ServiceSupervisor.cs`
- `Tools/Deployment/Tests/Program.cs`

New files:

- `Backend/PoliticalAI/Commander/AdvisorContext.cs`
- `Tools/Verification/AdvisorPhase4SmokeProbe.cs`
- `Tools/Verification/Run-AdvisorPhase4.ps1`
- `Tools/Verification/Run-Phase4Campaign.ps1`
- `Tools/Verification/Compare-Phase4Advisor.py`
- `Tools/Deployment/Assemble-Phase4.py`
- `Tools/Deployment/Verify-Phase4.ps1`
- `Tools/Deployment/Test-Phase4Startup.ps1`
- `PHASE4_AI_ADVISOR_VERIFICATION.md`

Responsibilities: three Unity runtime advisor partials handle UI/advice transport; backend Commander/AdvisorContext handles scoped evidence and short synthesis; AssistantViews handles current allowed phases; tests/editor scripts verify behavior; LiveEndpoints/Supervisor change only deployment compatibility. No networked gameplay fields were added.

## Manual two-PC checklist and remaining limits

1. Use the new Host folder on PC1 and new Client folder on PC2; leave old packages untouched. Start local services via the existing launcher and join the same room with distinct Turkish display names.
2. In city preparation open the existing Assistant panel with Tab. Ask “Bu şehirde neye odaklanmalıyım?” on each PC separately. Check the actual visible city demographics, local Overall ownership, short Turkish response and optional Evidence citations.
3. Before the first scored speech confirm absence of Overall/history is stated. After a successful simultaneous turn ask “Son değerlendirmemden ne öğrenebilirim?”; compare with **your** actual stage/counter result. Invalid/empty turns must not provide a fabricated final assessment.
4. Ready while a question is in progress; verify normal progression and stale-advice removal. Repeat Ask rapidly; cancel, disconnect and start a new session; no prior answer should survive.
5. In another city repeat the strategy question; verify current city and updated Overall, including decimal values. Check no opponent finances/purchases/hidden support appears.
6. Check actual readable panel layout, scrolling, Ask/Cancel/Evidence and Tab/FPS controls at 1920×1080 and 1366×768. Hidden batchmode screenshot files are black in this environment and **are not visual acceptance evidence**; automated HUD bounds passed.
7. Speak simultaneously on two physical microphones: stage PA, near/far counter voice, local STT and scoring must remain as Phase 3. This phase did not perform physical two-PC voice or microphone acceptance.

Advice is optional during allowed non-active phases and cannot hold a Ready gate. A busy/error/cancelled request gives a clear failure, never a fake score or fallback strategy. Only the current completed turn's own feedback is included; earlier retired-city history is still available in the normal notebook but not newly exported to the advisor. Small real-API samples do not establish all possible prompt semantics, provider latency guarantees or rate-limit behavior. Internet/billing/rate-limit availability remains external. Existing audio-license provenance limitations remain unchanged for private local testing.

## Reproduction

- Backend: `dotnet test Backend/PoliticalAI/Tests/PoliticalAI.Tests.csproj`.
- Unity deterministic checks: batchmode `-executeMethod Phase2ReadyChecks.Verify`.
- Full controlled campaign: copy `Tools/Verification/RevisionCampaignSmokeProbe.cs` into isolated test Assets, build a NEW Development probe using `Phase2ReadyChecks.Probe -revisionOutput <new path>`, run the Phase4 campaign script with its probe path adjusted. Never ship this driver.
- Advisor: similarly add `Tools/Verification/AdvisorPhase4SmokeProbe.cs` only in an isolated probe; `Run-AdvisorPhase4.ps1 -Build <probe folder>` exercises all four bounded API questions. `-ResumeRemaining` skips the already-recorded first three questions. These explicit tests spend API credits; they do not run automatically.
- Build clean packages only after removing probe Assets: `Phase2ReadyChecks.Deliverables -revisionOutput <new folder>`. Existing build guards refuse overwriting verified outputs.
- `Tools/Deployment/Verify-Phase4.ps1`, `Test-Phase4Startup.ps1` and manifests document the final artifact checks. Assembly verifier normalizes compiler-generated names, not gameplay instructions.

Phase 4 verified and stopped. No later phases, rebalance, scoring changes, audio redesign, commits or pushes.
