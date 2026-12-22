using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using AdaptiveMentor.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Oyunun ana döngüsü. Her deneme dört aşamadan geçer:
/// 1) Düşün: mentör oyuncu modeline bakıp yardım seviyesini seçer (LinUCB)
/// 2) Yürü: teknisyen seçtiği parçaya gider
/// 3) Uygula: eylem doğru/yanlış; oyuncu modeli ve KPI'lar güncellenir
/// 4) Sıradaki denemeye geç. İnsan modunda 1'den sonra oyuncunun tıklaması beklenir.</summary>
public class GameManager : MonoBehaviour
{
    public static readonly string[] LearnerNames = { "Hızlı öğrenen", "Orta", "Yeni başlayan", "Orta (yorulan, stres testi)", "Ben oynuyorum (insan)" };
    public const float TimeScale = 8f;        // sentetik öğrenci: modeldeki 1 zaman birimi = 8 saniye
    public const float HumanTimeScale = 20f;  // insan oyuncu: okuma ve düşünme payıyla 1 birim = 20 saniye

    /// <summary>Modelin zaman birimini saniyeye çevirir (insan ve sentetik öğrenci farklı ölçeklenir).</summary>
    public static float SecondsPerUnit(bool human) => human ? HumanTimeScale : TimeScale;

    [Header("Ayarlar (arayüzdeki menülerden de değişir)")]
    public int scenario = -1;              // -1 = tüm senaryolar, 0..9 = tek senaryo
    public int difficulty = 1;             // 0 düşük, 1 orta, 2 yüksek
    public int learner = 1;                // LearnerNames sırası
    public int policyIndex = 0;            // PolicyCatalog.Codes sırası (0 = P2)
    public bool onlineLearning;
    public int seed = 1000;
    public float speed = 1;

    [Header("Arayüz")]
    public MentorPanel mentorPanel;
    public KpiPanel kpiPanel;
    public InfoPanel infoPanel;
    public ResultPanel resultPanel;
    public TMP_Text statusText, pauseButtonText;
    public TMP_Dropdown scenarioMenu, difficultyMenu, learnerMenu, policyMenu;
    public Toggle onlineToggle;

    // yüklenen yapılandırma
    SimConfig cfg;
    ScenarioBook book;
    PolicyBook trainedWeights;
    readonly Dictionary<string, LinUCBPolicy> unityTrained = new Dictionary<string, LinUCBPolicy>();

    // sahnedeki nesneler
    readonly Dictionary<string, MachinePart> parts = new Dictionary<string, MachinePart>();
    readonly Dictionary<string, Gauge> gauges = new Dictionary<string, Gauge>();
    Technician technician;

    // oturum durumu
    enum Phase { Ready, Think, Walk, Act, WaitHuman, Finished }
    Phase phase;
    MentorSession session;
    HelpPolicy policy;
    AttemptPlan plan;
    AttemptResult lastResult;
    string chosen, lastChosen, selection = "tech";
    bool started, paused, busy;
    float timer, humanTime, uiTimer;
    int shownScenario = -1;

    string Diff => cfg.diffs[difficulty].key;

    // ================================================================== başlangıç
    void Start()
    {
        cfg = SimConfig.FromJson(Read("sim.json"));
        book = ScenarioBook.FromJson(Read("scenarios.json"));
        trainedWeights = PolicyBook.FromJson(Read("policies.json"));

        foreach (var p in FindObjectsByType<MachinePart>(FindObjectsSortMode.None)) parts[p.partId] = p;
        foreach (var g in FindObjectsByType<Gauge>(FindObjectsSortMode.None)) gauges[g.GetComponent<MachinePart>().partId] = g;
        technician = FindAnyObjectByType<Technician>();
        MachinePart.Clicked += OnPartClicked;
        Technician.Clicked += () => selection = "tech";

        FillMenus();
        NewSession();
    }

    void OnDestroy() { MachinePart.Clicked -= OnPartClicked; }

    static string Read(string file) => File.ReadAllText(Path.Combine(Application.streamingAssetsPath, file), Encoding.UTF8);

    void FillMenus()
    {
        var names = new List<string> { "Tüm senaryolar (1-10)" };
        foreach (var s in book.scenarios) names.Add($"{s.index + 1}. {s.title}");
        Fill(scenarioMenu, names, scenario + 1);
        Fill(difficultyMenu, new List<string> { "Düşük (4 adım)", "Orta (6 adım)", "Yüksek (8 adım)" }, difficulty);
        Fill(learnerMenu, new List<string>(LearnerNames), learner);
        var pols = new List<string>();
        foreach (var c in PolicyCatalog.Codes) pols.Add(PolicyCatalog.Label(c));
        Fill(policyMenu, pols, policyIndex);
        onlineToggle.SetIsOnWithoutNotify(onlineLearning);
    }

    static void Fill(TMP_Dropdown menu, List<string> options, int value)
    {
        menu.ClearOptions(); menu.AddOptions(options); menu.SetValueWithoutNotify(value);
    }

    // ================================================================== oturum
    void NewSession()
    {
        StopAllCoroutines(); busy = false;
        string code = PolicyCatalog.Codes[policyIndex];
        policy = CreatePolicy(code);
        SyntheticLearner synth = null;
        if (learner < 4) synth = new SyntheticLearner(cfg, cfg.profiles[learner == 3 ? 1 : learner], seed * 1000 + 17, learner == 3);
        var order = new List<int>();
        if (scenario < 0) for (int i = 0; i < book.scenarios.Count; i++) order.Add(i);
        else order.Add(scenario);
        var hp = Hyper(code);
        session = new MentorSession(cfg, book, policy, cfg.diffs[difficulty], order, synth, seed, onlineLearning, hp.lam, hp.kappa);

        phase = Phase.Ready; started = false; paused = false;
        plan = null; lastResult = null; chosen = lastChosen = null;
        ShowScenario(session.Current);
        mentorPanel.Clear(policy);
        kpiPanel.ShowChart(session);
        resultPanel.Hide();
        Log($"Oturum hazır: {policy.Label} · {LearnerNames[learner]} · zorluk {Diff}");
    }

    HelpPolicy CreatePolicy(string code) =>
        unityTrained.TryGetValue(code + "/" + Diff, out var p) ? p : PolicyCatalog.Create(code, trainedWeights, Diff);

    PolicyBook.Hyper Hyper(string code) =>
        trainedWeights.hyper.TryGetValue(code, out var h) ? h : new PolicyBook.Hyper { alpha = 0.2, lam = 0.6, kappa = 1.0 };

    // ================================================================== her kare
    void Update()
    {
        HandleKeys();
        bool running = started && !paused && phase != Phase.Finished;
        technician.speedMultiplier = running ? speed : 0;
        if (running)
        {
            if (phase == Phase.WaitHuman) humanTime += Time.deltaTime;
            Advance(Time.deltaTime * speed);
        }
        uiTimer -= Time.deltaTime;
        if (uiTimer <= 0) { uiTimer = 0.1f; RefreshUI(); }
    }

    /// <summary>Durum makinesi: bir denemenin aşamaları.</summary>
    void Advance(float dt)
    {
        switch (phase)
        {
            case Phase.Ready:                                     // 1) mentör karar verir
                if (session.Finished) { Finish(); return; }
                plan = session.Plan();
                OnDecision();
                chosen = null;
                if (session.Human) { phase = Phase.WaitHuman; humanTime = 0; }
                else { phase = Phase.Think; timer = 0.6f + 0.9f * (float)plan.synthTime; }
                break;
            case Phase.Think:                                     // sentetik öğrenci düşünür, sonra yürür
                timer -= dt;
                if (timer <= 0) { chosen = plan.synthChoice; WalkTo(chosen); phase = Phase.Walk; }
                break;
            case Phase.Walk:                                      // 2) teknisyen parçaya gider
                if (!technician.IsMoving) { Apply(); phase = Phase.Act; timer = 0.9f; }
                break;
            case Phase.Act:                                       // 3) sonucu göster, 4) sıradaki deneme
                timer -= dt;
                if (timer <= 0) phase = session.Finished ? Phase.Finished : Phase.Ready;
                if (phase == Phase.Finished) Finish();
                break;
        }
    }

    void WalkTo(string partId)
    {
        float x = parts[partId].transform.position.x;
        technician.WalkTo(Mathf.Clamp(x, -9f, 8.5f));
    }

    /// <summary>Mentör kararı verildiğinde: senaryo değiştiyse sahneyi kur, ipucunu göster.</summary>
    void OnDecision()
    {
        if (plan.scenario.index != shownScenario) ShowScenario(plan.scenario);
        if (plan.step.fix && parts.TryGetValue(plan.scenario.fault, out var f)) f.state = MachinePart.State.Fault;   // teşhis: arıza görünür olur
        foreach (var p in parts.Values) p.hinted = false;
        if (plan.help >= 1) parts[plan.step.target].hinted = true;                  // seviye 1+ : hedef parça parlar
        mentorPanel.ShowDecision(plan, policy);
        Log($"Mentör → seviye {plan.help} ({MentorSession.LevelNames[plan.help]}) · adım {plan.stepIndex + 1}, {plan.wrong} yanlış");
    }

    /// <summary>Teknisyen parçaya ulaşınca eylemi uygular.</summary>
    void Apply()
    {
        var p = plan;
        var r = session.Resolve(session.Human ? chosen : null, humanTime / HumanTimeScale);
        lastResult = r; lastChosen = r.chosenId;
        foreach (var part in parts.Values) part.hinted = false;
        technician.Act();

        var where = parts[r.chosenId].transform.position + Vector3.up * 1.2f;
        FloatText.Spawn(where, r.ok ? "DOĞRU" : "YANLIŞ", r.ok ? Palette.Repaired : Palette.Fault);
        if (!r.ok) WrongEffect(r.wrongEffect, where + Vector3.up * 0.6f);
        var opt = p.options.Find(o => o.componentId == r.chosenId);
        Log($"{session.CompName(r.chosenId)}: {(opt != null ? opt.text : "-")} → {(r.ok ? "DOĞRU" : "YANLIŞ")}");

        if (r.stepFailed) Log("Deneme hakkı bitti; mentör adımı birlikte tamamladı.");
        if (r.fixApplied) RepairScenario(p.scenario);
        if (r.scenarioDone)
        {
            Log($"Senaryo bitti: {(r.scenarioSuccess ? "BAŞARILI" : "BAŞARISIZ")}");
            if (r.scenarioSuccess) { technician.Cheer(); mentorPanel.Cheer(); }
        }
        kpiPanel.ShowChart(session);
    }

    /// <summary>Yanlış eylemin görünür sonucu.</summary>
    void WrongEffect(string effect, Vector3 where)
    {
        switch (effect)
        {
            case "isinma": gauges["g_sicaklik"].target += 7; FloatText.Spawn(where, "Yağ ısındı", Palette.Warning, 2.6f); break;
            case "basinc": gauges["g_basinc"].target += 40; FloatText.Spawn(where, "Basınç darbesi", Palette.Warning, 2.6f); break;
            case "durma":  gauges["g_akim"].target = 0;     FloatText.Spawn(where, "Makine durdu", Palette.Fault, 2.6f); break;
            default:       FloatText.Spawn(where, "Alarm!", Palette.Fault, 2.6f); break;
        }
    }

    /// <summary>Senaryo başında: belirtiler sarı, göstergeler arızalı değerde. Kök neden gizli.</summary>
    void ShowScenario(ScenarioDef s)
    {
        shownScenario = s.index;
        foreach (var p in parts.Values) { p.state = MachinePart.State.Normal; p.hinted = false; }
        foreach (var id in s.symptoms) if (parts.TryGetValue(id, out var p)) p.state = MachinePart.State.Warning;
        gauges["g_basinc"].target = (float)s.basinc;
        gauges["g_sicaklik"].target = (float)s.sicaklik;
        gauges["g_akim"].target = (float)s.akim;
        if (started) Log($"Senaryo başladı: {s.title} (alarm: {s.alarm})");
    }

    /// <summary>Onarım adımı başarılı: arızalı parça yeşil, göstergeler normale döner.</summary>
    void RepairScenario(ScenarioDef s)
    {
        if (parts.TryGetValue(s.fault, out var f)) f.state = MachinePart.State.Repaired;
        foreach (var id in s.symptoms) if (parts.TryGetValue(id, out var p) && p.state == MachinePart.State.Warning) p.state = MachinePart.State.Normal;
        gauges["g_basinc"].target = (float)book.normBasinc;
        gauges["g_sicaklik"].target = (float)book.normSicaklik;
        gauges["g_akim"].target = (float)book.normAkim;
        Log("Arıza giderildi; makine normale döndü.");
    }

    void Finish()
    {
        phase = Phase.Finished;
        string path = SaveLog();
        RefreshUI();
        resultPanel.Show("OTURUM ÖZETİ", Summary(), "Deneme bazında mentör kararları kaydedildi:\n" + path);
    }

    // ================================================================== arayüz butonları
    public void OnStart() { if (phase == Phase.Finished) NewSession(); started = true; paused = false; }
    public void OnPause() { if (started) paused = !paused; }
    public void OnReset() { NewSession(); }
    public void OnStep()
    {
        if (phase == Phase.Finished || busy) return;
        started = true; paused = true;
        for (int i = 0; i < 6 && phase != Phase.WaitHuman && phase != Phase.Finished; i++)   // bir denemeyi hemen bitir
        {
            var before = phase;
            if (phase == Phase.Walk) technician.Snap();
            Advance(100f);
            if (before == Phase.Act) break;
        }
    }
    public void SetSpeed(int s) { speed = s; }
    public void SetScenario(int i) { scenario = i - 1; NewSession(); }
    public void SetDifficulty(int i) { difficulty = i; NewSession(); }
    public void SetLearner(int i) { learner = i; NewSession(); }
    public void SetPolicy(int i) { policyIndex = i; NewSession(); }
    public void SetOnline(bool on) { onlineLearning = on; NewSession(); }

    /// <summary>İnsan modunda seçenek butonu.</summary>
    public void OnOption(int i)
    {
        if (plan != null && i < plan.options.Count) HumanChoose(plan.options[i].componentId);
    }

    void OnPartClicked(MachinePart p)
    {
        selection = p.partId;
        HumanChoose(p.partId);
    }

    void HumanChoose(string partId)
    {
        if (phase != Phase.WaitHuman || paused || !session.Human) return;
        chosen = partId;
        WalkTo(partId);
        phase = Phase.Walk;
    }

    public void SelectMentor() { selection = "mentor"; }
    public void CloseResult() { resultPanel.Hide(); }
    public void OpenLogFolder() { Application.OpenURL("file:///" + LogDir().Replace("\\", "/")); }
    public void Quit() { Application.Quit(); }

    void HandleKeys()
    {
        if (Input.GetKeyDown(KeyCode.Space)) { if (!started || phase == Phase.Finished) OnStart(); else OnPause(); }
        if (Input.GetKeyDown(KeyCode.N)) OnStep();
        if (Input.GetKeyDown(KeyCode.R)) OnReset();
        if (Input.GetKeyDown(KeyCode.Alpha1)) SetSpeed(1);
        if (Input.GetKeyDown(KeyCode.Alpha2)) SetSpeed(2);
        if (Input.GetKeyDown(KeyCode.Alpha3)) SetSpeed(4);
        if (Input.GetKeyDown(KeyCode.Alpha4)) SetSpeed(8);
        if (Input.GetKeyDown(KeyCode.Escape)) Quit();
    }

    // ================================================================== arayüzü yenile
    void RefreshUI()
    {
        string state = busy ? "HESAPLANIYOR" : phase == Phase.Finished ? "BİTTİ" : !started ? "HAZIR" : paused ? "DURAKLATILDI" : "ÇALIŞIYOR";
        statusText.text = $"{state}  ·  hız {speed:0}x  ·  {(session.Human ? "insan oyuncu" : "sentetik öğrenci")}";
        pauseButtonText.text = paused ? "Devam" : "Duraklat";
        kpiPanel.Show(session);
        infoPanel.ShowTask(session, plan, phase == Phase.WaitHuman, lastResult, lastChosen);
        ShowInspection();
    }

    void ShowInspection()
    {
        var ci = CultureInfo.InvariantCulture;
        int c = session.Finished ? 0 : session.Category;
        if (selection == "mentor")
        {
            var hp = Hyper(policy.Code);
            infoPanel.ShowInspect("AI Mentör · " + policy.Code,
                policy.Learns
                    ? $"LinUCB, 4 kol · özellikler: {policy.Mask.Length}/7\nλ = {hp.lam.ToString("0.0", ci)}, κ = {hp.kappa.ToString("0.0", ci)} · çevrimiçi öğrenme {(onlineLearning ? "AÇIK" : "KAPALI")}\n" +
                      (unityTrained.ContainsKey(policy.Code + "/" + Diff) ? "Ağırlıklar Unity'de eğitildi." : "Ağırlıklar Python'da eğitildi (policies.json).")
                    : "Kural tabanlı politika; öğrenmez.");
            return;
        }
        if (selection != "tech" && parts.TryGetValue(selection, out var part))
        {
            string st = part.state == MachinePart.State.Fault ? "ARIZA" : part.state == MachinePart.State.Warning ? "BELİRTİ" : part.state == MachinePart.State.Repaired ? "ONARILDI" : "normal";
            var def = book.byId[part.partId];
            infoPanel.ShowInspect(def.name + " · " + st, def.desc + (part.hinted ? "\n<color=#4fd1e8>Mentör bu parçayı gösteriyor.</color>" : ""));
            return;
        }
        string target = chosen != null ? session.CompName(chosen) : "-";
        string hidden = session.Human ? "" :
            $"\n<color=#9aa4b0>Gizli (mentör göremez): gerçek beceri {session.learner.s[c].ToString("0.00", ci)}, bağımlılık {session.learner.dep.ToString("0.00", ci)}</color>";
        infoPanel.ShowInspect("Teknisyen · " + LearnerNames[learner],
            $"Hedef: {target}\nMentörün tahmini (BKT): beceri {session.pm.L[c].ToString("0.00", ci)} · son hata {session.pm.err.ToString("0.00", ci)} · yardım geçmişi {session.pm.HelpHistory().ToString("0.00", ci)}" + hidden);
    }

    static void Log(string s) { Debug.Log("[Mentör] " + s); }   // Console'da olay günlüğü

    // ================================================================== özet ve kayıt
    string Summary()
    {
        var ci = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.Append($"Politika: <b>{policy.Label}</b> · Öğrenen: {LearnerNames[learner]} · Zorluk: {Diff}\n\n");
        sb.Append($"Görev başarısı <b>%{(session.SuccessRate * 100):0}</b>   Süre <b>{(session.totalTime * SecondsPerUnit(session.Human)).ToString("0", ci)} sn</b>   Hata <b>{session.errors}</b>   İpucu <b>{session.hints}</b>   Ustalık <b>{session.Mastery.ToString("0.00", ci)}</b>   Bağımlılık <b>%{(session.Dependency * 100):0}</b>\n\n");
        sb.Append("<b>Senaryo<pos=55%>Sonuç<pos=72%>Hata<pos=84%>İpucu</b>\n");
        foreach (var r in session.results)
            sb.Append($"{r.def.index + 1}. {r.def.title}<pos=55%>{(r.success ? "<color=#38c172>Başarılı</color>" : "<color=#e5484d>Başarısız</color>")}<pos=72%>{r.errors}<pos=84%>{r.hints}\n");
        sb.Append("\n<b>Yardım dağılımı:</b> ");
        for (int a = 0; a < 4; a++) sb.Append($"{MentorSession.LevelNames[a]} {session.helpCounts[a]}   ");
        return sb.ToString();
    }

    static string LogDir()
    {
        var dir = Path.Combine(Application.persistentDataPath, "logs");
        Directory.CreateDirectory(dir);
        return dir;
    }

    string SaveLog()
    {
        var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        var path = Path.Combine(LogDir(), $"oturum_{stamp}_{policy.Code}_{Diff}.csv");
        var sb = new StringBuilder(MentorSession.LogHeader).Append('\n');
        foreach (var row in session.logRows) sb.Append(row).Append('\n');
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        return path;
    }

    // ================================================================== eğitim ve toplu değerlendirme
    /// <summary>Seçili politikayı Unity içinde sıfırdan 300 oturumla eğitir (Python'daki eğitimle aynı protokol).</summary>
    public void OnTrain()
    {
        if (busy || !PolicyCatalog.IsLearner(policy.Code)) return;
        StartCoroutine(Train());
    }

    IEnumerator Train()
    {
        busy = true; paused = true;
        string code = policy.Code;
        var hp = Hyper(code);
        var pol = new LinUCBPolicy(code, PolicyCatalog.MaskOf(code), hp.alpha);     // A = I, b = 0
        var sb = new StringBuilder("<b>Oturumlar<pos=30%>Başarı<pos=48%>Hata/sen.<pos=66%>İpucu/sen.<pos=84%>Ustalık</b>\n");
        var chunk = new List<Experiments.Row>();
        for (int ep = 0; ep < 300; ep++)
        {
            chunk.Add(Experiments.ToRow(Experiments.TrainEpisode(cfg, book, pol, cfg.diffs[difficulty], ep, hp.lam, hp.kappa), code, "", 0, ep));
            if ((ep + 1) % 30 != 0) continue;
            sb.Append($"{ep - 28}-{ep + 1}<pos=30%>{F(Experiments.Mean(chunk, "basari"))}<pos=48%>{F(Experiments.Mean(chunk, "hata"), "0.0")}<pos=66%>{F(Experiments.Mean(chunk, "ipucu"), "0.0")}<pos=84%>{F(Experiments.Mean(chunk, "beceri"))}\n");
            chunk.Clear();
            resultPanel.Show("MENTÖR EĞİTİMİ (Unity içinde, sıfırdan)", sb.ToString(), $"Eğitiliyor: {ep + 1}/300 oturum");
            yield return null;
        }
        pol.alpha = 0;                                                                  // test: keşif kapalı
        unityTrained[code + "/" + Diff] = pol;
        busy = false;
        NewSession();
        resultPanel.Show("MENTÖR EĞİTİMİ (Unity içinde, sıfırdan)", sb.ToString(),
            "Eğitim bitti. Mentör artık bu ağırlıkları kullanıyor. Test için 'Toplu değerlendirme'.");
    }

    /// <summary>Tüm politikaları aynı test koşullarında karşılaştırır: 3 profil × 10 tohum × 30 oturum.</summary>
    public void OnBatch()
    {
        if (busy) return;
        StartCoroutine(Batch());
    }

    IEnumerator Batch()
    {
        busy = true; paused = true;
        var all = new List<Experiments.Row>();
        var sb = new StringBuilder("<b>Politika<pos=40%>Başarı<pos=55%>Hata/sen.<pos=70%>İpucu/sen.<pos=85%>Bağımlılık</b>\n");
        foreach (var code in PolicyCatalog.Codes)
        {
            resultPanel.Show("TOPLU DEĞERLENDİRME", sb.ToString(), "Hesaplanıyor: " + PolicyCatalog.Label(code));
            yield return null;
            var rows = Experiments.Evaluate(cfg, book, CreatePolicy(code), cfg.diffs[difficulty], 1000, 10, 30);
            all.AddRange(rows);
            sb.Append($"{PolicyCatalog.Label(code)}<pos=40%>{MS(rows, "basari", "0.00")}<pos=55%>{MS(rows, "hata", "0.0")}<pos=70%>{MS(rows, "ipucu", "0.0")}<pos=85%>{MS(rows, "bagimlilik", "0.00")}\n");
        }
        string path = Path.Combine(LogDir(), $"unity_toplu_{Diff}_{DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)}.csv");
        File.WriteAllText(path, Experiments.ToCsv(all, Diff), Encoding.UTF8);
        busy = false;
        resultPanel.Show("TOPLU DEĞERLENDİRME", sb.ToString(),
            $"Zorluk {Diff} · 3 profil × 10 test tohumu × 30 oturum · ortalama ± std (n = 10 tohum)\nCSV: {path}");
    }

    static string F(double v, string fmt = "0.00") => v.ToString(fmt, CultureInfo.InvariantCulture);
    static string MS(List<Experiments.Row> rows, string k, string fmt) { var (m, s) = Experiments.SeedMeanStd(rows, k); return F(m, fmt) + " ± " + F(s, fmt); }
}
