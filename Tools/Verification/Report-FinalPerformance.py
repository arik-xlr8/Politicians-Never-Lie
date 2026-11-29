from pathlib import Path
import json

root = Path('Logs/FinalPerformance')
def run(prefix, peer):
    paths = list(root.glob(prefix + '*/' + peer + '-profile.jsonl'))
    candidates = []
    for path in paths:
        values = [json.loads(s) for s in path.read_text(encoding='utf-8-sig').splitlines()]
        if any(v['kind'] == 'PASS' for v in values): candidates.append((path, values))
    assert len(candidates) == 1, paths
    path, values = candidates[0]
    return path, values, {v['stage']: v for v in values if v['kind'] == 'measurement'}
bpath, bv, baseline = run('FinalPerformanceBaselineFixed-host-1920-', 'host')
hpath, hv, host = run('FinalPerformanceConfirm-host-1920-', 'host')
cpath, cv, client = run('FinalPerformanceConfirm-client-1366-', 'client')
dpath, dv, diagnostic = run('FinalPerformanceDiagnosticFinal-host-1920-', 'host')
lines = ['# Final Performance Verification', '',
'Status: local profiling and focused verification complete. No production performance optimization was justified by these measurements. The implementation and visual quality are retained; the only production runtime-source change is build identification `FinalPerformance.1`.', '',
'## Scope and method', '',
'Measured on Ryzen 5 5600X / RTX 3070, Windows, Unity 6000.3.9f1, D3D11. The GTX 1070 Ti / i3-13100F computer was NOT tested. Each run used one visible rendered process plus one local headless Fusion peer. This is a real two-peer session on one PC, not physical two-PC acceptance. Other existing desktop/editor processes remained open. No CPU utilization, power or temperature is inferred.', '',
'The isolated fixture disables VSync and sets the rendered process FPS cap to -1. The headless peer is capped at 60. Engine FPS is throughput, not monitor refresh rate. Deliverables retain their existing production frame-rate policy. No profiling driver ships.', '',
'Fixed fixture seeds, matched scene settings and cameras, 12-second stages: first 2 seconds excluded, next 8 seconds sampled. The real six-second warehouse action uses approximately 0.1–5.8 seconds. Initial/transition maxima are recorded separately in CSV; screenshot capture, serialization and diagnostic forced collections happen after measurement windows. These short windows are not a long-session soak or a guarantee against all cold-load hitches.', '',
'Campaign/city history/results are deterministic synthetic fixtures, advanced with controlled timers; all 100 logical rally NPCs remain present. This avoids replaying a full AI campaign. Rally roles, crowd reaction changes, local history/popups, public TV, confidential phone UI, balcony, fall and menu cleanup execute existing presentation code. No real microphone capture or Whisper inference ran. A separate real Ollama load is described below.', '',
'Release profiling builds add eight inclusive Stopwatch scopes and frame-timing support in the isolated clone only. They are not byte-identical to the original release, so instrumentation overhead is included. Main/render/GPU times come from supported FrameTimingManager data; draw/batch/Main Thread counters are available. The separate Render Thread ProfilerRecorder is unsupported. Release GC-allocation counter is unsupported; null means unavailable. GetAllocatedBytesForCurrentThread fails its allocation probe on this runtime, so per-method allocation values are unavailable, not zero. Development GC Allocated In Frame works. Counters are not a full Unity CPU/GPU profiler capture.', '',
'## Uncapped steady-state results', '',
'All time columns are milliseconds. Average FPS = 1000 / mean frame time. Percentiles are sorted observed samples. The 1080p confirmation includes resident Ollama and one request during evaluation_pending; 768p is the rendered Client with resident model idle.', '',
'| Scenario | 1080p FPS | median | p95 | p99 | max | 768p FPS | median | p95 | p99 | max |',
'|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|']
for stage, h in host.items():
    c = client[stage]
    lines.append('| '+stage+' | '+f"{h['fps']:.1f}"+' | '+' | '.join(f"{h['frameMs'][s]:.2f}" for s in ['median','p95','p99','max'])+' | '+f"{c['fps']:.1f}"+' | '+' | '.join(f"{c['frameMs'][s]:.2f}" for s in ['median','p95','p99','max'])+' |')
lines += ['', '## Baseline versus retained implementation', '',
'There is no optimized variant: no measured steady-state frame-budget violation warranted altering the working systems. The table is baseline versus unchanged-source confirmation, not an improvement claim. Model residency/load, run-to-run noise and the corrected fixture connection gate prevent attributing small differences to an optimization. Initial baseline lobby included connection activity and is excluded here.', '',
'| Scenario | Baseline FPS | Retained FPS | Baseline p99 ms | Retained p99 ms |', '|---|---:|---:|---:|---:|']
for stage, b in baseline.items():
    if stage == 'lobby': continue
    h = host[stage]
    lines.append(f"| {stage} | {b['fps']:.1f} | {h['fps']:.1f} | {b['frameMs']['p99']:.2f} | {h['frameMs']['p99']:.2f} |")
lines += ['', '## CPU, GPU and rendering evidence', '',
'Mean milliseconds; inclusive CPU timings are not additive. Render-thread time can include waiting. GPU samples may lag frames and have a different sample count. D3D11 GPU timing intermittently returned impossible values exceeding the entire capture window. Affected aggregates are unavailable in the CSV (gpuAggregateValid=false), with raw JSON preserved: 1080p city_5; 768p reactions_100/city_3/city_4/city_5; several Development stages. No fabricated replacement or average using these invalid samples is reported. Active Renderer components exclude the instanced audience; rally NPC count is separately 100. Balcony uses its own 100 instanced spectators and is not represented by the rally counter.', '',
'| 1080p scenario | CPU main | CPU render | GPU | Draws/batches mean | Active renderers | AudioSources | Animators |', '|---|---:|---:|---:|---:|---:|---:|---:|']
for stage in ['main_menu','preparation_100','stage_counter','reactions_100','evaluation_pending','transcript_popup','election_counting_tv','confidential_phone','balcony_100','warehouse','fall']:
    h=host[stage]
    lines.append(f"| {stage} | {h['cpuMainMs']['mean']:.3f} | {h['cpuRenderMs']['mean']:.3f} | {h['gpuMs']['mean']:.3f} | {h['drawCalls']['mean']:.1f}/{h['batches']['mean']:.1f} | {h['renderers']} | {h['audioSources']} | {h['animators']} |")
lines += ['', '## Allocation and lifecycle diagnostic', '',
'Separate Development run; instrumentation/development overhead and alternating movement mean its FPS is not directly compared with Release. Existing Fusion input drives movement during speech/reaction/pending stages. GC byte counts include engine, gameplay, UI, Fusion and the fixture; they do not isolate UI allocation or represent production Release allocation. Forced GC checkpoints are outside capture windows and only in this diagnostic build.', '',
'| Scenario | FPS | p99 ms | GC bytes/frame mean | GC bytes/frame max | Managed retained MiB after collection |', '|---|---:|---:|---:|---:|---:|']
retained = {v['stage']: v for v in dv if v['kind']=='retained_checkpoint'}
for stage, d in diagnostic.items():
    lines.append(f"| {stage} | {d['fps']:.1f} | {d['frameMs']['p99']:.2f} | {d['gcBytes']['mean']:.0f} | {d['gcBytes']['max']:.0f} | {retained[stage]['managed']/1048576:.2f} |")
lines += ['', 'Repeated forced collections and stable city checkpoints are bounded evidence only, not proof against every leak. Managed totals include retained assets, caches, synthetic history and fixture buffers. GC.CollectionCount deltas are recorded in raw data and CSV but do not measure pause duration; incremental collection accounting must not be read as that many full stop-the-world stalls.', '',
'## Evidence files', '']
for label,path in [('Baseline',bpath),('1080p Host confirmation',hpath),('768p Client confirmation',cpath),('Development diagnostic',dpath)]:
    lines.append(f'- {label}: [{path.parent.name}]({path.parent.as_posix()}/). Includes peer logs, JSONL, stage captures and cleanup results.')
lines += ['- [All metrics CSV](Logs/FinalPerformance/measurements.csv) and [run conditions](Logs/FinalPerformance/runs.json).',
'- [Initial protected-file hashes](Logs/FinalPerformance/baseline-hashes.json); final preservation audit is recorded separately.', '',
'The failed first 768p attempt was a fixture joining before its Host published the room (GameNotFound). It was excluded and corrected by waiting for Host readiness. Baseline lobby sampling was subsequently gated on both named players. A mistaken namespaced editor build invocation failed before building and was rerun with the correct method. These were verification-tool corrections, not production networking or gameplay changes.', '']
Path('FINAL_PERFORMANCE_VERIFICATION.md').write_text('\n'.join(lines),encoding='utf-8')
print('Wrote measured report sections; append verified findings/build/regression/manual sections after their completion.')
