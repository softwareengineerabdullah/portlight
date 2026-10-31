using System.IO;
using Portlight;
using UnityEditor;
using UnityEngine;
using static TS;

// Kaptan portreleri (Abdullah'ın seçimi: C, 3D büst). Her kaptanın görünümü rolünden, nadirliğinden ve kimliğinden
// belirlenir (ten, saç, sakal, şapka, gözlük, ceket); büstler oyunun ışığında render edilip daire PNG olarak
// Resources/Kaptan/k00..k31 altına yazılır. Menü: Portlight > Kaptan Portrelerini Üret
public static class KaptanPortre
{
    const string KLASOR = "Assets/Resources/Kaptan", MUSTERI = "Assets/Resources/Musteri";
    const int Boyut = 256;
    // kadın kaptanlar (ad listesindeki sıra, Meta.KaptanTablosu)
    static readonly int[] Kadin = { 0, 3, 7, 9, 13, 14, 15, 17, 19, 20, 22, 24, 26, 28, 29, 30 };

    enum Sapka { Yok, Baret, Kep, Kaptan, Bere }
    enum Sac { Kisa, Kel, Bob, Topuz, Uzun }
    enum Sakal { Yok, Kisa, Dolgun, Biyik }
    struct Gorunum { public string ten, ceket, sac, sapkaRenk; public Sapka sapka; public Sac stil; public Sakal sakal; public bool gozluk, kravat, apolet; public int ifade; }   // ifade: 0 nötr, 1 mutlu, 2 kızgın

    static Gorunum Belirle(KaptanTanim t)
    {
        var r = new System.Random(t.id * 7919 + 17); bool kadin = System.Array.IndexOf(Kadin, t.id) >= 0;
        string S(params string[] a) => a[r.Next(a.Length)];
        var g = new Gorunum { ten = S("ten1", "ten2", "ten3", "ten4") };
        g.sac = r.NextDouble() < (t.nadir >= Nadirlik.Epik ? 0.45 : 0.2) ? "gri" : S("kahve", "komur", "kahve", "bakir", "sari");
        g.stil = kadin ? (Sac)new[] { 2, 3, 4 }[r.Next(3)] : r.NextDouble() < 0.18 ? Sac.Kel : Sac.Kisa;
        g.sakal = kadin ? Sakal.Yok : (Sakal)new[] { 0, 0, 1, 2, 3 }[r.Next(5)];
        switch (t.rol)
        {
            case Rol.Rihtim: g.ceket = "lacivert"; g.sapka = t.nadir >= Nadirlik.Epik || r.NextDouble() < 0.4 ? Sapka.Kaptan : Sapka.Kep; g.sapkaRenk = "lacivert"; break;
            case Rol.Vinc: g.ceket = "okra"; g.sapka = Sapka.Baret; g.sapkaRenk = S("okra", "beyaz", "terra"); break;
            case Rol.Saha: g.ceket = S("adacayi", "terra"); g.sapka = r.NextDouble() < 0.5 ? Sapka.Baret : Sapka.Bere; g.sapkaRenk = g.sapka == Sapka.Baret ? S("beyaz", "okra") : S("terra", "petrol", "okra"); break;
            case Rol.Tasima: g.ceket = S("petrol", "terra"); g.sapka = r.NextDouble() < 0.6 ? Sapka.Kep : Sapka.Bere; g.sapkaRenk = S("terra", "okra", "komur", "adacayi"); break;
            default: g.ceket = S("komur", "lacivert"); g.sapka = Sapka.Yok; g.gozluk = r.NextDouble() < 0.5; g.kravat = !kadin || r.NextDouble() < 0.3; break;
        }
        if (g.ceket == g.sapkaRenk && g.sapka != Sapka.Kaptan) g.sapkaRenk = g.ceket == "komur" ? "terra" : "komur";
        if (t.rol != Rol.Mudur && r.NextDouble() < 0.15) g.gozluk = true;
        g.apolet = t.nadir == Nadirlik.Efsane || (t.rol == Rol.Rihtim && g.sapka == Sapka.Kaptan);
        return g;
    }

    static void Malzemeler()
    {
        Mat("ten1", "#E8C4A8", "#B39AA6", 0.4f, 0, 1, 3); Mat("ten2", "#C99674", "#97788A", 0.4f, 0, 1, 3); Mat("ten3", "#9C6A4C", "#6E5068", 0.4f, 0, 1, 3); Mat("ten4", "#6E4A34", "#4A3448", 0.4f, 0, 1, 3);
        Mat("okra", "#E1A944", "#A07A70", 0.4f, 0, 1, 3); Mat("petrol", "#2C5E66", "#1D3D50", 0.4f, 0, 1, 3); Mat("lacivert", "#3D557F", "#2A3556", 0.4f, 0, 1, 3);
        Mat("beyaz", "#F4F0E8", "#B6B3C6", 0.4f, 0, 1, 3); Mat("komur", "#2E3140", "#1F2130", 0.4f, 0, 1, 3); Mat("terra", "#C1634A", "#7C4D66", 0.4f, 0, 1, 3);
        Mat("gri", "#B9B6B4", "#8A879C", 0.4f, 0, 1, 3); Mat("kahve", "#5A4034", "#3E2C34", 0.4f, 0, 1, 3); Mat("adacayi", "#8DAF97", "#5F7E88", 0.4f, 0, 1, 3);
        Mat("bakir", "#A0563A", "#6E3E44", 0.4f, 0, 1, 3); Mat("sari", "#D9B878", "#A08A80", 0.4f, 0, 1, 3);
    }

    // ---- düz yüzlü low-poly ağlar (dünyadaki modellerle aynı dil)
    static Mesh ikoMesh, sil8Mesh;
    static GameObject Ico(string mat, Vector3 p, Vector3 s, Vector3 rot = default, Transform par = null) => AgNesne(ikoMesh ??= Ikosfer(), mat, p, s, rot, par);
    static GameObject Sil8(string mat, Vector3 p, Vector3 s, Vector3 rot = default, Transform par = null) => AgNesne(sil8Mesh ??= Prizma(9), mat, p, s, rot, par);
    static GameObject AgNesne(Mesh m, string mat, Vector3 p, Vector3 s, Vector3 rot, Transform par)
    {
        var o = new GameObject("Parca"); o.transform.SetParent(par != null ? par : Kok, false); o.transform.localPosition = p; o.transform.localRotation = Quaternion.Euler(rot); o.transform.localScale = s;
        o.AddComponent<MeshFilter>().sharedMesh = m; o.AddComponent<MeshRenderer>().sharedMaterial = M[mat]; return o;
    }
    /// Birim çaplı (yarıçap 0,5) ikosfer, 1 bölme, her üçgen ayrı köşeli (düz gölgeleme).
    static Mesh Ikosfer()
    {
        float t = (1 + Mathf.Sqrt(5)) / 2;
        var v = new System.Collections.Generic.List<Vector3> { new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0), new(0, -1, t), new(0, 1, t), new(0, -1, -t), new(0, 1, -t), new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1) };
        int[] f = { 0, 11, 5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
        var tri = new System.Collections.Generic.List<Vector3>();
        for (int i = 0; i < f.Length; i += 3)
        {
            Vector3 a = v[f[i]].normalized, b = v[f[i + 1]].normalized, c = v[f[i + 2]].normalized, ab = ((a + b) / 2).normalized, bc = ((b + c) / 2).normalized, ca = ((c + a) / 2).normalized;
            tri.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
        }
        return Duz(tri, 0.5f);
    }
    /// n kenarlı prizma (yükseklik 2, yarıçap 0,5: Unity silindiriyle aynı ölçek; Duz 0,5 ile ölçekler).
    static Mesh Prizma(int n)
    {
        var tri = new System.Collections.Generic.List<Vector3>();
        for (int i = 0; i < n; i++)
        {
            float a0 = i * Mathf.PI * 2 / n, a1 = (i + 1) * Mathf.PI * 2 / n;
            Vector3 p0 = new(Mathf.Cos(a0), 0, Mathf.Sin(a0)), p1 = new(Mathf.Cos(a1), 0, Mathf.Sin(a1)), u = Vector3.up * 2, d = Vector3.down * 2;
            tri.AddRange(new[] { p0 + d, p0 + u, p1 + u, p0 + d, p1 + u, p1 + d, u, p1 + u, p0 + u, d, p0 + d, p1 + d });
        }
        return Duz(tri, 0.5f);
    }
    static Mesh Duz(System.Collections.Generic.List<Vector3> tri, float olcek)
    {
        var m = new Mesh(); var idx = new int[tri.Count];
        for (int i = 0; i < tri.Count; i++) { tri[i] *= olcek; idx[i] = i; }
        // sarım yönünü dışa doğru düzelt
        for (int i = 0; i < tri.Count; i += 3) { var n = Vector3.Cross(tri[i + 1] - tri[i], tri[i + 2] - tri[i]); var mer = (tri[i] + tri[i + 1] + tri[i + 2]) / 3; if (Vector3.Dot(n, mer) < 0) (tri[i + 1], tri[i + 2]) = (tri[i + 2], tri[i + 1]); }
        m.SetVertices(tri); m.SetTriangles(idx, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }

    // ---- müşteriler (ofis pazarlığı): 4 tip × 3 ifade → Resources/Musteri/m{tip}_{ifade}
    static Gorunum MusteriGorunum(int tip, int ifade) => tip switch
    {
        0 => new Gorunum { ten = "ten2", ceket = "terra", sac = "gri", stil = Sac.Kisa, sakal = Sakal.Biyik, sapka = Sapka.Kep, sapkaRenk = "kahve", ifade = ifade },          // yerel tüccar
        1 => new Gorunum { ten = "ten1", ceket = "lacivert", sac = "kahve", stil = Sac.Bob, kravat = false, gozluk = true, ifade = ifade },                                         // lojistik firması
        2 => new Gorunum { ten = "ten3", ceket = "beyaz", sac = "komur", stil = Sac.Topuz, ifade = ifade },                                                                        // acil tıbbi malzeme
        _ => new Gorunum { ten = "ten4", ceket = "adacayi", sac = "komur", stil = Sac.Kisa, sakal = Sakal.Kisa, sapka = Sapka.Baret, sapkaRenk = "okra", ifade = ifade },         // fabrika
    };

    [MenuItem("Portlight/Kaptan Portrelerini Üret")]
    public static void Uret()
    {
        Yeni("Portlight_KaptanBust"); Malzemeler();
        var k = MetaServisi.Kaptanlar;
        for (int i = 0; i < k.Length; i++) Bust(i, Belirle(k[i]));
        for (int t = 0; t < 4; t++) for (int f = 0; f < 3; f++) Bust(k.Length + t * 3 + f, MusteriGorunum(t, f));
        Ortam("#FFF0DC", new Vector3(28, -35, 0), 1.2f, "#ECE8EE", "#DDDEE2", "#B4C0C4", "#EFE8DE", "#EFE8DE", "#EFE8DE", "#EFE8DE", 200, 300);
        Kamera(0.92f, new Vector3(0, 0.5f, 0), 6, 20);
        Post(0.12f, 6, 2, 4, 0.1f, 0f);
        Kaydet();

        Directory.CreateDirectory(KLASOR);
        var cam = Camera.main; cam.backgroundColor = Hex("#EFE8DE"); cam.clearFlags = CameraClearFlags.SolidColor;
        var rt = new RenderTexture(Boyut * 2, Boyut * 2, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; cam.targetTexture = rt;
        var oku = new Texture2D(Boyut * 2, Boyut * 2, TextureFormat.RGBA32, false);
        Directory.CreateDirectory(MUSTERI);
        for (int i = 0; i < k.Length + 12; i++)
        {
            cam.transform.position = new Vector3(i * 4f, 0.5f, 0) - cam.transform.forward * 20f;
            cam.Render(); RenderTexture.active = rt; oku.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); oku.Apply(); RenderTexture.active = null;
            int j = i - k.Length; var yol = j < 0 ? $"{KLASOR}/k{i:00}.png" : $"{MUSTERI}/m{j / 3}_{j % 3}.png";
            File.WriteAllBytes(yol, Daire(oku).EncodeToPNG());
        }
        cam.targetTexture = null; Object.DestroyImmediate(rt);
        AssetDatabase.Refresh();
        for (int i = 0; i < k.Length + 12; i++)
        {
            int j = i - k.Length; var imp = (TextureImporter)AssetImporter.GetAtPath(j < 0 ? $"{KLASOR}/k{i:00}.png" : $"{MUSTERI}/m{j / 3}_{j % 3}.png");
            imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single; imp.alphaIsTransparency = true; imp.mipmapEnabled = false; imp.maxTextureSize = Boyut; imp.SaveAndReimport();
        }
        Debug.Log($"Kaptan portreleri üretildi: {k.Length}");
    }

    /// Kare görüntüyü yarıya küçültür (süper örnekleme) ve kenarı yumuşak daire alfa uygular.
    static Texture2D Daire(Texture2D src)
    {
        var t = new Texture2D(Boyut, Boyut, TextureFormat.RGBA32, false); float c = (Boyut - 1) / 2f, r = Boyut / 2f - 1;
        for (int y = 0; y < Boyut; y++)
            for (int x = 0; x < Boyut; x++)
            {
                var p = (src.GetPixel(2 * x, 2 * y) + src.GetPixel(2 * x + 1, 2 * y) + src.GetPixel(2 * x, 2 * y + 1) + src.GetPixel(2 * x + 1, 2 * y + 1)) / 4f;
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)); p.a = Mathf.Clamp01(r - d + 0.5f); t.SetPixel(x, y, p);
            }
        t.Apply(); return t;
    }

    static void Bust(int i, Gorunum g)
    {
        var b = G("Kaptan_" + i, new Vector3(i * 4f, 0, 0), 0); string ten = g.ten, sac = g.sac;
        Ico(g.ceket, new Vector3(0, -0.55f, 0), new Vector3(1.75f, 1.2f, 0.95f), default, b);           // omuzlar
        Sil8(ten, new Vector3(0, 0.12f, 0), new Vector3(0.34f, 0.2f, 0.34f), default, b);               // boyun
        Ico(ten, new Vector3(0, 0.62f, 0), new Vector3(0.6f, 0.74f, 0.64f), default, b);                // baş
        Ico(ten, new Vector3(0.3f, 0.6f, 0), new Vector3(0.1f, 0.17f, 0.08f), default, b);               // kulak
        Ico(ten, new Vector3(-0.3f, 0.6f, 0), new Vector3(0.1f, 0.17f, 0.08f), default, b);
        P(PrimitiveType.Cube, "beyaz", new Vector3(-0.1f, 0.0f, -0.38f), new Vector3(0.12f, 0.26f, 0.05f), new Vector3(-10, 0, 32), b);   // yaka
        P(PrimitiveType.Cube, "beyaz", new Vector3(0.1f, 0.0f, -0.38f), new Vector3(0.12f, 0.26f, 0.05f), new Vector3(-10, 0, -32), b);
        // yüz: koyu badem göz + küçük ışık noktası, saç renginde ince kaş, hafif burun, dudak çizgisi (sakallıda gizli)
        foreach (var sx in new[] { -1f, 1f })
        {
            Ico("komur", new Vector3(sx * 0.105f, 0.655f, -0.29f), new Vector3(0.068f, g.ifade == 2 ? 0.034f : 0.05f, 0.03f), default, b);
            Ico("beyaz", new Vector3(sx * 0.105f + 0.014f, 0.664f, -0.305f), new Vector3(0.016f, 0.016f, 0.008f), default, b);
            P(PrimitiveType.Cube, sac, new Vector3(sx * 0.11f, g.ifade == 2 ? 0.712f : g.ifade == 1 ? 0.735f : 0.725f, -0.285f), new Vector3(0.1f, 0.018f, 0.02f), new Vector3(0, 0, g.ifade == 2 ? sx * 20 : g.ifade == 1 ? -sx * 10 : -sx * 7), b);
        }
        Ico(ten, new Vector3(0, 0.6f, -0.315f), new Vector3(0.06f, 0.09f, 0.06f), default, b);
        if (g.sakal is Sakal.Yok or Sakal.Biyik)
        {
            // ağız: nötr düz; mutlu uçlar yukarı; kızgın uçlar aşağı
            float a = g.ifade == 1 ? 16 : g.ifade == 2 ? -14 : 0;
            foreach (var sx in new[] { -1f, 1f }) P(PrimitiveType.Cube, "kahve", new Vector3(sx * 0.024f, 0.515f + (g.ifade == 1 ? 0.006f : 0), -0.285f), new Vector3(0.05f, 0.014f, 0.02f), new Vector3(0, 0, sx * a), b);
        }

        // saç (şapkanın altından görünen kısım dahil)
        switch (g.stil)
        {
            case Sac.Kisa: Ico(sac, new Vector3(0, 0.74f, 0.05f), new Vector3(0.64f, 0.62f, 0.64f), default, b); break;
            case Sac.Kel: Ico(sac, new Vector3(0, 0.6f, 0.1f), new Vector3(0.63f, 0.3f, 0.5f), default, b); break;
            case Sac.Bob:
                Ico(sac, new Vector3(0, 0.66f, 0.12f), new Vector3(0.72f, 0.7f, 0.68f), default, b);
                Ico(sac, new Vector3(0.03f, 0.86f, -0.14f), new Vector3(0.6f, 0.26f, 0.42f), new Vector3(0, 0, -8), b);   // kakül
                break;
            case Sac.Topuz:
                Ico(sac, new Vector3(0, 0.74f, 0.05f), new Vector3(0.65f, 0.63f, 0.65f), default, b);
                Ico(sac, new Vector3(0, 0.98f, 0.26f), new Vector3(0.3f, 0.28f, 0.3f), default, b);
                break;
            case Sac.Uzun:
                Ico(sac, new Vector3(0, 0.74f, 0.05f), new Vector3(0.66f, 0.64f, 0.66f), default, b);
                Ico(sac, new Vector3(0, 0.36f, 0.2f), new Vector3(0.78f, 0.78f, 0.4f), default, b);
                break;
        }
        switch (g.sakal)
        {
            case Sakal.Kisa: Ico(sac, new Vector3(0, 0.44f, -0.08f), new Vector3(0.5f, 0.32f, 0.5f), default, b); break;
            case Sakal.Dolgun: Ico(sac, new Vector3(0, 0.42f, -0.06f), new Vector3(0.58f, 0.42f, 0.56f), default, b); break;
            case Sakal.Biyik: Ico(sac, new Vector3(0, 0.54f, -0.3f), new Vector3(0.17f, 0.045f, 0.05f), default, b); break;
        }
        switch (g.sapka)
        {
            case Sapka.Baret:
                Ico(g.sapkaRenk, new Vector3(0, 0.86f, 0), new Vector3(0.68f, 0.5f, 0.72f), default, b);
                Sil8(g.sapkaRenk, new Vector3(0, 0.84f, -0.06f), new Vector3(0.8f, 0.012f, 0.86f), default, b);
                break;
            case Sapka.Kep:
                Ico(g.sapkaRenk, new Vector3(0, 0.88f, 0.02f), new Vector3(0.66f, 0.42f, 0.7f), default, b);
                P(PrimitiveType.Cube, g.sapkaRenk, new Vector3(0, 0.83f, -0.38f), new Vector3(0.46f, 0.03f, 0.3f), new Vector3(-8, 0, 0), b);
                break;
            case Sapka.Bere:
                Ico(g.sapkaRenk, new Vector3(0, 0.9f, 0.03f), new Vector3(0.67f, 0.5f, 0.7f), default, b);
                Sil8(g.sapkaRenk, new Vector3(0, 0.83f, 0.03f), new Vector3(0.67f, 0.05f, 0.7f), default, b);
                break;
            case Sapka.Kaptan:
                Sil8("beyaz", new Vector3(0, 1.0f, 0.04f), new Vector3(0.74f, 0.07f, 0.74f), default, b);
                Sil8("komur", new Vector3(0, 0.91f, 0.02f), new Vector3(0.62f, 0.04f, 0.62f), default, b);
                P(PrimitiveType.Cube, "komur", new Vector3(0, 0.86f, -0.35f), new Vector3(0.44f, 0.025f, 0.22f), new Vector3(-14, 0, 0), b);
                Ico("okra", new Vector3(0, 0.95f, -0.34f), new Vector3(0.1f, 0.07f, 0.04f), default, b);
                break;
        }
        if (g.gozluk)
        {
            foreach (var sx in new[] { -1f, 1f })   // ince çerçeveli gözlük: üst kalın, alt ince
            {
                P(PrimitiveType.Cube, "komur", new Vector3(sx * 0.105f, 0.69f, -0.315f), new Vector3(0.13f, 0.022f, 0.012f), default, b);
                P(PrimitiveType.Cube, "komur", new Vector3(sx * 0.105f, 0.625f, -0.315f), new Vector3(0.11f, 0.008f, 0.012f), default, b);
                P(PrimitiveType.Cube, "komur", new Vector3(sx * 0.168f, 0.657f, -0.31f), new Vector3(0.008f, 0.07f, 0.012f), default, b);
                P(PrimitiveType.Cube, "komur", new Vector3(sx * 0.042f, 0.657f, -0.315f), new Vector3(0.008f, 0.07f, 0.012f), default, b);
            }
            P(PrimitiveType.Cube, "komur", new Vector3(0, 0.67f, -0.32f), new Vector3(0.05f, 0.01f, 0.012f), default, b);
        }
        if (g.kravat) P(PrimitiveType.Cube, "terra", new Vector3(0, -0.12f, -0.44f), new Vector3(0.08f, 0.32f, 0.04f), new Vector3(-12, 0, 0), b);
        if (g.apolet)
            foreach (var sx in new[] { -1f, 1f }) Ico("okra", new Vector3(sx * 0.55f, -0.08f, -0.3f), new Vector3(0.36f, 0.06f, 0.2f), default, b);
    }
}
