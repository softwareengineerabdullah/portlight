using UnityEngine;
using UnityEngine.UI;

namespace Portlight
{
    /// Kaptan Seyir Defteri sayfası (Liman paneli, Kaptan sekmesinden açılır) ve Görevler sekmesinin başındaki
    /// haftalık etkinlik kartı.
    public partial class ArayuzUI
    {
        static readonly string[] OlayOnek = { "", "vip", "sog", "fir", "sis", "gec", "gum", "acele", "buz", "teh" };

        public string DefterAd(string k)
        {
            var p = k.Split('.');
            switch (p[0])
            {
                case "g": return $"{Dil.T("renk." + p[2])} {Dil.T("sinif." + p[1])}";
                case "k": return Dil.T("kont." + p[1]);
                case "c": return MetaServisi.Kaptanlar[int.Parse(p[1])].ad;
                case "s": return Dil.T(MetaServisi.Sehirler[int.Parse(p[1])].anahtar);
                case "o": return Dil.T(OlayOnek[int.Parse(p[1])] + ".baslik");
                default: return Dil.T("etk.pul");
            }
        }
        string DefterIpucu(string k)
        {
            var p = k.Split('.');
            return p[0] switch
            {
                "g" => Dil.T("ipucu.gemi", new[] { 1, 5, 12, 20 }[int.Parse(p[1])]),
                "c" => Dil.T("ipucu.kaptan"),
                "s" => Dil.T("ipucu.sehir"),
                "o" => Dil.T("ipucu.olay"),
                _ => p[1] is "Konteyner" or "Konteyner40" or "KonteynerSogutmali" or "KonteynerTank" ? Dil.T("ipucu.kont") : Dil.T("ipucu.ozel"),
            };
        }

        void DefterSekme()
        {
            var d = Oyun.Veri.meta; float y = 0; int top = 0, var_ = 0;
            for (int s = 0; s < 5; s++) { top += Defter.Toplam((Defter.Sayfa)s); var_ += Defter.Sayi(d, (Defter.Sayfa)s); }
            var u = Satir(ref y, 180);
            Metin(u, "Ad", Dil.T("defter.ad"), 38, Komur, TextAnchor.UpperLeft, new Vector2(32, -22), new Vector2(700, 56), true);
            Metin(u, "N", Dil.T("defter.durum", var_, top), 26, Gri, TextAnchor.UpperLeft, new Vector2(32, -84), new Vector2(700, 40));
            Cubuk(u, 32, 640, -140, top > 0 ? var_ / (float)top : 0, Altin);
            bool ajan = Oyun.AjanAktif;
            if (ajan) Metin(u, "Ajan", Dil.T("ajan.aktif", Sure(d.ajanBitis - PortlightOyun.Simdi())), 26, Yesil, TextAnchor.MiddleRight, new Vector2(-24, -60), new Vector2(380, 50), true, true);
            else
            {
                if (Oyun.Mon.Uygun(Reklam.Ajan)) Dugme(u, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-370, -88), new Vector2(-24, -20), Dil.T("ajan.reklam") + (Oyun.Mon.ReklamsizAl ? "" : "  ▶"), true, () => Oyun.ReklamIzle(Reklam.Ajan, 0, PanelYenile), Altin);
                Dugme(u, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-370, -164), new Vector2(-24, -96), Dil.T("ajan.elmas", Defter.AjanElmas), d.elmas >= Defter.AjanElmas, () => { if (Oyun.AjanElmasla()) PanelYenile(); }, Komur);
            }
            for (int s = 0; s < 5; s++)
            {
                var sayfa = (Defter.Sayfa)s; var g = Defter.Girisler(sayfa); int n = Defter.Sayi(d, sayfa); bool tamam = n >= g.Count;
                Metin(icerik, "Baslik", $"{Dil.T("defter.s." + s)}  ·  {n}/{g.Count}  ·  {Dil.T("defter.b." + s)}", 28, tamam ? Yesil : Terra, TextAnchor.LowerLeft, new Vector2(8, -y), new Vector2(1000, 50), true); y += 58;
                const int sutun = 8; float kare = 114, ara = 12; int satir = (g.Count + sutun - 1) / sutun;
                for (int i = 0; i < g.Count; i++)
                {
                    string k = g[i]; bool var = Defter.Var(d, k); float x = (i % sutun) * (kare + ara), yy = y + (i / sutun) * (kare + ara);
                    var c = Kutu(icerik, "Pul", new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -yy - kare), new Vector2(x + kare, -yy), var ? PulRenk(k) : new Color(0, 0, 0, 0.08f));
                    if (var && k.StartsWith("c."))
                    {
                        var sp = Resources.Load<Sprite>($"Kaptan/k{int.Parse(k.Substring(2)):00}");
                        if (sp) { var go = new GameObject("B", typeof(RectTransform), typeof(Image)); var rt = (RectTransform)go.transform; rt.SetParent(c, false); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(4, 4); rt.offsetMax = new Vector2(-4, -4); var im = go.GetComponent<Image>(); im.sprite = sp; im.preserveAspect = true; im.raycastTarget = false; }
                    }
                    else
                    {
                        var t = Metin(c, "Y", var ? KisaAd(k) : "?", var ? 20 : 40, var ? Color.white : new Color(0, 0, 0, 0.25f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true, false, true);
                        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.rectTransform.offsetMin = new Vector2(6, 0); t.rectTransform.offsetMax = new Vector2(-6, 0);
                    }
                    string kk = k; c.gameObject.AddComponent<Button>().onClick.AddListener(() => Yazi(Defter.Var(Oyun.Veri.meta, kk) ? DefterAd(kk) : DefterIpucu(kk), Komur));
                }
                y += satir * (kare + ara) + 10;
            }
        }
        Color PulRenk(string k)
        {
            if (k.StartsWith("g.")) { var r = k.Split('.')[2]; return r switch { "petrol" => Hex("#2C5E66"), "lacivert" => Hex("#3D557F"), "terra" => Hex("#C1634A"), "komur" => Hex("#2E3140"), "adacayi" => Hex("#8DAF97"), _ => Hex("#B9B3AB") }; }
            if (k.StartsWith("k.")) return Altin;
            if (k.StartsWith("s.")) return Buz;
            if (k.StartsWith("o.")) return Komur;
            return Pasif;
        }
        string KisaAd(string k) { var p = k.Split('.'); return p[0] == "g" ? Dil.T("sinif." + p[1]) : DefterAd(k); }

        /// Görevler sekmesinin başında: haftanın teması, puan çubuğu, sıradaki kademe ödülü, çift puan.
        void EtkinlikKart(ref float y)
        {
            var e = Oyun.Etkinlik; var ev = Oyun.Veri.etkinlik; int tema = e.Tema(); long unix = PortlightOyun.Simdi();
            var s = Satir(ref y, 250);
            Metin(s, "Ad", Dil.T("etk.ad." + tema), 36, Komur, TextAnchor.UpperLeft, new Vector2(32, -20), new Vector2(700, 52), true);
            long kalanGun = e.HaftaSonuGun - PortlightOyun.YerelGun();
            Metin(s, "Kalan", Dil.T("etk.kalan", kalanGun), 24, Gri, TextAnchor.UpperRight, new Vector2(-32, -26), new Vector2(300, 40), false, true);
            Metin(s, "Kural", Dil.T("etk.kural." + tema), 25, Gri, TextAnchor.UpperLeft, new Vector2(32, -76), new Vector2(1000, 38));
            int k = Mathf.Min(ev.alinan, EtkinlikServisi.Kademe.Length - 1); double hedef = EtkinlikServisi.Kademe[k];
            Cubuk(s, 32, 700, -140, (float)(ev.puan / hedef), Altin);
            Metin(s, "Puan", Dil.T("etk.puan", ev.puan.ToString("0"), hedef.ToString("0"), ev.alinan, EtkinlikServisi.Kademe.Length), 24, Komur, TextAnchor.UpperLeft, new Vector2(32, -160), new Vector2(700, 38), true);
            if (ev.alinan < EtkinlikServisi.Kademe.Length)
            {
                int el = EtkinlikServisi.KademeElmas[ev.alinan]; string odul = ev.alinan == 2 ? Dil.T("etk.odul.sandik") : ev.alinan == EtkinlikServisi.Kademe.Length - 1 ? Dil.T("etk.odul.son", el) : Dil.T("etk.odul.elmas", el);
                Dugme(s, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-330, -30), new Vector2(-24, 40), odul, e.Hazir > 0, () =>
                {
                    var r = e.Al(new System.Random()); if (r == null) return; Haptik.Oynat(Haptik.Tur.Basari); Oyun.Kaydet();
                    if (r >= 0) SandikGoster(r.Value, true); PanelYenile();
                }, Altin);
            }
            else Metin(s, "Tamam", Dil.T("tamamlandi"), 28, Yesil, TextAnchor.MiddleRight, new Vector2(-32, 0), new Vector2(300, 46), true, true);
            if (e.Cift(unix)) Metin(s, "Cift", Dil.T("etk.cift.aktif", Sure(ev.ciftBitis - unix)), 24, Yesil, TextAnchor.UpperLeft, new Vector2(32, -200), new Vector2(700, 38), true);
            else if (Oyun.Mon.Uygun(Reklam.CiftPuan)) Dugme(s, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-330, 16), new Vector2(-24, 80), Dil.T("etk.cift") + (Oyun.Mon.ReklamsizAl ? "" : "  ▶"), true, () => Oyun.ReklamIzle(Reklam.CiftPuan, 0, PanelYenile), Komur);
        }
    }
}
