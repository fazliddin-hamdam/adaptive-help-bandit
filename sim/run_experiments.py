"""Deney kosucusu: dogrulama (hiperparametre) -> test -> CSV/JSON.
Protokol config/experiment.json dosyasindan okunur. Ciktilar:
  results/validation.json       secilen hiperparametreler + tum izgara skorlari (duyarlilik analizi)
  results/test_sonuclari.csv    politika x profil x zorluk x tohum x episode metrikleri
  results/zaman_cizelgesi.csv   deneme bazinda yardim seviyesi ve beceri tahmini (hint-policy / mastery logu)
  results/policies.json         egitilmis politika agirliklari (Unity oyunu bunlari kullanir)
"""
import csv, itertools, json, time
import numpy as np
import mentor_sim as m
from pathlib import Path
ROOT = Path(__file__).resolve().parent.parent
RES = ROOT / "results"
RES.mkdir(exist_ok=True)
EXP = json.loads((ROOT / "config" / "experiment.json").read_text(encoding="utf8"))

POLICIES = EXP["policies"]
LEARNERS = EXP["learning_policies"]
SEEDS_VAL = range(*EXP["seeds_val"])            # dogrulama tohumlari
SEEDS_TEST = range(*EXP["seeds_test"])          # test tohumlari
N_TRAIN_SEEDS = EXP["seeds_train"][1] - EXP["seeds_train"][0]
N_TRAIN, N_VAL, N_EP = EXP["n_train_episodes"], EXP["n_val_episodes"], EXP["n_test_episodes"]
W = EXP["criterion"]

def evaluate(pol, diff, profile, seeds, n_ep, tired=False, tnoise=0.1):
    rows = []
    for s in seeds:
        for ep in range(n_ep):
            L, U, Z = m.make_episode(s, ep, profile, diff, tired, tnoise)
            rows.append(dict(seed=s, episode=ep, **m.run_session(pol, L, diff, U, Z)))
    return rows

def train(name, diff, hp):
    return m.train(name, diff, *hp, N_TRAIN, N_TRAIN_SEEDS)

# 1) Dogrulama: her ogrenen politika icin alpha, lambda, kappa yalnizca dogrulama tohumlarinda secilir (orta zorluk).
#    Secim olcutu deneyden ONCE sabitlendi: basari + 2*ogrenme - 0.5*bagimlilik
t0 = time.time()
HP, grid = {}, []
for name in LEARNERS:
    best = None
    for hp in itertools.product(EXP["grid"]["alpha"], EXP["grid"]["lam"], EXP["grid"]["kappa"]):
        pol = train(name, "orta", hp)
        r = [x for prof in m.PROFILES for x in evaluate(pol, "orta", prof, SEEDS_VAL, N_VAL)]
        mean = {k: float(np.mean([x[k] for x in r])) for k in ["basari", "ogrenme", "bagimlilik", "hata", "ipucu"]}
        score = sum(w * mean[k] for k, w in W.items())
        grid.append(dict(politika=name, alpha=hp[0], lam=hp[1], kappa=hp[2], score=round(score, 4),
                         **{k: round(v, 4) for k, v in mean.items()}))
        if best is None or score > best[0]: best = (score, hp)
    HP[name] = best[1]
    print(name, "secilen (alpha, lam, kappa):", best[1], "skor", round(best[0], 3), f"[{time.time() - t0:.0f} sn]")
json.dump(dict(secilen={k: dict(alpha=v[0], lam=v[1], kappa=v[2]) for k, v in HP.items()}, grid=grid),
          open(RES / "validation.json", "w"), indent=1)

# 2) Test: profil x zorluk x politika, 10 tohum x 30 episode; politikalar donuk
conds = [(p, d, False, 0.1, p) for p in m.PROFILES for d in m.DIFFS]
conds += [(s["profile"], s["difficulty"], s["tired"], s["tnoise"], s["label"]) for s in EXP["stress_tests"]]
out, timeline, exported = [], [], {}
TL = EXP["timeline_log"]
for diff in m.DIFFS:
    pols = {n: train(n, diff, HP.get(n, (0.3, 0.3, 1.0))) for n in POLICIES}
    exported[diff] = {n: m.export_policy(p) for n, p in pols.items() if p.learns}
    for prof, d, tired, tn, label in conds:
        if d != diff: continue
        for n, pol in pols.items():
            for r in evaluate(pol, diff, prof, SEEDS_TEST, N_EP, tired, tn):
                out.append(dict(politika=n, profil=label, zorluk=diff, **r))
            if not tired and tn == 0.1:                    # zaman cizelgesi: ilk birkac test episode'u
                for ep in range(TL["episodes"]):
                    L, U, Z = m.make_episode(TL["seed"], ep, prof, diff)
                    log = []; m.run_session(pol, L, diff, U, Z, log=log)
                    for i, row in enumerate(log):
                        timeline.append(dict(politika=n, profil=prof, zorluk=diff, seed=TL["seed"], episode=ep, t=i, **row))
    print(diff, "bitti", round(time.time() - t0), "sn")
with open(RES / "test_sonuclari.csv", "w", newline="", encoding="utf8") as f:
    w = csv.DictWriter(f, fieldnames=list(out[0])); w.writeheader(); w.writerows(out)
with open(RES / "zaman_cizelgesi.csv", "w", newline="", encoding="utf8") as f:
    w = csv.DictWriter(f, fieldnames=list(timeline[0])); w.writeheader(); w.writerows(timeline)
json.dump(dict(hiperparametre={k: dict(alpha=v[0], lam=v[1], kappa=v[2]) for k, v in HP.items()}, politikalar=exported),
          open(RES / "policies.json", "w"), indent=1)
print("satir:", len(out), "zaman cizelgesi:", len(timeline))
