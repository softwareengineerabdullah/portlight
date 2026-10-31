# M4 ilerleme (Claude çalışma dosyası)

Kapsam (GDD §9, §7.7, §16): ödüllü reklam, IAP, sezon, ses/müzik, haptik, şehir 3-4.
Kabul ölçütü: IAP test alımları, reklam akışı, bellek/ısı testi.
Kural: her adım bitince işaretle, commit + push et. Görsel/ses tasarımı gerektiren yerde dur (kozmetik görünümleri, şehir 3-4, müzik): "Abdullah'ın kararı bekleniyor" yaz, tasarımsız işe devam et.

## Adımlar
- [x] 1. Monetizasyon mantığı (saf C# + test): 6 ödüllü reklam yeri ve sınırları (§9.1), Liman İzni (reklamsız bonus + kalıcı ×1,5), geçici gelir çarpanı (yatırımcı ×2, hoş geldin paketi ×2), hava raporu koruması
- [x] 2. Mağaza kataloğu + ödül verme (saf C#): §9.2 ürünleri, kimlikler `com.tolakstudio.portlight.<id>`, tek seferlik ürünler, süreli teklifler (hoş geldin 48 sa, şehir paketi 24 sa)
- [x] 3. Sezon (28 gün, 30 kademe, ücretsiz + premium şerit): XP görevlerden, ödül tablosu, ücretsiz oyuncu tüm ücretsiz şeridi bitirebilir
- [x] 4. Arayüz: reklam düğmeleri (çevrimdışı ×2, yatırımcı, VIP anında, hava raporu, seri koruma, ücretsiz sandık), Mağaza ve Sezon sekmeleri
- [~] 5. SDK: Unity IAP (com.unity.purchasing) + AdMob Unity eklentisi, test kimlikleriyle; sağlayıcı arayüzü (editörde sahte sağlayıcı)
- [x] 6. Haptik (iOS hafif titreşim: kasa, mükemmel kaldırma, franchise)
- [~] 7. Play modu doğrulama + ekran görüntüleri tamam; imzalı cihaz derlemesi tamam (`Builds/Cihaz/Portlight.app`), telefonda deneme bekliyor
- [ ] 8. (KARAR) Kozmetik görünümleri (gemi boyası, fener, martı), ses/müzik, şehir 3-4 görünümü
- [ ] 9. (ABDULLAH) AdMob'da Portlight uygulaması + ödüllü reklam birimi; App Store Connect'te IAP ürünleri

## Durum
- Başladı: 31 Ekim 2026 öğlen. Telefon hâlâ bağlı değil (M2 adım 7 bekliyor).
- 1-3 tamam: `Monetizasyon.cs` (MonetizeServisi: reklam hakları/sınırları, mağaza ürünleri ve ödülleri, sezon), `MagazaVerisi` kayıtta (`LimanVerisi.magaza`, eski kayıt göç eder). 48/48 EditMode testi (13 yeni).
- Sezon: 1 Kasım 2026'da başlar (unix gün 20758), 28 gün, kademe 450 XP. Simülasyonda her gün tüm görevleri yapan oyuncu ücretsiz şeridi 28. günde bitiriyor (sınırda; gerekirse kademe XP'si 400'e iner). Ücretsiz şerit ~460 elmas + 5 kaptan.
- Fiyatlar §9.2'den; elmas paketlerinin ara fiyatları (350→99,99, 850→199,99, 1900→399,99) taslak, mağaza fiyat kademesiyle kesinleşir.
- 4 tamam: panel 6 sekme (Sezon, Mağaza eklendi), Yatırımcı düğmesi (üst şerit altında, ×2 süre sayacı), çevrimdışı ×2, olay kartında "Hemen yanaştır" / "Hava raporu", seri kurtarma (Görevler), günün ücretsiz sandığı (Kaptan). Liman İzni varsa "▶" işareti kalkar, ödül reklamsız verilir. Ekran görüntüleri `Docs/m4/`.
- 5 başladı: `Saglayicilar.cs` (IReklamSaglayici, IMagazaSaglayici + editör için sahte sağlayıcılar). Sıradaki: Unity IAP ve AdMob eklentisini kurup gerçek sağlayıcıları yazmak (cihazda `#if UNITY_IOS && !UNITY_EDITOR`).
- Not: mağaza yerel fiyatı "₺" içerebilir; Manrope'ta ₺ glifi cihazda kontrol edilecek.
- 5 (IAP) tamam: Unity IAP 5.4.4 kuruldu, `UnityIapMagaza.cs` (iki adımlı akış, geri yükleme, yerel fiyat). İçerik verilip kaydedildikten sonra onaylanır; aynı işlem kimliği ikinci kez verilmez (`MagazaVerisi.islemler`). Cihazda gerçek mağaza, editörde sahte sağlayıcı. 49/49 test.
- 5 (AdMob) **Abdullah'ın onayı bekleniyor:** Google Mobile Ads Unity eklentisi (OpenUPM `com.google.ads.mobile` 11.6.0, 13 Ekim 2026) için `Packages/manifest.json`'a OpenUPM kaydı eklemek gerekiyor; otomatik izin sistemi üçüncü taraf paket kaydını reddetti. Onay gelirse: kaydı ekle (`scopes: ["com.google.ads.mobile"]`), paketi kur, `AdMobReklam : IReklamSaglayici` yaz (RewardedAd.Load / Show, test birimi `ca-app-pub-3940256099942544/1712485313`, iOS test uygulama kimliği `ca-app-pub-3940256099942544~1458002511`), iOS derlemesi CocoaPods ister (`pod` 1.16.2 kurulu). O zamana kadar reklam yerleri sahte sağlayıcıyla (anında ödül) çalışır; mağaza sürümünde bu kabul edilemez.
- 6 tamam: `Haptik.cs` + `Assets/Plugins/iOS/PortlightHaptik.mm` (UIImpactFeedbackGenerator; Android kısa titreşim). Kasa/yükseltme hafif, mükemmel kaldırma orta, karar sert, franchise/sandık/satın alma başarı. Panel başlığında "Titreşim açık/kapalı".
- 7: `Derleme.IosCihaz()` + `xcodebuild ... -allowProvisioningUpdates` → BUILD SUCCEEDED; iOS'a özel kod (IAP, haptik) derlenip bağlandı. Kurulum: `xcrun devicectl device install app --device 70E12DE6-B467-53EB-8142-23CEE8E6B062 ~/Desktop/Oyunlar/unity/portlight/Builds/Cihaz/Portlight.app`
