using System;
using System.Collections.Generic;

namespace AdaptiveMentor.Core
{
    public class ProfileCfg { public string key; public double s0, lr, dep0; }
    public class DiffCfg { public string key; public int level, steps, opts; public double shift; }

    /// <summary>config/sim.json: Python simulasyonuyla ortak sabitler.</summary>
    public class SimConfig
    {
        public int nCategories, nScenarios, maxAttempts;
        public double[] helpBoost, learnMult;
        public List<ProfileCfg> profiles = new List<ProfileCfg>();
        public List<DiffCfg> diffs = new List<DiffCfg>();
        public double pInit, pLearn, slip, guess;

        public static SimConfig FromJson(string text)
        {
            var d = J.O(MiniJson.Parse(text));
            var c = new SimConfig
            {
                nCategories = J.I(d["n_categories"]),
                nScenarios = J.I(d["n_scenarios"]),
                maxAttempts = J.I(d["max_attempts"]),
                helpBoost = J.Doubles(d["help_boost"]),
                learnMult = J.Doubles(d["learn_mult"]),
            };
            foreach (var kv in J.O(d["profiles"]))
            {
                var p = J.O(kv.Value);
                c.profiles.Add(new ProfileCfg { key = kv.Key, s0 = J.D(p["s0"]), lr = J.D(p["lr"]), dep0 = J.D(p["dep0"]) });
            }
            int lvl = 0;
            foreach (var kv in J.O(d["difficulties"]))
            {
                var p = J.O(kv.Value);
                c.diffs.Add(new DiffCfg { key = kv.Key, level = lvl++, steps = J.I(p["steps"]), opts = J.I(p["opts"]), shift = J.D(p["shift"]) });
            }
            var b = J.O(d["bkt"]);
            c.pInit = J.D(b["p_init"]); c.pLearn = J.D(b["p_learn"]); c.slip = J.D(b["slip"]); c.guess = J.D(b["guess"]);
            return c;
        }

        public ProfileCfg Profile(string key) => profiles.Find(p => p.key == key);
        public DiffCfg Diff(string key) => diffs.Find(p => p.key == key);
    }

    public class ComponentDef
    {
        public string id, name, shortLabel, category, kind, generic, desc;
        public float x, y, w, h;
    }

    public class StepDef
    {
        public string target, action, explain, wrong;
        public int minLevel;
        public bool fix;
    }

    public class ScenarioDef
    {
        public int index;
        public string id, title, category, alarm, objective, fault;
        public List<string> symptoms = new List<string>();
        public double basinc, sicaklik, akim;
        public bool running;
        public List<StepDef> steps = new List<StepDef>();

        /// <summary>Zorluk seviyesine gore gorunen adimlar (dusuk 4, orta 6, yuksek 8).</summary>
        public List<StepDef> StepsFor(DiffCfg diff)
        {
            var r = steps.FindAll(s => s.minLevel <= diff.level);
            if (r.Count > diff.steps) r = r.GetRange(0, diff.steps);
            return r;
        }
    }

    /// <summary>config/scenarios.json: makine parcalari ve 10 senaryo.</summary>
    public class ScenarioBook
    {
        public List<ComponentDef> components = new List<ComponentDef>();
        public Dictionary<string, ComponentDef> byId = new Dictionary<string, ComponentDef>();
        public List<ScenarioDef> scenarios = new List<ScenarioDef>();
        public double normBasinc, normSicaklik, normAkim;

        public static ScenarioBook FromJson(string text)
        {
            var d = J.O(MiniJson.Parse(text));
            var book = new ScenarioBook();
            var ng = J.O(d["normal_gauges"]);
            book.normBasinc = J.D(ng["basinc"]); book.normSicaklik = J.D(ng["sicaklik"]); book.normAkim = J.D(ng["akim"]);
            foreach (var o in J.A(d["components"]))
            {
                var c = J.O(o);
                var cd = new ComponentDef
                {
                    id = J.S(c["id"]), name = J.S(c["name"]), shortLabel = J.S(c["short"]), category = J.S(c["cat"]),
                    kind = J.S(c["kind"]), generic = J.S(c["generic"]), desc = J.S(c["desc"]),
                    x = (float)J.D(c["x"]), y = (float)J.D(c["y"]), w = (float)J.D(c["w"]), h = (float)J.D(c["h"]),
                };
                book.components.Add(cd); book.byId[cd.id] = cd;
            }
            int idx = 0;
            foreach (var o in J.A(d["scenarios"]))
            {
                var s = J.O(o);
                var g = J.O(s["gauges"]);
                var sd = new ScenarioDef
                {
                    index = idx++, id = J.S(s["id"]), title = J.S(s["title"]), category = J.S(s["cat"]), alarm = J.S(s["alarm"]),
                    objective = J.S(s["objective"]), fault = J.S(s["fault"]), running = J.B(s["running"]),
                    basinc = J.D(g["basinc"]), sicaklik = J.D(g["sicaklik"]), akim = J.D(g["akim"]),
                };
                foreach (var x in J.A(s["symptoms"])) sd.symptoms.Add(J.S(x));
                foreach (var x in J.A(s["steps"]))
                {
                    var st = J.O(x);
                    sd.steps.Add(new StepDef
                    {
                        target = J.S(st["t"]), action = J.S(st["a"]), explain = J.S(st["e"]), wrong = J.S(st["w"]),
                        minLevel = J.I(st["m"]), fix = J.B(J.Get(st, "f")),
                    });
                }
                book.scenarios.Add(sd);
            }
            return book;
        }

        public static string CategoryLabel(string cat)
        {
            switch (cat)
            {
                case "hidrolik": return "Hidrolik";
                case "mekanik": return "Mekanik";
                case "sensor": return "Sensör";
                case "elektrik": return "Elektrik";
                case "guvenlik": return "Güvenlik";
                case "olcum": return "Ölçüm";
                default: return cat;
            }
        }
    }

    /// <summary>results/policies.json: Python'da egitilip dondurulmus politika agirliklari.</summary>
    public class PolicyBook
    {
        public class Entry { public string type; public int[] mask; public double alpha; public double[][,] Ainv; public double[][] b; }
        public class Hyper { public double alpha, lam, kappa; }

        public Dictionary<string, Dictionary<string, Entry>> byDiff = new Dictionary<string, Dictionary<string, Entry>>();
        public Dictionary<string, Hyper> hyper = new Dictionary<string, Hyper>();

        public static PolicyBook FromJson(string text)
        {
            var d = J.O(MiniJson.Parse(text));
            var pb = new PolicyBook();
            foreach (var kv in J.O(d["hiperparametre"]))
            {
                var h = J.O(kv.Value);
                pb.hyper[kv.Key] = new Hyper { alpha = J.D(h["alpha"]), lam = J.D(h["lam"]), kappa = J.D(h["kappa"]) };
            }
            foreach (var dk in J.O(d["politikalar"]))
            {
                var map = new Dictionary<string, Entry>();
                foreach (var pk in J.O(dk.Value))
                {
                    if (pk.Value == null) continue;
                    var p = J.O(pk.Value);
                    var maskD = J.Doubles(p["mask"]);
                    var mask = new int[maskD.Length];
                    for (int i = 0; i < mask.Length; i++) mask[i] = (int)maskD[i];
                    int k = mask.Length;
                    var e = new Entry { type = J.S(p["tip"]), mask = mask, alpha = J.D(p["alpha"]), Ainv = new double[4][,], b = new double[4][] };
                    var As = J.A(p["Ainv"]); var bs = J.A(p["b"]);
                    for (int a = 0; a < 4; a++)
                    {
                        var M = new double[k, k];
                        var rows = J.A(As[a]);
                        for (int i = 0; i < k; i++) { var row = J.Doubles(rows[i]); for (int j = 0; j < k; j++) M[i, j] = row[j]; }
                        e.Ainv[a] = M;
                        e.b[a] = J.Doubles(bs[a]);
                    }
                    map[pk.Key] = e;
                }
                pb.byDiff[dk.Key] = map;
            }
            return pb;
        }

        public Entry Get(string diff, string code)
        {
            if (byDiff.TryGetValue(diff, out var m) && m.TryGetValue(code, out var e)) return e;
            return null;
        }
    }
}
