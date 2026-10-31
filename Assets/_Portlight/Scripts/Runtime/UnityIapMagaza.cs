using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Purchasing;

namespace Portlight
{
    /// Unity IAP 5 ile gerçek mağaza (App Store / Google Play). İki adımlı akış: OnPurchasePending → içerik verilir ve kaydedilir
    /// (Onaylandi dinleyicileri senkron çalışır) → ConfirmPurchase. Onaylanmamış alım bir sonraki açılışta yeniden gelir;
    /// aynı işlemin ikinci kez verilmesini MonetizeServisi işlem defteri önler.
    public class UnityIapMagaza : IMagazaSaglayici
    {
        StoreController store;
        public bool Hazir { get; private set; }
        public event Action<string, string> Onaylandi;
        Action<bool> bekleyen;

        static string Tam(string id) => MonetizeServisi.Onek + id;
        static string Kisa(string tam) => tam != null && tam.StartsWith(MonetizeServisi.Onek) ? tam.Substring(MonetizeServisi.Onek.Length) : tam;

        public async void Baslat()
        {
            store = UnityIAPServices.StoreController();
            // tüm olaylar Connect'ten önce: önceki oturumdan kalan alımlar hemen gelebilir
            store.OnPurchasePending += Bekliyor;
            store.OnPurchaseConfirmed += o => { if (o is FailedOrder f) Debug.LogWarning($"IAP onay hatası: {f.FailureReason} {f.Details}"); };
            store.OnPurchaseFailed += f => { Debug.LogWarning($"IAP başarısız: {f.FailureReason} {f.Details}"); bekleyen?.Invoke(false); bekleyen = null; };
            store.OnPurchaseDeferred += _ => { bekleyen?.Invoke(false); bekleyen = null; };   // Ask-to-Buy: onay gelince OnPurchasePending
            store.OnStoreConnected += Baglandi;
            store.OnStoreDisconnected += d => { Hazir = false; Debug.LogWarning($"Mağaza bağlantısı yok: {d.Message}"); };
            store.OnProductsFetched += _ => Hazir = true;
            store.OnProductsFetchFailed += f => Debug.LogWarning($"Ürünler alınamadı: {f.FailureReason}");
            store.OnPurchasesFetched += _ => { };
            store.OnPurchasesFetchFailed += f => Debug.LogWarning($"Alımlar alınamadı: {f.Message}");
            store.OnAuthAccountChanged += () => { Hazir = false; Baglandi(); };
            try { await store.Connect(); } catch (Exception e) { Debug.LogWarning("IAP bağlanamadı: " + e.Message); }
        }

        void Baglandi()
        {
            var tanim = MonetizeServisi.Urunler.Select(u => new ProductDefinition(Tam(u.id), u.tekSeferlik ? ProductType.NonConsumable : ProductType.Consumable)).ToList();
            store.FetchProducts(tanim);
            store.FetchPurchases();   // tek seferlik ürünler (Liman İzni vb.) yeniden uygulanır
        }

        void Bekliyor(PendingOrder o)
        {
            var urun = o.CartOrdered.Items().FirstOrDefault()?.Product;
            if (urun != null) Onaylandi?.Invoke(Kisa(urun.definition.id), o.Info.TransactionID);
            store.ConfirmPurchase(o);
            bekleyen?.Invoke(true); bekleyen = null;
        }

        public string Fiyat(string id)
        {
            var p = Hazir ? store.GetProductById(Tam(id)) : null;
            return p != null && !string.IsNullOrEmpty(p.metadata.localizedPriceString) ? p.metadata.localizedPriceString : "…";
        }
        public void SatinAl(string id, Action<bool> bitti)
        {
            if (!Hazir) { bitti?.Invoke(false); return; }
            bekleyen = bitti; store.PurchaseProduct(Tam(id));
        }
        public void GeriYukle() { if (store != null) store.RestoreTransactions((ok, hata) => { if (!ok) Debug.LogWarning("Geri yükleme: " + hata); }); }
    }
}
