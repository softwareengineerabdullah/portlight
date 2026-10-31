# M5 tasarımı: iskele kartı, ofis ve müşteriler, ihale, 6 şehir, konuşan rehber

Abdullah'ın 31 Ekim 2026 gecesi istekleri + Gemini danışması (`gamefactory/assets/danis/gunluk.md`) süzülerek. Elenenler: "kaçak/riskli ithalatçı" müşteri ve sendika/grev (oyunun sakin premium tonuna uymuyor). Gerçek şehir adı yok (GDD §7.1).

## 1. İskele geliştirme kartı
İskeleye (rıhtım + önlük) dokununca alttan kart açılır. Her iskelenin üç dalı var, her dal Sv 1-3:
| Dal | Etki | Görsel |
|---|---|---|
| Vinç rayı | iskelenin boşaltma payı ×1 / ×1,5 / ×2 | iskelede 1-3 vinç |
| Palamar botu | yanaşma + ayrılma süresi ×1 / ×0,8 / ×0,6 | iskelede römorkör |
| Doğrudan yükleme | boşaltılanın %0 / 15 / 30'u sahaya uğramadan kasaya | önlükte bant/tır kuyruğu |
- **İnşaat süreli:** yeni iskele ve her dal yükseltmesi bir süre alır (30 sn, 2 dk, 10 dk, 30 dk, 1 sa, 2 sa; seviye ve iskele sırasıyla artar). Yükseltme sürerken iskele eski seviyesiyle çalışır; yeni iskele inşaat bitene kadar çalışmaz.
- **Hızlandırma:** elmasla hemen bitir (her başlayan 10 dk için 3 💎, en az 1 💎) ya da ödüllü reklam (kalan süreden 30 dk düşer, günde 6 reklam). Liman İzni sahibi reklamsız alır.
- Aynı anda en fazla 1 inşaat (sonra 2. inşaat ekibi mağazada/ağaçta).

## 2. Liman ofisi ve müşteriler
- Ofis Liman Sv 4'te açılır (kurulum ücreti + 1 dk inşaat). Ofis Sv 1-10 yükseltilir (para + süre).
- **Müşteri kapısı:** her 4-8 dk'da bir müşteri gelir, en fazla `1 + Ofis Sv/4` bekleyen müşteri. Bekleyen müşteri 10 dk sonra gider.
- **Teklif:** "N konteyner, T dk içinde, ödeme P". Taban P = N × konteyner değeri × 1,4. N = verim × T × (0,4-0,7).
- **Müşteri tipleri:** Yerel tüccar (küçük, sabır 3, tolerans %15-25), Lojistik firması (büyük, sabır 2, tolerans %5-12), Acil tıbbi malzeme (orta, kısa süre, sabır 1, tolerans %40-60), Fabrika (orta, ilişkiyle tolerans artar).
- **Pazarlık:** oyuncu zam ister (+%0/10/20/30/50). Müşterinin gizli tavanı = taban × (1 + tolerans + ilişki×0,002 + ofisSv×0,01). Zam ≤ tavan → kabul. Aşarsa sabır −1; tavanın üstündeyse müşteri **karşı teklif** verir (istenen ile tavanın ortası, tavanı geçmez). Sabır 0 → müşteri gider. Rastgelelik teklif anında tohumlanır (oyunu kapatıp açmak değiştirmez).
- **Sözleşme:** kabul edilince taşınan konteynerler sayılır (çevrimdışı da işler). Süresinde biterse ödeme kasaya + ilişki +5; bitmezse ödeme yok, ilişki −10.

## 3. İhale (devlet ve büyük şirketler)
- **Açılma:** Liman Sv 12 + Ofis Sv 3, sonra **İhale masası** bir kez parayla açılır. Rehber bunu oyunun başında söyler, seviye gelince nasıl açılacağını gösterir.
- Günde 2-3 ihale ilanı (her 3 saatte bir, en fazla 2 açık ilan). İlan: büyük hacim (verim × 2-4 sa × 0,5), süre 4-8 sa gerçek zaman, **teminat** = ödülün %10'u.
- **Teklif:** oyuncu indirim seçer (%0/10/20/30). Puan = hız×0,35 + indirim×0,35 + itibar×0,30. Üç rakip firmanın puanı ilan anında tohumlanır (35-85). En yüksek puan kazanır; sonuç 10 sn "değerlendirme" sonrası.
- Kazanınca sözleşme başlar. Süresinde teslim: teminat + ödül + itibar +8. Teslim edilemezse teminat yanar, itibar −15 ve 6 saat VIP gemi gelmez.
- Kaybedince teminat geri.

## 4. Şehirler (6 oynanabilir + 4 "Yakında")
| # | Şehir | Değer / maliyet | Açma (★ toplam + lisans) | Özel mekanik |
|---|---|---|---|---|
| 1 | Ege Koyu | ×1 / ×1 | — | temel zincir |
| 2 | Kuzey Fiyordu | ×60 / ×120 | 0★ + lisans | soğutmalı kargo, sis, buz |
| 3 | Mercan Adası | ×3,6K / ×7,2K | 25★ + lisans | tehlikeli kargo, sık fırtına |
| 4 | Çöl Limanı | ×216K / ×432K | 60★ + lisans | gece vardiyası: geceleri VIP ×3, değer +%20 |
| 5 | Kanal Şehri | ×13M / ×26M | 120★ + lisans | gelgit: gemi sıklığı 10 dk'lık dalgada ×0,6-×1,4; sık gümrük |
| 6 | Teras Kıyısı | ×780M / ×1,6B | 200★ + lisans | aktarma: gemiden gemiye aktarma, iskele başına +%25 arz |
| — | Kutup Üssü, Gelecek Limanı, Nehir Ağzı, Antik Liman | | Yakında | |
- **Lisans:** bir sonraki şehre ilk kez geçerken o anki şehirde ödenen para (franchise anında). Fiyat, bulunduğun şehrin Sv 30 ekonomisine göre ölçeklenir. Açılmış şehre tekrar gitmek ücretsiz.
- **Harita:** Franchise sekmesi şehir haritasına dönüşür (10 durak, kilitli olanlarda koşul, "Yakında" olanlar soluk).
- Şehir 3-6'nın **görünümü Abdullah onayı bekliyor**; onaya kadar şehir 1 görünümünde oynanır.

## 5. Konuşan rehber
- Ekranın altında konuşma balonu, solda kaptan portresi (Kaptan Orhan Pusula, Efsane). Dokununca sonraki cümle.
- İlk 10 dakika (mevcut FTUE adımları) + kilometre taşları: ikinci iskele açıldı, iskele kartı, ofis açıldı, ilk müşteri ve pazarlık, "ihale Liman Sv 12'de açılır" (Sv 6'da), ihale masası açılabilir, ilk ihale, franchise ve harita, yeni şehir.
- Her konuşma bir kez gösterilir (kayıtta tutulur).

## 6. Sonraya (M6 adayları)
Terk edilmiş konteyner müzayedesi, kaptan keşif seferleri (GDD §7.5), haftalık küresel olaylar ("Kanal tıkandı: gemiler gecikir, navlun +%40"), sakin liman (lo-fi) modu.
