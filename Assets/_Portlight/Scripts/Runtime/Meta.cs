using System;
using System.Collections.Generic;

namespace Portlight
{
    public enum Nadirlik { Ortak = 0, Nadir = 1, Epik = 2, Efsane = 3 }
    /// Kaptanın görev yeri: ilk dördü Birim ile aynı sırada, Müdür tüm limana etki eder.
    public enum Rol { Rihtim = 0, Vinc = 1, Saha = 2, Tasima = 3, Mudur = 4 }
    public enum Bonus { Hiz, Deger, Vip, Sogutmali, KasaTavan, Cevrimdisi }
    public enum Dal { Gelir = 0, Hiz = 1, Cevrimdisi = 2, Kasa = 3, GemiSansi = 4, Baslangic = 5, KaptanSansi = 6 }
    /// İstatistik sayaçları (görev ve başarımlar bunlardan okur).
    public enum Sayac { Konteyner = 0, Yukseltme = 1, KasaTopla = 2, Kaldirma = 3, Vip = 4, Sogutmali = 5, Kazanc = 6, Franchise = 7 }

    public class KaptanTanim { public int id; public string ad; public Nadirlik nadir; public Rol rol; public Bonus bonus; }
    public class SehirTanim
    {
        public string anahtar; public double deger, maliyet, sogutmaliAgirlik, firtinaAgirlik, sisAgirlik, buzAgirlik, tehlikeliAgirlik, gumrukAgirlik = 1;
        public int yildizSart, lisansSv;   // açma: ömür boyu ★ ve lisans (bulunulan şehrin rıhtım maliyet eğrisinde bu seviyenin bedeli)
        public bool gece, gelgit, aktarma;   // Çöl: gece vardiyası, Kanal: gelgit, Teras: aktarma
    }
    public class Sinerji { public int a, b; public double deger; public string anahtar; }

    /// Meta katmanından gelen hesaplanmış çarpanlar (kaydedilmez; MetaServisi.Hesapla doldurur). Varsayılanlar M1/M2 dengesidir.
    public class Carpan
    {
        public double[] hiz = { 1, 1, 1, 1 };   // birim başına (Rıhtım için gemi sıklığı)
        public double gecici = 1;   // süreli ×2 (yatırımcı reklamı, hoş geldin paketi); MonetizeServisi her karede ayarlar
        public double deger = 1, sehirDeger = 1, sehirMaliyet = 1, vip = 1, sogutmali = 1, kasa = 1, vipSans = 1;
        public double cevOran = Ekonomi.CevrimdisiOran, cevSaat = Ekonomi.CevrimdisiSaat;
        public bool otoKaldirma, otoKasa, otoVip;
        public double insaat = 1;
        // haftalık etkinlik teması (EtkinlikServisi.Uygula her karede yazar)
        public double etkVinc = 1, etkGemi = 1, etkDeger = 1, etkTasima = 1, etkTasimaMaliyet = 1, etkVip = 1, etkSog = 1, etkFirtina = 1, etkSogBonus = 1, etkGece = 1;   // inşaat hızı (Seyir Defteri: Şehirler sayfası)
        public double gece = 1;   // Çöl Limanı gece vardiyası: geceleri konteyner değeri ×1,2 (PortlightOyun her karede ayarlar)
    }

    [Serializable] public class KaptanKayit { public int id, sv = 1, kopya; }
    [Serializable] public class GorevKayit { public int tur; public double hedef, bas; public int odul; public bool alindi; }

    [Serializable]
    public class MetaVerisi
    {
        public double elmas;
        public int yildiz, yildizToplam;          // harcanabilir ★ ve ömür boyu kazanılan ★ (çarpan bundan)
        public int sehir, acikSehir;              // şu anki şehir, açılmış en yüksek şehir
        public int[] agac = new int[7];
        public List<KaptanKayit> kaptanlar = new();
        public int[] atama = { -1, -1, -1, -1, -1 };   // Rol → kaptan id
        public double[] sayac = new double[8];
        public long gorevGun = -1, sozlesmeHafta = -1; public bool bonusAlindi;
        public List<GorevKayit> gunluk = new(), haftalik = new();
        public int[] basarim = new int[8];        // her zincirde alınmış kademe sayısı
        public long sonGirisGun = -1; public int seriGun, seriEnIyi, kurtarilabilirSeri;
        public int limanOdulSv = 1;               // ödülü verilmiş son Liman Seviyesi
        public double sonToplam;                  // kazanç sayacı için
        public List<string> defter = new();       // Seyir Defteri: mühürlenen gemi/kargo/olay girişleri
        public long ajanBitis;                    // Liman Ajanı (unix sn)
    }

    /// Meta katmanı (GDD §7): Liman Seviyesi, franchise + ★, Kalıcı Ağaç, kaptanlar, görevler, başarımlar, giriş serisi.
    /// Saf C#; zaman dışarıdan gün numarası olarak verilir (test edilebilir).
    public class MetaServisi
    {
        // ------------------------------------------------------------ veri tabloları
        public static readonly SehirTanim[] Sehirler =
        {
            new() { anahtar = "sehir.0", deger = 1, maliyet = 1, sogutmaliAgirlik = 1, firtinaAgirlik = 1, sisAgirlik = 0 },
            // Kuzey fiyordu: değer ×60, maliyet ×60·2 (hedef süre ×2), soğutmalı kargo sık, sis var
            new() { anahtar = "sehir.1", deger = 60, maliyet = 120, sogutmaliAgirlik = 3, firtinaAgirlik = 0.5, sisAgirlik = 1.5, buzAgirlik = 1.2, lisansSv = 128 },
            // Mercan Adası: tehlikeli kargo, sık fırtına
            new() { anahtar = "sehir.2", deger = 3600, maliyet = 7200, sogutmaliAgirlik = 1, firtinaAgirlik = 2, tehlikeliAgirlik = 1.5, yildizSart = 60, lisansSv = 136 },
            // Çöl Limanı: gece vardiyası (gece VIP ×3, değer +%20)
            new() { anahtar = "sehir.3", deger = 216e3, maliyet = 432e3, sogutmaliAgirlik = 0.6, firtinaAgirlik = 0.4, gece = true, yildizSart = 160, lisansSv = 144 },
            // Kanal Şehri: gelgit dalgası, sık gümrük
            new() { anahtar = "sehir.4", deger = 13e6, maliyet = 26e6, sogutmaliAgirlik = 1, firtinaAgirlik = 0.8, sisAgirlik = 0.8, gumrukAgirlik = 2.5, gelgit = true, yildizSart = 480, lisansSv = 152 },
            // Teras Kıyısı: aktarma (iskele başına +%25 arz)
            new() { anahtar = "sehir.5", deger = 780e6, maliyet = 1.6e9, sogutmaliAgirlik = 1.2, firtinaAgirlik = 1, aktarma = true, yildizSart = 900, lisansSv = 160 },
        };
        /// Haritada soluk "Yakında" durakları.
        public static readonly string[] YakindaSehirler = { "sehir.y0", "sehir.y1", "sehir.y2", "sehir.y3" };
        public static readonly KaptanTanim[] Kaptanlar = KaptanTablosu();
        public static readonly Sinerji[] Sinerjiler =
        {
            new() { a = 13, b = 14, deger = 0.15, anahtar = "sin.0" },   // Mira Sol (vinç) + Oya Demir (saha): kesintisiz akış
            new() { a = 12, b = 15, deger = 0.15, anahtar = "sin.1" },   // Nils Aro (rıhtım) + Pia Lund (taşıma)
            new() { a = 23, b = 24, deger = 0.25, anahtar = "sin.2" },   // Bruno Vale (vinç) + Ceren Yıldız (saha)
            new() { a = 29, b = 30, deger = 0.40, anahtar = "sin.3" },   // Halide Rota (rıhtım) + Ines Morrow (vinç)
        };
        public static readonly int[] AgacMax = { 20, 15, 10, 10, 10, 10, 10 };
        static readonly double[] AgacTaban = { 2, 3, 2, 1, 2, 1, 3 };
        public static readonly double[] NadirlikBonus = { 0.10, 0.18, 0.30, 0.50 };
        public static readonly double[][] BasarimKademe =
        {
            new double[] { 100, 1e3, 1e4, 1e5, 1e6, 1e7 },   // konteyner
            new double[] { 10, 50, 150, 400, 1000 },          // yükseltme
            new double[] { 1, 10, 50, 200 },                  // VIP
            new double[] { 1, 25, 100, 500 },                 // mükemmel kaldırma
            new double[] { 1, 3, 10, 25 },                    // franchise
            new double[] { 1, 5, 15, 32 },                    // kaptan
            new double[] { 5, 10, 20, 30 },                   // Liman Seviyesi
            new double[] { 3, 7, 14, 28 },                    // giriş serisi
        };
        public const int FranchiseSv = 30, SandikElmas = 500, KaptanMaxSv = 5, SeriDongu = 28;
        public const int GunlukOdul = 2, GunlukBonus = 4, HaftalikOdul = 20;
        /// Şehirde 30. Liman Seviyesi için gereken XP (yükseltme sayısı). Çekirdek ekonomi logaritmik büyür (maliyet üstel),
        /// bu yüzden şehrin hedef süresi XP eşiğiyle ayarlanır; değerler DengeSim ile seçildi.
        public static readonly double[] FranchiseXp = { 680, 770, 840, 910, 980, 1050 };
        const double SvUs = 0.8;

        static KaptanTanim[] KaptanTablosu()
        {
            // (ad, nadirlik, görev yeri). Bonus türü role ve o roldeki sıraya göre seçilir. İlk kaptan (0) vinç operatörüdür: otomatik kaldırma hemen görünür.
            const Rol R = Rol.Rihtim, V = Rol.Vinc, S = Rol.Saha, T = Rol.Tasima, M = Rol.Mudur;
            const Nadirlik O = Nadirlik.Ortak, N = Nadirlik.Nadir, E = Nadirlik.Epik, L = Nadirlik.Efsane;
            (string, Nadirlik, Rol)[] t =
            {
                ("Ada Kerr", O, V), ("Bora Tan", O, R), ("Cem Ulu", O, S), ("Dara Voss", O, T), ("Eli Marsh", O, M), ("Femi Ode", O, V),
                ("Gus Hale", O, R), ("Hana Ivo", O, S), ("Ilya Brun", O, T), ("Jale Koç", O, M), ("Kai Moro", O, V), ("Lior Penn", O, S),
                ("Nils Aro", N, R), ("Mira Sol", N, V), ("Oya Demir", N, S), ("Pia Lund", N, T), ("Rafi Noor", N, M), ("Selin Ay", N, V),
                ("Tomas Reed", N, S), ("Una Falk", N, T), ("Vera Ilic", N, M), ("Yusuf Kaan", N, R),
                ("Asel Rune", E, M), ("Bruno Vale", E, V), ("Ceren Yıldız", E, S), ("Darius Holm", E, R), ("Esme Quay", E, T), ("Farid Lune", E, M), ("Greta Mast", E, V),
                ("Halide Rota", L, R), ("Ines Morrow", L, V), ("Orhan Pusula", L, M),
            };
            var k = new KaptanTanim[t.Length]; var rolSayac = new int[5];
            for (int i = 0; i < t.Length; i++)
            {
                var rol = t[i].Item3; int s = rolSayac[(int)rol]++;
                var b = rol switch
                {
                    Rol.Rihtim => s % 2 == 0 ? Bonus.Hiz : Bonus.Vip,
                    Rol.Vinc => Bonus.Hiz,
                    Rol.Saha => s % 2 == 0 ? Bonus.Deger : Bonus.Sogutmali,
                    Rol.Tasima => s % 2 == 0 ? Bonus.Hiz : Bonus.KasaTavan,
                    _ => s % 2 == 0 ? Bonus.Deger : Bonus.Cevrimdisi,
                };
                k[i] = new KaptanTanim { id = i, ad = t[i].Item1, nadir = t[i].Item2, rol = rol, bonus = b };
            }
            return k;
        }

        // ------------------------------------------------------------ durum
        public readonly LimanVerisi v;
        MetaVerisi M => v.meta;
        public event Action<string> Bildirim;   // dil anahtarı|parametre
        public event Action<int> SezonXp;       // görev/başarım ödülü alınınca sezon XP'si

        public MetaServisi(LimanVerisi veri) { v = veri; v.Gocu(); M.sonToplam = v.toplam; Hesapla(); }

        public void Bagla(LimanSim s)
        {
            s.Tasindi += t => Say(Sayac.Konteyner, t);
            s.GemiBosaldi += o => { if (o.vip) Say(Sayac.Vip, 1); if (o.sogutmali && o.zamaninda) Say(Sayac.Sogutmali, 1); };
        }
        public void Say(Sayac s, double n) => M.sayac[(int)s] += n;
        public double Deger(Sayac s) => M.sayac[(int)s];

        /// Her karede: kazanç sayacını izler, Liman Seviyesi ödüllerini verir.
        public void Adim()
        {
            if (v.toplam > M.sonToplam) Say(Sayac.Kazanc, v.toplam - M.sonToplam);
            M.sonToplam = v.toplam;
            LimanOdulleri();
        }

        // ------------------------------------------------------------ Liman Seviyesi (her yükseltme 1 XP)
        public static int Xp(LimanVerisi v) => v.rihtim + v.vinc + v.saha + v.tasima - 4;
        /// Seviye eğrisi: ilk seviyeler hızlı (ilk oturumda ~6), 30'a yaklaştıkça yavaşlar. sv = 1 + 29·(xp/hedef)^0.8
        public static int LimanSeviye(LimanVerisi v) => 1 + (int)Math.Floor((FranchiseSv - 1) * Math.Pow(Xp(v) / SehirXp(v), SvUs) + 1e-9);
        static double SehirXp(LimanVerisi v) => FranchiseXp[Math.Min(v.meta?.sehir ?? 0, FranchiseXp.Length - 1)];
        /// L. seviyeye ulaşmak için gereken XP.
        public static int XpEsik(LimanVerisi v, int L) => (int)Math.Ceiling(SehirXp(v) * Math.Pow((L - 1) / (double)(FranchiseSv - 1), 1 / SvUs) - 1e-9);
        public int Seviye => LimanSeviye(v);
        public double SeviyeIlerleme { get { int L = Seviye, a = XpEsik(v, L), b = XpEsik(v, L + 1); return b > a ? (Xp(v) - a) / (double)(b - a) : 0; } }

        void LimanOdulleri()
        {
            int sv = Seviye;
            while (M.limanOdulSv < sv)
            {
                M.limanOdulSv++;
                if (M.limanOdulSv == 3 && M.kaptanlar.Count == 0) { KaptanEkle(0); Ata(0); Bildirim?.Invoke("kap.ilk|" + Kaptanlar[0].ad); }
                else if (M.limanOdulSv % 5 == 0) { M.elmas += 10; Bildirim?.Invoke("sv.odul|" + M.limanOdulSv); }
                if (M.limanOdulSv == FranchiseSv) Bildirim?.Invoke("fr.acik");
            }
        }

        // ------------------------------------------------------------ franchise + ★
        public bool FranchiseAcik => Seviye >= FranchiseSv;
        /// Satıştan kazanılacak ★: 30. seviyede 10, beklemek daha çok getirir; ileri şehirler daha değerli.
        public int YildizKazanc() => FranchiseAcik ? (int)Math.Round(10 * Math.Pow(Seviye / (double)FranchiseSv, 2) * (1 + 0.5 * M.sehir)) : 0;
        public static double YildizCarpan(int yildizToplam) => 1 + 0.08 * Math.Pow(yildizToplam, 0.85);
        public double BaslangicPara(int sehir) => 50 * Sehirler[sehir].maliyet * (1 + AgacKademe(Dal.Baslangic));
        /// Önerilen hedef: açılabiliyorsa yeni şehir, değilse açık şehirlerin en ilerisi.
        public int SonrakiSehir => M.acikSehir + 1 < Sehirler.Length && SehirAcilabilir(M.acikSehir + 1) ? M.acikSehir + 1 : M.acikSehir;
        /// Yeni şehrin lisansı (bulunulan şehrin parasıyla).
        public double Lisans(int sehir) => sehir <= M.acikSehir ? 0 : Ekonomi.Maliyet(Birim.Rihtim, Sehirler[sehir].lisansSv, Sehirler[M.sehir].maliyet);
        /// ★ şartı satıştan gelecek ★ ile birlikte sayılır.
        public bool YildizYeter(int sehir) => M.yildizToplam + YildizKazanc() >= Sehirler[sehir].yildizSart;
        public bool SehirAcilabilir(int sehir) => sehir >= 0 && sehir < Sehirler.Length && (sehir <= M.acikSehir || (sehir == M.acikSehir + 1 && YildizYeter(sehir) && v.para >= Lisans(sehir)));

        /// Limanı sat: ★ kazan, hedef şehre taşın (açık şehirlerden biri ya da lisansı ödenen bir sonraki). Kaptanlar ve meta korunur.
        public bool Franchise(int hedefSehir)
        {
            if (!FranchiseAcik || !SehirAcilabilir(hedefSehir)) return false;
            int y = YildizKazanc();
            if (hedefSehir > M.acikSehir) { v.para -= Lisans(hedefSehir); M.acikSehir = hedefSehir; }
            M.yildiz += y; M.yildizToplam += y; Say(Sayac.Franchise, 1);
            M.sehir = hedefSehir;
            v.rihtim = v.vinc = v.saha = v.tasima = 1; v.iskele = 1; v.iskeleler = new() { new IskeleKayit() }; v.insaatYer = v.insaatDal = -1; v.insaatKalan = 0;
            var of = v.ofis; v.ofis = new OfisVerisi { iliski = of?.iliski ?? new int[4], itibar = of?.itibar ?? 50 };   // ofis şehirle kalır, ilişki ve itibar kalıcı v.kasa = 0; v.toplam = 0; M.sonToplam = 0; M.limanOdulSv = 1;
            v.para = BaslangicPara(hedefSehir);
            Hesapla(); Bildirim?.Invoke("fr.tamam|" + y); return true;
        }

        // ------------------------------------------------------------ Kalıcı Ağaç
        public int AgacKademe(Dal d) => M.agac[(int)d];
        public static int AgacMaliyet(Dal d, int kademe) => (int)Math.Ceiling(AgacTaban[(int)d] * Math.Pow(1.25, kademe));
        public bool AgacAl(Dal d)
        {
            int k = AgacKademe(d); if (k >= AgacMax[(int)d]) return false;
            int c = AgacMaliyet(d, k); if (M.yildiz < c) return false;
            M.yildiz -= c; M.agac[(int)d]++; Hesapla(); return true;
        }

        // ------------------------------------------------------------ kaptanlar
        public KaptanKayit Kaptan(int id) => M.kaptanlar.Find(x => x.id == id);
        public static double KaptanBonus(Nadirlik n, int sv) => NadirlikBonus[(int)n] * (1 + 0.25 * (sv - 1));

        /// Yeni kaptan ya da kopya. Kopyalar biriktikçe seviye kendiliğinden artar (sv n → n+1 için n kopya). true: yeni kaptan.
        public bool KaptanEkle(int id)
        {
            var k = Kaptan(id);
            if (k == null) { M.kaptanlar.Add(new KaptanKayit { id = id }); Hesapla(); return true; }
            k.kopya++;
            while (k.sv < KaptanMaxSv && k.kopya >= k.sv) { k.kopya -= k.sv; k.sv++; }
            Hesapla(); return false;
        }
        public bool Ata(int id)
        {
            if (Kaptan(id) == null) return false;
            var rol = (int)Kaptanlar[id].rol; M.atama[rol] = id; Hesapla(); return true;
        }
        public void Cikar(Rol r) { M.atama[(int)r] = -1; Hesapla(); }
        public int Atanan(Rol r) => M.atama[(int)r];

        /// Kaptan Sandığı olasılıkları (yüzde, oyuncuya açıkça gösterilir). Kaptan şansı dalı Epik/Efsane payını artırır.
        public double[] SandikOlasilik()
        {
            int k = AgacKademe(Dal.KaptanSansi);
            double efsane = 2 + 0.3 * k, epik = 10 + 1.0 * k, nadir = 28;
            return new[] { 100 - efsane - epik - nadir, nadir, epik, efsane };
        }
        /// Elmasla sandık açar; çıkan kaptanın id'si (yetersiz elmas: -1).
        public int SandikAc(Random r, bool ucretsiz = false)
        {
            if (!ucretsiz) { if (M.elmas < SandikElmas) return -1; M.elmas -= SandikElmas; }
            var o = SandikOlasilik(); double x = r.NextDouble() * 100; int n = 0;
            for (double t = o[0]; n < 3 && x >= t; t += o[++n]) { }
            var havuz = Array.FindAll(Kaptanlar, kk => (int)kk.nadir == n);
            var sec = havuz[r.Next(havuz.Length)];
            KaptanEkle(sec.id); return sec.id;
        }

        // ------------------------------------------------------------ çarpanları yeniden hesapla
        public void Hesapla()
        {
            var c = new Carpan(); var s = Sehirler[Math.Min(M.sehir, Sehirler.Length - 1)];
            c.sehirDeger = s.deger; c.sehirMaliyet = s.maliyet;
            c.deger = YildizCarpan(M.yildizToplam) * (1 + 0.05 * AgacKademe(Dal.Gelir)) * (v.magaza != null && v.magaza.limanIzni ? MonetizeServisi.LimanIzniCarpan : 1);
            c.gecici = v.c?.gecici ?? 1;
            double h = 1 + 0.03 * AgacKademe(Dal.Hiz); for (int i = 0; i < 4; i++) c.hiz[i] = h;
            c.cevSaat += 0.5 * AgacKademe(Dal.Cevrimdisi); c.cevOran += 0.02 * AgacKademe(Dal.Cevrimdisi);
            c.kasa = 1 + 0.15 * AgacKademe(Dal.Kasa); c.vipSans = 1 + 0.08 * AgacKademe(Dal.GemiSansi);
            for (int rol = 0; rol < 5; rol++)
            {
                int id = M.atama[rol]; var kk = id >= 0 ? Kaptan(id) : null; if (kk == null) continue;
                var t = Kaptanlar[id]; double b = KaptanBonus(t.nadir, kk.sv);
                switch (t.bonus)
                {
                    case Bonus.Hiz: if (rol < 4) c.hiz[rol] *= 1 + b; else for (int i = 0; i < 4; i++) c.hiz[i] *= 1 + b / 2; break;
                    case Bonus.Deger: c.deger *= 1 + b; break;
                    case Bonus.Vip: c.vip *= 1 + b; c.vipSans *= 1 + b; break;
                    case Bonus.Sogutmali: c.sogutmali *= 1 + b * 3; break;
                    case Bonus.KasaTavan: c.kasa *= 1 + b * 2; break;
                    case Bonus.Cevrimdisi: c.cevSaat += b * 4; c.cevOran += b / 2; break;
                }
                if (t.rol == Rol.Vinc) c.otoKaldirma = true;
                if (t.rol == Rol.Mudur) c.otoKasa = true;
                if (t.rol == Rol.Rihtim) c.otoVip = true;
            }
            foreach (var sn in Sinerjiler) if (SinerjiAktif(sn)) c.deger *= 1 + sn.deger;
            // Seyir Defteri sayfa bonusları (kalıcı)
            if (Defter.Tamam(M, Defter.Sayfa.Gemi)) c.cevOran += Defter.SayfaBonus * c.cevOran;
            if (Defter.Tamam(M, Defter.Sayfa.Kargo)) c.vipSans *= 1 + Defter.SayfaBonus;
            if (Defter.Tamam(M, Defter.Sayfa.Kaptan)) c.deger *= 1 + Defter.SayfaBonus;
            if (Defter.Tamam(M, Defter.Sayfa.Sehir)) c.insaat *= 1 + Defter.SayfaBonus;
            if (Defter.Tamam(M, Defter.Sayfa.Olay)) c.kasa *= 1 + Defter.SayfaBonus;
            if (Defter.HepsiTamam(M)) c.deger *= 1 + Defter.TamBonus;
            c.cevOran = Math.Min(c.cevOran, 0.9);
            v.c = c;
        }
        public bool SinerjiAktif(Sinerji s) => Array.IndexOf(M.atama, s.a) >= 0 && Array.IndexOf(M.atama, s.b) >= 0;

        // ------------------------------------------------------------ görevler (günlük 3 + bonus, haftalık 3 sözleşme)
        /// Gün değiştiyse yeni görevler üretir. gun: yerel gün numarası (unix gün).
        public void GorevKontrol(long gun)
        {
            if (M.gorevGun != gun)
            {
                M.gorevGun = gun; M.bonusAlindi = false; M.gunluk.Clear();
                var r = new Random((int)(gun * 7919 % int.MaxValue));
                var turler = new List<int> { 0, 1, 2, 3, 4, 6 }; if (v.rihtim >= 2 || M.sehir > 0) turler.Add(5);
                for (int i = 0; i < 3; i++) { int j = r.Next(turler.Count); M.gunluk.Add(GorevUret(turler[j], 1)); turler.RemoveAt(j); }
            }
            long hafta = (gun + 3) / 7;   // pazartesi başlar (1970-01-01 perşembe)
            if (M.sozlesmeHafta != hafta)
            {
                M.sozlesmeHafta = hafta; M.haftalik.Clear();
                foreach (var t in new[] { 0, 1, 4 }) M.haftalik.Add(GorevUret(t, 7));
            }
        }
        GorevKayit GorevUret(int tur, double olcek)
        {
            double hedef = (Sayac)tur switch
            {
                Sayac.Konteyner => Yuvarla(Math.Max(50, Ekonomi.Verim(v) * 600)),
                Sayac.Yukseltme => 8, Sayac.KasaTopla => 10, Sayac.Kaldirma => 3, Sayac.Vip => 2, Sayac.Sogutmali => 1,
                _ => Yuvarla(Math.Max(100, Ekonomi.GelirSn(v) * 900)),
            };
            if (olcek > 1) hedef = (Sayac)tur == Sayac.Vip ? 12 : Yuvarla(hedef * olcek);
            return new GorevKayit { tur = tur, hedef = hedef, bas = M.sayac[tur], odul = olcek > 1 ? HaftalikOdul : GunlukOdul };
        }
        static double Yuvarla(double x) { double p = Math.Pow(10, Math.Floor(Math.Log10(x))); return Math.Ceiling(x / p * 2) / 2 * p; }
        public double Ilerleme(GorevKayit g) => Math.Min(g.hedef, M.sayac[g.tur] - g.bas);
        public bool Tamam(GorevKayit g) => Ilerleme(g) >= g.hedef;
        public bool GorevAl(GorevKayit g)
        {
            if (g.alindi || !Tamam(g)) return false;
            g.alindi = true; M.elmas += g.odul; SezonXp?.Invoke(g.odul >= HaftalikOdul ? MonetizeServisi.XpSozlesme : MonetizeServisi.XpGorev); return true;
        }
        public bool BonusHazir => !M.bonusAlindi && M.gunluk.Count == 3 && M.gunluk.TrueForAll(g => g.alindi);
        public bool BonusAl() { if (!BonusHazir) return false; M.bonusAlindi = true; M.elmas += GunlukBonus; SezonXp?.Invoke(MonetizeServisi.XpBonus); return true; }

        // ------------------------------------------------------------ başarımlar (8 zincir)
        public double BasarimDeger(int z) => z switch
        {
            0 => Deger(Sayac.Konteyner), 1 => Deger(Sayac.Yukseltme), 2 => Deger(Sayac.Vip), 3 => Deger(Sayac.Kaldirma),
            4 => Deger(Sayac.Franchise), 5 => M.kaptanlar.Count, 6 => Seviye, _ => M.seriEnIyi,
        };
        public bool BasarimHazir(int z) => M.basarim[z] < BasarimKademe[z].Length && BasarimDeger(z) >= BasarimKademe[z][M.basarim[z]];
        public static int BasarimOdul(int kademe) => 10 * (kademe + 1);
        public bool BasarimAl(int z) { if (!BasarimHazir(z)) return false; M.elmas += BasarimOdul(M.basarim[z]); M.basarim[z]++; SezonXp?.Invoke(MonetizeServisi.XpBasarim); return true; }
        public int HazirBasarimSayisi() { int n = 0; for (int z = 0; z < 8; z++) if (BasarimHazir(z)) n++; return n; }

        // ------------------------------------------------------------ giriş serisi (28 günlük döngü)
        public struct GirisOdul { public int gun; public int elmas; public int kaptan; public bool seriKirildi; }
        public static int GirisElmas(int gunNo) => gunNo % 7 == 0 ? 30 : 5;
        /// Günün ilk açılışında ödülü verir; aynı gün ikinci kez null.
        public GirisOdul? GirisKontrol(long gun, Random r)
        {
            if (M.sonGirisGun == gun) return null;
            var o = new GirisOdul { kaptan = -1 };
            if (M.sonGirisGun >= 0 && gun - M.sonGirisGun > 1) { o.seriKirildi = M.seriGun > 1; M.kurtarilabilirSeri = gun - M.sonGirisGun == 2 ? M.seriGun : 0; M.seriGun = 0; }
            M.sonGirisGun = gun; M.seriGun++; M.seriEnIyi = Math.Max(M.seriEnIyi, M.seriGun);
            int d = (M.seriGun - 1) % SeriDongu + 1; o.gun = d; o.elmas = GirisElmas(d); M.elmas += o.elmas;
            if (d == SeriDongu)
            {
                var havuz = Array.FindAll(Kaptanlar, kk => kk.nadir >= Nadirlik.Nadir);
                o.kaptan = havuz[r.Next(havuz.Length)].id; KaptanEkle(o.kaptan);
            }
            return o;
        }
        /// Kaçırılan tek günü kurtarır (M4'te ödüllü reklama bağlanır).
        public bool SeriKurtar()
        {
            if (M.kurtarilabilirSeri <= 0) return false;
            M.seriGun += M.kurtarilabilirSeri; M.kurtarilabilirSeri = 0; M.seriEnIyi = Math.Max(M.seriEnIyi, M.seriGun); return true;
        }
    }
}
