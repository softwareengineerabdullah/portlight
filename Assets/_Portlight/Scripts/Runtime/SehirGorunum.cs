using System;
using System.Collections.Generic;
using UnityEngine;

namespace Portlight
{
    /// Şehrin görünümü: ortak palet malzemelerinin renklerini (Ege / Kuzey Fiyordu) değiştirir, şehir 2 dekorunu açar,
    /// gün döngüsünü şehrin ışık kümesine geçirir. Malzemeler paylaşılan varlıklardır; editörde çıkışta Ege paletine döner.
    public class SehirGorunum : MonoBehaviour
    {
        [Serializable] public class Renk { public string ad; public Material malzeme; public Color r0, g0, r1, g1; }
        public List<Renk> malzemeler = new();
        public GameObject sehir2Dekor;
        public GunDongusu gun;
        public int Sehir { get; private set; } = -1;

        public void Uygula(int sehir)
        {
            int s = sehir == 1 ? 1 : 0; if (s == Sehir) return; Sehir = s;
            foreach (var m in malzemeler)
            {
                if (!m.malzeme) continue; var r = s == 1 ? m.r1 : m.r0; var g = s == 1 ? m.g1 : m.g0;
                m.malzeme.SetColor("_BaseColor", r);
                m.malzeme.SetColor("_ShadeColor", new Color(Mathf.Clamp01(g.r / Mathf.Max(0.05f, r.r)), Mathf.Clamp01(g.g / Mathf.Max(0.05f, r.g)), Mathf.Clamp01(g.b / Mathf.Max(0.05f, r.b))));
            }
            if (sehir2Dekor) sehir2Dekor.SetActive(s == 1);
            if (gun) gun.kareler = s == 1 ? GunDongusu.Fiyort() : GunDongusu.Varsayilan();
        }
        void OnDestroy() { if (Sehir == 1) { Sehir = -1; foreach (var m in malzemeler) if (m.malzeme) { m.malzeme.SetColor("_BaseColor", m.r0); m.malzeme.SetColor("_ShadeColor", new Color(Mathf.Clamp01(m.g0.r / Mathf.Max(0.05f, m.r0.r)), Mathf.Clamp01(m.g0.g / Mathf.Max(0.05f, m.r0.g)), Mathf.Clamp01(m.g0.b / Mathf.Max(0.05f, m.r0.b)))); } } }
    }
}
