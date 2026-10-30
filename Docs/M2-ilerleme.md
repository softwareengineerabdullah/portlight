# M2 ilerleme (Claude çalışma dosyası)

Kapsam (GDD §6.3, §6.4, §10): karar anları, mini etkileşimler, ilk 10 dakika (FTUE), İngilizce.
Kural: her adım bitince işaretle, commit + push et. Kullanım hakkı dolarsa saatlik zamanlayıcı "M2'ye devam" der; bu dosyadan kaldığın yerden devam et.

## Adımlar
- [x] 1. Dil sistemi (tr/en, cihaz diline göre; arayüz metinleri sözlükten)
- [x] 2. Olay sistemi (saf C# + test): VIP gemi (x3 değer, süreli, "öne al" kararı), soğutmalı kargo (süre içinde taşı → x2, gecikirse x0.5), fırtına (vinci sabitle kararı)
- [x] 3. Olay arayüzü: üstte olay kartı + seçim butonları; gemi/vinç üstünde görsel işaret
- [x] 4. Mini etkileşim: mükemmel kaldırma (vinçteki halka hizalanınca dokun → o gemi %20 hızlı), kasaya dünyada dokunma
- [x] 5. FTUE: ilk 10 dk adım adım ipucu + ok işaretçisi (kasa topla → darboğazı yükselt → VIP kararı → mükemmel kaldırma)
- [x] 6. Testler (EditMode olay mantığı) + Play modu doğrulama + simülatör ekran görüntüsü
- [~] 7. (Abdullah sabah telefonu bağlayacak; o zamana kadar M3'e geç) Cihaza kurulum (telefon bağlanınca): `xcrun devicectl device install app --device 70E12DE6-B467-53EB-8142-23CEE8E6B062 <Portlight.app>` (imzalı derleme: Unity Derleme.IosCihaz → xcodebuild generic/platform=iOS -allowProvisioningUpdates)

## Durum (31 Ekim 2026)
- 1-6 tamam: Dil.cs (tr/en), Olaylar.cs (VIP, soğutmalı, fırtına), olay kartı, mükemmel kaldırma, FTUE 0-5, 16/16 EditMode testi, Play modunda FTUE baştan sona doğrulandı (Assets/Ekran/m2_*.png).
- Açık: gemi etiketinin (★ VIP / ❄) konumu yalnızca cihazda doğrulanabilir (kamera çekimi için tuval modunu değiştirince kayıyor).
- 7 bekliyor: telefon USB'de görünmüyor (devicectl 'unavailable', system_profiler USB listesinde yok).

## Notlar
- Unity CLI: `export PATH="$HOME/.unity/bin:$PATH"`; `c(){ unity command --project-path ~/Desktop/Oyunlar/unity/portlight --caller plugin --skill unity-cli --format json "$@"; }`
- Play modu: `c editor set_auto_tick`, `c editor.playmode set_run_in_background`, sonra `c editor.playmode start`.
