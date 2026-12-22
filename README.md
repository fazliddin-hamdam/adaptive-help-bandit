# Adaptive AI Mentor: Endüstriyel Arıza Giderme Eğitiminde Adaptif Yardım

Hidrolik pres hattında geçen bir **arıza giderme eğitim oyunu (serious game)**. Oyunda bir yapay zeka mentörü, oyuncuya **ne zaman ve ne kadar yardım edeceğine** kendisi karar verir. Mentör oyuncuyu açık bir **oyuncu modeli** (Bayesian Knowledge Tracing + hata, süre, yardım geçmişi) ile izler ve dört yardım seviyesinden birini **LinUCB bağlamsal bandit** ile seçer.

> *Bilgisayar Oyunlarında Yapay Zeka* yüksek lisans dersi, Güz 2026, **Proje 5: Adaptive AI Mentor for Industrial Training**.

![Oyun ekranı](docs/img/oyun.png)

---

## Hızlı Başlangıç

| Ne yapmak istiyorsun? | Nasıl? |
|---|---|
| Oyunu çalıştırmak | [Releases](../../releases) sayfasından `AdaptiveMentor_Windows.zip` dosyasını indir, aç, `AdaptiveMentor.exe`'yi çalıştır (tam ekran açılır, **Esc** ile çıkış). |
| Unity'de açmak | Unity **6000.3.25f1** (Unity 6.3 LTS) ile `AdaptiveMentor/` klasörünü aç → `Assets/Scenes/MentorScene` → **Play**. |
| Build almak | Unity: **File → Build Profiles → Windows** → *Scene List*'te `MentorScene` işaretli → **Build** → `Build/` klasörünü seç. |
| Python deneylerini tekrar üretmek | Aşağıdaki [Deneyleri tekrar üretme](#deneyleri-tekrar-üretme) bölümü. |

### Oyundaki kontroller

| Kontrol | İşlev |
|---|---|
| **Başlat / Duraklat / Adım / Sıfırla** (Boşluk / N / R) | Simülasyonu başlat, duraklat, tek deneme ilerlet, baştan başlat |
| **1x 2x 4x 8x** (tuş 1–4) | Simülasyon hızı |
| **Senaryo** menüsü | 10 arıza senaryosundan biri ya da hepsi (tam oturum) |
| **Zorluk** menüsü | Düşük / Orta / Yüksek (senaryo başına 4 / 6 / 8 adım, adım başına 3 / 4 / 5 seçenek) |
| **Öğrenen** menüsü | Sentetik öğrenci (hızlı, orta, yeni başlayan, yorulan) ya da **Ben oynuyorum** (insan oyuncu) |
| **Politika** menüsü | P2 tam mentör, P0 sabit çizelge, P1 oyuncu modelsiz, P8 bağlamsız bandit, ablation'lar (P3–P6), S0/S3 |
| **Mentörü eğit** | Seçili politikayı Unity içinde sıfırdan 300 oturumla eğitir; eğitim eğrisini gösterir |
| **Toplu değerlendirme** | Tüm politikaları aynı test koşullarında karşılaştırır (3 profil × 10 tohum × 30 oturum) |
| Sağ/orta tık sürükle, tekerlek, F | Kamerayı kaydır, yakınlaştır, başlangıç görünümüne dön |
| Sol tık (sahnede) | Parçayı, teknisyeni ya da robot mentörü incele; insan modunda eylemi seç |

**İnsan oyuncu modu notu:** Mentör sentetik öğrencilerle eğitildiği için insan yanıt süreleri ayrıca ölçeklenir (1 model birimi = 20 sn) ve yalnızca bu modda bir güvenlik kuralı vardır: aynı adımda 2 yanlıştan sonra en az ipucu, 3 yanlıştan sonra en az açıklama. Kural devreye girdiğinde mentör kararı panelinde öğrenilmiş kararla birlikte yazar. Deneyler kuralsız, saf politikayla yapılmıştır.

Ekran düzeni: üstte kontrol çubuğu; ortada makine sahnesi (16 parça, 3 analog gösterge, borular, teknisyen); sağda ayarlar, görev, **mentör kararı** (4 kolun puanı ve gerekçe) ve inceleme paneli; altta robot mentör ile konuşma balonu, 6 canlı KPI ve beceri tahmini grafiği. Oturum bitince özet ekranı açılır ve deneme bazında log CSV olarak kaydedilir.

---

## Game AI Connection

| Oyunlardaki rolü | Bu projedeki karşılığı |
|---|---|
| **Dinamik zorluk ayarı / adaptif yardım:** oyun, oyuncunun performansına göre kendini ayarlar (ör. ipucu sistemleri, adaptif öğretmen NPC'ler). | Mentör NPC, her denemeden önce yardım seviyesini (yok / ipucu / açıklama / doğrudan) oyuncuya göre seçer. |
| **Oyuncu modelleme:** oyuncunun becerisini ve davranışını gözlemlerden tahmin etmek. | Kategori başına **BKT** beceri tahmini + son hata oranı, tepki süresi, yardım geçmişi → 7 boyutlu bağlam vektörü. |
| **Karar verme (agent):** durumu gözle → eylem seç → eylem dünyayı değiştirir → geri bildirim al. | Durum: bağlam vektörü. Eylem: yardım seviyesi. Sonuç: teknisyenin eylemi, parça durumu, göstergeler, KPI'lar. Ödül: `r = başarı − λ·yardım/3 + κ·Δbeceri`. |
| **Keşif–sömürü dengesi:** yeni stratejileri denerken bilinen iyiyi kullanmak. | **LinUCB**: `puan_a = θ_aᵀx + α·√(xᵀA_a⁻¹x)`; ikinci terim belirsizlik (keşif) payı. `A⁻¹` Sherman–Morrison ile güncellenir. |
| **Kural tabanlı baseline:** sabit ipucu çizelgesi / davranış ağacı. | **P0**: k. yanlışta k. seviye yardım. Aynı test koşullarında karşılaştırılır. |

---

## Mimari

```
AdaptiveMentor/Assets/
├── Scripts/Core/      Yapay zeka çekirdeği (Unity'den bağımsız saf C#)
│   ├── PlayerModel.cs         oyuncu modeli: BKT + 7 özellikli bağlam vektörü
│   ├── Policies.cs            P0 sabit çizelge, S0/S3, LinUCB (+ ablation maskeleri)
│   ├── SyntheticLearner.cs    sentetik öğrenci (gizli beceri, öğrenme, bağımlılık)
│   ├── MentorSession.cs       bir oturum: mentör kararı (Plan) → eylem sonucu (Resolve), KPI, log
│   ├── Experiments.cs         oyun içi eğitim ve toplu değerlendirme
│   └── SimData.cs, MiniJson.cs  config/*.json okuma
├── Scripts/Scene/     Sahnedeki nesnelerin davranışı
│   ├── MachinePart.cs         parça durumu (normal/belirti/arıza/onarıldı), vurgulama
│   ├── Gauge.cs, Technician.cs, CameraController.cs, PartPicker.cs
├── Scripts/UI/        Arayüz panelleri (MentorPanel, KpiPanel, InfoPanel, ResultPanel, LineChart, FloatText)
├── Scripts/Game/GameManager.cs   ana döngü: düşün → yürü → uygula; buton fonksiyonları
├── Scripts/Editor/    Yalnızca editörde çalışan sahne kurulum araçları (menü: Adaptive Mentor)
├── StreamingAssets/   sim.json, scenarios.json, policies.json (oyun bunları okur)
└── Art/               Kenney karakterleri ve game-icons.net ikonları (bkz. KAYNAKLAR.md)

config/      sim.json (öğrenen, zorluk, BKT), scenarios.json (10 senaryo, 19 parça), experiment.json (protokol)
sim/         Python: simülasyon, deney koşucusu, analiz, Unity'ye aktarım
results/     deney çıktıları (CSV/JSON), tablolar ve grafikler
```

AI (Core), simülasyon/sahne (Scene) ve arayüz (UI) katmanları ayrıdır. Çekirdek Unity'ye bağımlı değildir; aynı mantık Python'da (`sim/mentor_sim.py`) da vardır ve iki uygulama aynı sonuçları verir.

---

## Deneyleri Tekrar Üretme

Python 3.10+ gerekir.

```bash
pip install -r requirements.txt
cd sim
python run_experiments.py   # doğrulama + test → results/*.csv, validation.json, policies.json, zaman_cizelgesi.csv (~10 dk)
python analiz.py            # istatistik, LaTeX tabloları, grafikler → results/tables, results/figures
python istatistik.py        # P2'nin eşleştirilmiş karşılaştırması: fark, %95 GA, Wilcoxon, Cohen d, Holm
python export_unity.py      # config + eğitilmiş ağırlıkları Unity'ye kopyalar (StreamingAssets)
```

- **Protokol** (`config/experiment.json`): eğitim tohumları 0–99 (politika başına 300 oturum), doğrulama 100–109 (`α, λ, κ` ızgara araması, ölçüt deneyden önce sabitlendi: `başarı + 2·öğrenme − 0.5·bağımlılık`), test 1000–1009 (10 tohum × 30 oturum × 3 profil × 3 zorluk, ağırlıklar donuk).
- **Ortak rastgele sayılar:** aynı (tohum, oturum, profil) için tüm politikalar aynı öğrenciyi ve aynı zar atışlarını görür.
- **İstatistik:** tohum düzeyinde ortalama ± std, %95 GA, eşleştirilmiş Wilcoxon, Cohen *d*.
- **Stres testleri:** oturum ortasında yorulan öğrenci, 3× tepki süresi gürültüsü. **Duyarlılık:** λ × κ ızgarası (yalnızca doğrulama tohumları).
- **Unity içinde tekrar:** oyundaki *Toplu değerlendirme* aynı protokolü C# ile çalıştırır ve CSV yazar (`results/unity/`).

### Sonuçlar (orta zorluk, 3 profil ortalaması, test tohumları)

| Politika | Başarı ↑ | Hata/sen. ↓ | İpucu/sen. | Bağımlılık ↓ | Öğrenme ↑ | Unity (C#) başarı |
|---|:-:|:-:|:-:|:-:|:-:|:-:|
| P0 Sabit çizelge | 0.55 | 3.66 | 3.65 | 0.12 | 0.29 | 0.57 |
| P1 Oyuncu modelsiz | 0.68 | 2.89 | 1.18 | 0.00 | 0.28 | 0.68 |
| **P2 Tam mentör** | **0.86** | **1.51** | 2.88 | 0.01 | 0.20 | **0.87** |
| P8 Bağlamsız bandit | 0.56 | 3.81 | 0.00 | 0.00 | 0.31 | 0.57 |
| S3 Hep doğrudan | 1.00 | 0.19 | 6.19 | 0.63 | 0.09 | 1.00 |

Tüm sayılar sentetik öğrencilerden elde edilmiştir; gerçek kullanıcılar için kanıt değildir. Ayrıntılı tartışma makalededir.

### Loglar

Oyun her oturumun sonunda deneme bazında bir CSV yazar (`%USERPROFILE%/AppData/LocalLow/<şirket>/AdaptiveMentor/logs/`): senaryo, adım, bağlam vektörü, 4 kolun puanı, seçilen yardım seviyesi ve ipucu metni, oyuncunun eylemi, doğru/yanlış, süre, beceri tahmini (önce/sonra), gerçek beceri, ödül. Bu loglar föyün istediği *hint-policy ve mastery zaman çizelgesi*dir.

---

## Kaynaklar, Lisanslar ve Beyan

- **Görseller:** Kenney *Toon Characters 1* (CC0) ve game-icons.net ikonları (CC BY 3.0). Dosya dosya yazar ve link listesi: [KAYNAKLAR.md](KAYNAKLAR.md).
- **Kod ve senaryolar:** bu proje için yazılmıştır. Endüstriyel senaryolar kurgusaldır; gerçek firma verisi kullanılmamıştır.
- **Yapay zeka desteği:** kodun ve metnin hazırlanmasında yapay zeka asistanından destek alınmıştır; tasarım kararları, sonuçlar ve metin yazar tarafından gözden geçirilmiştir.

**Algoritma kaynakları:** Li vd. (2010) LinUCB; Corbett & Anderson (1994) Knowledge Tracing; Koedinger & Aleven (2007) *assistance dilemma*.

---

**Fazliddin Khamdamov**
