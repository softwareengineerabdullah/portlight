using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static TS;

// Şehir 2 "Kuzey Fiyordu" görünüm seçenekleri (M3 adım 10): buz mavisi su, koyu yeşil yamaçlar, kırmızı ahşap evler.
// Liman düzeni şehir 1 ile aynı; değişen palet, karşı kıyıdaki sarp yamaçlar, çam, kar ve yüzen buz.
// Menü: Portlight > Fiyort Seçenekleri > F1/F2/F3
public static partial class HedefEkran
{
    static readonly Dictionary<string, (string, string)> FiyortRenk = new()
    {
        ["beyaz"] = ("#EEF1F2", "#A7B0C4"), ["terra"] = ("#A63E2E", "#5C3046"), ["komur"] = ("#262D38", "#1A1F2C"), ["petrol"] = ("#24505A", "#183648"),
        ["cam"] = ("#A9C8D4", "#71879E"), ["beton"] = ("#DADDDC", "#9EA5B8"), ["rihtim"] = ("#C0C4C3", "#8E93A8"), ["okra"] = ("#D9A441", "#957266"),
        ["celik"] = ("#8E99A6", "#636C84"), ["adacayi"] = ("#6F8F84", "#4B6478"), ["gul"] = ("#C98C86", "#8E7090"), ["lacivert"] = ("#34496B", "#232F4E"),
        ["kum"] = ("#C8C6BE", "#9294A8"), ["cimen"] = ("#4D6A57", "#2C4250"), ["tas"] = ("#7C848C", "#4C5268"), ["asfalt"] = ("#A6AAAC", "#7E8296"), ["kopuk"] = ("#F4F7F8", "#BCCAD6"),
    };
    static readonly Palet F1 = new Palet   // Sabah sisi: alçak bulut, düşük kontrast, yamaçlar sisin içinden belirir
    {
        ad = "F1_SabahSisi", renk = FiyortRenk, fiyort = true, sisBas = 74, sisSon = 104,
        suSig = "#9DC4C8", suDerin = "#34626F", gunes = "#F3F0EA", gunesAci = new Vector3(38, -52, 0), gunesGuc = 1.05f,
        ambUst = "#DCE3E8", ambUfuk = "#D5DCDF", ambAlt = "#8FA6AE", gokUst = "#C3D0D8", gokUfuk = "#E8EDEE", gokAlt = "#9DBCC2", sis = "#DDE5E8",
        poz = 0.2f, kontrast = 0, doyg = -8, sicak = -6, bloom = 0.14f,
    };
    static readonly Palet F2 = new Palet   // Berrak öğle: soğuk temiz ışık, keskin kar, belirgin kırmızı evler
    {
        ad = "F2_BerrakOgle", renk = FiyortRenk, fiyort = true, sisBas = 75, sisSon = 175,
        suSig = "#8CC0C6", suDerin = "#285867", gunes = "#FFF7EC", gunesAci = new Vector3(44, -56, 0), gunesGuc = 1.3f,
        ambUst = "#D8E2EC", ambUfuk = "#D2D9DE", ambAlt = "#86A0AA", gokUst = "#9FBCD2", gokUfuk = "#E6EEF1", gokAlt = "#88B2BC", sis = "#D6E2E8",
        poz = 0.1f, kontrast = 10, doyg = 0, sicak = -4, bloom = 0.16f,
    };
    static readonly Palet F3 = new Palet   // Kutup akşamı: alçak pembe güneş, mor gölgeler, karda sıcak ışık
    {
        ad = "F3_KutupAksami", renk = FiyortRenk, fiyort = true, sisBas = 66, sisSon = 150,
        suSig = "#A3B6BE", suDerin = "#3A5272", gunes = "#FFC8A6", gunesAci = new Vector3(20, -66, 0), gunesGuc = 1.3f,
        ambUst = "#AEB2CE", ambUfuk = "#D8C2C4", ambAlt = "#7C86A2", gokUst = "#8E9CC4", gokUfuk = "#F1CDB8", gokAlt = "#7D97AE", sis = "#DCC8C6",
        poz = 0.1f, kontrast = 6, doyg = 2, sicak = 2, bloom = 0.3f,
    };

    [MenuItem("Portlight/Fiyort Seçenekleri/F1 Sabah Sisi")] public static void KurF1() => Kur(F1);
    [MenuItem("Portlight/Fiyort Seçenekleri/F2 Berrak Öğle")] public static void KurF2() => Kur(F2);
    [MenuItem("Portlight/Fiyort Seçenekleri/F3 Kutup Akşamı")] public static void KurF3() => Kur(F3);
    public static void KurFiyort(int n) => Kur(n == 1 ? F1 : n == 2 ? F2 : F3);

    /// Oyun sahnesine şehir 2 dekoru: "Sehir2Dekor" kökü altında, kapalı. Ek iskeleler batıya uzadığı için kıyılar geniş.
    public static GameObject FiyortDekor()
    {
        var eski = Kok; var kok = new GameObject("Sehir2Dekor").transform; kok.SetParent(eski, false); Kok = kok;
        try { Fiyort(true); } finally { Kok = eski; }
        kok.gameObject.SetActive(false); return kok.gameObject;
    }
    /// Şehir paletleri (renk, gölge tonu): 0 Ege (A), 1 fiyort.
    public static Dictionary<string, (string, string)> PaletRenk(int sehir) => sehir == 1 ? FiyortRenk : A.renk;

    static void Fiyort(bool genis = false)
    {
        // karşı kıyı (uzun sırt), sağda limana sokulan burun, solda ve arkada kapanan duvarlar → kanal hissi
        float bx = genis ? -32 : 0, ek = genis ? 64 : 0;
        Yamac(new Vector3(2 + bx, -0.85f, 21.5f), 0, 70 + ek, 14, 10f, 3);
        Yamac(new Vector3(21.5f, -0.85f, 10), 90, 24, 12, 7.5f, 11);
        Yamac(new Vector3(genis ? -96 : -30, -0.85f, 10), -90, 34, 14, 9f, 17);
        Yamac(new Vector3(bx, -0.85f, -36), 180, 90 + ek, 16, 9f, 23);

        // karşı kıyıda düzlük + kırmızı ahşap kayıkhaneler, iskele
        K("kum", new Vector3(3, -0.45f, 14.2f), new Vector3(13, 0.8f, 2.2f));
        foreach (var (x, ry, gen) in new[] { (-0.6f, 0f, 1.1f), (0.9f, 0f, 0.9f), (3.4f, 0f, 1.2f), (5.0f, 0f, 0.9f), (7.6f, 0f, 1.0f) }) Ev(new Vector3(x - 1, -0.05f, 14.6f), ry, gen);
        K("tas", new Vector3(2.4f, -0.3f, 12.2f), new Vector3(0.5f, 0.12f, 2.2f));
        K("kum", new Vector3(15.6f, -0.45f, 2.4f), new Vector3(2.2f, 0.8f, 5f)); Ev(new Vector3(15.6f, -0.05f, 1.4f), 90, 1.0f); Ev(new Vector3(15.7f, -0.05f, 3.2f), 90, 0.85f);   // burnun dibinde iki ev

        // limanın arkası: kum yerine çam ormanı
        K("cimen", new Vector3(-0.5f, -0.4f, -22.7f), new Vector3(70, 0.62f, 12.6f));   // şehir yolu (z −15.55) açıkta kalır
        var ra = new System.Random(3);
        for (int i = 0; i < 70; i++)
        {
            float x = -30 + (float)ra.NextDouble() * 60, z = -17f - (float)ra.NextDouble() * 10; if (z > -17.8f && x > -12 && x < 12 && ra.NextDouble() < 0.6) continue;
            float h = 0.9f + (float)ra.NextDouble() * 1.1f; Koni(ra.NextDouble() < 0.7 ? "cimen" : "petrol", new Vector3(x, -0.1f, z), 0.26f + h * 0.12f, h, 6, null, ra.Next(360));
        }

        // yüzen buz parçaları
        var r = new System.Random(7);
        foreach (var (x, z) in new[] { (-4f, 8f), (-2.5f, 11f), (7.5f, 9.5f), (10f, 11.5f), (-8f, 7.5f), (1.5f, 8.5f), (12.5f, 10.5f) })
            Koni("kopuk", new Vector3(x, -0.86f, z), 0.35f + (float)r.NextDouble() * 0.55f, 0.12f, 5 + r.Next(3), null, r.Next(360));
    }

    /// Kırmızı ahşap ev: gövde + beyaz köşe + koyu beşik çatı.
    static void Ev(Vector3 p, float ry, float gen)
    {
        var e = G("Ev", p, ry);
        K("terra", new Vector3(0, 0.36f, 0), new Vector3(gen, 0.72f, 0.8f), 0, e);
        K("beyaz", new Vector3(0, 0.3f, 0.401f), new Vector3(0.26f, 0.42f, 0.01f), 0, e);
        float w = 0.8f / 1.414f + 0.06f;
        P(PrimitiveType.Cube, "komur", new Vector3(0, 0.72f, 0), new Vector3(gen + 0.12f, w, w), new Vector3(45, 0, 0), e);
    }

    /// Düz yüzeyli sarp yamaç: yerel −z suya bakar (kıyıda dik duvar), içeri doğru yükselir.
    /// Yüzeyler eğimine ve yüksekliğine göre kaya / çam yeşili / kar olarak boyanır; düz yeşil yüzlere çam dikilir.
    static void Yamac(Vector3 merkez, float ry, float en, float boy, float yuk, int tohum, bool kar = true, System.Action<Vector3, float> agac = null)
    {
        int nx = Mathf.Max(8, (int)(en / 1.7f)), nz = Mathf.Max(6, (int)(boy / 1.5f));
        var r = new System.Random(tohum); var nokta = new Vector3[nx + 1, nz + 1];
        for (int i = 0; i <= nx; i++)
            for (int j = 0; j <= nz; j++)
            {
                float u = i / (float)nx, v = j / (float)nz;
                float jx = (i == 0 || i == nx) ? 0 : (float)(r.NextDouble() - 0.5) * 0.6f, jz = (j == 0 || j == nz) ? 0 : (float)(r.NextDouble() - 0.5) * 0.6f;
                float x = (u - 0.5f) * en + jx * en / nx, z = (v - 0.5f) * boy + jz * boy / nz;
                float gurultu = 0.7f + 0.6f * Mathf.PerlinNoise(tohum * 3.1f + x * 0.11f, z * 0.13f);
                float y = yuk * (0.1f + 0.9f * Mathf.Pow(v, 0.75f)) * (0.88f + 0.24f * (float)r.NextDouble()) * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Lerp(0.04f, 0.96f, u)), 0.35f) * gurultu;
                if (j == 0 || i == 0 || i == nx) y = -0.6f;
                nokta[i, j] = new Vector3(x, y, z);
            }

        var kok = G("Yamac", merkez, ry); var dunya = Quaternion.Euler(0, ry, 0);
        var v3 = new List<Vector3>(); var alt = new[] { new List<int>(), new List<int>(), new List<int>() };   // 0 kaya, 1 kar, 2 yeşil
        void Ucgen(Vector3 a, Vector3 b, Vector3 c)
        {
            var n = Vector3.Cross(b - a, c - a).normalized; float ort = (a.y + b.y + c.y) / 3f;
            int tur = ort > yuk * 0.74f && n.y > 0.45f ? 1 : n.y > 0.7f && ort < yuk * 0.7f ? 2 : 0;
            if (!kar && tur == 1) tur = 2;
            int k = v3.Count; v3.Add(a); v3.Add(b); v3.Add(c); alt[tur].AddRange(new[] { k, k + 1, k + 2 });
            if (tur == 2 && ort > 0.3f && r.NextDouble() < 0.55)
            {
                var m = (a + b + c) / 3f; var d = merkez + dunya * m; float h = 0.9f + (float)r.NextDouble() * 0.9f;
                if (agac != null) { agac(d, h); return; }
                Koni(r.NextDouble() < 0.7 ? "cimen" : "petrol", d + new Vector3(0, -0.05f, 0), 0.26f + h * 0.12f, h, 6, null, r.Next(360));
            }
        }
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                var a = nokta[i, j]; var b = nokta[i + 1, j]; var c = nokta[i + 1, j + 1]; var d = nokta[i, j + 1];
                if ((i + j) % 2 == 0) { Ucgen(a, d, c); Ucgen(a, c, b); } else { Ucgen(a, d, b); Ucgen(b, d, c); }
            }
        var mesh = new Mesh { name = "Yamac" }; mesh.SetVertices(v3); mesh.subMeshCount = 3;
        for (int s = 0; s < 3; s++) mesh.SetTriangles(alt[s], s);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        kok.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        kok.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { M["tas"], M["kopuk"], M["cimen"] };
    }
}
