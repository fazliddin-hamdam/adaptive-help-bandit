using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AdaptiveMentor.Core
{
    public class OptionDef { public string componentId, text; public bool correct; }

    /// <summary>Mentorun bir deneme oncesi verdigi karar ve (sentetik modda) ogrenenin sonucu.</summary>
    public class AttemptPlan
    {
        public ScenarioDef scenario;
        public StepDef step;
        public int stepIndex, stepCount, wrong, category, help;
        public double difficulty;
        public double[] x, scores, contrib;
        public List<OptionDef> options;
        public string hintText, reason;
        // sentetik ogrenen modu
        public bool synthetic, synthOk;
        public bool guard;                    // insan modunda güvenlik kuralı devreye girdi mi?
        public double synthTime, p0, trueSkill;
        public string synthChoice;
    }

    public class AttemptResult
    {
        public bool ok, stepDone, stepFailed, fixApplied, scenarioDone, scenarioSuccess, sessionDone;
        public int help;
        public string chosenId, wrongEffect;
        public double reward, deltaMastery, time;
    }

    public class ScenarioResult
    {
        public ScenarioDef def;
        public int errors, hints, attempts, steps;
        public bool success;
        public double time;
    }

    public class TimelinePoint
    {
        public int t, help, category;
        public bool ok;
        public double masteryCat, masteryMean, trueSkill;
    }

    /// <summary>Bir egitim oturumu: secilen senaryolari sirayla oynatir, her denemede mentoru calistirir,
    /// oyuncu modelini gunceller, KPI ve loglari tutar. UI'dan bagimsizdir (toplu degerlendirmede de kullanilir).</summary>
    public class MentorSession
    {
        public static readonly string[] LevelNames = { "Yardım yok", "İpucu", "Açıklayıcı ipucu", "Doğrudan yönlendirme" };

        public readonly SimConfig cfg;
        public readonly ScenarioBook book;
        public readonly HelpPolicy policy;
        public readonly DiffCfg diff;
        public readonly List<int> order;
        public readonly SyntheticLearner learner;     // null = insan oyuncu
        public readonly bool online;
        public readonly double lam, kappa;
        readonly int seed;
        readonly Random choiceRng;

        public readonly PlayerModel pm;
        public int pos, stepIdx, wrong;
        public ScenarioDef Current;
        public List<StepDef> steps;
        int scErr, scHints, scAttempts; double scTime;

        // KPI
        public int completed, successes, errors, hints, attempts, depHelp, depTot;
        public double totalTime;
        public readonly int[] helpCounts = new int[4];
        public readonly List<ScenarioResult> results = new List<ScenarioResult>();
        public readonly List<TimelinePoint> timeline = new List<TimelinePoint>();
        public readonly List<string> logRows = new List<string>();
        public AttemptPlan Pending;

        public bool Finished => pos >= order.Count;
        /// <summary>İnsan modunda en az yardım kuralı: aynı adımda 2 yanlıştan sonra en az ipucu, 3'ten sonra en az açıklama.</summary>
        public bool SafetyRule = true;
        public bool Human => learner == null;

        public MentorSession(SimConfig cfg, ScenarioBook book, HelpPolicy policy, DiffCfg diff, List<int> order,
                             SyntheticLearner learner, int seed, bool online, double lam, double kappa)
        {
            this.cfg = cfg; this.book = book; this.policy = policy; this.diff = diff; this.order = order;
            this.learner = learner; this.seed = seed; this.online = online; this.lam = lam; this.kappa = kappa;
            pm = new PlayerModel(cfg);
            choiceRng = new Random(seed * 31 + 7);
            BeginScenario();
        }

        void BeginScenario()
        {
            if (Finished) return;
            Current = book.scenarios[order[pos]];
            steps = Current.StepsFor(diff);
            stepIdx = 0; wrong = 0; scErr = 0; scHints = 0; scAttempts = 0; scTime = 0;
            if (learner != null && learner.tired && pos == 5) learner.GetTired();    // stres testi
        }

        public int Category => Math.Min(Current.index / 2, cfg.nCategories - 1);

        public double StepDifficulty(int scIndex, int st)
        {
            double v = 0.2 + 0.6 * ((scIndex * 7 + st * 3) % 10) / 9.0 + diff.shift;
            return v < 0.05 ? 0.05 : (v > 0.95 ? 0.95 : v);
        }

        /// <summary>Siradaki deneme icin mentor kararini verir (bekleyen karar varsa onu dondurur).</summary>
        public AttemptPlan Plan()
        {
            if (Finished) return null;
            if (Pending != null) return Pending;
            var step = steps[stepIdx];
            int c = Category;
            double d = StepDifficulty(Current.index, stepIdx);
            var x = pm.Context(c, d, wrong);
            int learned = policy.Act(x, wrong);           // öğrenilmiş politikanın kararı
            int h = learned;
            if (Human && SafetyRule)                       // insan modu: öğrenilmiş kararın altına inilmeyen en az yardım
            {
                int floor = wrong >= 3 ? 2 : wrong >= 2 ? 1 : 0;
                if (h < floor) h = floor;
            }
            var p = new AttemptPlan
            {
                scenario = Current, step = step, stepIndex = stepIdx, stepCount = steps.Count, wrong = wrong, category = c,
                help = h, difficulty = d, x = x,
                scores = (double[])policy.Scores?.Clone(),
                options = BuildOptions(step),
            };
            p.contrib = Contributions(h, x);
            p.hintText = HintText(step, h);
            p.reason = Reason(p);
            if (h != learned)
            {
                p.guard = true;
                p.reason = $"Güvenlik kuralı: bu adımda {wrong} yanlış → en az {LevelNames[h]}. (Öğrenilmiş karar: {LevelNames[learned]})";
            }
            if (learner != null)
            {
                learner.Attempt(c, d, diff.opts, h, out bool ok, out double t, out double p0);
                p.synthetic = true; p.synthOk = ok; p.synthTime = t; p.p0 = p0; p.trueSkill = learner.s[c];
                if (ok) p.synthChoice = step.target;
                else
                {
                    var wrongs = p.options.FindAll(o => !o.correct);
                    p.synthChoice = wrongs[choiceRng.Next(wrongs.Count)].componentId;
                }
            }
            Pending = p;
            return p;
        }

        List<OptionDef> BuildOptions(StepDef step)
        {
            var rng = new Random(seed * 7919 + Current.index * 131 + stepIdx * 17);
            var pool = book.components.FindAll(cd => cd.id != step.target);
            for (int i = pool.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var tmp = pool[i]; pool[i] = pool[j]; pool[j] = tmp; }
            var opts = new List<OptionDef> { new OptionDef { componentId = step.target, text = step.action, correct = true } };
            for (int i = 0; i < diff.opts - 1 && i < pool.Count; i++)
                opts.Add(new OptionDef { componentId = pool[i].id, text = pool[i].generic, correct = false });
            for (int i = opts.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var tmp = opts[i]; opts[i] = opts[j]; opts[j] = tmp; }
            return opts;
        }

        public string CompName(string id) => book.byId.TryGetValue(id, out var cd) ? cd.name : id;

        string HintText(StepDef step, int h)
        {
            switch (h)
            {
                case 0: return wrong == 0 ? "Seni izliyorum. Belirtilere bak ve doğru eylemi seç." : "Henüz yardım vermiyorum; bir kez daha düşün.";
                case 1: return "İpucu: " + CompName(step.target) + " bölgesine bak.";
                case 2: return "Açıklama: " + step.explain;
                default: return "Doğrudan yönlendirme: " + CompName(step.target) + " → " + step.action;
            }
        }

        /// <summary>Secilen kol ile "yardim yok" kolu arasindaki puan farkina her ozelligin katkisi.</summary>
        double[] Contributions(int h, double[] x)
        {
            var r = new double[PlayerModel.D];
            for (int i = 0; i < r.Length; i++) r[i] = double.NaN;
            var mask = policy.Mask;
            if (mask == null || mask.Length == 0) return r;
            var th = policy.Theta(h); var th0 = policy.Theta(0);
            if (th == null) return r;
            for (int i = 0; i < mask.Length; i++) r[mask[i]] = (th[i] - th0[i]) * x[mask[i]];
            return r;
        }

        string Reason(AttemptPlan p)
        {
            var ci = CultureInfo.InvariantCulture;
            if (policy.Code == "P0") return $"Sabit çizelge: bu adımdaki {p.wrong}. yanlış → seviye {p.help}. Oyuncu modeline bakılmaz.";
            if (policy.Code == "S0" || policy.Code == "S3") return $"Sınır politikası: her durumda seviye {p.help}.";
            var sb = new StringBuilder();
            sb.Append($"{LevelNames[p.help]} en yüksek puanı aldı ({p.scores[p.help].ToString("0.00", ci)}). ");
            int best = -1; double bestV = 0;
            for (int i = 1; i < p.contrib.Length; i++)
                if (!double.IsNaN(p.contrib[i]) && Math.Abs(p.contrib[i]) > Math.Abs(bestV)) { best = i; bestV = p.contrib[i]; }
            if (p.help > 0 && best > 0)
                sb.Append($"En etkili özellik: {PlayerModel.FeatureNames[best]} = {p.x[best].ToString("0.00", ci)}.");
            else if (p.help == 0)
                sb.Append($"Beceri tahmini {p.x[1].ToString("0.00", ci)}; oyuncunun kendi başına denemesi daha değerli görüldü.");
            return sb.ToString();
        }

        /// <summary>Oyuncunun eylemini uygular: oyuncu modeli, (istenirse) cevrimici ogrenme, KPI, log ve senaryo ilerlemesi.</summary>
        public AttemptResult Resolve(string chosenId, double humanTime)
        {
            var p = Pending ?? Plan();
            Pending = null;
            bool ok = p.synthetic ? p.synthOk : chosenId == p.step.target;
            double t = p.synthetic ? p.synthTime : humanTime;
            int c = p.category, h = p.help;
            double Lb = pm.L[c];
            double delta = pm.Update(c, ok, h, t);
            double reward = (ok ? 1 : 0) - lam * h / 3.0 + kappa * delta;
            if (online && policy.Learns) policy.Update(p.x, h, reward);

            attempts++; scAttempts++; totalTime += t; scTime += t; helpCounts[h]++;
            if (h >= 1) { hints++; scHints++; }
            double indep = p.synthetic ? p.p0 : Lb;               // insan modunda yardimsiz basari icin BKT tahmini
            if (indep >= 0.7) { depTot++; if (h >= 1) depHelp++; }

            timeline.Add(new TimelinePoint
            {
                t = attempts, help = h, ok = ok, category = c, masteryCat = pm.L[c], masteryMean = pm.MeanMastery(),
                trueSkill = p.synthetic ? learner.s[c] : double.NaN,
            });
            Log(p, chosenId ?? p.synthChoice, ok, t, Lb, reward);

            var r = new AttemptResult { ok = ok, help = h, chosenId = chosenId ?? p.synthChoice, reward = reward, deltaMastery = delta, time = t };
            if (ok)
            {
                r.fixApplied = p.step.fix; stepIdx++; wrong = 0; r.stepDone = true;
            }
            else
            {
                r.wrongEffect = p.step.wrong; wrong++; scErr++; errors++;
                if (wrong >= cfg.maxAttempts)                        // deneme hakki bitti: adim basarisiz sayilir
                {
                    r.stepFailed = true; r.stepDone = true; r.fixApplied = p.step.fix; stepIdx++; wrong = 0;
                }
            }
            if (stepIdx >= steps.Count)
            {
                bool success = scErr <= (int)Math.Ceiling(steps.Count / 2.0);   // hata siniri asilmadan bitirme
                completed++; if (success) successes++;
                results.Add(new ScenarioResult { def = Current, errors = scErr, hints = scHints, attempts = scAttempts, steps = steps.Count, success = success, time = scTime });
                r.scenarioDone = true; r.scenarioSuccess = success;
                pos++;
                BeginScenario();
                r.sessionDone = Finished;
            }
            return r;
        }

        // ------------------------------------------------------------------ KPI
        public double SuccessRate => completed > 0 ? successes / (double)completed : 0;
        public double Dependency => depTot > 0 ? depHelp / (double)depTot : 0;
        public double Mastery => pm.MeanMastery();
        public double TrueLearning => learner != null ? learner.MeanSkill() - learner.sStart : double.NaN;

        // ------------------------------------------------------------------ log
        public const string LogHeader =
            "deneme,senaryo_id,senaryo,adim,yanlis_sayisi,kategori,zorluk_adim,politika,x_sabit,x_beceri,x_hata,x_sure,x_yardim,x_zorluk,x_yanlis," +
            "puan0,puan1,puan2,puan3,yardim,ipucu_metni,secilen_parca,dogru,sure,beceri_tahmin_once,beceri_tahmin,gercek_beceri,odul";

        void Log(AttemptPlan p, string chosen, bool ok, double t, double Lb, double reward)
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.Append(attempts).Append(',').Append(p.scenario.id).Append(',').Append(Csv(p.scenario.title)).Append(',')
              .Append(p.stepIndex + 1).Append(',').Append(p.wrong).Append(',').Append(p.category).Append(',')
              .Append(p.difficulty.ToString("0.000", ci)).Append(',').Append(policy.Code);
            foreach (var v in p.x) sb.Append(',').Append(v.ToString("0.0000", ci));
            for (int a = 0; a < 4; a++) sb.Append(',').Append(p.scores != null ? p.scores[a].ToString("0.0000", ci) : "");
            sb.Append(',').Append(p.help).Append(',').Append(Csv(p.hintText)).Append(',').Append(chosen).Append(',').Append(ok ? 1 : 0)
              .Append(',').Append(t.ToString("0.000", ci)).Append(',').Append(Lb.ToString("0.0000", ci))
              .Append(',').Append(pm.L[p.category].ToString("0.0000", ci))
              .Append(',').Append(p.synthetic ? learner.s[p.category].ToString("0.0000", ci) : "")
              .Append(',').Append(reward.ToString("0.0000", ci));
            logRows.Add(sb.ToString());
        }

        static string Csv(string s) => "\"" + (s ?? "").Replace("\"", "'") + "\"";
    }
}
