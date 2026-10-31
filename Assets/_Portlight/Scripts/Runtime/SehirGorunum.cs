using System;
using System.Collections.Generic;
using UnityEngine;

namespace Portlight
{
    /// Şehrin görünümü: ortak palet malzemelerinin renklerini şehre göre değiştirir, o şehrin dekor kökünü açar,
    /// gün döngüsünü şehrin ışık kümesine geçirir (fiyort: kutup akşamı; şehir 3-6: kendi öğle tonu).
    /// Malzemeler paylaşılan varlıklardır; editörde çıkışta Ege paletine döner.
    public class SehirGorunum : MonoBehaviour
    {
        public const int SehirSayisi = 6;
        [Serializable] public class Renk { public string ad; public Material malzeme; public Color[] r = new Color[SehirSayisi], g = new Color[SehirSayisi]; }
        public List<Renk> malzemeler = new();
        public GameObject[] dekor = new GameObject[SehirSayisi];
        public GunDongusu.Kare[] ogle = new GunDongusu.Kare[SehirSayisi];
        public GunDongusu gun;
        public int Sehir { get; private set; } = -1;

        public void Uygula(int sehir)
        {
            int s = Mathf.Clamp(sehir, 0, SehirSayisi - 1); if (s == Sehir) return; Sehir = s;
            foreach (var m in malzemeler) Boya(m, s);
            for (int i = 0; i < dekor.Length; i++) if (dekor[i]) dekor[i].SetActive(i == s);
            if (gun) gun.kareler = s == 1 ? GunDongusu.Fiyort() : s >= 2 ? GunDongusu.Sehir(ogle[s]) : GunDongusu.Varsayilan();
        }
        static void Boya(Renk m, int s)
        {
            if (!m.malzeme || m.r == null || s >= m.r.Length) return; var r = m.r[s]; var g = m.g[s];
            m.malzeme.SetColor("_BaseColor", r);
            m.malzeme.SetColor("_ShadeColor", new Color(Mathf.Clamp01(g.r / Mathf.Max(0.05f, r.r)), Mathf.Clamp01(g.g / Mathf.Max(0.05f, r.g)), Mathf.Clamp01(g.b / Mathf.Max(0.05f, r.b))));
        }
        void OnDestroy() { if (Sehir > 0) { Sehir = -1; foreach (var m in malzemeler) Boya(m, 0); } }
    }
}
