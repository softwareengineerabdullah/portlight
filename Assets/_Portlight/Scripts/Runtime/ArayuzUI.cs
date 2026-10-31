using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Portlight
{
    /// Oyun arayüzü (uGUI, kodla kurulur): üst bilgi şeridi, kasa, 4 yükseltme kartı, darboğaz vurgusu,
    /// olay kartı (karar anları), mükemmel kaldırma göstergesi, ilk 10 dakika rehberi, gemi etiketi,
    /// uçan para yazıları ve çevrimdışı penceresi. Sade, açık paneller; tek vurgu rengi terrakota. Metinler Dil.T().
    public partial class ArayuzUI : MonoBehaviour
    {
        public Sprite yuvarlak; public Font yazi, yaziKalin;
        public Camera kamera;
        static readonly Color Komur = Hex("#2E3140"), Gri = Hex("#5E6272"), Terra = Hex("#C1634A"), Panel = new Color(0.97f, 0.96f, 0.94f, 0.92f),
            KartRenk = new Color(0.98f, 0.97f, 0.95f, 1f), Pasif = Hex("#B9B3AB"), Yesil = Hex("#5E8A72"), Altin = Hex("#C4913E"), Buz = Hex("#5B8FAE");
        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        Text para, gelir, saat, kasaYazi; Button kasaBtn; RectTransform kasaRT;
        class Kart { public Birim b; public Image arka, cerceve; public Text ad, sv, etki, maliyet; public Button btn; public Image btnArka; public GameObject rozet; }
        readonly List<Kart> kartlar = new();
        RectTransform kok, toastArka; Text toast; float toastT; GameObject cevrimdisi;
        RectTransform olayKart; Text olayBaslik, olayMetin, olayEvet, olayHayir, olayEk; GameObject olayEkKutu; Image olaySure; OlayYoneticisi.Tur gosterilenOlay;
        RectTransform kaldir, kaldirIsaret; float kaldirT;
        RectTransform rehber; Text rehberYazi; int rehberAdim = -1; float rehberBitis; Text gemiEtiket;
        RectTransform iskeleBtn; Text iskeleYazi; RectTransform durumKutu; Text durumYazi;
        PortlightOyun Oyun => PortlightOyun.Ornek;

        void Awake() => Kur();
        void Start() { if (Oyun?.Etkinlik != null) Oyun.Etkinlik.Bildirim += Bildirim; if (Oyun?.Ofis != null) Oyun.Ofis.Bildirim += Bildirim; if (Oyun?.Olay != null) Oyun.Olay.Bildirim += Bildirim; if (Oyun?.Meta != null) Oyun.Meta.Bildirim += Bildirim; if (Oyun?.Mon != null) Oyun.Mon.Bildirim += Bildirim; }

        void Kur()
        {
            kok = (RectTransform)transform;
            var ust = Kutu(kok, "Ust", new Vector2(0, 1), new Vector2(1, 1), new Vector2(36, -250), new Vector2(-36, -60), Panel);
            para = Metin(ust, "Para", "$0", 88, Komur, TextAnchor.UpperLeft, new Vector2(40, -22), new Vector2(700, 100), true);
            gelir = Metin(ust, "Gelir", "", 38, Gri, TextAnchor.UpperLeft, new Vector2(44, -122), new Vector2(700, 50));
            saat = Metin(ust, "Saat", "", 36, Gri, TextAnchor.UpperRight, new Vector2(-40, -26), new Vector2(300, 50), false, true);
            kasaRT = Kutu(ust, "Kasa", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-470, 22), new Vector2(-30, 112), Terra);
            kasaBtn = kasaRT.gameObject.AddComponent<Button>(); kasaBtn.targetGraphic = kasaRT.GetComponent<Image>(); kasaBtn.onClick.AddListener(() => Oyun.KasaTopla());
            kasaYazi = Metin(kasaRT, "KasaYazi", "", 36, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true);
            float gen = (1170 - 72 - 3 * 18) / 4f;
            for (int i = 0; i < 4; i++)
            {
                var kr = new Kart { b = (Birim)i }; var x0 = 36 + i * (gen + 18);
                var cer = Kutu(kok, "Cerceve" + i, Vector2.zero, Vector2.zero, new Vector2(x0 - 6, 64), new Vector2(x0 + gen + 6, 426), Terra); kr.cerceve = cer.GetComponent<Image>();
                var c = Kutu(kok, "Kart" + i, Vector2.zero, Vector2.zero, new Vector2(x0, 70), new Vector2(x0 + gen, 420), KartRenk); kr.arka = c.GetComponent<Image>();
                kr.ad = Metin(c, "Ad", Dil.T("birim." + i), 40, Komur, TextAnchor.UpperCenter, new Vector2(0, -22), new Vector2(gen, 50), true, false, false, true);
                kr.sv = Metin(c, "Sv", "", 32, Terra, TextAnchor.UpperCenter, new Vector2(0, -78), new Vector2(gen, 44), false, false, false, true);
                kr.etki = Metin(c, "Etki", "", 28, Komur, TextAnchor.UpperCenter, new Vector2(0, -126), new Vector2(gen - 16, 80), false, false, false, true);
                var b = Kutu(c, "Btn", Vector2.zero, new Vector2(1, 0), new Vector2(16, 16), new Vector2(-16, 112), Terra); kr.btnArka = b.GetComponent<Image>();
                kr.btn = b.gameObject.AddComponent<Button>(); kr.btn.targetGraphic = kr.btnArka; var bb = kr.b; kr.btn.onClick.AddListener(() => { if (Oyun.Yukselt(bb)) Vurgula(kr); });
                kr.maliyet = Metin(b, "Maliyet", "", 38, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true);
                var rz = Kutu(c, "Darbogaz", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-gen / 2 + 8, 4), new Vector2(gen / 2 - 8, 52), Terra);
                Metin(rz, "Yazi", Dil.T("darbogaz"), 26, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true); kr.rozet = rz.gameObject;
                kartlar.Add(kr);
            }
            // olay kartı (üst şeridin altında)
            olayKart = Kutu(kok, "Olay", new Vector2(0, 1), new Vector2(1, 1), new Vector2(36, -650), new Vector2(-36, -370), KartRenk);
            olayBaslik = Metin(olayKart, "Baslik", "", 44, Komur, TextAnchor.UpperLeft, new Vector2(40, -26), new Vector2(1000, 56), true);
            olayMetin = Metin(olayKart, "Metin", "", 32, Gri, TextAnchor.UpperLeft, new Vector2(40, -88), new Vector2(1000, 46));
            var e = Kutu(olayKart, "Evet", Vector2.zero, new Vector2(0.5f, 0), new Vector2(32, 28), new Vector2(-12, 120), Terra); e.gameObject.AddComponent<Button>().onClick.AddListener(() => Oyun.OlaySec(true));
            olayEvet = Metin(e, "Y", "", 38, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true);
            var h = Kutu(olayKart, "Hayir", new Vector2(0.5f, 0), new Vector2(1, 0), new Vector2(12, 28), new Vector2(-32, 120), Pasif); h.gameObject.AddComponent<Button>().onClick.AddListener(() => Oyun.OlaySec(false));
            olayHayir = Metin(h, "Y", "", 38, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true);
            var sureArka = Kutu(olayKart, "SureArka", new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -152), new Vector2(-40, -140), new Color(0, 0, 0, 0.08f));
            olaySure = Kutu(sureArka, "Sure", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Terra).GetComponent<Image>();
            olaySure.sprite = null; olaySure.type = Image.Type.Filled; olaySure.fillMethod = Image.FillMethod.Horizontal;
            var ek = Kutu(olayKart, "Ek", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-300, -84), new Vector2(300, -12), Altin);
            ek.gameObject.AddComponent<Button>().onClick.AddListener(() => Oyun.ReklamIzle(gosterilenOlay == OlayYoneticisi.Tur.Vip ? Reklam.VipAninda : Reklam.HavaRaporu));
            olayEk = Metin(ek, "Y", "", 32, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true); olayEkKutu = ek.gameObject;
            olayKart.gameObject.SetActive(false);
            // mükemmel kaldırma göstergesi (kartların üstünde)
            kaldir = Kutu(kok, "Kaldirma", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-420, 480), new Vector2(420, 620), Panel);
            var bar = Kutu(kaldir, "Bar", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(30, -18), new Vector2(560, 18), new Color(0.18f, 0.19f, 0.25f, 0.22f));
            Kutu(bar, "Yesil", new Vector2(0.62f, 0), new Vector2(0.8f, 1), new Vector2(0, -6), new Vector2(0, 6), new Color(Yesil.r, Yesil.g, Yesil.b, 0.85f)).GetComponent<Image>().pixelsPerUnitMultiplier = 1f;
            kaldirIsaret = Kutu(bar, "Isaret", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(-7, -34), new Vector2(7, 34), Komur); kaldirIsaret.GetComponent<Image>().pixelsPerUnitMultiplier = 1f;
            var kb = Kutu(kaldir, "Btn", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-240, -48), new Vector2(-24, 48), Terra);
            kb.gameObject.AddComponent<Button>().onClick.AddListener(KaldirBas);
            Metin(kb, "Y", Dil.T("kaldir"), 40, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true);
            kaldir.gameObject.SetActive(false);
            RehberKur();
            // gemi etiketi (VIP / soğutmalı)
            gemiEtiket = Metin(kok, "GemiEtiket", "", 40, Altin, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(400, 60), true);
            gemiEtiket.rectTransform.anchorMin = gemiEtiket.rectTransform.anchorMax = Vector2.zero; gemiEtiket.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            gemiEtiket.gameObject.AddComponent<Outline>().effectColor = new Color(1, 1, 1, 0.85f);
            // bildirim: sahnenin üstünde kaybolmasın diye yumuşak açık zemin üstünde
            toastArka = Kutu(kok, "ToastArka", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-300, -460), new Vector2(300, -380), Panel);
            toastArka.pivot = new Vector2(0.5f, 1); toastArka.GetComponent<Image>().raycastTarget = false; toastArka.gameObject.SetActive(false);
            toast = Metin(kok, "Toast", "", 46, Komur, TextAnchor.MiddleCenter, new Vector2(0, -420), new Vector2(1000, 80), true, false, false, true);
            // yeni iskele düğmesi (yatırımcı şeridinin karşısında, sağda)
            iskeleBtn = Kutu(kok, "Iskele", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-520, -444), new Vector2(-36, -370), Komur);
            iskeleBtn.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (Oyun.Veri.insaatYer >= 0) IskeleKartAc(Oyun.Veri.insaatYer); else Oyun.IskeleKur(); });
            iskeleYazi = Metin(iskeleBtn, "Y", "", 30, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true);
            // aktif olay durumu (süreli etkiler)
            durumKutu = Kutu(kok, "Durum", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-300, -530), new Vector2(300, -462), Komur);
            durumYazi = Metin(durumKutu, "Y", "", 30, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true);
            MetaKur();
            rehber.SetAsLastSibling(); toastArka.SetAsLastSibling(); toast.transform.SetAsLastSibling();
        }

        void Update()
        {
            if (Oyun == null) return;
            var v = Oyun.Veri; var s = Oyun.Sim;
            para.text = "$" + Ekonomi.Sayi(v.para);
            gelir.text = $"{Ekonomi.Sayi(Ekonomi.GelirSn(v))}{Dil.T("sn")}  ·  {(Oyun.AltinSaat ? Dil.T("altin.etiket") : Dil.T("sinif." + Ekonomi.GemiSinifi(v.rihtim)))}";
            if (Oyun.gun) { var hh = Oyun.gun.Saat; saat.text = $"{(int)hh:00}:{(int)((hh % 1) * 60):00}"; }
            kasaYazi.text = v.kasa >= 1 ? Dil.T("kasa.dolu", Ekonomi.Sayi(v.kasa)) : Dil.T("kasa.bos");
            kasaBtn.interactable = v.kasa >= 1;
            var dar = Oyun.Darbogaz;
            // darboğaz değişti: yeni kart nabız atar (1 → 1,05 → 1, 400 ms)
            if (oncekiDar.HasValue && oncekiDar.Value != dar && v.ftue >= 5) { var kr = kartlar[(int)dar]; Vurus(kr.arka.transform, 1.08f, 0.2f, 0.2f); Haptik.Oynat(Haptik.Tur.Hafif); }
            oncekiDar = dar;
            // kasa dolmaya yakın: hafif nabız
            if (v.ftue > 5 && v.kasa >= Ekonomi.KasaTavan(v) * 0.6) kasaRT.localScale = Vector3.one * (1 + Mathf.Sin(Time.time * 5) * 0.025f);
            foreach (var k in kartlar)
            {
                int sv = v.Seviye(k.b); double c = Ekonomi.Maliyet(v, k.b); bool yeter = v.para >= c;
                k.sv.text = Dil.T("sv", sv);
                k.etki.text = k.b switch
                {
                    Birim.Rihtim => Dil.T("etki.rihtim", Ekonomi.GemiAralikV(v).ToString("0.#"), Ekonomi.GemiKapasite(sv)),
                    Birim.Vinc => Dil.T("etki.vinc", Ekonomi.VincHizV(v).ToString("0.00"), Ekonomi.VincSayisi(sv)),
                    Birim.Saha => Dil.T("etki.saha", s.saha.ToString("0"), s.SahaKap.ToString("0"), ((Ekonomi.SahaBonus(sv) - 1) * 100).ToString("0")),
                    _ => Dil.T("etki.tasima", Ekonomi.TasimaHizV(v).ToString("0.00")),
                };
                k.maliyet.text = "$" + Ekonomi.Sayi(c); k.btnArka.color = yeter ? Terra : Pasif; k.btn.interactable = yeter;
                bool d = k.b == dar; k.rozet.SetActive(d); k.cerceve.enabled = d;
                k.arka.transform.localScale = Vector3.Lerp(k.arka.transform.localScale, Vector3.one * (d ? 1.04f : 1f), Time.deltaTime * 10);
                k.cerceve.transform.localScale = k.arka.transform.localScale;
            }
            bool isk = v.ftue >= 5 && (Ekonomi.IskeleVar(v) || v.insaatYer >= 0) && Oyun.Olay.Teklif == OlayYoneticisi.Tur.Yok;
            if (iskeleBtn.gameObject.activeSelf != isk) iskeleBtn.gameObject.SetActive(isk);
            if (isk)
            {
                int n = Ekonomi.Iskele(v) + 1; bool acik = Ekonomi.IskeleAcik(v); double ic = Ekonomi.IskeleMaliyet(v); bool yeter = acik && v.para >= ic || v.insaatYer >= 0;
                iskeleYazi.text = v.insaatYer >= 0 ? Dil.T("isk.pill", v.insaatYer + 1, Sure(v.insaatKalan)) : acik ? Dil.T("iskele.kur", n, Ekonomi.MaxIskele(v), Ekonomi.Sayi(ic)) : Dil.T("iskele.kilit", n, Ekonomi.IskeleGerekenSv(v));
                iskeleBtn.GetComponent<Image>().color = yeter ? Komur : Pasif;
                iskeleBtn.localScale = yeter ? Vector3.one * (1 + Mathf.Sin(Time.time * 4) * 0.02f) : Vector3.one;
            }
            IskeleGuncelle(); OfisRozetGuncelle(); PazarlikNefes(); OlayGuncelle(); KaldirGuncelle(); RehberGuncelle(); EtiketGuncelle(); MetaGuncelle();
            if (toastT > 0)
            {
                toastT -= Time.deltaTime; float a = Mathf.Clamp01(toastT); var c2 = toast.color; c2.a = a; toast.color = c2;
                float y = -680 + (1.6f - toastT) * 20; toast.rectTransform.anchoredPosition = new Vector2(0, y);
                var ai = toastArka.GetComponent<Image>(); var pc = Panel; pc.a *= a; ai.color = pc;
                toastArka.sizeDelta = new Vector2(Mathf.Min(1060, toast.preferredWidth + 90), 84); toastArka.anchoredPosition = new Vector2(0, y + 2);
                if (toastT <= 0) toastArka.gameObject.SetActive(false);
            }
        }

        // ------------------------------------------------------------ olay kartı
        void OlayGuncelle()
        {
            var o = Oyun.Olay; if (o == null) return; var t = o.Teklif;
            if (t != gosterilenOlay)
            {
                gosterilenOlay = t; olayKart.gameObject.SetActive(t != OlayYoneticisi.Tur.Yok);
                if (t != OlayYoneticisi.Tur.Yok)
                {
                    string on = t switch
                    {
                        OlayYoneticisi.Tur.Vip => "vip", OlayYoneticisi.Tur.Sogutmali => "sog", OlayYoneticisi.Tur.Sis => "sis", OlayYoneticisi.Tur.Gecikme => "gec",
                        OlayYoneticisi.Tur.Gumruk => "gum", OlayYoneticisi.Tur.Acele => "acele", OlayYoneticisi.Tur.Buz => "buz", OlayYoneticisi.Tur.Tehlikeli => "teh", _ => "fir"
                    };
                    olayBaslik.text = Dil.T(on + ".baslik");
                    olayMetin.text = t switch
                    {
                        OlayYoneticisi.Tur.Sis => Dil.T("sis.metin", Ekonomi.Sayi(o.FenerMaliyet)),
                        OlayYoneticisi.Tur.Gecikme or OlayYoneticisi.Tur.Gumruk or OlayYoneticisi.Tur.Buz or OlayYoneticisi.Tur.Tehlikeli => Dil.T(on + ".metin", Ekonomi.Sayi(o.CozumMaliyet(t))),
                        OlayYoneticisi.Tur.Acele => Dil.T("acele.metin", o.AceleOnizleme.ToString("0")),
                        _ => Dil.T(on + ".metin", o.SogutmaliLimit)
                    };
                    olayEvet.text = Dil.T(on + ".evet"); olayHayir.text = Dil.T(on + ".hayir");
                    olayBaslik.color = t is OlayYoneticisi.Tur.Vip or OlayYoneticisi.Tur.Acele ? Altin : t is OlayYoneticisi.Tur.Sogutmali or OlayYoneticisi.Tur.Buz ? Buz : Komur; olayKart.localScale = Vector3.one * 0.9f;
                }
            }
            if (t != OlayYoneticisi.Tur.Yok)
            {
                var yer = t == OlayYoneticisi.Tur.Vip ? Reklam.VipAninda : Reklam.HavaRaporu;
                bool ekGoster = t is OlayYoneticisi.Tur.Vip or OlayYoneticisi.Tur.Firtina or OlayYoneticisi.Tur.Sis or OlayYoneticisi.Tur.Gecikme or OlayYoneticisi.Tur.Buz && Oyun.Mon.Uygun(yer) && Oyun.Veri.ftue >= 5;
                if (olayEkKutu.activeSelf != ekGoster) olayEkKutu.SetActive(ekGoster);
                if (ekGoster) olayEk.text = Dil.T(yer == Reklam.VipAninda ? "rek.vip" : "rek.hava.teklif") + (Oyun.Mon.ReklamsizAl ? "" : "  ▶");
            }
            // süreli etkiler: en acil olanı göster
            string dur = o.AceleKalan > 0 ? Dil.T("dur.acele", o.AceleSayac.ToString("0"), o.AceleHedef.ToString("0"), o.AceleKalan.ToString("0"))
                : o.FirtinaKalan > 0 ? Dil.T("dur.fir", o.FirtinaKalan.ToString("0")) : o.BuzKalan > 0 ? Dil.T("dur.buz", o.BuzKalan.ToString("0"))
                : o.GecikmeKalan > 0 ? Dil.T("dur.gec", o.GecikmeKalan.ToString("0")) : o.SisKalan > 0 ? Dil.T("dur.sis", o.SisKalan.ToString("0"))
                : o.GumrukKalan > 0 ? Dil.T("dur.gum", o.GumrukKalan.ToString("0")) : o.TehlikeliKalan > 0 ? Dil.T("dur.teh", o.TehlikeliKalan.ToString("0")) : null;
            bool durGoster = dur != null && t == OlayYoneticisi.Tur.Yok;
            if (durumKutu.gameObject.activeSelf != durGoster) durumKutu.gameObject.SetActive(durGoster);
            if (durGoster) { durumYazi.text = dur; durumKutu.GetComponent<Image>().color = o.AceleKalan > 0 ? Altin : o.BuzKalan > 0 ? Buz : Komur; }
            if (t != OlayYoneticisi.Tur.Yok) { olaySure.fillAmount = (float)(o.TeklifKalan / 30.0); olayKart.localScale = Vector3.Lerp(olayKart.localScale, Vector3.one, Time.deltaTime * 10); }
        }
        void Bildirim(string m)
        {
            var p = m.Split('|'); var metin = p[0] == "etk.yeni" ? Dil.T("etk.yeni", Dil.T("etk.ad." + p[1])) : p.Length > 1 ? Dil.T(p[0], p[1]) : Dil.T(p[0]);
            if (p[0] is "sv.odul" or "fr.acik" or "soz.tamam" or "ihale.tamam") SesServisi.Cal("kilometre", 0.7f);
            Yazi(metin, p[0].StartsWith("vip") || p[0].StartsWith("fr.") ? Altin : p[0] == "sog.basari" ? Buz : p[0].StartsWith("kap.") || p[0].StartsWith("sv.") ? Terra : Komur);
        }

        // ------------------------------------------------------------ mükemmel kaldırma: işaret yeşil alandayken dokun
        void KaldirGuncelle()
        {
            bool goster = Oyun.Sim.asama == LimanSim.GemiAsama.Yanasik && !Oyun.kaldirmaDenendi && Oyun.Sim.gemiKalan > 0;
            if (kaldir.gameObject.activeSelf != goster) { kaldir.gameObject.SetActive(goster); kaldirT = 0; }
            if (!goster) return;
            kaldirT += Time.deltaTime; float x = Mathf.PingPong(kaldirT * 0.9f, 1f);
            kaldirIsaret.anchorMin = kaldirIsaret.anchorMax = new Vector2(x, 0.5f); kaldirIsaret.anchoredPosition = Vector2.zero;
        }
        void KaldirBas() { float x = kaldirIsaret.anchorMin.x; Oyun.KaldirmaSonuc(x >= 0.62f && x <= 0.8f); }

        // ------------------------------------------------------------ ilk 10 dakika rehberi (hedefi nabızla gösterir)
        void RehberGuncelle()
        {
            int a = Oyun.Veri.ftue;
            if (a > 5) { kasaRT.localScale = Vector3.one; KonusmaGuncelle(); return; }
            if (a == 5) { if (rehberAdim != 5) rehberBitis = Time.time + 5; if (Time.time > rehberBitis) { Oyun.FtueIlerle(5); return; } }
            if (a != rehberAdim) { rehberAdim = a; FtueGoster(Dil.T("ftue." + a)); }
            float nabiz = 1 + Mathf.Sin(Time.time * 6) * 0.05f;
            kasaRT.localScale = a == 1 ? Vector3.one * nabiz : Vector3.one;
            if (a == 2) kartlar[(int)Oyun.Darbogaz].arka.transform.localScale = Vector3.one * nabiz;
            kaldir.localScale = a == 3 ? Vector3.one * nabiz : Vector3.one;
            rehber.gameObject.SetActive(!(a == 3 && !kaldir.gameObject.activeSelf) && !(a == 4 && !olayKart.gameObject.activeSelf));
        }

        // ------------------------------------------------------------ gemi etiketi (VIP / soğutmalı)
        void EtiketGuncelle()
        {
            var s = Oyun.Sim; bool vip = s.aktifVip, sog = s.aktifSogutmali;
            if ((!vip && !sog) || !kamera || s.asama == LimanSim.GemiAsama.Yok) { gemiEtiket.enabled = false; return; }
            var p = kamera.WorldToScreenPoint(Oyun.GemiDunyaKonum); if (p.z < 0) { gemiEtiket.enabled = false; return; }
            var cv = GetComponentInParent<Canvas>(); var olcek = cv ? cv.scaleFactor : 1;
            gemiEtiket.enabled = true; gemiEtiket.text = vip ? "★ VIP" : $"❄ {Mathf.Max(0, (float)(LimanSim.SogutmaliLimit - s.yanasmaSure)):0}s";
            gemiEtiket.color = vip ? Altin : Buz; gemiEtiket.rectTransform.anchoredPosition = new Vector2(p.x, p.y) / olcek + Vector2.up * Mathf.Sin(Time.time * 3) * 6;
        }

        /// Yükseltme: düğme içe göçer (50 ms), seviye yazısı aşağıdan gelir (200 ms ease-out-back), kartın altından toz.
        void Vurgula(Kart k)
        {
            SesServisi.Cal("yukselt", 0.7f);
            k.arka.transform.localScale = Vector3.one * 1.04f; var b = k.btnArka.transform;
            Tw(0.05f, u => { if (b) b.localScale = Vector3.one * Mathf.Lerp(1, 0.94f, u); }, x => x);
            Tw(0.25f, u => { if (b && u > 0.2f) b.localScale = Vector3.one * Mathf.Lerp(0.94f, 1, (u - 0.2f) / 0.8f); }, x => x);
            var sv = k.sv.rectTransform; var c = k.sv.color;
            Tw(0.2f, u => { if (!sv) return; sv.anchoredPosition = new Vector2(0, -78 - 22 * (1 - u)); var cc = c; cc.a = Mathf.Clamp01(u * 1.5f); k.sv.color = cc; }, EaseOutBack);
            var kart = (RectTransform)k.arka.transform; for (int i = 0; i < 3; i++) Toz(kart, new Vector2(-60 + i * 60, -150));
            Haptik.Oynat(Haptik.Tur.Hafif);
        }
        /// Kasa toplandı: düğme vuruşu (80 ms 1,15) + para göstergesine uçan altın.
        public void KasaToplandi() { Vurus(kasaRT, 1.15f, 0.08f, 0.1f); AltinUcur(kasaRT, para.rectTransform, 4, 0.45f); }
        /// Mükemmel kaldırma: %8 terrakota flaş + düğmede ışık halkası.
        public void KaldirmaParla() { var c = Terra; c.a = 0.08f; Flas(c); Halka(kaldir, new Vector2(0, 0), 300, new Color(Terra.r, Terra.g, Terra.b, 0.5f), 0.25f); }
        void Toz(RectTransform ebeveyn, Vector2 konum)
        {
            var p = Kutu(ebeveyn, "Toz", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.75f, 0.7f, 0.64f, 0.5f));
            p.sizeDelta = new Vector2(40, 40); p.anchoredPosition = konum; p.GetComponent<Image>().pixelsPerUnitMultiplier = 0.1f; p.GetComponent<Image>().raycastTarget = false;
            var hedef = konum + new Vector2(UnityEngine.Random.Range(-30f, 30f), UnityEngine.Random.Range(20f, 50f));
            Tw(0.3f, u => { if (!p) return; p.anchoredPosition = Vector2.Lerp(konum, hedef, u); p.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.6f, u); p.GetComponent<Image>().color = new Color(0.75f, 0.7f, 0.64f, 0.5f * (1 - u)); if (u >= 1) Destroy(p.gameObject); });
        }
        Birim? oncekiDar;
        public void Yazi(string s, Color c) { toast.text = s; c.a = 1; toast.color = c; toastT = 1.6f; toastArka.gameObject.SetActive(true); }

        /// Dünyadaki bir noktadan yükselen küçük "+$" yazısı.
        public void UcanPara(Vector3 dunya)
        {
            if (!kamera) return; var p = kamera.WorldToScreenPoint(dunya); if (p.z < 0) return;
            var t = Metin(kok, "Ucan", "+$" + Ekonomi.Sayi(Ekonomi.KonteynerDeger(Oyun.Veri)), 34, Yesil, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(240, 50), true);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = Vector2.zero; t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            var cv = GetComponentInParent<Canvas>(); var olcek = cv ? cv.scaleFactor : 1;
            t.rectTransform.anchoredPosition = new Vector2(p.x, p.y) / olcek; StartCoroutine(Yuksel(t));
        }
        System.Collections.IEnumerator Yuksel(Text t) { float s = 0; var p0 = t.rectTransform.anchoredPosition; while (s < 1) { s += Time.deltaTime / 1.2f; t.rectTransform.anchoredPosition = p0 + Vector2.up * s * 80; var c = t.color; c.a = 1 - s * s; t.color = c; yield return null; } Destroy(t.gameObject); }

        public void CevrimdisiGoster(double k, long sn)
        {
            if (cevrimdisi) Destroy(cevrimdisi);
            var perde = Kutu(kok, "Cevrimdisi", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.1f, 0.11f, 0.15f, 0.55f)); cevrimdisi = perde.gameObject;
            var p = Kutu(perde, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-460, -300), new Vector2(460, 300), KartRenk);
            Metin(p, "Baslik", Dil.T("hosgeldin"), 56, Komur, TextAnchor.UpperCenter, new Vector2(0, -50), new Vector2(900, 70), true, false, false, true);
            Metin(p, "Alt", Dil.T("yokken", sn >= 3600 ? Dil.T("sure.sa", sn / 3600, (sn % 3600) / 60) : Dil.T("sure.dk", Math.Max(1, sn / 60))), 34, Gri, TextAnchor.UpperCenter, new Vector2(0, -130), new Vector2(880, 50), false, false, false, true);
            Metin(p, "Tutar", "+$" + Ekonomi.Sayi(k), 96, Yesil, TextAnchor.MiddleCenter, new Vector2(0, -210), new Vector2(880, 120), true, false, false, true);
            Metin(p, "Not", Dil.T("kasaya.eklendi"), 32, Gri, TextAnchor.MiddleCenter, new Vector2(0, -330), new Vector2(880, 50), false, false, false, true);
            bool ikiKat = Oyun.Mon.Uygun(Reklam.Cevrimdisi);
            var b = Kutu(p, "Tamam", new Vector2(0.5f, 0), new Vector2(0.5f, 0), ikiKat ? new Vector2(20, 40) : new Vector2(-220, 40), ikiKat ? new Vector2(420, 150) : new Vector2(220, 150), ikiKat ? Pasif : Terra);
            b.gameObject.AddComponent<Button>().onClick.AddListener(() => Destroy(cevrimdisi));
            Metin(b, "Yazi", Dil.T("harika"), 44, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true);
            if (ikiKat)
            {
                // çevrimdışı ×2 (ödüllü reklam): ek kazanç = aynı tutar
                var x2 = Kutu(p, "IkiKat", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-420, 40), new Vector2(-20, 150), Altin);
                x2.gameObject.AddComponent<Button>().onClick.AddListener(() => Oyun.ReklamIzle(Reklam.Cevrimdisi, k, () => Destroy(cevrimdisi)));
                Metin(x2, "Yazi", Dil.T("rek.cevrimdisi") + (Oyun.Mon.ReklamsizAl ? "" : "  ▶"), 44, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true);
            }
        }

        // ------------------------------------------------------------ küçük UI yardımcıları
        RectTransform Kutu(Transform ebeveyn, string ad, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color renk)
        {
            var go = new GameObject(ad, typeof(RectTransform), typeof(Image)); var rt = (RectTransform)go.transform; rt.SetParent(ebeveyn, false);
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = oMin; rt.offsetMax = oMax;
            var im = go.GetComponent<Image>(); im.sprite = yuvarlak; im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 0.35f; im.color = renk; return rt;
        }
        Text Metin(Transform ebeveyn, string ad, string s, int boyut, Color renk, TextAnchor hiza, Vector2 konum, Vector2 boy, bool kalin = false, bool sagUst = false, bool doldur = false, bool ortaUst = false)
        {
            var go = new GameObject(ad, typeof(RectTransform), typeof(Text)); var rt = (RectTransform)go.transform; rt.SetParent(ebeveyn, false);
            if (doldur) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(16, 0); rt.offsetMax = new Vector2(-16, 0); }
            else
            {
                var a = sagUst ? new Vector2(1, 1) : ortaUst ? new Vector2(0.5f, 1) : new Vector2(0, 1); rt.anchorMin = rt.anchorMax = a; rt.pivot = a; rt.sizeDelta = boy; rt.anchoredPosition = konum;
            }
            var t = go.GetComponent<Text>(); t.font = kalin && yaziKalin ? yaziKalin : yazi; t.fontSize = boyut; t.color = renk; t.alignment = hiza; t.text = s; t.fontStyle = kalin && !yaziKalin ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false; return t;
        }
    }
}
