using System.Collections.Generic;
using UnityEngine;

namespace Portlight
{
    /// Basit yerelleştirme: cihaz dili Türkçe ise tr, değilse en. Metin anahtarları kısa ve anlamlıdır.
    public static class Dil
    {
        public static bool Turkce = Application.systemLanguage == SystemLanguage.Turkish;
        static readonly Dictionary<string, (string tr, string en)> S = new()
        {
            ["birim.0"] = ("Rıhtım", "Berth"), ["birim.1"] = ("Vinç", "Crane"), ["birim.2"] = ("Saha", "Yard"), ["birim.3"] = ("Taşıma", "Haulage"),
            ["sinif.0"] = ("Feeder", "Feeder"), ["sinif.1"] = ("Panamax", "Panamax"), ["sinif.2"] = ("Post-Panamax", "Post-Panamax"), ["sinif.3"] = ("Mega", "Mega"),
            ["sn"] = ("/sn", "/s"), ["sv"] = ("Sv {0}", "Lv {0}"), ["darbogaz"] = ("DARBOĞAZ", "BOTTLENECK"),
            ["kasa.dolu"] = ("Kasa ${0} · Topla", "Register ${0} · Collect"), ["kasa.bos"] = ("Kasa boş", "Register empty"),
            ["etki.rihtim"] = ("gemi / {0} sn\n{1} konteyner", "ship / {0} s\n{1} containers"), ["etki.vinc"] = ("{0}/sn\n{1} vinç", "{0}/s\n{1} crane(s)"),
            ["etki.saha"] = ("{0}/{1} dolu\n+%{2} değer", "{0}/{1} full\n+{2}% value"), ["etki.tasima"] = ("{0}/sn\ntır akışı", "{0}/s\ntruck flow"),
            ["hosgeldin"] = ("Tekrar hoş geldin", "Welcome back"), ["yokken"] = ("Sen yokken ({0}s {1}dk) liman çalıştı", "Your port kept working ({0}h {1}m)"),
            ["kasaya.eklendi"] = ("Kasaya eklendi", "Added to the register"), ["harika"] = ("Harika", "Great"),
            // olaylar
            ["vip.baslik"] = ("VIP gemi bekliyor", "VIP ship waiting"), ["vip.metin"] = ("Öne alırsan yükü 3 kat değerli", "Dock it next for 3× cargo value"),
            ["vip.evet"] = ("Öne al", "Dock next"), ["vip.hayir"] = ("Geç", "Skip"), ["vip.bitti"] = ("VIP gemi boşaltıldı +${0}", "VIP ship unloaded +${0}"),
            ["sog.baslik"] = ("Soğutmalı kargo", "Reefer cargo"), ["sog.metin"] = ("{0} sn içinde boşalt: 2 kat değer", "Unload within {0} s: 2× value"),
            ["sog.evet"] = ("Kabul et", "Accept"), ["sog.hayir"] = ("Reddet", "Decline"), ["sog.basari"] = ("Soğutmalı kargo zamanında +${0}", "Reefer delivered on time +${0}"), ["sog.gec"] = ("Soğutmalı kargo gecikti", "Reefer cargo was late"),
            ["fir.baslik"] = ("Fırtına yaklaşıyor", "Storm incoming"), ["fir.metin"] = ("Vinçleri sabitle (yavaş ama güvenli) ya da riske gir", "Secure the cranes (slower but safe) or take the risk"),
            ["fir.evet"] = ("Sabitle", "Secure"), ["fir.hayir"] = ("Riske gir", "Risk it"), ["fir.durdu"] = ("Rüzgâr vinçleri durdurdu", "Wind stopped the cranes"), ["fir.atlatildi"] = ("Fırtına atlatıldı", "Storm passed"),
            ["kaldir"] = ("Kaldır!", "Lift!"), ["kaldir.mukemmel"] = ("Mükemmel kaldırma! +%20 hız", "Perfect lift! +20% speed"), ["kaldir.kacti"] = ("Biraz erken/geç", "A little off"),
            // ilk 10 dakika
            ["ftue.0"] = ("Liman açıldı! Gemi yanaşıyor, vinç konteynerleri indiriyor.", "Your port is open! A ship is docking and the crane is unloading."),
            ["ftue.1"] = ("Kasada para birikti. Dokun ve topla.", "Money is piling up in the register. Tap to collect."),
            ["ftue.2"] = ("Darboğazı yükselt: en yavaş halka limanın hızını belirler.", "Upgrade the bottleneck: the slowest link sets your port's speed."),
            ["ftue.3"] = ("İşaret yeşil alandayken dokun: mükemmel kaldırma.", "Tap when the marker is in the green: perfect lift."),
            ["ftue.4"] = ("VIP gemi geldi! Öne alırsan 3 kat kazanırsın.", "A VIP ship arrived! Dock it next to earn 3×."),
            ["ftue.5"] = ("Harika! Darboğazları çöz, limanını büyüt.", "Great! Keep solving bottlenecks and grow your port."),
            // meta (M3)
            ["liman"] = ("Liman", "Port"), ["kapat"] = ("Kapat", "Close"), ["elmas"] = ("elmas", "gems"),
            ["sekme.0"] = ("Görevler", "Tasks"), ["sekme.1"] = ("Başarımlar", "Goals"), ["sekme.2"] = ("Kaptanlar", "Captains"), ["sekme.3"] = ("Franchise", "Franchise"),
            ["sv.kisa"] = ("Liman Sv {0}", "Port Lv {0}"), ["sv.odul"] = ("Liman Sv {0}: +10 elmas", "Port Lv {0}: +10 gems"),
            ["giris.seri"] = ("Giriş serisi · gün {0}/{1}", "Login streak · day {0}/{1}"), ["giris.eniyi"] = ("en iyi {0} gün", "best {0} days"),
            ["giris.baslik"] = ("Giriş ödülü · gün {0}", "Daily reward · day {0}"), ["giris.elmas"] = ("+{0} elmas", "+{0} gems"),
            ["giris.kaptan"] = ("Kaptan geldi: {0}", "Captain joined: {0}"), ["giris.kirildi"] = ("Seri bozuldu, yeniden başladı", "Streak broken, starting over"),
            ["gunluk"] = ("Günlük görevler", "Daily tasks"), ["haftalik"] = ("Haftalık sözleşmeler", "Weekly contracts"),
            ["gorev.0"] = ("{0} konteyner taşı", "Move {0} containers"), ["gorev.1"] = ("{0} yükseltme yap", "Make {0} upgrades"), ["gorev.2"] = ("Kasayı {0} kez topla", "Collect the register {0} times"),
            ["gorev.3"] = ("{0} mükemmel kaldırma", "{0} perfect lifts"), ["gorev.4"] = ("{0} VIP gemi boşalt", "Unload {0} VIP ships"), ["gorev.5"] = ("{0} soğutmalı kargoyu zamanında teslim et", "Deliver {0} reefer cargo on time"),
            ["gorev.6"] = ("${0} kazan", "Earn ${0}"), ["alindi"] = ("Alındı", "Claimed"), ["bonus"] = ("Üçünü de tamamla", "Finish all three"), ["tamamlandi"] = ("Tamamlandı", "Complete"),
            ["bas.ad.0"] = ("Yük Ustası", "Cargo Master"), ["bas.ad.1"] = ("Yükseltici", "Builder"), ["bas.ad.2"] = ("VIP Ağırlayan", "VIP Host"), ["bas.ad.3"] = ("Kusursuz Vinç", "Flawless Crane"),
            ["bas.ad.4"] = ("Liman Tüccarı", "Port Trader"), ["bas.ad.5"] = ("Kaptan Koleksiyoncusu", "Captain Collector"), ["bas.ad.6"] = ("Büyüyen Liman", "Growing Port"), ["bas.ad.7"] = ("Sadık Kaptan", "Loyal Captain"),
            ["bas.0"] = ("{0} konteyner taşı", "Move {0} containers"), ["bas.1"] = ("{0} yükseltme yap", "Make {0} upgrades"), ["bas.2"] = ("{0} VIP gemi boşalt", "Unload {0} VIP ships"), ["bas.3"] = ("{0} mükemmel kaldırma", "{0} perfect lifts"),
            ["bas.4"] = ("{0} kez franchise yap", "Franchise {0} times"), ["bas.5"] = ("{0} kaptan topla", "Collect {0} captains"), ["bas.6"] = ("Liman Sv {0}'a ulaş", "Reach Port Lv {0}"), ["bas.7"] = ("{0} günlük giriş serisi", "{0}-day login streak"),
            ["rol.0"] = ("Filo kaptanı · Rıhtım", "Fleet captain · Berth"), ["rol.1"] = ("Vinç operatörü · Vinç", "Crane operator · Crane"), ["rol.2"] = ("Saha şefi · Saha", "Yard chief · Yard"),
            ["rol.3"] = ("Taşıma şefi · Taşıma", "Haulage chief · Haulage"), ["rol.4"] = ("Liman müdürü · Tüm liman", "Harbor master · Whole port"),
            ["oto.0"] = ("VIP gemiyi kendisi öne alır", "Docks VIP ships for you"), ["oto.1"] = ("%70 başarıyla kendisi kaldırır", "Lifts for you (70% perfect)"), ["oto.2"] = ("", ""), ["oto.3"] = ("", ""), ["oto.4"] = ("Kasayı kendisi toplar", "Collects the register"),
            ["bonus.0"] = ("+%{0} hız", "+{0}% speed"), ["bonus.1"] = ("+%{0} konteyner değeri", "+{0}% container value"), ["bonus.2"] = ("+%{0} VIP değeri ve sıklığı", "+{0}% VIP value and frequency"),
            ["bonus.3"] = ("+%{0} soğutmalı kargo değeri", "+{0}% reefer value"), ["bonus.4"] = ("+%{0} kasa kapasitesi", "+{0}% register capacity"), ["bonus.5"] = ("+{0} sa çevrimdışı süre", "+{0} h offline time"),
            ["nadir.0"] = ("Ortak", "Common"), ["nadir.1"] = ("Nadir", "Rare"), ["nadir.2"] = ("Epik", "Epic"), ["nadir.3"] = ("Efsane", "Legendary"),
            ["kap.yok"] = ("Bu göreve atanacak kaptanın yok", "No captain for this post yet"), ["kap.bos"] = ("Boş görev yeri", "Empty post"), ["ata"] = ("Ata", "Assign"), ["degistir"] = ("Değiştir", "Swap"),
            ["kap.yeni"] = ("Yeni kaptan: {0}", "New captain: {0}"), ["kap.kopya"] = ("{0} kopyası · Sv {1}", "{0} copy · Lv {1}"), ["kap.ilk"] = ("İlk kaptanın geldi: {0}", "Your first captain: {0}"),
            ["sandik"] = ("Kaptan Sandığı", "Captain Chest"), ["sandik.ac"] = ("Aç · {0} elmas", "Open · {0} gems"), ["koleksiyon"] = ("Koleksiyon {0}/{1}", "Collection {0}/{1}"),
            ["sandik.olas"] = ("Olasılık: Ortak %{0} · Nadir %{1} · Epik %{2} · Efsane %{3}", "Odds: Common {0}% · Rare {1}% · Epic {2}% · Legendary {3}%"),
            ["sinerji"] = ("Sinerji: {0} + {1} (+%{2} değer)", "Synergy: {0} + {1} (+{2}% value)"),
            ["sehir.0"] = ("Ege Koyu", "Aegean Cove"), ["sehir.1"] = ("Kuzey Fiyordu", "Northern Fjord"), ["fr.sehir"] = ("Şehir: {0}", "City: {0}"),
            ["fr.kazanc"] = ("Limanı satarsan +{0}★ kazanırsın", "Sell the port for +{0}★"), ["fr.kapali"] = ("Franchise Liman Sv {0}'da açılır", "Franchise unlocks at Port Lv {0}"),
            ["fr.sat"] = ("Sat → {0}", "Sell → {0}"), ["fr.tekrar"] = ("Sat → {0} (yeniden)", "Sell → {0} (again)"), ["fr.emin"] = ("Emin misin? Tekrar dokun", "Sure? Tap again"),
            ["fr.acik"] = ("Franchise açıldı!", "Franchise unlocked!"), ["fr.tamam"] = ("Liman satıldı: +{0}★", "Port sold: +{0}★"),
            ["yildiz.durum"] = ("★ {0} harcanabilir · gelir ×{1}", "★ {0} to spend · income ×{1}"), ["agac"] = ("Kalıcı Ağaç", "Legacy Tree"),
            ["dal.0"] = ("Gelir", "Income"), ["dal.1"] = ("Hız", "Speed"), ["dal.2"] = ("Çevrimdışı", "Offline"), ["dal.3"] = ("Kasa", "Register"), ["dal.4"] = ("Gemi şansı", "Ship luck"), ["dal.5"] = ("Başlangıç sermayesi", "Head start"), ["dal.6"] = ("Kaptan şansı", "Captain luck"),
            ["dal.etki.0"] = ("Kademe başına +%5 gelir", "+5% income per rank"), ["dal.etki.1"] = ("Kademe başına +%3 tüm birim hızı", "+3% unit speed per rank"), ["dal.etki.2"] = ("+30 dk çevrimdışı süre, +%2 oran", "+30 min offline time, +2% rate"),
            ["dal.etki.3"] = ("+%15 kasa kapasitesi", "+15% register capacity"), ["dal.etki.4"] = ("+%8 VIP gemi sıklığı", "+8% VIP ship frequency"), ["dal.etki.5"] = ("Franchise sonrası daha çok başlangıç parası", "More starting money after a franchise"), ["dal.etki.6"] = ("Sandıkta Epik/Efsane şansı artar", "Better Epic/Legendary odds in chests"),
            ["vip.oto"] = ("Filo kaptanı VIP gemiyi öne aldı", "Fleet captain docked the VIP ship"),
            ["sis.baslik"] = ("Sis çöktü", "Fog rolls in"), ["sis.metin"] = ("Feneri yak (${0}) ya da gemiler 60 sn seyrek gelsin", "Light the beacon (${0}) or ships arrive slower for 60 s"),
            ["sis.evet"] = ("Feneri yak", "Light it"), ["sis.hayir"] = ("Bekle", "Wait"), ["sis.fener"] = ("Fener yandı, gemiler yolunu buluyor", "Beacon lit, ships find their way"), ["sis.dagildi"] = ("Sis dağıldı", "The fog lifted"),
        };
        public static string T(string anahtar, params object[] a)
        {
            if (!S.TryGetValue(anahtar, out var m)) return anahtar;
            var s = Turkce ? m.tr : m.en; return a.Length > 0 ? string.Format(s, a) : s;
        }
    }
}
