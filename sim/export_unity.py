"""Unity oyununun okudugu dosyalari StreamingAssets'e kopyalar:
config/sim.json, config/scenarios.json ve results/policies.json (run_experiments.py ciktisi).
Boylece oyundaki mentor, makaledeki deneylerde egitilen politikanin aynisidir."""
import shutil
from pathlib import Path
ROOT = Path(__file__).resolve().parent.parent
DST = ROOT / "AdaptiveMentor" / "Assets" / "StreamingAssets"
DST.mkdir(parents=True, exist_ok=True)
for src in [ROOT / "config" / "sim.json", ROOT / "config" / "scenarios.json", ROOT / "results" / "policies.json"]:
    shutil.copy2(src, DST / src.name)
    print("kopyalandi:", src.relative_to(ROOT), "->", (DST / src.name).relative_to(ROOT))
