using UnityEngine;
using UnityEngine.UI;

namespace Portlight
{
    /// Pazarlık sahnesi (DeepSeek spesifikasyonu): müşteri büstü (nefes alır, teklife göre ifadesi değişir), istek balonu,
    /// sabır, bütçe çubuğu üstünde kaydırıcı (yeşil güvenli bölge görünür, tavan yazılmaz), Reddet / Teklif et.
    /// Karşı teklif: büst öne eğilir; kabul: baş sallar, altın halka, "+$" süzülür.
    public partial class ArayuzUI
    {
        const float ZamMax = 0.6f;
        RectTransform pazarlik; Image pzBust; RectTransform pzBustRT; Text pzBalon, pzTeklif, pzKarsi; RectTransform pzSabir, pzKarsiBtn; Slider pzKaydirici;
        int pzIdx = -1, pzIfade = -1; bool pzKilit;

        void PazarlikAc(int idx)
        {
            var o = Oyun.Veri.ofis; if (idx < 0 || idx >= o.bekleyen.Count) return;
            PazarlikKapat(); pzIdx = idx; pzIfade = -1; pzKilit = false; var m = o.bekleyen[idx];
            pazarlik = Kutu(kok, "Pazarlik", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.1f, 0.11f, 0.15f, 0.55f)); pazarlik.SetAsLastSibling();
            var ic = Kutu(pazarlik, "Ic", new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(36, -660), new Vector2(-36, 640), KartRenk);   // içeriğe göre ortalanmış kart
            // müşteri büstü (nadirlik halkası yerine tipin rengi)
            var halka = Kutu(ic, "Halka", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-190, -440), new Vector2(190, -60), m.tip == 2 ? Buz : m.tip == 1 ? Komur : m.tip == 3 ? Yesil : Terra);
            halka.GetComponent<Image>().pixelsPerUnitMultiplier = 0.1f;
            var bo = new GameObject("Bust", typeof(RectTransform), typeof(Image)); pzBustRT = (RectTransform)bo.transform; pzBustRT.SetParent(halka, false);
            pzBustRT.anchorMin = Vector2.zero; pzBustRT.anchorMax = Vector2.one; pzBustRT.offsetMin = new Vector2(10, 10); pzBustRT.offsetMax = new Vector2(-10, -10);
            pzBust = bo.GetComponent<Image>(); pzBust.preserveAspect = true; pzBust.raycastTarget = false;
            Metin(ic, "Ad", Dil.T("mus." + m.tip), 40, Komur, TextAnchor.UpperCenter, new Vector2(0, -460), new Vector2(1000, 56), true, false, false, true);
            // istek balonu
            var balon = Kutu(ic, "Balon", new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -660), new Vector2(-40, -530), Panel);
            pzBalon = Metin(balon, "Y", "", 32, Komur, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, false, false, true); pzBalon.horizontalOverflow = HorizontalWrapMode.Wrap;
            pzBalon.text = Dil.T("pz.istek", m.hacim.ToString("0"), Sure(m.sure), Ekonomi.Sayi(m.taban));
            pzSabir = Kutu(ic, "Sabir", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-200, -712), new Vector2(200, -684), new Color(0, 0, 0, 0)); pzSabir.GetComponent<Image>().enabled = false;
            // bütçe çubuğu + kaydırıcı
            var cubuk = Kutu(ic, "Butce", new Vector2(0, 1), new Vector2(1, 1), new Vector2(70, -830), new Vector2(-70, -798), new Color(0.85f, 0.62f, 0.3f, 0.35f));
            float guvenli = (float)(OfisServisi.TolMin(m.tip) / ZamMax);
            Kutu(cubuk, "Guvenli", Vector2.zero, new Vector2(guvenli, 1), Vector2.zero, Vector2.zero, new Color(Yesil.r, Yesil.g, Yesil.b, 0.85f));
            Metin(ic, "Min", "$" + Ekonomi.Sayi(m.taban), 24, Gri, TextAnchor.UpperLeft, new Vector2(70, -842), new Vector2(300, 34));
            Metin(ic, "Bolge", Dil.T("pz.guvenli"), 24, Yesil, TextAnchor.UpperRight, new Vector2(-70, -842), new Vector2(500, 34), false, true);
            pzKaydirici = KaydiriciKur(ic, new Vector2(70, -836), new Vector2(-70, -792));
            pzKaydirici.onValueChanged.AddListener(_ => PazarlikGuncelle());
            pzTeklif = Metin(ic, "Teklif", "", 44, Komur, TextAnchor.UpperCenter, new Vector2(0, -890), new Vector2(1000, 60), true, false, false, true);
            pzKarsi = Metin(ic, "Karsi", "", 30, Altin, TextAnchor.UpperCenter, new Vector2(0, -960), new Vector2(1000, 46), true, false, false, true);
            // düğmeler
            Dugme(ic, Vector2.zero, Vector2.zero, new Vector2(40, 40), new Vector2(300, 150), Dil.T("mus.reddet"), true, () => { Oyun.Ofis.Reddet(pzIdx); Oyun.Kaydet(); PazarlikKapat(); PanelYenile(); }, Pasif);
            Dugme(ic, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-600, 40), new Vector2(-40, 150), Dil.T("pz.teklif"), true, PazarlikTeklif);
            pzKarsiBtn = Dugme(ic, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-260, 170), new Vector2(260, 260), "", true, PazarlikKarsiKabul, Altin);
            Dugme(ic, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-170, -100), new Vector2(-30, -30), Dil.T("kapat"), true, PazarlikKapat, Komur);
            pzKaydirici.value = (float)OfisServisi.TolMin(m.tip) * 0.5f;
            PazarlikGuncelle(); SabirCiz(m);
            pazarlik.localScale = Vector3.one * 0.96f; Tw(0.2f, u => { if (pazarlik) pazarlik.localScale = Vector3.one * Mathf.Lerp(0.96f, 1, u); });
        }
        /// Büstün nefes alması: halka 2 sn'lik döngüde ±%1,5.
        void PazarlikNefes() { if (pazarlik && pzBustRT && !pzKilit) pzBustRT.parent.localScale = Vector3.one * (1 + Mathf.Sin(Time.unscaledTime * Mathf.PI) * 0.015f); }
        void PazarlikKapat() { if (pazarlik) Destroy(pazarlik.gameObject); pazarlik = null; pzIdx = -1; }

        Slider KaydiriciKur(RectTransform ebeveyn, Vector2 oMin, Vector2 oMax)
        {
            var go = new GameObject("Kaydirici", typeof(RectTransform), typeof(Slider)); var rt = (RectTransform)go.transform; rt.SetParent(ebeveyn, false);
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1); rt.offsetMin = oMin; rt.offsetMax = oMax;
            var alan = new GameObject("Alan", typeof(RectTransform)); var art = (RectTransform)alan.transform; art.SetParent(rt, false); art.anchorMin = Vector2.zero; art.anchorMax = Vector2.one; art.offsetMin = new Vector2(30, 0); art.offsetMax = new Vector2(-30, 0);
            var tut = Kutu(art, "Tutamac", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(-34, -44), new Vector2(34, 44), Terra); tut.GetComponent<Image>().pixelsPerUnitMultiplier = 0.1f;
            var s = go.GetComponent<Slider>(); s.handleRect = tut; s.targetGraphic = tut.GetComponent<Image>(); s.minValue = 0; s.maxValue = ZamMax; s.direction = Slider.Direction.LeftToRight;
            return s;
        }

        void PazarlikGuncelle()
        {
            var o = Oyun.Veri.ofis; if (pzIdx < 0 || pzIdx >= o.bekleyen.Count || !pazarlik) return; var m = o.bekleyen[pzIdx];
            double zam = System.Math.Round(pzKaydirici.value, 2), istenen = m.taban * (1 + zam);
            pzTeklif.text = Dil.T("pz.teklifin", Ekonomi.Sayi(istenen), (zam * 100).ToString("0"));
            int ifade = zam <= OfisServisi.TolMin(m.tip) ? 1 : istenen < OfisServisi.Rahatsizlik(m) ? 0 : 2;   // 1 mutlu, 0 nötr, 2 kızgın
            if (ifade != pzIfade) { pzIfade = ifade; pzBust.sprite = Resources.Load<Sprite>($"Musteri/m{m.tip}_{ifade}"); if (ifade == 2) Vurus(pzBustRT, 1.03f, 0.2f, 0.15f); }
            pzKarsi.text = m.karsi >= 0 ? Dil.T("mus.karsi", Ekonomi.Sayi(m.karsi), ((m.karsi / m.taban - 1) * 100).ToString("0")) : "";
            pzKarsiBtn.gameObject.SetActive(m.karsi >= 0);
            if (m.karsi >= 0) pzKarsiBtn.GetComponentInChildren<Text>().text = Dil.T("pz.karsikabul", Ekonomi.Sayi(m.karsi));
        }
        void SabirCiz(Musteri m)
        {
            for (int i = pzSabir.childCount - 1; i >= 0; i--) Destroy(pzSabir.GetChild(i).gameObject);
            int max = OfisServisi.SabirMax(m.tip); float gen = 400f / max;
            for (int i = 0; i < max; i++) Kutu(pzSabir, "S" + i, Vector2.zero, Vector2.zero, new Vector2(i * gen + 6, 0), new Vector2((i + 1) * gen - 6, 28), i < m.sabir ? Terra : new Color(0, 0, 0, 0.1f));
        }

        void PazarlikTeklif()
        {
            if (pzKilit || pzIdx < 0) return; var of = Oyun.Ofis; var m = Oyun.Veri.ofis.bekleyen[pzIdx];
            var s = of.Teklif(pzIdx, System.Math.Round(pzKaydirici.value, 2)); PazarlikSonuc(s, m);
        }
        void PazarlikKarsiKabul() { if (pzKilit || pzIdx < 0) return; var m = Oyun.Veri.ofis.bekleyen[pzIdx]; PazarlikSonuc(Oyun.Ofis.KarsiKabul(pzIdx), m); }

        void PazarlikSonuc(OfisServisi.Sonuc s, Musteri m)
        {
            if (s == OfisServisi.Sonuc.Gecersiz) { Yazi(Dil.T("mus.yer"), Terra); return; }
            Oyun.Kaydet();
            if (s == OfisServisi.Sonuc.Kabul)
            {
                // kabul: baş sallar (2 × 150 ms), altın halka, "+$" süzülür, 900 ms sonra kapanır
                pzKilit = true; Haptik.Oynat(Haptik.Tur.Basari); SesServisi.Cal("anlasma"); pzBust.sprite = Resources.Load<Sprite>($"Musteri/m{m.tip}_1");
                Tw(0.3f, u => { if (pzBustRT) pzBustRT.anchoredPosition = new Vector2(0, -Mathf.Sin(u * Mathf.PI * 2) * 10); }, x => x);
                var halka = (RectTransform)pzBustRT.parent; Halka((RectTransform)halka.parent, halka.anchoredPosition + new Vector2(0, -190), 420, new Color(Altin.r, Altin.g, Altin.b, 0.6f));
                Suzul((RectTransform)halka.parent, new Vector2(0, 120), "+$" + Ekonomi.Sayi(Oyun.Veri.ofis.sozlesmeler[^1].odeme), Yesil, 52);
                pzBalon.text = Dil.T("pz.anlastik"); Oyun.Rehber("ofis.ilkanlasma");
                Tw(0.9f, u => { if (u >= 1) { PazarlikKapat(); PanelYenile(); } }, x => x);
            }
            else if (s == OfisServisi.Sonuc.KarsiTeklif)
            {
                // karşı teklif: öne eğilir (150 ms ease-out-back), 300 ms sonra yazı
                Haptik.Oynat(Haptik.Tur.Hafif); Vurus(pzBustRT, 1.06f, 0.15f, 0.2f);
                pzBalon.text = Dil.T("pz.karsibalon", Ekonomi.Sayi(m.karsi)); SabirCiz(m); PazarlikGuncelle();
            }
            else
            {
                // gitti: büst solar
                pzKilit = true; Haptik.Oynat(Haptik.Tur.Hafif); pzBalon.text = Dil.T("pz.gitti");
                Tw(0.5f, u => { if (pzBust) pzBust.color = new Color(1, 1, 1, 1 - u); if (u >= 1) { PazarlikKapat(); PanelYenile(); } });
            }
        }
    }
}
