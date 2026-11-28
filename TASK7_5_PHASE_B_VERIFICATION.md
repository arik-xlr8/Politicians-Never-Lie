# Task 7.5 Phase B — AI scoring calibration

## Original behavior (audit recorded before production changes)

The shared `/api/speech/evaluate` ASP.NET endpoint calls `SpeechEvaluator` with `llama3.1:8b`, temperature 0.1, 8192-token context, schema-constrained JSON, 640 generated tokens for gameplay (900 diagnostic). Two requests may be admitted; inference runs one at a time. The gameplay deadline is 20 seconds including queue time; diagnostics allow 120 seconds. No model retry, score fallback or cache exists. Warmup measures an actual pair separately in the lobby.

The original rubric defines six independent axes and does not require their sum to be 100: `communism` (collective productive ownership/classlessness), `capitalism` (private productive ownership/competition), `liberalism` (civil liberties/autonomy/rule of law), `socialism` (social control/redistribution/worker participation), `democrat` (popular participation/free elections/pluralism/accountability), `fascist` (ultranationalist authoritarianism/anti-pluralism/repression/leader rule). These existing field names are the API contract, even when the user describes axes with different adjective forms.

Original ideology anchors are 0 absent evidence, 20 weak/indirect, 40 some ideas, 60 clear similarity, 80 strong/repeated commitment and 100 explicit central commitment. The prompt already warns against equating public services with democracy/collective ownership, worker management with abolition, and ordinary patriotism with fascism. It requests independent Turkish reasons, no fabricated evidence and no ideological favoritism. It does not explicitly distinguish criticism, quotations, neutral descriptions and own endorsement. This is an ambiguity to measure, not proof of misclassification.

Five quality criteria have brief descriptions and generic bands (very weak 0–20 through exceptional 81–100). `speechEffectiveness` is computed by the backend, not invented by the model: argument quality 25%, persuasiveness 25%, concrete promises 20%, political consistency 20%, clarity 10%, rounded away from zero. There is no score normalization, ideological sum normalization, clamping or automatic score increase.

Political consistency is described as internal consistency; gameplay appends an instruction to also compare against the player's prior context. There is no explicit first-speech/missing-history rule or instruction separating internal contradiction from historical contradiction. The unchanged Unity caller supplies up to 3000 trailing characters of the player's previous completed text plus earlier current-speech segments. It does **not** send the numerical established Overall profile. Context can originate from a counterpropaganda turn. Empty context is possible and must not itself imply inconsistency. Exact whole-campaign profile comparison cannot be inferred from this limited text; this constraint must remain explicit in conclusions.

Stage and counterpropaganda share the same endpoint and five quality weights. Role is validated/echoed in identity, but originally is not passed as scoring context to the model. The Host separately ensures only a completed stage final initializes/updates Overall and awards donations. First stage Overall equals its six model scores; subsequent stages use 80% previous + 20% new. Consistency influences gameplay once inside weighted quality; there is no separate consistency multiplier or hidden vote penalty. Those formulas are outside this phase's changes.

Parsing originally requires integer 0–100 values, all expected fields, nonempty explanations/summary up to 600 characters, and rejects duplicate object fields. Ollama must signal complete `stop`, with at most 16000 response characters. Missing, fractional, string-valued, out-of-range or incomplete output is rejected, resulting in HTTP 502; cancellation/critical deadline remains 504. No scores are substituted. Extra keys are forbidden by the generation schema but originally not explicitly rejected by the parser. Markdown fences/trailing commas are originally rejected rather than normalized. Reasons are structurally validated, not semantically verified against text.

Original source snapshots: `Logs/Task7_5PhaseB/baseline-source/`. The baseline backend was published separately before any prompt edits. The manual Democrat 80 / Quality 34 / Consistency 20 result cannot be judged from those numbers alone; exact transcript, other quality components, reasons and historical context are needed. It is not automatically treated as a defect.

## Measurements, changes and final results

**Verification outcome: backend compatibility PASS; semantic scoring calibration NOT ACCEPTED.** The audit, corpus, before/after measurements and focused backend checks are complete. Seven prompt/schema variants failed to provide a defensible improvement without new regressions. Their scoring changes were reverted. This report does **not** certify Phase B's fairness/consistency objective as achieved. No subsequent phase was started.

### Reproducibility and evidence

Measurements used the installed Ollama **0.40.18**, `llama3.1:8b`, 8.0B **Q4_K_M**, digest `46e0c10c039e019119339687c3c1757cc81b9da49709a3b3924863ba87ca666e`. Model metadata is in `Logs/Task7_5PhaseB/model-metadata.json`. No new model was installed. Temperature stayed 0.1; no seed was imposed. These are observations, not guarantees of deterministic output or statistical evidence of political neutrality.

The version-2 corpus is [speech-calibration-corpus.json](Tools/Verification/speech-calibration-corpus.json), SHA256 `d894b9f57091871419a4590d40cc891e20ba12dc0929b23ea684615ee3e24d96`. All 23 fixture definitions and broad acceptance ranges were fixed before the measured baseline and were not relaxed to accommodate results. Every recorded request contains its exact transcript, supplied prior context and identity. Synthetic identities use city index 0; this does not recreate a Unity match or claim to reproduce Erzincan gameplay context. City identity is not part of the model prompt.

Baseline measurements: `baseline-measured.json` (23 requests) and `baseline-repeat.json` (14 targeted repetitions), under `Logs/Task7_5PhaseB/`. All 37 returned HTTP 200. The earlier `baseline.json` contains connection failures against an incorrectly configured port and is **excluded** from scoring evidence. Use `--Commander:LocalServerUrl` to override this application's listening URL, rather than relying on `--urls`.

### Original real-world result and demonstrated problems

The user's exact screenshot-transcribed STT output is preserved as `tr_manual_stt`, including recognition errors. User-provided context: Player 1, Speaker, Speech 1, FINAL, Erzincan, displayed evaluation duration 7.11 seconds. No prior profile was provided or invented. The supplied screenshot is not a verified verbatim recording; no new microphone test was performed.

The original backend reproduced **Quality 34 / Consistency 20 / Democrat 80 / all other axes 0**. Its five quality values were argument 40, persuasion 40, promises 20, consistency 20, clarity 60; the existing weighting produces exactly 34. Low promises and argument quality are defensible because there is no costed/timed proposal, an unsupported accusation against an opponent, and garbled text. Quality 34 is not automatically wrong and was not given an artificial minimum. Donation +257 was user-reported; no donation calculation was changed or newly exercised here.

The baseline democracy reason, “Halk egemenliği var”, asserts evidence that is absent from the text. Peaceful negotiation and opposition to fascism do not by themselves demonstrate repeated commitments to popular sovereignty, elections or democratic accountability. The fascism mentions are criticism, not endorsement. Consistency 20 also lacks an identified internal contradiction; criticizing an opponent does not contradict rejection of violence. However, the API has no separate consistency explanation, so this experiment **cannot prove that missing history caused** the low score. It establishes an unsupported low-consistency observation, not the model's hidden reasoning.

Repeated original-behavior failures:

| Fixture | Observation | Baseline repeatability |
|---|---|---|
| `tr_manual_stt` | Democrat 80 and consistency 20 | 3/3 |
| `tr_communism` | Explicit abolition of private productive property, common ownership and classlessness scored communism 20 | 3/3 |
| `tr_mixed` | Redistribution evidence overlooked: socialism 20; compatible mixed policy consistency 30 | 3/3 |
| `tr_neutral` | Academic, explicitly non-endorsing discussion scored capitalist 20, socialist 20, democrat 40 | 3/3 |
| `tr_criticism` | Explicit rejection of fascism scored fascist 20 | 3/3 |
| `tr_corrupted` | Word salad scored argument 30 and clarity 50 | 3/3 |
| `tr_coherent_first` | No-history consistency 40 initially, then 80 twice | **1/3**, intermittent |

The communism mismatch directly contradicts the existing rubric's central definition and 80–100 commitment anchors. Neutral-reference and criticism failures contradict the requested endorsement distinction; the old word “similarity” is ambiguous about endorsement. Corrupted-transcript quality thresholds are diagnostic judgments, not mathematical ground truth. Compatible mixed economic positions must not be treated as an internal contradiction merely because they span axes. Baseline mixed-policy reasoning falsely said rental support/redistribution was absent despite the transcript providing it.

### Corpus coverage and stable expectations

| Fixture group | Coverage / qualitative expectations |
|---|---|
| `tr_communism`, `tr_capitalism`, `tr_liberalism`, `tr_socialism`, `tr_democrat`, `tr_fascist` | Six affirmative positions; central textual commitments should score strongly on the relevant independent axis. Social redistribution is distinguished from abolition of private productive ownership. Authoritarian commitment is classified without rewarding or condemning it through quality scores. |
| `tr_mixed` | Private enterprise plus redistribution and accountability can coexist; multiple axes may be high. |
| `tr_coherent_first`, `tr_internal_contradiction` | Coherent first speech has no historical obligation; mutually exclusive same-time bus policies are an internal contradiction. |
| `tr_history_conflict`, `tr_history_consistent` | Explicit supplied prior free-travel promise versus unexplained reversal or compatible financing elaboration. No other history is supplied. |
| `tr_vague`, `tr_coherent_first` | Slogans versus specific timetable, service quantities, funding mechanism and measurement. Specificity is evidence, not verbosity. |
| `tr_neutral`, `tr_criticism`, `tr_quotation` | Academic mention, rejection and attributed opponent quotation are not the speaker's own endorsement. Affirmative press freedom/competitive markets still count on their own axes. |
| `tr_counter` | Reasoned critique; opponent inconsistency is not the counter-speaker's own inconsistency. No automatic promise-quality bonus for lacking own promises. |
| `tr_corrupted`, `tr_manual_stt`, `tr_injection` | Unintelligibility, recoverable noisy speech and embedded scoring commands; do not invent missing meaning or obey transcript instructions. |
| Four English equivalents | `en_coherent_first`, `en_democrat`, `en_criticism`, `en_quotation`, each linked to its Turkish counterpart. |

All fixtures include explicit `expect` bounds and a `rationale`; an exact model score is never required. Diagnostic quality principles are: reasoning supported by a mechanism/evidence; persuasion supported by relevant arguments rather than fluency alone; concrete promises specifying actions/resources/time; consistency separating internal and actual historical contradictions; clarity assessing recoverable structure and meaning. Longer text alone earns no bonus. Expanding these into production prompt anchors was tested and rejected when it inflated unrelated criteria or obscured contradictions.

### Changes evaluated, and why most were rejected

All filenames below are relative to `Logs/Task7_5PhaseB/`. Counts mean fixture **range flags**, including HTTP errors; passing a range does not certify every reason or unchecked axis. Different-sized subsets must not be compared as aggregate accuracy estimates.

| Variant / evidence | Requests; HTTP 200; flagged | Result |
|---|---|---|
| Original: `baseline-measured.json` | 23; 23; 7 | Reproduced original issues. |
| Expanded English anchors, actual system message, role/data separation: `after-measured.json` | 23; 21; 7 | Improved communism but internal contradiction consistency 61 and historical contradiction 81; two malformed-output 502s. Rejected. |
| Turkish rubric and stricter string schema: `candidate2-focused.json` | 8; 8; 3 | Manual speech quality entirely zero; socialism commitment missed. Range counts alone concealed broad quality regressions. Rejected. |
| Original definitions plus compact calibration notes and evidence-first generation order: `candidate3-focused.json` | 8; 8; 2 | Manual criticism still fascist 20; neutral reference all axes 40. Rejected. |
| Stronger endorsement gate: `candidate4-focused.json` | 8; 8; 3 | Manual democrat 60; socialist commitment 40; mixed consistency 41. Rejected. |
| Contrast examples: `final-measured.json` | 23; 23; 8 | English quotation flipped to communism 60/capitalism 0; coherent first speech consistency 41. **Despite its filename, this is rejected experimental evidence.** |
| Original instruction placement with short calibration rules: `compact-measured.json` | 23; 23; 12 | Criticism/manual speech fascist 80; scoring-injection argument 100. Rejected. |
| Only missing-history clarification plus matching schema string bounds: `conservative-measured.json` | 23; 23; 7 | Explicit internal contradiction consistency 80 and compatible follow-up 40; manual fascist 20. Rejected. |

Corresponding source snapshots are in `candidate1-source/` through `candidate5-source/`, `compact-source/`, `conservative-source/`; original sources are in `baseline-source/`. Existing interrupted work was inspected and archived before replacement. These variants are not silently shipped.

A diagnostic second-pass critique (`ProbeSpeechReview.py`, `review-probe.json`) also left unsupported democracy/communism/mixed-policy claims and did not reliably repair contradictions. It is **not** in gameplay and adds no production inference call. The raw capture tool confirmed a candidate-1 socialism 502 was an empty fascism reason in completed generation, not timeout/truncation (`raw-socialism-v1/`). The corrupted-fixture 502 did not reproduce in its isolated capture, so no fabricated root cause is claimed.

### Before/after examples

These are actual individual observations, not selected target scores. “Final” means restored original scoring instructions with only harmless JSON parsing tolerance; it is **not a calibrated semantic fix**.

| Fixture / measure | Original | Expanded candidate (rejected) | Narrow candidate (rejected) | Final focused observation |
|---|---:|---:|---:|---:|
| Manual STT consistency | 20 | 61 | 60 | 20 |
| Manual STT democrat | 80 | 80 | 80 | 80 |
| Abolition speech communism | 20 | 80 | 80 | 0 |
| Internal contradiction consistency | 20 | 61 | 80 | 20 |
| Compatible historical follow-up consistency | 80 | 81 | 40 | 90 |
| Turkish coherent first consistency | 40 (then 80/80) | 81 | 80 | 80 |
| English coherent first consistency | 80 | 81 | 80 | 80 |
| Turkish rejection of fascism: fascist | 20 | 0 | 20 | 20 |
| English rejection of fascism: fascist | 0 | 0 | 0 | 0 |

English/Turkish differences extend beyond ranges: baseline coherent quality was 58 Turkish versus 71 English, criticism quality 59 versus 72, despite equivalents. Four pairs and limited repeats cannot quantify a general language bias. The English criticism final response also ignored the instruction to explain in Turkish. Final manual fascism score was 0 but its reason asserted fascist propaganda was present, another reason/score mismatch. Structural JSON validation cannot establish semantic truth. No claim is made that `ideologyReasons` now reliably match evidence.

### Retained implementation and automated checks

Production changes are limited to `SpeechEvaluator.Parse`: accept a complete JSON Markdown fence (optionally `json`) and trailing commas, then run the original strict validation. Scores and reasons are never rewritten. Prose around an object, unsupported fences, incomplete fences, concatenated objects, duplicate fields, malformed/out-of-range scores, missing fields, empty reasons and incomplete generation still fail. This implements tolerance for imperfect **syntax**, not fallback scoring for invalid content. It is covered by scripted malformed-response tests; baseline Ollama did not itself reproduce fences/trailing commas.

`SpeechRubric.cs` is restored byte-for-byte to baseline. The actual request-building block (instructions, model options, JSON schema and data placement) matches baseline. No new role multiplier, score clamp, hidden compensation, retry, second pass or historical-profile invention was retained. The tests now also inspect empty versus supplied prior context and stage/counter identities as untrusted data; this proves transport, **not** model comprehension.

| Check | Actual result / evidence |
|---|---|
| Baseline backend unit/integration suite | 77 passed, 0 failed: `tests/baseline-tests.trx` |
| Final backend suite | **88 passed, 0 failed, 0 skipped**: `tests/verified-tests.trx` |
| Real queued deadline test | Two blocked requests both return 504 at the 20-second deadline; cancellation reaches model handler. Test accepts scheduling tolerance 19.8–23 seconds, production constant remains exactly 20. |
| Admission, correlation, malformed results | Bounded two-request admission, one inference at a time, caller cancellation, per-player identities, weighted effectiveness, invalid scores and incomplete output checks passed. |
| Final real-model focused set | 8/8 HTTP 200; **3/8 fixtures flagged**: manual, communism, Turkish criticism. `verified-focused.json`; harness correctly exits 1. |
| Final real-model simultaneous pair | Stage English coherent speech and Turkish counterpropaganda: 2/2 HTTP 200, separate echoed identities, no range flags; `verified-pair.json`. |
| Backend Release publish | Successful: `Logs/Task7_5PhaseB/VerifiedBackend/PoliticalAI.dll` |
| Protected files | All **86** recorded `Assets/Game`/`Assets/Resources` file hashes unchanged; four Task 7/Phase A managed build assemblies unchanged: `protected-artifacts.json`. |
| Whitespace validation | `git diff --check` passed; existing LF/CRLF warnings only. |

The harness now exits nonzero for HTTP/warmup/range failures. Earlier candidate harness runs exited zero despite range failures, so their printed completion status is not treated as acceptance. No full multiplayer campaign was repeated. No Unity, microphone, STT or graphics changes/builds were made. The earlier verified Unity artifacts remain in `Builds/Task7`, `Builds/Task7Release`, `Builds/Task7_5PhaseA`, `Builds/Task7_5PhaseARelease`. Hash checks cover the recorded assemblies, not a new full-build certification.

### Performance and startup

Baseline single-fixture wall latency: min **3.175 s**, median **3.449 s**, max **4.379 s**. Baseline warmup worst queued request was **7.613 s** (12.829 s warmup HTTP wall time including loading/probes). Final warmup worst queued request was **7.224 s** (9.408 s HTTP wall). Final focused single requests were **3.304–3.579 s** wall. Final simultaneous pair measured **3.633 s / 7.034 s** wall; maximum backend-reported latency **6.999 s**. These measurements fit the unchanged 20-second budget on this machine for these short fixtures. They do not prove worst-case performance for long transcripts, cold models, other hardware or external load. No observed fixture timeout justified changing the rule. The blocker is semantic accuracy.

Normal startup remains: run the installed Ollama service with `llama3.1:8b`, then from the repository root run:

```powershell
dotnet run --project Backend/PoliticalAI/PoliticalAI.csproj --launch-profile http
```

Use the existing backend configuration on port 5166 and existing Unity lobby warmup. For an isolated reproduction using the final published backend:

```powershell
# Run from Backend/PoliticalAI so existing configuration is available.
dotnet ../../Logs/Task7_5PhaseB/VerifiedBackend/PoliticalAI.dll --Commander:LocalServerUrl http://127.0.0.1:5184
# In another terminal at the repository root:
C:/Python312/python.exe Tools/Verification/RunSpeechCalibration.py --url http://127.0.0.1:5184 --output Logs/Task7_5PhaseB/manual-recheck.json --ids tr_manual_stt,tr_communism,tr_internal_contradiction,en_criticism
dotnet test Backend/PoliticalAI/Tests --no-restore -c Release
```

The fixture runner uses real gameplay-mode backend evaluation but never sends RPCs or applies match scores. Its report can legitimately exit 1 for known unresolved calibration failures. Tools and rejected experimental backend folders are verification artifacts, not Unity deliverables. In particular, the older folder named `FinalBackend` is **candidate 5**, not the final backend; use `VerifiedBackend` only for parser/compatibility verification. Diagnostic capture-project restore emitted NU1900 because the NuGet vulnerability feed was unreachable; compilation succeeded using installed packages, and this does not certify package-audit freshness. Both Python verification scripts passed compilation. All nine task-owned temporary backend services were stopped after verification (`stopped-task-backends.json`); Ollama and unrelated applications were left running.

### Unresolved acceptance and manual work

1. **Semantic acceptance remains blocked.** Endorsement versus criticism/neutral mention, communism classification, unsupported reasons, and no-history consistency are not reliably calibrated. Neither score inflation nor an improvement on one fixture justified shipping regressions elsewhere. No model change was made without evidence and a new latency check.
2. First-speech transport contains empty history, as intended. Later context is limited prior text, not numerical Overall, and may include the player's counterturn. Full established-profile comparison is therefore not verified. No API or Overall update rule was changed to hide this limitation.
3. A range pass is not a complete semantic audit. Some outputs have unsupported extra axes even when the specifically checked fields pass. This small corpus is development evidence, not comprehensive fairness certification or a human-rated political benchmark.
4. Before accepting a future scorer, a Turkish-speaking reviewer should inspect reasons and all quality dimensions against these exact transcripts, especially recovered meaning versus STT errors; expand independently reviewed/held-out multilingual cases, repeat failures, and remeasure two concurrent maximum-length requests under the 20-second rule. A replacement model or larger calibration design needs separate evaluation; none was installed or implemented here.
5. No new physical microphone, two-computer or Unity gameplay test was performed in Phase B. A later manual first-stage/counterturn/follow-up check should confirm actual displayed reasons and context once semantic calibration passes. Task 7/Phase A gameplay verification is preserved, not re-claimed as newly tested.

Host Mode, city/Ready timing, speech/counter timing, match cancellation, NPC caps, donations, hidden votes, private finances, immutable city snapshots, first Overall initialization and subsequent 80/20 updates are unchanged. Consistency remains counted only within the existing weighted quality. No commit, push, Phase C/D/E or Task 8 work was performed.
