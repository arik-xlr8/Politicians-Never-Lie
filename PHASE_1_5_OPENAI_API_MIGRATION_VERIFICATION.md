# Phase 1.5 — OpenAI API migration verification

Date: 4 December 2026 (Europe/Istanbul; raw logs use UTC). Result: **IMPLEMENTED AND AUTOMATICALLY VERIFIED**. Physical two-PC microphone acceptance remains manual.

## Protected source baseline

- Isolated branch: `revision/phase1-5-openai`.
- Source: `D:\PNL_Distribution\Phase1_5_OpenAI_v1\Source`.
- Parent commit: `32f670678e2cc277e714c5ce43338410faf38396`, **plus the complete verified, uncommitted Revision Phase 1 overlay**, copied from `D:/PNL_Distribution/RevisionPhase1_3Cities30s_v1/Source`. This is not a checkout of bare M6 or Classic60.
- `evidence/phase1-baseline-overlay.json` records 56 copied changed/new baseline files and their hashes. The inherited Phase 1 report is retained.
- Confirmed compiled rules: three cities (İzmir 150,000; Konya 120,000; Erzincan 75,000), randomized order, two 30-second slots per city, six total stage speeches, two 15-second segments per role, six evaluation records per slot, FPS cap60, critical deadline120, review30, count30, phone15 and winner at least 2/3 cities.
- No commits, pushes, merges or destructive resets. Previous M6, Classic60, Revision Phase 1 and academic outputs were not overwritten. Prior Phase 1 package manifests were rehashed and unchanged.

## Runtime migration inventory

| Former dependency | Current path |
|---|---|
| Speech `/api/generate` | `Speech/SpeechEvaluator.cs` → `OpenAI/OpenAiResponses.cs` → official HTTPS Responses API; original strict schema and weights |
| Stage, counterpropaganda, interim/final and runoff | Same existing Unity Host endpoint, identities, queue bounds, exact deadline and atomic-turn validation; all inference uses the new provider |
| Commander `/api/chat` planning/synthesis | Existing dynamic MCP discovery, allowlist, authorized evidence and RAG; `ResponseMessages.cs` converts call IDs/results to Responses items |
| Phone proposal inference | `Commander/PhonePlans.cs`: strict Responses schema plus existing typed ActionPlan validator; no new actions or execution path |
| Local-model warmup | Explicit small API-access probes for both configured models, cached once per backend process; no paid per-frame/background polling |
| Backend model-pinned health | Authenticated `openai` provider and `OpenAIPhase1.5.1` compatibility contract; model IDs configurable centrally |
| Supervisor Ollama process/model checks | Removed. Host owns only STT + PoliticalAI; Client owns only STT. No 11434 calls or local-model launch |
| Portable model/runtime payload | New packager copies local Whisper and .NET services only; no Ollama directory, Llama blobs, GGUF or CUDA inference runtime |

Defaults are exactly `OPENAI_SPEECH_MODEL=gpt-6.1-terra` and `OPENAI_ADVISOR_MODEL=gpt-6-luna`, with reasoning `none` and `store=false`. The REST implementation uses existing .NET HTTP infrastructure; no new package dependency or alternate-provider fallback was introduced.

The production inference source scan found no Ollama/API-generate/API-chat/11434 calls. Historical tests, reports and old deployment recipes remain as evidence; the active new packaging entry point is `Tools/Deployment/Assemble-OpenAIPhase1_5.py`. One obsolete GPU-contention comment remains in `FusionLauncher.cs`; it executes nothing. The existing system Ollama process (PID 20144 observed during testing) was deliberately left alone. The new owned-process logs contain only STT and PoliticalAI; absence of a system-wide Ollama process was **not** claimed.

## Secrets, authorization, failure behavior

- Only `OpenAiCredentials` in the trusted backend reads `OPENAI_API_KEY`, preferring the Windows User value so an already-running launcher does not need a refreshed environment. Process environment is a backend-only fallback.
- No key in Unity, Client binaries, RPCs, source/config, evidence or packages. Supervisor strips the variable from child environment blocks; backend retrieves the Windows User setting directly. The scan examined 6,158 delivered files without reading the actual key and found zero credential-pattern hits.
- The fixed destination is `https://api.openai.com/v1/responses`; redirects are disabled. No model-controlled URL or key parameter.
- All `/api/speech/*` paid routes now require the existing opaque Host gateway credential, loopback address/Host and no browser Origin/forwarded headers. Commander/MCP retain authenticated caller capabilities and live visibility filtering. Client requests still travel through the existing Fusion Host gateway.
- The original rubric file is byte-identical: SHA256 `e4d2ed244e29e1c946d1394700b9765e63c5cb8f7831477bb7894d0cf9e79a80`. Six scores/reasons, five quality criteria, quality weights, 80/20 Overall, donations and NPC/election formulas are unchanged.
- Strict output schema plus independent typed/range/duplicate/unknown-field checks. Missing, incomplete, refused or malformed model output cannot become successful scores. Empty text is rejected before inference; Unity's existing unscored-silence behavior remains.
- Two cloud speech evaluations can run concurrently within the original two-request admission bound. Critical scoring cancels optional assistant inference as before.
- Only explicitly rejected `rate_limit_exceeded` calls retry, at most twice, honoring Retry-After/reset headers when the delay is no more than 60 seconds. The **original** cancellation/deadline remains active during waits and retries. No automatic replay after transport ambiguity or a successful response; no retries for missing key, quota/auth failures or malformed/refused output.
- No fabricated fallback scores; existing Host turn invalidation, stale/late-result rejection, rollback and disconnect cancellation remain. No match-start bypass when readiness fails.

## Real API evidence and bounded spending

Initial two tiny access requests returned HTTP429 before credit was added. After the user's credit update, both requested models succeeded. A burst later produced three explicit `rate_limit_exceeded` rejections. Only those failed semantic cases were rerun after recovery; successful cases were not benchmarked repeatedly. One initial phone-plan fixture used the wrong phase and correctly got `assistant_phase_busy`; rerunning in the existing `ElectionCounting` proposal phase passed. No phase rule was changed.

| Scoring fixture | Quality | Consistency | Communism/Capitalism/Liberalism/Socialism/Democrat/Fascist |
|---|---:|---:|---|
| simultaneous-short-stage | 72 | 90 | 0/0/60/0/80/0 |
| simultaneous-counter | 61 | 85 | 0/0/0/0/30/0 |
| full-30-second-text | 82 | 93 | 0/0/60/0/70/0 |
| explicit-communist-endorsement | 57 | 95 | 100/0/0/85/0/0 |
| fascism-criticism-not-endorsement | 59 | 96 | 0/0/80/0/90/0 |
| internal-contradiction | 19 | 0 | 0/0/20/0/20/0 |
| corrupted-stt | 4 | 20 | 0/0/0/0/0/0 |
| communism-criticism-paired-with-endorsement | 48 | 95 | 0/100/0/0/0/0 |

The full-30-second **text** fixture is an approximately 30-second Turkish speech, not a microphone recording. Separately, the Unity test used an actual authoritative 30-second window and synthetic transcript delivery at 15/30 seconds.

- All eight successful corpus evaluations satisfied the strict score contract and 0–100 integer bounds. Each retained six non-empty ideological explanations and the backend-computed weighted quality.
- Explicit communist endorsement scored communism100; explicit criticism of the same policy scored communism0/capitalism100. Fascism criticism scored fascism0. These are evidence from a small corpus, not proof of universal political fairness.
- Contradictory claims scored consistency0. Corrupted STT remained low-quality (4) without invented content. Its consistency20 is a model judgment under the unchanged rubric, not an application repair.
- Real Commander answer selected `get_current_city_public`, `get_public_overall_profiles`, `search_game_knowledge` dynamically, grounded advice in the authorized İzmir demographics/Overall and emitted source/chunk citations. End-to-end time: 11.317 seconds.
- Real phone ActionPlan: one `phone_purchase`, option0, approved phone-rule source, typed validation passed; 3.883 seconds. No purchase was executed by this API fixture.

| Measurement | Samples | Mean s | Median s | p95 s | Range s |
|---|---:|---:|---:|---:|---|
| All successful Responses (incl. startup/planning) | 28 | 3.329 | 3.829 | 5.815 | 0.452–6.481 |
| Turkish scoring corpus | 8 | 4.598 | 4.601 | 5.526 | 3.381–5.526 |
| Actual Unity slot: 4 segments + 2 finals | 6 | 5.170 | 4.945 | 6.481 | 4.391–6.481 |

`inferenceSeconds` retains its API field name and now measures provider HTTP round-trip, not separately measured server computation. p95 uses nearest rank; tiny samples are descriptive, not a performance SLA. Provider-call timings exclude host gameplay wait; the Unity logs also retain queue age. The actual Unity slot's final transition occurred about 11.4 seconds after speech end, with both peers marking exactly the same slot Valid. No provider timeout occurred in successful live verification. Known rejected HTTP429 calls: 5 total (2 before credit + 3 later rate-limited); they were not presented as scored success.

Successful Responses: **28**. Actual returned token usage: **24,384 input**, **2,141 cached input**, **3,925 output**. Usage-priced total: **US$0.03281921**. Conservative per-run request/token reservations were enforced for the corpus; the overall verification budget was US$1. Actual usage and planned remaining call bounds stayed below it.

Cost is calculated from returned usage at the published standard tariffs (Terra input/output $1/$5 per million; cached $0.05; Luna $0.10/$0.50, cached $0.01). It is **not an independently retrieved billing invoice**: no billing-admin credential was requested. Failed responses returned no usage; no token or invoiced amount is invented for those failures. See [Terra pricing](https://developers.openai.com/api/docs/models/gpt-6.1-terra) and [Luna pricing](https://developers.openai.com/api/docs/models/gpt-6-luna).

Raw sanitized evidence: `openai-access-before-credit.json`, `openai-access-after-credit.json`, `openai-real-corpus.json`, `openai-real-remaining.json`, `openai-paired-criticism.json`, `startup-api-usage.jsonl`, `packaging/real-fusion-52d0cd8f50a948ec9bb07ecca6dc409d/openai-usage.jsonl`, and `api-metrics-summary.json`, all under `D:\PNL_Distribution\Phase1_5_OpenAI_v1\evidence`. No credentials are included.

## Automated results

| Check | Actual result/evidence |
|---|---|
| Backend build + regression | 162/162 passed; `backend-final-with-rate-retry.trx`. Existing RAG, MCP authorization/canary filtering, typed plans, approval boundaries, cancellation, deadline tests plus provider failure/secret/schema/cache/retry tests |
| Unity compile + inherited regression chain | Passed; `unity-clean-builds.log`. Task1–9B, VoiceFix, M1–M5, atomic invalidation, Ready, economy/privacy and three-city constraints |
| Three-city actual Fusion campaign | `campaign-campaign-4703ebeb4bee422e9c7229e4c4ec9419`: six slots, two Ready gates, three frozen/election results, purchases, majority, balcony, warehouse and MatchComplete on both peers; controlled scores and accelerated clocks |
| Controlled complete 30s queue | `queue-6de89798cd1a40ee8b706c8e4ac44a9b`: four distinct segment requests + two finals; both peers Valid. The first fixture run retained the obsolete provider marker; it was corrected and rerun |
| Actual packaged backend + real API + Fusion | `packaging/real-fusion-52d0cd8f50a948ec9bb07ecca6dc409d`: six real successful speech evaluations, matching both-peer slot outcome, authenticated health, unchanged duplicate-package lease, supervisor stopped cleanly |
| Voice/STT regression | `multiplayer-77967d58872e4929907ad61360a5e64d`: Host↔Client, stage/counter role swap, shared synthetic microphone/STT, near/far attenuation, no self/duplicate/stale playback, cancellation/new lobby. Counter gain ~1 near/~0.457 far; stage gain1 |
| Local Whisper unit suite | 11/11, including generated-silence real Small CPU INT8, malformed WAV, cleanup and error recovery. No physical microphone |
| Portable services | `service-tests.txt`: real STT + OpenAI readiness, compatible reuse, foreign key/port conflicts, missing runtimes, retry, child/grandchild cleanup; no owned local LLM |
| Untouched clean Release startup | `packaging/clean-startup`: Host and Client under restricted PATH, no inherited gateway key, Turkish Client path, local STT health, parent-exit cleanup |
| Clean delivery/probe isolation | Zero temporary drivers in Development/Release; 1,334 production methods identical to probe, only generated script registry differs. 239 test-only methods confined to probe |
| Preservation | `source-preservation.json`: only five Unity runtime integration/status files differ from verified Phase1; all other runtime sources, STT and approved RAG knowledge byte-identical. Critical voice/player/audience/phone/warehouse compiled IL unchanged |
| Packaging privacy | `package-safety.json`: no key patterns, source/PDB/temp drivers/local LLM payload. Old package hashes unchanged; STT byte-identical; `post-test-integrity.json` confirms all new package files unchanged after runtime tests |

## Deliverables and startup

| Output | Path |
|---|---|
| One-Click Host | `D:\PNL_Distribution\Phase1_5_OpenAI_v1/Host/PoliticiansNeverLie.exe` |
| One-Click Client | `D:\PNL_Distribution\Phase1_5_OpenAI_v1/Client/PoliticiansNeverLie.exe` |
| Clean Development | `D:\PNL_Distribution\Phase1_5_OpenAI_v1/Development/PoliticiansNeverLie.exe` |
| Clean Release | `D:\PNL_Distribution\Phase1_5_OpenAI_v1/Release/PoliticiansNeverLie.exe` |

Host package: 1,147,216,453 bytes (~1.07 GiB). Client: 1,039,213,807 bytes (~0.97 GiB). Release/Host/Client game DLL SHA256: `d2262fb6801d315f371bd0d7d74a05823fe5c65a7c6235d65989b01c31793a9d`.

Copy the **whole** Host folder to the Host PC and the whole Client folder to the other Windows PC; do not combine versions. The Host's configured Windows User key is already usable. Launch the EXE, choose Host/Create Room; on the other PC choose Client/Join Room with the same room name. Both run local STT automatically. Client requires no key, Ollama, .NET/Python installation or Unity Hub. Internet is required for Photon and the Host API. Do not forward/open ports 8765 or 5166 publicly. Ordinary package startup uses relative runtime paths.

For a new Host, set `OPENAI_API_KEY` in Windows User environment settings without storing it in files; Retry after setup. Check billing/model access/rate limits if readiness fails. New per-user configuration is read directly by backend; nothing is embedded in these packages. Standalone Development/Release folders contain the game only and require services; the Host/Client directories are the portable one-click deliverables.

## Remaining limitations and manual acceptance

1. Physical two-PC microphone/speaker acceptance was not performed. On both PCs verify stage voice, near/far counter voice, simultaneous local STT, exact transcript history, early End Speech and role swap.
2. Test one complete physical three-city match: two Ready gates; scores/Overall/donations; election counts/phone privacy; winner, balcony, fallen body, WIN, return menu and fresh session. The full automated campaign used controlled scores; real cloud integration was verified in one complete 30-second slot, not a paid full campaign.
3. Internet availability, billing and account/model rate limits remain external dependencies. Bursts did produce 429s. Bounded retry does not guarantee success under persistent throttling; the unchanged 120-second invalid-turn rule is the safety boundary.
4. Small corpus only: model scores/reasons can vary or remain debatable. No rubric calibration, political favoritism adjustment or missing-word invention was introduced.
5. `worstPairSeconds` and an old hidden diagnostic phrase retain their legacy name for compatibility; the readiness value now measures tiny API-access probes, **not** a two-player scoring benchmark. The table above reports actual scoring latency.
6. Source contains historical Ollama fixtures/recipes for previous versions; none ships as an active service or fallback in these packages. Existing system Ollama installation/process was preserved.
7. Windows supervisor's existing platform-analysis/primary-constructor warnings remain; no new backend compilation warnings. Existing local-test audio provenance limitations remain unchanged; this is not a public-release license clearance.
8. Invoice-level billing was not fetched. Only returned token usage and transparent published-price calculation are reported. Capped FPS is not a headroom/temperature/power measurement.

No Phase2/3/4 redesign, gameplay changes, academic rebuild, commits or pushes. Phase1.5 work stops after this verification.
