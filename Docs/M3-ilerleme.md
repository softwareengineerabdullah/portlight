# M3 ilerleme (Claude çalışma dosyası)

Kapsam (GDD §7, §8, §16): kaptanlar, franchise + Liman Yıldızı (★) + Kalıcı Ağaç, görevler, başarımlar, giriş serisi, şehir 2 (Kuzey fiyordu).
Kabul ölçütü: 7 günlük simülasyon tempo tablosuna uyar (§8.3: 1. gün Panamax + ilk kaptan, 1. hafta ilk franchise).
Kural: her adım bitince işaretle, commit + push et. Kullanım hakkı dolarsa zamanlayıcı devam ettirir; bu dosyadan kaldığın yerden devam et.
Görsel kural (Abdullah, 31 Ekim gecesi): yeni görsel tasarım (şehir 2 görünümü, kaptan portreleri, yeni model seti) gerektiren yerde dur, görseli `Docs/` altına kaydet, "Abdullah'ın kararı bekleniyor" yaz, tasarımsız işe devam et.

## Adımlar
- [x] 1. Meta veri modeli + kayıt göçü (`LimanVerisi.meta`, sürüm 2, eski kayıt bozulmadan açılır) ve hesaplanan çarpanlar (`Carpan`)
- [x] 2. Liman Seviyesi + franchise + ★ (kalıcı çarpan, harcanabilir ★) + şehir çarpanları (şehir 1-2 verisi)
- [x] 3. Kalıcı Ağaç (7 dal, artan maliyet)
- [x] 4. Kaptanlar: 32 kaptan, 4 nadirlik, 5 görev yeri, pasif bonus + otomatikleştirme (vinç %70 mükemmel kaldırma, müdür kasayı toplar, rıhtım VIP'yi kabul eder), sinerjiler, kopya → seviye, Kaptan Sandığı (elmas, açık olasılıklar)
- [x] 5. Görevler (günlük 3 + bonus, haftalık 3 sözleşme), başarımlar (8 zincir, 35 kademe), giriş serisi (28 gün)
- [x] 6. Şehir 2 mekanikleri: sık soğutmalı kargo + sis olayı (karar: feneri yak / bekle)
- [x] 7. EditMode testleri (meta mantığı) + 7 günlük denge simülasyonu (dotnet konsol, oyuncu profili) → tempo tablosu
- [x] 8. Arayüz: üst şeritte elmas/★/Liman Sv çubuğu; "Liman" paneli (Görevler, Kaptanlar, Franchise + Ağaç), giriş ödülü penceresi
- [~] 9. Play modu doğrulama + ekran görüntüleri (`Docs/m3/`, 1170×2532) tamam; simülatör/cihaz derlemesi telefonla birlikte
- [ ] 10. (GÖRSEL, Abdullah kararı) Kaptan portre stili ve şehir 2 (fiyort) görünümü: öneri görselleri `Docs/m3/` altına

## Durum (31 Ekim 2026)
- 1-8 tamam. 35/35 EditMode testi geçiyor (16 M1-M2 + 19 meta). Play modunda konsol hatasız; panel 4 sekme, giriş ve çevrimdışı pencereleri çekildi (`Docs/m3/`).
- Çevrimdışı penceresindeki tutar başlığın üstüne biniyordu (M2'den kalma), düzeltildi.
- **Denge simülasyonu** (`cd Tools/DengeSim && dotnet run -c Release -- 30`, günde 4 oturum × 8 dk, en iyi oranlı yükseltme, %50 kaldırma):
  | Hedef (GDD §8.3) | Sonuç |
  |---|---|
  | İlk oturum: ilk kaptan | 1. oturum (Liman Sv 3, vinç operatörü) |
  | 1. gün: Panamax | 1. oturum (çekirdek ekonomi hızlı, sorun değil) |
  | 1. hafta: ilk franchise | 5,8. gün (+10★) |
  | 1. ay: şehir 3 | şehir 2 franchise 15,8. gün → şehir 3 eklenince tutar |
- Bulgu: çekirdek ekonomi logaritmik (maliyet ×1,17/sv üstel), bu yüzden şehir/★ çarpanları süreyi az etkiler; şehrin hedef süresi Liman Sv XP eşiğiyle (`MetaServisi.FranchiseXp`) ayarlanıyor. Liman Sv eğrisi üslü (1. gün Sv 21, sonra yavaş: 25→29 arası 3 gün). Ara hedefi günlük görevler ve kaptanlar taşıyor; M4'te sezon ile güçlenecek.
- Elmas: ~ayda 1,5 sandık (500 elmas) + başarımlar. Kalıcı Ağaç ★ ile hâlâ çok uzun (şehir 3-4 gelince yeniden simüle et, hedef ~9 ay).
- **Abdullah'ın kararı bekleniyor (adım 10):** kaptan portre stili (şu an nadirlik renginde monogram daire) ve şehir 2 Kuzey Fiyordu görünümü. Şehir 2 oynanış olarak hazır (×60 değer, sık soğutmalı, sis), sahne şimdilik şehir 1 görünümünü kullanıyor.

## Notlar
- Unity CLI: `export PATH="$HOME/.unity/bin:$PATH"`; `c(){ unity command --project-path ~/Desktop/Oyunlar/unity/portlight --caller plugin --skill unity-cli --format json "$@"; }`
- Saf C# dosyaları (Ekonomi, Olaylar, Meta) Unity dışında `dotnet` ile de derlenir: denge simülasyonu `Tools/DengeSim/`.
- Testler (açık editörde): `unity command --project-path ~/Desktop/Oyunlar/unity/portlight --caller plugin --skill unity-cli --timeout 300 test run --mode EditMode` (`unity test` editör açıkken çalışmaz).
- Dikey ekran görüntüsü (1170×2532, UI dahil): Play modunda `script eval` ile `Tools/ekran-cek.cs.txt` (içindeki DOSYA yerine hedef yol).

- **Adım 10 seçenekleri hazır (31 Ekim 2026 akşam):** Fiyort görünümü `Docs/m3/fiyort/fiyort-secenekleri.png` (F1 sabah sisi, F2 berrak öğle, F3 kutup akşamı; menü Portlight > Fiyort Seçenekleri, kod `HedefEkran.Fiyort.cs`). Kaptan portresi `Docs/m3/kaptan/kaptan-portre-secenekleri.png` (A rafine monogram, B düz siluet, C 3D büst; büst sahnesi `KaptanPortre.cs`). Abdullah seçecek.
