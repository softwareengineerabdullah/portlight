using System;
using System.Collections.Generic;

namespace Portlight
{
    /// Kaptan Seyir Defteri (M6 §1): koleksiyon albümü. Girişler ilk görülünce mühürlenir; sayfa tamamlanınca kalıcı küçük bonus.
    /// Kaptanlar ve şehirler kayıttan türetilir; gemiler, kargo ve olaylar MetaVerisi.defter listesinde tutulur. Franchise'da kalır.
    public static class Defter
    {
        public enum Sayfa { Gemi = 0, Kargo = 1, Kaptan = 2, Sehir = 3, Olay = 4 }
        public static readonly string[] Renkler = { "petrol", "lacivert", "terra", "komur", "adacayi", "beyaz" };
        public static readonly string[] Konteynerler = { "Konteyner", "Konteyner40", "KonteynerSogutmali", "KonteynerTank" };
        public static readonly string[] OzelKargo = { "vip", "sog", "teh", "acele" };
        public const double SayfaBonus = 0.05, TamBonus = 0.10;
        public const long AjanSure = 30 * 60; public const int AjanElmas = 30;

        public static string Gemi(int sinif, string renk) => $"g.{sinif}.{renk}";
        public static string Kont(string tip) => "k." + tip;
        public static string Olay(OlayYoneticisi.Tur t) => "o." + (int)t;

        public static List<string> Girisler(Sayfa s)
        {
            var l = new List<string>();
            switch (s)
            {
                case Sayfa.Gemi: for (int c = 0; c < 4; c++) foreach (var r in Renkler) l.Add(Gemi(c, r)); break;
                case Sayfa.Kargo: foreach (var k in Konteynerler) l.Add(Kont(k)); foreach (var k in OzelKargo) l.Add(Kont(k)); break;
                case Sayfa.Kaptan: for (int i = 0; i < MetaServisi.Kaptanlar.Length; i++) l.Add("c." + i); break;
                case Sayfa.Sehir: for (int i = 0; i < MetaServisi.Sehirler.Length; i++) l.Add("s." + i); break;
                default: for (int t = 1; t <= 9; t++) l.Add("o." + t); break;
            }
            return l;
        }
        public static bool Var(MetaVerisi m, string k)
        {
            if (k.StartsWith("c.")) { int id = int.Parse(k.Substring(2)); return m.kaptanlar.Exists(x => x.id == id); }
            if (k.StartsWith("s.")) return int.Parse(k.Substring(2)) <= Math.Max(m.acikSehir, m.sehir);
            return m.defter.Contains(k);
        }
        /// Yeni mühürlendiyse true.
        public static bool Ekle(MetaVerisi m, string k) { if (k.StartsWith("c.") || k.StartsWith("s.") || m.defter.Contains(k)) return false; m.defter.Add(k); return true; }
        public static int Sayi(MetaVerisi m, Sayfa s) { int n = 0; foreach (var k in Girisler(s)) if (Var(m, k)) n++; return n; }
        public static int Toplam(Sayfa s) => Girisler(s).Count;
        public static bool Tamam(MetaVerisi m, Sayfa s) => Sayi(m, s) >= Toplam(s);
        public static bool HepsiTamam(MetaVerisi m) { for (int s = 0; s < 5; s++) if (!Tamam(m, (Sayfa)s)) return false; return true; }
        /// Görülmemiş gemi (sınıf, renk) — Liman Ajanı için. Sınıf en çok azamiSinif.
        public static (int, string)? EksikGemi(MetaVerisi m, int azamiSinif, Random r)
        {
            var l = new List<(int, string)>();
            for (int c = 0; c <= azamiSinif; c++) foreach (var rk in Renkler) if (!m.defter.Contains(Gemi(c, rk))) l.Add((c, rk));
            return l.Count == 0 ? null : l[r.Next(l.Count)];
        }
    }
}
