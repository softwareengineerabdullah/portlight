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
    const string KLASOR = "Assets/Resources/Kaptan";
    const int Boyut = 256;
    // kadın kaptanlar (ad listesindeki sıra, Meta.KaptanTablosu)
    static readonly int[] Kadin = { 0, 3, 7, 9, 13, 14, 15, 17, 19, 20, 22, 24, 26, 28, 29, 30 };

    enum Sapka { Yok, Baret, Kep, Kaptan, Bere }
    enum Sac { Kisa, Kel, Bob, Topuz, Uzun }
    enum Sakal { Yok, Kisa, Dolgun, Biyik }
    struct Gorunum { public string ten, ceket, sac, sapkaRenk; public Sapka sapka; public Sac stil; public Sakal sakal; public bool gozluk, kravat, apolet; }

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

    [MenuItem("Portlight/Kaptan Portrelerini Üret")]
    public static void Uret()
    {
        Yeni("Portlight_KaptanBust"); Malzemeler();
        var k = MetaServisi.Kaptanlar;
        for (int i = 0; i < k.Length; i++) Bust(i, Belirle(k[i]));
        Ortam("#FFF0DC", new Vector3(28, -35, 0), 1.2f, "#ECE8EE", "#DDDEE2", "#B4C0C4", "#EFE8DE", "#EFE8DE", "#EFE8DE", "#EFE8DE", 200, 300);
        Kamera(0.92f, new Vector3(0, 0.5f, 0), 6, 20);
        Post(0.12f, 6, 2, 4, 0.1f, 0f);
        Kaydet();

        Directory.CreateDirectory(KLASOR);
        var cam = Camera.main; cam.backgroundColor = Hex("#EFE8DE"); cam.clearFlags = CameraClearFlags.SolidColor;
        var rt = new RenderTexture(Boyut * 2, Boyut * 2, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; cam.targetTexture = rt;
        var oku = new Texture2D(Boyut * 2, Boyut * 2, TextureFormat.RGBA32, false);
        for (int i = 0; i < k.Length; i++)
        {
            cam.transform.position = new Vector3(i * 4f, 0.5f, 0) - cam.transform.forward * 20f;
            cam.Render(); RenderTexture.active = rt; oku.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); oku.Apply(); RenderTexture.active = null;
            File.WriteAllBytes($"{KLASOR}/k{i:00}.png", Daire(oku).EncodeToPNG());
        }
        cam.targetTexture = null; Object.DestroyImmediate(rt);
        AssetDatabase.Refresh();
        for (int i = 0; i < k.Length; i++)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath($"{KLASOR}/k{i:00}.png");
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
        P(PrimitiveType.Sphere, g.ceket, new Vector3(0, -0.55f, 0), new Vector3(1.75f, 1.2f, 0.95f), default, b);           // omuzlar
        P(PrimitiveType.Cylinder, ten, new Vector3(0, 0.12f, 0), new Vector3(0.34f, 0.2f, 0.34f), default, b);               // boyun
        P(PrimitiveType.Sphere, ten, new Vector3(0, 0.62f, 0), new Vector3(0.6f, 0.74f, 0.64f), default, b);                // baş
        P(PrimitiveType.Sphere, ten, new Vector3(0.3f, 0.6f, 0), new Vector3(0.1f, 0.17f, 0.08f), default, b);               // kulak
        P(PrimitiveType.Sphere, ten, new Vector3(-0.3f, 0.6f, 0), new Vector3(0.1f, 0.17f, 0.08f), default, b);
        P(PrimitiveType.Cube, "beyaz", new Vector3(-0.1f, 0.0f, -0.38f), new Vector3(0.12f, 0.26f, 0.05f), new Vector3(-10, 0, 32), b);   // yaka
        P(PrimitiveType.Cube, "beyaz", new Vector3(0.1f, 0.0f, -0.38f), new Vector3(0.12f, 0.26f, 0.05f), new Vector3(-10, 0, -32), b);
        // yüz: koyu badem göz + küçük ışık noktası, saç renginde ince kaş, hafif burun, dudak çizgisi (sakallıda gizli)
        foreach (var sx in new[] { -1f, 1f })
        {
            P(PrimitiveType.Sphere, "komur", new Vector3(sx * 0.105f, 0.655f, -0.29f), new Vector3(0.068f, 0.05f, 0.03f), default, b);
            P(PrimitiveType.Sphere, "beyaz", new Vector3(sx * 0.105f + 0.014f, 0.664f, -0.305f), new Vector3(0.016f, 0.016f, 0.008f), default, b);
            P(PrimitiveType.Cube, sac, new Vector3(sx * 0.11f, 0.725f, -0.285f), new Vector3(0.1f, 0.018f, 0.02f), new Vector3(0, 0, -sx * 7), b);
        }
        P(PrimitiveType.Sphere, ten, new Vector3(0, 0.6f, -0.315f), new Vector3(0.06f, 0.09f, 0.06f), default, b);
        if (g.sakal is Sakal.Yok or Sakal.Biyik) P(PrimitiveType.Cube, "kahve", new Vector3(0, 0.515f, -0.285f), new Vector3(0.09f, 0.014f, 0.02f), default, b);

        // saç (şapkanın altından görünen kısım dahil)
        switch (g.stil)
        {
            case Sac.Kisa: P(PrimitiveType.Sphere, sac, new Vector3(0, 0.74f, 0.05f), new Vector3(0.64f, 0.62f, 0.64f), default, b); break;
            case Sac.Kel: P(PrimitiveType.Sphere, sac, new Vector3(0, 0.6f, 0.1f), new Vector3(0.63f, 0.3f, 0.5f), default, b); break;
            case Sac.Bob:
                P(PrimitiveType.Sphere, sac, new Vector3(0, 0.66f, 0.12f), new Vector3(0.72f, 0.7f, 0.68f), default, b);
                P(PrimitiveType.Sphere, sac, new Vector3(0.03f, 0.86f, -0.14f), new Vector3(0.6f, 0.26f, 0.42f), new Vector3(0, 0, -8), b);   // kakül
                break;
            case Sac.Topuz:
                P(PrimitiveType.Sphere, sac, new Vector3(0, 0.74f, 0.05f), new Vector3(0.65f, 0.63f, 0.65f), default, b);
                P(PrimitiveType.Sphere, sac, new Vector3(0, 0.98f, 0.26f), new Vector3(0.3f, 0.28f, 0.3f), default, b);
                break;
            case Sac.Uzun:
                P(PrimitiveType.Sphere, sac, new Vector3(0, 0.74f, 0.05f), new Vector3(0.66f, 0.64f, 0.66f), default, b);
                P(PrimitiveType.Sphere, sac, new Vector3(0, 0.36f, 0.2f), new Vector3(0.78f, 0.78f, 0.4f), default, b);
                break;
        }
        switch (g.sakal)
        {
            case Sakal.Kisa: P(PrimitiveType.Sphere, sac, new Vector3(0, 0.44f, -0.08f), new Vector3(0.5f, 0.32f, 0.5f), default, b); break;
            case Sakal.Dolgun: P(PrimitiveType.Sphere, sac, new Vector3(0, 0.42f, -0.06f), new Vector3(0.58f, 0.42f, 0.56f), default, b); break;
            case Sakal.Biyik: P(PrimitiveType.Sphere, sac, new Vector3(0, 0.54f, -0.3f), new Vector3(0.17f, 0.045f, 0.05f), default, b); break;
        }
        switch (g.sapka)
        {
            case Sapka.Baret:
                P(PrimitiveType.Sphere, g.sapkaRenk, new Vector3(0, 0.86f, 0), new Vector3(0.68f, 0.5f, 0.72f), default, b);
                P(PrimitiveType.Cylinder, g.sapkaRenk, new Vector3(0, 0.84f, -0.06f), new Vector3(0.8f, 0.012f, 0.86f), default, b);
                break;
            case Sapka.Kep:
                P(PrimitiveType.Sphere, g.sapkaRenk, new Vector3(0, 0.88f, 0.02f), new Vector3(0.66f, 0.42f, 0.7f), default, b);
                P(PrimitiveType.Cube, g.sapkaRenk, new Vector3(0, 0.83f, -0.38f), new Vector3(0.46f, 0.03f, 0.3f), new Vector3(-8, 0, 0), b);
                break;
            case Sapka.Bere:
                P(PrimitiveType.Sphere, g.sapkaRenk, new Vector3(0, 0.9f, 0.03f), new Vector3(0.67f, 0.5f, 0.7f), default, b);
                P(PrimitiveType.Cylinder, g.sapkaRenk, new Vector3(0, 0.83f, 0.03f), new Vector3(0.67f, 0.05f, 0.7f), default, b);
                break;
            case Sapka.Kaptan:
                P(PrimitiveType.Cylinder, "beyaz", new Vector3(0, 1.0f, 0.04f), new Vector3(0.74f, 0.07f, 0.74f), default, b);
                P(PrimitiveType.Cylinder, "komur", new Vector3(0, 0.91f, 0.02f), new Vector3(0.62f, 0.04f, 0.62f), default, b);
                P(PrimitiveType.Cube, "komur", new Vector3(0, 0.86f, -0.35f), new Vector3(0.44f, 0.025f, 0.22f), new Vector3(-14, 0, 0), b);
                P(PrimitiveType.Sphere, "okra", new Vector3(0, 0.95f, -0.34f), new Vector3(0.1f, 0.07f, 0.04f), default, b);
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
            foreach (var sx in new[] { -1f, 1f }) P(PrimitiveType.Sphere, "okra", new Vector3(sx * 0.55f, -0.08f, -0.3f), new Vector3(0.36f, 0.06f, 0.2f), default, b);
    }
}
