# DeepSeek danışması (31 Ekim 2026, Chrome, Derin Düşünme)

Gönderilen: oyun özeti (`gamefactory/docs/Danisman-Brief-Portlight.md` içeriği) + 7 soru; ikinci turda 8 ekranlık görsel pano (`m4_ana`, `m5/*`). Not: 1 numaralı ana ekran görüntüsü M4'ten (eski "Biraz erken/geç" ve "(0s 42dk)" hataları o görüntüde duruyor, ikisi de düzeltildi).

## 1. tur: tasarım (özet)
- **Zayıf noktalar:** ilk oturumda sistem yükü; "idle" yerine mikro-yönetim hissi; meta çekirdekten büyük.
- **Eksikler:** koleksiyon/kodeks, haftalık sıralama, canlı etkinlik takvimi (haftalık etkinlik, sınırlı gemi), sandık açılışı gibi "bir tur daha" anları, yumuşak başarısızlık.
- **Sadeleştirme önerisi:** lansmanda 9 olay → 5, 32 kaptan → 16, 6 şehir → 3; ofis ve ihale tek arayüz; franchise ve ağaç tek ekran.
- **Pazarlık:** gizli tavan "sayı tahmini" gibi; tavanı aralık olarak göster, 3 turlu pazarlık; ihale canlı teklif savaşı.
- **Gelir:** "Liman İzni" abonelik olsun (günlük elmas, ×2 çevrimdışı, özel kaptan); elmas harcama yeri olarak çekiliş + kozmetik; ilk paket < 2 $; zorunlu reklam ve enerji yok.
- **Lansman öncesi:** ilk 8 dk, soft launch (TR/PH/BR, D1 > %40), reklam kreatifi A/B, ekonomi ve elmas denetimi, canlı içerik takvimi, düşük segment Android'de performans.

## 2. tur: görseller (puanlar)
| Ekran | Puan | En büyük sorun (DeepSeek) |
|---|---|---|
| 1 Ana ekran | 6,5 | arayüz dünyayla yarışıyor, ekranın yarısı arayüz |
| 2 İskeleler | 8 | kontrast düşük, odak noktası parlamıyor |
| 3 İskele kartı | 6 | form gibi; inşaat sadece yazı + çubuk |
| 4 Ofis pazarlığı | 4 | Excel tablosu gibi, müşterinin yüzü yok |
| 5 Rehber | 7 | balon alttaki alanı kaplıyor |
| 6 Fiyort | 7,5 | çok soğuk ve boğuk, gemi/liman zor okunuyor |
| 7 Fırtına | 7 | yağmur ince, "kontrast düşmüş" gibi duruyor |
| 8 Kaptan paneli | 6 | sıradan liste, büstler küçük ve dünyadan daha yumuşak |
- Stil genel olarak tutarlı; "ucuz" duran yerler: yeşil/sarı parlak düğmeler paletin dışında, büstlerin yumuşak hatları low-poly dünyaya uymuyor, dünya fazla durağan (mikro hareket yok).
- Mağaza ilk 3 görsel: mükemmel kaldırma anı (parlama), dolu ve renkli büyük liman, sandıktan efsane kaptan çıkışı. 15 sn video: kasa → fırtına/karar → pazarlık → geniş liman.

## Claude değerlendirmesi
**Katılıyorum, yapılacaklar (tasarım yönünü değiştirmeyen cila):**
1. Ofis pazarlığını oyunlaştır: müşteri büstü (kaptan büst sistemiyle), sabır azaldıkça ifade değişir; zam düğmeleri yerine kaydırıcı, tavan aralığı yeşil/kırmızı bölge olarak görünür (Gemini'nin önerisiyle de örtüşüyor).
2. Düğme renklerini palete çek: parlak yeşil → adaçayı, parlak sarı → okra (boğuk).
3. "Juice": kasada altın para uçuşu, mükemmel kaldırmada parlama + hafif sarsıntı, vinç/gemi mikro hareketleri, baca dumanı, deniz köpüğü.
4. Kaptan büstlerini düz yüzlü (faceted) yap ki dünyaya uysun; sandık açılış animasyonu (gacha anı) ve kaptan panelinde daha büyük portreler.
5. Fiyort suyu ve zeminini biraz aydınlat; fırtınaya şimşek, kabaran dalga, rıhtımda uyarı ışıkları.
6. Ana ekran: kart içi metinleri sadeleştir, darboğaz kartını büyüt/nabız, kasa dolunca daha görünür; dünyaya daha çok yer.
7. İskele kartı açıkken inşaatı dünyada göster (kart daha kısa; iskele iskeleti ilerlemeyle yükselir).

**Katılmıyorum / dikkat:**
- 4 yükseltme kartını tek karta indirmek: darboğaz seçimi oyunun kimliği; onun yerine "önerilen" vurgusu zaten var, güçlendirilebilir.
- İçeriği kısmak (6 şehir → 3, 32 kaptan → 16) Abdullah'ın "zengin içerik" isteğine ters; yalnızca lansman kapsamı olarak Abdullah karar verir.
- "Liman İzni" aboneliği ve fiyat değişikliği Abdullah'ın kararı (§9.2 fiyatları onaylı).

## 3. tur: uygulama spesifikasyonu (DeepSeek, özet)
- **Pazarlık ekranı:** üstte müşteri büstü (nefes döngüsü 2 sn), altında diyalog, bütçe çubuğu (sol uç taban, tavan yazılmaz), kaydırıcı + "Teklifin: X", sabır halkası, altta küçük "Reddet" + büyük "Teklif et". Yeşil bölge taban..+%30 (müşteri güler), sarı bölge tavana kadar (kaş çatılır 200 ms ease-out, gözler kısılır), tavanın üstü kırmızı. Karşı teklif: büst öne eğilir 150 ms ease-out-back, 300 ms bekleme. Kabul: baş sallama 150 ms, altın ışık halkası 0,5→1,2 ölçek / 400 ms, "+$X" yukarı süzülür 600 ms.
- **Juice (öncelik):** kasa (80 ms ölçek 1,15 ease-out-back + 3-4 altın parçacık 400 ms, hafif titreşim), mükemmel kaldırma (%5 terrakota flaş 100 ms + halka dalgası 200 ms, orta titreşim), yükseltme (düğme 50 ms içe, seviye yazısı yukarı kayıp yenisi aşağıdan gelir 200 ms ease-out-back, toz), gemi yanaşması (800 ms yavaşlama), yeni iskele (toz dağılır 600 ms, vinç açılır 1 sn, ışık süpürmesi 800 ms, güçlü titreşim), sandık (kapak 200 ms, ışık huzmesi 400 ms, kart döner 400 ms, nadirlik rengi), darboğaz değişimi (çerçeve geçişi 200 ms + nabız 1→1,05→1 400 ms), VIP varışı (altın parıltı 300 ms).
- **Fırtına (3 öğe):** gökyüzü koyu petrol + liman ışıkları sıcak yanar; %15 opaklıkta 15° eğik ince yağmur; koyu dalga çizgileri + rüzgârda sallanma.

**Claude kararları:** tavan ipucu = müşteri yüzü; kaşların çatıldığı eşik tavanın %90-100'ü arasında tohumlu rastgele (birebir okunamasın). Fırtınada ekran sarsıntısı yok. Kamera sarsıntısı yalnız mükemmel kaldırmada çok hafif.
