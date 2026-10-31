using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Portlight
{
    /// Meta arayüzü: üst şeridin altında Liman Seviyesi + elmas + ★ şeridi, "Liman" paneli (Görevler, Başarımlar,
    /// Kaptanlar, Franchise + Kalıcı Ağaç) ve giriş ödülü penceresi. Panel içeriği her yenilemede baştan kurulur (basit, küçük).
    public partial class ArayuzUI
    {
        static readonly Color Mor = Hex("#8A6FB0"), SatirRenk = new Color(0.94f, 0.92f, 0.89f, 1f);
        static readonly Color[] NadirRenk = { Hex("#8E8A84"), Hex("#5E9CC2"), Hex("#8A6FB0"), Hex("#D9A441") };
        RectTransform metaSerit, svDolu, panel, icerik; Text svYazi, elmasYazi, yildizYazi, rozetYazi; GameObject rozet, giris;
        readonly Image[] sekmeArka = new Image[4];
        int sekme, frOnay = -1; float panelT;
        MetaServisi Meta => Oyun?.Meta;

        void MetaKur()
        {
            metaSerit = Kutu(kok, "MetaSerit", new Vector2(0, 1), new Vector2(1, 1), new Vector2(36, -350), new Vector2(-36, -266), Panel);
            svYazi = Metin(metaSerit, "Sv", "", 34, Komur, TextAnchor.MiddleLeft, new Vector2(32, -8), new Vector2(250, 68), true);
            var bar = Kutu(metaSerit, "SvBar", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(270, -9), new Vector2(520, 9), new Color(0, 0, 0, 0.08f));
            svDolu = Kutu(bar, "Dolu", Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero, Terra);
            Ikon(metaSerit, new Vector2(572, 0), false); elmasYazi = Metin(metaSerit, "Elmas", "", 34, Komur, TextAnchor.MiddleLeft, new Vector2(600, -8), new Vector2(150, 68), true);
            Ikon(metaSerit, new Vector2(762, 0), true); yildizYazi = Metin(metaSerit, "Yildiz", "", 34, Komur, TextAnchor.MiddleLeft, new Vector2(790, -8), new Vector2(110, 68), true);
            var lb = Kutu(metaSerit, "LimanBtn", new Vector2(1, 0), new Vector2(1, 1), new Vector2(-200, 10), new Vector2(-10, -10), Komur);
            lb.gameObject.AddComponent<Button>().onClick.AddListener(PanelAc);
            Metin(lb, "Y", Dil.T("liman"), 34, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true);
            var rz = Kutu(lb, "Rozet", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -22), new Vector2(18, 24), Terra); rozet = rz.gameObject;
            rozetYazi = Metin(rz, "Y", "", 26, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true);
            rozetYazi.rectTransform.offsetMin = rozetYazi.rectTransform.offsetMax = Vector2.zero;

            panel = Kutu(kok, "MetaPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.1f, 0.11f, 0.15f, 0.55f));
            var ic = Kutu(panel, "Ic", Vector2.zero, Vector2.one, new Vector2(36, 120), new Vector2(-36, -200), KartRenk);
            Metin(ic, "Baslik", Dil.T("liman"), 56, Komur, TextAnchor.UpperLeft, new Vector2(44, -40), new Vector2(600, 70), true);
            Dugme(ic, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-250, -126), new Vector2(-34, -34), Dil.T("kapat"), true, PanelKapat, Pasif);
            float gen = (1170 - 72 - 60 - 3 * 14) / 4f;
            for (int i = 0; i < 4; i++)
            {
                int s = i; float x = 30 + i * (gen + 14);
                var b = Dugme(ic, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -256), new Vector2(x + gen, -156), Dil.T("sekme." + i), true, () => { sekme = s; frOnay = -1; PanelYenile(); }, Komur);
                sekmeArka[i] = b.GetComponent<Image>();
            }
            icerik = Kutu(ic, "Icerik", Vector2.zero, Vector2.one, new Vector2(30, 30), new Vector2(-30, -286), new Color(0, 0, 0, 0));
            panel.gameObject.SetActive(false);
        }

        void MetaGuncelle()
        {
            var m = Meta; if (m == null) return; var d = Oyun.Veri.meta;
            svYazi.text = Dil.T("sv.kisa", m.Seviye);
            svDolu.anchorMax = new Vector2(m.Seviye >= MetaServisi.FranchiseSv ? 1 : Mathf.Clamp01((float)m.SeviyeIlerleme), 1);
            svDolu.GetComponent<Image>().color = m.FranchiseAcik ? Altin : Terra;
            elmasYazi.text = Ekonomi.Sayi(d.elmas); yildizYazi.text = d.yildiz.ToString();
            int hazir = HazirSayisi(); rozet.SetActive(hazir > 0); rozetYazi.text = hazir.ToString();
            metaSerit.gameObject.SetActive(Oyun.Veri.ftue >= 5);
            if (panel.gameObject.activeSelf) { panelT -= Time.deltaTime; if (panelT <= 0) PanelYenile(); }
        }
        int HazirSayisi()
        {
            var m = Meta; var d = Oyun.Veri.meta; int n = m.HazirBasarimSayisi() + (m.BonusHazir ? 1 : 0) + (m.FranchiseAcik ? 1 : 0);
            foreach (var g in d.gunluk) if (!g.alindi && m.Tamam(g)) n++;
            foreach (var g in d.haftalik) if (!g.alindi && m.Tamam(g)) n++;
            return n;
        }

        void PanelAc() { panel.gameObject.SetActive(true); panel.SetAsLastSibling(); frOnay = -1; PanelYenile(); }
        void PanelKapat() => panel.gameObject.SetActive(false);

        void PanelYenile()
        {
            panelT = 0.5f;
            for (int i = icerik.childCount - 1; i >= 0; i--) Destroy(icerik.GetChild(i).gameObject);
            for (int i = 0; i < 4; i++) sekmeArka[i].color = i == sekme ? Terra : Pasif;
            switch (sekme) { case 0: GorevSekme(); break; case 1: BasarimSekme(); break; case 2: KaptanSekme(); break; default: FranchiseSekme(); break; }
        }

        // ------------------------------------------------------------ Görevler
        void GorevSekme()
        {
            var m = Meta; var d = Oyun.Veri.meta; float y = 0;
            var s = Satir(ref y, 110);
            Metin(s, "Seri", Dil.T("giris.seri", (d.seriGun - 1) % MetaServisi.SeriDongu + 1, MetaServisi.SeriDongu), 36, Komur, TextAnchor.MiddleLeft, new Vector2(32, -20), new Vector2(700, 70), true);
            Metin(s, "EnIyi", Dil.T("giris.eniyi", d.seriEnIyi), 30, Gri, TextAnchor.MiddleRight, new Vector2(-32, -20), new Vector2(400, 70), false, true);
            Baslik(ref y, Dil.T("gunluk"));
            foreach (var g in d.gunluk) GorevSatir(ref y, g);
            s = Satir(ref y, 120);
            Metin(s, "B", Dil.T("bonus"), 34, Komur, TextAnchor.MiddleLeft, new Vector2(32, -24), new Vector2(600, 70), true);
            OdulDugme(s, d.bonusAlindi, m.BonusHazir, MetaServisi.GunlukBonus, () => { if (m.BonusAl()) Yazi(Dil.T("giris.elmas", MetaServisi.GunlukBonus), Buz); });
            Baslik(ref y, Dil.T("haftalik"));
            foreach (var g in d.haftalik) GorevSatir(ref y, g);
        }
        void GorevSatir(ref float y, GorevKayit g)
        {
            var m = Meta; var s = Satir(ref y, 150);
            Metin(s, "Ad", Dil.T("gorev." + g.tur, Ekonomi.Sayi(g.hedef)), 34, Komur, TextAnchor.UpperLeft, new Vector2(32, -24), new Vector2(720, 50), true);
            double il = m.Ilerleme(g); Cubuk(s, 32, 540, -100, (float)(il / g.hedef), m.Tamam(g) ? Yesil : Terra);
            Metin(s, "Il", $"{Ekonomi.Sayi(il)} / {Ekonomi.Sayi(g.hedef)}", 28, Gri, TextAnchor.MiddleLeft, new Vector2(560, -82), new Vector2(240, 40));
            OdulDugme(s, g.alindi, m.Tamam(g), g.odul, () => { if (m.GorevAl(g)) Yazi(Dil.T("giris.elmas", g.odul), Buz); });
        }

        // ------------------------------------------------------------ Başarımlar
        void BasarimSekme()
        {
            var m = Meta; var d = Oyun.Veri.meta; float y = 0;
            for (int z = 0; z < 8; z++)
            {
                var s = Satir(ref y, 150); var kd = MetaServisi.BasarimKademe[z]; int k = d.basarim[z]; bool bitti = k >= kd.Length;
                Metin(s, "Ad", $"{Dil.T("bas.ad." + z)}  ·  {Mathf.Min(k + 1, kd.Length)}/{kd.Length}", 34, Komur, TextAnchor.UpperLeft, new Vector2(32, -20), new Vector2(720, 50), true);
                if (bitti) { Metin(s, "T", Dil.T("tamamlandi"), 30, Yesil, TextAnchor.MiddleRight, new Vector2(-32, -48), new Vector2(300, 50), true, true); continue; }
                Metin(s, "Hedef", Dil.T("bas." + z, Ekonomi.Sayi(kd[k])), 28, Gri, TextAnchor.UpperLeft, new Vector2(32, -68), new Vector2(620, 40));
                double deger = m.BasarimDeger(z); Cubuk(s, 32, 640, -118, (float)(deger / kd[k]), m.BasarimHazir(z) ? Yesil : Terra);
                int zz = z, odul = MetaServisi.BasarimOdul(k);
                OdulDugme(s, false, m.BasarimHazir(z), odul, () => { if (m.BasarimAl(zz)) Yazi(Dil.T("giris.elmas", odul), Buz); });
            }
        }

        // ------------------------------------------------------------ Kaptanlar
        void KaptanSekme()
        {
            var m = Meta; var d = Oyun.Veri.meta; float y = 0;
            for (int rol = 0; rol < 5; rol++)
            {
                var s = Satir(ref y, 170); var r = (Rol)rol; int id = m.Atanan(r);
                Metin(s, "Rol", Dil.T("rol." + rol), 28, Gri, TextAnchor.UpperLeft, new Vector2(32, -16), new Vector2(600, 40));
                var sahip = d.kaptanlar.FindAll(k => MetaServisi.Kaptanlar[k.id].rol == r);
                if (id < 0)
                {
                    Metin(s, "Yok", Dil.T(sahip.Count > 0 ? "kap.bos" : "kap.yok"), 30, Gri, TextAnchor.UpperLeft, new Vector2(32, -70), new Vector2(700, 50));
                    if (sahip.Count > 0) { int ilk = sahip[0].id; Dugme(s, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-250, -46), new Vector2(-24, 46), Dil.T("ata"), true, () => { m.Ata(ilk); PanelYenile(); }); }
                    continue;
                }
                var t = MetaServisi.Kaptanlar[id]; var kk = m.Kaptan(id);
                Monogram(s, t, new Vector2(32, -56));
                Metin(s, "Ad", $"{t.ad}  ·  {Dil.T("nadir." + (int)t.nadir)} {Dil.T("sv", kk.sv)}", 32, Komur, TextAnchor.UpperLeft, new Vector2(140, -56), new Vector2(640, 46), true);
                Metin(s, "Bonus", BonusMetni(t, kk.sv) + (Dil.T("oto." + rol) is var o && o.Length > 0 ? "  ·  " + o : ""), 26, Gri, TextAnchor.UpperLeft, new Vector2(140, -104), new Vector2(760, 40));
                if (sahip.Count > 1)
                {
                    int sira = sahip.FindIndex(k => k.id == id), sonraki = sahip[(sira + 1) % sahip.Count].id;
                    Dugme(s, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-250, -46), new Vector2(-24, 46), Dil.T("degistir"), true, () => { m.Ata(sonraki); PanelYenile(); }, Komur);
                }
            }
            foreach (var sn in MetaServisi.Sinerjiler)
                if (m.SinerjiAktif(sn)) { var s = Satir(ref y, 80); Metin(s, "S", Dil.T("sinerji", MetaServisi.Kaptanlar[sn.a].ad, MetaServisi.Kaptanlar[sn.b].ad, (sn.deger * 100).ToString("0")), 28, Yesil, TextAnchor.MiddleLeft, new Vector2(32, -14), new Vector2(1000, 50), true); }
            var sd = Satir(ref y, 230); var ol = m.SandikOlasilik();
            Metin(sd, "Ad", Dil.T("sandik"), 38, Komur, TextAnchor.UpperLeft, new Vector2(32, -24), new Vector2(600, 56), true);
            Metin(sd, "Kol", Dil.T("koleksiyon", d.kaptanlar.Count, MetaServisi.Kaptanlar.Length), 28, Gri, TextAnchor.UpperLeft, new Vector2(32, -86), new Vector2(600, 40));
            Metin(sd, "Ol", Dil.T("sandik.olas", ol[0].ToString("0.#"), ol[1].ToString("0.#"), ol[2].ToString("0.#"), ol[3].ToString("0.#")), 24, Gri, TextAnchor.UpperLeft, new Vector2(32, -150), new Vector2(1000, 40));
            Dugme(sd, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-300, -120), new Vector2(-24, -24), Dil.T("sandik.ac", MetaServisi.SandikElmas), d.elmas >= MetaServisi.SandikElmas, SandikAc);
        }
        readonly System.Random sandikR = new();
        void SandikAc()
        {
            var m = Meta; int once = Oyun.Veri.meta.kaptanlar.Count;
            int id = m.SandikAc(sandikR); if (id < 0) return;
            var t = MetaServisi.Kaptanlar[id]; bool yeni = Oyun.Veri.meta.kaptanlar.Count > once;
            if (yeni && m.Atanan(t.rol) < 0) m.Ata(id);
            Yazi(yeni ? Dil.T("kap.yeni", t.ad) : Dil.T("kap.kopya", t.ad, m.Kaptan(id).sv), NadirRenk[(int)t.nadir]);
            Oyun.Kaydet(); PanelYenile();
        }
        static string BonusMetni(KaptanTanim t, int sv)
        {
            double b = MetaServisi.KaptanBonus(t.nadir, sv);
            double g = t.bonus switch { Bonus.Hiz => t.rol == Rol.Mudur ? b / 2 : b, Bonus.Sogutmali => b * 3, Bonus.KasaTavan => b * 2, Bonus.Cevrimdisi => b * 4, _ => b };
            return Dil.T("bonus." + (int)t.bonus, t.bonus == Bonus.Cevrimdisi ? g.ToString("0.#") : (g * 100).ToString("0"));
        }
        /// Kaptan portresi yerine geçici monogram (nadirlik renginde daire + baş harfler). Portre stili Abdullah'ın kararını bekliyor.
        void Monogram(RectTransform p, KaptanTanim t, Vector2 konum)
        {
            var c = Kutu(p, "Monogram", new Vector2(0, 1), new Vector2(0, 1), konum + new Vector2(0, -88), konum + new Vector2(88, 0), NadirRenk[(int)t.nadir]);
            c.GetComponent<Image>().pixelsPerUnitMultiplier = 0.1f;
            var ad = t.ad.Split(' '); Metin(c, "Y", $"{ad[0][0]}{(ad.Length > 1 ? ad[1][0] : ' ')}", 34, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true);
        }

        // ------------------------------------------------------------ Franchise + Kalıcı Ağaç
        void FranchiseSekme()
        {
            var m = Meta; var d = Oyun.Veri.meta; float y = 0;
            var s = Satir(ref y, 250);
            Metin(s, "Sehir", Dil.T("fr.sehir", Dil.T(MetaServisi.Sehirler[d.sehir].anahtar)), 38, Komur, TextAnchor.UpperLeft, new Vector2(32, -24), new Vector2(800, 56), true);
            Metin(s, "Sv", $"{Dil.T("sv.kisa", m.Seviye)} / {MetaServisi.FranchiseSv}", 30, Gri, TextAnchor.UpperLeft, new Vector2(32, -88), new Vector2(400, 44));
            Cubuk(s, 32, 1000, -150, Mathf.Clamp01((m.Seviye - 1 + (float)m.SeviyeIlerleme) / (MetaServisi.FranchiseSv - 1)), m.FranchiseAcik ? Altin : Terra);
            Metin(s, "Not", m.FranchiseAcik ? Dil.T("fr.kazanc", m.YildizKazanc()) : Dil.T("fr.kapali", MetaServisi.FranchiseSv), 30, m.FranchiseAcik ? Komur : Gri, TextAnchor.UpperLeft, new Vector2(32, -180), new Vector2(1000, 44), m.FranchiseAcik);
            if (m.FranchiseAcik)
            {
                var b = Satir(ref y, 130); int sonraki = m.SonrakiSehir; bool ikili = sonraki != d.sehir;
                FranchiseDugme(b, sonraki, ikili ? new Vector2(0, 0) : new Vector2(0, 0), ikili ? new Vector2(0.5f, 1) : new Vector2(1, 1), "fr.sat");
                if (ikili) FranchiseDugme(b, d.sehir, new Vector2(0.5f, 0), new Vector2(1, 1), "fr.tekrar");
            }
            var st = Satir(ref y, 90);
            Metin(st, "Y", Dil.T("yildiz.durum", d.yildiz, MetaServisi.YildizCarpan(d.yildizToplam).ToString("0.00")), 32, Komur, TextAnchor.MiddleLeft, new Vector2(32, -18), new Vector2(1000, 54), true);
            Baslik(ref y, Dil.T("agac"));
            for (int i = 0; i < 7; i++)
            {
                var dl = (Dal)i; var r = Satir(ref y, 124); int k = m.AgacKademe(dl), mx = MetaServisi.AgacMax[i];
                Metin(r, "Ad", $"{Dil.T("dal." + i)}  ·  {k}/{mx}", 32, Komur, TextAnchor.UpperLeft, new Vector2(32, -18), new Vector2(700, 46), true);
                Metin(r, "Etki", Dil.T("dal.etki." + i), 26, Gri, TextAnchor.UpperLeft, new Vector2(32, -70), new Vector2(720, 40));
                if (k >= mx) { Metin(r, "T", Dil.T("tamamlandi"), 28, Yesil, TextAnchor.MiddleRight, new Vector2(-32, -40), new Vector2(300, 46), true, true); continue; }
                int c = MetaServisi.AgacMaliyet(dl, k);
                Dugme(r, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-230, -42), new Vector2(-24, 42), $"★ {c}", d.yildiz >= c, () => { if (m.AgacAl(dl)) { Oyun.Kaydet(); PanelYenile(); } });
            }
        }
        void FranchiseDugme(RectTransform p, int sehir, Vector2 aMin, Vector2 aMax, string anahtar)
        {
            bool onay = frOnay == sehir;
            Dugme(p, aMin, aMax, new Vector2(10, 10), new Vector2(-10, -10), onay ? Dil.T("fr.emin") : Dil.T(anahtar, Dil.T(MetaServisi.Sehirler[sehir].anahtar)), true, () =>
            {
                if (!onay) { frOnay = sehir; PanelYenile(); return; }
                frOnay = -1; if (Oyun.Franchise(sehir)) { PanelKapat(); }
            }, onay ? Altin : Terra);
        }

        // ------------------------------------------------------------ giriş ödülü penceresi
        public void GirisGoster(MetaServisi.GirisOdul o)
        {
            if (giris) Destroy(giris);
            var perde = Kutu(kok, "Giris", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.1f, 0.11f, 0.15f, 0.55f)); giris = perde.gameObject;
            var p = Kutu(perde, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-460, -280), new Vector2(460, 280), KartRenk);
            Metin(p, "Baslik", Dil.T("giris.baslik", o.gun), 52, Komur, TextAnchor.UpperCenter, new Vector2(0, -50), new Vector2(900, 70), true, false, false, true);
            Metin(p, "Alt", o.seriKirildi ? Dil.T("giris.kirildi") : Dil.T("giris.seri", o.gun, MetaServisi.SeriDongu), 32, Gri, TextAnchor.UpperCenter, new Vector2(0, -128), new Vector2(880, 50), false, false, false, true);
            Metin(p, "Tutar", Dil.T("giris.elmas", o.elmas), 80, Buz, TextAnchor.MiddleCenter, new Vector2(0, -200), new Vector2(880, 110), true, false, false, true);
            if (o.kaptan >= 0) Metin(p, "Kaptan", Dil.T("giris.kaptan", MetaServisi.Kaptanlar[o.kaptan].ad), 34, Altin, TextAnchor.MiddleCenter, new Vector2(0, -320), new Vector2(880, 50), true, false, false, true);
            Dugme(p, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-220, 36), new Vector2(220, 140), Dil.T("harika"), true, () => Destroy(giris));
        }

        // ------------------------------------------------------------ yardımcılar
        RectTransform Satir(ref float y, float h)
        {
            var s = Kutu(icerik, "Satir", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -y - h), new Vector2(0, -y), SatirRenk); y += h + 14; return s;
        }
        void Baslik(ref float y, string metin)
        {
            Metin(icerik, "Baslik", metin, 30, Terra, TextAnchor.LowerLeft, new Vector2(8, -y), new Vector2(900, 52), true); y += 62;
        }
        void Cubuk(RectTransform p, float x0, float x1, float yy, float oran, Color c)
        {
            var a = Kutu(p, "Cubuk", new Vector2(0, 1), new Vector2(0, 1), new Vector2(x0, yy - 8), new Vector2(x1, yy + 8), new Color(0, 0, 0, 0.08f));
            if (oran > 0.001f) Kutu(a, "Dolu", Vector2.zero, new Vector2(Mathf.Clamp01(oran), 1), Vector2.zero, Vector2.zero, c);
        }
        void OdulDugme(RectTransform s, bool alindi, bool hazir, int odul, UnityAction f)
        {
            Dugme(s, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-250, -46), new Vector2(-24, 46), alindi ? Dil.T("alindi") : $"+{odul} {Dil.T("elmas")}", !alindi && hazir, () => { f(); Oyun.Kaydet(); PanelYenile(); }, alindi ? Pasif : Buz);
        }
        RectTransform Dugme(RectTransform p, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, string yazi, bool aktif, UnityAction f, Color? renk = null)
        {
            var b = Kutu(p, "Dugme", aMin, aMax, oMin, oMax, aktif ? renk ?? Terra : Pasif);
            var btn = b.gameObject.AddComponent<Button>(); btn.interactable = aktif; btn.onClick.AddListener(f);
            var t = Metin(b, "Y", yazi, 32, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true); t.horizontalOverflow = HorizontalWrapMode.Wrap;
            return b;
        }
        /// Elmas (eşkenar dörtgen) ve ★ (iki kare üst üste: sekiz köşeli yıldız) simgeleri; yazı tipinde emoji gerekmez.
        void Ikon(RectTransform p, Vector2 merkez, bool yildiz)
        {
            var c = yildiz ? Altin : Buz;
            var a = Kutu(p, "Ikon", new Vector2(0, 0.5f), new Vector2(0, 0.5f), merkez - new Vector2(13, 13), merkez + new Vector2(13, 13), c);
            a.GetComponent<Image>().sprite = null; a.localRotation = Quaternion.Euler(0, 0, 45);
            if (yildiz) { var b = Kutu(p, "Ikon2", new Vector2(0, 0.5f), new Vector2(0, 0.5f), merkez - new Vector2(13, 13), merkez + new Vector2(13, 13), c); b.GetComponent<Image>().sprite = null; }
        }
    }
}
