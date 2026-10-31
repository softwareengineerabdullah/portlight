using System;
using System.Collections.Generic;

namespace Portlight
{
    [Serializable] public class Musteri { public int tip, sabir, tohum; public double hacim, sure, taban, tavan, bekleme, karsi = -1; }
    [Serializable] public class Sozlesme { public int tip = -1; public double hacim, tasinan, kalan, odeme, teminat; public bool ihale; }
    [Serializable] public class Ihale { public double hacim, sure, odul, teminat, kalan; public int[] rakip = new int[3]; }
    [Serializable]
    public class OfisVerisi
    {
        public int sv;                                   // 0: kurulmadı
        public double musteriSayac = 60;                 // sonraki müşteriye kalan sn
        public List<Musteri> bekleyen = new();
        public List<Sozlesme> sozlesmeler = new();
        public int[] iliski = new int[4];                // müşteri tipi başına 0-100
        public bool ihaleMasasi; public double ihaleSayac = 120; public List<Ihale> ilanlar = new();
        public int itibar = 50; public double vipYasak;  // ihale teslim edilemezse VIP gemi gelmez (sn)
        public int tohum = 1, tamamlanan, ihaleKazanilan;
    }

    /// Liman ofisi (M5 §2-3): müşteriler gelir, pazarlık edilir, sözleşmeler taşınan konteynerle dolar; ileride ihale.
    /// Saf C#: zaman Adim(dt) ile, çevrimdışı CevrimdisiIlerle(sn) ile ilerler. Rastgelelik kayıttaki sayaçla tohumlanır
    /// (oyunu kapatıp açmak teklifleri değiştirmez).
    public class OfisServisi
    {
        public enum Sonuc { Kabul, KarsiTeklif, Gitti, Gecersiz }
        public const int OfisSv = 4, IhaleLimanSv = 12, IhaleOfisSv = 3, MaxSv = 10;
        public const double Bekleme = 600, IlanAralik = 3 * 3600, IlanOmur = 3 * 3600, VipYasakSure = 6 * 3600;
        public static readonly double[] Zamlar = { 0, 0.1, 0.25, 0.5 }, Indirimler = { 0, 0.1, 0.2, 0.3 };
        // tip: 0 yerel tüccar, 1 lojistik firması, 2 acil tıbbi malzeme, 3 fabrika
        static readonly (double tMin, double tMax, double oMin, double oMax, int sabir, double tolMin, double tolMax, int acSv)[] Tip =
        {
            (6, 10, 0.35, 0.5, 3, 0.15, 0.25, 1), (15, 25, 0.55, 0.7, 2, 0.05, 0.12, 2), (3, 5, 0.4, 0.55, 1, 0.4, 0.6, 3), (10, 15, 0.45, 0.6, 2, 0.1, 0.18, 4),
        };
        public static double TolMin(int tip) => Tip[tip].tolMin;
        public static int SabirMax(int tip) => Tip[tip].sabir;
        /// Müşterinin kaşlarını çattığı teklif (tavanın %90-100'ü, müşteriye göre sabit): ipucu verir ama tavanı ele vermez.
        public static double Rahatsizlik(Musteri m) => m.tavan * (0.9 + 0.1 * (Math.Abs(m.tohum) % 1000) / 1000.0);
        readonly LimanVerisi v; readonly MetaServisi meta;
        OfisVerisi O => v.ofis;
        public event Action<string> Bildirim;

        public OfisServisi(LimanVerisi veri, MetaServisi m, LimanSim sim)
        {
            v = veri; meta = m; v.ofis ??= new OfisVerisi();
            sim.Tasindi += Tasindi;
        }

        // ------------------------------------------------------------ ofis
        public bool Acilabilir => meta.Seviye >= OfisSv;
        public double KurMaliyet => Math.Ceiling(Ekonomi.Maliyet(Birim.Rihtim, 15, v.c.sehirMaliyet) * 2);
        public double YukseltMaliyet => Math.Ceiling(Ekonomi.Maliyet(Birim.Rihtim, 12 + O.sv * 9, v.c.sehirMaliyet) * 3);
        public int Yer => 1 + O.sv / 4;                          // aynı anda bekleyen müşteri ve sözleşme sınırı
        public double Aralik => Math.Max(240, 480 - 25 * O.sv);  // müşteri gelme aralığı (sn)
        public bool Kur() { if (O.sv > 0 || !Acilabilir || v.para < KurMaliyet) return false; v.para -= KurMaliyet; O.sv = 1; O.musteriSayac = 20; return true; }
        public bool Yukselt() { if (O.sv < 1 || O.sv >= MaxSv || v.para < YukseltMaliyet) return false; v.para -= YukseltMaliyet; O.sv++; return true; }

        // ------------------------------------------------------------ zaman
        public void Adim(double dt)
        {
            if (O.sv < 1) return;
            if (O.vipYasak > 0) O.vipYasak -= dt;
            // müşteri kapısı
            for (int i = O.bekleyen.Count - 1; i >= 0; i--) { O.bekleyen[i].bekleme -= dt; if (O.bekleyen[i].bekleme <= 0) { O.bekleyen.RemoveAt(i); Bildirim?.Invoke("ofis.gitti"); } }
            O.musteriSayac -= dt;
            if (O.musteriSayac <= 0) { O.musteriSayac = Aralik; if (O.bekleyen.Count < Yer && Ekonomi.Verim(v) > 0) { O.bekleyen.Add(YeniMusteri()); Bildirim?.Invoke("ofis.geldi"); } }
            // sözleşme süreleri
            for (int i = O.sozlesmeler.Count - 1; i >= 0; i--)
            {
                var s = O.sozlesmeler[i]; s.kalan -= dt;
                if (s.kalan <= 0) Bitir(i, false);
            }
            // ihale ilanları
            if (IhaleAcik)
            {
                for (int i = O.ilanlar.Count - 1; i >= 0; i--) { O.ilanlar[i].kalan -= dt; if (O.ilanlar[i].kalan <= 0) O.ilanlar.RemoveAt(i); }
                O.ihaleSayac -= dt;
                if (O.ihaleSayac <= 0) { O.ihaleSayac = IlanAralik; if (O.ilanlar.Count < 2) { O.ilanlar.Add(YeniIlan()); Bildirim?.Invoke("ihale.ilan"); } }
            }
        }
        /// Çevrimdışı: sözleşmeler verimin çevrimdışı oranıyla dolar, süreler işler (müşteri gelmez, bekleyenler gider).
        public void CevrimdisiIlerle(double sn)
        {
            if (O.sv < 1) return;
            double tasinan = Ekonomi.Verim(v) * Math.Min(sn, v.c.cevSaat * 3600) * v.c.cevOran;
            Tasindi(tasinan);
            for (int i = O.sozlesmeler.Count - 1; i >= 0; i--) { O.sozlesmeler[i].kalan -= sn; if (O.sozlesmeler[i].kalan <= 0) Bitir(i, false); }
            O.bekleyen.RemoveAll(m => (m.bekleme -= sn) <= 0);
            if (O.vipYasak > 0) O.vipYasak -= sn;
            if (IhaleAcik) { O.ilanlar.RemoveAll(x => (x.kalan -= sn) <= 0); O.ihaleSayac = Math.Max(1, O.ihaleSayac - sn); }
        }
        /// Taşınan konteyner sözleşmelere sırayla dağılır (önce eski sözleşme).
        void Tasindi(double n)
        {
            for (int i = 0; i < O.sozlesmeler.Count && n > 0; i++)
            {
                var s = O.sozlesmeler[i]; double al = Math.Min(n, s.hacim - s.tasinan); s.tasinan += al; n -= al;
                if (s.tasinan >= s.hacim - 1e-6) { Bitir(i, true); i--; }
            }
        }
        void Bitir(int i, bool basari)
        {
            var s = O.sozlesmeler[i]; O.sozlesmeler.RemoveAt(i);
            if (basari)
            {
                double para = s.odeme + s.teminat; v.kasa += para; v.toplam += para; O.tamamlanan++;
                if (s.ihale) { O.itibar = Math.Min(100, O.itibar + 8); O.ihaleKazanilan++; } else O.iliski[s.tip] = Math.Min(100, O.iliski[s.tip] + 5);
                Bildirim?.Invoke((s.ihale ? "ihale.tamam|" : "soz.tamam|") + Ekonomi.Sayi(para));
            }
            else
            {
                if (s.ihale) { O.itibar = Math.Max(0, O.itibar - 15); O.vipYasak = VipYasakSure; Bildirim?.Invoke("ihale.kacti"); }
                else { O.iliski[s.tip] = Math.Max(0, O.iliski[s.tip] - 10); Bildirim?.Invoke("soz.kacti"); }
            }
        }

        // ------------------------------------------------------------ müşteri ve pazarlık
        Musteri YeniMusteri()
        {
            var r = new Random(O.tohum++ * 7919 + 11);
            var acik = new List<int>(); for (int t = 0; t < Tip.Length; t++) if (O.sv >= Tip[t].acSv) acik.Add(t);
            int tip = acik[r.Next(acik.Count)]; var p = Tip[tip];
            double dk = p.tMin + r.NextDouble() * (p.tMax - p.tMin), oran = p.oMin + r.NextDouble() * (p.oMax - p.oMin);
            double hacim = Math.Max(5, Math.Ceiling(Ekonomi.Verim(v) * dk * 60 * oran));
            double taban = hacim * Ekonomi.KonteynerDeger(v) * 1.4;
            double tol = p.tolMin + r.NextDouble() * (p.tolMax - p.tolMin) + O.iliski[tip] * (tip == 3 ? 0.004 : 0.002) + O.sv * 0.01;
            return new Musteri { tip = tip, sabir = p.sabir, hacim = hacim, sure = dk * 60, taban = taban, tavan = taban * (1 + tol), bekleme = Bekleme, tohum = r.Next() };
        }
        public bool SozlesmeYeri => O.sozlesmeler.Count < Yer;
        /// Oyuncu zamlı fiyat ister. Tavanı aşmazsa kabul; aşarsa sabır düşer ve müşteri tavanın altında karşı teklif verir.
        public Sonuc Teklif(int i, double zam)
        {
            if (i < 0 || i >= O.bekleyen.Count || !SozlesmeYeri) return Sonuc.Gecersiz;
            var m = O.bekleyen[i]; double istenen = m.taban * (1 + zam);
            if (istenen <= m.tavan + 1e-9) { Baslat(i, istenen); return Sonuc.Kabul; }
            m.sabir--;
            if (m.sabir <= 0) { O.bekleyen.RemoveAt(i); Bildirim?.Invoke("ofis.vazgecti"); return Sonuc.Gitti; }
            var r = new Random(m.tohum + m.sabir); m.karsi = m.taban + (m.tavan - m.taban) * (0.6 + 0.3 * r.NextDouble());
            return Sonuc.KarsiTeklif;
        }
        public Sonuc KarsiKabul(int i)
        {
            if (i < 0 || i >= O.bekleyen.Count || O.bekleyen[i].karsi < 0 || !SozlesmeYeri) return Sonuc.Gecersiz;
            Baslat(i, O.bekleyen[i].karsi); return Sonuc.Kabul;
        }
        public void Reddet(int i) { if (i >= 0 && i < O.bekleyen.Count) O.bekleyen.RemoveAt(i); }
        void Baslat(int i, double odeme)
        {
            var m = O.bekleyen[i]; O.bekleyen.RemoveAt(i);
            O.sozlesmeler.Add(new Sozlesme { tip = m.tip, hacim = m.hacim, kalan = m.sure, odeme = odeme });
        }

        // ------------------------------------------------------------ ihale
        public bool IhaleKosul => meta.Seviye >= IhaleLimanSv && O.sv >= IhaleOfisSv;
        public bool IhaleAcik => O.ihaleMasasi;
        public double MasaMaliyet => Math.Ceiling(Ekonomi.Maliyet(Birim.Rihtim, 60, v.c.sehirMaliyet) * 5);
        public bool MasaAc() { if (O.ihaleMasasi || !IhaleKosul || v.para < MasaMaliyet) return false; v.para -= MasaMaliyet; O.ihaleMasasi = true; O.ihaleSayac = 30; return true; }
        Ihale YeniIlan()
        {
            var r = new Random(O.tohum++ * 104729 + 3);
            double sa = 4 + r.NextDouble() * 4, hacim = Math.Ceiling(Ekonomi.Verim(v) * sa * 3600 * 0.25), odul = hacim * Ekonomi.KonteynerDeger(v) * 2;
            var x = new Ihale { hacim = hacim, sure = sa * 3600, odul = odul, teminat = Math.Ceiling(odul * 0.1), kalan = IlanOmur };
            for (int k = 0; k < 3; k++) x.rakip[k] = 35 + r.Next(51);
            return x;
        }
        /// Oyuncunun puanı: hız (ofis) × 0,35 + indirim × 0,35 + itibar × 0,30 (hepsi 0-100).
        public double Puan(double indirim) => (50 + O.sv * 5) * 0.35 + indirim / 0.3 * 100 * 0.35 + O.itibar * 0.30;
        /// Teklif ver: teminat yatırılır; en yüksek puan kazanır (rakipler ilan anında belli). Kaybedince teminat geri.
        public bool? IhaleTeklif(int i, double indirim, out int enIyiRakip)
        {
            enIyiRakip = 0; if (i < 0 || i >= O.ilanlar.Count || !SozlesmeYeri) return null;
            var x = O.ilanlar[i]; if (v.para < x.teminat) return null;
            foreach (var p in x.rakip) enIyiRakip = Math.Max(enIyiRakip, p);
            O.ilanlar.RemoveAt(i);
            if (Puan(indirim) <= enIyiRakip) return false;
            v.para -= x.teminat;
            O.sozlesmeler.Add(new Sozlesme { hacim = x.hacim, kalan = x.sure, odeme = x.odul * (1 - indirim), teminat = x.teminat, ihale = true });
            return true;
        }
    }
}
