using UnityEngine;
using UnityEngine.UI;

namespace Portlight
{
    /// Ofis sekmesi (Liman paneli): ofisi kur/geliştir, kapıdaki müşterilerle pazarlık, sözleşmeler, ihale masası.
    /// Ayrıca ofis binasının üstünde dünyaya bağlı rozet (bekleyen müşteri sayısı); dokununca sekme açılır.
    public partial class ArayuzUI
    {
        RectTransform ofisRozet; Text ofisRozetYazi;

        public void OfisAc() { sekme = 6; PanelAc(); }

        void OfisSekme()
        {
            var of = Oyun.Ofis; var o = Oyun.Veri.ofis; float y = 0;
            var s = Satir(ref y, o.sv > 0 ? 190 : 230);
            if (o.sv < 1)
            {
                Metin(s, "Ad", Dil.T("sekme.6"), 38, Komur, TextAnchor.UpperLeft, new Vector2(32, -24), new Vector2(800, 56), true);
                var not = Metin(s, "Not", Dil.T("ofis.kapali", OfisServisi.OfisSv), 28, Gri, TextAnchor.UpperLeft, new Vector2(32, -88), new Vector2(1000, 80)); not.horizontalOverflow = HorizontalWrapMode.Wrap; not.rectTransform.sizeDelta = new Vector2(1000, 80);
                Dugme(s, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-420, 20), new Vector2(-24, 100), Dil.T("ofis.kur", Ekonomi.Sayi(of.KurMaliyet)), of.Acilabilir && Oyun.Veri.para >= of.KurMaliyet, () => { if (of.Kur()) { Oyun.Kaydet(); Oyun.Rehber("ofis.kuruldu"); PanelYenile(); } });
                return;
            }
            Metin(s, "Ad", Dil.T("ofis.ad", o.sv), 38, Komur, TextAnchor.UpperLeft, new Vector2(32, -24), new Vector2(700, 56), true);
            Metin(s, "Etki", Dil.T("ofis.etki", of.Yer, o.sv, (of.Aralik / 60).ToString("0.#")), 26, Gri, TextAnchor.UpperLeft, new Vector2(32, -88), new Vector2(1000, 40));
            if (o.sv < OfisServisi.MaxSv) Dugme(s, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-330, -80), new Vector2(-24, -16), Dil.T("ofis.yukselt", o.sv + 1, Ekonomi.Sayi(of.YukseltMaliyet)), Oyun.Veri.para >= of.YukseltMaliyet, () => { if (of.Yukselt()) { Haptik.Oynat(Haptik.Tur.Orta); Oyun.Kaydet(); PanelYenile(); } });

            // kapıdaki müşteriler
            Baslik(ref y, Dil.T("ofis.bekleyen"));
            if (o.bekleyen.Count == 0) { var b = Satir(ref y, 80); Metin(b, "Y", Dil.T("ofis.bos", Sure(o.musteriSayac)), 28, Gri, TextAnchor.MiddleLeft, new Vector2(32, -14), new Vector2(1000, 50)); }
            for (int i = 0; i < o.bekleyen.Count; i++)
            {
                var m = o.bekleyen[i]; int idx = i; var r = Satir(ref y, m.karsi >= 0 ? 290 : 230);
                Metin(r, "Ad", Dil.T("mus." + m.tip), 32, Komur, TextAnchor.UpperLeft, new Vector2(32, -16), new Vector2(700, 46), true);
                Metin(r, "Istek", Dil.T("mus.istek", m.hacim.ToString("0"), Sure(m.sure), Ekonomi.Sayi(m.taban)), 27, Komur, TextAnchor.UpperLeft, new Vector2(32, -64), new Vector2(1000, 40));
                Metin(r, "Sabir", Dil.T("mus.sabir", new string('●', m.sabir), o.iliski[m.tip], Sure(m.bekleme)), 24, Gri, TextAnchor.UpperLeft, new Vector2(32, -104), new Vector2(1000, 36));
                float bx = 32; bool yer = of.SozlesmeYeri;
                foreach (var z in OfisServisi.Zamlar)
                {
                    double zam = z; Dugme(r, new Vector2(0, 0), new Vector2(0, 0), new Vector2(bx, 20), new Vector2(bx + 170, 92), Dil.T("mus.zam", (z * 100).ToString("0")), yer, () => Pazarlik(of.Teklif(idx, zam)), z == 0 ? Yesil : Terra);
                    bx += 182;
                }
                Dugme(r, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-230, 20), new Vector2(-24, 92), Dil.T("mus.reddet"), true, () => { of.Reddet(idx); Oyun.Kaydet(); PanelYenile(); }, Pasif);
                if (m.karsi >= 0)
                {
                    Metin(r, "Karsi", Dil.T("mus.karsi", Ekonomi.Sayi(m.karsi), ((m.karsi / m.taban - 1) * 100).ToString("0")), 28, Altin, TextAnchor.UpperLeft, new Vector2(32, -146), new Vector2(700, 44), true);
                    Dugme(r, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-230, -196), new Vector2(-24, -136), Dil.T("mus.karsikabul"), yer, () => Pazarlik(of.KarsiKabul(idx)), Altin);
                }
                if (!yer) Metin(r, "Yer", Dil.T("mus.yer"), 22, Terra, TextAnchor.UpperRight, new Vector2(-24, -16), new Vector2(560, 36), false, true);
            }
            // sözleşmeler
            if (o.sozlesmeler.Count > 0)
            {
                Baslik(ref y, Dil.T("ofis.sozlesmeler"));
                foreach (var z in o.sozlesmeler)
                {
                    var r = Satir(ref y, 120);
                    Metin(r, "Ad", z.ihale ? Dil.T("soz.ihale") : Dil.T("mus." + z.tip), 30, z.ihale ? Altin : Komur, TextAnchor.UpperLeft, new Vector2(32, -14), new Vector2(600, 44), true);
                    Metin(r, "D", Dil.T("soz.durum", z.tasinan.ToString("0"), z.hacim.ToString("0"), Sure(z.kalan), Ekonomi.Sayi(z.odeme + z.teminat)), 25, Gri, TextAnchor.UpperLeft, new Vector2(32, -58), new Vector2(1000, 38));
                    Cubuk(r, 32, 1000, -102, (float)(z.tasinan / z.hacim), z.ihale ? Altin : Yesil);
                }
            }
            // ihale masası
            Baslik(ref y, Dil.T("ihale.baslik"));
            if (!of.IhaleAcik)
            {
                var r = Satir(ref y, 130);
                if (!of.IhaleKosul) Metin(r, "K", Dil.T("ihale.kosul", OfisServisi.IhaleLimanSv, OfisServisi.IhaleOfisSv), 28, Gri, TextAnchor.MiddleLeft, new Vector2(32, -40), new Vector2(1000, 50));
                else Dugme(r, new Vector2(0, 0), new Vector2(1, 1), new Vector2(24, 20), new Vector2(-24, -20), Dil.T("ihale.ac", Ekonomi.Sayi(of.MasaMaliyet)), Oyun.Veri.para >= of.MasaMaliyet, () => { if (of.MasaAc()) { Haptik.Oynat(Haptik.Tur.Basari); Oyun.Kaydet(); Oyun.Rehber("ihale.acildi"); PanelYenile(); } }, Altin);
                return;
            }
            var it = Satir(ref y, 70); Metin(it, "I", Dil.T("ihale.itibar", o.itibar), 26, Gri, TextAnchor.MiddleLeft, new Vector2(32, -10), new Vector2(1000, 50));
            if (o.ilanlar.Count == 0) { var r = Satir(ref y, 80); Metin(r, "Y", Dil.T("ihale.yok", Sure(o.ihaleSayac)), 28, Gri, TextAnchor.MiddleLeft, new Vector2(32, -14), new Vector2(1000, 50)); }
            for (int i = 0; i < o.ilanlar.Count; i++)
            {
                var x = o.ilanlar[i]; int idx = i; var r = Satir(ref y, 200);
                Metin(r, "D", Dil.T("ihale.detay", Ekonomi.Sayi(x.hacim), Sure(x.sure), Ekonomi.Sayi(x.odul), Ekonomi.Sayi(x.teminat)), 26, Komur, TextAnchor.UpperLeft, new Vector2(32, -18), new Vector2(1000, 40), true);
                float bx = 32; bool olur = of.SozlesmeYeri && Oyun.Veri.para >= x.teminat;
                foreach (var ind in OfisServisi.Indirimler)
                {
                    double d = ind; Dugme(r, new Vector2(0, 0), new Vector2(0, 0), new Vector2(bx, 24), new Vector2(bx + 200, 104), $"{Dil.T("ihale.indirim", (d * 100).ToString("0"))}  ·  {of.Puan(d):0}", olur, () =>
                    {
                        var s2 = of.IhaleTeklif(idx, d, out int rakip); if (s2 == null) return;
                        Yazi(Dil.T(s2.Value ? "ihale.kazandin" : "ihale.kaybettin", of.Puan(d).ToString("0"), rakip), s2.Value ? Altin : Gri);
                        Haptik.Oynat(s2.Value ? Haptik.Tur.Basari : Haptik.Tur.Hafif); Oyun.Kaydet(); PanelYenile();
                    }, Altin);
                    bx += 214;
                }
            }
        }
        void Pazarlik(OfisServisi.Sonuc s)
        {
            if (s == OfisServisi.Sonuc.Gecersiz) return;
            if (s == OfisServisi.Sonuc.Kabul) { Haptik.Oynat(Haptik.Tur.Basari); Yazi(Dil.T("mus.kabul"), Yesil); Oyun.Rehber("ofis.ilkanlasma"); }
            else if (s == OfisServisi.Sonuc.KarsiTeklif) { Haptik.Oynat(Haptik.Tur.Hafif); Yazi(Dil.T("mus.karsiyok"), Altin); }
            Oyun.Kaydet(); PanelYenile();
        }

        /// Ofis binasının üstünde rozet: ofis kurulabilir / bekleyen müşteri sayısı. Dokununca Ofis sekmesi.
        void OfisRozetGuncelle()
        {
            var o = Oyun.Veri.ofis; var of = Oyun.Ofis; if (of == null || !kamera) return;
            if (!ofisRozet)
            {
                ofisRozet = Kutu(kok, "OfisRozet", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Komur); ofisRozet.sizeDelta = new Vector2(330, 64); ofisRozet.pivot = new Vector2(0.5f, 0.5f);
                ofisRozet.gameObject.AddComponent<Button>().onClick.AddListener(OfisAc); ofisRozet.SetSiblingIndex(1);
                ofisRozetYazi = Metin(ofisRozet, "Y", "", 28, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true);
            }
            bool goster = Oyun.Veri.ftue >= 5 && (o.sv > 0 || of.Acilabilir) && Oyun.OfisKonum.HasValue && !panel.gameObject.activeSelf;
            Vector3 p = default;
            if (goster) { p = kamera.WorldToScreenPoint(Oyun.OfisKonum.Value + Vector3.up * 3.2f); goster = p.z > 0; }
            if (ofisRozet.gameObject.activeSelf != goster) ofisRozet.gameObject.SetActive(goster);
            if (!goster) return;
            var cv = GetComponentInParent<Canvas>(); var olcek = cv ? cv.scaleFactor : 1;
            // bina ekran dışındaysa rozet kenarda durur ve yönü gösterir (dokununca yine ofis açılır)
            var alan = kok.rect.size; var hedef = new Vector2(p.x, p.y) / olcek;
            var sinir = new Vector2(Mathf.Clamp(hedef.x, 190, alan.x - 190), Mathf.Clamp(hedef.y, 520, alan.y - 560)); bool kenar = (sinir - hedef).sqrMagnitude > 4;
            ofisRozet.anchoredPosition = sinir + Vector2.up * (o.bekleyen.Count > 0 ? Mathf.Sin(Time.time * 4) * 6 : 0);
            string yon = !kenar ? "" : hedef.x > sinir.x ? "  ›" : hedef.x < sinir.x ? "‹  " : "";
            string metin = o.sv < 1 ? Dil.T("ofis.rozet.kur") : o.bekleyen.Count > 0 ? Dil.T("ofis.rozet.mus", o.bekleyen.Count) : Dil.T("ofis.rozet");
            ofisRozetYazi.text = yon.StartsWith("‹") ? yon + metin : metin + yon;
            ofisRozet.GetComponent<Image>().color = o.bekleyen.Count > 0 || o.sv < 1 ? Altin : Komur;
        }
    }
}
