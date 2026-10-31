using UnityEngine;
using UnityEngine.UI;

namespace Portlight
{
    /// Kaptan sandığı açılışı (DeepSeek: kapak 200 ms, ışık huzmesi 400 ms, kart döner 400 ms, nadirlik rengi).
    /// Sade: koyu perde, nadirlik renginde yumuşak ışık, dönerek açılan portre kartı. Dokununca kapanır.
    public partial class ArayuzUI
    {
        public void SandikGoster(int id, bool yeni)
        {
            var t = MetaServisi.Kaptanlar[id]; var nr = NadirRenk[(int)t.nadir]; var kk = Oyun.Meta.Kaptan(id);
            var perde = Kutu(kok, "Sandik", Vector2.zero, Vector2.one, new Vector2(-50, -50), new Vector2(50, 50), new Color(0.08f, 0.09f, 0.12f, 0f)); perde.SetAsLastSibling(); perde.GetComponent<Image>().sprite = null;
            var btn = perde.gameObject.AddComponent<Button>(); btn.interactable = false; btn.onClick.AddListener(() => Destroy(perde.gameObject));
            // ışık: nadirlik renginde iki dönen yumuşak kare
            var isik = new RectTransform[2];
            for (int i = 0; i < 2; i++)
            {
                isik[i] = Kutu(perde, "Isik", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(nr.r, nr.g, nr.b, 0)); isik[i].sizeDelta = new Vector2(620, 620);
                isik[i].anchoredPosition = new Vector2(0, 120); isik[i].GetComponent<Image>().sprite = null; isik[i].localRotation = Quaternion.Euler(0, 0, i * 45);
            }
            // kart
            var kart = Kutu(perde, "Kart", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, KartRenk); kart.sizeDelta = new Vector2(520, 700); kart.anchoredPosition = new Vector2(0, 120);
            var halka = Kutu(kart, "Halka", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-170, -400), new Vector2(170, -60), nr); halka.GetComponent<Image>().pixelsPerUnitMultiplier = 0.1f;
            var sp = Resources.Load<Sprite>($"Kaptan/k{t.id:00}");
            if (sp) { var go = new GameObject("B", typeof(RectTransform), typeof(Image)); var rt = (RectTransform)go.transform; rt.SetParent(halka, false); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(10, 10); rt.offsetMax = new Vector2(-10, -10); var im = go.GetComponent<Image>(); im.sprite = sp; im.preserveAspect = true; im.raycastTarget = false; }
            Metin(kart, "Ad", t.ad, 44, Komur, TextAnchor.UpperCenter, new Vector2(0, -420), new Vector2(500, 60), true, false, false, true);
            Metin(kart, "Nadir", $"{Dil.T("nadir." + (int)t.nadir)}  ·  {Dil.T("rol." + (int)t.rol)}", 28, nr, TextAnchor.UpperCenter, new Vector2(0, -486), new Vector2(500, 44), true, false, false, true);
            Metin(kart, "Durum", yeni ? Dil.T("sandik.yeni") : Dil.T("sandik.kopya", kk?.sv ?? 1), 30, yeni ? Yesil : Gri, TextAnchor.UpperCenter, new Vector2(0, -560), new Vector2(500, 44), true, false, false, true);
            var devam = Metin(perde, "Devam", Dil.T("reh.devam"), 28, new Color(1, 1, 1, 0), TextAnchor.MiddleCenter, Vector2.zero, new Vector2(400, 50), false);
            devam.rectTransform.anchorMin = devam.rectTransform.anchorMax = new Vector2(0.5f, 0.5f); devam.rectTransform.anchoredPosition = new Vector2(0, -320);
            kart.localScale = new Vector3(0, 1, 1);
            Haptik.Oynat(t.nadir >= Nadirlik.Epik ? Haptik.Tur.Sert : Haptik.Tur.Orta); SesServisi.Cal("sandik");
            // perde (200 ms) → ışık (400 ms) → kart döner (400 ms) → dokun
            Tw(0.2f, u => { if (perde) perde.GetComponent<Image>().color = new Color(0.08f, 0.09f, 0.12f, 0.72f * u); });
            Tw(0.6f, u =>
            {
                if (!perde) return; float a = Mathf.Clamp01((u - 0.33f) / 0.67f) * (0.25f + 0.1f * (int)t.nadir);
                foreach (var i in isik) { var c = nr; c.a = a; i.GetComponent<Image>().color = c; i.localScale = Vector3.one * Mathf.Lerp(0.6f, 1, u); }
            });
            Tw(1.0f, u =>
            {
                if (!kart) return; float k = Mathf.Clamp01((u - 0.6f) / 0.4f);
                kart.localScale = new Vector3(EaseOutBack(k), 1, 1);
                if (u >= 1) { btn.interactable = true; devam.color = new Color(1, 1, 1, 0.8f); if (t.nadir >= Nadirlik.Epik) Halka(perde, new Vector2(0, 120), 760, new Color(nr.r, nr.g, nr.b, 0.5f), 0.5f); }
            }, x => x);
            StartCoroutine(Don(isik));
        }
        System.Collections.IEnumerator Don(RectTransform[] isik)
        {
            while (isik[0]) { for (int i = 0; i < isik.Length; i++) isik[i].localRotation = Quaternion.Euler(0, 0, i * 45 + Time.unscaledTime * 12); yield return null; }
        }
    }
}
