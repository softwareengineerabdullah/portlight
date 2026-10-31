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
        readonly Image[] sekmeArka = new Image[7];
        RectTransform yatirimci; Text yatirimciYazi;
        int sekme, frOnay = -1; float panelT;
        MetaServisi Meta => Oyun?.Meta;
        MonetizeServisi Mon => Oyun?.Mon;
        long Unix => PortlightOyun.Simdi();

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
            Text hap = null;
            var hb = Dugme(ic, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-560, -126), new Vector2(-270, -34), "", true, () => { Haptik.Acik = !Haptik.Acik; hap.text = Dil.T(Haptik.Acik ? "haptik.acik" : "haptik.kapali"); Haptik.Oynat(Haptik.Tur.Hafif); }, Komur);
            hap = hb.GetComponentInChildren<Text>(); hap.fontSize = 28; hap.text = Dil.T(Haptik.Acik ? "haptik.acik" : "haptik.kapali");
            Text sesY = null;
            var sb = Dugme(ic, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-850, -126), new Vector2(-580, -34), "", true, () => { SesServisi.Ayar = (SesServisi.Ayar + 1) % 3; sesY.text = Dil.T("ses." + SesServisi.Ayar); }, Komur);
            sesY = sb.GetComponentInChildren<Text>(); sesY.fontSize = 28; sesY.text = Dil.T("ses." + SesServisi.Ayar);
            // sekme sırası: Görevler, Başarım, Kaptan, Ofis, Franchise, Sezon, Mağaza (Ofis = 6)
            int[] sira = { 0, 1, 2, 6, 3, 4, 5 };
            float gen = (1170 - 72 - 60 - 6 * 8) / 7f;
            for (int j = 0; j < 7; j++)
            {
                int i = sira[j], s = i; float x = 30 + j * (gen + 8);
                var b = Dugme(ic, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -256), new Vector2(x + gen, -156), Dil.T("sekme." + i), true, () => { sekme = s; frOnay = -1; PanelYenile(); }, Komur);
                b.GetComponentInChildren<Text>().fontSize = 23; sekmeArka[i] = b.GetComponent<Image>();
            }
            icerik = Kutu(ic, "Icerik", Vector2.zero, Vector2.one, new Vector2(30, 30), new Vector2(-30, -286), new Color(0, 0, 0, 0));
            panel.gameObject.SetActive(false);
            // Liman Yatırımcısı: 15 dk ×2 gelir (ödüllü reklam, günde 6)
            yatirimci = Kutu(kok, "Yatirimci", new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -444), new Vector2(476, -370), Altin);
            yatirimci.gameObject.AddComponent<Button>().onClick.AddListener(() => Oyun.ReklamIzle(Reklam.Yatirimci));
            yatirimciYazi = Metin(yatirimci, "Y", "", 30, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true);
            panel.SetAsLastSibling();
        }

        void MetaGuncelle()
        {
            var m = Meta; if (m == null) return; var d = Oyun.Veri.meta;
            svYazi.text = Dil.T("sv.kisa", m.Seviye);
            svDolu.anchorMax = new Vector2(m.Seviye >= MetaServisi.FranchiseSv ? 1 : Mathf.Clamp01((float)m.SeviyeIlerleme), 1);
            svDolu.GetComponent<Image>().color = m.FranchiseAcik ? Altin : Terra;
            elmasYazi.text = Ekonomi.Sayi(d.elmas); yildizYazi.text = d.yildiz.ToString();
            int hazir = HazirSayisi() + (Mon.SezonAlinabilir(false) || Mon.SezonAlinabilir(true) ? 1 : 0) + (Mon.Uygun(Reklam.Sandik) ? 1 : 0); rozet.SetActive(hazir > 0); rozetYazi.text = hazir.ToString();
            metaSerit.gameObject.SetActive(Oyun.Veri.ftue >= 5);
            if (panel.gameObject.activeSelf) { panelT -= Time.deltaTime; if (panelT <= 0) PanelYenile(); }
            var mon = Mon; long kalan = mon.YatKalan; bool olayVar = Oyun.Olay.Teklif != OlayYoneticisi.Tur.Yok;
            bool yatGoster = Oyun.Veri.ftue >= 5 && !olayVar && (kalan > 0 || mon.Uygun(Reklam.Yatirimci));
            if (yatirimci.gameObject.activeSelf != yatGoster) yatirimci.gameObject.SetActive(yatGoster);
            if (yatGoster)
            {
                yatirimciYazi.text = kalan > 0 ? Dil.T("rek.yat.aktif", $"{kalan / 60}:{kalan % 60:00}") + (mon.Uygun(Reklam.Yatirimci) ? "  +" : "") : Dil.T("rek.yat.teklif") + Izle();
                yatirimci.GetComponent<Image>().color = kalan > 0 ? Yesil : Altin;
            }
        }
        int HazirSayisi()
        {
            var m = Meta; var d = Oyun.Veri.meta; int n = m.HazirBasarimSayisi() + (m.BonusHazir ? 1 : 0) + (m.FranchiseAcik ? 1 : 0) + Oyun.Etkinlik.Hazir;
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
            switch (sekme) { case 0: GorevSekme(); break; case 1: BasarimSekme(); break; case 2: KaptanSekme(); break; case 3: FranchiseSekme(); break; case 4: SezonSekme(); break; case 6: OfisSekme(); break; case 7: DefterSekme(); break; default: MagazaSekme(); break; }
            for (int i = 0; i < 7; i++) sekmeArka[i].color = i == sekme ? Terra : Pasif;
        }

        // ------------------------------------------------------------ Görevler
        void GorevSekme()
        {
            var m = Meta; var d = Oyun.Veri.meta; float y = 0;
            EtkinlikKart(ref y);
            var s = Satir(ref y, 110);
            Metin(s, "Seri", Dil.T("giris.seri", (d.seriGun - 1) % MetaServisi.SeriDongu + 1, MetaServisi.SeriDongu), 36, Komur, TextAnchor.MiddleLeft, new Vector2(32, -20), new Vector2(700, 70), true);
            if (Mon.Uygun(Reklam.SeriKoruma))
                Dugme(s, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-380, -40), new Vector2(-24, 40), Dil.T("rek.seri.teklif", d.kurtarilabilirSeri) + Izle(), true, () => Oyun.ReklamIzle(Reklam.SeriKoruma, 0, PanelYenile), Altin);
            else Metin(s, "EnIyi", Dil.T("giris.eniyi", d.seriEnIyi), 30, Gri, TextAnchor.MiddleRight, new Vector2(-32, -20), new Vector2(400, 70), false, true);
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
            var df = Satir(ref y, 96); int dv = 0, dt = 0; for (int s = 0; s < 5; s++) { dv += Defter.Sayi(d, (Defter.Sayfa)s); dt += Defter.Toplam((Defter.Sayfa)s); }
            Metin(df, "D", Dil.T("defter.durum", dv, dt), 28, Komur, TextAnchor.MiddleLeft, new Vector2(32, -18), new Vector2(600, 60), true);
            Dugme(df, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-380, -36), new Vector2(-24, 36), Dil.T("defter.ac"), true, () => { sekme = 7; PanelYenile(); }, Komur);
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
                Portre(s, t, new Vector2(32, -56));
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
            if (Mon.Uygun(Reklam.Sandik)) Dugme(sd, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-300, -200), new Vector2(-24, -132), Dil.T("rek.sandik") + Izle(), true, () => Oyun.ReklamIzle(Reklam.Sandik, 0, PanelYenile), Altin);
        }
        readonly System.Random sandikR = new();
        void SandikAc()
        {
            var m = Meta; int once = Oyun.Veri.meta.kaptanlar.Count;
            int id = m.SandikAc(sandikR); if (id < 0) return;
            Haptik.Oynat(Haptik.Tur.Basari); var t = MetaServisi.Kaptanlar[id]; bool yeni = Oyun.Veri.meta.kaptanlar.Count > once;
            if (yeni && m.Atanan(t.rol) < 0) m.Ata(id);
            Oyun.Kaydet(); PanelYenile(); SandikGoster(id, yeni);
        }
        static string BonusMetni(KaptanTanim t, int sv)
        {
            double b = MetaServisi.KaptanBonus(t.nadir, sv);
            double g = t.bonus switch { Bonus.Hiz => t.rol == Rol.Mudur ? b / 2 : b, Bonus.Sogutmali => b * 3, Bonus.KasaTavan => b * 2, Bonus.Cevrimdisi => b * 4, _ => b };
            return Dil.T("bonus." + (int)t.bonus, t.bonus == Bonus.Cevrimdisi ? g.ToString("0.#") : (g * 100).ToString("0"));
        }
        /// Kaptan portresi: nadirlik renginde halka + 3D büst görüntüsü (Resources/Kaptan, editörde KaptanPortre üretir).
        /// Görüntü yoksa baş harfler gösterilir.
        void Portre(RectTransform p, KaptanTanim t, Vector2 konum)
        {
            var c = Kutu(p, "Portre", new Vector2(0, 1), new Vector2(0, 1), konum + new Vector2(0, -88), konum + new Vector2(88, 0), NadirRenk[(int)t.nadir]);
            c.GetComponent<Image>().pixelsPerUnitMultiplier = 0.1f;
            var sp = Resources.Load<Sprite>($"Kaptan/k{t.id:00}");
            if (sp == null) { var ad = t.ad.Split(' '); Metin(c, "Y", $"{ad[0][0]}{(ad.Length > 1 ? ad[1][0] : ' ')}", 34, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true); return; }
            var go = new GameObject("Bust", typeof(RectTransform), typeof(Image)); var rt = (RectTransform)go.transform; rt.SetParent(c, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(5, 5); rt.offsetMax = new Vector2(-5, -5);
            var im = go.GetComponent<Image>(); im.sprite = sp; im.preserveAspect = true; im.raycastTarget = false;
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
            // liman haritası: 6 şehir (açık, sıradaki koşulu, kilitli) + soluk "Yakında" durakları
            Baslik(ref y, Dil.T("harita"));
            for (int k = 0; k < MetaServisi.Sehirler.Length; k++)
            {
                var sh = MetaServisi.Sehirler[k]; var r = Satir(ref y, 156);
                bool burada = k == d.sehir, acik = k <= d.acikSehir, siradaki = k == d.acikSehir + 1;
                Metin(r, "Ad", $"{k + 1}.  {Dil.T(sh.anahtar)}", 34, acik || siradaki ? Komur : Gri, TextAnchor.UpperLeft, new Vector2(32, -16), new Vector2(640, 46), true);
                Metin(r, "M", Dil.T("sehir.m." + k), 25, Gri, TextAnchor.UpperLeft, new Vector2(32, -66), new Vector2(660, 38));
                string durum = burada ? Dil.T("harita.burada") : acik ? Dil.T("harita.acik") : siradaki ? Dil.T("harita.sart", sh.yildizSart, Ekonomi.Sayi(m.Lisans(k))) : Dil.T("harita.kilit");
                Metin(r, "D", durum, 25, burada ? Yesil : siradaki && m.SehirAcilabilir(k) ? Altin : Gri, TextAnchor.UpperLeft, new Vector2(32, -106), new Vector2(660, 38), burada);
                if (m.FranchiseAcik && m.SehirAcilabilir(k))
                    FranchiseDugme(r, k, new Vector2(0.62f, 0.2f), new Vector2(0.98f, 0.8f), burada ? "fr.tekrar" : k > d.acikSehir ? "harita.ac" : "harita.git");
            }
            foreach (var ys in MetaServisi.YakindaSehirler)
            {
                var r = Satir(ref y, 96); r.GetComponent<Image>().color = new Color(1, 1, 1, 0.35f);
                Metin(r, "Ad", Dil.T(ys), 30, Pasif, TextAnchor.MiddleLeft, new Vector2(32, -20), new Vector2(600, 50), true);
                Metin(r, "Y", Dil.T("harita.yakinda"), 26, Pasif, TextAnchor.MiddleRight, new Vector2(-32, -20), new Vector2(300, 50), false, true);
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

        // ------------------------------------------------------------ Sezon (28 gün, ücretsiz + premium şerit)
        void SezonSekme()
        {
            var mon = Mon; var g = Oyun.Veri.magaza; float y = 0; long gun = PortlightOyun.YerelGun();
            var s = Satir(ref y, 230);
            Metin(s, "Ad", Dil.T("sezon.ad", MonetizeServisi.SezonNo(gun) + 1), 38, Komur, TextAnchor.UpperLeft, new Vector2(32, -24), new Vector2(600, 56), true);
            Metin(s, "Kalan", Dil.T("sezon.kalan", MonetizeServisi.SezonBitisGun(gun) - gun), 28, Gri, TextAnchor.UpperRight, new Vector2(-32, -32), new Vector2(400, 44), false, true);
            Metin(s, "Sv", $"{Dil.T("sezon.kademe", mon.SezonSeviye, MonetizeServisi.SezonKademe)}  ·  {Dil.T("sezon.nasil")}", 28, Gri, TextAnchor.UpperLeft, new Vector2(32, -92), new Vector2(1000, 44));
            Cubuk(s, 32, 560, -160, (float)mon.SezonIlerleme, Terra);
            if (!g.sezonPremium) Dugme(s, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-460, 18), new Vector2(-24, 70), Dil.T("sezon.premium.al", Oyun.magaza.Fiyat("sezon")), Oyun.magaza.Hazir, () => Oyun.SatinAl("sezon"), Altin);
            else Metin(s, "P", Dil.T("sezon.premium.var"), 28, Altin, TextAnchor.MiddleRight, new Vector2(-32, -170), new Vector2(500, 44), true, true);
            SeritSatir(ref y, false); SeritSatir(ref y, true);
            Baslik(ref y, Dil.T("sezon.siradaki"));
            int bas = Mathf.Clamp(Mathf.Min(g.sezonUcretsiz, g.sezonPremium ? g.sezonPremiumAlinan : g.sezonUcretsiz) + 1, 1, MonetizeServisi.SezonKademe - 5);
            for (int k = bas; k < bas + 6 && k <= MonetizeServisi.SezonKademe; k++)
            {
                var r = Satir(ref y, 84); bool acik = k <= mon.SezonSeviye;
                Metin(r, "K", k.ToString(), 32, acik ? Terra : Pasif, TextAnchor.MiddleLeft, new Vector2(32, -16), new Vector2(80, 50), true);
                Metin(r, "U", OdulMetni(MonetizeServisi.Odul(k, false)), 28, k <= g.sezonUcretsiz ? Pasif : Komur, TextAnchor.MiddleLeft, new Vector2(120, -16), new Vector2(420, 50));
                Metin(r, "P", OdulMetni(MonetizeServisi.Odul(k, true)), 28, k <= g.sezonPremiumAlinan ? Pasif : Altin, TextAnchor.MiddleLeft, new Vector2(560, -16), new Vector2(460, 50), true);
            }
        }
        void SeritSatir(ref float y, bool premium)
        {
            var mon = Mon; var g = Oyun.Veri.magaza; var s = Satir(ref y, 120); int alinan = premium ? g.sezonPremiumAlinan : g.sezonUcretsiz;
            Metin(s, "Ad", Dil.T(premium ? "sezon.premium" : "sezon.ucretsiz"), 32, premium ? Altin : Komur, TextAnchor.UpperLeft, new Vector2(32, -18), new Vector2(600, 46), true);
            string sonraki = alinan < MonetizeServisi.SezonKademe ? OdulMetni(MonetizeServisi.Odul(alinan + 1, premium)) : Dil.T("tamamlandi");
            Metin(s, "Odul", Dil.T("sezon.sonraki", sonraki), 26, Gri, TextAnchor.UpperLeft, new Vector2(32, -68), new Vector2(700, 40));
            bool hazir = mon.SezonAlinabilir(premium);
            Dugme(s, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-250, -42), new Vector2(-24, 42), Dil.T("al"), hazir, () => { if (mon.SezonAl(premium, sandikR)) { Oyun.Kaydet(); PanelYenile(); } }, premium ? Altin : Terra);
        }
        static string OdulMetni(SezonOdul o) => o.tur switch
        {
            OdulTur.Elmas => Dil.T("giris.elmas", o.miktar),
            OdulTur.Kaptan => Dil.T("odul.kaptan", Dil.T("nadir." + o.miktar)),
            _ => Dil.T("odul.kozmetik"),
        };

        // ------------------------------------------------------------ Mağaza
        static readonly string[] MagazaSira = { "hosgeldin", "sehirpaket", "limanizni", "sezon", "elmas100", "elmas350", "elmas850", "elmas1900", "elmas4500", "destek" };
        void MagazaSekme()
        {
            var mon = Mon; float y = 0; long t = Unix; var ms = Oyun.magaza;
            foreach (var id in MagazaSira)
            {
                if (!mon.Satista(id, t)) { if (id == "limanizni" && mon.Sahip(id)) { var sv = Satir(ref y, 96); Metin(sv, "A", Dil.T("mag.limanizni.var"), 30, Yesil, TextAnchor.MiddleLeft, new Vector2(32, -22), new Vector2(1000, 50), true); } continue; }
                bool ozel = id == "hosgeldin" || id == "sehirpaket" || id == "limanizni";
                var s = Satir(ref y, ozel ? 160 : 112);
                string ad = Dil.T("mag." + id), sure = mon.TeklifKalan(id, t) is var k && k > 0 ? "  ·  " + Dil.T("mag.kalan", k / 3600, k % 3600 / 60) : "";
                Metin(s, "Ad", ad + sure, 32, ozel ? Terra : Komur, TextAnchor.UpperLeft, new Vector2(32, -18), new Vector2(720, 46), true);
                Metin(s, "Ac", Dil.T("mag." + id + ".ac"), 25, Gri, TextAnchor.UpperLeft, new Vector2(32, -68), new Vector2(700, 80)).horizontalOverflow = HorizontalWrapMode.Wrap;
                string uid = id; Dugme(s, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-270, -42), new Vector2(-24, 42), ms.Fiyat(id), ms.Hazir, () => { Oyun.SatinAl(uid); PanelYenile(); }, ozel ? Altin : Terra);
            }
            var g = Satir(ref y, 96);
            Metin(g, "Not", Dil.T("mag.kutu"), 24, Gri, TextAnchor.MiddleLeft, new Vector2(32, -22), new Vector2(700, 50));
            Dugme(g, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-300, -36), new Vector2(-24, 36), Dil.T("mag.geriyukle"), ms.Hazir, () => ms.GeriYukle(), Komur);
        }
        /// Liman İzni varsa reklam izlenmez: düğmede "izle" işareti gösterilmez.
        string Izle() => Mon.ReklamsizAl ? "" : "  ▶";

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
            var btn = b.gameObject.AddComponent<Button>(); btn.interactable = aktif; btn.onClick.AddListener(() => SesServisi.Cal("tik", 0.5f)); btn.onClick.AddListener(f);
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
