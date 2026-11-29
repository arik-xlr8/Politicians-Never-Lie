"""Remove isolated profiling instrumentation before regression/deliverable builds."""
from pathlib import Path
import shutil, sys

root = Path.cwd().resolve()
clone = (root / 'Logs/Task6/CleanProject').resolve()
assert clone.is_relative_to(root) and (clone / 'Assets/Game').is_dir()
for base in ['Assets/Game/Scripts', 'Assets/Game/Editor']:
    for path in (root / base).rglob('*'):
        if path.is_file():
            target = clone / path.relative_to(root)
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(path, target)
for path in (clone / 'Assets/Game').rglob('*SmokeProbe.cs*'):
    assert path.resolve().is_relative_to(clone / 'Assets/Game')
    path.unlink()
for path in (clone / 'Assets/Game/Scripts').rglob('*.cs'):
    text = path.read_text(encoding='utf-8-sig')
    assert 'FinalPerformanceSmokeProbe.Scope' not in text, path
    assert 'Random(97531)' not in text, path
if '--regression' in sys.argv:
    for name in ['WarehouseFallSmokeProbe', 'CleanupPhoneSmokeProbe']:
        shutil.copy2(root / ('Tools/Verification/' + name + '.cs'), clone / ('Assets/Game/Scripts/' + name + '.cs'))
print('Restored exact production sources; profiling wrappers/seeds removed; regression drivers:', '--regression' in sys.argv)
