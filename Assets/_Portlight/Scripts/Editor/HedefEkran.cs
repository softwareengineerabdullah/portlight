using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static TS;

// Portlight hedef ekranı: Blender modelleri (Art/Models/*.fbx) + seçilebilir renk paleti (A/B/C).
// Eksenler: Unity +Z = deniz, −Z = kara; rıhtım kenarı z = 0. Menü: Portlight > Hedef Ekranı > Palet A/B/C
public static partial class HedefEkran
{
    const string MODEL = "Assets/_Portlight/Art/Models/";
    /// Oyun sahnesi kurulurken true: hareketli nesneler (ana gemi, yoldaki tırlar, asılı konteyner) eklenmez, saha konteynerleri listelenir.
    public static bool OyunModu; public static readonly List<GameObject> SahaListesi = new(); public static readonly List<GameObject> Vincler = new();

    // ------------------------------------------------------------ paletler: ad → (renk, gölge tonu)
    class Palet
    {
        public string ad; public Dictionary<string, (string, string)> renk;
        public string suSig, suDerin, gunes, ambUst, ambUfuk, ambAlt, gokUst, gokUfuk, gokAlt, sis; public Vector3 gunesAci; public float gunesGuc;
        public float poz, kontrast, doyg, sicak, bloom;
        public bool fiyort; public float sisBas = 70, sisSon = 170;
        public System.Action dekor;   // şehir 3-6 dekoru (HedefEkran.Sehirler.cs)
    }
    static readonly Palet A = new Palet   // Ege öğleden sonrası: daha derin koyular, daha temiz açıklar, belirgin değer kontrastı
    {
        ad = "A_Ege",
        renk = new()
        {
            ["beyaz"] = ("#F4F0E8", "#B6B3C6"), ["terra"] = ("#C1634A", "#7C4D66"), ["komur"] = ("#2E3140", "#1F2130"), ["petrol"] = ("#2C5E66", "#1D3D50"),
            ["cam"] = ("#9CC2CC", "#6F88A2"), ["beton"] = ("#E4DED4", "#AAA6BB"), ["rihtim"] = ("#CFC6B8", "#9893AB"), ["okra"] = ("#E1A944", "#A07A70"),
            ["celik"] = ("#9AA0AC", "#6E7288"), ["adacayi"] = ("#8DAF97", "#5F7E88"), ["gul"] = ("#E09D8E", "#A07E96"), ["lacivert"] = ("#3D557F", "#2A3556"),
            ["kum"] = ("#EADCC2", "#B5ADC2"), ["cimen"] = ("#A8BD8C", "#7D8E92"), ["tas"] = ("#B7AC9E", "#857F98"), ["asfalt"] = ("#B9B3AB", "#8B889E"), ["kopuk"] = ("#F2F4F0", "#C9D4D6"),
        },
        suSig = "#8FC6C0", suDerin = "#3B7884", gunes = "#FFF0DC", gunesAci = new Vector3(42, -58, 0), gunesGuc = 1.3f,
        ambUst = "#E6E2EA", ambUfuk = "#D6D8DE", ambAlt = "#9AAEB4", gokUst = "#E9C5B4", gokUfuk = "#EFE8DE", gokAlt = "#8FBFBE", sis = "#D8E2DE",
        poz = 0.12f, kontrast = 8, doyg = 4, sicak = 4, bloom = 0.22f,
    };
    static readonly Palet B = new Palet   // Sabah pasteli: yumuşak, düşük kontrast
    {
        ad = "B_Pastel",
        renk = new()
        {
            ["beyaz"] = ("#F2EEE7", "#BDBACB"), ["terra"] = ("#C9846E", "#977890"), ["komur"] = ("#474A58", "#33354A"), ["petrol"] = ("#4D7A7C", "#3A5A6C"),
            ["cam"] = ("#B4CDD2", "#8EA2B6"), ["beton"] = ("#E0DAD1", "#B0ADC0"), ["rihtim"] = ("#CDC5B9", "#A29EB2"), ["okra"] = ("#DABA7C", "#A99496"),
            ["celik"] = ("#AEB2BC", "#868AA0"), ["adacayi"] = ("#A3BBA8", "#7A949A"), ["gul"] = ("#DDAEA6", "#AE96AA"), ["lacivert"] = ("#66799A", "#4C5878"),
            ["kum"] = ("#E8DCC8", "#BAB6CA"), ["cimen"] = ("#BCC8A8", "#939FA6"), ["tas"] = ("#C2B9AD", "#9690A6"), ["asfalt"] = ("#C4BFB8", "#9A98AA"), ["kopuk"] = ("#F4F5F2", "#D2DADA"),
        },
        suSig = "#A6CEC8", suDerin = "#6F9FA6", gunes = "#FFF3E6", gunesAci = new Vector3(48, -60, 0), gunesGuc = 1.15f,
        ambUst = "#ECE6EA", ambUfuk = "#DCDDE0", ambAlt = "#A9B8BA", gokUst = "#EDD3C6", gokUfuk = "#F1EBE3", gokAlt = "#AFCBCA", sis = "#E0E6E2",
        poz = 0.22f, kontrast = -4, doyg = -6, sicak = 3, bloom = 0.15f,
    };
    static readonly Palet C = new Palet   // Altın saat: alçak sıcak güneş, uzun mor gölgeler, şeftali gökyüzü
    {
        ad = "C_AltinSaat",
        renk = new()
        {
            ["beyaz"] = ("#F6E8D8", "#A495B8"), ["terra"] = ("#C2553C", "#704664"), ["komur"] = ("#2F2E3F", "#201E2E"), ["petrol"] = ("#2E5A63", "#203650"),
            ["cam"] = ("#F2C79A", "#7E7FA0"), ["beton"] = ("#EAD9C6", "#A698B6"), ["rihtim"] = ("#D6C2AE", "#9888A8"), ["okra"] = ("#E9A43A", "#9E6E6E"),
            ["celik"] = ("#A49CA6", "#6E6886"), ["adacayi"] = ("#93A88A", "#5E6E84"), ["gul"] = ("#E8988A", "#9C7090"), ["lacivert"] = ("#3D4E7A", "#2A2E52"),
            ["kum"] = ("#EED7BA", "#AE9EBA"), ["cimen"] = ("#B2B686", "#7E7E92"), ["tas"] = ("#BCA894", "#857694"), ["asfalt"] = ("#BCAE9F", "#8A7E98"), ["kopuk"] = ("#FFF1E2", "#D8C9D2"),
        },
        suSig = "#A8BDB2", suDerin = "#4A6A80", gunes = "#FFC48C", gunesAci = new Vector3(24, -70, 0), gunesGuc = 1.35f,
        ambUst = "#C9B6D2", ambUfuk = "#E4C6BC", ambAlt = "#8A90A6", gokUst = "#E39A7E", gokUfuk = "#F6D8B6", gokAlt = "#7E9AA6", sis = "#EBCFB8",
        poz = 0.1f, kontrast = 6, doyg = 6, sicak = 10, bloom = 0.3f,
    };

    [MenuItem("Portlight/Hedef Ekranı/Palet A (Ege)")] public static void KurA() => Kur(A);
    [MenuItem("Portlight/Hedef Ekranı/Palet B (Pastel)")] public static void KurB() => Kur(B);
    [MenuItem("Portlight/Hedef Ekranı/Palet C (Altın Saat)")] public static void KurC() => Kur(C);
    public static void Kur(string harf) => Kur(harf == "A" ? A : harf == "B" ? B : C);
    public static void KurOyun() { OyunModu = true; SahaListesi.Clear(); Vincler.Clear(); try { Kur(A); } finally { OyunModu = false; } }

    static void Kur(Palet p)
    {
        Yeni("Portlight_" + p.ad);
        foreach (var kv in p.renk) Mat(kv.Key, kv.Value.Item1, kv.Value.Item2, kv.Key == "cam" ? 0.3f : 0.45f);
        Mat("isik", "#FFE2B0", "#FFE2B0", 0f, 0f, 2.4f);
        var su = new Material(Shader.Find("Tolak/Su")); su.SetColor("_Shallow", Hex(p.suSig)); su.SetColor("_Deep", Hex(p.suDerin)); su.SetFloat("_ShoreZ", 0.5f); su.SetFloat("_Fade", 16f); su.SetFloat("_GlintAmount", 0.14f);
        var suYol = $"Assets/Settings/K_Portlight_{p.ad}_Su.mat"; AssetDatabase.DeleteAsset(suYol); AssetDatabase.CreateAsset(su, suYol); M["su"] = su;

        // ---- deniz, köpük, kara
        K("su", new Vector3(0, -0.85f, 12), new Vector3(170, 1, 130));
        K("kopuk", new Vector3(0, -0.345f, 0.14f), new Vector3(22, 0.01f, 0.1f));
        K("beton", new Vector3(-0.5f, -0.3f, -7.6f), new Vector3(21, 0.6f, 13.2f));
        K("kum", new Vector3(-0.5f, -0.42f, -19), new Vector3(70, 0.6f, 10));
        K("cimen", new Vector3(-0.5f, -0.38f, -26), new Vector3(70, 0.6f, 6));
        for (int i = 0; i < 11; i++) Model("Rihtim", new Vector3(-10 + i * 2f, 0, -1), 0);
        // yol ve şerit düzeni (koyu asfalt şeritler sahayı okunur yapar)
        K("asfalt", new Vector3(-0.5f, 0.002f, -2.6f), new Vector3(20.6f, 0.004f, 1.0f));
        K("asfalt", new Vector3(-0.5f, 0.002f, -6.5f), new Vector3(20.6f, 0.004f, 1.6f));
        K("asfalt", new Vector3(-0.5f, 0.002f, -10.3f), new Vector3(20.6f, 0.004f, 1.0f));
        foreach (var x in new[] { -6.1f, -1.5f, 3.1f }) K("asfalt", new Vector3(x, 0.002f, -6.5f), new Vector3(0.9f, 0.004f, 7.2f));
        for (int i = 0; i < 20; i++) K("okra", new Vector3(-9.8f + i * 1.0f, 0.006f, -6.5f), new Vector3(0.45f, 0.004f, 0.05f));

        // ---- istif sahası: blok türleri (20'lik çift renk, 40'lık, soğutmalı, tank)
        Blok(0, 0, "20", "terra", "beyaz"); Blok(1, 0, "sog", "terra", "petrol"); Blok(2, 0, "40", "petrol", "adacayi"); Blok(3, 0, "20", "okra", "terra");
        Blok(0, 1, "40", "lacivert", "beyaz"); Blok(1, 1, "tank", "beyaz", "okra"); Blok(2, 1, "20", "gul", "beyaz");
        Model("SahaVinci", new Vector3(-8.4f + 2 * 4.6f + 1.28f, 0, -4.0f - 0.78f), 0);
        Model("Straddle", new Vector3(-3.6f, 0, -6.5f), 0); Model("Straddle", new Vector3(5.6f, 0, -6.6f), 180);
        Model("ReachStacker", new Vector3(5.6f, 0, -8.6f), 90);
        for (int i = 0; i < 2; i++) Kont("Konteyner", new Vector3(6.6f, i * 0.52f, -8.2f), 0, i == 0 ? "lacivert" : "terra");
        Kont("Konteyner40", new Vector3(7.3f, 0, -9.2f), 0, "adacayi");

        // ---- tren hattı (arka)
        for (int i = 0; i < 11; i++) Model("Ray", new Vector3(-10 + i * 2f, 0.004f, -11.6f), 0);
        Model("Lokomotif", new Vector3(6.2f, 0.05f, -11.6f), 0);
        string[] vagonYuk = { "terra", "petrol", "beyaz" };
        for (int i = 0; i < 3; i++)
        {
            float x = 3.9f - i * 2.75f; Model("Vagon", new Vector3(x, 0.05f, -11.6f), 0);
            if (i == 1) Kont("Konteyner40", new Vector3(x, 0.29f, -11.6f), 0, vagonYuk[i]);
            else { Kont("Konteyner", new Vector3(x - 0.63f, 0.29f, -11.6f), 0, vagonYuk[i]); Kont(i == 0 ? "KonteynerTank" : "Konteyner", new Vector3(x + 0.63f, 0.29f, -11.6f), 0, i == 0 ? "okra" : "gul"); }
        }
        // ---- depo, gümrük kapısı, ofis, yükler
        Model("Depo", new Vector3(-6.2f, 0, -13.4f), 0); Model("YukGrubu", new Vector3(-3.4f, 0, -12.8f), 0);
        Model("Gumruk", new Vector3(1.8f, 0, -13.4f), 0); Model("Ofis", new Vector3(8.8f, 0, -13.4f), 0);
        if (!OyunModu) { Model("Tir", new Vector3(1.8f, 0, -14.4f), 90); Kont("Konteyner", new Vector3(1.8f, 0.2f, -14.1f), 90, "okra"); }
        else { K("asfalt", new Vector3(-0.5f, -0.115f, -15.55f), new Vector3(70, 0.01f, 1.5f)); for (int i = 0; i < 24; i++) K("beyaz", new Vector3(-17f + i * 1.5f, -0.105f, -15.55f), new Vector3(0.6f, 0.004f, 0.05f)); }

        // ---- mendirek, kayalar, fener
        K("tas", new Vector3(11.5f, -0.35f, 2.6f), new Vector3(3.2f, 0.7f, 1.1f)); K("tas", new Vector3(13.2f, -0.35f, 4.6f), new Vector3(1.1f, 0.7f, 5.0f));
        foreach (var (x, z, ry) in new[] { (10.6f, 3.4f, 0f), (12.4f, 3.5f, 40f), (14.0f, 3.6f, 90f), (14.0f, 5.6f, 120f), (12.4f, 6.6f, 200f) }) Model("Kaya", new Vector3(x, -0.45f, z), ry, null, 0.9f);
        Model("Fener", new Vector3(13.2f, 0, 6.4f), 0);
        if (p.fiyort) Fiyort();
        p.dekor?.Invoke();

        // ---- gemiler ve tekneler
        if (!OyunModu) { var gemi = Model("Gemi", new Vector3(0.6f, -0.6f, 3.2f), 0); GemiYuk(gemi.transform, 0.95f, new[] { 2, 3, 0, 1, 3, 2, 3 }); }
        var g2 = Model("Gemi", new Vector3(-9.5f, -0.5f, 12.5f), 12, null, 0.8f); GemiYuk(g2.transform, 0.95f, new[] { 2, 2, 3, 3, 2, 3, 2 });
        Model("Romorkor", new Vector3(7.6f, -0.62f, 5.6f), -150); Model("Romorkor", new Vector3(-6.8f, -0.62f, 10.6f), 30);
        if (!OyunModu) { Model("Yelkenli", new Vector3(5.5f, -0.4f, p.fiyort ? 10.5f : 12.5f), 25); if (!p.fiyort) Model("Yelkenli", new Vector3(-1.5f, -0.4f, 17f), -35, null, 0.9f); Model("Balikci", new Vector3(-11.5f, -0.42f, 4.5f), 60); }
        else Model("MobilVinc", new Vector3(9.0f, 0, -1.6f), 200, "okra");
        Model("Samandira", new Vector3(8.6f, -0.42f, 8.4f), 0, "terra"); Model("Samandira", new Vector3(10.4f, -0.42f, 9.8f), 0, "adacayi");

        // ---- rıhtım vinçleri
        foreach (var (x, araba) in new[] { (-2.6f, 2.4f), (3.2f, 3.4f) })
        {
            var v = Model("Vinc", new Vector3(x, 0, -1.2f), 0); Vincler.Add(v);
            if (x > 0) foreach (var rd in v.GetComponentsInChildren<Renderer>()) { var ms = rd.sharedMaterials; for (int i = 0; i < ms.Length; i++) if (ms[i] == M["terra"]) ms[i] = M["petrol"]; rd.sharedMaterials = ms; }   // 2. vinç: petrol bom (çeşitlilik)
            var a = v.transform.Find("VincAraba"); if (a != null) a.localPosition = new Vector3(0, a.localPosition.y, araba);
        }
        if (!OyunModu) Kont("Konteyner", new Vector3(3.2f, 1.45f, 2.2f), 0, "okra");

        // ---- tırlar, direkler, ağaçlar
        if (!OyunModu) foreach (var (x, renk, tip) in new[] { (-6.0f, "petrol", "Konteyner"), (0.8f, "terra", "KonteynerSogutmali"), (6.5f, "", "") })
        {
            Model("Tir", new Vector3(x, 0, -2.55f), 0);
            if (tip != "") Kont(tip, new Vector3(x - 0.3f, 0.2f, -2.55f), 0, renk);
        }
        foreach (var x in new[] { -9.6f, -4.4f, 0.6f, 5.6f }) Model("Direk", new Vector3(x, 0, -2.0f), 90);
        foreach (var (x, z, h) in new[] { (-12.0f, -15.0f, 1.8f), (-11.2f, -14.6f, 1.2f), (11.8f, -15.2f, 2.0f), (12.6f, -14.4f, 1.4f), (-1.5f, -15.6f, 1.6f), (-0.8f, -15.1f, 1.1f) })
            Koni(h > 1.5f ? "petrol" : "adacayi", new Vector3(x, -0.12f, z), 0.38f, h);

        Ortam(p.gunes, p.gunesAci, p.gunesGuc, p.ambUst, p.ambUfuk, p.ambAlt, p.gokUst, p.gokUfuk, p.gokAlt, p.sis, p.sisBas, p.sisSon);
        Kamera(15.5f, new Vector3(1.6f, 0.4f, -2.2f));
        Post(p.poz, p.kontrast, p.doyg, p.sicak, p.bloom, 0.16f);
        AssetDatabase.SaveAssets();
        System.IO.Directory.CreateDirectory("Assets/_Portlight/Scenes");
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), $"Assets/_Portlight/Scenes/HedefEkran_{p.ad}.unity");
        Debug.Log($"Portlight hedef ekranı kuruldu: {p.ad}");
    }

    /// İstif bloğu: 3 sütun (x) × 4 sıra (z). tür: "20" iki renk, "40" (iki sütunu kaplar), "sog" soğutmalı, "tank".
    static void Blok(int bx, int bz, string tur, string r1, string r2)
    {
        sahaKaydi = true; try { BlokIc(bx, bz, tur, r1, r2); } finally { sahaKaydi = false; }
    }
    static void BlokIc(int bx, int bz, string tur, string r1, string r2)
    {
        float x0 = -8.4f + bx * 4.6f, z0 = -4.0f - bz * 3.4f; int taban = 2 + (bx + bz) % 2;
        for (int cz = 0; cz < 4; cz++)
        {
            float z = z0 - cz * 0.52f; int yuk = Mathf.Max(1, taban - (cz >= 3 ? 1 : 0));
            if (tur == "40")
            {
                for (int k = 0; k < yuk; k++) Kont("Konteyner40", new Vector3(x0 + 0.64f, k * 0.52f, z), 0, (k + cz) % 3 == 2 ? r2 : r1);
                for (int k = 0; k < Mathf.Max(1, yuk - 1); k++) Kont("Konteyner", new Vector3(x0 + 2 * 1.28f, k * 0.52f, z), 0, r2);
                continue;
            }
            for (int cx = 0; cx < 3; cx++)
            {
                int y2 = Mathf.Max(1, yuk - (cx == 2 && cz >= 2 ? 1 : 0));
                for (int k = 0; k < y2; k++)
                {
                    var x = x0 + cx * 1.28f; var tip = tur == "sog" ? "KonteynerSogutmali" : tur == "tank" ? "KonteynerTank" : "Konteyner";
                    Kont(tip, new Vector3(x, k * 0.52f, z), 0, cx % 2 == 0 ? r1 : r2);
                }
            }
        }
    }

    static void GemiYuk(Transform gemi, float guverte, int[] katlar)
    {
        string[] renk = { "terra", "petrol", "beyaz", "okra", "lacivert", "adacayi", "gul" };
        for (int sira = 0; sira < katlar.Length; sira++)
            for (int en = 0; en < 4; en++)
            {
                int kat = Mathf.Max(0, katlar[sira] - (en == 3 && sira % 2 == 0 ? 1 : 0));
                for (int k = 0; k < kat; k++)
                {
                    var c = Kont("Konteyner", Vector3.zero, 0, renk[(sira + (en / 2) * 3) % renk.Length]);
                    c.transform.SetParent(gemi, false); c.transform.localPosition = new Vector3(-3.3f + sira * 1.27f, guverte + k * 0.52f, -0.78f + en * 0.52f);
                }
            }
    }

    static bool sahaKaydi;
    static GameObject Kont(string tip, Vector3 p, float ry, string renk) { var o = Model(tip, p, ry, renk); if (OyunModu && sahaKaydi) SahaListesi.Add(o); return o; }

    static GameObject Model(string ad, Vector3 p, float ry, string govde = null, float olcek = 1f)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL + ad + ".fbx");
        if (pf == null) { Debug.LogWarning("Model yok: " + ad); return new GameObject(ad); }
        var o = (GameObject)PrefabUtility.InstantiatePrefab(pf); o.transform.SetParent(Kok, false);
        o.transform.localPosition = p; o.transform.localRotation = Quaternion.Euler(0, ry, 0); o.transform.localScale = Vector3.one * olcek;
        foreach (var rd in o.GetComponentsInChildren<Renderer>())
        {
            var ms = rd.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                var n = ms[i] != null ? ms[i].name.Replace("P_", "") : "beyaz";
                if (n == "govde") n = govde ?? "terra";
                if (M.TryGetValue(n, out var m)) ms[i] = m;
            }
            rd.sharedMaterials = ms;
        }
        return o;
    }
}
