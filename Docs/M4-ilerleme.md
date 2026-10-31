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
- [ ] 6. Haptik (iOS hafif titreşim: kasa, mükemmel kaldırma, franchise)
- [ ] 7. Play modu doğrulama + ekran görüntüleri; simülatör derlemesi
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
