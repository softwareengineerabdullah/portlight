using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Portlight
{
    /// Küçük animasyon yardımcıları (DeepSeek spesifikasyonu, Docs/Danisma-DeepSeek-2026-10-31.md): eğriler, tween,
    /// altın parçacık, ışık halkası, süzülen yazı. Premium minimal: yumuşak ölçek, saydamlık, az parçacık; sıçrama yok.
    public partial class ArayuzUI
    {
        public static float EaseOut(float t) => 1 - (1 - t) * (1 - t) * (1 - t);
        public static float EaseInOut(float t) => t * t * (3 - 2 * t);
        public static float EaseOutBack(float t) { const float c = 1.70158f; float x = t - 1; return 1 + (c + 1) * x * x * x + c * x * x; }

        /// sure saniyede f(eğri(t)) çağırır; bittiğinde f(1).
        public Coroutine Tw(float sure, Action<float> f, Func<float, float> egri = null)
        {
            egri ??= EaseOut; return StartCoroutine(TwIc(sure, f, egri));
        }
        IEnumerator TwIc(float sure, Action<float> f, Func<float, float> egri)
        {
            float t = 0; while (t < sure) { t += Time.unscaledDeltaTime; f(egri(Mathf.Clamp01(t / sure))); yield return null; }
            f(1);
        }
        /// Ölçek vuruşu: 1 → tepe → 1 (yükseliş ease-out-back, dönüş ease-in-out).
        public void Vurus(Transform t, float tepe = 1.15f, float yukari = 0.08f, float asagi = 0.1f)
        {
            if (!t) return; StartCoroutine(VurusIc(t, tepe, yukari, asagi));
        }
        IEnumerator VurusIc(Transform t, float tepe, float yukari, float asagi)
        {
            float s = 0; while (s < yukari) { s += Time.unscaledDeltaTime; if (!t) yield break; t.localScale = Vector3.one * Mathf.LerpUnclamped(1, tepe, EaseOutBack(Mathf.Clamp01(s / yukari))); yield return null; }
            s = 0; while (s < asagi) { s += Time.unscaledDeltaTime; if (!t) yield break; t.localScale = Vector3.one * Mathf.Lerp(tepe, 1, EaseInOut(Mathf.Clamp01(s / asagi))); yield return null; }
            if (t) t.localScale = Vector3.one;
        }
        /// Altın parçacıklar: kaynaktan hedefe kavisli uçuş (ekran/tuval koordinatı, kök RectTransform'a göre).
        public void AltinUcur(RectTransform kaynak, RectTransform hedef, int adet = 4, float sure = 0.5f)
        {
            if (!kaynak || !hedef) return;
            Vector2 a = KokKonum(kaynak), b = KokKonum(hedef);
            for (int i = 0; i < adet; i++) StartCoroutine(AltinIc(a + UnityEngine.Random.insideUnitCircle * 30, b, sure + i * 0.06f, i));
        }
        IEnumerator AltinIc(Vector2 a, Vector2 b, float sure, int i)
        {
            var p = Kutu(kok, "Altin", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Altin); p.sizeDelta = new Vector2(22, 22); p.pivot = new Vector2(0.5f, 0.5f);
            p.GetComponent<Image>().raycastTarget = false; p.GetComponent<Image>().pixelsPerUnitMultiplier = 0.1f;
            var kontrol = (a + b) / 2 + new Vector2((i % 2 == 0 ? -1 : 1) * 120, 80);
            float t = 0; while (t < sure)
            {
                t += Time.unscaledDeltaTime; float u = EaseInOut(Mathf.Clamp01(t / sure));
                p.anchoredPosition = (1 - u) * (1 - u) * a + 2 * (1 - u) * u * kontrol + u * u * b; p.localScale = Vector3.one * Mathf.Lerp(1.1f, 0.6f, u);
                yield return null;
            }
            Destroy(p.gameObject); if (i == 0 && para) Vurus(para.transform, 1.06f, 0.06f, 0.1f);
        }
        Vector2 KokKonum(RectTransform r)
        {
            var dunya = r.TransformPoint(r.rect.center); return (Vector2)kok.InverseTransformPoint(dunya) - kok.rect.min;
        }
        /// Işık halkası: merkezde 0,5'ten 1,2'ye büyür ve solar (400 ms).
        public void Halka(RectTransform ebeveyn, Vector2 merkez, float cap, Color c, float sure = 0.4f)
        {
            var h = Kutu(ebeveyn, "Halka", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, c);
            h.sizeDelta = new Vector2(cap, cap); h.anchoredPosition = merkez; h.GetComponent<Image>().pixelsPerUnitMultiplier = 0.1f; h.GetComponent<Image>().raycastTarget = false;
            Tw(sure, u => { if (!h) return; h.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.2f, u); var k = c; k.a = c.a * (1 - u); h.GetComponent<Image>().color = k; if (u >= 1) Destroy(h.gameObject); });
        }
        /// Tam ekran ince renk flaşı (mükemmel kaldırma: %5 terrakota, 100 ms).
        public void Flas(Color c, float sure = 0.1f)
        {
            var f = Kutu(kok, "Flas", Vector2.zero, Vector2.one, new Vector2(-200, -200), new Vector2(200, 200), c); f.GetComponent<Image>().sprite = null; f.GetComponent<Image>().raycastTarget = false;
            Tw(sure * 2, u => { if (!f) return; var k = c; k.a = c.a * (u < 0.5f ? u * 2 : (1 - u) * 2); f.GetComponent<Image>().color = k; if (u >= 1) Destroy(f.gameObject); }, x => x);
        }
        /// Yukarı süzülen yazı (600 ms).
        public void Suzul(RectTransform ebeveyn, Vector2 konum, string s, Color c, int boyut = 44)
        {
            var t = Metin(ebeveyn, "Suzul", s, boyut, c, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(600, 70), true);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f); t.rectTransform.pivot = new Vector2(0.5f, 0.5f); t.rectTransform.anchoredPosition = konum;
            Tw(0.6f, u => { if (!t) return; t.rectTransform.anchoredPosition = konum + Vector2.up * 90 * u; var k = c; k.a = 1 - u * u; t.color = k; if (u >= 1) Destroy(t.gameObject); });
        }
    }
}
