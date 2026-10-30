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
        };
        public static string T(string anahtar, params object[] a)
        {
            if (!S.TryGetValue(anahtar, out var m)) return anahtar;
            var s = Turkce ? m.tr : m.en; return a.Length > 0 ? string.Format(s, a) : s;
        }
    }
}
