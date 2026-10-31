using UnityEngine;
using UnityEngine.UI;

namespace Portlight
{
    /// İskele kartı: iskeleye dokununca alttan açılır. Üç dal (vinç rayı, palamar botu, doğrudan yükleme), süren inşaatın
    /// ilerlemesi, elmasla hemen bitir ve ödüllü reklamla −30 dk. Ayrıca dünyada inşaat süresi etiketi.
    public partial class ArayuzUI
    {
        RectTransform iskeleKart; int kartYer = -1, kartInsaat = -2;
        Text kartKalan, kartElmas; RectTransform kartBar; Text insaatEtiket;

        public void IskeleKartAc(int yer) { kartYer = yer; KartYenile(); }
        void IskeleKartKapat() { if (iskeleKart) Destroy(iskeleKart.gameObject); iskeleKart = null; kartYer = -1; }

        void KartYenile()
        {
            if (iskeleKart) Destroy(iskeleKart.gameObject); iskeleKart = null;
            var v = Oyun.Veri; int yer = kartYer; if (yer < 0 || yer >= Ekonomi.Iskele(v)) { kartYer = -1; return; }
            kartInsaat = v.insaatYer == yer ? v.insaatDal : -1;
            var k = Kutu(kok, "IskeleKart", Vector2.zero, new Vector2(1, 0), new Vector2(24, 40), new Vector2(-24, 1010), KartRenk); iskeleKart = k;
            Metin(k, "Ad", Dil.T("isk.ad", yer + 1), 48, Komur, TextAnchor.UpperLeft, new Vector2(40, -30), new Vector2(700, 60), true);
            Metin(k, "Alt", Dil.T("isk.alt", Dil.T("sinif." + Ekonomi.GemiSinifi(v.rihtim))), 28, Gri, TextAnchor.UpperLeft, new Vector2(40, -94), new Vector2(800, 40));
            Dugme(k, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-170, -116), new Vector2(-30, -30), Dil.T("kapat"), true, IskeleKartKapat, Komur);
            float y = -150;
            bool burada = v.insaatYer == yer, baska = v.insaatYer >= 0 && !burada;
            if (burada)
            {
                var b = Kutu(k, "Insaat", new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, y - 260), new Vector2(-30, y), Panel);
                string ne = v.insaatDal == Ekonomi.DalYeni ? Dil.T("isk.yeni") : $"{Dil.T("isk.dal." + v.insaatDal)} {Dil.T("sv", Ekonomi.DalSv(v, yer, v.insaatDal) + 1)}";
                Metin(b, "Ne", Dil.T("isk.insaat", ne), 32, Komur, TextAnchor.UpperLeft, new Vector2(30, -20), new Vector2(900, 46), true);
                var arka = Kutu(b, "BarArka", new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -96), new Vector2(-30, -76), new Color(0, 0, 0, 0.08f));
                kartBar = Kutu(arka, "Bar", Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero, Altin);
                kartKalan = Metin(b, "Kalan", "", 28, Gri, TextAnchor.UpperLeft, new Vector2(30, -108), new Vector2(500, 40));
                var e = Dugme(b, new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(30, 20), new Vector2(-10, 100), "", true, () => { if (Oyun.InsaatElmasla()) KartYenile(); else Yazi(Dil.T("isk.elmasyok"), Gri); }, Yesil);
                kartElmas = e.GetComponentInChildren<Text>(); kartElmas.text = Dil.T("isk.bitir", Ekonomi.HizlandirElmas(v.insaatKalan));
                kartKalan.text = Dil.T("isk.kalan", Sure(v.insaatKalan)); kartBar.anchorMax = new Vector2(Mathf.Clamp01(1 - (float)(v.insaatKalan / Mathf.Max(1, (float)v.insaatToplam))), 1);
                bool rek = Oyun.Mon.Uygun(Reklam.Insaat);
                Dugme(b, new Vector2(0.5f, 0), new Vector2(1, 0), new Vector2(10, 20), new Vector2(-30, 100), Dil.T("isk.reklam") + (Oyun.Mon.ReklamsizAl ? "" : "  ▶"), rek, () => Oyun.ReklamIzle(Reklam.Insaat, 0, KartYenile), Altin);
                y -= 280;
                Yukseklik(k, y + 10); return;   // inşaat sürerken kart kısa: yalnız süre ve hızlandırma
            }
            if (!Ekonomi.IskeleHazir(v, yer)) { Metin(k, "Not", Dil.T("isk.insaatta"), 28, Gri, TextAnchor.UpperLeft, new Vector2(40, y - 10), new Vector2(900, 40)); Yukseklik(k, y - 60); return; }
            for (int d = 0; d < 3; d++)
            {
                int sv = Ekonomi.DalSv(v, yer, d), dal = d;
                var r = Kutu(k, "Dal" + d, new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, y - 168), new Vector2(-30, y), Panel);
                Metin(r, "Ad", $"{Dil.T("isk.dal." + d)}  ·  {sv}/{Ekonomi.DalMax}", 34, Komur, TextAnchor.UpperLeft, new Vector2(30, -20), new Vector2(620, 46), true);
                Metin(r, "Etki", DalEtki(d, sv), 26, Gri, TextAnchor.UpperLeft, new Vector2(30, -72), new Vector2(620, 40));
                Metin(r, "Gorsel", Dil.T("isk.gorsel." + d), 24, Pasif, TextAnchor.UpperLeft, new Vector2(30, -112), new Vector2(620, 36));
                if (sv >= Ekonomi.DalMax) { Metin(r, "Max", Dil.T("isk.max"), 28, Yesil, TextAnchor.MiddleRight, new Vector2(-30, -60), new Vector2(300, 46), true, true); }
                else
                {
                    double c = Ekonomi.DalMaliyet(v, yer, d); bool olur = !baska && !burada && v.para >= c;
                    Dugme(r, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-330, -56), new Vector2(-24, 56), $"${Ekonomi.Sayi(c)}  ·  {Sure(Ekonomi.InsaatSure(v, yer, d))}", olur, () => { if (Oyun.DalYukselt(yer, dal)) KartYenile(); });
                }
                y -= 184;
            }
            if (baska) { Metin(k, "Mesgul", Dil.T("isk.mesgul", v.insaatYer + 1), 28, Terra, TextAnchor.UpperLeft, new Vector2(40, y - 6), new Vector2(980, 40), true); y -= 50; }
            Yukseklik(k, y - 16);
        }
        /// Kart alttan sabit, içeriğe göre uzar (y: son içeriğin alt kenarı, negatif).
        static void Yukseklik(RectTransform k, float y) => k.offsetMax = new Vector2(-24, 40 - y);
        static string DalEtki(int d, int sv)
        {
            string F(double x) => x.ToString("0.##");
            string simdi = d == 0 ? "×" + F(Ekonomi.RayEtki[sv - 1]) : d == 1 ? "×" + F(Ekonomi.PalamarEtki[sv - 1]) : "%" + (Ekonomi.DogrudanEtki[sv - 1] * 100).ToString("0");
            if (sv >= Ekonomi.DalMax) return Dil.T("isk.etki." + d, simdi);
            string sonra = d == 0 ? "×" + F(Ekonomi.RayEtki[sv]) : d == 1 ? "×" + F(Ekonomi.PalamarEtki[sv]) : "%" + (Ekonomi.DogrudanEtki[sv] * 100).ToString("0");
            return Dil.T("isk.etki." + d, $"{simdi} → {sonra}");
        }
        /// 45 sn · 2:30 · 1 sa 05 dk
        public static string Sure(double sn)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt((float)sn));
            return s >= 3600 ? Dil.T("sure.sa", s / 3600, (s % 3600 / 60).ToString("00")) : s >= 60 ? $"{s / 60}:{s % 60:00}" : Dil.T("sure.sn", s);
        }

        /// Her karede: kart canlı alanları, inşaat bitince yenile, dünyadaki inşaat etiketi.
        void IskeleGuncelle()
        {
            var v = Oyun.Veri;
            if (iskeleKart && kartYer >= 0)
            {
                int simdi = v.insaatYer == kartYer ? v.insaatDal : -1;
                if (simdi != kartInsaat || (v.insaatYer < 0 && Time.frameCount % 60 == 0)) KartYenile();   // bitti ya da para yetti mi
                else if (simdi >= 0 && kartKalan)
                {
                    kartKalan.text = Dil.T("isk.kalan", Sure(v.insaatKalan));
                    kartBar.anchorMax = new Vector2(Mathf.Clamp01(1 - (float)(v.insaatKalan / Mathf.Max(1, (float)v.insaatToplam))), 1);
                    int c = Ekonomi.HizlandirElmas(v.insaatKalan); kartElmas.text = Dil.T("isk.bitir", c);
                }
            }
            if (!insaatEtiket)
            {
                insaatEtiket = Metin(kok, "InsaatEtiket", "", 34, Komur, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(360, 56), true);
                insaatEtiket.rectTransform.anchorMin = insaatEtiket.rectTransform.anchorMax = Vector2.zero; insaatEtiket.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                insaatEtiket.gameObject.AddComponent<Outline>().effectColor = new Color(1, 1, 1, 0.9f); insaatEtiket.transform.SetSiblingIndex(0);
            }
            bool goster = v.insaatYer >= 0 && kamera;
            if (goster)
            {
                var p = kamera.WorldToScreenPoint(new Vector3(PortlightOyun.IskeleX(v.insaatYer) - 6, 5, -2)); goster = p.z > 0;
                var cv = GetComponentInParent<Canvas>(); var olcek = cv ? cv.scaleFactor : 1;
                insaatEtiket.rectTransform.anchoredPosition = new Vector2(p.x, p.y) / olcek; insaatEtiket.text = Dil.T("isk.etiket", Sure(v.insaatKalan));
            }
            insaatEtiket.enabled = goster;
        }
    }
}
