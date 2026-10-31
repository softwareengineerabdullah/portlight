using System;

namespace Portlight
{
    /// Karar anları (GDD §6.3): VIP gemi, soğutmalı kargo, fırtına, sis (şehir 2), gemi gecikmesi, gümrük denetimi,
    /// acele sipariş, buzlanma (şehir 2). Saf C#; LimanSim'e bağlanır.
    /// Olay teklif edilir → oyuncu seçer (ya da süre dolar) → etkisi simülasyona işlenir.
    public class OlayYoneticisi
    {
        public enum Tur { Yok, Vip, Sogutmali, Firtina, Sis, Gecikme, Gumruk, Acele, Buz, Tehlikeli }
        public Tur Teklif { get; private set; } = Tur.Yok;   // ekranda bekleyen karar
        public double TeklifKalan { get; private set; }
        public double FirtinaKalan { get; private set; }      // aktif fırtına süresi
        public bool FirtinaSabit { get; private set; }
        public double SisKalan { get; private set; }
        public const double SisSure = 60, SisGelis = 0.5;
        // gecikme: gemiler seyrek gelir; gümrük: taşıma yavaşlar; buz: vinçler yavaşlar; acele: süreli taşıma hedefi
        public double GecikmeKalan { get; private set; }
        public double GumrukKalan { get; private set; }
        public double BuzKalan { get; private set; }
        public double AceleKalan { get; private set; }
        public double AceleHedef { get; private set; }
        public double AceleSayac { get; private set; }
        public double TehlikeliKalan { get; private set; }
        public const double TehlikeliSure = 40, TehlikeliVinc = 0.6;
        public const double GecikmeSure = 90, GecikmeGelis = 0.4, GumrukSure = 45, GumrukTasima = 0.5, BuzSure = 50, BuzVinc = 0.4, AceleSure = 60, AceleEkCarpan = 2;
        /// Kısa yoldan kurtulmanın bedeli (sn cinsinden gelir): römorkör, hızlı belge, ısıtıcı.
        public double CozumMaliyet(Tur t) => Math.Ceiling(Ekonomi.GelirSn(sim.v) * (t == Tur.Gecikme ? 20 : t == Tur.Gumruk ? 15 : t == Tur.Buz || t == Tur.Tehlikeli ? 25 : 30));
        public int SogutmaliLimit => 60;
        readonly LimanSim sim; readonly Random r;
        double sayac = 150;   // ilk olay ~2.5 dk sonra
        double durmaSayac;
        public event Action<Tur> TeklifGeldi;
        public event Action<string> Bildirim;   // dil anahtarı + parametre (UI çevirir)

        public OlayYoneticisi(LimanSim s, int tohum = 0) { sim = s; r = tohum == 0 ? new Random() : new Random(tohum); s.GemiBosaldi += GemiBosaldi; s.Tasindi += n => { if (AceleKalan > 0) AceleSayac += n; }; }

        /// false iken yeni rastgele teklif gelmez (ilk 10 dakika rehberi sırasında).
        public bool aktif = true;
        /// true iken fırtına ve sis gelmez (hava raporu reklamı, 20 dk).
        public bool havaKorumasi;

        public void Adim(double dt)
        {
            // aktif fırtına
            if (FirtinaKalan > 0)
            {
                FirtinaKalan -= dt;
                if (!FirtinaSabit && durmaSayac > 0) { durmaSayac -= dt; sim.vincCarpan = 0; }
                else sim.vincCarpan = FirtinaSabit ? 0.5 : 1;
                if (FirtinaKalan <= 0) { sim.vincCarpan = 1; Bildirim?.Invoke("fir.atlatildi"); }
            }
            if (SisKalan > 0) { SisKalan -= dt; if (SisKalan <= 0) { if (GecikmeKalan <= 0) sim.gelisCarpan = 1; Bildirim?.Invoke("sis.dagildi"); } }
            if (GecikmeKalan > 0) { GecikmeKalan -= dt; if (GecikmeKalan <= 0) { sim.gelisCarpan = SisKalan > 0 ? SisGelis : 1; Bildirim?.Invoke("gec.bitti"); } }
            if (GumrukKalan > 0) { GumrukKalan -= dt; if (GumrukKalan <= 0) { sim.tasimaCarpan = 1; Bildirim?.Invoke("gum.bitti"); } }
            if (BuzKalan > 0) { BuzKalan -= dt; if (BuzKalan <= 0) { sim.buzCarpan = 1; Bildirim?.Invoke("buz.bitti"); } }
            if (TehlikeliKalan > 0) { TehlikeliKalan -= dt; if (TehlikeliKalan <= 0) { sim.buzCarpan = 1; Bildirim?.Invoke("teh.bitti"); } }
            if (AceleKalan > 0)
            {
                AceleKalan -= dt;
                if (AceleSayac >= AceleHedef)
                {
                    var bonus = AceleHedef * Ekonomi.KonteynerDeger(sim.v) * AceleEkCarpan; sim.v.kasa += bonus; sim.v.toplam += bonus;
                    AceleKalan = 0; Bildirim?.Invoke("acele.basari|" + Ekonomi.Sayi(bonus));
                }
                else if (AceleKalan <= 0) Bildirim?.Invoke("acele.kacti");
            }
            if (Teklif != Tur.Yok)
            {
                TeklifKalan -= dt;
                if (Teklif == Tur.Vip && sim.v.c.otoVip && TeklifKalan < 28) { Sec(true); Bildirim?.Invoke("vip.oto"); return; }   // rıhtım kaptanı kabul eder
                if (TeklifKalan <= 0) Sec(false); return;
            }
            if (!aktif) return;
            sayac -= dt; if (sayac > 0) return;
            var v = sim.v; var sehir = MetaServisi.Sehirler[Math.Min(v.meta?.sehir ?? 0, MetaServisi.Sehirler.Length - 1)];
            sayac = (240 + r.NextDouble() * 120) / Math.Max(1, Math.Sqrt(v.c.vipSans));
            // ağırlıklı seçim: VIP şansı (ağaç/kaptan) ve şehrin mekaniği (fiyort: sık soğutmalı + sis)
            var secenek = new System.Collections.Generic.List<(Tur, double)> { (Tur.Vip, (v.ofis?.vipYasak ?? 0) > 0 ? 0 : v.c.vipSans * v.c.etkVip * (sehir.gece && v.c.gece > 1 ? 3 : 1)) };
            if (v.rihtim >= 2 || v.meta?.sehir > 0) secenek.Add((Tur.Sogutmali, sehir.sogutmaliAgirlik * v.c.etkSog));
            if (v.rihtim >= 3 && FirtinaKalan <= 0 && !havaKorumasi) secenek.Add((Tur.Firtina, sehir.firtinaAgirlik * v.c.etkFirtina));
            if (sehir.sisAgirlik > 0 && SisKalan <= 0 && !havaKorumasi) secenek.Add((Tur.Sis, sehir.sisAgirlik * v.c.etkFirtina));
            if (v.rihtim >= 4 && GecikmeKalan <= 0 && !havaKorumasi) secenek.Add((Tur.Gecikme, 0.8));
            if (v.tasima >= 5 && GumrukKalan <= 0) secenek.Add((Tur.Gumruk, 0.7 * sehir.gumrukAgirlik));
            if (sehir.tehlikeliAgirlik > 0 && TehlikeliKalan <= 0) secenek.Add((Tur.Tehlikeli, sehir.tehlikeliAgirlik));
            if (v.tasima >= 3 && AceleKalan <= 0) secenek.Add((Tur.Acele, 0.9));
            if (sehir.buzAgirlik > 0 && BuzKalan <= 0 && !havaKorumasi) secenek.Add((Tur.Buz, sehir.buzAgirlik));
            double top = 0; foreach (var x in secenek) top += x.Item2;
            double sec = r.NextDouble() * top; var tur = secenek[0].Item1;
            foreach (var x in secenek) { if (sec < x.Item2) { tur = x.Item1; break; } sec -= x.Item2; }
            TeklifEt(tur);
        }

        public void TeklifEt(Tur t) { Teklif = t; TeklifKalan = 30; TeklifGeldi?.Invoke(t); }

        /// Oyuncunun kararı: evet (VIP öne al / soğutmalıyı kabul / vinçleri sabitle) ya da hayır.
        public void Sec(bool evet)
        {
            var t = Teklif; Teklif = Tur.Yok; if (t == Tur.Yok) return;
            switch (t)
            {
                case Tur.Vip: if (evet) { sim.siradakiVip = true; sim.kuyruk = Math.Max(sim.kuyruk, 1); } break;
                case Tur.Sogutmali: if (evet) sim.siradakiSogutmali = true; break;
                case Tur.Firtina:
                    FirtinaKalan = 45; FirtinaSabit = evet;
                    if (!evet && r.NextDouble() < 0.5) { durmaSayac = 20; Bildirim?.Invoke("fir.durdu"); }
                    break;
                case Tur.Sis:
                    // feneri yak: 60 sn gelirin yarısına mal olur, gemiler normal gelir; bekle: gemiler yarı sıklıkta
                    if (evet && sim.v.para >= FenerMaliyet) { sim.v.para -= FenerMaliyet; Bildirim?.Invoke("sis.fener"); }
                    else { SisKalan = SisSure; sim.gelisCarpan = Math.Min(sim.gelisCarpan, SisGelis); }
                    break;
                case Tur.Gecikme:   // römorkör gönder: gemiler zamanında; bekle: 90 sn seyrek
                    if (evet && Ode(t)) Bildirim?.Invoke("gec.romorkor");
                    else { GecikmeKalan = GecikmeSure; sim.gelisCarpan = Math.Min(sim.gelisCarpan, GecikmeGelis); }
                    break;
                case Tur.Gumruk:    // belgeleri hızlandır ya da 45 sn yarı hızda taşıma
                    if (evet && Ode(t)) Bildirim?.Invoke("gum.hizli");
                    else { GumrukKalan = GumrukSure; sim.tasimaCarpan = GumrukTasima; }
                    break;
                case Tur.Buz:       // ısıtıcıları çalıştır ya da 50 sn vinçler yavaş
                    if (evet && Ode(t)) Bildirim?.Invoke("buz.isitici");
                    else { BuzKalan = BuzSure; sim.buzCarpan = BuzVinc; }
                    break;
                case Tur.Tehlikeli: // özel ekip çağır ya da 40 sn vinçler dikkatli (yavaş) çalışır
                    if (evet && Ode(t)) Bildirim?.Invoke("teh.ekip");
                    else { TehlikeliKalan = TehlikeliSure; sim.buzCarpan = TehlikeliVinc; }
                    break;
                case Tur.Acele:     // 60 sn'de hedef kadar taşı → +2 kat ödeme
                    if (evet) { AceleKalan = AceleSure; AceleSayac = 0; AceleHedef = AceleOnizleme; }
                    break;
            }
        }

        public double AceleOnizleme => Math.Max(5, Math.Floor(Ekonomi.Verim(sim.v) * AceleSure * 0.8));
        bool Ode(Tur t) { var c = CozumMaliyet(t); if (sim.v.para < c) return false; sim.v.para -= c; return true; }

        /// Hava raporu: aktif fırtına, sis, gecikme ve buzu hemen bitirir.
        public void HavayiTemizle()
        {
            if (GecikmeKalan > 0) { GecikmeKalan = 0; sim.gelisCarpan = 1; }
            if (BuzKalan > 0) { BuzKalan = 0; sim.buzCarpan = 1; }
            if (Teklif == Tur.Gecikme || Teklif == Tur.Buz) Teklif = Tur.Yok;
            if (FirtinaKalan > 0) { FirtinaKalan = 0; durmaSayac = 0; sim.vincCarpan = 1; }
            if (SisKalan > 0) { SisKalan = 0; sim.gelisCarpan = 1; }
            if (Teklif == Tur.Firtina || Teklif == Tur.Sis) Teklif = Tur.Yok;
        }
        public double FenerMaliyet => Math.Ceiling(Ekonomi.GelirSn(sim.v) * 30);

        void GemiBosaldi(LimanSim.GemiOzet o)
        {
            if (o.vip) Bildirim?.Invoke("vip.bitti|" + Ekonomi.Sayi(o.bonus));
            else if (o.sogutmali) Bildirim?.Invoke(o.zamaninda ? "sog.basari|" + Ekonomi.Sayi(o.bonus) : "sog.gec");
        }
    }
}
