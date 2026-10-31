using System;
using System.Collections.Generic;
using System.Globalization;

namespace Portlight
{
    /// Birim türleri: limanın zinciri (gemi → vinç → saha → taşıma).
    public enum Birim { Rihtim = 0, Vinc = 1, Saha = 2, Tasima = 3 }

    /// Denge formülleri (saf, test edilebilir). Değerler M1 başlangıç ayarıdır; GDD §8.2.
    public static class Ekonomi
    {
        public static readonly double[] TabanMaliyet = { 20, 12, 10, 15 };
        public const double MaliyetBuyume = 1.17;

        public static double Maliyet(Birim b, int seviye, double sehirMaliyet = 1) => Math.Ceiling(TabanMaliyet[(int)b] * Math.Pow(MaliyetBuyume, seviye - 1) * (1 + Math.Floor(seviye / 25.0) * 1.5) * sehirMaliyet);
        public static double Maliyet(LimanVerisi v, Birim b) => Maliyet(b, v.Seviye(b), v.c.sehirMaliyet * (b == Birim.Tasima ? v.c.etkTasimaMaliyet : 1));
        static double Kilometre(int sv) => Math.Pow(2, Math.Floor(sv / 25.0));

        /// İki gemi arası bekleme (sn).
        public static double GemiAralik(int rihtimSv) => 12.0 / (1 + 0.12 * (rihtimSv - 1));
        /// Gemi sınıfı: 0 feeder, 1 panamax, 2 post-panamax, 3 mega.
        public static int GemiSinifi(int rihtimSv) => rihtimSv < 5 ? 0 : rihtimSv < 12 ? 1 : rihtimSv < 20 ? 2 : 3;
        public static readonly int[] SinifKapasite = { 10, 18, 28, 40 };
        public static int GemiKapasite(int rihtimSv) => SinifKapasite[GemiSinifi(rihtimSv)];
        /// Vinç boşaltma hızı (konteyner/sn, tüm vinçler).
        public static double VincHiz(int sv) => 0.35 * (1 + 0.18 * (sv - 1)) * Kilometre(sv);
        public static int VincSayisi(int sv) => sv < 10 ? 1 : 2;
        public static double SahaKapasite(int sv) => Math.Floor(12 * (1 + 0.3 * (sv - 1)));
        /// Taşıma hızı (konteyner/sn).
        public static double TasimaHiz(int sv) => 0.3 * (1 + 0.18 * (sv - 1)) * Kilometre(sv);
        /// Konteyner başına gelir: rıhtım/gemi sınıfıyla büyür; saha seviyesi katma değerli hizmet bonusu verir (+%8/sv).
        public static double KonteynerDeger(LimanVerisi v) => 2.5 * Math.Pow(1.12, v.rihtim - 1) * (1 + 0.35 * GemiSinifi(v.rihtim)) * SahaBonus(v.saha) * v.c.deger * v.c.sehirDeger * v.c.gecici * v.c.gece * v.c.etkDeger;
        public static double SahaBonus(int sahaSv) => 1 + 0.08 * (sahaSv - 1);
        public const double GelisSure = 6, AyrilisSure = 4;   // görsel yanaşma/ayrılma süreleri (sn)
        public const double CevrimdisiOran = 0.6, CevrimdisiSaat = 4;

        /// Gemi tarafının arz hızı (konteyner/sn). Gemiler boşaltma sürerken açıkta sıraya girer (en fazla 2),
        /// bu yüzden arz yalnızca geliş sıklığı + yanaşma/ayrılma süresi ve gemi kapasitesine bağlıdır.
        /// Her iskele bağımsız bir yanaşma yeridir: arz iskele sayısıyla çarpılır.
        public static double GemiArz(LimanVerisi v) => IskeleArz(v) * GemiKapasite(v.rihtim) / (GemiAralik(v.rihtim) / v.c.hiz[0] / v.c.etkGemi + (GelisSure + AyrilisSure) * PalamarCarpan(v));
        // meta çarpanlarıyla (kaptan, ağaç) birim hızları; gemi aralığı limana gelen tüm gemiler için (iskele sayısına bölünür)
        public static double GemiAralikV(LimanVerisi v) => GemiAralik(v.rihtim) / v.c.hiz[0] / v.c.etkGemi / IskeleArz(v);

        // ---- iskeleler (yan yana yanaşma yerleri): şehir 1'de 3, şehir 2'de 4, sonrasında 5
        /// n. iskeleyi kurmak için gereken rıhtım seviyesi.
        public static readonly int[] IskeleEsik = { 0, 0, 10, 25, 45, 70 };
        public const double IskeleCarpan = 20, IskeleEtki = 0.5;
        /// Gemi arzı çarpanı: her ek iskele +%60 (trafik yoğunlaşınca kıyıdaki her yer tam dolmaz).
        public static double IskeleArz(LimanVerisi v) => 1 + IskeleEtki * (HazirIskele(v) - 1) + (Sehir(v).aktarma ? 0.25 * HazirIskele(v) : 0);

        // ---- iskele dalları (her biri Sv 1-3) ve süreli inşaat
        public static readonly double[] RayEtki = { 1, 1.5, 2 }, PalamarEtki = { 1, 0.8, 0.6 }, DogrudanEtki = { 0, 0.15, 0.3 };
        public const int DalMax = 3, DalYeni = 3;   // dal 0 ray, 1 palamar, 2 doğrudan; 3 = yeni iskele inşaatı
        static readonly double[] YeniSure = { 0, 120, 900, 2700, 5400 };
        static readonly IskeleKayit Bos = new();
        public static IskeleKayit IskeleK(LimanVerisi v, int i) => v.iskeleler != null && i < v.iskeleler.Count ? v.iskeleler[i] : Bos;
        public static bool IskeleHazir(LimanVerisi v, int i) => i < Iskele(v) && !(v.insaatYer == i && v.insaatDal == DalYeni);
        public static int HazirIskele(LimanVerisi v) => Math.Max(1, Iskele(v) - (v.insaatYer >= 0 && v.insaatDal == DalYeni ? 1 : 0));
        static double Ort(LimanVerisi v, Func<IskeleKayit, double> f)
        {
            double t = 0; int n = 0; for (int i = 0; i < Iskele(v); i++) if (IskeleHazir(v, i)) { t += f(IskeleK(v, i)); n++; }
            return n > 0 ? t / n : f(Bos);
        }
        public static double RayCarpan(LimanVerisi v) => Ort(v, k => RayEtki[k.ray - 1]);
        public static double PalamarCarpan(LimanVerisi v) => Ort(v, k => PalamarEtki[k.palamar - 1]);
        public static double DogrudanOran(LimanVerisi v) => Ort(v, k => DogrudanEtki[k.dogrudan - 1]);
        public static int DalSv(LimanVerisi v, int yer, int dal) { var k = IskeleK(v, yer); return dal == 0 ? k.ray : dal == 1 ? k.palamar : k.dogrudan; }
        public static double InsaatSure(LimanVerisi v, int yer, int dal) => (dal == DalYeni ? YeniSure[Math.Min(yer, YeniSure.Length - 1)] : (DalSv(v, yer, dal) + 1 == 2 ? 90 : 900) * (1 + yer)) / v.c.insaat;
        public static double DalMaliyet(LimanVerisi v, int yer, int dal) => Math.Ceiling(Maliyet(Birim.Rihtim, Math.Max(v.rihtim, IskeleEsik[Math.Min(yer + 1, IskeleEsik.Length - 1)]), v.c.sehirMaliyet) * (DalSv(v, yer, dal) + 1 == 2 ? 0.5 : 2));
        /// Hemen bitir: 1 dk'ya kadar 1 💎, sonra her başlayan 10 dk için 3 💎.
        public static int HizlandirElmas(double kalanSn) => kalanSn <= 60 ? 1 : (int)Math.Ceiling(kalanSn / 600) * 3;
        public static SehirTanim Sehir(LimanVerisi v) => MetaServisi.Sehirler[Math.Min(v.meta?.sehir ?? 0, MetaServisi.Sehirler.Length - 1)];
        /// Kanal Şehri gelgiti: gemi sıklığı 10 dk'lık dalgada ×0,6-×1,4.
        public static double Gelgit(LimanVerisi v, double zaman) => Sehir(v).gelgit ? 1 + 0.4 * Math.Sin(zaman * 2 * Math.PI / 600) : 1;
        public static int Iskele(LimanVerisi v) => Math.Max(1, v.iskele);
        public static int MaxIskele(int sehir) => Math.Min(5, 3 + sehir);
        public static int MaxIskele(LimanVerisi v) => MaxIskele(v.meta?.sehir ?? 0);
        public static bool IskeleVar(LimanVerisi v) => Iskele(v) < MaxIskele(v);
        public static int IskeleGerekenSv(LimanVerisi v) => IskeleEsik[Math.Min(Iskele(v) + 1, IskeleEsik.Length - 1)];
        public static bool IskeleAcik(LimanVerisi v) => IskeleVar(v) && v.rihtim >= IskeleGerekenSv(v);
        public static double IskeleMaliyet(LimanVerisi v) => Math.Ceiling(Maliyet(Birim.Rihtim, IskeleGerekenSv(v), v.c.sehirMaliyet) * IskeleCarpan);
        public static double VincHizV(LimanVerisi v) => VincHizTaban(v) * RayCarpan(v);
        /// İskele vinç rayı olmadan (simülasyon her iskeleyi kendi rayıyla çarpar).
        public static double VincHizTaban(LimanVerisi v) => VincHiz(v.vinc) * v.c.hiz[1] * v.c.etkVinc;
        /// Doğrudan yükleme sahaya uğramadan kasaya gittiği için taşıma halkası o kadar rahatlar.
        public static double TasimaEtkin(LimanVerisi v) => TasimaHizV(v) / (1 - DogrudanOran(v));
        public static double TasimaHizV(LimanVerisi v) => TasimaHiz(v.tasima) * v.c.hiz[3] * v.c.etkTasima;
        /// Kararlı durumda limanın verimi (konteyner/sn) = zincirin en yavaş halkası.
        public static double Verim(LimanVerisi v) => Math.Min(GemiArz(v), Math.Min(VincHizV(v), TasimaEtkin(v)));
        public static double GelirSn(LimanVerisi v) => Verim(v) * KonteynerDeger(v);
        public static double KasaTavan(LimanVerisi v) => Math.Max(60, GelirSn(v) * 600 * v.c.kasa);

        /// Darboğaz: verimi sınırlayan en yavaş halka (rıhtım, vinç, taşıma). Saha bir değer yükseltmesidir, darboğaz olmaz;
        /// saha dolması taşımanın yavaş olduğunun belirtisidir.
        public static Birim Darbogaz(LimanVerisi v, double sahaDoluluk = 0)
        {
            double g = GemiArz(v), vi = VincHizV(v), t = TasimaEtkin(v);
            if (t <= g && t <= vi) return Birim.Tasima;
            if (vi <= g) return Birim.Vinc;
            return Birim.Rihtim;
        }

        public static double CevrimdisiKazanc(LimanVerisi v, double sn) => GelirSn(v) * Math.Min(sn, v.c.cevSaat * 3600) * v.c.cevOran;

        public static string Sayi(double n)
        {
            var c = CultureInfo.InvariantCulture;
            if (n < 1000) return n < 10 ? Math.Round(n, 1).ToString("0.#", c) : Math.Floor(n).ToString("0", c);
            string[] ek = { "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" }; int i = -1;
            while (n >= 1000 && i < ek.Length - 1) { n /= 1000; i++; }
            return (n >= 100 ? n.ToString("0", c) : n >= 10 ? n.ToString("0.0", c) : n.ToString("0.00", c)) + ek[i];
        }
    }

    [Serializable] public class IskeleKayit { public int ray = 1, palamar = 1, dogrudan = 1; }

    /// Kaydedilen oyun durumu.
    [Serializable]
    public class LimanVerisi
    {
        public double para, kasa, toplam;
        public int rihtim = 1, vinc = 1, saha = 1, tasima = 1;
        public int iskele = 1;                   // yan yana yanaşma yeri sayısı (şehir başına sıfırlanır)
        public List<IskeleKayit> iskeleler = new();   // iskele başına dal seviyeleri
        public int insaatYer = -1, insaatDal = -1;    // süren inşaat (tek ekip); dal 3 = yeni iskele
        public double insaatKalan, insaatToplam;
        public int ftue;   // ilk 10 dakika adımı (5 = bitti)
        public long sonKayitUnix;
        public int surum = 2;                    // 1: M1-M2 kaydı (meta yok)
        public MetaVerisi meta = new();
        public MagazaVerisi magaza = new();
        public OfisVerisi ofis = new();
        public EtkinlikVerisi etkinlik = new();
        public List<string> rehber = new();   // gösterilmiş rehber konuşmaları
        [NonSerialized] public Carpan c = new();   // MetaServisi.Hesapla doldurur
        /// Eski/eksik kaydı tamamlar (JsonUtility eksik alanları boş bırakabilir).
        public void Gocu()
        {
            meta ??= new MetaVerisi(); c ??= new Carpan(); magaza ??= new MagazaVerisi(); ofis ??= new OfisVerisi(); etkinlik ??= new EtkinlikVerisi(); rehber ??= new(); if (iskele < 1) iskele = 1;
            iskeleler ??= new(); while (iskeleler.Count < iskele) iskeleler.Add(new IskeleKayit());
            if (magaza.reklamSayac == null || magaza.reklamSayac.Length < 9) magaza.reklamSayac = Boyut(magaza.reklamSayac, 9, 0);
            magaza.alinanlar ??= new(); magaza.kozmetik ??= new(); magaza.islemler ??= new();
            var m = meta;
            if (m.agac == null || m.agac.Length < 7) m.agac = Boyut(m.agac, 7, 0);
            if (m.atama == null || m.atama.Length < 5) m.atama = Boyut(m.atama, 5, -1);
            if (m.sayac == null || m.sayac.Length < 8) { var a = new double[8]; m.sayac?.CopyTo(a, 0); m.sayac = a; }
            if (m.basarim == null || m.basarim.Length < 8) m.basarim = Boyut(m.basarim, 8, 0);
            m.kaptanlar ??= new(); m.gunluk ??= new(); m.haftalik ??= new(); m.defter ??= new();
            if (m.limanOdulSv < 1) m.limanOdulSv = 1;
            if (surum < 2) { m.limanOdulSv = MetaServisi.LimanSeviye(this); surum = 2; }   // eski kayıtta geçmiş seviye ödülleri tekrar verilmez
        }
        static int[] Boyut(int[] a, int n, int bos) { var b = new int[n]; for (int i = 0; i < n; i++) b[i] = a != null && i < a.Length ? a[i] : bos; return b; }
        public int Seviye(Birim b) => b switch { Birim.Rihtim => rihtim, Birim.Vinc => vinc, Birim.Saha => saha, _ => tasima };
        public void Arttir(Birim b) { switch (b) { case Birim.Rihtim: rihtim++; break; case Birim.Vinc: vinc++; break; case Birim.Saha: saha++; break; default: tasima++; break; } }
    }

    /// Liman simülasyonu: sabit adımlı akış. Her iskele (yanaşma yeri) kendi gemisini taşır; vinç kapasitesi
    /// boşaltan gemilere paylaştırılır, saha ve taşıma ortaktır. Görsel katman durumu okur (gemi aşaması, doluluk, kasa).
    public class LimanSim
    {
        public enum GemiAsama { Yok, Gelis, Yanasik, Ayrilis }
        public class Yanasma
        {
            public GemiAsama asama = GemiAsama.Yok;
            public double asamaSayac, gemiKalan, gemiKapasite, yanasmaSure, kaldirmaBonus = 1;
            public bool vip, sogutmali; public int sinif;
        }
        public readonly LimanVerisi v;
        public readonly List<Yanasma> yerler = new();
        /// Arayüzün izlediği iskele (en son yanaşan gemi). Tek gemili eski alanlar bunu gösterir.
        public int odak;
        /// Son GemiGeldi / GemiAyrildi olayının iskelesi.
        public int sonOlayYer;
        Yanasma O => yerler[Math.Min(odak, yerler.Count - 1)];
        public GemiAsama asama => O.asama;
        public double gemiKalan => O.gemiKalan;
        public double gemiKapasite => O.gemiKapasite;
        public double yanasmaSure => O.yanasmaSure;
        public bool aktifVip => O.vip;
        public bool aktifSogutmali => O.sogutmali;
        public int gemiSinif => O.sinif;
        public double kaldirmaBonus { get => O.kaldirmaBonus; set => O.kaldirmaBonus = value; }

        public double gemiSayac, saha;
        public int kuyruk;   // açıkta bekleyen gemi sayısı (en fazla 2)
        // olay etkileri (OlayYoneticisi ve mini etkileşimler ayarlar)
        public double vincCarpan = 1, gelisCarpan = 1;   // gelisCarpan < 1: sis ya da gecikme (gemiler seyrek gelir)
        public double tasimaCarpan = 1, buzCarpan = 1;   // gümrük denetimi; buzlanma ve tehlikeli kargo (vinç)
        public double zaman;   // simülasyon saati (gelgit)
        public bool siradakiVip, siradakiSogutmali;
        public const double VipEkCarpan = 2, SogutmaliEkCarpan = 1, SogutmaliLimit = 60;
        public struct GemiOzet { public bool vip, sogutmali, zamaninda; public double bonus; }
        public event Action<GemiOzet> GemiBosaldi;
        public event Action<int> GemiGeldi;      // sınıf (iskele: sonOlayYer)
        public event Action GemiAyrildi;         // iskele: sonOlayYer
        public event Action<int> GemiYanasti;    // iskele (odak buraya geçer)
        public event Action<int, int> InsaatBitti;   // iskele, dal (3 = yeni iskele)
        public event Action<double> Tasindi;     // taşınan konteyner sayısı (kesirli)
        public double SonBosaltmaHizi, SonTasimaHizi;

        public LimanSim(LimanVerisi veri) { v = veri; YerleriEsitle(); }
        public double SahaKap => Ekonomi.SahaKapasite(v.saha);
        public double SahaDoluluk => saha / SahaKap;
        public bool Bosaltiyor(int i) => i < yerler.Count && yerler[i].asama == GemiAsama.Yanasik && yerler[i].gemiKalan > 0 && saha < SahaKap;
        public bool HerhangiBosaltiyor { get { for (int i = 0; i < yerler.Count; i++) if (Bosaltiyor(i)) return true; return false; } }
        void YerleriEsitle() { while (yerler.Count < Ekonomi.Iskele(v)) yerler.Add(new Yanasma()); v.iskeleler ??= new(); while (v.iskeleler.Count < Ekonomi.Iskele(v)) v.iskeleler.Add(new IskeleKayit()); }
        /// Franchise ya da sıfırlama: tüm iskeleler boş, saha boş.
        public void Sifirla() { yerler.Clear(); YerleriEsitle(); saha = 0; kuyruk = 0; gemiSayac = 0; odak = 0; vincCarpan = gelisCarpan = tasimaCarpan = buzCarpan = 1; }

        public void Adim(double dt)
        {
            YerleriEsitle(); InsaatIlerle(dt);
            // gemi gelişleri boşaltmadan bağımsız: açıkta sıraya girer
            zaman += dt; gemiSayac += dt;
            if (gemiSayac >= Ekonomi.GemiAralikV(v) / (gelisCarpan * Ekonomi.Gelgit(v, zaman))) { gemiSayac = 0; kuyruk = Math.Min(2, kuyruk + 1); }
            for (int i = 0; i < yerler.Count; i++)
            {
                var y = yerler[i];
                switch (y.asama)
                {
                    case GemiAsama.Yok:
                        if (kuyruk > 0 && Ekonomi.IskeleHazir(v, i))
                        {
                            kuyruk--; y.asama = GemiAsama.Gelis; y.asamaSayac = 0; y.vip = siradakiVip; y.sogutmali = siradakiSogutmali; siradakiVip = siradakiSogutmali = false;
                            y.kaldirmaBonus = 1; y.yanasmaSure = 0; y.sinif = Ekonomi.GemiSinifi(v.rihtim); y.gemiKapasite = y.gemiKalan = Ekonomi.GemiKapasite(v.rihtim);
                            sonOlayYer = i; GemiGeldi?.Invoke(y.sinif);
                        }
                        break;
                    case GemiAsama.Gelis:
                        y.asamaSayac += dt; if (y.asamaSayac >= Ekonomi.GelisSure * Ekonomi.PalamarEtki[Ekonomi.IskeleK(v, i).palamar - 1]) { y.asama = GemiAsama.Yanasik; odak = i; GemiYanasti?.Invoke(i); }
                        break;
                    case GemiAsama.Yanasik:
                        y.yanasmaSure += dt;
                        if (y.gemiKalan <= 0)
                        {
                            // olay bonusları: VIP (+2 kat) ve zamanında soğutmalı (+1 kat), doğrudan kasaya
                            var o = new GemiOzet { vip = y.vip, sogutmali = y.sogutmali, zamaninda = y.yanasmaSure <= SogutmaliLimit };
                            double temel = y.gemiKapasite * Ekonomi.KonteynerDeger(v);
                            if (y.vip) o.bonus += temel * VipEkCarpan * v.c.vip;
                            if (y.sogutmali && o.zamaninda) o.bonus += temel * SogutmaliEkCarpan * v.c.sogutmali * v.c.etkSogBonus;
                            if (o.bonus > 0) { v.kasa += o.bonus; v.toplam += o.bonus; }
                            if (y.vip || y.sogutmali) GemiBosaldi?.Invoke(o);
                            y.vip = y.sogutmali = false;
                            y.asama = GemiAsama.Ayrilis; y.asamaSayac = 0; sonOlayYer = i; GemiAyrildi?.Invoke();
                            if (odak == i) for (int j = 0; j < yerler.Count; j++) if (yerler[j].asama == GemiAsama.Yanasik) { odak = j; break; }
                        }
                        break;
                    case GemiAsama.Ayrilis:
                        y.asamaSayac += dt; if (y.asamaSayac >= Ekonomi.AyrilisSure * Ekonomi.PalamarEtki[Ekonomi.IskeleK(v, i).palamar - 1]) y.asama = GemiAsama.Yok;
                        break;
                }
            }
            // boşaltma: toplam vinç hızı boşaltan gemilere eşit paylaşılır (mükemmel kaldırma o geminin payını büyütür);
            // gemide kalan ve sahadaki boş yer sınırlar
            int n = 0; for (int i = 0; i < yerler.Count; i++) if (yerler[i].asama == GemiAsama.Yanasik && yerler[i].gemiKalan > 0) n++;
            double toplamB = 0, dogrudan = 0;
            if (n > 0)
            {
                // her iskele kendi vinç rayıyla; doğrudan yükleme payı sahaya uğramadan kasaya gider
                double pay = Ekonomi.VincHizTaban(v) * vincCarpan * buzCarpan * dt / n;
                for (int i = 0; i < yerler.Count; i++)
                {
                    var y = yerler[i]; if (y.asama != GemiAsama.Yanasik || y.gemiKalan <= 0) continue;
                    var k = Ekonomi.IskeleK(v, i); double d = Ekonomi.DogrudanEtki[k.dogrudan - 1];
                    double b = Math.Min(pay * Ekonomi.RayEtki[k.ray - 1] * y.kaldirmaBonus, Math.Min(y.gemiKalan, Math.Max(0, SahaKap - saha) / (1 - d)));
                    y.gemiKalan -= b; saha += b * (1 - d); dogrudan += b * d; toplamB += b;
                }
            }
            if (dogrudan > 0) { var kz = dogrudan * Ekonomi.KonteynerDeger(v); v.kasa = Math.Min(Ekonomi.KasaTavan(v), v.kasa + kz); v.toplam += kz; Tasindi?.Invoke(dogrudan); }
            SonBosaltmaHizi = dt > 0 ? toplamB / dt : 0;
            // taşıma: sahadan çıkış → kasa
            double t = Math.Min(Ekonomi.TasimaHizV(v) * tasimaCarpan * dt, saha); saha -= t;
            SonTasimaHizi = dt > 0 ? t / dt : 0;
            if (t > 0) { var kazanc = t * Ekonomi.KonteynerDeger(v); v.kasa = Math.Min(Ekonomi.KasaTavan(v), v.kasa + kazanc); v.toplam += kazanc; Tasindi?.Invoke(t); }
        }

        public double KasaTopla() { var k = Math.Floor(v.kasa); v.kasa -= k; v.para += k; return k; }
        public bool Yukselt(Birim b)
        {
            var c = Ekonomi.Maliyet(v, b); if (v.para < c) return false;
            v.para -= c; v.Arttir(b); return true;
        }
        /// Yeni iskele kur: rıhtım seviyesi eşiği, şehrin iskele sınırı, boş inşaat ekibi. İnşaat bitene kadar iskele çalışmaz.
        public bool IskeleKur()
        {
            if (!Ekonomi.IskeleAcik(v) || v.insaatYer >= 0) return false; var c = Ekonomi.IskeleMaliyet(v); if (v.para < c) return false;
            v.para -= c; v.iskele = Ekonomi.Iskele(v) + 1; YerleriEsitle(); InsaatBaslat(v.iskele - 1, Ekonomi.DalYeni); return true;
        }
        /// İskele dalı yükselt (süreli; bitene kadar eski seviyeyle çalışır).
        public bool DalYukselt(int yer, int dal)
        {
            if (yer >= Ekonomi.Iskele(v) || dal < 0 || dal > 2 || v.insaatYer >= 0 || !Ekonomi.IskeleHazir(v, yer) || Ekonomi.DalSv(v, yer, dal) >= Ekonomi.DalMax) return false;
            var c = Ekonomi.DalMaliyet(v, yer, dal); if (v.para < c) return false;
            v.para -= c; InsaatBaslat(yer, dal); return true;
        }
        void InsaatBaslat(int yer, int dal)
        {
            v.insaatYer = yer; v.insaatDal = dal; v.insaatToplam = v.insaatKalan = Ekonomi.InsaatSure(v, yer, dal);
            if (v.insaatKalan <= 0) InsaatBitir();
        }
        /// Süreyi ilerletir (oyun içinde dt, çevrimdışında geçen süre, reklamla 30 dk).
        public void InsaatIlerle(double sn) { if (v.insaatYer < 0) return; v.insaatKalan -= sn; if (v.insaatKalan <= 0) InsaatBitir(); }
        public void InsaatBitir()
        {
            if (v.insaatYer < 0) return; int yer = v.insaatYer, dal = v.insaatDal; var k = Ekonomi.IskeleK(v, yer);
            if (dal == 0) k.ray++; else if (dal == 1) k.palamar++; else if (dal == 2) k.dogrudan++;
            v.insaatYer = v.insaatDal = -1; v.insaatKalan = 0; InsaatBitti?.Invoke(yer, dal);
        }
    }
}
