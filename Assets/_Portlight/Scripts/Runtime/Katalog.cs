using System;
using System.Collections.Generic;
using UnityEngine;

namespace Portlight
{
    /// Çalışma zamanı model ve malzeme kataloğu (editörde HedefEkran/OyunSahnesi kurucusu doldurur).
    /// Model malzemeleri Blender'da "P_<ad>" adlıdır; Uret() bunları palet malzemelerine bağlar.
    [CreateAssetMenu(menuName = "Portlight/Katalog")]
    public class Katalog : ScriptableObject
    {
        [Serializable] public class ModelGiris { public string ad; public GameObject prefab; }
        [Serializable] public class MalzemeGiris { public string ad; public Material malzeme; }
        public List<ModelGiris> modeller = new();
        public List<MalzemeGiris> malzemeler = new();
        Dictionary<string, GameObject> m; Dictionary<string, Material> mz;

        void Hazirla()
        {
            if (m != null) return;
            m = new(); foreach (var g in modeller) if (g.prefab) m[g.ad] = g.prefab;
            mz = new(); foreach (var g in malzemeler) if (g.malzeme) mz[g.ad] = g.malzeme;
        }
        public Material Malzeme(string ad) { Hazirla(); return mz.TryGetValue(ad, out var x) ? x : null; }

        /// Modeli üretir. renk: P_govde, P_serit, P_baret, P_ten gibi değişken malzemelerin palet karşılıkları.
        public GameObject Uret(string ad, Transform ebeveyn, Vector3 konum, float donY = 0, IDictionary<string, string> renk = null, float olcek = 1)
        {
            Hazirla(); if (!m.TryGetValue(ad, out var pf)) { Debug.LogWarning($"Katalogda model yok: {ad}"); return new GameObject(ad); }
            var o = Instantiate(pf, ebeveyn); o.name = ad; o.transform.localPosition = konum; o.transform.localRotation = Quaternion.Euler(0, donY, 0); o.transform.localScale = Vector3.one * olcek;
            Boya(o, renk); return o;
        }
        public void Boya(GameObject o, IDictionary<string, string> renk = null)
        {
            Hazirla();
            foreach (var rd in o.GetComponentsInChildren<Renderer>(true))
            {
                var ms = rd.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    var n = ms[i] != null ? ms[i].name.Replace(" (Instance)", "").Replace("P_", "") : "beyaz";
                    if (renk != null && renk.TryGetValue(n, out var r)) n = r;
                    else if (n == "govde" || n == "serit") n = n == "govde" ? "terra" : "beyaz";
                    else if (n == "baret") n = "beyaz"; else if (n == "ten") n = "ten1";
                    if (mz.TryGetValue(n, out var mm)) ms[i] = mm;
                }
                rd.sharedMaterials = ms;
            }
        }
    }
}
