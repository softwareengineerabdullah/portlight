using System;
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

        public static double Maliyet(Birim b, int seviye) => Math.Ceiling(TabanMaliyet[(int)b] * Math.Pow(MaliyetBuyume, seviye - 1) * (1 + Math.Floor(seviye / 25.0) * 1.5));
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
        public static double KonteynerDeger(LimanVerisi v) => 2.5 * Math.Pow(1.12, v.rihtim - 1) * (1 + 0.35 * GemiSinifi(v.rihtim)) * SahaBonus(v.saha);
        public static double SahaBonus(int sahaSv) => 1 + 0.08 * (sahaSv - 1);
        public const double GelisSure = 6, AyrilisSure = 4;   // görsel yanaşma/ayrılma süreleri (sn)
        public const double CevrimdisiOran = 0.6, CevrimdisiSaat = 4;

        /// Gemi tarafının arz hızı (konteyner/sn). Gemiler boşaltma sürerken açıkta sıraya girer (en fazla 2),
        /// bu yüzden arz yalnızca geliş sıklığı + yanaşma/ayrılma süresi ve gemi kapasitesine bağlıdır.
        public static double GemiArz(LimanVerisi v) => GemiKapasite(v.rihtim) / (GemiAralik(v.rihtim) + GelisSure + AyrilisSure);
        /// Kararlı durumda limanın verimi (konteyner/sn) = zincirin en yavaş halkası.
        public static double Verim(LimanVerisi v) => Math.Min(GemiArz(v), Math.Min(VincHiz(v.vinc), TasimaHiz(v.tasima)));
        public static double GelirSn(LimanVerisi v) => Verim(v) * KonteynerDeger(v);
        public static double KasaTavan(LimanVerisi v) => Math.Max(60, GelirSn(v) * 600);

        /// Darboğaz: verimi sınırlayan en yavaş halka (rıhtım, vinç, taşıma). Saha bir değer yükseltmesidir, darboğaz olmaz;
        /// saha dolması taşımanın yavaş olduğunun belirtisidir.
        public static Birim Darbogaz(LimanVerisi v, double sahaDoluluk = 0)
        {
            double g = GemiArz(v), vi = VincHiz(v.vinc), t = TasimaHiz(v.tasima);
            if (t <= g && t <= vi) return Birim.Tasima;
            if (vi <= g) return Birim.Vinc;
            return Birim.Rihtim;
        }

        public static double CevrimdisiKazanc(LimanVerisi v, double sn) => GelirSn(v) * Math.Min(sn, CevrimdisiSaat * 3600) * CevrimdisiOran;

        public static string Sayi(double n)
        {
            var c = CultureInfo.InvariantCulture;
            if (n < 1000) return n < 10 ? Math.Round(n, 1).ToString("0.#", c) : Math.Floor(n).ToString("0", c);
            string[] ek = { "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" }; int i = -1;
            while (n >= 1000 && i < ek.Length - 1) { n /= 1000; i++; }
            return (n >= 100 ? n.ToString("0", c) : n >= 10 ? n.ToString("0.0", c) : n.ToString("0.00", c)) + ek[i];
        }
    }

    /// Kaydedilen oyun durumu.
    [Serializable]
    public class LimanVerisi
    {
        public double para, kasa, toplam;
        public int rihtim = 1, vinc = 1, saha = 1, tasima = 1;
        public int ftue;   // ilk 10 dakika adımı (5 = bitti)
        public long sonKayitUnix;
        public int Seviye(Birim b) => b switch { Birim.Rihtim => rihtim, Birim.Vinc => vinc, Birim.Saha => saha, _ => tasima };
        public void Arttir(Birim b) { switch (b) { case Birim.Rihtim: rihtim++; break; case Birim.Vinc: vinc++; break; case Birim.Saha: saha++; break; default: tasima++; break; } }
    }

    /// Liman simülasyonu: sabit adımlı akış. Görsel katman durumu okur (gemi aşaması, doluluk, kasa).
    public class LimanSim
    {
        public enum GemiAsama { Yok, Gelis, Yanasik, Ayrilis }
        public readonly LimanVerisi v;
        public GemiAsama asama = GemiAsama.Yok;
        public double gemiSayac, asamaSayac, gemiKalan, gemiKapasite, saha;
        public int kuyruk;   // açıkta bekleyen gemi sayısı (en fazla 2)
        // olay etkileri (OlayYoneticisi ve mini etkileşimler ayarlar)
        public double vincCarpan = 1, kaldirmaBonus = 1;
        public bool siradakiVip, siradakiSogutmali, aktifVip, aktifSogutmali;
        public double yanasmaSure;   // bu geminin rıhtımda geçirdiği süre
        public const double VipEkCarpan = 2, SogutmaliEkCarpan = 1, SogutmaliLimit = 60;
        public struct GemiOzet { public bool vip, sogutmali, zamaninda; public double bonus; }
        public event Action<GemiOzet> GemiBosaldi;
        public int gemiSinif;
        public event Action<int> GemiGeldi;      // sınıf
        public event Action GemiAyrildi;
        public event Action<double> Tasindi;     // taşınan konteyner sayısı (kesirli)
        public double SonBosaltmaHizi, SonTasimaHizi;

        public LimanSim(LimanVerisi veri) { v = veri; }
        public double SahaKap => Ekonomi.SahaKapasite(v.saha);
        public double SahaDoluluk => saha / SahaKap;
        public bool Bosaltiyor => asama == GemiAsama.Yanasik && gemiKalan > 0 && saha < SahaKap;

        public void Adim(double dt)
        {
            // gemi gelişleri boşaltmadan bağımsız: açıkta sıraya girer
            gemiSayac += dt;
            if (gemiSayac >= Ekonomi.GemiAralik(v.rihtim)) { gemiSayac = 0; kuyruk = Math.Min(2, kuyruk + 1); }
            switch (asama)
            {
                case GemiAsama.Yok:
                    if (kuyruk > 0) { kuyruk--; asama = GemiAsama.Gelis; asamaSayac = 0; aktifVip = siradakiVip; aktifSogutmali = siradakiSogutmali; siradakiVip = siradakiSogutmali = false; kaldirmaBonus = 1; yanasmaSure = 0; gemiSinif = Ekonomi.GemiSinifi(v.rihtim); gemiKapasite = gemiKalan = Ekonomi.GemiKapasite(v.rihtim); GemiGeldi?.Invoke(gemiSinif); }
                    break;
                case GemiAsama.Gelis:
                    asamaSayac += dt; if (asamaSayac >= Ekonomi.GelisSure) asama = GemiAsama.Yanasik;
                    break;
                case GemiAsama.Yanasik:
                    yanasmaSure += dt;
                    if (gemiKalan <= 0)
                    {
                        // olay bonusları: VIP (+2 kat) ve zamanında soğutmalı (+1 kat), doğrudan kasaya
                        var o = new GemiOzet { vip = aktifVip, sogutmali = aktifSogutmali, zamaninda = yanasmaSure <= SogutmaliLimit };
                        double temel = gemiKapasite * Ekonomi.KonteynerDeger(v);
                        if (aktifVip) o.bonus += temel * VipEkCarpan;
                        if (aktifSogutmali && o.zamaninda) o.bonus += temel * SogutmaliEkCarpan;
                        if (o.bonus > 0) { v.kasa += o.bonus; v.toplam += o.bonus; }
                        if (aktifVip || aktifSogutmali) GemiBosaldi?.Invoke(o);
                        aktifVip = aktifSogutmali = false;
                        asama = GemiAsama.Ayrilis; asamaSayac = 0; GemiAyrildi?.Invoke();
                    }
                    break;
                case GemiAsama.Ayrilis:
                    asamaSayac += dt; if (asamaSayac >= Ekonomi.AyrilisSure) asama = GemiAsama.Yok;
                    break;
            }
            // boşaltma: vinç hızı, gemide kalan ve sahadaki boş yer sınırlar
            double b = 0;
            if (asama == GemiAsama.Yanasik) { b = Math.Min(Ekonomi.VincHiz(v.vinc) * vincCarpan * kaldirmaBonus * dt, Math.Min(gemiKalan, Math.Max(0, SahaKap - saha))); gemiKalan -= b; saha += b; }
            SonBosaltmaHizi = dt > 0 ? b / dt : 0;
            // taşıma: sahadan çıkış → kasa
            double t = Math.Min(Ekonomi.TasimaHiz(v.tasima) * dt, saha); saha -= t;
            SonTasimaHizi = dt > 0 ? t / dt : 0;
            if (t > 0) { var kazanc = t * Ekonomi.KonteynerDeger(v); v.kasa = Math.Min(Ekonomi.KasaTavan(v), v.kasa + kazanc); v.toplam += kazanc; Tasindi?.Invoke(t); }
        }

        public double KasaTopla() { var k = Math.Floor(v.kasa); v.kasa -= k; v.para += k; return k; }
        public bool Yukselt(Birim b)
        {
            var c = Ekonomi.Maliyet(b, v.Seviye(b)); if (v.para < c) return false;
            v.para -= c; v.Arttir(b); return true;
        }
    }
}
