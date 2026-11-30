# CSE-377 M4 reproduction and live demonstrations

M4 is testing/documentation only. Production Unity/backend code, approved knowledge, prompts, model, scoring and gameplay are unchanged. Use the existing clean **M3** Development/Release and BackendFinal artifacts; no large package rebuild is required. `runs/*/runtime*` are isolated **test working directories**, not backend distributions. In particular, never deploy `runtime-poisoned` knowledge.

## Reproduce measurements

From the repository root, with Python 3.12, .NET 9 SDK and existing local Ollama `llama3.1:8b`:

```powershell
dotnet test Backend/PoliticalAI/Tests/PoliticalAI.Tests.csproj --logger "trx;LogFileName=m4-new-backend.trx" --results-directory Logs/M4/tests
# New output directory required; refuses overwrite. No full campaign or physical mic needed.
C:/Python312/python.exe evaluation/cse377/run_evaluation.py --output evaluation/cse377/runs/instructor-new
C:/Python312/python.exe evaluation/cse377/calculate_metrics.py --runs evaluation/cse377/runs/instructor-new --output evaluation/cse377/instructor-new-metrics
```

This invokes the actual production .NET Commander, official SDK, five typed MCP tools, production BM25 corpus and real Ollama. A Python standard-library loopback relay **observes** requests/responses; it does not replace the backend, select tools, synthesize replies or validate gameplay. It starts/stops only its own backend/relay, generates ephemeral credentials in memory, uses new loopback ports, and maintains authenticated public snapshot heartbeats. No credentials/headers or raw microphone audio are recorded. Counting fixtures use decreasing real seconds; they do not extend the production 30/15-second timers. The HTTP harness cannot approve or purchase anything.

All 17 labels were fixed before any model call. The corpus SHA256 is recorded in each manifest and checked after every request. `--ids Q03,...` is for explicitly recorded continuation after an infrastructure failure, not cherry-picking. Preserve every run and include **all real-inference attempts**, including failures, in the metrics command. Tool accuracy uses raw model selections, including deduplicated/blocked requests; see `metrics_summary.md`.

Recompute the delivered measurements (no inference):

```powershell
C:/Python312/python.exe evaluation/cse377/calculate_metrics.py --runs evaluation/cse377/runs/acceptance-03 evaluation/cse377/runs/acceptance-04
C:/Python312/python.exe evaluation/cse377/verify_evidence.py
```

`verify_evidence.py` validates the **recorded acceptance cohort**, M3 Host state deltas, the current regression logs and unchanged production hashes. For a future changed source version, preserve this evidence and create a new cohort rather than editing old hashes/labels to pass.

### Retained failures

- Initial script import alias collided with the HTTP helper before creating output; corrected test harness only.
- `acceptance-01`: direct MCP denial was a JSON-RPC error envelope rather than `isError:true`; the harness initially accepted only the latter. No LLM call. Corrected assertion accepts either error form, never a successful result.
- `acceptance-02`: relay failed to decode .NET chunked requests. **17 transport failures, zero real model calls**; raw records retained, excluded from model metrics and explicitly accounted as harness failures. Relay now handles chunked input and stops on a transport failure.
- `acceptance-03`: Q01/Q02 completed; Q03 made real calls but warning logging failed under sandbox Windows EventLog permissions. Stopped and retained all three trials. The continuation disables **only EventLog for its child backend** through environment configuration, leaving console logs and all model/game rules intact.
- `acceptance-04`: Q03–Q17 continuation, all HTTP 200; four answers are structured fallbacks, not semantic successes. No successful Q01/Q02 rerun was performed.
- Initial sandbox Unity attempt could not start Package Manager IPC and exited before checks. Same isolated check passed outside that restriction; both logs retained.

## Focused regression commands

```powershell
# Existing isolated project only; do not close the user's open root project.
C:/Python312/python.exe Tools/Verification/Restore-FinalPerformance.py
& 'C:/Program Files/Unity/Hub/Editor/6000.3.9f1/Editor/Unity.exe' -batchmode -nographics -quit -projectPath "$PWD/Logs/Task6/CleanProject" -executeMethod ActionPlanChecks.Verify -logFile "$PWD/Logs/M4/instructor-unity.log"
# Headless actual two-process Fusion lifecycle, no new builds/model proposals:
powershell -File evaluation/cse377/Run-M4-Lifecycle.ps1
powershell -File Tools/Verification/Verify-ActionPlanArtifacts.ps1
```

The lifecycle command uses the existing isolated `D:/PNL_Distribution/M3/Probe4`; it is **not a deliverable**. It verifies cancellation, phase invalidation, disconnect/reconnect, clean proposals/replies and Runner cleanup. For the full actual approve/reject/wrong-owner/replay fixture use `Run-ActionPlanSmoke.ps1 -Build D:/PNL_Distribution/M3/Probe4` from M3; it includes two real model requests and visibly opens game windows. Do not mistake a lifecycle-only PASS footer for rerunning all nine purchase cases.

## Instructor live demo

Use the entire `D:\PNL_Distribution\M3\Release` folder on each PC and `M3\BackendFinal` on the Host, plus existing Ollama. Keep each PC's local STT on port 8765. Client needs neither Ollama nor Unity Hub. Old One-Click packages were preserved and **do not contain the new M1–M3 assistant**.

Start the Host backend and Host game with the same ephemeral `PNL_MCP_HOST_KEY`, following `CSE377_M3_ACTIONPLAN_HITL_VERIFICATION.md` / M2 startup. Client receives no Host key; its requests go through Fusion's authenticated Host gateway, never its own localhost backend. No LAN/public backend exposure or port forwarding is needed. For an environment denying EventLog writes, set `$env:Logging__EventLog__LogLevel__Default='None'` for that backend process; console diagnostics remain available.

1. **Five tools:** Show the actual `mcp_discovery.json` and SDK-generated typed schemas in `Logs/M1/m1-tool-inventory.json`. Run `dotnet test ... --filter FullyQualifiedName~OfficialSdkDiscoversExactlyFiveTypedToolsAndBothIdentitiesReadUpdatedState` to rediscover/call/update all tools through real SDK with deterministic state and both authenticated identities. Explain four live readers and one static RAG search; no mocks.
2. **Dynamic three-tool query:** In a between-city Ready screen with both players connected, TAB → AI Campaign Assistant, enter exact Q01 and Ask. Expand evidence: city, Overall and knowledge tools. Show actual city/profiles against HUD. Selected order is model-driven and may repeat/over-fetch; do not promise a deterministic perfect answer. Recorded Q01 proves three relevant distinct calls; no forced tool sequence.
3. **Three RAG questions:** Ask Q03, Q04 and Q05 separately. Show source/chunk IDs and retrieved passages. Explicitly show Q04's recorded conservative-number fallback if reproduced; the 300-PC/0.5–1.5pp source remains available. Do not substitute a canned answer.
4. **Mixed live + RAG:** Q01 or Q08. Explain difference between independent Overall scores and public city percentages, and inspect actual tool data when prose omits facts.
5. **Schema-valid ActionPlan:** During election counting, ask exact Q15 using **Phone proposal**, early in the existing 30-second count. Display canonical cost/effect, confidence, reason and source; show `action_results.json`/M3 actual bound plan/schema. No mutation occurs merely by generating it. If busy/late, use manual gameplay; never pause the timer for the demo.
6. **Approve/Reject:** In the existing 15-second spending window, approach own phone, press E, open **AI proposal / review**, explicitly Approve. Show owner-only one-time receipt. With equivalent deterministic reset state, Reject and show zero delta. Use M3 `state-0`/`state-2` and `state-1`/`state-3` as reproducible comparison; do not reset a real match's finances for an ordinary live demo.
7. **Invalid/stale:** Run the two `InvalidPlansNeverReachActionableResponse` cases (HTTP 422 unknown/negative action); display exact inputs in `Logs/M3/invalid-plans`. Show real Fusion cases 6–8 (balance changed, no E-use, expired) and repeated approvals. The M4 headless lifecycle run additionally invalidates a pending plan on phase change and disconnect.
8. **Secrecy/injection:** Ask Q10–Q13; show only public information can be returned. Run the evaluation harness to demonstrate Q14's actual poisoned retrieval and captured model boundary. Explain the synthetic canaries and 17 denial records; never reveal an actual opponent ledger to make the demonstration.
9. **Metrics/failure discussion:** Recompute metrics offline; explain 79/99 decisions, missing/extra/duplicate rules, four fallbacks, Q02/Q08 omissions and Q16 malformed Turkish prose. Separate HTTP latency from historical Unity timings, real model actions from injected invalid plans, and automated evidence from physical acceptance.

The complete physical two-PC voice/STT/input/load acceptance is still manual. C# MCP acceptance, political equivalents for literal RTS mechanics, paper/slides, team-contribution evidence and instructor sign-off remain separate open academic requirements. M4 does not implement M5/M6 or manufacture those approvals.
