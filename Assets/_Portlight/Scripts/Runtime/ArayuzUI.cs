using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Portlight
{
    /// Oyun arayüzü (uGUI, kodla kurulur): üst bilgi şeridi, kasa, 4 yükseltme kartı, darboğaz vurgusu,
    /// uçan para yazıları ve çevrimdışı kazanç penceresi. Sade, yarı saydam açık paneller; tek vurgu rengi terrakota.
    public class ArayuzUI : MonoBehaviour
    {
        public Sprite yuvarlak; public Font yazi, yaziKalin;
        public Camera kamera;
        static readonly Color Komur = Hex("#2E3140"), Gri = Hex("#5E6272"), Terra = Hex("#C1634A"), Panel = new Color(0.97f, 0.96f, 0.94f, 0.92f), KartRenk = new Color(0.98f, 0.97f, 0.95f, 1f), Pasif = Hex("#B9B3AB"), Yesil = Hex("#4F8A6E");
        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        Text para, gelir, saat, kasaYazi; Button kasaBtn;
        class Kart { public Birim b; public Image arka, cerceve; public Text ad, sv, etki, maliyet; public Button btn; public Image btnArka; public GameObject rozet; }
        readonly List<Kart> kartlar = new();
        RectTransform kok; Text toast; float toastT; GameObject cevrimdisi;
        PortlightOyun Oyun => PortlightOyun.Ornek;
        static readonly string[] Ad = { "Rıhtım", "Vinç", "Saha", "Taşıma" };
        static readonly string[] Sinif = { "Feeder", "Panamax", "Post-Panamax", "Mega" };

        void Awake() => Kur();

        void Kur()
        {
            kok = (RectTransform)transform;
            // üst şerit
            var ust = Kutu(kok, "Ust", new Vector2(0, 1), new Vector2(1, 1), new Vector2(36, -250), new Vector2(-36, -60), Panel);
            para = Metin(ust, "Para", "$0", 88, Komur, TextAnchor.UpperLeft, new Vector2(40, -22), new Vector2(700, 100), true);
            gelir = Metin(ust, "Gelir", "", 38, Gri, TextAnchor.UpperLeft, new Vector2(44, -122), new Vector2(700, 50));
            saat = Metin(ust, "Saat", "", 36, Gri, TextAnchor.UpperRight, new Vector2(-40, -26), new Vector2(300, 50), false, true);
            var k = Kutu(ust, "Kasa", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-470, 22), new Vector2(-30, 112), Terra);
            kasaBtn = k.gameObject.AddComponent<Button>(); kasaBtn.targetGraphic = k.GetComponent<Image>(); kasaBtn.onClick.AddListener(() => Oyun.KasaTopla());
            kasaYazi = Metin(k, "KasaYazi", "Kasa", 36, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true);
            // kartlar
            float gen = (1170 - 72 - 3 * 18) / 4f;
            for (int i = 0; i < 4; i++)
            {
                var kr = new Kart { b = (Birim)i };
                var x0 = 36 + i * (gen + 18);
                var c = Kutu(kok, "Kart" + i, new Vector2(0, 0), new Vector2(0, 0), new Vector2(x0, 70), new Vector2(x0 + gen, 420), KartRenk); kr.arka = c.GetComponent<Image>();
                var cer = Kutu(kok, "Cerceve" + i, new Vector2(0, 0), new Vector2(0, 0), new Vector2(x0 - 6, 64), new Vector2(x0 + gen + 6, 426), Terra); cer.SetSiblingIndex(c.GetSiblingIndex()); kr.cerceve = cer.GetComponent<Image>();
                kr.ad = Metin(c, "Ad", Ad[i], 40, Komur, TextAnchor.UpperCenter, new Vector2(0, -22), new Vector2(gen, 50), true, false, false, true);
                kr.sv = Metin(c, "Sv", "", 32, Terra, TextAnchor.UpperCenter, new Vector2(0, -78), new Vector2(gen, 44), false, false, false, true);
                kr.etki = Metin(c, "Etki", "", 28, Komur, TextAnchor.UpperCenter, new Vector2(0, -126), new Vector2(gen - 16, 80), false, false, false, true);
                var b = Kutu(c, "Btn", new Vector2(0, 0), new Vector2(1, 0), new Vector2(16, 16), new Vector2(-16, 112), Terra); kr.btnArka = b.GetComponent<Image>();
                kr.btn = b.gameObject.AddComponent<Button>(); kr.btn.targetGraphic = kr.btnArka; var bb = kr.b; kr.btn.onClick.AddListener(() => { if (Oyun.Yukselt(bb)) Vurgula(kr); });
                kr.maliyet = Metin(b, "Maliyet", "", 38, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true);
                var rz = Kutu(c, "Darbogaz", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-gen / 2 + 8, 4), new Vector2(gen / 2 - 8, 52), Terra);
                Metin(rz, "Yazi", "DARBOĞAZ", 26, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true); kr.rozet = rz.gameObject;
                kartlar.Add(kr);
            }
            toast = Metin(kok, "Toast", "", 52, Komur, TextAnchor.MiddleCenter, new Vector2(0, -330), new Vector2(1000, 80), true, false, false, true);
            toast.gameObject.AddComponent<Outline>().effectColor = new Color(1, 1, 1, 0.8f);
        }

        void Update()
        {
            if (Oyun == null) return;
            var v = Oyun.Veri; var s = Oyun.Sim;
            para.text = "$" + Ekonomi.Sayi(v.para);
            gelir.text = $"{Ekonomi.Sayi(Ekonomi.GelirSn(v))}/sn  ·  {Sinif[Ekonomi.GemiSinifi(v.rihtim)]}";
            if (Oyun.gun) { var h = Oyun.gun.Saat; saat.text = $"{(int)h:00}:{(int)((h % 1) * 60):00}"; }
            kasaYazi.text = v.kasa >= 1 ? $"Kasa ${Ekonomi.Sayi(v.kasa)} · Topla" : "Kasa boş";
            kasaBtn.interactable = v.kasa >= 1;
            var dar = Oyun.Darbogaz;
            foreach (var k in kartlar)
            {
                int sv = v.Seviye(k.b); double c = Ekonomi.Maliyet(k.b, sv); bool yeter = v.para >= c;
                k.sv.text = $"Sv {sv}";
                k.etki.text = k.b switch
                {
                    Birim.Rihtim => $"gemi / {Ekonomi.GemiAralik(sv):0.#} sn\n{Ekonomi.GemiKapasite(sv)} konteyner",
                    Birim.Vinc => $"{Ekonomi.VincHiz(sv):0.00}/sn\n{Ekonomi.VincSayisi(sv)} vinç",
                    Birim.Saha => $"{s.saha:0}/{s.SahaKap:0} dolu\n+%{(Ekonomi.SahaBonus(sv) - 1) * 100:0} değer",
                    _ => $"{Ekonomi.TasimaHiz(sv):0.00}/sn\ntır akışı",
                };
                k.maliyet.text = "$" + Ekonomi.Sayi(c); k.btnArka.color = yeter ? Terra : Pasif; k.btn.interactable = yeter;
                bool d = k.b == dar; k.rozet.SetActive(d); k.cerceve.enabled = d;
                k.arka.transform.localScale = Vector3.Lerp(k.arka.transform.localScale, Vector3.one, Time.deltaTime * 10);
            }
            if (toastT > 0) { toastT -= Time.deltaTime; var c2 = toast.color; c2.a = Mathf.Clamp01(toastT); toast.color = c2; toast.rectTransform.anchoredPosition = new Vector2(0, -330 + (1.6f - toastT) * 30); }
        }

        void Vurgula(Kart k) { k.arka.transform.localScale = Vector3.one * 1.06f; Yazi($"{Ad[(int)k.b]} Sv {Oyun.Veri.Seviye(k.b)}", Terra); }
        public void Yazi(string s, Color c) { toast.text = s; c.a = 1; toast.color = c; toastT = 1.6f; }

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
            var p = Kutu(perde, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-460, -300), new Vector2(460, 300), Panel);
            Metin(p, "Baslik", "Tekrar hoş geldin", 56, Komur, TextAnchor.UpperCenter, new Vector2(0, -50), new Vector2(900, 70), true, false, false, true);
            Metin(p, "Alt", $"Sen yokken ({sn / 3600}s {(sn % 3600) / 60}dk) liman çalıştı", 34, Gri, TextAnchor.UpperCenter, new Vector2(0, -130), new Vector2(880, 50), false, false, false, true);
            Metin(p, "Tutar", "+$" + Ekonomi.Sayi(k), 96, Yesil, TextAnchor.MiddleCenter, new Vector2(0, 10), new Vector2(880, 120), true, false, false, true);
            Metin(p, "Not", "Kasaya eklendi", 32, Gri, TextAnchor.MiddleCenter, new Vector2(0, -70), new Vector2(880, 50), false, false, false, true);
            var b = Kutu(p, "Tamam", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-220, 40), new Vector2(220, 150), Terra);
            b.gameObject.AddComponent<Button>().onClick.AddListener(() => Destroy(cevrimdisi));
            Metin(b, "Yazi", "Harika", 44, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true);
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
            if (doldur) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }
            else
            {
                var a = sagUst ? new Vector2(1, 1) : ortaUst ? new Vector2(0.5f, 1) : new Vector2(0, 1); rt.anchorMin = rt.anchorMax = a; rt.pivot = a; rt.sizeDelta = boy; rt.anchoredPosition = konum;
            }
            var t = go.GetComponent<Text>(); t.font = kalin && yaziKalin ? yaziKalin : yazi; t.fontSize = boyut; t.color = renk; t.alignment = hiza; t.text = s; t.fontStyle = kalin && !yaziKalin ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false; return t;
        }
    }
}
