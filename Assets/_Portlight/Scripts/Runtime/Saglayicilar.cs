using System;
using System.Globalization;

namespace Portlight
{
    /// Ödüllü reklam SDK'sı (AdMob). bitti(true): oyuncu reklamı sonuna kadar izledi, ödül verilir.
    public interface IReklamSaglayici
    {
        bool Hazir { get; }
        void Goster(Action<bool> bitti);
    }

    /// Uygulama içi satın alma SDK'sı (Unity IAP). Onaylandi(ürün, işlem kimliği): mağaza ödemeyi doğruladı (satın alma ya da geri yükleme);
    /// dinleyici içeriği verip kaydeder, sağlayıcı ardından alımı onaylar.
    public interface IMagazaSaglayici
    {
        bool Hazir { get; }
        string Fiyat(string urunId);
        void SatinAl(string urunId, Action<bool> bitti);
        void GeriYukle();
        event Action<string, string> Onaylandi;
    }

    /// Editör ve SDK'sız derlemeler için: reklam hemen "izlenmiş" sayılır.
    public class SahteReklam : IReklamSaglayici
    {
        public bool Hazir => true;
        public void Goster(Action<bool> bitti) => bitti?.Invoke(true);
    }

    /// Editör ve SDK'sız derlemeler için: fiyatlar GDD §9.2 TRY tabanından, satın alma hemen onaylanır.
    public class SahteMagaza : IMagazaSaglayici
    {
        public bool Hazir => true;
        public event Action<string, string> Onaylandi;
        int sayac;
        public string Fiyat(string id) { var u = MonetizeServisi.Urun(id); return u == null ? "" : u.tlFiyat.ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',') + " TL"; }
        public void SatinAl(string id, Action<bool> bitti) { Onaylandi?.Invoke(id, "sahte-" + ++sayac); bitti?.Invoke(true); }
        public void GeriYukle() { }
    }
}
