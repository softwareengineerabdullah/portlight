using System.Runtime.InteropServices;
using UnityEngine;

namespace Portlight
{
    /// Hafif dokunsal geri bildirim: kasa toplama ve yükseltme (hafif), mükemmel kaldırma (orta), karar (sert), franchise/sandık (başarı).
    /// iOS: UIImpactFeedbackGenerator (Plugins/iOS/PortlightHaptik.mm). Android: kısa, düşük genlikli titreşim. Editörde sessiz.
    public static class Haptik
    {
        public enum Tur { Hafif = 0, Orta = 1, Sert = 2, Basari = 3 }
        const string Anahtar = "portlight.haptik";
        public static bool Acik { get => PlayerPrefs.GetInt(Anahtar, 1) == 1; set { PlayerPrefs.SetInt(Anahtar, value ? 1 : 0); PlayerPrefs.Save(); } }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void PortlightHaptik(int tur);
#endif
        public static void Oynat(Tur t)
        {
            if (!Acik) return;
#if UNITY_IOS && !UNITY_EDITOR
            PortlightHaptik((int)t);
#elif UNITY_ANDROID && !UNITY_EDITOR
            Android((int)t);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject titresim;
        static void Android(int t)
        {
            try
            {
                if (titresim == null)
                {
                    using var oyuncu = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var etkinlik = oyuncu.GetStatic<AndroidJavaObject>("currentActivity");
                    titresim = etkinlik.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
                long ms = t == 3 ? 40 : t == 2 ? 25 : t == 1 ? 18 : 10; int genlik = t == 0 ? 60 : t == 1 ? 120 : 180;
                using var efekt = new AndroidJavaClass("android.os.VibrationEffect").CallStatic<AndroidJavaObject>("createOneShot", ms, genlik);
                titresim.Call("vibrate", efekt);
            }
            catch { /* titreşim desteklenmiyor */ }
        }
#endif
    }
}
