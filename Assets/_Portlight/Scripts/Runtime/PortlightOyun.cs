using System;
using System.Collections.Generic;
using UnityEngine;

namespace Portlight
{
    /// Oyunun ana bileşeni: simülasyonu çalıştırır, görsel akışları (gemi, vinç, saha, araç, işçi, tekne) yönetir,
    /// kayıt ve çevrimdışı kazancı tutar. Sahne düzeni OyunSahnesi (editör) tarafından kurulur.
    public class PortlightOyun : MonoBehaviour
    {
        public static PortlightOyun Ornek { get; private set; }
        public Katalog katalog;
        public Transform dinamik;                 // çalışma zamanında üretilen nesnelerin ebeveyni
        public Transform[] vincArabalari;         // STS vinç arabaları (VincAraba)
        public GameObject[] vincler;              // vinç kökleri (2. vinç seviyeyle açılır)
        public List<GameObject> sahaKonteynerleri = new();   // istif sahası görselleri (alttan üste sıralı)
        public ArayuzUI arayuz;
        public GunDongusu gun;
        public SehirGorunum gorunum;
        public SesServisi ses;
        HavaEfekt hava; public HavaEfekt Hava => hava ? hava : hava = FindAnyObjectByType<HavaEfekt>();
        [System.NonSerialized] public float dalga = 1;   // HavaEfekt: fırtınada gemiler daha çok sallanır

        public LimanVerisi Veri { get; private set; }
        public LimanSim Sim { get; private set; }
        public OlayYoneticisi Olay { get; private set; }
        public MetaServisi Meta { get; private set; }
        public MonetizeServisi Mon { get; private set; }
        public OfisServisi Ofis { get; private set; }
        public EtkinlikServisi Etkinlik { get; private set; }
        /// Ofis binasının dünyadaki yeri (rozet ve dokunma için).
        public Vector3? OfisKonum { get; private set; }
        public IReklamSaglayici reklam = new SahteReklam();   // SDK bağlanınca cihazda değiştirilir (M4 adım 5)
        public IMagazaSaglayici magaza = new SahteMagaza();
        AdMobReklam admob;
        const string KAYIT = "portlight.v1";
        float kayitT, sahaGorselT;
        readonly System.Random r = new();

        // ------------------------------------------------------------ renk havuzları (çeşitlilik)
        static readonly string[] GemiGovde = { "petrol", "lacivert", "terra", "komur", "adacayi", "beyaz" };
        static readonly string[] GemiSerit = { "terra", "okra", "beyaz", "gul", "petrol" };
        static readonly string[] Kont = { "terra", "petrol", "beyaz", "okra", "lacivert", "adacayi", "gul" };
        static readonly string[] AracRenk = { "terra", "beyaz", "okra", "lacivert", "petrol", "adacayi", "gul", "komur" };
        static readonly string[] Yelek = { "okra", "terra", "adacayi", "gul" };
        static readonly string[] Baret = { "beyaz", "okra", "terra", "petrol" };
        static readonly string[] Ten = { "ten1", "ten2", "ten3", "ten4" };
        string Sec(string[] a) => a[r.Next(a.Length)];

        void Awake()
        {
            Ornek = this;
            Veri = Yukle();
            Meta = new MetaServisi(Veri);   // eski kaydı göç ettirir, çarpanları hesaplar
            Sim = new LimanSim(Veri); Meta.Bagla(Sim);
            Mon = new MonetizeServisi(Veri, Meta); Mon.Adim(Simdi(), YerelGun());
            Sim.GemiGeldi += GemiGeldi;
            Sim.GemiYanasti += y => { kaldirmaDenendi = false; if (Sim.yerler[y].vip && y < gemiler.Count && gemiler[y]?.go) TozBulutu(gemiler[y].go.transform.position + Vector3.up * 2, 26, new Color(0.95f, 0.78f, 0.4f, 0.7f), 0.5f); };
            Sim.InsaatBitti += InsaatBitti;   // her yanaşan gemide bir mükemmel kaldırma şansı
            Sim.GemiAyrildi += () => { int i = Sim.sonOlayYer; if (i < gemiler.Count) gemiler[i]?.Ayril(); };
            Olay = new OlayYoneticisi(Sim);
            Ofis = new OfisServisi(Veri, Meta, Sim);
            Etkinlik = new EtkinlikServisi(Veri, Meta); Etkinlik.Adim(YerelGun());
            // etkinlik puanları ve Seyir Defteri mühürleri
            Sim.GemiAyrildi += () => Etkinlik.Ekle(EtkinlikServisi.GemiPuan, Simdi());
            Sim.GemiBosaldi += o => { if (o.vip) DefterEkle(Defter.Kont("vip")); if (o.sogutmali && o.zamaninda) DefterEkle(Defter.Kont("sog")); };
            Olay.TeklifGeldi += t => { DefterEkle(Defter.Olay(t)); SesServisi.Cal("olay", 0.8f); };
            Olay.Bildirim += b => { if (b.StartsWith("teh.")) DefterEkle(Defter.Kont("teh")); if (b.StartsWith("acele.basari")) DefterEkle(Defter.Kont("acele")); };
            Ofis.Bildirim += b => { if (b.StartsWith("soz.tamam")) Etkinlik.Ekle(EtkinlikServisi.SozlesmePuan, Simdi()); if (b.StartsWith("ihale.tamam")) Etkinlik.Ekle(EtkinlikServisi.IhalePuan, Simdi()); };
            Application.targetFrameRate = 60;
#if !UNITY_EDITOR && (UNITY_IOS || UNITY_ANDROID)
            var iap = new UnityIapMagaza(); magaza = iap;
            admob = new AdMobReklam(); reklam = admob; admob.Baslat();
#endif
            magaza.Onaylandi += Onaylandi;
#if !UNITY_EDITOR && (UNITY_IOS || UNITY_ANDROID)
            iap.Baslat();
#endif
        }

        void Start()
        {
            CevrimdisiUygula();
            GunKontrol();
            for (int i = 0; i < 10; i++) IsciUret(true);
            for (int i = 0; i < 4; i++) SehirAraci(true);
            gorunum?.Uygula(Veri.meta.sehir); ses?.SehirMuzik(Veri.meta.sehir);
            TekneUret("Yelkenli", Vector3.zero, 0); TekneUret("Yelkenli", Vector3.zero, 0); TekneUret("Balikci", Vector3.zero, 0); TekneleriYerlestir();
            for (int i = 0; i < vincArabalari.Length; i++) vincListe.Add(new VincDurum { araba = vincArabalari[i], yer = 0, sahne = i });
            for (int i = 1; i < Ekonomi.Iskele(Veri); i++) { if (Ekonomi.IskeleHazir(Veri, i)) IskeleGorsel(i, false); else Santiye(i); }
            DokunmaAlani(transform, 0, new Vector3(0, 0.3f, -2.2f), new Vector3(22, 1.2f, 5)); AnaIskeleVinc();
            var ofisGo = GameObject.Find("Ofis");
            if (ofisGo) { OfisKonum = ofisGo.transform.position; var c = ofisGo.AddComponent<BoxCollider>(); c.center = new Vector3(0, 1, 0); c.size = new Vector3(3, 2.5f, 2.5f); ofisGo.AddComponent<Dokunulur>().ofis = true; }
            VincleriGuncelle(); KameraSinir();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            long unix = Simdi(); Mon.Adim(unix, YerelGun()); Etkinlik.Adim(YerelGun()); Etkinlik.Uygula(Veri.c); Olay.havaKorumasi = Mon.HavaKorumasi(unix);
            // zaman çarpanı: Çöl Limanı gece vardiyası ×1,2 ve her yerde Altın Saat (yerel 18-19) ×1,5
            float saat = gun ? gun.Saat : (float)DateTime.Now.TimeOfDay.TotalHours; bool altin = saat >= 18 && saat < 19;
            bool geceSaat = saat >= 20 || saat < 6;
            Veri.c.gece = (Ekonomi.Sehir(Veri).gece && geceSaat ? 1.2 : 1) * (geceSaat ? Veri.c.etkGece : 1) * (altin ? AltinSaatCarpan : 1);
            if (altin && !altinSaat && Veri.ftue >= 5) { arayuz?.Yazi(Dil.T("altin.basladi"), new Color(0.77f, 0.57f, 0.24f)); Rehber("altinsaat"); }
            altinSaat = altin;
            Sim.Adim(dt); Olay.aktif = Veri.ftue >= 5; Olay.Adim(dt); Meta.Adim(); Ofis.Adim(dt);
            rehberT -= dt; if (rehberT <= 0) { rehberT = 1; RehberKontrol(); }
            OtoIsler(dt); admob?.Adim();
            GemiGuncelle(dt); InsaatGorselGuncelle(); VincGuncelle(dt); TasimaGuncelle(dt); SehirGuncelle(dt); IsciGuncelle(dt); TekneGuncelle(dt);
            sahaGorselT -= dt; if (sahaGorselT <= 0) { sahaGorselT = 0.2f; SahaGorsel(); }
            kayitT += dt; if (kayitT > 5) { kayitT = 0; Kaydet(); }
            gunT += dt; if (gunT > 30) { gunT = 0; GunKontrol(); }   // gece yarısını geçen oturum
        }
        void OnApplicationPause(bool p) { if (p) Kaydet(); }
        void OnApplicationQuit() => Kaydet();

        // ------------------------------------------------------------ oyuncu eylemleri (arayüz çağırır)
        public double KasaTopla() { var k = Sim.KasaTopla(); if (k > 0) { Meta.Say(Sayac.KasaTopla, 1); Haptik.Oynat(Haptik.Tur.Hafif); arayuz?.Yazi($"+${Ekonomi.Sayi(k)}", new Color(0.25f, 0.55f, 0.4f)); arayuz?.KasaToplandi(); SesServisi.Cal("kasa"); FtueIlerle(1); } return k; }
        public bool kaldirmaDenendi;
        /// Mükemmel kaldırma: oyuncu doğru anda dokunursa bu gemi %20 hızlı boşalır.
        public void KaldirmaSonuc(bool basarili) { kaldirmaDenendi = true; if (basarili) { Sim.kaldirmaBonus = 1.2; Meta.Say(Sayac.Kaldirma, 1); Etkinlik.Ekle(EtkinlikServisi.KaldirmaPuan, Simdi()); if (!Veri.c.otoKaldirma) { Haptik.Oynat(Haptik.Tur.Orta); arayuz?.KaldirmaParla(); Camera.main?.GetComponent<KameraKontrol>()?.Sars(0.06f, 0.15f); } } SesServisi.Cal(basarili ? "kaldir_mukemmel" : "kaldir_kacti", basarili ? 0.9f : 0.6f); arayuz?.Yazi(Dil.T(basarili ? "kaldir.mukemmel" : "kaldir.kacti"), basarili ? new Color(0.25f, 0.55f, 0.4f) : new Color(0.45f, 0.45f, 0.5f)); if (FtueIlerle(3)) Olay.TeklifEt(OlayYoneticisi.Tur.Vip); }
        public void OlaySec(bool evet) { Haptik.Oynat(Haptik.Tur.Sert); Olay.Sec(evet); Etkinlik.Karar(Simdi()); FtueIlerle(4); }
        /// İlk 10 dakika: beklenen adım tamamlandıysa bir sonrakine geçer.
        public bool FtueIlerle(int adim) { if (Veri.ftue != adim) return false; Veri.ftue++; Kaydet(); return true; }
        Gemi OdakGemi => Sim.odak < gemiler.Count ? gemiler[Sim.odak] : null;
        public Vector3 GemiDunyaKonum => OdakGemi != null && OdakGemi.go ? OdakGemi.go.transform.position + Vector3.up * 3f : Vector3.zero;
        public bool Yukselt(Birim b) { var ok = Sim.Yukselt(b); if (ok) { Meta.Say(Sayac.Yukseltme, 1); Haptik.Oynat(Haptik.Tur.Hafif); VincleriGuncelle(); FtueIlerle(2); Kaydet(); } return ok; }
        /// Yeni iskele: rıhtım uzar, yeni vinç kurulur, kamera oraya kayar.
        public bool IskeleKur()
        {
            if (!Sim.IskeleKur()) return false;
            int i = Ekonomi.Iskele(Veri) - 1; Meta.Say(Sayac.Yukseltme, 1); Haptik.Oynat(Haptik.Tur.Orta); SesServisi.Cal("insaat", 0.8f);
            if (Ekonomi.IskeleHazir(Veri, i)) IskeleGorsel(i, true); else Santiye(i);
            KameraSinir(); Camera.main?.GetComponent<KameraKontrol>()?.Odakla(new Vector3(IskeleX(i), 0, -2));
            arayuz?.IskeleKartAc(i); Kaydet(); return true;
        }
        public bool DalYukselt(int yer, int dal)
        {
            if (!Sim.DalYukselt(yer, dal)) return false;
            Meta.Say(Sayac.Yukseltme, 1); Haptik.Oynat(Haptik.Tur.Orta); SesServisi.Cal("insaat", 0.8f); Kaydet(); return true;
        }
        /// Süren inşaatı elmasla hemen bitirir.
        public bool InsaatElmasla()
        {
            if (Veri.insaatYer < 0) return false; int c = Ekonomi.HizlandirElmas(Veri.insaatKalan); if (Veri.meta.elmas < c) return false;
            Veri.meta.elmas -= c; Sim.InsaatBitir(); return true;
        }
        /// Franchise: limanı sat, ★ al, hedef şehirde baştan başla (sahnedeki görseller sıfırlanır).
        public bool Franchise(int sehir) { int acik = Veri.meta.acikSehir; if (!Meta.Franchise(sehir)) return false; if (Veri.meta.acikSehir > acik) Mon.SehirAcildi(Simdi()); Haptik.Oynat(Haptik.Tur.Basari); GorselSifirla(); gorunum?.Uygula(Veri.meta.sehir); ses?.SehirMuzik(Veri.meta.sehir); TekneleriYerlestir(); Kaydet(); return true; }

        // ------------------------------------------------------------ ödüllü reklam + mağaza
        /// Ödüllü reklam: Liman İzni varsa izlemeden, yoksa reklam bitince ödül. tutar: çevrimdışı ×2 için ek kazanç.
        public void ReklamIzle(Reklam yer, double tutar = 0, Action sonra = null)
        {
            if (!Mon.Uygun(yer)) return;
            void Uygula()
            {
                if (!Mon.OdulVer(yer, tutar)) return;
                if (yer == Reklam.HavaRaporu) Olay.HavayiTemizle();
                if (yer == Reklam.Insaat) Sim.InsaatIlerle(1800);
                if (yer == Reklam.Ajan) Veri.meta.ajanBitis = Math.Max(Veri.meta.ajanBitis, Simdi()) + Defter.AjanSure;
                if (yer == Reklam.CiftPuan) Etkinlik.CiftBaslat(Simdi());
                if (yer == Reklam.VipAninda) { Olay.Sec(true); Sim.kuyruk = Math.Max(Sim.kuyruk, 1); Sim.gemiSayac = 0; }
                Kaydet(); sonra?.Invoke();
            }
            if (Mon.ReklamsizAl) Uygula();
            else if (reklam.Hazir) reklam.Goster(ok => { if (ok) Uygula(); });
            else arayuz?.Yazi(Dil.T("rek.hazirdegil"), new Color(0.45f, 0.45f, 0.5f));
        }
        public void SatinAl(string id) { if (Mon.Satista(id, Simdi())) magaza.SatinAl(id, null); }
        void Onaylandi(string id, string islem)
        {
            if (!Mon.Ver(id, Simdi(), r, islem)) return;
            Haptik.Oynat(Haptik.Tur.Basari); arayuz?.Yazi(Dil.T("mag.tesekkur"), new Color(0.85f, 0.64f, 0.25f)); Kaydet();
        }

        // ------------------------------------------------------------ kaptan otomasyonu + günlük işler
        float otoKasaT, otoKaldirT;
        void OtoIsler(float dt)
        {
            var c = Veri.c;
            // vinç operatörü: yanaşan her gemide mükemmel kaldırmayı %70 başarıyla kendisi dener
            if (c.otoKaldirma && !kaldirmaDenendi && Sim.asama == LimanSim.GemiAsama.Yanasik && Veri.ftue >= 5) { otoKaldirT += dt; if (otoKaldirT > 1.5f) { otoKaldirT = 0; KaldirmaSonuc(r.NextDouble() < 0.7); } }
            // liman müdürü: kasayı 20 sn'de bir toplar
            if (c.otoKasa && Veri.ftue >= 5) { otoKasaT += dt; if (otoKasaT > 20) { otoKasaT = 0; var k = Sim.KasaTopla(); if (k > 0) Meta.Say(Sayac.KasaTopla, 1); } }
        }
        // ------------------------------------------------------------ konuşan rehber (kilometre taşları; her biri bir kez)
        float rehberT = 2; bool altinSaat;
        public const double AltinSaatCarpan = 1.5;
        public bool AltinSaat => altinSaat;
        public void Rehber(string anahtar) => arayuz?.Konus(anahtar);
        void RehberKontrol()
        {
            if (Veri.ftue < 5 || arayuz == null || arayuz.Konusuyor) return;
            int sv = Meta.Seviye;
            if (Veri.meta.kaptanlar.Count > 0) Rehber("kaptan");
            if (sv >= OfisServisi.OfisSv) Rehber("ofis");
            if (Veri.ofis.bekleyen.Count > 0) Rehber("musteri");
            if (sv >= 6) Rehber("ihaleonce");
            if (Ofis.IhaleKosul && !Ofis.IhaleAcik) Rehber("ihalekosul");
            if (Ekonomi.IskeleAcik(Veri) && Ekonomi.Iskele(Veri) == 1) Rehber("iskele");
            if (Ekonomi.HazirIskele(Veri) >= 2) Rehber("iskelekart");
            if (Meta.FranchiseAcik) Rehber("franchise");
            if (Veri.meta.sehir > 0) Rehber("sehir." + Veri.meta.sehir);
        }
        // ------------------------------------------------------------ Seyir Defteri
        public bool AjanAktif => Simdi() < Veri.meta.ajanBitis;
        public bool AjanElmasla() { if (Veri.meta.elmas < Defter.AjanElmas) return false; Veri.meta.elmas -= Defter.AjanElmas; Veri.meta.ajanBitis = Math.Max(Veri.meta.ajanBitis, Simdi()) + Defter.AjanSure; Kaydet(); return true; }
        /// Girişi mühürler; yeni ise bildirir, sayfa tamamlandıysa çarpanları yeniler.
        public void DefterEkle(string k)
        {
            if (!Defter.Ekle(Veri.meta, k)) return;
            if (Veri.ftue >= 5) { arayuz?.Yazi(Dil.T("defter.eklendi", arayuz.DefterAd(k)), new Color(0.37f, 0.54f, 0.45f)); Haptik.Oynat(Haptik.Tur.Hafif); }
            for (int s = 0; s < 5; s++) if (Defter.Tamam(Veri.meta, (Defter.Sayfa)s) && Defter.Girisler((Defter.Sayfa)s).Contains(k)) { Meta.Hesapla(); arayuz?.Yazi(Dil.T("defter.sayfa", Dil.T("defter.s." + s)), new Color(0.77f, 0.57f, 0.24f)); }
        }
        public static long YerelGun() { var n = DateTimeOffset.Now; return (n.ToUnixTimeSeconds() + (long)n.Offset.TotalSeconds) / 86400; }
        float gunT;
        void GunKontrol()
        {
            var gun = YerelGun(); Meta.GorevKontrol(gun);
            var o = Meta.GirisKontrol(gun, r); if (o.HasValue && Veri.ftue >= 5) arayuz?.GirisGoster(o.Value);
        }
        public Birim Darbogaz => Ekonomi.Darbogaz(Veri, Sim.SahaDoluluk);

        // ------------------------------------------------------------ kayıt + çevrimdışı
        LimanVerisi Yukle()
        {
            var j = PlayerPrefs.GetString(KAYIT, ""); if (string.IsNullOrEmpty(j)) return new LimanVerisi { para = 0, sonKayitUnix = Simdi() };
            try { return JsonUtility.FromJson<LimanVerisi>(j); } catch { return new LimanVerisi { sonKayitUnix = Simdi() }; }
        }
        public void Kaydet() { Veri.sonKayitUnix = Simdi(); PlayerPrefs.SetString(KAYIT, JsonUtility.ToJson(Veri)); PlayerPrefs.Save(); }
        public static long Simdi() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        void CevrimdisiUygula()
        {
            var sn = Simdi() - Veri.sonKayitUnix; if (sn < 60 || Veri.sonKayitUnix == 0) return;
            Sim.InsaatIlerle(sn);   // inşaat çevrimdışında da sürer
            Etkinlik.Ekle(Math.Min(sn, Veri.c.cevSaat * 3600) / Ekonomi.GemiAralikV(Veri) * EtkinlikServisi.CevrimdisiGemiOran, Simdi());
            Ofis.CevrimdisiIlerle(sn);
            var k = Ekonomi.CevrimdisiKazanc(Veri, sn); if (k < 1) return;
            Veri.kasa += k; Veri.toplam += k; arayuz?.CevrimdisiGoster(k, sn);
        }
        public void Sifirla() { PlayerPrefs.DeleteKey(KAYIT); Veri.para = Veri.kasa = Veri.toplam = 0; Veri.ftue = 0; Veri.rihtim = Veri.vinc = Veri.saha = Veri.tasima = 1; Veri.meta = new MetaVerisi(); Veri.magaza = new MagazaVerisi(); Meta.Hesapla(); VincleriGuncelle(); }
        /// Franchise sonrası: rıhtımdaki gemi, araçlar ve vinç durumu baştan.
        void GorselSifirla()
        {
            foreach (var g in gemiler) if (g != null) Destroy(g.go); gemiler.Clear();
            foreach (var a in tasiyicilar) Destroy(a.go); tasiyicilar.Clear();
            Sim.Sifirla();
            foreach (var d in vincListe) { if (d.yuk) Destroy(d.yuk); d.yuk = null; d.faz = 0; d.t = 0; d.zGemi = 0; }
            // ek iskeleler (ve vinçleri) yeni şehirde yok
            vincListe.RemoveAll(d => d.yer > 0 || d.sahne < 0);
            foreach (var k in iskeleKok) if (k) Destroy(k.gameObject); iskeleKok.Clear();
            foreach (var s in santiye.Values) if (s) Destroy(s.gameObject); santiye.Clear();
            if (anaUcuncuVinc) { Destroy(anaUcuncuVinc); anaUcuncuVinc = null; }
            VincleriGuncelle(); KameraSinir();
        }

        // ------------------------------------------------------------ GEMİLER
        class Gemi
        {
            public GameObject go; public List<GameObject> yuk = new(); public float x0, xHedef, z, y; public int durum, yer; public float t; public float L;
            public void Ayril() { durum = 2; t = 0; }
        }
        readonly List<Gemi> gemiler = new(); readonly List<Gemi> ayrilan = new();   // gemiler[i]: i. iskeledeki gemi
        static readonly string[] SinifModel = { "GemiFeeder", "GemiPanamax", "GemiPostPanamax", "GemiMega" };
        static readonly float[] SinifL = { 7.6f, 12f, 15f, 18.5f }, SinifW = { 1.9f, 2.6f, 3.1f, 3.5f }, SinifH = { 1.2f, 1.5f, 1.7f, 1.9f };
        float GemiZ(int yer) => yer < gemiler.Count && gemiler[yer] != null ? gemiler[yer].z : 3.2f;
        /// i. iskelenin gemi yanaşma noktası (x): ana rıhtım 0.6, ek iskeleler batıya doğru 20 birim arayla.
        public static float IskeleX(int i) => 0.6f - 20f * i;

        void GemiGeldi(int sinif)
        {
            // çeşitlilik: açılmış sınıflardan biri (çoğunlukla en büyüğü), rastgele gövde ve bant rengi
            int s = sinif > 0 && r.NextDouble() < 0.3 ? r.Next(0, sinif) : sinif;
            var renk = new Dictionary<string, string> { ["govde"] = Sec(GemiGovde), ["serit"] = Sec(GemiSerit) };
            // Liman Ajanı: görülmemiş bir sınıf/renk gelmeye 3 kat yatkın
            if (AjanAktif && r.NextDouble() < 0.75 && Defter.EksikGemi(Veri.meta, sinif, r) is { } eksik) { s = eksik.Item1; renk["govde"] = eksik.Item2; }
            if (renk["govde"] == renk["serit"]) renk["serit"] = "beyaz";
            DefterEkle(Defter.Gemi(s, renk["govde"]));
            int yer = Sim.sonOlayYer; float z = 0.45f + SinifW[s] / 2f, y = -0.6f, xHedef = IskeleX(yer), x0 = xHedef - 40;
            var go = katalog.Uret(SinifModel[s], dinamik, new Vector3(x0, y, 12), 0, renk); SesServisi.Duduk();
            var g = new Gemi { go = go, x0 = x0, xHedef = xHedef, z = z, y = y, durum = 0, L = SinifL[s], yer = yer };
            // güverte yükü: sınıfa göre sıra/en/kat
            float guverte = SinifH[s] + 0.02f; int en = Mathf.FloorToInt((SinifW[s] - 0.3f) / 0.52f); int kat = s == 0 ? 2 : 3;
            float xBas = -SinifL[s] / 2 + (s == 3 ? 2.2f : 2.4f), xSon = SinifL[s] / 2 - 1.7f;
            for (float x = xBas; x <= xSon; x += 1.27f)
            {
                if (s == 3 && Mathf.Abs(x - SinifL[s] * 0.12f) < 1.0f) continue; // mega gemide köprüüstü ortada
                for (int e = 0; e < en; e++)
                {
                    int k2 = kat - ((e + Mathf.RoundToInt(x)) % 3 == 0 ? 1 : 0);
                    for (int k = 0; k < k2; k++)
                    {
                        var c = katalog.Uret(KonteynerTipi(), go.transform, new Vector3(x, guverte + k * 0.52f, -(en - 1) * 0.26f + e * 0.52f), 0, new Dictionary<string, string> { ["govde"] = Sec(Kont) });
                        g.yuk.Add(c);
                    }
                }
            }
            g.yuk.Sort((a, b) => b.transform.localPosition.y.CompareTo(a.transform.localPosition.y)); // üstten boşalt
            Duman(go.transform, new Vector3(-SinifL[s] / 2 + (s == 3 ? SinifL[s] * 0.62f : 1.1f), SinifH[s] + 1.6f, 0));
            while (gemiler.Count <= yer) gemiler.Add(null);
            if (gemiler[yer] != null) { ayrilan.Add(gemiler[yer]); gemiler[yer].Ayril(); }
            gemiler[yer] = g;
        }
        string KonteynerTipi() { var x = r.NextDouble(); return x < 0.12 ? "KonteynerSogutmali" : x < 0.18 ? "KonteynerTank" : "Konteyner"; }

        void GemiGuncelle(float dt)
        {
            for (int k = 0; k < gemiler.Count; k++)
            {
                var g = gemiler[k]; if (g == null) continue;
                if (g.durum == 0)
                {
                    // açıktan (z=12) rıhtıma: x hızlı yaklaşır, z son kısımda iner (yanaşma)
                    g.t += dt / (float)Ekonomi.GelisSure; float t = Mathf.Clamp01(g.t), ex = 1 - Mathf.Pow(1 - t, 3), ez = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.45f, 1f, t));
                    g.go.transform.localPosition = new Vector3(Mathf.Lerp(g.x0, g.xHedef, ex), g.y, Mathf.Lerp(12, g.z, ez)); if (g.t >= 1) { g.durum = 1; FtueIlerle(0); }
                }
                if (g.durum == 1 && k < Sim.yerler.Count)
                {
                    // güvertedeki görünür yük = kalan oranı
                    var y = Sim.yerler[k]; int hedef = Mathf.CeilToInt(g.yuk.Count * (float)(y.gemiKalan / Math.Max(1, y.gemiKapasite)));
                    for (int i = 0; i < g.yuk.Count; i++) g.yuk[i].SetActive(i >= g.yuk.Count - hedef);
                }
                if (g.durum == 2) { g.t = 0; ayrilan.Add(g); gemiler[k] = null; continue; }
                Salla(g.go, k * 3);
            }
            for (int i = ayrilan.Count - 1; i >= 0; i--)
            {
                // ayrılış: önce açığa çık (z → 12), sonra ana iskeleden mendireğin ötesine doğuya, ek iskelelerden batıya
                var a = ayrilan[i]; a.t += dt / (float)(Ekonomi.AyrilisSure + 8); float t2 = Mathf.Clamp01(a.t);
                float ez2 = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0f, 0.35f, t2)), ex2 = Mathf.Pow(Mathf.InverseLerp(0.2f, 1f, t2), 2);
                float xSon = a.yer == 0 && Veri.meta.sehir == 0 ? 50 : a.xHedef - 60;   // diğer şehirlerde doğuyu kıyı/burun kapatır
                a.go.transform.localPosition = new Vector3(Mathf.Lerp(a.xHedef, xSon, ex2), a.y, Mathf.Lerp(a.z, 12, ez2)); Salla(a.go, i + 1);
                if (a.t >= 1) { Destroy(a.go); ayrilan.RemoveAt(i); }
            }
        }
        void Salla(GameObject go, int faz) { if (!go) return; var p = go.transform.localPosition; float s = Mathf.Sin(Time.time * 0.8f * Mathf.Sqrt(dalga) + faz); go.transform.localPosition = new Vector3(p.x, -0.6f + s * 0.02f * dalga, p.z); go.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Cos(Time.time * 0.7f + faz) * 0.8f * (dalga - 1)); }

        // ------------------------------------------------------------ VİNÇLER (araba: gemi ↔ rıhtım; konteyner taşır)
        /// Vinç: araba gemi ↔ rıhtım arasında konteyner taşır. yer: hizmet ettiği iskele; sahne: ana rıhtımdaki sahne vinci sırası (-1: ek iskele vinci).
        class VincDurum { public Transform araba; public GameObject kok; public int yer, sahne = -1; public int faz; public float t; public GameObject yuk; public float zGemi; }
        readonly List<VincDurum> vincListe = new();
        const float ArabaZRihtim = -0.4f, VincZ = -1.2f, ArabaY = 0;

        void VincleriGuncelle()
        {
            int n = Ekonomi.VincSayisi(Veri.vinc);
            for (int i = 0; i < vincler.Length; i++) if (vincler[i]) vincler[i].SetActive(i < n);
        }
        bool VincAktif(VincDurum d) => d.sahne < 0 || d.sahne < Ekonomi.VincSayisi(Veri.vinc);
        void VincGuncelle(float dt)
        {
            int aktif = 0; foreach (var d in vincListe) if (VincAktif(d)) aktif++;
            float hiz = (float)Ekonomi.VincHizV(Veri) / Mathf.Max(1, aktif);       // vinç başına konteyner/sn
            float dongu = Mathf.Clamp(1f / Mathf.Max(0.01f, hiz), 1.6f, 4.2f);   // görsel döngü süresi
            foreach (var d in vincListe)
            {
                var a = d.araba; if (!a || !VincAktif(d)) continue;
                var lp = a.localPosition;
                bool calis = Sim.Bosaltiyor(d.yer) || d.faz != 0;
                if (!calis) { lp.z = Mathf.Lerp(lp.z, 1.5f, dt * 2); a.localPosition = lp; continue; }
                d.t += dt / (dongu / 4f);
                switch (d.faz)
                {
                    case 0: // gemiye git
                        if (d.zGemi == 0) d.zGemi = GemiZ(d.yer) - VincZ + (float)(r.NextDouble() - 0.5) * 0.9f;
                        lp.z = Mathf.SmoothStep(ArabaZRihtim, d.zGemi, Mathf.Clamp01(d.t));
                        if (d.t >= 1) { d.faz = 1; d.t = 0; var kt = KonteynerTipi(); DefterEkle(Defter.Kont(kt)); d.yuk = katalog.Uret(kt, a, new Vector3(0, -2.33f - 0.52f, 0), 0, new Dictionary<string, string> { ["govde"] = Sec(Kont) }); }
                        break;
                    case 1: // kaldır (kısa bekleme)
                        if (d.t >= 1) { d.faz = 2; d.t = 0; }
                        break;
                    case 2: // rıhtıma taşı
                        lp.z = Mathf.SmoothStep(d.zGemi, ArabaZRihtim, Mathf.Clamp01(d.t));
                        if (d.t >= 1) { d.faz = 3; d.t = 0; }
                        break;
                    case 3: // bırak: konteyner sahaya kayar ve kaybolur (saha görseli dolar)
                        if (d.yuk) { var y = d.yuk; d.yuk = null; y.transform.SetParent(dinamik, true); StartCoroutine(SahayaKay(y)); }
                        if (d.t >= 1) { d.faz = 0; d.t = 0; d.zGemi = 0; }
                        break;
                }
                a.localPosition = lp;
            }
        }

        // ------------------------------------------------------------ EK İSKELELER (ana rıhtımın batısına uzar)
        readonly List<Transform> iskeleKok = new();
        /// i. iskelenin rıhtımı, önlük betonu, arka zemini, yolu, direkleri ve vinci. animasyon: parçalar sırayla yükselir.
        void IskeleGorsel(int i, bool animasyon)
        {
            var kok = new GameObject("Iskele" + i).transform; kok.SetParent(transform.parent, false); iskeleKok.Add(kok);
            float xc = IskeleX(i) - 0.6f; var parca = new List<Transform>();
            Transform Kutu(string mat, Vector3 p, Vector3 o)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(kok, false);
                g.transform.localPosition = p; g.transform.localScale = o; g.GetComponent<MeshRenderer>().sharedMaterial = katalog.Malzeme(mat); return g.transform;
            }
            parca.Add(Kutu("cimen", new Vector3(xc - 1, -0.425f, -15f), new Vector3(20, 0.6f, 18)));
            parca.Add(Kutu("asfalt", new Vector3(xc - 1, -0.115f, -15.55f), new Vector3(20, 0.01f, 1.5f)));   // şehir yolu batıya uzar
            parca.Add(Kutu("beton", new Vector3(xc - 1, -0.3f, -5f), new Vector3(20, 0.6f, 8)));
            DokunmaAlani(kok, i, new Vector3(xc - 1, 0.3f, -3.5f), new Vector3(20, 1.2f, 7));
            parca.Add(Kutu("asfalt", new Vector3(xc - 1, 0.002f, -2.6f), new Vector3(20, 0.004f, 1.0f)));
            for (int k = 0; k < 10; k++) parca.Add(katalog.Uret("Rihtim", kok, new Vector3(xc - 2 - 2f * k, 0, -1), 0).transform);
            foreach (var dx in new[] { -16f, -8f, 0f }) parca.Add(katalog.Uret("Direk", kok, new Vector3(xc + dx - 2, 0, -2.0f), 90).transform);
            for (int k = 0; k < Ekonomi.IskeleK(Veri, i).ray; k++) parca.Add(VincKur(i, k, kok).transform);
            if (Ekonomi.IskeleK(Veri, i).palamar >= 2) parca.Add(katalog.Uret("Romorkor", kok, new Vector3(xc + 9f, -0.62f, 2.4f), 180).transform);
            // önlükte istifler (boş görünmesin) ve doğrudan yükleme hattında bekleyen tırlar
            for (int k = 0; k < 3; k++) parca.Add(katalog.Uret(k == 1 ? "Konteyner40" : "Konteyner", kok, new Vector3(xc - 16 + k * 1.4f, 0, -6.2f), 0, new Dictionary<string, string> { ["govde"] = Sec(Kont) }).transform);
            for (int k = 0; k < 2 * (Ekonomi.IskeleK(Veri, i).dogrudan - 1); k++) parca.Add(katalog.Uret("TirCift", kok, new Vector3(xc - 4 - k * 2.6f, 0, -4.2f), 0, new Dictionary<string, string> { ["govde"] = Sec(AracRenk) }).transform);
            // arka: depo, yük grubu, park etmiş tır, çam sırası
            parca.Add(katalog.Uret("Depo", kok, new Vector3(xc - 13, 0, -10.6f), 0).transform);
            parca.Add(katalog.Uret("YukGrubu", kok, new Vector3(xc - 6, 0, -10.2f), 0).transform);
            for (int k = 0; k < 2; k++) parca.Add(katalog.Uret("Tir", kok, new Vector3(xc - 3 + k * 0.9f, 0, -10.4f), 90, new Dictionary<string, string> { ["govde"] = Sec(AracRenk) }).transform);
            var ra = new System.Random(i * 31);
            int agacSay = Veri.meta.sehir is 2 or 3 ? 0 : 16;   // adada ve çölde çam yok
            for (int k = 0; k < agacSay; k++)
            {
                float x = xc - 19 + (float)ra.NextDouble() * 18, z = -12.8f - (float)ra.NextDouble() * 8, h = 1.1f + (float)ra.NextDouble() * 0.9f;
                var c = new GameObject("Cam"); c.transform.SetParent(kok, false); c.transform.localPosition = new Vector3(x, -0.1f, z); c.transform.localScale = new Vector3(0.38f + h * 0.08f, h, 0.38f + h * 0.08f);
                c.AddComponent<MeshFilter>().sharedMesh = KoniMesh; c.AddComponent<MeshRenderer>().sharedMaterial = katalog.Malzeme(ra.NextDouble() < 0.6 ? "petrol" : "adacayi"); parca.Add(c.transform);
            }
            if (animasyon) StartCoroutine(Insa(parca));
        }
        static Mesh koniMesh;
        /// Birim koni (yarıçap 1, yükseklik 1, 8 dilim, düz yüzeyli).
        static Mesh KoniMesh
        {
            get
            {
                if (koniMesh) return koniMesh;
                var v = new List<Vector3>(); var t = new List<int>(); const int n = 8;
                for (int i = 0; i < n; i++)
                {
                    float a0 = i * Mathf.PI * 2 / n, a1 = (i + 1) * Mathf.PI * 2 / n; var b0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)); var b1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                    int k = v.Count; v.Add(b0); v.Add(Vector3.up); v.Add(b1); t.AddRange(new[] { k, k + 1, k + 2 });
                }
                koniMesh = new Mesh { name = "Koni" }; koniMesh.SetVertices(v); koniMesh.SetTriangles(t, 0); koniMesh.RecalculateNormals(); return koniMesh;
            }
        }
        // ------------------------------------------------------------ parçacık efektleri (HavaEfekt'in yumuşak daire malzemesi)
        Material parcacikMat;
        Material ParcacikMat => parcacikMat ? parcacikMat : parcacikMat = FindAnyObjectByType<HavaEfekt>()?.parcacik;
        /// Tek seferlik toz/parıltı bulutu (iskele bitişi, VIP varışı).
        public void TozBulutu(Vector3 p, int adet, Color c, float boyut = 1f)
        {
            if (!ParcacikMat) return;
            var go = new GameObject("Toz"); go.transform.SetParent(dinamik, false); go.transform.position = p;
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = false; m.duration = 0.2f; m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.4f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.5f * boyut, 1.3f * boyut); m.startColor = c; m.gravityModifier = -0.05f; m.simulationSpace = ParticleSystemSimulationSpace.World; m.stopAction = ParticleSystemStopAction.Destroy; m.playOnAwake = false;
            var e = ps.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0, (short)adet) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(8, 0.5f, 3);
            var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }); col.color = gr;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 0.6f, 1, 1.4f));
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = ParcacikMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }
        /// Gemi bacası: yavaş yükselen ince duman (premium minimal: az, saydam).
        void Duman(Transform gemi, Vector3 yerel)
        {
            if (!ParcacikMat) return;
            var go = new GameObject("Duman"); go.transform.SetParent(gemi, false); go.transform.localPosition = yerel;
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = 3.2f; m.startSpeed = 0.35f; m.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.6f); m.startColor = new Color(0.93f, 0.93f, 0.95f, 0.32f);
            m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 30; m.playOnAwake = false;
            var e = ps.emission; e.rateOverTime = 3.5f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8; sh.radius = 0.08f; sh.rotation = new Vector3(-90, 0, 0);
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(0.25f, 0.45f); v.y = new ParticleSystem.MinMaxCurve(0f, 0f); v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(0, 1) }); col.color = gr;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.8f, 1, 2.6f));
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = ParcacikMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        /// i. iskelenin k. vinci (ray seviyesi kadar). Ek iskelelerde terra/petrol sırayla.
        GameObject VincKur(int i, int k, Transform kok)
        {
            float xc = IskeleX(i) - 0.6f, x = i == 0 ? 8.4f : xc + 0.4f - 6.6f * k; bool petrol = (i + k) % 2 == 1;
            var vinc = katalog.Uret("Vinc", kok, new Vector3(x, 0, -1.2f), 0);
            if (petrol) foreach (var rd in vinc.GetComponentsInChildren<Renderer>()) { var ms = rd.sharedMaterials; for (int m = 0; m < ms.Length; m++) if (ms[m] == katalog.Malzeme("terra")) ms[m] = katalog.Malzeme("petrol"); rd.sharedMaterials = ms; }
            var araba = vinc.transform.Find("VincAraba"); if (araba) vincListe.Add(new VincDurum { araba = araba, kok = vinc, yer = i });
            return vinc;
        }
        static void DokunmaAlani(Transform kok, int yer, Vector3 merkez, Vector3 boyut)
        {
            var d = new GameObject("Dokunma"); d.transform.SetParent(kok, false); d.transform.localPosition = merkez;
            d.AddComponent<BoxCollider>().size = boyut; d.AddComponent<Dokunulur>().iskele = yer;
        }
        /// Yeni iskele inşaatı sürerken: yarım önlük, mobil vinç, şamandıralar, istif. Bitince IskeleGorsel ile değişir.
        readonly Dictionary<int, Transform> santiye = new();
        void Santiye(int i)
        {
            var kok = new GameObject("Santiye" + i).transform; kok.SetParent(transform.parent, false); santiye[i] = kok;
            float xc = IskeleX(i) - 0.6f;
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(kok, false);
            g.transform.localPosition = new Vector3(xc - 1, -0.45f, -5f); g.transform.localScale = new Vector3(20, 0.6f, 8); g.GetComponent<MeshRenderer>().sharedMaterial = katalog.Malzeme("kum");
            // ilerlemeyle beliren rıhtım parçaları ve yükselen iskele kirişleri (InsaatGorselGuncelle)
            santiyeParca.Clear(); santiyeKiris.Clear();
            for (int k = 0; k < 10; k++) { var r = katalog.Uret("Rihtim", kok, new Vector3(xc - 2 - 2f * k, 0, -1), 0).transform; r.localScale = new Vector3(1, 0.001f, 1); santiyeParca.Add(r); }
            for (int k = 0; k < 6; k++)
            {
                var g2 = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(g2.GetComponent<Collider>()); g2.transform.SetParent(kok, false);
                g2.transform.localPosition = new Vector3(xc - 3 - 3.2f * k, 0, -1.4f); g2.transform.localScale = new Vector3(0.14f, 0.001f, 0.14f);
                g2.GetComponent<MeshRenderer>().sharedMaterial = katalog.Malzeme(k % 2 == 0 ? "okra" : "celik"); santiyeKiris.Add(g2.transform);
            }
            katalog.Uret("MobilVinc", kok, new Vector3(xc - 9, 0, -2.5f), 200, new Dictionary<string, string> { ["govde"] = "okra" });
            foreach (var x in new[] { -11f, -14f, -17f }) katalog.Uret("Samandira", kok, new Vector3(xc + x, -0.42f, 0.6f), 0, new Dictionary<string, string> { ["govde"] = "okra" });
            for (int k = 0; k < 3; k++) katalog.Uret("Konteyner", kok, new Vector3(xc - 14, k * 0.52f, -6f), 0, new Dictionary<string, string> { ["govde"] = "okra" });
            DokunmaAlani(kok, i, new Vector3(xc - 1, 0.3f, -3.5f), new Vector3(20, 1.2f, 7));
        }
        readonly List<Transform> santiyeParca = new(), santiyeKiris = new();
        Transform dalIskele; int dalIskeleYer = -1, insaatAsama = -1;
        /// İnşaat ilerlemesi dünyada: yeni iskelede rıhtım parçaları sırayla yükselir ve kirişler boylanır;
        /// dal yükseltmesinde iskelenin vinç hattında ilerlemeyle uzayan bir iskele kulesi durur.
        void InsaatGorselGuncelle()
        {
            int yer = Veri.insaatYer; float p = yer >= 0 && Veri.insaatToplam > 0 ? Mathf.Clamp01(1 - (float)(Veri.insaatKalan / Veri.insaatToplam)) : 0;
            // aşama geçişi (temel → kirişler → üst yapı): toz bulutu
            int asama = yer >= 0 ? Mathf.Min(2, (int)(p * 3)) : -1;
            if (asama > insaatAsama && insaatAsama >= 0 && yer >= 0) TozBulutu(new Vector3(IskeleX(yer) - (Veri.insaatDal == Ekonomi.DalYeni ? 8 : 6.4f), 0.4f, -2), 18, new Color(0.86f, 0.8f, 0.72f, 0.5f), 0.7f);
            insaatAsama = asama;
            if (yer >= 0 && Veri.insaatDal == Ekonomi.DalYeni)
            {
                for (int k = 0; k < santiyeParca.Count; k++) { var t = santiyeParca[k]; if (!t) continue; float u = Mathf.Clamp01(p * santiyeParca.Count - k); t.localScale = new Vector3(1, Mathf.Max(0.001f, u), 1); }
                for (int k = 0; k < santiyeKiris.Count; k++) { var t = santiyeKiris[k]; if (!t) continue; float h = 0.2f + 4.5f * Mathf.Clamp01(p * 1.4f - k * 0.08f); t.localScale = new Vector3(0.14f, h, 0.14f); t.localPosition = new Vector3(t.localPosition.x, h / 2, t.localPosition.z); }
            }
            bool dalVar = yer >= 0 && Veri.insaatDal != Ekonomi.DalYeni;
            if (dalVar && (dalIskele == null || dalIskeleYer != yer))
            {
                if (dalIskele) Destroy(dalIskele.gameObject);
                dalIskele = new GameObject("DalIskele").transform; dalIskele.SetParent(transform.parent, false); dalIskeleYer = yer;
                dalIskele.localPosition = new Vector3(IskeleX(yer) - 6.8f, 0, -1.6f);
                for (int k = 0; k < 4; k++)
                {
                    var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(dalIskele, false);
                    g.transform.localPosition = new Vector3(k % 2 * 0.9f, 0, k / 2 * 0.9f); g.GetComponent<MeshRenderer>().sharedMaterial = katalog.Malzeme("okra");
                }
            }
            if (!dalVar && dalIskele) { Destroy(dalIskele.gameObject); dalIskele = null; dalIskeleYer = -1; }
            if (dalIskele) foreach (Transform c in dalIskele) { float h = 0.3f + 4f * p; c.localScale = new Vector3(0.12f, h, 0.12f); c.localPosition = new Vector3(c.localPosition.x, h / 2, c.localPosition.z); }
        }

        void InsaatBitti(int yer, int dal)
        {
            Haptik.Oynat(Haptik.Tur.Basari); SesServisi.Cal("kilometre", 0.8f);
            TozBulutu(new Vector3(IskeleX(yer) - 6, 0.4f, -2.5f), 40, new Color(0.86f, 0.8f, 0.72f, 0.55f));
            if (dal == Ekonomi.DalYeni)
            {
                if (santiye.TryGetValue(yer, out var s)) { Destroy(s.gameObject); santiye.Remove(yer); }
                IskeleGorsel(yer, true); arayuz?.Yazi(Dil.T("iskele.tamam", yer + 1), new Color(0.85f, 0.64f, 0.25f));
            }
            else
            {
                IskeleYenile(yer);
                arayuz?.Yazi(Dil.T("isk.hazir", yer + 1, Dil.T("isk.dal." + dal), Ekonomi.DalSv(Veri, yer, dal)), new Color(0.85f, 0.64f, 0.25f));
            }
            Kaydet();
        }
        /// Dal yükseltmesi sonrası iskele görselini yeniden kurar (vinç sayısı, römorkör, tırlar).
        void IskeleYenile(int yer)
        {
            if (yer == 0) { AnaIskeleVinc(); return; }
            vincListe.RemoveAll(d => { if (d.yer != yer) return false; if (d.yuk) Destroy(d.yuk); return true; });
            int idx = iskeleKok.FindIndex(t => t && t.name == "Iskele" + yer); if (idx >= 0) { Destroy(iskeleKok[idx].gameObject); iskeleKok.RemoveAt(idx); }
            IskeleGorsel(yer, false);
        }
        GameObject anaUcuncuVinc;
        /// Ana iskele: sahne vinçleri (vinç Sv 10'da 2.) + ray Sv 3'te üçüncü vinç.
        void AnaIskeleVinc()
        {
            bool gerek = Ekonomi.IskeleK(Veri, 0).ray >= 3;
            if (gerek && !anaUcuncuVinc) anaUcuncuVinc = VincKur(0, 2, transform.parent);
            else if (!gerek && anaUcuncuVinc) { vincListe.RemoveAll(d => d.kok == anaUcuncuVinc); Destroy(anaUcuncuVinc); anaUcuncuVinc = null; }
        }

        System.Collections.IEnumerator Insa(List<Transform> parca)
        {
            var hedef = new Vector3[parca.Count]; for (int i = 0; i < parca.Count; i++) { hedef[i] = parca[i].localScale; parca[i].localScale = new Vector3(hedef[i].x, 0.001f, hedef[i].z); }
            float t = 0, sure = 1.6f + parca.Count * 0.06f;
            while (t < sure)
            {
                t += Time.deltaTime;
                for (int i = 0; i < parca.Count; i++)
                {
                    float u = Mathf.Clamp01((t - i * 0.06f) / 0.45f); float e = 1 + Mathf.Sin(u * Mathf.PI) * 0.12f * (1 - u);
                    parca[i].localScale = new Vector3(hedef[i].x, Mathf.Max(0.001f, hedef[i].y * Mathf.SmoothStep(0, 1, u) * e), hedef[i].z);
                }
                yield return null;
            }
            for (int i = 0; i < parca.Count; i++) parca[i].localScale = hedef[i];
        }
        void KameraSinir()
        {
            var kk = Camera.main ? Camera.main.GetComponent<KameraKontrol>() : null; if (!kk) return;
            kk.xSinir = new Vector2(Mathf.Min(-8, IskeleX(Ekonomi.Iskele(Veri) - 1) - 4), 10);
        }
        System.Collections.IEnumerator SahayaKay(GameObject y)
        {
            var bas = y.transform.position; var hedef = new Vector3(bas.x + (float)(r.NextDouble() - 0.5) * 2, 0, -4.2f); float t = 0;
            while (t < 1) { t += Time.deltaTime / 1.1f; var e = t * t * (3 - 2 * t); y.transform.position = Vector3.Lerp(bas, hedef, e) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.4f * (1 - t); y.transform.localScale = Vector3.one * (1 - Mathf.Clamp01((t - 0.75f) / 0.25f)); yield return null; }
            Destroy(y); SesServisi.Cal("konteyner", 0.28f, 0.18f);
        }

        // ------------------------------------------------------------ SAHA (istif görselleri doluluğu yansıtır)
        void SahaGorsel()
        {
            int n = sahaKonteynerleri.Count; if (n == 0) return;
            // tabanda her zaman bir miktar istif kalır (boş saha ölü görünür); üst katlar gerçek doluluğu izler
            int hedef = Mathf.RoundToInt((0.3f + 0.7f * (float)Sim.SahaDoluluk) * n);
            for (int i = 0; i < n; i++) { var c = sahaKonteynerleri[i]; if (!c) continue; bool ac = i < hedef; if (c.activeSelf != ac) c.SetActive(ac); }
        }

        // ------------------------------------------------------------ LİMAN TAŞIMASI (tırlar)
        class Arac { public GameObject go; public float x, hedefX, hiz, bekle; public int durum; public float z; public bool dolu; public string tip; public float yon = 1; }
        readonly List<Arac> tasiyicilar = new(); float tasimaT;
        const float YolZ = -2.55f;

        void TasimaGuncelle(float dt)
        {
            double hiz = Ekonomi.TasimaHizV(Veri);
            tasimaT -= dt;
            if (tasimaT <= 0 && Sim.saha > 0.5 && tasiyicilar.Count < 2 + Veri.tasima / 4)
            {
                tasimaT = (float)(1.0 / Math.Min(hiz, 0.7)) * (0.7f + (float)r.NextDouble() * 0.6f);
                string tip = Veri.tasima >= 3 && r.NextDouble() < 0.4 ? "TirCift" : "Tir";
                var go = katalog.Uret(tip, dinamik, new Vector3(-17, 0, YolZ), 0, new Dictionary<string, string> { ["govde"] = Sec(AracRenk) });
                tasiyicilar.Add(new Arac { go = go, x = -17, hedefX = -7.5f + (float)r.NextDouble() * 14, hiz = 3.2f, z = YolZ, tip = tip });
            }
            for (int i = tasiyicilar.Count - 1; i >= 0; i--)
            {
                var a = tasiyicilar[i];
                if (a.durum == 0) { a.x = Mathf.MoveTowards(a.x, a.hedefX, a.hiz * dt * Mathf.Clamp01(Mathf.Abs(a.hedefX - a.x) * 0.8f + 0.15f)); if (Mathf.Abs(a.x - a.hedefX) < 0.02f) { a.durum = 1; a.bekle = 0.9f; } }
                else if (a.durum == 1) { a.bekle -= dt; if (a.bekle <= 0) { Yukle(a); a.durum = 2; } }
                else { a.hiz = Mathf.Min(4.5f, a.hiz + dt * 2); a.x += a.hiz * dt; if (a.x > 19) { Destroy(a.go); tasiyicilar.RemoveAt(i); continue; } }
                a.go.transform.localPosition = new Vector3(a.x, 0, a.z);
            }
        }
        void Yukle(Arac a)
        {
            var konum = a.tip == "TirCift" ? new[] { 0.45f, -1.25f } : new[] { -0.3f };
            foreach (var x in konum) { var c = katalog.Uret(KonteynerTipi(), a.go.transform, new Vector3(x, 0.2f, 0), 0, new Dictionary<string, string> { ["govde"] = Sec(Kont) }); StartCoroutine(Belir(c.transform)); }
            arayuz?.UcanPara(a.go.transform.position + Vector3.up);
        }
        System.Collections.IEnumerator Belir(Transform t) { float s = 0; while (s < 1) { s += Time.deltaTime * 4; t.localScale = Vector3.one * Mathf.SmoothStep(0, 1, s) * (1 + Mathf.Sin(s * Mathf.PI) * 0.12f); yield return null; } t.localScale = Vector3.one; }

        // ------------------------------------------------------------ ŞEHİR TRAFİĞİ (arka yol: otomobil, kamyonet, açık kasa kamyon)
        readonly List<Arac> sehir = new(); float sehirT;
        static readonly string[] SehirTip = { "ArabaSedan", "ArabaHatch", "ArabaSUV", "ArabaSedan", "Kamyonet", "Kamyon", "ArabaHatch" };
        void SehirAraci(bool rastgeleKonum = false)
        {
            bool dogu = r.NextDouble() < 0.5; string tip = SehirTip[r.Next(SehirTip.Length)];
            float z = dogu ? -15.25f : -15.85f, x = rastgeleKonum ? (float)(r.NextDouble() * 34 - 17) : (dogu ? -20 : 20);
            var go = katalog.Uret(tip, dinamik, new Vector3(x, 0, z), dogu ? 0 : 180, new Dictionary<string, string> { ["govde"] = Sec(AracRenk) });
            sehir.Add(new Arac { go = go, x = x, z = z, hiz = 2.4f + (float)r.NextDouble() * 1.6f, yon = dogu ? 1 : -1, tip = tip });
        }
        void SehirGuncelle(float dt)
        {
            sehirT -= dt; if (sehirT <= 0) { sehirT = 1.4f + (float)r.NextDouble() * 2.2f; SehirAraci(); }
            for (int i = sehir.Count - 1; i >= 0; i--)
            {
                var a = sehir[i]; a.x += a.hiz * a.yon * dt; a.go.transform.localPosition = new Vector3(a.x, 0, a.z);
                if (Mathf.Abs(a.x) > 21) { Destroy(a.go); sehir.RemoveAt(i); }
            }
        }

        // ------------------------------------------------------------ İŞÇİLER (rıhtım ve saha şeritlerinde yürür)
        class Isci { public Transform t, bL, bR; public Vector3 hedef; public float hiz, bekle, faz; }
        readonly List<Isci> isciler = new();
        static readonly Vector2[] Bolge = { new(-9.5f, -0.5f), new(9.5f, -0.5f), new(-9.5f, -1.9f), new(9.5f, -1.9f), new(-9, -6.5f), new(9, -6.5f), new(-6.1f, -3.5f), new(3.1f, -9.5f) };
        Vector3 IsciHedef() { var a = Bolge[r.Next(Bolge.Length)]; var b = Bolge[r.Next(Bolge.Length)]; var t = (float)r.NextDouble(); return new Vector3(Mathf.Lerp(a.x, b.x, t), 0, Mathf.Lerp(a.y, b.y, t)); }
        void IsciUret(bool rastgele)
        {
            var renk = new Dictionary<string, string> { ["govde"] = Sec(Yelek), ["baret"] = Sec(Baret), ["ten"] = Sec(Ten) };
            var go = katalog.Uret("Isci", dinamik, IsciHedef(), 0, renk, 0.95f + (float)r.NextDouble() * 0.12f);
            isciler.Add(new Isci { t = go.transform, bL = go.transform.Find("BacakL"), bR = go.transform.Find("BacakR"), hedef = IsciHedef(), hiz = 0.55f + (float)r.NextDouble() * 0.25f, faz = (float)r.NextDouble() * 6 });
        }
        void IsciGuncelle(float dt)
        {
            foreach (var w in isciler)
            {
                if (w.bekle > 0) { w.bekle -= dt; Bacak(w, 0); continue; }
                var p = w.t.localPosition; var d = w.hedef - p; d.y = 0;
                if (d.magnitude < 0.05f) { w.hedef = IsciHedef(); w.bekle = r.NextDouble() < 0.4 ? 1 + (float)r.NextDouble() * 3 : 0; continue; }
                var adim = d.normalized * w.hiz * dt; w.t.localPosition = p + adim;
                w.t.localRotation = Quaternion.Slerp(w.t.localRotation, Quaternion.Euler(0, -Mathf.Atan2(d.z, d.x) * Mathf.Rad2Deg, 0), dt * 8);   // model +X'e bakar
                w.faz += dt * w.hiz * 11; Bacak(w, Mathf.Sin(w.faz) * 28);
            }
        }
        static void Bacak(Isci w, float aci) { if (w.bL) w.bL.localRotation = Quaternion.Euler(0, 0, aci); if (w.bR) w.bR.localRotation = Quaternion.Euler(0, 0, -aci); }

        // ------------------------------------------------------------ TEKNELER (limanın dışında yavaşça dolaşır)
        class Tekne { public Transform t; public Vector3 merkez; public float r, aci, hiz; }
        readonly List<Tekne> tekneler = new();
        void TekneUret(string ad, Vector3 merkez, float yaricap)
        {
            var go = katalog.Uret(ad, dinamik, merkez, 0, ad == "Balikci" ? new Dictionary<string, string> { ["govde"] = Sec(GemiGovde) } : null);
            tekneler.Add(new Tekne { t = go.transform, merkez = merkez, r = yaricap, aci = (float)r.NextDouble() * 6, hiz = 0.05f + (float)r.NextDouble() * 0.04f });
        }
        /// Teknelerin dolaşma alanı şehre göre (fiyortta karşı kıyı yakın, daha dar su).
        void TekneleriYerlestir()
        {
            var yer = Veri.meta.sehir != 0 ? new[] { (new Vector3(6, -0.4f, 8.5f), 3f), (new Vector3(-6, -0.4f, 9f), 3.5f), (new Vector3(-12, -0.42f, 6), 3f) }
                               : new[] { (new Vector3(6, -0.4f, 13), 4.5f), (new Vector3(-3, -0.4f, 17), 6f), (new Vector3(-10, -0.42f, 6), 3.5f) };
            for (int i = 0; i < tekneler.Count && i < yer.Length; i++) { tekneler[i].merkez = yer[i].Item1; tekneler[i].r = yer[i].Item2; }
        }
        void TekneGuncelle(float dt)
        {
            foreach (var k in tekneler)
            {
                k.aci += k.hiz * dt; var p = k.merkez + new Vector3(Mathf.Cos(k.aci) * k.r, Mathf.Sin(Time.time + k.aci) * 0.02f, Mathf.Sin(k.aci) * k.r * 0.6f);
                var ileri = new Vector3(-Mathf.Sin(k.aci), 0, Mathf.Cos(k.aci) * 0.6f);
                k.t.localPosition = p; k.t.localRotation = Quaternion.Euler(0, -Mathf.Atan2(ileri.z, ileri.x) * Mathf.Rad2Deg, Mathf.Sin(Time.time * 0.9f + k.aci) * 3);
            }
        }

        // ------------------------------------------------------------ test/geliştirme kancaları (Unity CLI script eval)
        public void Hizlandir(float sn) { for (float t = 0; t < sn; t += 0.05f) Sim.Adim(0.05); }
        public void ParaVer(double n) => Veri.para += n;
    }
}
