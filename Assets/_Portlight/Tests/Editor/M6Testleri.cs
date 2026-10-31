using NUnit.Framework;
using Portlight;

public class M6Testleri
{
    [Test] public void DefterGirisVeSayfaBonusu()
    {
        var v = new LimanVerisi(); var m = new MetaServisi(v); double once = v.c.vipSans;
        Assert.IsTrue(Defter.Ekle(v.meta, Defter.Kont("Konteyner"))); Assert.IsFalse(Defter.Ekle(v.meta, Defter.Kont("Konteyner")), "ikinci kez mühürlenmez");
        foreach (var k in Defter.Girisler(Defter.Sayfa.Kargo)) Defter.Ekle(v.meta, k);
        Assert.IsTrue(Defter.Tamam(v.meta, Defter.Sayfa.Kargo)); m.Hesapla(); Assert.AreEqual(once * 1.05, v.c.vipSans, 1e-9);
        Assert.AreEqual(1, Defter.Sayi(v.meta, Defter.Sayfa.Sehir), "başlangıç şehri açık sayılır");
    }
    [Test] public void DefterFranchiseSonrasiKalir()
    {
        var v = new LimanVerisi { para = 1e15 }; var m = new MetaServisi(v); Defter.Ekle(v.meta, Defter.Gemi(0, "terra"));
        v.rihtim = 1 + (int)MetaServisi.FranchiseXp[0]; Assert.IsTrue(m.Franchise(0)); Assert.IsTrue(Defter.Var(v.meta, Defter.Gemi(0, "terra")));
    }
    [Test] public void EksikGemiAjan()
    {
        var v = new LimanVerisi(); foreach (var r in Defter.Renkler) if (r != "lacivert") Defter.Ekle(v.meta, Defter.Gemi(0, r));
        var e = Defter.EksikGemi(v.meta, 0, new System.Random(1)); Assert.IsTrue(e.HasValue); Assert.AreEqual("lacivert", e.Value.Item2);
    }
    [Test] public void HaftaPazartesiBaslar()
    {
        // 2026-11-01 Pazar = gün 20758, 2026-11-02 Pazartesi = 20759, 2026-11-08 Pazar = 20765
        Assert.AreEqual(EtkinlikServisi.Hafta(20759), EtkinlikServisi.Hafta(20765)); Assert.AreNotEqual(EtkinlikServisi.Hafta(20758), EtkinlikServisi.Hafta(20759));
    }
    [Test] public void EtkinlikKademeleriBirKez()
    {
        var v = new LimanVerisi(); var m = new MetaServisi(v); var e = new EtkinlikServisi(v, m); e.Adim(20759);
        e.Ekle(150, 0); Assert.AreEqual(1, e.Hazir); double el = v.meta.elmas; Assert.IsNotNull(e.Al(new System.Random(1))); Assert.AreEqual(el + 20, v.meta.elmas);
        Assert.IsNull(e.Al(new System.Random(1)), "ikinci kademe puanı yok");
        e.Adim(20760); Assert.AreEqual(1, e.Alinan, "aynı hafta sıfırlanmaz"); e.Adim(20766); Assert.AreEqual(0, e.Alinan, "yeni hafta yeni çizgi");
    }
    [Test] public void CiftPuanVeTema()
    {
        var v = new LimanVerisi(); var m = new MetaServisi(v); var e = new EtkinlikServisi(v, m); e.Adim(20759);
        e.CiftBaslat(1000); e.Ekle(10, 1500); Assert.AreEqual(20, e.Puan, 1e-9); e.Ekle(10, 1000 + EtkinlikServisi.CiftSure + 1); Assert.AreEqual(30, e.Puan, 1e-9);
        for (int h = 0; h < 8; h++) { v.etkinlik.hafta = h; e.Uygula(v.c); Assert.Greater(Ekonomi.GelirSn(v), 0); }
    }
}
