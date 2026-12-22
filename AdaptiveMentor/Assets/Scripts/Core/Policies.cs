using System;

namespace AdaptiveMentor.Core
{
    /// <summary>Yardım politikası: bağlam vektörüne bakıp yardım seviyesi seçer
    /// (0 yardım yok, 1 ipucu, 2 açıklayıcı ipucu, 3 doğrudan yönlendirme).</summary>
    public abstract class HelpPolicy
    {
        public string Code;                       // P0, P2, ...
        public int[] Mask = new int[0];           // politikanın gördüğü özellikler (bağlam vektörünün indeksleri)
        public double[] Scores;                   // son karardaki 4 kolun puanı (yalnızca LinUCB)
        public virtual bool Learns => false;

        public abstract int Act(double[] x, int wrong);
        public virtual void Update(double[] x, int arm, double reward) { }
        public virtual double[] Theta(int arm) => null;
        public string Label => PolicyCatalog.Label(Code);
    }

    /// <summary>P0 (ana baseline): k. yanlışta k. seviye yardım. Oyuncuya hiç bakmaz.</summary>
    public class FixedPolicy : HelpPolicy
    {
        public FixedPolicy() { Code = "P0"; }
        public override int Act(double[] x, int wrong) => Math.Min(wrong, 3);
    }

    /// <summary>S0 / S3 sınır politikaları: her zaman aynı seviye.</summary>
    public class ConstPolicy : HelpPolicy
    {
        readonly int level;
        public ConstPolicy(string code, int level) { Code = code; this.level = level; }
        public override int Act(double[] x, int wrong) => level;
    }

    /// <summary>LinUCB bağlamsal bandit. Her yardım seviyesi bir "kol"dur ve kendi doğrusal modelini tutar:
    ///   puan_a = θ_a·x + α·√(xᵀ A_a⁻¹ x),   θ_a = A_a⁻¹ b_a
    /// Birinci terim beklenen ödül, ikinci terim belirsizlik (keşif) payıdır. En yüksek puanlı kol seçilir.</summary>
    public class LinUCBPolicy : HelpPolicy
    {
        public double alpha;                      // keşif katsayısı (testte 0 = açgözlü)
        readonly double[][,] Ainv = new double[4][,];
        readonly double[][] b = new double[4][];

        /// <summary>Sıfırdan başlayan politika: A = birim matris, b = 0.</summary>
        public LinUCBPolicy(string code, int[] mask, double alpha)
        {
            Code = code; Mask = mask; this.alpha = alpha; Scores = new double[4];
            int k = mask.Length;
            for (int a = 0; a < 4; a++)
            {
                Ainv[a] = new double[k, k];
                for (int i = 0; i < k; i++) Ainv[a][i, i] = 1;
                b[a] = new double[k];
            }
        }

        /// <summary>Eğitilmiş ağırlıklarla başlayan politika (Python'dan policies.json).</summary>
        public LinUCBPolicy(string code, PolicyBook.Entry e) : this(code, e.mask, e.alpha)
        {
            for (int a = 0; a < 4; a++) { Ainv[a] = (double[,])e.Ainv[a].Clone(); b[a] = (double[])e.b[a].Clone(); }
        }

        public override bool Learns => true;

        public override int Act(double[] x, int wrong)
        {
            var xm = Select(x);
            int best = 0;
            for (int a = 0; a < 4; a++)
            {
                double mean = Dot(Theta(a), xm);                                   // beklenen ödül
                double bonus = alpha * Math.Sqrt(Math.Max(Dot(xm, MatVec(Ainv[a], xm)), 0));   // belirsizlik payı
                Scores[a] = mean + bonus;
                if (Scores[a] > Scores[best]) best = a;
            }
            return best;
        }

        /// <summary>Seçilen kolu gözlenen ödülle günceller. A⁻¹ Sherman–Morrison ile güncellenir (matris tersi alınmaz).</summary>
        public override void Update(double[] x, int arm, double reward)
        {
            var xm = Select(x);
            var Ax = MatVec(Ainv[arm], xm);
            double den = 1 + Dot(xm, Ax);
            for (int i = 0; i < xm.Length; i++)
                for (int j = 0; j < xm.Length; j++)
                    Ainv[arm][i, j] -= Ax[i] * Ax[j] / den;                       // (A + x xᵀ)⁻¹
            for (int i = 0; i < xm.Length; i++) b[arm][i] += reward * xm[i];      // b ← b + r·x
        }

        public override double[] Theta(int arm) => MatVec(Ainv[arm], b[arm]);

        // ---- küçük vektör yardımcıları
        double[] Select(double[] x) { var r = new double[Mask.Length]; for (int i = 0; i < r.Length; i++) r[i] = x[Mask[i]]; return r; }
        static double Dot(double[] u, double[] v) { double s = 0; for (int i = 0; i < u.Length; i++) s += u[i] * v[i]; return s; }
        static double[] MatVec(double[,] M, double[] v)
        {
            var r = new double[v.Length];
            for (int i = 0; i < v.Length; i++) for (int j = 0; j < v.Length; j++) r[i] += M[i, j] * v[j];
            return r;
        }
    }

    /// <summary>Politika listesi, adları ve hangi özellikleri gördükleri.</summary>
    public static class PolicyCatalog
    {
        public static readonly string[] Codes = { "P2", "P0", "P1", "P8", "P3", "P4", "P5", "P6", "S0", "S3" };

        public static string Label(string code)
        {
            switch (code)
            {
                case "P0": return "P0 Sabit ipucu çizelgesi";
                case "P1": return "P1 Adaptif, oyuncu modelsiz";
                case "P2": return "P2 Tam adaptif mentör (LinUCB)";
                case "P3": return "P3 Ablation: beceri yok";
                case "P4": return "P4 Ablation: son hatalar yok";
                case "P5": return "P5 Ablation: tepki süresi yok";
                case "P6": return "P6 Ablation: yardım geçmişi yok";
                case "P8": return "P8 Bağlamsız bandit (UCB)";
                case "S0": return "S0 Hiç yardım etme";
                case "S3": return "S3 Hep doğrudan yönlendir";
                default: return code;
            }
        }

        // bağlam: 0 sabit, 1 beceri, 2 son hata, 3 tepki süresi, 4 yardım geçmişi, 5 adım zorluğu, 6 bu adımdaki yanlış
        public static int[] MaskOf(string code)
        {
            switch (code)
            {
                case "P1": return new[] { 0, 5, 6 };              // oyuncu modeli yok, yalnızca görev bağlamı
                case "P3": return new[] { 0, 2, 3, 4, 5, 6 };     // beceri çıkarıldı
                case "P4": return new[] { 0, 1, 3, 4, 5, 6 };     // son hatalar çıkarıldı
                case "P5": return new[] { 0, 1, 2, 4, 5, 6 };     // tepki süresi çıkarıldı
                case "P6": return new[] { 0, 1, 2, 3, 5, 6 };     // yardım geçmişi çıkarıldı
                case "P8": return new[] { 0 };                    // bağlamsız: yalnızca sabit terim
                default: return new[] { 0, 1, 2, 3, 4, 5, 6 };    // P2: hepsi
            }
        }

        public static bool IsLearner(string code) => code.StartsWith("P") && code != "P0";

        /// <summary>Politikayı oluşturur. Öğrenen politikalar eğitilmiş ağırlıklarla başlar (yoksa sıfırdan).</summary>
        public static HelpPolicy Create(string code, PolicyBook book, string diff)
        {
            if (code == "P0") return new FixedPolicy();
            if (code == "S0") return new ConstPolicy("S0", 0);
            if (code == "S3") return new ConstPolicy("S3", 3);
            var e = book?.Get(diff, code);
            return e != null ? new LinUCBPolicy(code, e) : new LinUCBPolicy(code, MaskOf(code), 0.2);
        }
    }
}
