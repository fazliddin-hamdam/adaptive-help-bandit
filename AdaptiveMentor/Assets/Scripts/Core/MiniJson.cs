using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AdaptiveMentor.Core
{
    /// <summary>Kucuk JSON okuyucu: nesne -> Dictionary, dizi -> List, sayi -> double.
    /// Unity'nin JsonUtility'si sozluk (profil adi -> parametre) okuyamadigi icin kullanilir.</summary>
    public static class MiniJson
    {
        public static object Parse(string s)
        {
            int i = 0;
            if (s.Length > 0 && s[0] == '﻿') i = 1;   // UTF-8 BOM
            return Value(s, ref i);
        }

        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object Value(string s, ref int i)
        {
            Ws(s, ref i);
            char c = s[i];
            if (c == '{') return Obj(s, ref i);
            if (c == '[') return Arr(s, ref i);
            if (c == '"') return Str(s, ref i);
            if (s.Substring(i).StartsWith("true")) { i += 4; return true; }
            if (s.Substring(i).StartsWith("false")) { i += 5; return false; }
            if (s.Substring(i).StartsWith("null")) { i += 4; return null; }
            return Num(s, ref i);
        }

        static Dictionary<string, object> Obj(string s, ref int i)
        {
            var d = new Dictionary<string, object>();
            i++; Ws(s, ref i);
            if (s[i] == '}') { i++; return d; }
            while (true)
            {
                Ws(s, ref i);
                string k = Str(s, ref i);
                Ws(s, ref i); i++;                // ':'
                d[k] = Value(s, ref i);
                Ws(s, ref i);
                if (s[i] == ',') { i++; continue; }
                i++; return d;                     // '}'
            }
        }

        static List<object> Arr(string s, ref int i)
        {
            var l = new List<object>();
            i++; Ws(s, ref i);
            if (s[i] == ']') { i++; return l; }
            while (true)
            {
                l.Add(Value(s, ref i));
                Ws(s, ref i);
                if (s[i] == ',') { i++; continue; }
                i++; return l;                     // ']'
            }
        }

        static string Str(string s, ref int i)
        {
            var sb = new StringBuilder();
            i++;                                   // acilis tirnagi
            while (s[i] != '"')
            {
                char c = s[i++];
                if (c != '\\') { sb.Append(c); continue; }
                char e = s[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u': sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                    default: sb.Append(e); break;
                }
            }
            i++;
            return sb.ToString();
        }

        static double Num(string s, ref int i)
        {
            int st = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Ayristirilmis JSON uzerinde kisa erisimciler.</summary>
    public static class J
    {
        public static Dictionary<string, object> O(object o) => (Dictionary<string, object>)o;
        public static List<object> A(object o) => (List<object>)o;
        public static double D(object o) => Convert.ToDouble(o, CultureInfo.InvariantCulture);
        public static int I(object o) => (int)Math.Round(D(o));
        public static string S(object o) => o == null ? "" : o.ToString();
        public static bool B(object o) => o is bool b && b;
        public static object Get(Dictionary<string, object> d, string k) => d.TryGetValue(k, out var v) ? v : null;
        public static double[] Doubles(object o) { var l = A(o); var r = new double[l.Count]; for (int k = 0; k < l.Count; k++) r[k] = D(l[k]); return r; }
    }
}
