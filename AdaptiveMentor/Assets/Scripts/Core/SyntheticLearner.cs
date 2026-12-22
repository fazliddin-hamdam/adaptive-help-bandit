using System;

namespace AdaptiveMentor.Core
{
    /// <summary>Sentetik ogrenen (Python'daki Learner sinifinin karsiligi). Gizli beceri, ogrenme hizi ve yardim
    /// bagimliligi vardir; mentor bu gizli degerleri hicbir zaman gormez.</summary>
    public class SyntheticLearner
    {
        public readonly ProfileCfg profile;
        public readonly double[] s;           // gizli beceri (kategori basina)
        public readonly double sStart;
        public readonly double lr;            // ogrenme hizi
        public double dep;                    // gizli yardim bagimliligi
        public double speed;
        public readonly bool tired;
        readonly double tnoise;
        readonly Random rng;
        readonly SimConfig cfg;

        public SyntheticLearner(SimConfig cfg, ProfileCfg p, int seed, bool tired = false, double tnoise = 0.1)
        {
            this.cfg = cfg; profile = p; this.tired = tired; this.tnoise = tnoise;
            rng = new Random(seed);
            s = new double[cfg.nCategories];
            double sum = 0;
            for (int i = 0; i < s.Length; i++) { s[i] = Clamp(p.s0 + Gauss() * 0.08, 0.02, 0.98); sum += s[i]; }
            sStart = sum / s.Length;
            lr = p.lr * (0.8 + 0.4 * rng.NextDouble());
            dep = p.dep0;
            speed = 0.8 + 0.4 * rng.NextDouble();
        }

        public Random Rng => rng;

        public double PUnassisted(int c, double d, int opts)
        {
            double bse = 1.0 / (1.0 + Math.Exp(-6 * (s[c] - d)));    // beceri - zorluk farkinin sigmoid'i
            double p0 = 1.0 / opts + (1 - 1.0 / opts) * bse;          // sansla tahmin tabani
            return p0 * (1 - 0.3 * dep);                              // bagimlilik yardimsiz basariyi dusurur
        }

        /// <summary>Bir deneme: basari, sure ve yardimsiz basari olasiligi. Ogrenme ve bagimlilik burada guncellenir.</summary>
        public void Attempt(int c, double d, int opts, int h, out bool ok, out double t, out double p0)
        {
            double u = rng.NextDouble(), z = Gauss();
            p0 = PUnassisted(c, d, opts);
            double p = p0 + (1 - p0) * cfg.helpBoost[h];
            ok = u < p;
            t = (1 + 0.6 * dep) * (1 + 0.8 * (1 - p0)) * speed * (1 + tnoise * z);
            double gain = lr * (1 - s[c]) * (ok ? cfg.learnMult[h] : 0.15);   // uretken caba: az yardim = cok ogrenme
            s[c] = Math.Min(0.99, s[c] + gain);
            dep = h >= 1 ? Math.Min(1.0, dep + 0.04 * h) : Math.Max(0.0, dep - 0.03);
            t = Math.Max(t, 0.2);
        }

        public void GetTired()                                    // stres testi: oturum ortasinda dusus
        {
            for (int i = 0; i < s.Length; i++) s[i] = Clamp(s[i] - 0.15, 0.02, 0.98);
            speed *= 1.3;
        }

        public double MeanSkill() { double t = 0; foreach (var v in s) t += v; return t / s.Length; }

        double Gauss()
        {
            double u1 = 1.0 - rng.NextDouble(), u2 = rng.NextDouble();
            return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2);
        }

        static double Clamp(double v, double lo, double hi) => v < lo ? lo : (v > hi ? hi : v);
    }
}
