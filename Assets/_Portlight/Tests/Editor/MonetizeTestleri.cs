using NUnit.Framework;
using Portlight;

public class MonetizeTestleri
{
    const long Gun = MonetizeServisi.SezonBaslangicGun + 3, Unix = Gun * 86400 + 3600;
    static (LimanVerisi v, MetaServisi m, MonetizeServisi s) Kur()
    {
        var v = new LimanVerisi(); var m = new MetaServisi(v); var s = new MonetizeServisi(v, m); s.Adim(Unix, Gun); return (v, m, s);
    }

    [Test] public void YatirimciGunluk6()
    {
        var (v, _, s) = Kur(); double d0 = Ekonomi.KonteynerDeger(v);
        for (int i = 0; i < 6; i++) Assert.IsTrue(s.OdulVer(Reklam.Yatirimci));
        Assert.IsFalse(s.OdulVer(Reklam.Yatirimci)); Assert.AreEqual(0, s.Kalan(Reklam.Yatirimci));
        Assert.AreEqual(2 * d0, Ekonomi.KonteynerDeger(v), 1e-9);
        Assert.AreEqual(6 * MonetizeServisi.YatSure, s.YatKalan, "süreler birikir");
        s.Adim(Unix + 86400, Gun + 1); Assert.AreEqual(6, s.Kalan(Reklam.Yatirimci), "ertesi gün sıfırlanır");
        s.Adim(Unix + 7 * 86400, Gun + 7); Assert.AreEqual(d0, Ekonomi.KonteynerDeger(v), 1e-9, "süre bitince ×1");
    }
    [Test] public void X2KaynaklariUstUsteBinmez()
    {
        var (v, _, s) = Kur(); s.OdulVer(Reklam.Yatirimci); s.Ver("hosgeldin", Unix, new System.Random(1)); s.Adim(Unix + 10, Gun);
        Assert.AreEqual(2, v.c.gecici, 1e-9);
    }
    [Test] public void CevrimdisiIkiKat()
    {
        var (v, _, s) = Kur(); v.kasa = 100; Assert.IsTrue(s.OdulVer(Reklam.Cevrimdisi, 100)); Assert.AreEqual(200, v.kasa, 1e-9);
    }
    [Test] public void UcretsizSandikGunde1()
    {
        var (v, _, s) = Kur(); Assert.IsTrue(s.OdulVer(Reklam.Sandik)); Assert.AreEqual(1, v.meta.kaptanlar.Count); Assert.AreEqual(0, v.meta.elmas, 1e-9);
        Assert.IsFalse(s.OdulVer(Reklam.Sandik));
    }
    [Test] public void SeriKorumaHaftada1()
    {
        var (v, m, s) = Kur(); var r = new System.Random(1);
        Assert.IsFalse(s.Uygun(Reklam.SeriKoruma), "kurtarılacak seri yokken teklif yok");
        for (long g = Gun; g < Gun + 5; g++) m.GirisKontrol(g, r);
        m.GirisKontrol(Gun + 6, r); Assert.IsTrue(s.Uygun(Reklam.SeriKoruma));
        Assert.IsTrue(s.OdulVer(Reklam.SeriKoruma)); Assert.AreEqual(6, v.meta.seriGun);
        m.GirisKontrol(Gun + 8, r); Assert.Greater(v.meta.kurtarilabilirSeri, 0); Assert.IsFalse(s.Uygun(Reklam.SeriKoruma), "aynı hafta ikinci kez yok");
    }
    [Test] public void HavaRaporuOlaylariKeser()
    {
        var (v, m, s) = Kur(); v.meta.sehir = 1; m.Hesapla(); var sim = new LimanSim(v); var o = new OlayYoneticisi(sim, 4);
        o.TeklifEt(OlayYoneticisi.Tur.Sis); o.Sec(false); Assert.Less(sim.gelisCarpan, 1);
        Assert.IsTrue(s.OdulVer(Reklam.HavaRaporu)); o.HavayiTemizle(); Assert.AreEqual(1, sim.gelisCarpan, 1e-9);
        Assert.IsTrue(s.HavaKorumasi(Unix + 60)); Assert.IsFalse(s.HavaKorumasi(Unix + MonetizeServisi.HavaSure + 1));
        v.rihtim = 5;
        // korumadayken rastgele seçimde fırtına/sis çıkmaz
        var sim2 = new LimanSim(v); var o2 = new OlayYoneticisi(sim2, 9) { havaKorumasi = true };
        for (int i = 0; i < 20000; i++) { o2.Adim(1); if (o2.Teklif != OlayYoneticisi.Tur.Yok) { Assert.AreNotEqual(OlayYoneticisi.Tur.Firtina, o2.Teklif); Assert.AreNotEqual(OlayYoneticisi.Tur.Sis, o2.Teklif); o2.Sec(false); } }
    }
    [Test] public void LimanIzniKalici15()
    {
        var (v, _, s) = Kur(); double d0 = Ekonomi.KonteynerDeger(v);
        Assert.IsFalse(s.ReklamsizAl); Assert.IsTrue(s.Ver("limanizni", Unix, new System.Random(1)));
        Assert.IsTrue(s.ReklamsizAl); Assert.AreEqual(1.5 * d0, Ekonomi.KonteynerDeger(v), 1e-9);
        Assert.IsFalse(s.Ver("limanizni", Unix, new System.Random(1)), "tek seferlik"); Assert.IsFalse(s.Satista("limanizni", Unix));
        var v2 = UnityEngine.JsonUtility.FromJson<LimanVerisi>(UnityEngine.JsonUtility.ToJson(v)); new MetaServisi(v2);
        Assert.AreEqual(1.5 * d0, Ekonomi.KonteynerDeger(v2), 1e-9, "kayıttan sonra da geçerli");
    }
    [Test] public void HosgeldinPaketi48Saat()
    {
        var (v, _, s) = Kur();
        Assert.IsTrue(s.Satista("hosgeldin", Unix + 3600)); Assert.IsFalse(s.Satista("hosgeldin", Unix + MonetizeServisi.HosgeldinSure + 1));
        Assert.IsTrue(s.Ver("hosgeldin", Unix, new System.Random(2)));
        Assert.AreEqual(300, v.meta.elmas, 1e-9); Assert.AreEqual(Nadirlik.Epik, MetaServisi.Kaptanlar[v.meta.kaptanlar[0].id].nadir);
        Assert.IsFalse(s.Satista("hosgeldin", Unix + 10));
    }
    [Test] public void ElmasVeSehirPaketi()
    {
        var (v, _, s) = Kur(); Assert.IsTrue(s.Ver("elmas850", Unix, new System.Random(1))); Assert.IsTrue(s.Ver("elmas850", Unix, new System.Random(1)));
        Assert.AreEqual(1700, v.meta.elmas, 1e-9);
        Assert.IsFalse(s.Satista("sehirpaket", Unix)); s.SehirAcildi(Unix); Assert.IsTrue(s.Satista("sehirpaket", Unix + 100));
        Assert.IsTrue(s.Ver("sehirpaket", Unix, new System.Random(1))); Assert.IsFalse(s.Satista("sehirpaket", Unix + 200));
        Assert.Contains("boya.sehir0", v.magaza.kozmetik);
    }
    [Test] public void UrunKimlikleri()
    {
        Assert.AreEqual(10, MonetizeServisi.Urunler.Length);
        foreach (var u in MonetizeServisi.Urunler) StringAssert.IsMatch("^[a-z0-9]+$", u.id);
        Assert.IsNull(MonetizeServisi.Urun("yok")); Assert.IsFalse(Kur().s.Ver("yok", Unix, new System.Random(1)));
    }
    [Test] public void SezonXpGorevlerden()
    {
        var (v, m, s) = Kur(); m.GorevKontrol(Gun);
        foreach (var g in v.meta.gunluk) { v.meta.sayac[g.tur] += g.hedef; m.GorevAl(g); }
        m.BonusAl();
        Assert.AreEqual(3 * MonetizeServisi.XpGorev + MonetizeServisi.XpBonus, v.magaza.sezonXp, 1e-9);
    }
    [Test] public void SezonSeritleri()
    {
        var (v, _, s) = Kur(); var r = new System.Random(3);
        Assert.IsFalse(s.SezonAlinabilir(false));
        v.magaza.sezonXp = MonetizeServisi.KademeXp * 30; Assert.AreEqual(30, s.SezonSeviye);
        int al = 0; while (s.SezonAl(false, r)) al++; Assert.AreEqual(30, al);
        Assert.IsFalse(s.SezonAl(true, r), "premium alınmadan premium şerit yok");
        s.Ver("sezon", Unix, r); Assert.IsFalse(s.Satista("sezon", Unix));
        al = 0; while (s.SezonAl(true, r)) al++; Assert.AreEqual(30, al);
        Assert.Greater(v.magaza.kozmetik.Count, 5); Assert.GreaterOrEqual(v.meta.kaptanlar.Count, 4);
        // yeni sezon her şeyi sıfırlar
        s.Adim(Unix + 28 * 86400, Gun + 28); Assert.AreEqual(0, s.SezonSeviye); Assert.IsFalse(v.magaza.sezonPremium); Assert.IsTrue(s.Satista("sezon", Unix));
    }
    [Test] public void UcretsizSeritElmasToplami()
    {
        int elmas = 0; for (int k = 1; k <= 30; k++) { var o = MonetizeServisi.Odul(k, false); if (o.tur == OdulTur.Elmas) elmas += o.miktar; }
        Assert.That(elmas, Is.InRange(300, 700), "ücretsiz şerit ~1 sandık değerinde elmas");
    }
    [Test] public void AyniIslemIkiKezVerilmez()
    {
        var (v, _, s) = Kur(); var r = new System.Random(1);
        Assert.IsTrue(s.Ver("elmas100", Unix, r, "tx1")); Assert.IsFalse(s.Ver("elmas100", Unix, r, "tx1"), "yeniden teslim");
        Assert.IsTrue(s.Ver("elmas100", Unix, r, "tx2")); Assert.AreEqual(200, v.meta.elmas, 1e-9);
    }
}
