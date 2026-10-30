using System;

namespace Portlight
{
    /// Karar anları (GDD §6.3): VIP gemi, soğutmalı kargo, fırtına. Saf C#; LimanSim'e bağlanır.
    /// Olay teklif edilir → oyuncu seçer (ya da süre dolar) → etkisi simülasyona işlenir.
    public class OlayYoneticisi
    {
        public enum Tur { Yok, Vip, Sogutmali, Firtina }
        public Tur Teklif { get; private set; } = Tur.Yok;   // ekranda bekleyen karar
        public double TeklifKalan { get; private set; }
        public double FirtinaKalan { get; private set; }      // aktif fırtına süresi
        public bool FirtinaSabit { get; private set; }
        public int SogutmaliLimit => 60;
        readonly LimanSim sim; readonly Random r;
        double sayac = 150;   // ilk olay ~2.5 dk sonra
        double durmaSayac;
        public event Action<Tur> TeklifGeldi;
        public event Action<string> Bildirim;   // dil anahtarı + parametre (UI çevirir)

        public OlayYoneticisi(LimanSim s, int tohum = 0) { sim = s; r = tohum == 0 ? new Random() : new Random(tohum); s.GemiBosaldi += GemiBosaldi; }

        /// false iken yeni rastgele teklif gelmez (ilk 10 dakika rehberi sırasında).
        public bool aktif = true;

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
            if (Teklif != Tur.Yok) { TeklifKalan -= dt; if (TeklifKalan <= 0) Sec(false); return; }
            if (!aktif) return;
            sayac -= dt; if (sayac > 0) return;
            sayac = 240 + r.NextDouble() * 120;
            var v = sim.v; var secenek = new System.Collections.Generic.List<Tur> { Tur.Vip };
            if (v.rihtim >= 2) secenek.Add(Tur.Sogutmali);
            if (v.rihtim >= 3 && FirtinaKalan <= 0) secenek.Add(Tur.Firtina);
            TeklifEt(secenek[r.Next(secenek.Count)]);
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
            }
        }

        void GemiBosaldi(LimanSim.GemiOzet o)
        {
            if (o.vip) Bildirim?.Invoke("vip.bitti|" + Ekonomi.Sayi(o.bonus));
            else if (o.sogutmali) Bildirim?.Invoke(o.zamaninda ? "sog.basari|" + Ekonomi.Sayi(o.bonus) : "sog.gec");
        }
    }
}
