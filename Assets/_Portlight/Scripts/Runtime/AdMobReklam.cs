using System;
using GoogleMobileAds.Api;
using UnityEngine;

namespace Portlight
{
    /// AdMob ödüllü reklam (Google Mobile Ads 11.6). Bir reklam önceden yüklenir; gösterilip kapanınca yenisi yüklenir.
    /// Ödül yalnızca SDK ödül geri çağrısı geldiyse verilir (yarıda kapatılan reklam ödül vermez).
    /// Birim kimlikleri şimdilik Google test birimleri: Portlight AdMob uygulaması açılınca gerçekleriyle değişir (M4 adım 9).
    public class AdMobReklam : IReklamSaglayici
    {
#if UNITY_IOS
        const string Birim = "ca-app-pub-3940256099942544/1712485313";
#else
        const string Birim = "ca-app-pub-3940256099942544/5224354917";
#endif
        RewardedAd reklam; bool yukleniyor; int deneme;
        float sonrakiDeneme;
        public bool Hazir => reklam != null && reklam.CanShowAd();

        public void Baslat()
        {
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            MobileAds.Initialize(_ => Yukle());
        }

        /// Başarısız yüklemede üstel bekleme (2, 4, 8 ... en çok 64 sn); PortlightOyun her karede Adim çağırır.
        public void Adim() { if (reklam == null && !yukleniyor && sonrakiDeneme > 0 && Time.realtimeSinceStartup >= sonrakiDeneme) Yukle(); }

        void Yukle()
        {
            if (yukleniyor) return; yukleniyor = true; sonrakiDeneme = 0;
            RewardedAd.Load(Birim, new AdRequest(), (ad, hata) =>
            {
                yukleniyor = false;
                if (hata != null || ad == null)
                {
                    deneme++; sonrakiDeneme = Time.realtimeSinceStartup + Mathf.Min(64, Mathf.Pow(2, deneme));
                    Debug.LogWarning("Ödüllü reklam yüklenemedi: " + hata?.GetMessage()); return;
                }
                deneme = 0; reklam = ad;
            });
        }

        public void Goster(Action<bool> bitti)
        {
            if (!Hazir) { bitti?.Invoke(false); return; }
            var ad = reklam; reklam = null; bool kazandi = false;
            ad.OnAdFullScreenContentClosed += () => { ad.Destroy(); bitti?.Invoke(kazandi); Yukle(); };
            ad.OnAdFullScreenContentFailed += h => { Debug.LogWarning("Reklam gösterilemedi: " + h?.GetMessage()); ad.Destroy(); bitti?.Invoke(false); Yukle(); };
            ad.Show(_ => kazandi = true);
        }
    }
}
