using NUnit.Framework;
using Portlight;

public class MetaTestleri
{
    static LimanVerisi Liman(int sv) => new LimanVerisi { rihtim = sv, vinc = sv, saha = sv, tasima = sv };

    [Test] public void EskiKayitGocEder()
    {
        // M2 kaydı: meta alanı yok, sürüm 1
        var v = UnityEngine.JsonUtility.FromJson<LimanVerisi>("{\"para\":50,\"rihtim\":40,\"vinc\":40,\"saha\":40,\"tasima\":40,\"ftue\":6}");
        v.surum = 1; v.meta = null; var m = new MetaServisi(v);
        Assert.IsNotNull(v.meta); Assert.AreEqual(7, v.meta.agac.Length); Assert.AreEqual(5, v.meta.atama.Length); Assert.AreEqual(-1, v.meta.atama[0]);
        Assert.AreEqual(m.Seviye, v.meta.limanOdulSv, "geçmiş seviye ödülleri tekrar verilmemeli");
        m.Adim(); Assert.AreEqual(0, v.meta.elmas, 1e-9); Assert.AreEqual(50, v.para, 1e-9);
    }
    [Test] public void KayitGidipGelir()
    {
        var v = new LimanVerisi(); var m = new MetaServisi(v); m.KaptanEkle(3); m.Ata(3); v.meta.elmas = 77;
        var v2 = UnityEngine.JsonUtility.FromJson<LimanVerisi>(UnityEngine.JsonUtility.ToJson(v)); var m2 = new MetaServisi(v2);
        Assert.AreEqual(77, v2.meta.elmas, 1e-9); Assert.AreEqual(3, m2.Atanan(MetaServisi.Kaptanlar[3].rol)); Assert.IsNotNull(v2.c);
    }
    [Test] public void SeviyeEgrisi()
    {
        Assert.AreEqual(1, MetaServisi.LimanSeviye(Liman(1)));
        int onceki = 1;
        for (int sv = 1; sv < 200; sv++) { int L = MetaServisi.LimanSeviye(Liman(sv)); Assert.GreaterOrEqual(L, onceki); onceki = L; }
        var v = new LimanVerisi(); v.rihtim = 1 + (int)MetaServisi.FranchiseXp[0];
        Assert.AreEqual(MetaServisi.FranchiseSv, MetaServisi.LimanSeviye(v), "şehir 1'de hedef XP = 30. seviye");
        for (int L = 2; L < 40; L++) { var w = new LimanVerisi(); w.rihtim = 1 + MetaServisi.XpEsik(w, L); Assert.AreEqual(L, MetaServisi.LimanSeviye(w), $"eşik {L}"); }
    }
    [Test] public void IlkKaptanSeviye3te()
    {
        var v = new LimanVerisi(); var m = new MetaServisi(v);
        while (m.Seviye < 3) v.rihtim++;
        m.Adim(); Assert.AreEqual(1, v.meta.kaptanlar.Count); Assert.AreEqual(0, m.Atanan(MetaServisi.Kaptanlar[0].rol));
    }
    [Test] public void FranchiseYildizVeSifirlama()
    {
        var v = Liman(1); var m = new MetaServisi(v);
        Assert.IsFalse(m.Franchise(1));
        v.rihtim = 1 + (int)MetaServisi.FranchiseXp[0]; v.para = 1e12; m.KaptanEkle(5);
        int y = m.YildizKazanc(); Assert.AreEqual(10, y);
        Assert.IsFalse(m.Franchise(1 + 1), "açılmamış şehre gidilemez");
        Assert.IsTrue(m.Franchise(1));
        Assert.AreEqual(1, v.rihtim); Assert.AreEqual(1, v.meta.sehir); Assert.AreEqual(10, v.meta.yildiz); Assert.AreEqual(10, v.meta.yildizToplam);
        Assert.AreEqual(1, v.meta.kaptanlar.Count, "kaptanlar korunur"); Assert.AreEqual(m.BaslangicPara(1), v.para, 1e-9);
        Assert.AreEqual(60 * MetaServisi.YildizCarpan(10), v.c.sehirDeger * v.c.deger, 1e-9);
    }
    [Test] public void YildizCarpaniArtar() { Assert.AreEqual(1, MetaServisi.YildizCarpan(0), 1e-9); Assert.Greater(MetaServisi.YildizCarpan(20), MetaServisi.YildizCarpan(10)); }
    [Test] public void AgacYildizHarcar()
    {
        var v = new LimanVerisi(); var m = new MetaServisi(v); v.meta.yildiz = 5; double d0 = v.c.deger;
        Assert.IsTrue(m.AgacAl(Dal.Gelir)); Assert.AreEqual(5 - MetaServisi.AgacMaliyet(Dal.Gelir, 0), v.meta.yildiz);
        Assert.AreEqual(d0 * 1.05, v.c.deger, 1e-9);
        v.meta.yildiz = 0; Assert.IsFalse(m.AgacAl(Dal.Gelir));
        v.meta.yildiz = 100000; for (int i = 0; i < 30; i++) m.AgacAl(Dal.Kasa); Assert.AreEqual(MetaServisi.AgacMax[(int)Dal.Kasa], m.AgacKademe(Dal.Kasa));
    }
    [Test] public void KaptanTablosu()
    {
        Assert.AreEqual(32, MetaServisi.Kaptanlar.Length);
        int[] n = new int[4], r = new int[5];
        foreach (var k in MetaServisi.Kaptanlar) { n[(int)k.nadir]++; r[(int)k.rol]++; }
        Assert.AreEqual(new[] { 12, 10, 7, 3 }, n);
        foreach (var x in r) Assert.Greater(x, 2, "her görev yerinde en az 3 kaptan");
        foreach (var s in MetaServisi.Sinerjiler) Assert.AreNotEqual(MetaServisi.Kaptanlar[s.a].rol, MetaServisi.Kaptanlar[s.b].rol, "sinerji çifti aynı anda atanabilmeli");
    }
    [Test] public void KaptanKopyaSeviye()
    {
        var v = new LimanVerisi(); var m = new MetaServisi(v);
        Assert.IsTrue(m.KaptanEkle(2)); Assert.IsFalse(m.KaptanEkle(2));
        Assert.AreEqual(2, m.Kaptan(2).sv); Assert.AreEqual(0, m.Kaptan(2).kopya);
        for (int i = 0; i < 100; i++) m.KaptanEkle(2); Assert.AreEqual(MetaServisi.KaptanMaxSv, m.Kaptan(2).sv);
    }
    [Test] public void KaptanBonusuVeOtomasyon()
    {
        var v = new LimanVerisi(); var m = new MetaServisi(v); double h = v.c.hiz[1];
        var vinc = System.Array.Find(MetaServisi.Kaptanlar, k => k.rol == Rol.Vinc && k.nadir == Nadirlik.Ortak);
        m.KaptanEkle(vinc.id); Assert.IsFalse(v.c.otoKaldirma, "atanmadan etki yok");
        m.Ata(vinc.id); Assert.IsTrue(v.c.otoKaldirma); Assert.AreEqual(h * 1.10, v.c.hiz[1], 1e-9);
        m.Cikar(Rol.Vinc); Assert.IsFalse(v.c.otoKaldirma);
        Assert.IsFalse(m.Ata(31), "sahip olunmayan kaptan atanamaz");
    }
    [Test] public void SinerjiDegerVerir()
    {
        var v = new LimanVerisi(); var m = new MetaServisi(v); var s = MetaServisi.Sinerjiler[0];
        m.KaptanEkle(s.a); m.KaptanEkle(s.b); m.Ata(s.a); double once = v.c.deger; Assert.IsFalse(m.SinerjiAktif(s));
        m.Ata(s.b); Assert.IsTrue(m.SinerjiAktif(s)); Assert.Greater(v.c.deger, once);
    }
    [Test] public void SandikOlasiliklariVeElmas()
    {
        var v = new LimanVerisi(); var m = new MetaServisi(v); var o = m.SandikOlasilik();
        Assert.AreEqual(100, o[0] + o[1] + o[2] + o[3], 1e-9); Assert.AreEqual(2, o[3], 1e-9);
        Assert.AreEqual(-1, m.SandikAc(new System.Random(1)), "elmas yetmez");
        v.meta.elmas = MetaServisi.SandikElmas; Assert.GreaterOrEqual(m.SandikAc(new System.Random(1)), 0); Assert.AreEqual(0, v.meta.elmas, 1e-9);
        // dağılım kabaca olasılıklara uyar
        var say = new int[4]; var r = new System.Random(5);
        for (int i = 0; i < 20000; i++) say[(int)MetaServisi.Kaptanlar[m.SandikAc(r, true)].nadir]++;
        for (int i = 0; i < 4; i++) Assert.AreEqual(o[i], say[i] / 200.0, 1.5, $"nadirlik {i}");
    }
    [Test] public void GunlukGorevler()
    {
        var v = new LimanVerisi(); var m = new MetaServisi(v);
        m.GorevKontrol(100); Assert.AreEqual(3, v.meta.gunluk.Count); Assert.AreEqual(3, v.meta.haftalik.Count);
        var turler = new System.Collections.Generic.HashSet<int>(); foreach (var g in v.meta.gunluk) turler.Add(g.tur); Assert.AreEqual(3, turler.Count, "aynı gün aynı tür tekrar etmez");
        var ilk = v.meta.gunluk[0]; m.GorevKontrol(100); Assert.AreSame(ilk, v.meta.gunluk[0], "aynı gün yeniden üretmez");
        Assert.IsFalse(m.GorevAl(ilk));
        foreach (var g in v.meta.gunluk) v.meta.sayac[g.tur] += g.hedef;
        foreach (var g in v.meta.gunluk) Assert.IsTrue(m.GorevAl(g));
        Assert.IsTrue(m.BonusAl()); Assert.IsFalse(m.BonusAl());
        Assert.AreEqual(3 * MetaServisi.GunlukOdul + MetaServisi.GunlukBonus, v.meta.elmas, 1e-9);
        m.GorevKontrol(101); Assert.IsFalse(v.meta.gunluk[0].alindi); Assert.IsFalse(m.BonusHazir);
    }
    [Test] public void SayaclarSimdenGelir()
    {
        var v = new LimanVerisi { vinc = 20, tasima = 20, saha = 10 }; var m = new MetaServisi(v); var s = new LimanSim(v); m.Bagla(s);
        for (int i = 0; i < 20 * 120; i++) { s.Adim(0.05); m.Adim(); }
        Assert.Greater(m.Deger(Sayac.Konteyner), 0); Assert.AreEqual(v.toplam, m.Deger(Sayac.Kazanc), 1e-6);
    }
    [Test] public void Basarimlar()
    {
        var v = new LimanVerisi(); var m = new MetaServisi(v);
        int toplam = 0; foreach (var z in MetaServisi.BasarimKademe) toplam += z.Length; Assert.GreaterOrEqual(toplam, 30);
        Assert.IsFalse(m.BasarimHazir(0)); m.Say(Sayac.Konteyner, 1000);
        Assert.IsTrue(m.BasarimAl(0)); Assert.IsTrue(m.BasarimAl(0)); Assert.IsFalse(m.BasarimAl(0));
        Assert.AreEqual(MetaServisi.BasarimOdul(0) + MetaServisi.BasarimOdul(1), v.meta.elmas, 1e-9);
    }
    [Test] public void GirisSerisi()
    {
        var v = new LimanVerisi(); var m = new MetaServisi(v); var r = new System.Random(1);
        Assert.AreEqual(1, m.GirisKontrol(10, r).Value.gun); Assert.IsNull(m.GirisKontrol(10, r));
        for (long g = 11; g <= 16; g++) m.GirisKontrol(g, r);
        Assert.AreEqual(7, v.meta.seriGun); Assert.AreEqual(5 * 6 + 30, v.meta.elmas, 1e-9);
        var o = m.GirisKontrol(18, r).Value; Assert.IsTrue(o.seriKirildi); Assert.AreEqual(1, v.meta.seriGun);
        Assert.IsTrue(m.SeriKurtar()); Assert.AreEqual(8, v.meta.seriGun); Assert.IsFalse(m.SeriKurtar());
        for (long g = 19; g < 19 + 20; g++) m.GirisKontrol(g, r);
        Assert.AreEqual(28, v.meta.seriGun); Assert.GreaterOrEqual(v.meta.kaptanlar.Count, 1, "28. gün kaptan");
    }
    [Test] public void SisGemileriYavaslatir()
    {
        var v = new LimanVerisi(); var m = new MetaServisi(v); v.meta.sehir = 1; m.Hesapla();
        var s = new LimanSim(v); var o = new OlayYoneticisi(s, 2);
        o.TeklifEt(OlayYoneticisi.Tur.Sis); o.Sec(false); Assert.AreEqual(OlayYoneticisi.SisGelis, s.gelisCarpan, 1e-9);
        for (int i = 0; i < 700; i++) o.Adim(0.1); Assert.AreEqual(1, s.gelisCarpan, 1e-9);
        v.para = 1e9; o.TeklifEt(OlayYoneticisi.Tur.Sis); o.Sec(true); Assert.AreEqual(1, s.gelisCarpan, 1e-9); Assert.Less(v.para, 1e9);
    }
    [Test] public void RihtimKaptaniVipKabulEder()
    {
        var v = new LimanVerisi(); var m = new MetaServisi(v); var k = System.Array.Find(MetaServisi.Kaptanlar, x => x.rol == Rol.Rihtim);
        m.KaptanEkle(k.id); m.Ata(k.id); var s = new LimanSim(v); var o = new OlayYoneticisi(s, 2);
        o.TeklifEt(OlayYoneticisi.Tur.Vip); for (int i = 0; i < 30; i++) o.Adim(0.1);
        Assert.AreEqual(OlayYoneticisi.Tur.Yok, o.Teklif); Assert.IsTrue(s.siradakiVip);
    }
    [Test] public void SehirIkiDahaDegerli()
    {
        var a = new LimanVerisi(); new MetaServisi(a); var b = new LimanVerisi(); var mb = new MetaServisi(b); b.meta.sehir = 1; mb.Hesapla();
        Assert.AreEqual(60, Ekonomi.KonteynerDeger(b) / Ekonomi.KonteynerDeger(a), 1e-9);
        Assert.AreEqual(120, Ekonomi.Maliyet(b, Birim.Vinc) / Ekonomi.Maliyet(a, Birim.Vinc), 1);
    }
}
