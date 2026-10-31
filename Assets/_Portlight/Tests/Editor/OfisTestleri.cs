using NUnit.Framework;
using Portlight;

public class OfisTestleri
{
    static (LimanVerisi, MetaServisi, LimanSim, OfisServisi) Kur(int rihtim = 60)
    {
        var v = new LimanVerisi { rihtim = rihtim, vinc = rihtim, saha = rihtim, tasima = rihtim, para = 1e30 };
        var m = new MetaServisi(v); var s = new LimanSim(v); var o = new OfisServisi(v, m, s); return (v, m, s, o);
    }
    [Test] public void OfisLimanSeviyesiyleAcilir()
    {
        var (v, m, s, o) = Kur(1); Assert.IsFalse(o.Kur(), "Liman Sv 4'ten önce ofis yok");
        (v, m, s, o) = Kur(); Assert.IsTrue(o.Kur()); Assert.AreEqual(1, v.ofis.sv); Assert.IsTrue(o.Yukselt()); Assert.AreEqual(2, v.ofis.sv);
    }
    [Test] public void MusteriGelirVePazarlik()
    {
        var (v, m, s, o) = Kur(); o.Kur(); o.Adim(30);
        Assert.AreEqual(1, v.ofis.bekleyen.Count, "ilk müşteri kısa sürede gelir");
        var mu = v.ofis.bekleyen[0]; Assert.Greater(mu.tavan, mu.taban);
        Assert.AreEqual(OfisServisi.Sonuc.Kabul, o.Teklif(0, 0), "taban fiyat hep kabul");
        Assert.AreEqual(1, v.ofis.sozlesmeler.Count);
    }
    [Test] public void FazlaIsteyinceKarsiTeklifVeyaGider()
    {
        var (v, m, s, o) = Kur(); o.Kur(); o.Adim(30); var mu = v.ofis.bekleyen[0]; int sabir = mu.sabir;
        var r = o.Teklif(0, 5);   // %500 zam: kesin tavanın üstü
        if (sabir > 1) { Assert.AreEqual(OfisServisi.Sonuc.KarsiTeklif, r); Assert.Greater(mu.karsi, mu.taban); Assert.LessOrEqual(mu.karsi, mu.tavan); Assert.AreEqual(OfisServisi.Sonuc.Kabul, o.KarsiKabul(0)); }
        else Assert.AreEqual(OfisServisi.Sonuc.Gitti, r);
    }
    [Test] public void SozlesmeTasimaylaDolarVeOder()
    {
        var (v, m, s, o) = Kur(); o.Kur(); o.Adim(30); o.Teklif(0, 0);
        double once = v.kasa; var soz = v.ofis.sozlesmeler[0];
        for (int i = 0; i < 20 * 3600 && v.ofis.sozlesmeler.Count > 0; i++) { s.Adim(0.05); o.Adim(0.05); }
        Assert.AreEqual(1, v.ofis.tamamlanan, "verimli limanda sözleşme süresinde biter"); Assert.Greater(v.kasa, once);
    }
    [Test] public void IhaleKosulVeKazanma()
    {
        var (v, m, s, o) = Kur(400); o.Kur(); Assert.IsFalse(o.MasaAc(), "Ofis Sv 3'ten önce masa yok");
        o.Yukselt(); o.Yukselt(); Assert.IsTrue(o.MasaAc());
        o.Adim(31); Assert.AreEqual(1, v.ofis.ilanlar.Count);
        v.ofis.itibar = 100; v.ofis.ilanlar[0].rakip = new[] { 10, 20, 30 };
        double para = v.para; var r = o.IhaleTeklif(0, 0.3, out int rakip);
        Assert.IsTrue(r == true); Assert.AreEqual(30, rakip); Assert.Less(v.para, para, "teminat yatırıldı"); Assert.IsTrue(v.ofis.sozlesmeler[0].ihale);
    }
    [Test] public void IhaleKacarsaVipYasak()
    {
        var (v, m, s, o) = Kur(400); o.Kur(); o.Yukselt(); o.Yukselt(); o.MasaAc(); o.Adim(31);
        v.ofis.ilanlar[0].rakip = new[] { 0, 0, 0 }; o.IhaleTeklif(0, 0, out _);
        v.ofis.sozlesmeler[0].kalan = 1; o.Adim(2);
        Assert.Greater(v.ofis.vipYasak, 0); Assert.Less(v.ofis.itibar, 50);
    }
}
