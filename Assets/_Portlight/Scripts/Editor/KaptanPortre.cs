using UnityEditor;
using UnityEngine;
using static TS;

// Kaptan portresi seçenek C (M3 adım 10): oyunun ışığında yüzsüz 3D büst. Dört örnek rol yan yana kurulur,
// kamera her birine sırayla çevrilip yakalanır. Menü: Portlight > Kaptan Portreleri (Büst)
public static class KaptanPortre
{
    public static readonly string[] Roller = { "vinc", "saha", "filo", "mudur" };

    [MenuItem("Portlight/Kaptan Portreleri (Büst)")]
    public static void Kur()
    {
        Yeni("Portlight_KaptanBust");
        Mat("ten1", "#E8C4A8", "#B39AA6", 0.4f, 0, 1, 3); Mat("ten2", "#C99674", "#97788A", 0.4f, 0, 1, 3); Mat("ten3", "#9C6A4C", "#6E5068", 0.4f, 0, 1, 3); Mat("ten4", "#6E4A34", "#4A3448", 0.4f, 0, 1, 3);
        Mat("okra", "#E1A944", "#A07A70", 0.4f, 0, 1, 3); Mat("petrol", "#2C5E66", "#1D3D50", 0.4f, 0, 1, 3); Mat("lacivert", "#3D557F", "#2A3556", 0.4f, 0, 1, 3);
        Mat("beyaz", "#F4F0E8", "#B6B3C6", 0.4f, 0, 1, 3); Mat("komur", "#2E3140", "#1F2130", 0.4f, 0, 1, 3); Mat("terra", "#C1634A", "#7C4D66", 0.4f, 0, 1, 3);
        Mat("gri", "#B9B6B4", "#8A879C", 0.4f, 0, 1, 3); Mat("kahve", "#5A4034", "#3E2C34", 0.4f, 0, 1, 3); Mat("adacayi", "#8DAF97", "#5F7E88", 0.4f, 0, 1, 3);

        Bust(0, "ten2", "okra", "kahve", "baret");        // vinç operatörü: baret, iş yeleği
        Bust(1, "ten4", "adacayi", "komur", "sapka");     // saha şefi: siperli şapka
        Bust(2, "ten1", "lacivert", "gri", "kaptan");     // filo kaptanı: kaptan şapkası, sakal
        Bust(3, "ten3", "komur", "gri", "mudur");         // liman müdürü: şapkasız, gözlük

        Ortam("#FFF0DC", new Vector3(28, -35, 0), 1.2f, "#ECE8EE", "#DDDEE2", "#B4C0C4", "#EFE8DE", "#EFE8DE", "#EFE8DE", "#EFE8DE", 200, 300);
        Kamera(0.92f, new Vector3(0, 0.5f, 0), 6, 20);
        Post(0.12f, 6, 2, 4, 0.1f, 0f);
        Kaydet();
    }

    /// Kamerayı i. büste çevirir (yakalama için).
    public static void Odak(int i)
    {
        var c = Camera.main; c.backgroundColor = Hex("#EFE8DE"); c.clearFlags = CameraClearFlags.SolidColor;
        c.transform.position = new Vector3(i * 4f, 0.5f, 0) - c.transform.forward * 20f;
    }

    static void Bust(int i, string ten, string ceket, string sac, string tur)
    {
        var b = G("Bust_" + tur, new Vector3(i * 4f, 0, 0), 0);
        P(PrimitiveType.Sphere, ceket, new Vector3(0, -0.55f, 0), new Vector3(1.75f, 1.2f, 0.95f), default, b);           // omuzlar
        P(PrimitiveType.Cylinder, ten, new Vector3(0, 0.12f, 0), new Vector3(0.34f, 0.2f, 0.34f), default, b);             // boyun
        P(PrimitiveType.Sphere, ten, new Vector3(0, 0.62f, 0), new Vector3(0.6f, 0.74f, 0.64f), default, b);              // baş
        P(PrimitiveType.Sphere, ten, new Vector3(0.3f, 0.6f, 0), new Vector3(0.1f, 0.17f, 0.08f), default, b);             // kulak
        P(PrimitiveType.Sphere, ten, new Vector3(-0.3f, 0.6f, 0), new Vector3(0.1f, 0.17f, 0.08f), default, b);
        P(PrimitiveType.Cube, "beyaz", new Vector3(-0.1f, 0.0f, -0.38f), new Vector3(0.12f, 0.26f, 0.05f), new Vector3(-10, 0, 32), b);   // yaka
        P(PrimitiveType.Cube, "beyaz", new Vector3(0.1f, 0.0f, -0.38f), new Vector3(0.12f, 0.26f, 0.05f), new Vector3(-10, 0, -32), b);
        switch (tur)
        {
            case "baret":
                P(PrimitiveType.Sphere, "okra", new Vector3(0, 0.86f, 0), new Vector3(0.68f, 0.5f, 0.72f), default, b);
                P(PrimitiveType.Cylinder, "okra", new Vector3(0, 0.84f, -0.06f), new Vector3(0.8f, 0.012f, 0.86f), default, b);
                P(PrimitiveType.Sphere, sac, new Vector3(0, 0.62f, 0.06f), new Vector3(0.62f, 0.5f, 0.6f), default, b);
                break;
            case "sapka":
                P(PrimitiveType.Sphere, "petrol", new Vector3(0, 0.88f, 0.02f), new Vector3(0.64f, 0.4f, 0.68f), default, b);
                P(PrimitiveType.Cube, "petrol", new Vector3(0, 0.83f, -0.38f), new Vector3(0.46f, 0.03f, 0.3f), new Vector3(-8, 0, 0), b);
                P(PrimitiveType.Sphere, sac, new Vector3(0, 0.44f, -0.08f), new Vector3(0.5f, 0.32f, 0.5f), default, b);       // kısa sakal
                break;
            case "kaptan":
                P(PrimitiveType.Cylinder, "beyaz", new Vector3(0, 1.0f, 0.04f), new Vector3(0.74f, 0.07f, 0.74f), default, b);
                P(PrimitiveType.Cylinder, "komur", new Vector3(0, 0.91f, 0.02f), new Vector3(0.62f, 0.04f, 0.62f), default, b);
                P(PrimitiveType.Cube, "komur", new Vector3(0, 0.86f, -0.35f), new Vector3(0.44f, 0.025f, 0.22f), new Vector3(-14, 0, 0), b);
                P(PrimitiveType.Sphere, "okra", new Vector3(0, 0.95f, -0.34f), new Vector3(0.1f, 0.07f, 0.04f), default, b);
                P(PrimitiveType.Sphere, sac, new Vector3(0, 0.42f, -0.06f), new Vector3(0.58f, 0.42f, 0.56f), default, b);      // dolgun sakal
                P(PrimitiveType.Sphere, "okra", new Vector3(-0.55f, -0.08f, -0.3f), new Vector3(0.36f, 0.06f, 0.2f), default, b); // apolet
                P(PrimitiveType.Sphere, "okra", new Vector3(0.55f, -0.08f, -0.3f), new Vector3(0.36f, 0.06f, 0.2f), default, b);
                break;
            case "mudur":
                P(PrimitiveType.Sphere, sac, new Vector3(0, 0.74f, 0.05f), new Vector3(0.64f, 0.62f, 0.64f), default, b);
                P(PrimitiveType.Cube, "komur", new Vector3(-0.11f, 0.66f, -0.31f), new Vector3(0.16f, 0.07f, 0.02f), default, b);   // gözlük
                P(PrimitiveType.Cube, "komur", new Vector3(0.11f, 0.66f, -0.31f), new Vector3(0.16f, 0.07f, 0.02f), default, b);
                P(PrimitiveType.Cube, "komur", new Vector3(0, 0.675f, -0.31f), new Vector3(0.08f, 0.015f, 0.02f), default, b);
                P(PrimitiveType.Cube, "terra", new Vector3(0, -0.12f, -0.44f), new Vector3(0.08f, 0.32f, 0.04f), new Vector3(-12, 0, 0), b);   // kravat
                break;
        }
    }
}
