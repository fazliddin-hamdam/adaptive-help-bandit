"""Önerilen yöntemin (P2) diğer politikalara üstünlüğünün istatistiksel testi.

Her karşılaştırma eşleştirilmiştir: aynı test tohumu = aynı sentetik öğrenciler ve zar atışları (ortak rastgele sayılar).
Birim: tohum (n = 10); her tohumun değeri, 3 profil x 30 oturumun ortalamasıdır.
Raporlanan: ortalama fark (P2 - diğer), farkın %95 güven aralığı (t), eşleştirilmiş Wilcoxon p,
Cohen d (eşleştirilmiş: fark ortalaması / fark std), Holm düzeltmeli p (her metrikte tüm karşılaştırmalar üzerinden).
Çıktılar: results/istatistik.csv, results/istatistik_profil.csv, results/tables/tablo_istatistik.tex, tablo_istatistik_profil.tex
"""
from pathlib import Path
import numpy as np
import pandas as pd
from scipy import stats

ROOT = Path(__file__).resolve().parent.parent
RES = ROOT / "results"
TAB = RES / "tables"
TAB.mkdir(parents=True, exist_ok=True)

df = pd.read_csv(RES / "test_sonuclari.csv")
PROF = ["hizli", "orta", "yeni"]
RIVALS = ["P0", "P1", "P8", "P7", "P3", "P4", "P5", "P6", "S0", "S3"]
NAMES = {"P0": "P0 Sabit çizelge", "P1": "P1 Oyuncu modelsiz", "P3": "P3 $-$beceri", "P4": "P4 $-$son hata",
         "P5": "P5 $-$tepki süresi", "P6": "P6 $-$yardım geçmişi", "P7": "P7 LinTS", "P8": "P8 Bağlamsız",
         "S0": "S0 Hep yardım yok", "S3": "S3 Hep doğrudan"}
# metrik -> (ad, "büyük iyi mi?")
METRICS = {"basari": ("Başarı", True), "hata": ("Hata", False), "bagimlilik": ("Bağımlılık", False), "ogrenme": ("Öğrenme", True)}


def per_seed(pol, diff="orta", profiles=PROF):
    sub = df[(df.politika == pol) & df.profil.isin(profiles) & (df.zorluk == diff)]
    return sub.groupby("seed")[list(METRICS)].mean().sort_index()


def paired(x, y):
    d = x - y
    n = len(d)
    m, s = d.mean(), d.std(ddof=1)
    half = stats.t.ppf(0.975, n - 1) * s / np.sqrt(n) if s > 0 else 0.0
    p = stats.wilcoxon(x, y).pvalue if np.any(d != 0) else 1.0
    dz = m / s if s > 0 else (np.inf if m != 0 else 0.0)
    return m, m - half, m + half, p, dz


def holm(pvals):
    p = np.asarray(pvals, float)
    order = np.argsort(p)
    adj = np.empty_like(p)
    running = 0.0
    for rank, i in enumerate(order):
        running = max(running, (len(p) - rank) * p[i])
        adj[i] = min(1.0, running)
    return adj


# ---- 1) Orta zorluk, 3 profil: P2 ve her rakip
p2 = per_seed("P2")
rows = []
for k, (label, higher) in METRICS.items():
    block = []
    for r in RIVALS:
        m, lo, hi, p, dz = paired(p2[k].values, per_seed(r)[k].values)
        better = (m > 0) if higher else (m < 0)
        block.append(dict(metrik=k, rakip=r, fark=m, ga_alt=lo, ga_ust=hi, p=p, d=dz, p2_iyi=better))
    adj = holm([b["p"] for b in block])
    for b, a in zip(block, adj):
        b["p_holm"] = a
        b["anlamli"] = a < 0.05
    rows += block
res = pd.DataFrame(rows)
res.to_csv(RES / "istatistik.csv", index=False)


def fmt_d(d):
    if not np.isfinite(d):
        return "$\\infty$"
    return "$>$10" if abs(d) > 10 else f"${d:.1f}$"


def interval(m, lo, hi, nd, star):
    """Matematik modunda: fark [GA alt, GA üst] ve anlamlılık işareti."""
    return f"${m:+.{nd}f}\\;[{lo:+.{nd}f},\\,{hi:+.{nd}f}]{star}$"


def cell(k, r):
    x = res[(res.metrik == k) & (res.rakip == r)].iloc[0]
    nd = 3 if k == "bagimlilik" else 2          # bağımlılık farkları çok küçük
    return interval(x.fark, x.ga_alt, x.ga_ust, nd, "^{*}" if x.anlamli else "")


lines = []
for r in RIVALS:
    xb = res[(res.metrik == "basari") & (res.rakip == r)].iloc[0]
    lines.append(f"{NAMES[r]} & {cell('basari', r)} & {xb.p_holm:.3f} & {fmt_d(xb.d)} & "
                 f"{cell('hata', r)} & {cell('bagimlilik', r)} & {cell('ogrenme', r)} \\\\")
(TAB / "tablo_istatistik.tex").write_text("\n".join(lines), encoding="utf8")

# ---- 2) Profil x zorluk: P2'nin P0 ve P1'e göre başarı farkı (Holm: 18 karşılaştırma)
cells = []
for prof in PROF:
    for diff in ["dusuk", "orta", "yuksek"]:
        a = per_seed("P2", diff, [prof])["basari"].values
        for r in ["P0", "P1"]:
            m, lo, hi, p, dz = paired(a, per_seed(r, diff, [prof])["basari"].values)
            cells.append(dict(profil=prof, zorluk=diff, rakip=r, fark=m, ga_alt=lo, ga_ust=hi, p=p, d=dz))
cp = pd.DataFrame(cells)
cp["p_holm"] = holm(cp.p.values)
cp["anlamli"] = cp.p_holm < 0.05
cp.to_csv(RES / "istatistik_profil.csv", index=False)
PN = {"hizli": "hızlı", "orta": "orta", "yeni": "yeni"}
DN = {"dusuk": "düşük", "orta": "orta", "yuksek": "yüksek"}
lines = []
for prof in PROF:
    for diff in ["dusuk", "orta", "yuksek"]:
        parts = []
        for r in ["P0", "P1"]:
            x = cp[(cp.profil == prof) & (cp.zorluk == diff) & (cp.rakip == r)].iloc[0]
            star = "^{*}" if x.anlamli and x.fark > 0 else ("^{\\dagger}" if x.anlamli else "")
            parts.append(f"{interval(x.fark, x.ga_alt, x.ga_ust, 2, star)} & {x.p_holm:.3f}")
        lines.append(f"{PN[prof]} & {DN[diff]} & " + " & ".join(parts) + " \\\\")
(TAB / "tablo_istatistik_profil.tex").write_text("\n".join(lines), encoding="utf8")

# ---- özet
print(res[res.metrik == "basari"][["rakip", "fark", "ga_alt", "ga_ust", "p", "p_holm", "d"]].round(3).to_string(index=False))
print()
for k in METRICS:
    s = res[res.metrik == k]
    print(k, "anlamlı ve P2 lehine:", int((s.anlamli & s.p2_iyi).sum()), "/", len(s),
          "| anlamlı ve P2 aleyhine:", int((s.anlamli & ~s.p2_iyi).sum()))
print()
print(cp.groupby("rakip").apply(lambda g: f"{int((g.anlamli & (g.fark > 0)).sum())}/9 hücre P2 anlamlı üstün, "
                                          f"{int((g.anlamli & (g.fark < 0)).sum())}/9 anlamlı geride"))
