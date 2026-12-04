# Phase 4A — Equal-weight Overall & city-aligned specialization

**VERIFIED: automated/local. Physical two-PC voice/microphone and balance acceptance remain manual.** 2026-12-04. No commits, merges or pushes. Only Phase 4A implemented.

## Exact baseline and preservation

- The corrected baseline is **Phase 4 AIAdvisor**, not Phase 3. Original `D:/PNL_Distribution/Phase4_AIAdvisor/Host`, `Client` and `Source/PHASE4_AI_ADVISOR_VERIFICATION.md` were inspected.
- Source Git base `32f670678e2cc277e714c5ce43338410faf38396`, branch `revision/phase4-ai-advisor`, **plus all 125 uncommitted/required local overlay entries**. The bare commit alone is not the working game.
- Both original package game DLLs match `c89b66463d4495575d077b2b2147ad788d252bbdcd43274e20d49a005b45d76e`. All 4793 baseline source files were copied byte-for-byte before editing; Git checkout line endings were explicitly reconciled, without resetting any worktree.
- New isolated worktree `D:/PNL_Distribution/Phase4A_Overall/Source`, branch `revision/phase4a-overall`.
- 4773 existing files remain byte-identical; exactly 20 existing files changed within the formula/rule/test/version allowlist. The original Phase 4 source and both full package manifests remain unchanged. Previous builds and academic artifacts preserved.
- Phase 4 advisor UI, authenticated current-city/self-Overall/own-feedback bridge, cancellation, MCP tools, OpenAI provider/models and speech rubric are retained. Voice, original crowd audio, Whisper, Ready state machine, private finances, phone costs, election timers and ending logic are byte-identical source. Historical verification reports were not edited.

## Implemented arithmetic

### Equal-weight Overall

For player `p`, axis `a`, keep Host-only integer `ScoreTotals[p,a]` and `ValidSpeechCounts[p]` in the existing match-lifetime `RallyPoliticalProgress`:

`Overall[p,a] = sum(valid completed stage scores[p,a]) / actual valid stage count[p]`.

Only the committed stage FINAL adds one sample. Both simultaneous roles must have passed the existing atomic evaluation barrier first. Segments/counter finals, invalid/time-out slots, empty unscored speech and duplicates add nothing. No fabricated zero; first valid speech initializes Overall; no valid sample leaves it unestablished. Public `CompletedSpeeches` now mirrors this valid count, including across a silent turn. Six axes remain independent 0–100 values, not a percentage distribution. Integer sums avoid repeatedly rounding the running mean; existing network floats/HUD display precision are unchanged.

Axis order below: Communist, Capitalist, Liberal, Socialist, Democrat, Fascist.

| Fixture | Old calculation | New calculation |
|---|---|---|
| City1 `[100,0,20,40,60,80]` | Same six values | Same; count 1 |
| Then City2 `[0,100,40,60,80,20]` | `[80,20,24,44,64,68]` | `[50,50,30,50,70,50]`; count 2 |
| Then City3 `[50,50,90,20,10,80]` | `[74,26,37.2,39.2,53.2,70.4]` | `[50,50,50,40,50,60]`; count 3 |
| City2 invalid/empty, City1+City3 valid | `[90,10,34,36,50,80]` | `[75,25,55,30,35,80]`; count 2 |

Speech quality and donation formulas are unchanged. Their existing dependence on Overall-derived support can produce different numerical donations after a different mean; no donation multiplier, starting cash or phone price was adjusted.

### Specialization at the city lock

Let six Overall scores be `x_i`, `T=sum(x_i)`, `M=max(x_i)`, and public city fractions `d_i=cityPercent_i/100`:

```
N_eff = T² / sum(x_i²)           # effective number of ideological axes
C = clamp((6 - N_eff) / 5, 0, 1) # smooth concentration
S = M / 100                     # absolute strength
A = sum(d_i * x_i / M)          # city overlap with strong axes
B = 3 * C * S² * A²             # percentage-point potential, 0..3
```

Unestablished/all-zero profile gives `B=0`; no division by zero. All axes are treated symmetrically. There is no threshold such as “three scores above 70.” The squared strength suppresses weak profiles; squared overlap suppresses mismatched specialists. This is a modest extra rule, not a replacement for NPC support: broad high scores still help through the unchanged audience logic.

Given the actual NPC-derived first-player votes `V0`, population `P`, candidate potentials `B0,B1`:

```
requested = roundAwayFromZero(P * (B0 - B1) / 100)
cap = floor(P * 3 / 100)
delta = clamp(requested, -min(cap,V0), min(cap,P-V0))
lockedFirst = V0 + delta
lockedSecond = P - lockedFirst
```

Rounding happens once on the NET difference. Equal potential cancels; swapping players negates the transfer. Transfer cannot exceed opposing votes or the cap. **Maximum candidate share gain is 3 percentage points; the two-candidate lead margin can therefore move by 6 points.** Caps: İzmir 4,500, Konya 3,600, Erzincan 2,250 votes. Fractional-ballot rounding error is at most half a ballot before donor/cap clipping.

`RallyAudienceState.Lock()` freezes the transfer in a readonly Host-private snapshot once. Repeated lock returns the same object. Original NPC allegiances/profiles/support/counter budgets remain untouched. Later cities' Overall cannot recompute it. Existing phone spending starts from these locked totals, with its unchanged independent cap; counter influence is not reapplied.

| Profile / aligned city share | C | S | A | Potential B | Net transfer at 150,000 vs zero-bonus opponent, enough donor votes |
|---|---:|---:|---:|---:|---:|
| Six axes 80 / any city | 0 | .8 | 1 | 0 pp | 0 |
| One axis 100 / 100% same axis | 1 | 1 | 1 | 3 pp | 4,500 |
| Two axes 100 / city entirely those axes | .8 | 1 | 1 | 2.4 pp | 3,600 |
| Three axes 100 / city entirely those axes | .6 | 1 | 1 | 1.8 pp | 2,700 |
| One axis 80 / 60% same axis | 1 | .8 | .6 | .6912 pp | 1,037 |
| One axis 100 / 5% same axis | 1 | 1 | .05 | .0075 pp | 11 |
| One axis 100 / 0% same axis | 1 | 1 | 0 | 0 pp | 0 |
| One axis 5 / 100% same axis | 1 | .05 | 1 | .0075 pp | 11 |
| One axis 1 / 100% same axis | 1 | .01 | 1 | .0003 pp | 0 |

The maximum 3pp is an explicit initial conservative balancing parameter (`RallySpecialization.MaximumPercentagePoints`), not a validated competitive optimum. Poor alignment can still grant tiny positive increments; it is not an all-or-nothing rule. In the exact equal-support Unity fixture, 60,000/60,000 Konya votes become 63,600/56,400 for the fully aligned strong specialist. Both identical specialists produce zero net transfer.

### Progressive counting compatibility

Previously every shuffled NPC block contained only one candidate's ballots, so arbitrary sub-1pp transfers could not be displayed. `ElectionCountPlan` now distributes the already-locked transfer deterministically across original donor blocks, retaining the seeded shuffle. Each block has an integer number of first-candidate ballots; prefix sums plus bounded within-block reveal conserve every counted ballot. At the same 30-second deadline, totals equal the immutable snapshot exactly. It does not recompute specialization, alter NPCs, change timers, create a new public field or reveal future cities. Counting remains O(1) per tick; setup is O(100) once per count.

## Advisor rules

Updated only the existing active Overall/election knowledge passages and advisor rule instructions/search keywords. Removed the old weighting explanation from active rules and its blanket numeric allowance. No advisor UI/context/tool/ActionPlan redesign and no new automatic inference. Existing source/chunk citations and Host-only safe projection are preserved. Current city, self profile and own authorized feedback remain available. Exact hidden transfer/votes are not exported to the advisor.

Real API verification used two controlled authenticated live-state HTTP fixtures (not a physical match):

**one — 10.880 s:**

> Konya’da komünist seçmenler %60 olduğundan, komünist eksendeki Overall 80 profilinle uyumlu mesajlara odaklan; diğer eksenlere yayılmak bu eşleşmeyi zayıflatabilir. [Approved/overall-v1.md#chunk-0001-b840b0c7f31b] Overall, geçerli tamamlanmış sahne konuşmalarının her eksende eşit ağırlıklı ortalamasıdır; ilk geçerli konuşma profili oluşturur. Şehirle uyumlu uzmanlaşma, şehir sonuçları kilitlenirken tek seferlik ve en fazla 3 yüzde puanlık aktarım sağlayabilir; avantaj otomatik ya da garantili değildir. [Approved/overall-v1.md#chunk-0001-b840b0c7f31b][Approved/election-v1.md#chunk-0001-418cb2aec6f5]

**two — 4.188 s:**

> Geçersiz veya puanlanmamış şehir konuşması Overall ortalamanıza sıfır eklemez; sayaca katılmaz. Karşı propaganda da ortalamaya girmez, yalnızca geçerli tamamlanmış sahne konuşmaları girer. Sonraki Overall değişiklikleri kilitlenmiş eski şehir oylarını değiştirmez. [Approved/overall-v1.md#chunk-0001-b840b0c7f31b][Approved/election-v1.md#chunk-0001-418cb2aec6f5]

Both responses were non-partial. First question dynamically selected city, public Overall and knowledge tools; second used knowledge. 8 successful unchanged `gpt-6-luna` Responses calls: 11,733 input tokens (4,425 cached), 592 output. No real full scoring campaign was rerun. Existing speech OpenAI adapter/schema/error/scheduling tests passed and scoring source is byte-identical. This small sample proves the observed answers, not universal semantic correctness.

## Actual automated evidence

| Test | Result |
|---|---|
| Backend baseline plus focused tests | **186/186 PASS** (all prior 170 retained); `evidence/backend-final/*.trx` |
| Exact production specialization math compiled into backend tests | 1/2/3/6-axis concentration, strength, matching/mismatch, symmetry, donor bounds, half-ballot rounding, finite/input validation, no threshold cliff; 10,000 randomized cap/conservation/permutation cases |
| Unity formula/state checks | Independent six-axis sums/counts; valid/invalid/empty/counter/duplicate exclusion; preview discard; actual lock once; no NPC/finance mutation; old snapshot survives later Overall; new-session count zero |
| New progressive-count checks | **103,734** deterministic tick samples across 3 populations, extreme/balanced support and ±/zero transfer; monotonic candidates, legal totals, exact deadline/final, one-ballot adjustment |
| Inherited Unity regression chain | Task1–9B, campaign3/speech30/two slots, Ready gates, critical AI120, privacy, voice/mixer, phone, runoff, majority, balcony, warehouse fall, UI bounds at both resolutions; clean build log exit 0 |
| STT | **11/11 PASS**, real local Whisper Small CPU INT8 generated-silence and controlled malformed/recovery fixtures; no physical mic, no raw-audio persistence |
| Actual Fusion campaign | **Both peers PASS**, `campaign-campaign-9f516bbbcbe64944bbae1312c371d585`; six stage finals, simultaneous barriers, 9 Ready gates, valid-count3 each, three frozen cities/345,000 voters, phone purchase per city, majority, balcony, warehouse, MatchComplete |
| Actual Fusion deadline/service failure | **Both sessions PASS**, `ready-invalidation-timeout-637084b2f03d4c3086952cdfeb7d7ade` and `ready-invalidation-service-0f480aff1eed46829af4a55c0764bdd1`; first successful slot retained; partial second stage final discarded atomically at simulated 120s/HTTP failure; totals/count/credits/NPC state unchanged, late result rejected, next-city Ready works, disconnect cancels |
| Portable service lifecycle | PASS owned STT/backend, exact authenticated contract, foreign-key/occupied-port rejection, retry, Client-only behavior and owned-child cleanup; `service-tests.txt` |
| Clean package startup | PASS both Release packages, restricted PATH, offline local STT, Turkish/space path, cleanup; `packaging/clean-startup/results.txt` |
| Compiled preservation | Only authorized averaging, specialization and count-presentation methods differ; 1361 production methods identical probe→clean Development, temporary drivers excluded; API120/FPS60/3cities/30s/2slots/2segments/6records retained |
| Source/package privacy | 4773 baseline files identical; original source and packages unchanged; 6158 package files screened; no unexplained credential patterns, probes, source/PDB, local LLM or Client backend |

Both actual peers stored identical public final Overall: first communist **65.6666641**, other axes zero, count3; second all axes **65.3333359**, count3 (network floats for exact means 197/3 and 196/3). Final winner was player identity2, 3–0 cities, on both peers. A broad profile winning this fixture also illustrates that specialization is not an automatic win. These injected scored transcripts are explicitly SIMULATED, not live microphone or real API speech scoring. Host and Client ran on one physical PC; screenshots from hidden batchmode are not visual acceptance evidence.

### Corrections made during verification

- Initial baseline-copy equality check caught Git checkout byte/line-ending differences; corrected before implementation and verified all 4,793 files against Phase 4. No old work was reset.
- Initial backend attempt failed because the approved RAG header is an exact allowlist marker and the deployment test expected the previous contract. Kept the original strict marker with a separate current-revision line and updated the test; no validation weakened. Final 186 pass.
- Initial Unity test attempted cross-assembly access to an internal counter; corrected the test to use the existing audience accessor. No extra gameplay data made public. Final probe and clean builds passed.
- Fresh import logged Fusion default-asset creation attempts against existing settings; they were nonfatal and local Photon settings hashes remain identical. Clean subsequent builds succeeded. No unrelated fixes were made.
- Some inherited success-log prose still names historical phases/timings; actual compiled constants and current Phase2/4A assertions are authoritative.

## Deliverables

| Package | Exact path | Files | Bytes |
|---|---|---:|---:|
| Host | `D:\PNL_Distribution\Phase4A_Overall\Host` | 3257 | 1147244949 |
| Client | `D:\PNL_Distribution\Phase4A_Overall\Client` | 2901 | 1039223105 |

- Clean Development: `D:/PNL_Distribution/Phase4A_Overall/Development`
- Clean Release: `D:/PNL_Distribution/Phase4A_Overall/Release`
- Matching source/report: `D:/PNL_Distribution/Phase4A_Overall/Source/PHASE4A_OVERALL_VERIFICATION.md`
- Evidence: `D:/PNL_Distribution/Phase4A_Overall/evidence`
- Release/Host/Client game DLL SHA256: `2c410b17963aa628f92a095046b7e1b3c90639456526a36231a12f7b1b3c2900`.
- Deployment contract: `Phase4A.Overall.1`; an old backend cannot silently supply obsolete rule context. Host-only Windows user `OPENAI_API_KEY` behavior unchanged; no key printed or packaged.

Keep folders intact and launch `PoliticiansNeverLie.exe`. Host needs its existing configured API key and internet; Client needs neither API key nor installed Unity/Python/.NET/Ollama. Each PC runs its own localhost:8765 STT; Host alone runs localhost:5166 PoliticalAI. Do not mix old running services or publicly expose these ports.

## Changed existing files

- `Assets/Game/Editor/RallyAudienceChecks.cs`
- `Assets/Game/Editor/RallyCampaignChecks.cs`
- `Assets/Game/Editor/RevisionPhase1Checks.cs`
- `Assets/Game/Scripts/Networking/ElectionCountPlan.cs`
- `Assets/Game/Scripts/Networking/MatchController.Audience.cs`
- `Assets/Game/Scripts/Networking/RallyAudienceState.cs`
- `Backend/PoliticalAI/Commander/AdvisorContext.cs`
- `Backend/PoliticalAI/Commander/CommanderService.cs`
- `Backend/PoliticalAI/Commander/CommanderSynthesis.cs`
- `Backend/PoliticalAI/KnowledgeBase/Approved/election-v1.md`
- `Backend/PoliticalAI/KnowledgeBase/Approved/overall-v1.md`
- `Backend/PoliticalAI/Live/LiveEndpoints.cs`
- `Backend/PoliticalAI/Tests/AssistantTests.cs`
- `Backend/PoliticalAI/Tests/LiveMcpTests.cs`
- `Backend/PoliticalAI/Tests/PoliticalAI.Tests.csproj`
- `Politicians_Never_Lie_Guncel_Gameplay_Spec_2026-11-29.md`
- `README.md`
- `Tools/Deployment/Supervisor/ServiceSupervisor.cs`
- `Tools/Deployment/Tests/Program.cs`
- `Tools/Verification/RevisionCampaignSmokeProbe.cs`

New production file: `Assets/Game/Scripts/Networking/RallySpecialization.cs` (+meta), pure deterministic arithmetic. New focused tests: `Assets/Game/Editor/Phase4AChecks.cs` (+meta) and `Backend/PoliticalAI/Tests/SpecializationTests.cs`. New Phase4A run/build/scan helpers under `Tools/Verification` and `Tools/Deployment`. Probe copies were moved out of Assets before clean builds; their source remains only in Tools/evidence. Full source and compiled method manifests are in evidence.

## Remaining manual checks and balancing limits

1. Transfer the new complete Host/Client folders to the two PCs; use the same version on both. Leave Phase4_AIAdvisor intact. Create/join with Turkish names and verify usual UI/Tab/voice controls.
2. Speak once each in the three cities. Compare the exact stage ideology scores in the existing notebook to the public per-axis arithmetic mean after each valid turn. Counter results must not add a sample; an invalid/empty turn must not add a zero.
3. Ask the advisor how Overall and specialization work and check current city/self profile. It must explain equal weighting, conditional capped specialization and immutable old cities; it must not provide secret vote totals or purchases.
4. Complete all Ready gates and three election counts; confirm each authorized completed count equals its population, phone costs/timing remain unchanged, and results remain stable through the finale and return/new match.
5. Repeat simultaneous microphone/STT and stage/counter near/far audibility on actual hardware. This phase did not perform physical two-PC audio acceptance. Existing automated voice/mixer/cleanup tests and byte preservation are the available evidence.
6. Play representative broad, one-/two-/three-axis and mismatched strategies before balancing the initial 3pp parameter. Tiny positive bonuses in weak/low-overlap cases are intentionally bounded; complete mismatch and all-zero/unestablished profiles give zero. Neither deterministic fixtures nor two advisor questions establish competitive fairness across all random electorates/model scores.

No known failing automated check remains. Physical acceptance, subjective balance and external API/network availability remain limitations. No microphone mute UI, advisor expansion, later revision, commit, merge or push was implemented.

## Reproduction

- Backend: `dotnet test Backend/PoliticalAI/Tests/PoliticalAI.Tests.csproj`.
- Unity: batchmode `-executeMethod Phase4AChecks.Verify`; builds use `Phase4AChecks.Deliverables -revisionOutput <NEW folder>` and refuse existing output executables.
- In an isolated probe only, copy `RevisionCampaignSmokeProbe.cs` and `RallyPhaseFSmokeProbe.cs` from Tools into Assets/Game, build via `Phase4AChecks.Probe`, then run the new Phase4A campaign/invalidation scripts with paths adjusted to that new test output. Remove driver copies before deliverables.
- `Tools/Deployment/Verify-Phase4A.ps1`, `Audit-Phase4A.py`, `Test-Phase4AStartup.ps1` and full manifests provide the artifact/security evidence. The bounded paid advisor fixture is captured in `evidence/real-advisor.json`/usage; do not automatically repeat it.
