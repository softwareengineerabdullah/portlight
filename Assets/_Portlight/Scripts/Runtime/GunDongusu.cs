using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Portlight
{
    /// Gün döngüsü: cihazın gerçek saatine bağlı (isteğe bağlı hızlandırma). Anahtar kareler arasında
    /// güneş açısı/rengi, ortam ışığı, gökyüzü, sis, su rengi ve gece karartması yumuşakça geçer.
    /// 06 şafak · 09 sabah (pastel) · 13 öğle (Ege, ana palet) · 18 akşam (altın saat) · 20:30 alacakaranlık · 23 gece.
    public class GunDongusu : MonoBehaviour
    {
        [Serializable] public struct Kare
        {
            public float saat; public Color gunes, ambUst, ambUfuk, ambAlt, gokUst, gokUfuk, gokAlt, sis, suSig, suDerin, geceRenk;
            public float gunesGuc, yukseklik, yon, gece, pozlama;
        }
        public Light gunes; public Material gok, su; public Volume volume;
        [Tooltip("1 = gerçek zaman; test için büyüt")] public float hiz = 1;
        [Tooltip("-1: cihaz saati; 0-24: sabit saat")] public float sabitSaat = -1;
        public Kare[] kareler;
        public float Saat { get; private set; }
        double kayma;
        ColorAdjustments ca;

        static Color H(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        static Kare K(float saat, string gunes, float guc, float yuks, float yon, string au, string af, string aa, string gu, string gf, string ga, string sis, string ss, string sd, float gece, string gr, float poz) =>
            new Kare { saat = saat, gunes = H(gunes), gunesGuc = guc, yukseklik = yuks, yon = yon, ambUst = H(au), ambUfuk = H(af), ambAlt = H(aa), gokUst = H(gu), gokUfuk = H(gf), gokAlt = H(ga), sis = H(sis), suSig = H(ss), suDerin = H(sd), gece = gece, geceRenk = H(gr), pozlama = poz };

        public static Kare[] Varsayilan() => new[]
        {
            K(0,    "#9DB4E8", 0.35f, 35, 20,  "#3A4466", "#353E5C", "#1E2638", "#141B33", "#2C3556", "#1A2438", "#2A3450", "#2E5662", "#152C3C", 0.62f, "#5A6A9A", 0.0f),
            K(6,    "#FFC6A8", 0.8f,  10, -100,"#C8B6CC", "#E0C2BA", "#8A90A6", "#B9A2C2", "#F2C4AE", "#7E98A6", "#E2C4BC", "#97B8B6", "#56788A", 0.18f, "#8E86B0", 0.1f),
            K(9,    "#FFF3E6", 1.15f, 34, -75, "#ECE6EA", "#DCDDE0", "#A9B8BA", "#EDD3C6", "#F1EBE3", "#AFCBCA", "#E0E6E2", "#A6CEC8", "#6F9FA6", 0.0f, "#FFFFFF", 0.22f),
            K(13,   "#FFF0DC", 1.3f,  48, -58, "#E6E2EA", "#D6D8DE", "#9AAEB4", "#E9C5B4", "#EFE8DE", "#8FBFBE", "#D8E2DE", "#8FC6C0", "#3B7884", 0.0f, "#FFFFFF", 0.12f),
            K(18,   "#FFC48C", 1.35f, 22, -70, "#C9B6D2", "#E4C6BC", "#8A90A6", "#E39A7E", "#F6D8B6", "#7E9AA6", "#EBCFB8", "#A8BDB2", "#4A6A80", 0.0f, "#FFFFFF", 0.1f),
            K(20.5f,"#E7A0A8", 0.55f, 6,  -85, "#7E78A8", "#A88AA6", "#4E5878", "#4E4A82", "#D58C8E", "#3E4E6E", "#8A7E9E", "#6E8A98", "#2E4A62", 0.38f, "#8A7AAE", 0.05f),
            K(23,   "#9DB4E8", 0.35f, 35, 20,  "#3A4466", "#353E5C", "#1E2638", "#141B33", "#2C3556", "#1A2438", "#2A3450", "#2E5662", "#152C3C", 0.62f, "#5A6A9A", 0.0f),
            K(24,   "#9DB4E8", 0.35f, 35, 20,  "#3A4466", "#353E5C", "#1E2638", "#141B33", "#2C3556", "#1A2438", "#2A3450", "#2E5662", "#152C3C", 0.62f, "#5A6A9A", 0.0f),
        };

        void Awake() { if (kareler == null || kareler.Length < 2) kareler = Varsayilan(); if (volume && volume.profile) volume.profile.TryGet(out ca); }
        public void SaatAyarla(float s) => sabitSaat = s;

        void Update()
        {
            kayma += Time.deltaTime * (hiz - 1);
            var n = DateTime.Now.AddSeconds(kayma);
            Saat = sabitSaat >= 0 ? sabitSaat : (float)(n.TimeOfDay.TotalHours % 24);
            Uygula(Saat);
        }

        public void Uygula(float saat)
        {
            if (kareler == null || kareler.Length < 2) kareler = Varsayilan();
            int i = 0; while (i < kareler.Length - 2 && saat >= kareler[i + 1].saat) i++;
            var a = kareler[i]; var b = kareler[i + 1]; float t = Mathf.InverseLerp(a.saat, b.saat, saat); t = t * t * (3 - 2 * t);
            Color L(Color x, Color y) => Color.Lerp(x, y, t); float F(float x, float y) => Mathf.Lerp(x, y, t);
            if (gunes) { gunes.color = L(a.gunes, b.gunes); gunes.intensity = F(a.gunesGuc, b.gunesGuc); gunes.transform.rotation = Quaternion.Euler(F(a.yukseklik, b.yukseklik), Mathf.LerpAngle(a.yon, b.yon, t), 0); }
            RenderSettings.ambientSkyColor = L(a.ambUst, b.ambUst); RenderSettings.ambientEquatorColor = L(a.ambUfuk, b.ambUfuk); RenderSettings.ambientGroundColor = L(a.ambAlt, b.ambAlt);
            RenderSettings.fogColor = L(a.sis, b.sis);
            if (gok) { gok.SetColor("_Top", L(a.gokUst, b.gokUst)); gok.SetColor("_Horizon", L(a.gokUfuk, b.gokUfuk)); gok.SetColor("_Bottom", L(a.gokAlt, b.gokAlt)); }
            if (su) { su.SetColor("_Shallow", L(a.suSig, b.suSig)); su.SetColor("_Deep", L(a.suDerin, b.suDerin)); }
            Shader.SetGlobalFloat("_TolakGece", F(a.gece, b.gece)); Shader.SetGlobalColor("_TolakGeceRenk", L(a.geceRenk, b.geceRenk));
            if (ca != null) ca.postExposure.value = F(a.pozlama, b.pozlama);
        }
        public float GeceOrani => Shader.GetGlobalFloat("_TolakGece");
    }
}
