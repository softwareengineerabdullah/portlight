using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Portlight
{
    /// Konuşan rehber: ekranın altında konuşma balonu, solda Kaptan Orhan Pusula'nın portresi. İlk 10 dakikada
    /// FTUE adımlarını söyler; sonra kilometre taşlarında (ofis, müşteri, ihale, iskele, franchise, yeni şehir)
    /// kısa konuşmalar yapar. Dokununca sonraki cümle. Her konuşma bir kez (kayıtta LimanVerisi.rehber).
    public partial class ArayuzUI
    {
        const int RehberKaptan = 31;   // Orhan Pusula (Efsane, liman müdürü)
        readonly Queue<string> konusma = new();
        string konusmaAnahtar; bool ftueGosterim;
        public bool Konusuyor => konusma.Count > 0 || (rehber && rehber.gameObject.activeSelf && !ftueGosterim);
        Text rehberDevam;

        void RehberKur()
        {
            rehber = Kutu(kok, "Rehber", Vector2.zero, new Vector2(1, 0), new Vector2(36, 650), new Vector2(-36, 880), KartRenk);
            rehber.gameObject.AddComponent<Button>().onClick.AddListener(Sonraki);
            // portre: altın halka + büst
            var halka = Kutu(rehber, "Halka", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, -86), new Vector2(196, 86), Altin);
            halka.GetComponent<Image>().pixelsPerUnitMultiplier = 0.1f;
            var sp = Resources.Load<Sprite>($"Kaptan/k{RehberKaptan:00}");
            if (sp)
            {
                var go = new GameObject("Bust", typeof(RectTransform), typeof(Image)); var rt = (RectTransform)go.transform; rt.SetParent(halka, false);
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(6, 6); rt.offsetMax = new Vector2(-6, -6);
                var im = go.GetComponent<Image>(); im.sprite = sp; im.preserveAspect = true; im.raycastTarget = false;
            }
            Metin(rehber, "Ad", Dil.T("reh.ad"), 28, Terra, TextAnchor.UpperLeft, new Vector2(224, -22), new Vector2(600, 40), true);
            rehberYazi = Metin(rehber, "Y", "", 33, Komur, TextAnchor.UpperLeft, new Vector2(224, -66), new Vector2(860, 150));
            rehberYazi.horizontalOverflow = HorizontalWrapMode.Wrap; rehberYazi.verticalOverflow = VerticalWrapMode.Truncate;
            rehberDevam = Metin(rehber, "Devam", Dil.T("reh.devam"), 26, Gri, TextAnchor.LowerRight, new Vector2(-28, -180), new Vector2(200, 40), false, true);
            rehber.gameObject.SetActive(false);
        }

        /// Kilometre taşı konuşmasını başlatır (daha önce gösterildiyse ya da başka konuşma sürüyorsa hiçbir şey yapmaz).
        public bool Konus(string anahtar)
        {
            var v = Oyun.Veri; if (v.rehber.Contains(anahtar) || konusma.Count > 0 || v.ftue < 5) return false;
            for (int i = 0; i < 6; i++) { var k = $"reh.{anahtar}.{i}"; var m = Dil.T(k); if (m == k) break; konusma.Enqueue(m); }
            if (konusma.Count == 0) return false;
            v.rehber.Add(anahtar); konusmaAnahtar = anahtar; Oyun.Kaydet(); Goster(konusma.Dequeue()); return true;
        }
        void Goster(string metin)
        {
            ftueGosterim = false; rehberYazi.text = metin; rehberDevam.enabled = true;
            rehber.gameObject.SetActive(true); rehber.SetAsLastSibling(); rehber.localScale = Vector3.one * 0.94f; Haptik.Oynat(Haptik.Tur.Hafif); SesServisi.Cal("tik", 0.4f);
        }
        void Sonraki()
        {
            if (ftueGosterim) return;
            if (konusma.Count > 0) Goster(konusma.Dequeue()); else rehber.gameObject.SetActive(false);
        }
        void KonusmaGuncelle()
        {
            if (rehber.gameObject.activeSelf) rehber.localScale = Vector3.Lerp(rehber.localScale, Vector3.one, Time.deltaTime * 12);
        }
        /// İlk 10 dakika: FTUE adım metni balonda (dokunmayla kapanmaz, adım ilerleyince değişir).
        void FtueGoster(string metin) { ftueGosterim = true; rehberYazi.text = metin; rehberDevam.enabled = false; }
    }
}
