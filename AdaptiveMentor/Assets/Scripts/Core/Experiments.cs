using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AdaptiveMentor.Core
{
    /// <summary>Oyun içinden deney: mentörü eğitme ve toplu değerlendirme.
    /// Python'daki run_experiments.py ile aynı protokol: eğitim tohumları 0-99, test tohumları 1000-1009,
    /// 3 öğrenen profili, her oturum 10 senaryo.</summary>
    public static class Experiments
    {
        public class Row
        {
            public string policy, profile;
            public int seed, episode;
            public double basari, hata, ipucu, beceri, ogrenme, bagimlilik;
        }

        /// <summary>Tek bir sentetik oturumu baştan sona oynatır (ekransız, çok hızlı).</summary>
        public static MentorSession PlayEpisode(SimConfig cfg, ScenarioBook book, HelpPolicy policy, DiffCfg diff,
                                                ProfileCfg profile, int seed, bool learn, double lam, double kappa)
        {
            var allScenarios = new List<int>();
            for (int i = 0; i < book.scenarios.Count; i++) allScenarios.Add(i);
            var learner = new SyntheticLearner(cfg, profile, seed);
            var session = new MentorSession(cfg, book, policy, diff, allScenarios, learner, seed, learn, lam, kappa);
            while (!session.Finished)
            {
                session.Plan();               // mentör yardım seviyesini seçer, sentetik öğrenen dener
                session.Resolve(null, 0);     // oyuncu modeli güncellenir; learn = true ise LinUCB de güncellenir
            }
            return session;
        }

        /// <summary>Eğitimin bir oturumu: profiller sırayla (hızlı, orta, yeni), tohum = episode % 100.</summary>
        public static MentorSession TrainEpisode(SimConfig cfg, ScenarioBook book, LinUCBPolicy policy, DiffCfg diff,
                                                 int episode, double lam, double kappa)
        {
            var profile = cfg.profiles[episode % cfg.profiles.Count];
            int seed = Seed(episode % 100, episode, episode % cfg.profiles.Count, diff.level);
            return PlayEpisode(cfg, book, policy, diff, profile, seed, true, lam, kappa);
        }

        /// <summary>Dondurulmuş politikayı test tohumlarında değerlendirir: 3 profil × nSeeds × nEp oturum.</summary>
        public static List<Row> Evaluate(SimConfig cfg, ScenarioBook book, HelpPolicy policy, DiffCfg diff, int seed0, int nSeeds, int nEp)
        {
            var rows = new List<Row>();
            for (int p = 0; p < cfg.profiles.Count; p++)
                for (int s = seed0; s < seed0 + nSeeds; s++)
                    for (int ep = 0; ep < nEp; ep++)
                    {
                        // ortak rastgele sayılar: aynı (tohum, episode, profil) için her politika aynı öğrenciyi görür
                        var ses = PlayEpisode(cfg, book, policy, diff, cfg.profiles[p], Seed(s, ep, p, diff.level), false, 0, 0);
                        rows.Add(ToRow(ses, policy.Code, cfg.profiles[p].key, s, ep));
                    }
            return rows;
        }

        public static Row ToRow(MentorSession ses, string code, string profile, int seed, int ep)
        {
            double n = Math.Max(1, ses.completed);
            return new Row
            {
                policy = code, profile = profile, seed = seed, episode = ep,
                basari = ses.SuccessRate, hata = ses.errors / n, ipucu = ses.hints / n,
                beceri = ses.Mastery, ogrenme = ses.TrueLearning, bagimlilik = ses.Dependency,
            };
        }

        static int Seed(int a, int b, int c, int d) { unchecked { return ((((17 * 31 + a) * 31 + b) * 31 + c) * 31 + d) & 0x7fffffff; } }

        // ------------------------------------------------------------------ özet ve CSV
        public static readonly string[] Metrics = { "basari", "hata", "ipucu", "beceri", "ogrenme", "bagimlilik" };

        static double Get(Row r, string k) =>
            k == "basari" ? r.basari : k == "hata" ? r.hata : k == "ipucu" ? r.ipucu : k == "beceri" ? r.beceri : k == "ogrenme" ? r.ogrenme : r.bagimlilik;

        /// <summary>Basit ortalama (eğitim eğrisi için).</summary>
        public static double Mean(List<Row> rows, string k) { double s = 0; foreach (var r in rows) s += Get(r, k); return rows.Count > 0 ? s / rows.Count : 0; }

        /// <summary>Önce her tohumun ortalaması, sonra tohumlar arası ortalama ± standart sapma (n = tohum sayısı).</summary>
        public static (double mean, double std) SeedMeanStd(List<Row> rows, string k)
        {
            var bySeed = new Dictionary<int, List<double>>();
            foreach (var r in rows) { if (!bySeed.ContainsKey(r.seed)) bySeed[r.seed] = new List<double>(); bySeed[r.seed].Add(Get(r, k)); }
            var means = new List<double>();
            foreach (var v in bySeed.Values) { double s = 0; foreach (var x in v) s += x; means.Add(s / v.Count); }
            double m = 0; foreach (var x in means) m += x; m /= Math.Max(1, means.Count);
            double sd = 0; foreach (var x in means) sd += (x - m) * (x - m);
            sd = means.Count > 1 ? Math.Sqrt(sd / (means.Count - 1)) : 0;
            return (m, sd);
        }

        public static string ToCsv(List<Row> rows, string diff)
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder("politika,profil,zorluk,seed,episode,basari,hata,ipucu,beceri_tahmin,ogrenme,bagimlilik\n");
            foreach (var r in rows)
                sb.Append(string.Join(",", r.policy, r.profile, diff, r.seed, r.episode,
                    r.basari.ToString("0.####", ci), r.hata.ToString("0.####", ci), r.ipucu.ToString("0.####", ci),
                    r.beceri.ToString("0.####", ci), r.ogrenme.ToString("0.####", ci), r.bagimlilik.ToString("0.####", ci))).Append('\n');
            return sb.ToString();
        }
    }
}
