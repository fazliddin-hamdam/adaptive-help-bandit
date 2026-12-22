using System;
using System.Collections.Generic;

namespace AdaptiveMentor.Core
{
    /// <summary>Acik oyuncu modeli: beceri kategorisi basina Bayesian Knowledge Tracing + son hata, tepki suresi,
    /// yardim gecmisi. Python'daki PlayerModel sinifinin birebir karsiligidir (sim/mentor_sim.py).</summary>
    public class PlayerModel
    {
        public static readonly string[] FeatureNames =
            { "Sabit terim", "Beceri tahmini", "Son hata oranı", "Tepki süresi", "Yardım geçmişi", "Adım zorluğu", "Bu adımdaki yanlış" };
        public const int D = 7;

        readonly double pLearn, slip, guess;
        public readonly double[] L;                  // her kategori icin "beceriyi biliyor" olasiligi
        public double err;                          // son hatalarin ustel ortalamasi
        public double rt = 0.5;                     // olceklenmis tepki suresi
        public readonly List<int> hist = new List<int>();   // son 5 yardim seviyesi

        public PlayerModel(SimConfig c)
        {
            pLearn = c.pLearn; slip = c.slip; guess = c.guess;
            L = new double[c.nCategories];
            for (int i = 0; i < L.Length; i++) L[i] = c.pInit;
        }

        /// <summary>Bir denemeden sonra Bayes guncellemesi. Beceri tahminindeki degisimi dondurur (odulde kullanilir).</summary>
        public double Update(int c, bool ok, int h, double t)
        {
            double g = Math.Min(0.9, guess + 0.2 * h);      // yardimla gelen dogru cevap daha zayif kanittir
            double Lc = L[c];
            double post = ok ? Lc * (1 - slip) / (Lc * (1 - slip) + (1 - Lc) * g)
                             : Lc * slip / (Lc * slip + (1 - Lc) * (1 - g));
            double nw = post + (1 - post) * pLearn;
            double delta = nw - Lc;
            L[c] = nw;
            err = 0.7 * err + 0.3 * (ok ? 0 : 1);
            rt = Math.Min(Math.Max(t / 1.5, 0.0), 2.0) / 2.0;
            hist.Add(h);
            if (hist.Count > 5) hist.RemoveAt(0);
            return delta;
        }

        public double HelpHistory()
        {
            if (hist.Count == 0) return 0;
            int n = 0; foreach (var h in hist) if (h >= 1) n++;
            return n / (double)hist.Count;
        }

        /// <summary>Mentore verilen 7 elemanli baglam vektoru.</summary>
        public double[] Context(int c, double d, int wrong)
            => new[] { 1.0, L[c], err, rt, HelpHistory(), d, wrong / 3.0 };

        public double MeanMastery()
        {
            double s = 0; foreach (var v in L) s += v; return s / L.Length;
        }
    }
}
