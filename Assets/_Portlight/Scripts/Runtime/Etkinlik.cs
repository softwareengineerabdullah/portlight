using System;

namespace Portlight
{
    [Serializable] public class EtkinlikVerisi { public long hafta = -1; public double puan; public int alinan; public long ciftBitis; }

    /// Haftalık küresel etkinlik (M6 §2): yerel Pazartesi-Pazar, 8 temalı döngü. Her tema bir avantaj + bir bedel
    /// (Carpan.etk* alanlarıyla). Puan gemi boşaltma, kaldırma, karar, sözleşme ve ihaleden gelir; 5 kademe ödül
    /// hafta kimliğine bağlıdır (saat oynatmak aynı haftanın ödülünü yeniden vermez). Saf C#.
    public class EtkinlikServisi
    {
        public static readonly double[] Kademe = { 100, 400, 1000, 2000, 3500 };
        public static readonly int[] KademeElmas = { 20, 40, 0, 60, 100 };   // 3. kademe: Kaptan Sandığı
        public const int TemaSayisi = 8; public const long CiftSure = 2 * 3600;
        public const double GemiPuan = 1, KaldirmaPuan = 2, KararPuan = 5, SozlesmePuan = 10, IhalePuan = 40, CevrimdisiGemiOran = 0.3;
        readonly LimanVerisi v; readonly MetaServisi meta;
        EtkinlikVerisi E => v.etkinlik;
        public event Action<string> Bildirim;
        public EtkinlikServisi(LimanVerisi veri, MetaServisi m) { v = veri; meta = m; v.etkinlik ??= new EtkinlikVerisi(); }

        /// 1 Ocak 1970 Perşembe; Pazartesi başlangıçlı hafta numarası.
        public static long Hafta(long yerelGun) => (yerelGun + 3) / 7;
        public static int Tema(long hafta) => (int)(((hafta % TemaSayisi) + TemaSayisi) % TemaSayisi);
        public int Tema() => Tema(E.hafta);
        public long HaftaSonuGun => (E.hafta + 1) * 7 - 3;   // gelecek Pazartesi (yerel gün)

        public void Adim(long yerelGun)
        {
            long h = Hafta(yerelGun);
            if (E.hafta != h) { bool ilk = E.hafta < 0; E.hafta = h; E.puan = 0; E.alinan = 0; E.ciftBitis = 0; if (!ilk) Bildirim?.Invoke("etk.yeni|" + Tema()); }
        }
        /// Tema etkilerini çarpanlara yazar (her karede; Hesapla Carpan'ı yeniler).
        public void Uygula(Carpan c)
        {
            c.etkVinc = c.etkGemi = c.etkDeger = c.etkTasima = c.etkTasimaMaliyet = 1; c.etkVip = c.etkSog = c.etkFirtina = 1; c.etkSogBonus = 1; c.etkGece = 1;
            switch (Tema())
            {
                case 0: c.etkVinc = 1.2; c.etkGemi = 0.9; break;                 // Ege Meltemi
                case 1: c.etkGemi = 0.8; c.etkDeger = 1.4; break;                // Kanalda Tıkanıklık
                case 2: c.etkSog = 3; c.etkSogBonus = 2; break;                  // Büyük Hasat
                case 3: c.etkFirtina = 2; break;                                 // Kuzey Fırtınası (karar puanı ×3)
                case 4: c.etkDeger = 1.25; c.etkVinc = 0.85; break;              // Mega Gemi Haftası
                case 5: c.etkGece = 1.5; break;                                  // Gece Vardiyası
                case 6: c.etkVip = 3; break;                                     // Lüks Ticaret
                default: c.etkTasimaMaliyet = 0.85; c.etkTasima = 1.1; break;    // Sanayi Hamlesi
            }
        }
        public bool Cift(long unix) => E.ciftBitis > unix;
        public void CiftBaslat(long unix) => E.ciftBitis = Math.Max(E.ciftBitis, unix) + CiftSure;
        public void Ekle(double p, long unix) => E.puan += p * (Cift(unix) ? 2 : 1);
        public void Karar(long unix) => Ekle(KararPuan * (Tema() == 3 ? 3 : 1), unix);
        public double Puan => E.puan;
        public int Alinan => E.alinan;
        public int Hazir { get { int n = 0; for (int k = E.alinan; k < Kademe.Length; k++) if (E.puan >= Kademe[k]) n++; return n; } }

        /// Sıradaki kademeyi al (sırayla). 3. kademe Kaptan Sandığı; 5. kademe ayrıca deftere etkinlik pulu.
        public int? Al(Random r)
        {
            int k = E.alinan; if (k >= Kademe.Length || E.puan < Kademe[k]) return null;
            E.alinan++; int? kaptan = null;
            if (KademeElmas[k] > 0) v.meta.elmas += KademeElmas[k];
            if (k == 2) kaptan = meta.SandikAc(r, true);
            if (k == Kademe.Length - 1 && !v.meta.defter.Contains("e." + E.hafta)) v.meta.defter.Add("e." + E.hafta);
            return kaptan ?? -1;
        }
    }
}
