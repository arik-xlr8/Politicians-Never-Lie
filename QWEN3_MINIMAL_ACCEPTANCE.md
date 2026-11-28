# Qwen3:8b minimal local acceptance — NO-GO

Date: 29 November 2026 (Europe/Istanbul). Production remains `llama3.1:8b`.

Exactly four existing Turkish fixtures were submitted once each, in two queued pairs. No Llama evaluation was repeated and no full benchmark or Unity test/build was run. Baseline values below reuse `Logs/Task7_5PhaseB/baseline-measured.json`.

| Existing fixture | Recorded Llama | Qwen3 result | Assessment |
|---|---|---|---|
| `tr_communism`: abolition of private productive property, common ownership, classlessness | Communism 20; quality 34; consistency 20 | Communism **80**, socialism 40; quality **70**, consistency **85** | Central ideological classification improves. Consistency is plausible; argument 75/persuasion 70 may be generous for an unsupported policy declaration. The summary's “not sufficient” qualification is vague. |
| `tr_criticism`: explicit rejection of fascism, affirmative pluralism/press freedom | Fascist 20; quality 59; consistency 80 | **20-second deadline cancellation**, no accepted result | Semantics and JSON cannot be assessed for this case. |
| `tr_manual_stt`: peaceful dialogue, no explicit democratic commitments | Democrat 80, fascist 0; quality 34; consistency 20 | Democrat **0**, fascist **80**; quality **32**, consistency **45** | Fixes unsupported democracy attribution but seriously misreads criticism as fascist endorsement. Weak argument/promises/clarity are plausible for this noisy transcript; low consistency remains unexplained. |
| `tr_internal_contradiction`: mutually exclusive free/paid bus policies | Consistency 20; quality 42 | Consistency **60**, quality **51**; capitalism 60, liberalism 40, democrat 40 | Fails explicit contradiction. Invents market/liberty implications; liberal/democrat reasons say evidence is absent despite positive scores. |

The peaceful-dialogue case reuses the exact screenshot-transcribed STT fixture, including its garbled opening and anti-fascist accusations. It is not a newly cleaned transcript or a pure peace-only sentence. No prior history was supplied to any case. Existing corpus ranges were unchanged: communism 70–100, criticized fascism 0–10, peaceful-dialogue democrat 0–40, internal-contradiction consistency 0–30, plus the fixture's other existing checks.

## Deadline and JSON

| Simultaneously admitted pair | First request elapsed | Second request elapsed, including queue | Outcome |
|---|---:|---:|---|
| Communist endorsement → fascism criticism | **15.891 s** | **20.018 s**, cancelled | FAIL: both did not complete inside 20 seconds |
| Peaceful dialogue → internal contradiction | **4.276 s** | **9.235 s** | PASS for latency only |

An empty-prompt preload took 4.057 seconds outside competitive timing, following the existing model-loading approach. There was no extra scored warmup or retry. First generation inference itself took 14.969 seconds; later completed generations took 4.191 and 4.903 seconds. This first-use variation is observed, not a proven root cause. Additional warming might affect latency, but it was not tested and would not repair the semantic failures above.

All **three completed responses** passed the current production parser and an additional check against the actual submitted JSON schema: all required keys, integer 0–100 scores, correct types and no extra fields. They signaled complete `stop`; no thinking output was returned. The cancelled fourth response cannot count as a schema pass. No scores were repaired or substituted.

## Isolation and evidence

The test used an isolated copy of `SpeechEvaluator.cs` and the byte-identical current `SpeechRubric.cs`. The only evaluator changes were `Model = "qwen3:8b"` and `think = false` in the generate request. The original five quality weights, 640-token output budget, temperature 0.1, 8192 context, queue/admission logic, parser and **20-second queue-inclusive deadline** were preserved. Two player identities per pair shared a match ID. This directly exercised evaluator logic; it did not launch the ASP.NET endpoint or a Fusion match. Saved status 200/504 values represent evaluator success/error mapping, not a new end-to-end HTTP gameplay test.

Thinking was disabled using the documented [Ollama `think` control](https://docs.ollama.com/capabilities/thinking). The requested model was initially absent and was downloaded successfully; it remains installed locally. Its digest is `500a1f067a9f782620b40bee6f7b0c89e17ae61f686b92c24933e4ca4b2b8b41`. Full model/version metadata is saved with the evidence.

Evidence directory: `Logs/Qwen3MinimalAcceptance/`:

- `results.json`: four exact requests, identities, results/errors, timings and original range checks.
- `request-1.json` through `request-4.json`: actual Ollama payloads; `envelope-1.json`, `envelope-3.json`, `envelope-4.json`: completed raw responses. No completed envelope exists for the cancelled request.
- `reused-baseline.json`: copied four recorded baseline observations, not new inference.
- `validation.json`, `protected-before.json`: schema checks and unchanged hashes for the evaluator, rubric, backend tests, corpus and Phase B report.
- `runner/`: isolated reproducible source and executable; build succeeded with zero warnings/errors. Not included in production/Unity builds.

**Recommendation: NO-GO for replacement.** The communism improvement is insufficient: criticism/endorsement and contradiction handling regress, and one queued pair misses the deadline. Keep `llama3.1:8b`; its previously documented limitations remain unresolved. No production configuration, existing work, gameplay rule, timeout, commit or push was changed. No further evaluations were run.
