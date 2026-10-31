using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static TS;

// Şehir 3-6 görünüm önerileri (GDD §7.1): Mercan Adası, Çöl Limanı, Kanal Şehri, Teras Kıyısı.
// Liman düzeni aynı; değişen palet ve karşı kıyı / arka plan dekoru. Abdullah onayından sonra oyun sahnesine bağlanır.
// Menü: Portlight > Şehir Görünümleri > ...
public static partial class HedefEkran
{
    static Dictionary<string, (string, string)> Renk(string beyaz, string terra, string komur, string petrol, string cam, string beton, string rihtim, string okra, string celik,
        string adacayi, string gul, string lacivert, string kum, string cimen, string tas, string asfalt, string kopuk, string golge)
    {
        // gölge tonu: her rengin, şehrin gölge rengine doğru koyulaşmış hâli
        var g = Hex(golge); string G(string h) { var c = Hex(h); var x = Color.Lerp(c * 0.62f, g, 0.35f); return "#" + ColorUtility.ToHtmlStringRGB(x); }
        var d = new Dictionary<string, (string, string)>();
        void E(string ad, string h) => d[ad] = (h, G(h));
        E("beyaz", beyaz); E("terra", terra); E("komur", komur); E("petrol", petrol); E("cam", cam); E("beton", beton); E("rihtim", rihtim); E("okra", okra); E("celik", celik);
        E("adacayi", adacayi); E("gul", gul); E("lacivert", lacivert); E("kum", kum); E("cimen", cimen); E("tas", tas); E("asfalt", asfalt); E("kopuk", kopuk);
        return d;
    }

    // 3 · Mercan Adası: turkuaz sığ su, mercan, palmiye yeşili, öğle güneşi
    static readonly Palet S3 = new Palet
    {
        ad = "S3_MercanAdasi", sisBas = 80, sisSon = 190,
        renk = Renk("#F7F3EA", "#E07A5F", "#2F3A40", "#1F7A7A", "#9ED8D6", "#EDE5D4", "#DCD1BE", "#F2B84B", "#9AA6AC", "#5E9E6E", "#F0A49A", "#2E5C8A", "#F1E2C2", "#6FAF7A", "#D4C4AA", "#C2BCB0", "#FFFFFF", "#6E7FA6"),
        suSig = "#7FE0D6", suDerin = "#1C8AA0", gunes = "#FFF2DA", gunesAci = new Vector3(52, -50, 0), gunesGuc = 1.35f,
        ambUst = "#E4EEF0", ambUfuk = "#DCE6E4", ambAlt = "#9CC4C0", gokUst = "#86CBE3", gokUfuk = "#F4F0E2", gokAlt = "#9FE0DA", sis = "#E4F2EE",
        poz = 0.12f, kontrast = 8, doyg = 10, sicak = 5, bloom = 0.2f, dekor = MercanDekor,
    };
    // 4 · Çöl Limanı: altın kum, kerpiç, hurma, sıcak ışık
    static readonly Palet S4 = new Palet
    {
        ad = "S4_ColLimani", sisBas = 75, sisSon = 175,
        renk = Renk("#F4EBDD", "#C26A3D", "#2B2A38", "#2A5F6E", "#D8C7A0", "#EADBC0", "#D9C6A6", "#E3A43A", "#A89C8E", "#93A070", "#D99A7A", "#2C3E6B", "#EBD3A2", "#E2C48C", "#CFA56E", "#C6B79E", "#F6E9CC", "#8A6E8A"),
        suSig = "#78BEC2", suDerin = "#245E7A", gunes = "#FFE4BC", gunesAci = new Vector3(46, -62, 0), gunesGuc = 1.4f,
        ambUst = "#EEE2D6", ambUfuk = "#EAD6BE", ambAlt = "#B8A28A", gokUst = "#9CC3DA", gokUfuk = "#F6E2C0", gokAlt = "#E0C29A", sis = "#F0DEC0",
        poz = 0.1f, kontrast = 8, doyg = 4, sicak = 12, bloom = 0.22f, dekor = ColDekor,
    };
    // 5 · Kanal Şehri: gri-mavi, tuğla, sis
    static readonly Palet S5 = new Palet
    {
        ad = "S5_KanalSehri", sisBas = 66, sisSon = 128,
        renk = Renk("#ECEDEE", "#9E4A3A", "#2A2F38", "#3E5F6E", "#B8C8D2", "#D8DADA", "#C2C5C5", "#C99A48", "#8E98A2", "#7E9488", "#B98C86", "#34465E", "#CBC8C0", "#7C9278", "#8E9296", "#A2A6AA", "#F0F2F2", "#5E6A86"),
        suSig = "#93AEB4", suDerin = "#3A5566", gunes = "#F4F0E6", gunesAci = new Vector3(38, -55, 0), gunesGuc = 1.05f,
        ambUst = "#DEE2E6", ambUfuk = "#D6DADB", ambAlt = "#98A6AC", gokUst = "#B4C2CC", gokUfuk = "#E6E8E6", gokAlt = "#A2B4BA", sis = "#D9DEDE",
        poz = 0.18f, kontrast = 2, doyg = -10, sicak = -2, bloom = 0.12f, dekor = KanalDekor,
    };
    // 6 · Teras Kıyısı: yeşim teraslar, beyaz duvar, kırmızı lake çatı, puslu dağlar
    static readonly Palet S6 = new Palet
    {
        ad = "S6_TerasKiyisi", sisBas = 70, sisSon = 160,
        renk = Renk("#F3F0E8", "#B23A30", "#2B2D33", "#2C6B66", "#A9D0C8", "#E4E0D6", "#D2CCBF", "#D9A53E", "#98A0A6", "#5FA08A", "#D98C86", "#2E4870", "#E3D9C2", "#6FA57E", "#ABA698", "#B6B2AA", "#F8F8F4", "#5E6E8A"),
        suSig = "#8ECABE", suDerin = "#2A6E78", gunes = "#FFF0DA", gunesAci = new Vector3(44, -58, 0), gunesGuc = 1.25f,
        ambUst = "#E6EEEA", ambUfuk = "#DDE6E0", ambAlt = "#9ABFB4", gokUst = "#BFD8D0", gokUfuk = "#F2EEE2", gokAlt = "#9CCFC6", sis = "#E2EEE8",
        poz = 0.14f, kontrast = 6, doyg = 2, sicak = 2, bloom = 0.16f, dekor = TerasDekor,
    };

    [MenuItem("Portlight/Şehir Görünümleri/3 Mercan Adası")] public static void KurS3() => Kur(S3);
    [MenuItem("Portlight/Şehir Görünümleri/4 Çöl Limanı")] public static void KurS4() => Kur(S4);
    [MenuItem("Portlight/Şehir Görünümleri/5 Kanal Şehri")] public static void KurS5() => Kur(S5);
    [MenuItem("Portlight/Şehir Görünümleri/6 Teras Kıyısı")] public static void KurS6() => Kur(S6);
    public static void KurSehir(int n) => Kur(n == 3 ? S3 : n == 4 ? S4 : n == 5 ? S5 : S6);

    // ------------------------------------------------------------ ortak parçalar
    /// Palmiye: hafif eğik gövde + aşağı sarkan düz yapraklar.
    static void Palmiye(Vector3 p, float h, float ry, string yaprak = "adacayi")
    {
        var t = Buyut(G("Palmiye", p, ry));
        for (int i = 0; i < 4; i++) P(PrimitiveType.Cylinder, "tas", new Vector3(i * 0.06f, h * (i + 0.5f) / 4, 0), new Vector3(0.16f - i * 0.02f, h / 8, 0.16f - i * 0.02f), new Vector3(0, 0, -4), t);
        for (int i = 0; i < 6; i++) P(PrimitiveType.Cube, yaprak, new Vector3(0.24f, h + 0.05f, 0), new Vector3(1.1f, 0.04f, 0.28f), new Vector3(0, i * 60, -24), t);
    }
    /// Kerpiç ev: kutu + kubbe ya da düz dam + kemerli kapı izi.
    static void Kerpic(Vector3 p, float en, float boy, float yuk, bool kubbe, string renk = "beyaz")
    {
        var e = Buyut(G("Kerpic", p, 0));
        K(renk, new Vector3(0, yuk / 2, 0), new Vector3(en, yuk, boy), 0, e);
        K("kum", new Vector3(0, yuk + 0.05f, 0), new Vector3(en + 0.1f, 0.1f, boy + 0.1f), 0, e);
        if (kubbe) P(PrimitiveType.Sphere, renk, new Vector3(0, yuk + 0.05f, 0), new Vector3(en * 0.6f, en * 0.45f, en * 0.6f), default, e);
        K("komur", new Vector3(0, 0.28f, -boy / 2 - 0.005f), new Vector3(0.26f, 0.5f, 0.01f), 0, e);
    }
    /// Kanal evi: dar, yüksek, beşik çatılı; cephede iki sıra pencere.
    static void KanalEvi(Vector3 p, float en, float yuk, string renk, float ry = 0)
    {
        var e = Buyut(G("KanalEvi", p, ry)); float boy = 1.4f;
        K(renk, new Vector3(0, yuk / 2, 0), new Vector3(en, yuk, boy), 0, e);
        float w = boy / 1.414f + 0.05f; P(PrimitiveType.Cube, "komur", new Vector3(0, yuk, 0), new Vector3(en + 0.06f, w, w), new Vector3(45, 0, 0), e);
        for (int kat = 0; kat < 2; kat++) for (int i = -1; i <= 1; i += 2) K("cam", new Vector3(i * en * 0.22f, yuk * (0.35f + kat * 0.3f), -boy / 2 - 0.005f), new Vector3(en * 0.2f, yuk * 0.14f, 0.01f), 0, e);
    }
    /// Teras basamakları: üst üste küçülen levhalar (yan yüz taş, üst yüz yeşil) + üstte çay sıraları.
    static void Teras(Vector3 p, float en, float boy, int kat, float ry, int tohum)
    {
        var t = Buyut(G("Teras", p, ry)); var r = new System.Random(tohum);
        for (int i = 0; i < kat; i++)
        {
            float k = 1 - i * 0.16f, y = i * 0.9f;
            K("tas", new Vector3(0, y + 0.4f, i * 0.9f), new Vector3(en * k, 0.8f, boy * k), 0, t);
            K("cimen", new Vector3(0, y + 0.82f, i * 0.9f), new Vector3(en * k - 0.1f, 0.06f, boy * k - 0.1f), 0, t);
            for (int s = 0; s < 3; s++) K("adacayi", new Vector3(0, y + 0.92f, i * 0.9f - boy * k * 0.3f + s * boy * k * 0.3f), new Vector3(en * k - 0.6f, 0.14f, 0.18f), 0, t);
        }
    }
    /// Lake çatılı yapı: beyaz gövde + kenarları taşan kırmızı çatı katmanları.
    static void LakeYapi(Vector3 p, float en, int kat, float ry = 0)
    {
        var e = Buyut(G("Lake", p, ry)); float y = 0;
        for (int i = 0; i < kat; i++)
        {
            float g = en * (1 - i * 0.18f); K("beyaz", new Vector3(0, y + 0.45f, 0), new Vector3(g * 0.8f, 0.9f, g * 0.8f), 0, e);
            K("terra", new Vector3(0, y + 0.95f, 0), new Vector3(g * 1.15f, 0.1f, g * 1.15f), 0, e);
            K("terra", new Vector3(0, y + 1.05f, 0), new Vector3(g * 0.85f, 0.1f, g * 0.85f), 0, e); y += 1.1f;
        }
        Koni("okra", new Vector3(0, y, 0), 0.1f, 0.5f, 6, e);
    }

    // ------------------------------------------------------------ şehir dekorları
    // Abdullah (31 Ekim 2026): "biraz küçükler, büyütelim" → öğeler OLC kat büyük, aralar da o kadar açık.
    // genis: oyun sahnesinde ek iskeleler batıya uzadığı için kıyılar batıya doğru uzar.
    const float OLC = 1.6f;
    static bool genisDekor;
    static float BX => genisDekor ? -32 : 0; static float EK => genisDekor ? 64 : 0;
    static Transform Buyut(Transform t) { t.localScale = Vector3.one * OLC; return t; }
    /// Oyun sahnesine şehir dekoru (kapalı kök). sehir: 2-5 (Mercan, Çöl, Kanal, Teras).
    public static GameObject SehirDekor(int sehir)
    {
        var eski = Kok; var kok = new GameObject("Sehir" + (sehir + 1) + "Dekor").transform; kok.SetParent(eski, false); Kok = kok; genisDekor = true;
        try { (sehir == 2 ? (System.Action)MercanDekor : sehir == 3 ? ColDekor : sehir == 4 ? KanalDekor : TerasDekor)(); } finally { Kok = eski; genisDekor = false; }
        kok.gameObject.SetActive(false); return kok.gameObject;
    }
    public static Dictionary<string, (string, string)> SehirRenk(int sehir) => sehir switch { 2 => S3.renk, 3 => S4.renk, 4 => S5.renk, 5 => S6.renk, 1 => FiyortRenk, _ => A.renk };
    /// Şehrin öğle ışığı (gün döngüsü bu kareyle tonlanır).
    public static Portlight.GunDongusu.Kare SehirOgle(int sehir)
    {
        var p = sehir == 2 ? S3 : sehir == 3 ? S4 : sehir == 4 ? S5 : S6;
        return new Portlight.GunDongusu.Kare { saat = 13, gunes = Hex(p.gunes), gunesGuc = p.gunesGuc, yukseklik = p.gunesAci.x, yon = p.gunesAci.y, ambUst = Hex(p.ambUst), ambUfuk = Hex(p.ambUfuk), ambAlt = Hex(p.ambAlt),
            gokUst = Hex(p.gokUst), gokUfuk = Hex(p.gokUfuk), gokAlt = Hex(p.gokAlt), sis = Hex(p.sis), suSig = Hex(p.suSig), suDerin = Hex(p.suDerin), gece = 0, geceRenk = Color.white, pozlama = p.poz };
    }

    static void MercanDekor()
    {
        // karşı kıyıda alçak yeşil adalar (palmiyeli), kumsallar; limanın arkasında kumsal ve palmiye sırası
        System.Action<Vector3, float> palmiye = (d, h) => { if (h > 1.5f) Palmiye(d, 1.2f + h, (int)(d.x * 37) % 360); };
        Yamac(new Vector3(-2 + BX, -0.85f, 21), 0, 40 + EK, 10, 4.5f, 5, false, palmiye);
        Yamac(new Vector3(26, -0.85f, 16), 0, 20, 8, 3.5f, 9, false, palmiye);
        K("kum", new Vector3(-2 + BX, -0.62f, 15.8f), new Vector3(38 + EK, 0.5f, 1.8f)); K("kum", new Vector3(26, -0.62f, 11.8f), new Vector3(18, 0.5f, 1.6f));
        var r = new System.Random(4); int n = genisDekor ? 12 : 7;
        for (int i = 0; i < n; i++) Palmiye(new Vector3(-16 + BX * 1.2f + i * 5.6f + (float)r.NextDouble(), -0.4f, 16.2f + (float)r.NextDouble() * 0.5f), 2.2f + (float)r.NextDouble() * 1.2f, r.Next(360));
        K("kum", new Vector3(-0.5f + BX, -0.4f, -22.7f), new Vector3(70 + EK, 0.62f, 12.6f));
        for (int i = 0; i < (genisDekor ? 14 : 10); i++) Palmiye(new Vector3(-26 + BX * 1.4f + i * 6.4f + (float)r.NextDouble() * 1.5f, -0.1f, -18f - (float)r.NextDouble() * 4), 2 + (float)r.NextDouble(), r.Next(360));
        foreach (var (x, z) in new[] { (-6f, 8f), (8f, 9.5f), (12f, 12f), (-11f, 11f) }) Model("Kaya", new Vector3(x, -0.6f, z), r.Next(360), "gul", 0.9f);
    }
    static void ColDekor()
    {
        // karşı kıyıda yumuşak kum tepeleri, kerpiç mahalle; limanın arkasında hurmalar ve kerpiç depolar
        Yamac(new Vector3(BX, -0.85f, 24), 0, 70 + EK, 12, 5f, 13, true, (d, h) => { });
        K("kum", new Vector3(2 + BX / 2, -0.5f, 15.6f), new Vector3(30 + EK / 2, 0.7f, 3.4f));
        var r = new System.Random(6); int n = genisDekor ? 9 : 6;
        for (int i = 0; i < n; i++) Kerpic(new Vector3(-8 + BX / 2 + i * 3.4f, -0.15f, 16.2f + (i % 2) * 0.9f), 1.3f + (float)r.NextDouble() * 0.5f, 1.2f, 0.9f + (float)r.NextDouble() * 0.8f, i % 3 == 1, i % 4 == 0 ? "kum" : "beyaz");
        for (int i = 0; i < n - 1; i++) Palmiye(new Vector3(-9 + BX / 2 + i * 4.2f, -0.15f, 14.6f), 2.4f + (float)r.NextDouble(), r.Next(360));
        K("kum", new Vector3(-0.5f + BX, -0.4f, -22.7f), new Vector3(70 + EK, 0.62f, 12.6f));
        for (int i = 0; i < (genisDekor ? 8 : 5); i++) Kerpic(new Vector3(-24 + BX * 1.4f + i * 11f, -0.1f, -20f), 2.4f, 2f, 1.4f, i % 2 == 0, "beyaz");
        for (int i = 0; i < (genisDekor ? 10 : 7); i++) Palmiye(new Vector3(-28 + BX * 1.4f + i * 8f + (float)r.NextDouble() * 2, -0.1f, -24 - (float)r.NextDouble() * 2), 2.6f, r.Next(360));
    }
    static void KanalDekor()
    {
        // karşı kıyıda sıra sıra tuğla kanal evleri, arkada gri tepeler; limanın arkasında ev sırası
        Yamac(new Vector3(BX, -0.85f, 27), 0, 74 + EK, 10, 4f, 21, false);
        K("tas", new Vector3(2 + BX, -0.45f, 15.8f), new Vector3(44 + EK, 0.8f, 3.4f));
        string[] r = { "terra", "beyaz", "komur", "gul", "terra", "okra", "beyaz", "terra" }; var rr = new System.Random(8);
        for (int i = 0; i < (genisDekor ? 22 : 13); i++) KanalEvi(new Vector3(-16 + BX * 1.4f + i * 3.1f, -0.05f, 16.8f), 1.7f, 2.2f + (float)rr.NextDouble() * 1.4f, r[i % r.Length]);
        K("cimen", new Vector3(-0.5f + BX, -0.4f, -22.7f), new Vector3(70 + EK, 0.62f, 12.6f));
        for (int i = 0; i < (genisDekor ? 16 : 11); i++) KanalEvi(new Vector3(-26 + BX * 1.4f + i * 5f, -0.1f, -20f), 2.2f, 2.4f + (float)rr.NextDouble() * 1.6f, r[(i + 3) % r.Length], 180);
        K("tas", new Vector3(17, 0.2f, 1.5f), new Vector3(1.4f, 0.3f, 6f));
    }
    static void TerasDekor()
    {
        // karşı kıyıda teraslı yeşim tepeler, lake çatılı yapılar; arkada puslu yüksek dağ
        Yamac(new Vector3(BX, -0.85f, 32), 0, 80 + EK, 14, 12f, 31);
        int n = genisDekor ? 6 : 4;
        for (int i = 0; i < n; i++) Teras(new Vector3(-14 + BX + i * 10.5f, -0.6f, 17.5f), 6f, 3.2f, 4 + i % 2, 0, i);
        for (int i = 0; i < n - 1; i++) LakeYapi(new Vector3(-9 + BX + i * 10.5f, -0.1f, 15.4f), 1.6f, 2 + i % 2);
        K("cimen", new Vector3(-0.5f + BX, -0.4f, -22.7f), new Vector3(70 + EK, 0.62f, 12.6f));
        for (int i = 0; i < (genisDekor ? 5 : 4); i++) Teras(new Vector3(-24 + BX * 1.4f + i * 15f, -0.2f, -20.5f), 9f, 4f, 3, 180, 20 + i);
        for (int i = 0; i < 3; i++) LakeYapi(new Vector3(-18 + i * 16f, -0.1f, -17.8f), 2f, 3, 180);
    }
}
