using NUnit.Framework;
using Portlight;

public class EkonomiTestleri
{
    [Test] public void MaliyetSeviyeyleArtar()
    {
        foreach (Birim b in System.Enum.GetValues(typeof(Birim)))
            for (int sv = 1; sv < 60; sv++) Assert.Less(Ekonomi.Maliyet(b, sv), Ekonomi.Maliyet(b, sv + 1), $"{b} {sv}");
    }
    [Test] public void KilometreTasindaHizIkiKati() => Assert.AreEqual(Ekonomi.VincHiz(24) * 2 * (1 + 0.18 * 24) / (1 + 0.18 * 23), Ekonomi.VincHiz(25), 1e-9);
    [Test] public void GemiSiniflariSirayla() { Assert.AreEqual(0, Ekonomi.GemiSinifi(1)); Assert.AreEqual(1, Ekonomi.GemiSinifi(5)); Assert.AreEqual(2, Ekonomi.GemiSinifi(12)); Assert.AreEqual(3, Ekonomi.GemiSinifi(20)); }

    [Test] public void SimulasyonParaUretir()
    {
        var v = new LimanVerisi(); var s = new LimanSim(v);
        for (int i = 0; i < 20 * 120; i++) s.Adim(0.05);   // 2 dakika
        Assert.Greater(v.kasa, 0); Assert.Greater(v.toplam, 0);
        var k = s.KasaTopla(); Assert.Greater(k, 0); Assert.AreEqual(k, v.para, 1e-9);
    }
    [Test] public void SahaKapasitesiAsilmaz()
    {
        var v = new LimanVerisi { vinc = 40, tasima = 1 }; var s = new LimanSim(v);
        double enYuksek = 0;
        for (int i = 0; i < 20 * 300; i++) { s.Adim(0.05); Assert.LessOrEqual(s.saha, s.SahaKap + 1e-9); enYuksek = System.Math.Max(enYuksek, s.SahaDoluluk); }
        Assert.Greater(enYuksek, 0.95, "taşıma yavaşken saha dolmalı");
        Assert.AreEqual(Birim.Tasima, Ekonomi.Darbogaz(v), "saha dolması taşımanın darboğaz olduğunu gösterir");
    }
    [Test] public void DarbogazYerDegistirir()
    {
        var v = new LimanVerisi();
        var d1 = Ekonomi.Darbogaz(v, 0); v.Arttir(d1); v.Arttir(d1); v.Arttir(d1); v.Arttir(d1); v.Arttir(d1);
        Assert.AreNotEqual(d1, Ekonomi.Darbogaz(v, 0), "darboğaz yükseltilince başka birime geçmeli");
    }
    [Test] public void YukseltmeParaHarcar()
    {
        var v = new LimanVerisi { para = 100 }; var s = new LimanSim(v);
        Assert.IsTrue(s.Yukselt(Birim.Vinc)); Assert.AreEqual(2, v.vinc); Assert.AreEqual(100 - Ekonomi.Maliyet(Birim.Vinc, 1), v.para, 1e-9);
        v.para = 0; Assert.IsFalse(s.Yukselt(Birim.Vinc));
    }
    [Test] public void CevrimdisiSinirli()
    {
        var v = new LimanVerisi(); Assert.AreEqual(Ekonomi.CevrimdisiKazanc(v, 4 * 3600), Ekonomi.CevrimdisiKazanc(v, 40 * 3600), 1e-9);
    }
    [Test] public void SahaDegerArtirir() { var a = new LimanVerisi(); var b = new LimanVerisi { saha = 6 }; Assert.AreEqual(1.4, Ekonomi.KonteynerDeger(b) / Ekonomi.KonteynerDeger(a), 1e-9); }
    [Test] public void GemilerSirayaGirer()
    {
        var v = new LimanVerisi { tasima = 30, vinc = 1, rihtim = 30 }; var s = new LimanSim(v); int gelen = 0; s.GemiGeldi += _ => gelen++;
        for (int i = 0; i < 20 * 120; i++) { s.Adim(0.05); Assert.LessOrEqual(s.kuyruk, 2); }
        Assert.Greater(gelen, 0); Assert.AreEqual(Birim.Vinc, Ekonomi.Darbogaz(v), "yavaş vinçte gemiler beklemeli, darboğaz vinç olmalı");
    }
    [Test] public void SayiBicimi() { Assert.AreEqual("1.50K", Ekonomi.Sayi(1500)); Assert.AreEqual("12.0M", Ekonomi.Sayi(12_000_000)); Assert.AreEqual("7", Ekonomi.Sayi(7)); }

    [Test] public void VipBonusKasayaGelir()
    {
        var v = new LimanVerisi { vinc = 20, tasima = 20, saha = 10 }; var s = new LimanSim(v); var o = new OlayYoneticisi(s, 7);
        o.TeklifEt(OlayYoneticisi.Tur.Vip); o.Sec(true); Assert.IsTrue(s.siradakiVip);
        LimanSim.GemiOzet? oz = null; s.GemiBosaldi += x => oz = x;
        for (int i = 0; i < 20 * 120 && oz == null; i++) s.Adim(0.05);
        Assert.IsTrue(oz.HasValue && oz.Value.vip); Assert.Greater(oz.Value.bonus, 0);
    }
    [Test] public void SogutmaliGecikirseBonusYok()
    {
        var v = new LimanVerisi { vinc = 1, saha = 1, tasima = 1 }; var s = new LimanSim(v); s.siradakiSogutmali = true; s.kuyruk = 1;
        LimanSim.GemiOzet? oz = null; s.GemiBosaldi += x => oz = x;
        for (int i = 0; i < 20 * 400 && oz == null; i++) s.Adim(0.05);
        Assert.IsTrue(oz.HasValue); if (!oz.Value.zamaninda) Assert.AreEqual(0, oz.Value.bonus, 1e-9);
    }
    [Test] public void FirtinaSabitlenirseVincYavaslar()
    {
        var v = new LimanVerisi(); var s = new LimanSim(v); var o = new OlayYoneticisi(s, 3);
        o.TeklifEt(OlayYoneticisi.Tur.Firtina); o.Sec(true); o.Adim(0.1); Assert.AreEqual(0.5, s.vincCarpan, 1e-9);
        for (int i = 0; i < 1000; i++) o.Adim(0.1); Assert.AreEqual(1, s.vincCarpan, 1e-9);
    }
    [Test] public void TeklifSuresiDolunca()
    {
        var s = new LimanSim(new LimanVerisi()); var o = new OlayYoneticisi(s, 1); o.TeklifEt(OlayYoneticisi.Tur.Vip);
        for (int i = 0; i < 400; i++) o.Adim(0.1); Assert.AreEqual(OlayYoneticisi.Tur.Yok, o.Teklif); Assert.IsFalse(s.siradakiVip);
    }
    [Test] public void DilAnahtarlari() { Dil.Turkce = true; Assert.AreEqual("Rıhtım", Dil.T("birim.0")); Dil.Turkce = false; Assert.AreEqual("Berth", Dil.T("birim.0")); Assert.AreEqual("Lv 3", Dil.T("sv", 3)); Dil.Turkce = true; }
    [Test] public void IskeleEsikVeSinir()
    {
        var v = new LimanVerisi { rihtim = 9, para = 1e30 }; var s = new LimanSim(v);
        Assert.IsFalse(s.IskeleKur(), "rıhtım Sv 10'dan önce ikinci iskele yok");
        v.rihtim = 200; Assert.IsTrue(s.IskeleKur()); Assert.IsFalse(s.IskeleKur(), "inşaat ekibi meşgul"); s.InsaatBitir(); Assert.IsTrue(s.IskeleKur()); s.InsaatBitir(); Assert.AreEqual(3, v.iskele);
        Assert.IsFalse(s.IskeleKur(), "şehir 1'de en fazla 3 iskele"); Assert.AreEqual(3, s.yerler.Count);
        v.meta.sehir = 2; Assert.AreEqual(5, Ekonomi.MaxIskele(v));
    }
    [Test] public void IskeleArziArtirir()
    {
        var a = new LimanVerisi { rihtim = 30 }; var b = new LimanVerisi { rihtim = 30, iskele = 3 };
        Assert.AreEqual(1 + 2 * Ekonomi.IskeleEtki, Ekonomi.GemiArz(b) / Ekonomi.GemiArz(a), 1e-9);
    }
    [Test] public void IskelelerAyniAndaBosaltir()
    {
        var v = new LimanVerisi { rihtim = 30, vinc = 60, saha = 60, tasima = 60, iskele = 3 }; var s = new LimanSim(v);
        int enCok = 0;
        for (int i = 0; i < 20 * 180; i++)
        {
            s.Adim(0.05); int n = 0; foreach (var y in s.yerler) if (y.asama == LimanSim.GemiAsama.Yanasik) n++; enCok = System.Math.Max(enCok, n);
        }
        Assert.GreaterOrEqual(enCok, 2, "birden fazla gemi aynı anda yanaşık olmalı");
    }
    [Test] public void FranchiseIskeleSifirlar()
    {
        var v = new LimanVerisi { para = 1e15 }; var m = new MetaServisi(v); v.iskele = 3; v.rihtim = 1 + (int)MetaServisi.FranchiseXp[0];
        Assert.IsTrue(m.Franchise(1)); Assert.AreEqual(1, v.iskele);
    }
    [Test] public void GecikmeBekleyinceGemilerSeyrek()
    {
        var v = new LimanVerisi { para = 0 }; var s = new LimanSim(v); var o = new OlayYoneticisi(s, 5);
        o.TeklifEt(OlayYoneticisi.Tur.Gecikme); o.Sec(true);   // para yok: ödenemez, bekler
        Assert.AreEqual(OlayYoneticisi.GecikmeGelis, s.gelisCarpan, 1e-9);
        for (int i = 0; i < 1000; i++) o.Adim(0.1); Assert.AreEqual(1, s.gelisCarpan, 1e-9);
    }
    [Test] public void GumrukOdenirseCezaYok()
    {
        var v = new LimanVerisi { para = 1e12 }; var s = new LimanSim(v); var o = new OlayYoneticisi(s, 5);
        o.TeklifEt(OlayYoneticisi.Tur.Gumruk); o.Sec(true); Assert.AreEqual(1, s.tasimaCarpan, 1e-9); Assert.Less(v.para, 1e12);
        o.TeklifEt(OlayYoneticisi.Tur.Gumruk); o.Sec(false); Assert.AreEqual(OlayYoneticisi.GumrukTasima, s.tasimaCarpan, 1e-9);
    }
    [Test] public void BuzVincleriYavaslatir()
    {
        var v = new LimanVerisi(); var s = new LimanSim(v); var o = new OlayYoneticisi(s, 5);
        o.TeklifEt(OlayYoneticisi.Tur.Buz); o.Sec(false); Assert.AreEqual(OlayYoneticisi.BuzVinc, s.buzCarpan, 1e-9);
        o.HavayiTemizle(); Assert.AreEqual(1, s.buzCarpan, 1e-9);
    }
    [Test] public void AceleSiparisHedefTutarsaOder()
    {
        var v = new LimanVerisi { rihtim = 30, vinc = 30, saha = 30, tasima = 30 }; var s = new LimanSim(v); var o = new OlayYoneticisi(s, 5);
        string son = null; o.Bildirim += b => son = b;
        o.TeklifEt(OlayYoneticisi.Tur.Acele); o.Sec(true); Assert.Greater(o.AceleKalan, 0);
        for (int i = 0; i < 20 * 70 && o.AceleKalan > 0; i++) { s.Adim(0.05); o.Adim(0.05); }
        Assert.IsNotNull(son); Assert.IsTrue(son.StartsWith("acele."));
    }
    [Test] public void YeniSehirLisansVeYildizIster()
    {
        var v = new LimanVerisi(); var m = new MetaServisi(v); v.rihtim = 1 + (int)MetaServisi.FranchiseXp[0];
        v.para = 0; Assert.IsFalse(m.Franchise(1), "lisans parası yokken yeni şehir açılmaz");
        Assert.IsTrue(m.Franchise(0), "aynı şehri yeniden oynamak ücretsiz");
        v.rihtim = 1 + (int)MetaServisi.FranchiseXp[0]; v.para = m.Lisans(1); Assert.IsTrue(m.Franchise(1)); Assert.AreEqual(1, v.meta.acikSehir);
        v.rihtim = 1 + (int)MetaServisi.FranchiseXp[1]; v.para = 1e30; Assert.IsFalse(m.Franchise(2), "şehir 3 için ★ yetmez");
        v.meta.yildizToplam = 100; Assert.IsTrue(m.SehirAcilabilir(2)); Assert.IsFalse(m.SehirAcilabilir(3), "şehirler sırayla açılır");
    }
    [Test] public void GelgitDalgasi() { var v = new LimanVerisi(); v.meta.sehir = 4; Assert.AreEqual(1.4, Ekonomi.Gelgit(v, 150), 1e-9); Assert.AreEqual(0.6, Ekonomi.Gelgit(v, 450), 1e-9); v.meta.sehir = 0; Assert.AreEqual(1, Ekonomi.Gelgit(v, 150)); }
    [Test] public void IskeleInsaatiSureli()
    {
        var v = new LimanVerisi { rihtim = 200, para = 1e30 }; var s = new LimanSim(v);
        Assert.IsTrue(s.IskeleKur()); Assert.IsFalse(Ekonomi.IskeleHazir(v, 1), "inşaat bitmeden iskele çalışmaz"); Assert.AreEqual(1, Ekonomi.HazirIskele(v));
        s.InsaatIlerle(Ekonomi.InsaatSure(v, 1, Ekonomi.DalYeni) + 1); Assert.IsTrue(Ekonomi.IskeleHazir(v, 1));
        double once = Ekonomi.VincHizV(v); Assert.IsTrue(s.DalYukselt(0, 0)); Assert.AreEqual(once, Ekonomi.VincHizV(v), 1e-9, "yükseltme bitene kadar eski seviye");
        s.InsaatBitir(); Assert.AreEqual(2, v.iskeleler[0].ray); Assert.Greater(Ekonomi.VincHizV(v), once);
        Assert.AreEqual(1, Ekonomi.HizlandirElmas(30)); Assert.AreEqual(3, Ekonomi.HizlandirElmas(500)); Assert.AreEqual(6, Ekonomi.HizlandirElmas(900));
    }
    [Test] public void DogrudanYuklemeTasimayiRahatlatir()
    {
        var v = new LimanVerisi { tasima = 5 }; double once = Ekonomi.TasimaEtkin(v); v.Gocu(); v.iskeleler[0].dogrudan = 3;
        Assert.AreEqual(once / 0.7, Ekonomi.TasimaEtkin(v), 1e-9);
    }
}
