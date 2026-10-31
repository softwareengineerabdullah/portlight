using System;
using System.Collections.Generic;

namespace Portlight
{
    /// Ödüllü reklam yerleri (GDD §9.1). Hepsi isteğe bağlı; zorla geçiş reklamı yok.
    public enum Reklam { Yatirimci = 0, Cevrimdisi = 1, VipAninda = 2, HavaRaporu = 3, SeriKoruma = 4, Sandik = 5, Insaat = 6, Ajan = 7, CiftPuan = 8 }
    public enum OdulTur { Elmas, Kaptan, Kozmetik }

    [Serializable]
    public class MagazaVerisi
    {
        public long reklamGun = -1; public int[] reklamSayac = new int[9];
        public long seriKorumaHafta = -1;
        public long yatBitis, x2Bitis, havaBitis;     // unix sn
        public long ilkAcilis, sehirPaketBitis;        // süreli teklifler
        public bool limanIzni;
        public List<string> alinanlar = new();         // tek seferlik ürünler
        public List<string> kozmetik = new();
        public List<string> islemler = new();          // verilmiş mağaza işlem kimlikleri (yeniden teslimde çift vermeyi önler)          // açılmış kozmetik kimlikleri (görünümleri M4 adım 8)
        public int sezonNo = -1; public double sezonXp; public bool sezonPremium;
        public int sezonUcretsiz, sezonPremiumAlinan;  // alınmış kademe sayısı (sırayla alınır)
    }

    public class Urun { public string id; public bool tekSeferlik; public int elmas; public double tlFiyat; }
    public struct SezonOdul { public OdulTur tur; public int miktar; public string kozmetik; }

    /// Ödüllü reklam sınırları, mağaza ürünleri ve sezon (GDD §9, §7.7). Saf C#; zaman unix sn ve gün olarak dışarıdan gelir.
    /// Reklamın kendisini (SDK) ReklamSaglayici gösterir; bu sınıf yalnızca hak, sınır ve ödülü yönetir.
    public class MonetizeServisi
    {
        public const string Onek = "com.tolakstudio.portlight.";
        public static readonly int[] GunlukSinir = { 6, 99, 99, 3, 99, 1, 6, 1, 1 };   // inşaat: günde 6 kez −30 dk   // VIP ve çevrimdışı: olay başına 1 (arayüz denetler); seri koruma haftada 1
        public const int YatSure = 15 * 60, HavaSure = 20 * 60, HosgeldinSure = 48 * 3600, SehirPaketSure = 24 * 3600, X2PaketSure = 3 * 86400;
        public const double LimanIzniCarpan = 1.5;
        public static readonly Urun[] Urunler =
        {
            new() { id = "hosgeldin", tekSeferlik = true, tlFiyat = 79.99 },
            new() { id = "limanizni", tekSeferlik = true, tlFiyat = 249.99 },
            new() { id = "sezon", tekSeferlik = false, tlFiyat = 149.99 },
            new() { id = "elmas100", elmas = 100, tlFiyat = 34.99 }, new() { id = "elmas350", elmas = 350, tlFiyat = 99.99 },
            new() { id = "elmas850", elmas = 850, tlFiyat = 199.99 }, new() { id = "elmas1900", elmas = 1900, tlFiyat = 399.99 },
            new() { id = "elmas4500", elmas = 4500, tlFiyat = 699.99 },
            new() { id = "sehirpaket", tekSeferlik = false, tlFiyat = 129.99 },
            new() { id = "destek", tekSeferlik = false, tlFiyat = 19.99 },
        };
        // sezon: 28 gün, 30 kademe. Ücretsiz şerit aktif oyuncunun ~25 günde bitireceği XP'ye göre (günlük görev ~400 XP/gün + haftalık).
        public const int SezonGun = 28, SezonKademe = 30, KademeXp = 450;
        public const long SezonBaslangicGun = 20758;   // 1 Kasım 2026 (unix gün)
        public const int XpGorev = 100, XpBonus = 100, XpSozlesme = 300, XpBasarim = 50;

        public readonly LimanVerisi v; readonly MetaServisi meta;
        MagazaVerisi D => v.magaza;
        public event Action<string> Bildirim;

        public MonetizeServisi(LimanVerisi veri, MetaServisi m)
        {
            v = veri; meta = m; v.Gocu();
            m.SezonXp += xp => { if (sonGun > 0) SezonKontrol(sonGun); D.sezonXp += xp; };
        }

        // ------------------------------------------------------------ zaman
        long sonGun, sonUnix;
        /// Her karede: gün değişimi ve geçici gelir çarpanı.
        public void Adim(long unix, long gun)
        {
            sonUnix = unix; sonGun = gun;
            if (D.ilkAcilis == 0) D.ilkAcilis = unix;
            if (D.reklamGun != gun) { D.reklamGun = gun; Array.Clear(D.reklamSayac, 0, D.reklamSayac.Length); }
            SezonKontrol(gun);
            v.c.gecici = GeciciCarpan(unix);
        }
        /// ×2 kaynakları (yatırımcı reklamı, hoş geldin paketi) üst üste binmez.
        public double GeciciCarpan(long unix) => unix < D.yatBitis || unix < D.x2Bitis ? 2 : 1;
        public long YatKalan => Math.Max(0, D.yatBitis - sonUnix);
        public bool HavaKorumasi(long unix) => unix < D.havaBitis;

        // ------------------------------------------------------------ ödüllü reklam
        public int Kalan(Reklam r) => r == Reklam.SeriKoruma ? (D.seriKorumaHafta == Hafta(sonGun) ? 0 : 1) : Math.Max(0, GunlukSinir[(int)r] - D.reklamSayac[(int)r]);
        public bool Uygun(Reklam r) => Kalan(r) > 0 && (r != Reklam.SeriKoruma || v.meta.kurtarilabilirSeri > 0);
        /// Liman İzni varsa reklam izlenmeden ödül verilir.
        public bool ReklamsizAl => D.limanIzni;
        static long Hafta(long gun) => (gun + 3) / 7;

        /// Reklam izlendi (ya da Liman İzni ile atlandı): sınırı say ve ödülü ver. Ödülün sahneye dokunan kısmını (VIP, hava) oyun katmanı uygular.
        public bool OdulVer(Reklam r, double cevrimdisiTutar = 0)
        {
            if (!Uygun(r)) return false;
            if (r == Reklam.SeriKoruma) D.seriKorumaHafta = Hafta(sonGun); else D.reklamSayac[(int)r]++;
            switch (r)
            {
                case Reklam.Yatirimci: D.yatBitis = Math.Max(D.yatBitis, sonUnix) + YatSure; v.c.gecici = 2; Bildirim?.Invoke("rek.yat"); break;
                case Reklam.Cevrimdisi: v.kasa += cevrimdisiTutar; v.toplam += cevrimdisiTutar; break;
                case Reklam.HavaRaporu: D.havaBitis = sonUnix + HavaSure; Bildirim?.Invoke("rek.hava"); break;
                case Reklam.SeriKoruma: meta.SeriKurtar(); Bildirim?.Invoke("rek.seri"); break;
                case Reklam.Sandik: { var id = meta.SandikAc(new Random(), true); Bildirim?.Invoke("kap.yeni|" + MetaServisi.Kaptanlar[id].ad); break; }
            }
            return true;
        }

        // ------------------------------------------------------------ mağaza
        public static Urun Urun(string id) => Array.Find(Urunler, u => u.id == id);
        public bool Sahip(string id) => D.alinanlar.Contains(id);
        /// Ürün şu an satın alınabilir mi (tek seferlik alınmadıysa, süreli teklif süresindeyse).
        public bool Satista(string id, long unix)
        {
            var u = Urun(id); if (u == null || (u.tekSeferlik && Sahip(id))) return false;
            if (id == "hosgeldin") return unix - D.ilkAcilis < HosgeldinSure;
            if (id == "sehirpaket") return unix < D.sehirPaketBitis;
            if (id == "sezon") return !D.sezonPremium;
            return true;
        }
        public long TeklifKalan(string id, long unix) => id == "hosgeldin" ? Math.Max(0, D.ilkAcilis + HosgeldinSure - unix) : id == "sehirpaket" ? Math.Max(0, D.sehirPaketBitis - unix) : 0;
        /// Yeni şehir açılınca 24 saatlik şehir paketi teklifi başlar (MetaServisi.Franchise sonrası çağrılır).
        public void SehirAcildi(long unix) => D.sehirPaketBitis = unix + SehirPaketSure;

        /// Mağazadan onaylı satın alma geldi: içeriği ver. Aynı tek seferlik ürün ikinci kez verilmez (geri yükleme güvenli).
        public bool Ver(string id, long unix, Random r, string islem = null)
        {
            var u = Urun(id); if (u == null) return false;
            if (!string.IsNullOrEmpty(islem))
            {
                if (D.islemler.Contains(islem)) return false;
                D.islemler.Add(islem); if (D.islemler.Count > 200) D.islemler.RemoveAt(0);
            }
            if (u.tekSeferlik && Sahip(id)) return false;
            if (u.tekSeferlik) D.alinanlar.Add(id);
            if (u.elmas > 0) v.meta.elmas += u.elmas;
            switch (id)
            {
                case "hosgeldin":
                    v.meta.elmas += 300; D.x2Bitis = Math.Max(D.x2Bitis, unix) + X2PaketSure;
                    KaptanVer(Nadirlik.Epik, r); break;
                case "limanizni": D.limanIzni = true; break;
                case "sezon": D.sezonPremium = true; break;
                case "sehirpaket": v.meta.elmas += 200; KaptanVer(Nadirlik.Nadir, r); KozmetikVer("boya.sehir" + v.meta.sehir); D.sehirPaketBitis = 0; break;
                case "destek": KozmetikVer("marti"); break;
            }
            meta.Hesapla(); return true;
        }
        int KaptanVer(Nadirlik nadir, Random r)
        {
            var havuz = Array.FindAll(MetaServisi.Kaptanlar, k => k.nadir == nadir);
            var id = havuz[r.Next(havuz.Length)].id; meta.KaptanEkle(id); if (meta.Atanan(MetaServisi.Kaptanlar[id].rol) < 0) meta.Ata(id); return id;
        }
        void KozmetikVer(string id) { if (!D.kozmetik.Contains(id)) D.kozmetik.Add(id); }

        // ------------------------------------------------------------ sezon
        public static int SezonNo(long gun) => (int)Math.Max(0, (gun - SezonBaslangicGun) / SezonGun);
        public static long SezonBitisGun(long gun) => SezonBaslangicGun + (SezonNo(gun) + 1L) * SezonGun;
        void SezonKontrol(long gun)
        {
            int no = SezonNo(gun); if (D.sezonNo == no) return;
            D.sezonNo = no; D.sezonXp = 0; D.sezonPremium = false; D.sezonUcretsiz = D.sezonPremiumAlinan = 0;
        }
        public int SezonSeviye => (int)Math.Min(SezonKademe, D.sezonXp / KademeXp);
        public double SezonIlerleme => SezonSeviye >= SezonKademe ? 1 : D.sezonXp % KademeXp / KademeXp;

        /// Kademe ödülleri (1..30). Ücretsiz: elmas, her 5. kademede kaptan; 30. kademe Epik kaptan.
        /// Premium: daha çok elmas, her 3. kademede kozmetik, 10/20/30'da kaptan.
        public static SezonOdul Odul(int kademe, bool premium)
        {
            if (!premium)
            {
                if (kademe == SezonKademe) return new SezonOdul { tur = OdulTur.Kaptan, miktar = (int)Nadirlik.Epik };
                if (kademe % 5 == 0) return new SezonOdul { tur = OdulTur.Kaptan, miktar = (int)Nadirlik.Nadir };
                return new SezonOdul { tur = OdulTur.Elmas, miktar = 10 + kademe / 3 * 2 };
            }
            if (kademe % 10 == 0) return new SezonOdul { tur = OdulTur.Kaptan, miktar = kademe == SezonKademe ? (int)Nadirlik.Efsane : (int)Nadirlik.Epik };
            if (kademe % 3 == 0) return new SezonOdul { tur = OdulTur.Kozmetik, kozmetik = $"sezon.{kademe / 3}" };
            return new SezonOdul { tur = OdulTur.Elmas, miktar = 30 + kademe };
        }
        public bool SezonAlinabilir(bool premium) => premium ? D.sezonPremium && D.sezonPremiumAlinan < SezonSeviye : D.sezonUcretsiz < SezonSeviye;
        /// Sıradaki alınmamış kademenin ödülünü verir.
        public bool SezonAl(bool premium, Random r)
        {
            if (!SezonAlinabilir(premium)) return false;
            int k = (premium ? ++D.sezonPremiumAlinan : ++D.sezonUcretsiz);
            var o = Odul(k, premium);
            switch (o.tur)
            {
                case OdulTur.Elmas: v.meta.elmas += o.miktar; break;
                case OdulTur.Kaptan:
                    KaptanVer((Nadirlik)o.miktar, r); break;
                case OdulTur.Kozmetik: KozmetikVer(o.kozmetik); break;
            }
            return true;
        }
    }
}
