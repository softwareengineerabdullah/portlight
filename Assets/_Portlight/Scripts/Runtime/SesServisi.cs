using System;
using System.Collections.Generic;
using UnityEngine;

namespace Portlight
{
    /// Ses: efekt havuzu (perde ±%5, sık tekrarlayan sese aralık sınırı), şehre göre müzik (2 sn geçiş), ortam
    /// döngüleri (dalga hep, yağmur fırtınayla, vinç motoru boşaltırken), ara ara martı ve gök gürültüsü.
    /// Tüm sesler Tools/Ses/portlight_ses.py ile sentezlendi (dış kaynak yok). Ayar: 0 açık, 1 müzik kapalı, 2 kapalı.
    public class SesServisi : MonoBehaviour
    {
        [Serializable] public class Klip { public string ad; public AudioClip klip; }
        public List<Klip> efektler = new();
        public AudioClip[] muzikler = new AudioClip[6];
        public AudioClip dalga, yagmur, vinc;
        public static SesServisi Ornek { get; private set; }
        public const float MuzikSes = 0.42f, EfektSes = 0.9f;
        const string AYAR = "portlight.ses";
        public static int Ayar { get => PlayerPrefs.GetInt(AYAR, 0); set { PlayerPrefs.SetInt(AYAR, value); PlayerPrefs.Save(); Ornek?.AyarUygula(); } }

        readonly Dictionary<string, AudioClip> harita = new(); readonly Dictionary<string, float> son = new();
        AudioSource[] havuz; int sira; AudioSource muzikA, muzikB, dalgaK, yagmurK, vincK; int muzikSehir = -1; float muzikGecis;
        float martiT = 25, gokT = 12, dudukSon = -99;

        void Awake()
        {
            Ornek = this;
            foreach (var k in efektler) if (k.klip) harita[k.ad] = k.klip;
            if (!FindAnyObjectByType<AudioListener>()) Camera.main?.gameObject.AddComponent<AudioListener>();
            havuz = new AudioSource[8]; for (int i = 0; i < havuz.Length; i++) havuz[i] = Kaynak(false);
            muzikA = Kaynak(true); muzikB = Kaynak(true); dalgaK = Kaynak(true, dalga); yagmurK = Kaynak(true, yagmur); vincK = Kaynak(true, vinc);
            dalgaK.volume = 0.32f; dalgaK.Play(); yagmurK.volume = 0; yagmurK.Play(); vincK.volume = 0; vincK.Play();
            AyarUygula();
        }
        AudioSource Kaynak(bool dongu, AudioClip c = null) { var a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; a.loop = dongu; a.clip = c; a.spatialBlend = 0; return a; }
        void AyarUygula() { int a = Ayar; AudioListener.volume = a == 2 ? 0 : 1; muzikA.mute = muzikB.mute = a >= 1; }

        /// Efekt çal (aralik: aynı ses bu süreden sık çalmaz).
        public static void Cal(string ad, float ses = 1, float aralik = 0.05f) => Ornek?.CalIc(ad, ses, aralik);
        void CalIc(string ad, float ses, float aralik)
        {
            if (Ayar == 2 || !harita.TryGetValue(ad, out var c)) return;
            if (son.TryGetValue(ad, out var t) && Time.unscaledTime - t < aralik) return; son[ad] = Time.unscaledTime;
            var a = havuz[sira = (sira + 1) % havuz.Length]; a.pitch = 1 + UnityEngine.Random.Range(-0.05f, 0.05f); a.PlayOneShot(c, ses * EfektSes);
        }
        /// Gemi düdüğü: uzaktan, en az 14 sn arayla.
        public static void Duduk() { var o = Ornek; if (o == null || Time.unscaledTime - o.dudukSon < 14) return; o.dudukSon = Time.unscaledTime; Cal("duduk", 0.45f); }

        public void SehirMuzik(int sehir)
        {
            sehir = Mathf.Clamp(sehir, 0, muzikler.Length - 1); if (sehir == muzikSehir || !muzikler[sehir]) return; muzikSehir = sehir;
            (muzikA, muzikB) = (muzikB, muzikA); muzikA.clip = muzikler[sehir]; muzikA.volume = 0; muzikA.Play(); muzikGecis = 0;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            // müzik geçişi (2 sn)
            if (muzikGecis < 1) { muzikGecis = Mathf.Min(1, muzikGecis + dt / 2); muzikA.volume = MuzikSes * muzikGecis; muzikB.volume = MuzikSes * (1 - muzikGecis); if (muzikGecis >= 1) muzikB.Stop(); }
            var oyun = PortlightOyun.Ornek; if (!oyun) return;
            var hava = oyun.Hava; float firtina = hava ? hava.Firtina : 0;
            yagmurK.volume = Mathf.MoveTowards(yagmurK.volume, 0.5f * firtina, dt * 0.5f);
            dalgaK.volume = 0.32f + 0.18f * firtina;
            vincK.volume = Mathf.MoveTowards(vincK.volume, oyun.Sim.HerhangiBosaltiyor ? 0.12f : 0, dt * 0.4f);
            bool gece = oyun.gun && oyun.gun.GeceOrani > 0.3f;
            martiT -= dt; if (martiT <= 0) { martiT = UnityEngine.Random.Range(18f, 45f); if (!gece && firtina < 0.2f) Cal("marti", UnityEngine.Random.Range(0.25f, 0.45f)); }
            if (firtina > 0.6f) { gokT -= dt; if (gokT <= 0) { gokT = UnityEngine.Random.Range(9f, 22f); Cal("gok", 0.6f); } }
        }
    }
}
