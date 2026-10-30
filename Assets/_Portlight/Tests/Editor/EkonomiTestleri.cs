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
}
