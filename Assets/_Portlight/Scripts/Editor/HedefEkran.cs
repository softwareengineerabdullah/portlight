using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static TS;

// Portlight M0 hedef ekranı: son kalite görsel yön karesi. Blender modelleri (Art/Models/*.fbx) + Tolak/Minimal palet.
// Eksenler: Unity +Z = deniz, −Z = kara; rıhtım kenarı z = 0. Menü: Portlight > Hedef Ekranı Kur
public static class HedefEkran
{
    const string MODEL = "Assets/_Portlight/Art/Models/";
    static readonly string[] KONT = { "terra", "petrol", "adacayi", "gul", "okra", "beyaz", "lacivert" };
    static System.Random r;

    [MenuItem("Portlight/Hedef Ekranı Kur")]
    public static void Kur()
    {
        Yeni("Portlight"); r = new System.Random(11);
        // ---- palet (Şehir 1: Ege koyu)
        Mat("beyaz", "#F2EEE7", "#BDBACB"); Mat("terra", "#C47A62", "#8E6E86"); Mat("komur", "#3B3E4A", "#2A2C38");
        Mat("petrol", "#3F6B6E", "#2E4A5C"); Mat("cam", "#A9C4CC", "#7F93A8", 0.3f); Mat("beton", "#DCD6CD", "#A9A6BA");
        Mat("rihtim", "#C9C1B5", "#9C98AE"); Mat("okra", "#D6B06C", "#A08A8E"); Mat("celik", "#A7ABB5", "#7A7E92");
        Mat("isik", "#FFE2B0", "#FFE2B0", 0f, 0f, 2.2f); Mat("su", "#7FA7A6", "#6B8EA0", 0.3f, 0f);
        Mat("adacayi", "#9BB3A0", "#6F8A90"); Mat("gul", "#D8A49C", "#A88EA2"); Mat("lacivert", "#55688A", "#3E4A6A");
        Mat("kum", "#E6D8C3", "#B7B3C9"); Mat("cimen", "#B9C4A2", "#8E9AA0"); Mat("tas", "#BDB3A6", "#8E889E");

        // ---- deniz, kara, saha
        K("su", new Vector3(0, -0.85f, 10), new Vector3(160, 1, 120));
        K("beton", new Vector3(-0.5f, -0.3f, -6.6f), new Vector3(21, 0.6f, 11.2f));          // istif sahası zemini
        K("kum", new Vector3(-0.5f, -0.42f, -17), new Vector3(60, 0.6f, 10));                 // arka kara
        K("cimen", new Vector3(-0.5f, -0.38f, -24), new Vector3(60, 0.6f, 6));
        for (int i = 0; i < 11; i++) Model("Rihtim", new Vector3(-10 + i * 2f, 0, -1), 0);    // rıhtım şeridi
        // saha şerit çizgileri
        for (int i = 0; i < 3; i++) K("okra", new Vector3(-0.5f, 0.003f, -3.0f - i * 3.2f), new Vector3(20.5f, 0.006f, 0.05f));

        // ---- mendirek + deniz feneri
        K("tas", new Vector3(11.5f, -0.35f, 2.6f), new Vector3(3.2f, 0.7f, 1.1f)); K("tas", new Vector3(13.2f, -0.35f, 4.6f), new Vector3(1.1f, 0.7f, 5.0f));
        Model("Fener", new Vector3(13.2f, 0, 6.4f), 0);

        // ---- gemi (yük boşaltılıyor) + konteynerleri
        var gemi = Model("Gemi", new Vector3(0.6f, -0.6f, 3.2f), 0);
        GemiYuk(gemi.transform, 0.95f, new[] { 2, 3, 0, 1, 3, 2, 3 });
        // uzaktan gelen ikinci gemi
        var g2 = Model("Gemi", new Vector3(-9.5f, -0.5f, 12.5f), 12, null, 0.8f);
        GemiYuk(g2.transform, 0.95f, new[] { 2, 2, 3, 3, 2, 3, 2 });
        Model("Romorkor", new Vector3(7.6f, -0.62f, 5.6f), -150);
        Model("Romorkor", new Vector3(-6.8f, -0.62f, 10.6f), 30);

        // ---- rıhtım vinçleri (ayaklar raylarda: z ≈ −1.2)
        foreach (var (x, araba) in new[] { (-2.6f, 2.4f), (3.2f, 3.4f) })
        {
            var v = Model("Vinc", new Vector3(x, 0, -1.2f), 0);
            var a = v.transform.Find("VincAraba"); if (a != null) a.localPosition = new Vector3(0, a.localPosition.y, araba);
        }
        // spreader altında taşınan konteyner
        Kont(new Vector3(3.2f, 1.45f, 2.2f), 0, "okra");

        // ---- istif sahası: düzenli bloklar; her blok iki renk, yükseklik yumuşak basamaklı
        string[][] cift = { new[] { "terra", "beyaz" }, new[] { "petrol", "adacayi" }, new[] { "gul", "beyaz" }, new[] { "okra", "terra" }, new[] { "lacivert", "beyaz" }, new[] { "adacayi", "petrol" } };
        for (int bx = 0; bx < 4; bx++)
            for (int bz = 0; bz < 3; bz++)
            {
                if (bx == 3 && bz == 2) continue; // ofisin yeri
                float x0 = -8.4f + bx * 4.6f, z0 = -4.0f - bz * 3.2f; var c2 = cift[(bx + bz * 2) % cift.Length]; int taban = 2 + (bx + bz) % 2;
                for (int cx = 0; cx < 3; cx++) for (int cz = 0; cz < 4; cz++)
                {
                    int yuk = Mathf.Max(1, taban - (cx == 2 && cz >= 2 ? 1 : 0) - (bx == 1 && bz == 0 && cx == 0 ? 1 : 0));
                    for (int k = 0; k < yuk; k++) Kont(new Vector3(x0 + cx * 1.28f, k * 0.52f, z0 - cz * 0.52f), 0, c2[cx % 2]);
                }
            }

        // ---- tırlar (rıhtım arkası yol, z ≈ −2.6)
        foreach (var (x, dolu, renk) in new[] { (-6.0f, true, "petrol"), (0.8f, true, "terra"), (6.5f, false, "") })
        {
            Model("Tir", new Vector3(x, 0, -2.55f), 0);
            if (dolu) Kont(new Vector3(x - 0.3f, 0.2f, -2.55f), 0, renk);
        }
        // ---- liman ofisi (kasa) + direkler
        Model("Ofis", new Vector3(8.6f, 0, -6.2f), 0);
        foreach (var x in new[] { -9.6f, -4.4f, 0.6f, 5.6f }) Model("Direk", new Vector3(x, 0, -2.0f), 90);

        // ---- arka plan: yalnızca seyrek ağaçlar (ön planda kaba kutu yok)
        foreach (var (x, z, h) in new[] { (-12.0f, -13.0f, 1.8f), (-11.2f, -12.6f, 1.2f), (11.8f, -12.2f, 2.0f), (12.6f, -13.4f, 1.4f), (4f, -13.6f, 1.6f), (4.8f, -13.1f, 1.1f) })
            Koni(h > 1.5f ? "petrol" : "adacayi", new Vector3(x, -0.12f, z), 0.38f, h);

        // ---- ışık, kamera, post
        Ortam("#FFF1E0", new Vector3(40, -55, 0), 1.25f, "#E9E2E6", "#D7D9DE", "#9FB0B4", "#EBC9B8", "#EFE7DD", "#A9C3C4", "#DCE3DF", 70, 160);
        Kamera(15.5f, new Vector3(1.6f, 0.4f, -2.2f));
        Post(0.18f, -2, -4, 4, 0.2f, 0.16f);
        AssetDatabase.SaveAssets();
        System.IO.Directory.CreateDirectory("Assets/_Portlight/Scenes");
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), "Assets/_Portlight/Scenes/HedefEkran.unity");
        Debug.Log("Portlight hedef ekranı kuruldu");
    }

    static void GemiYuk(Transform gemi, float guverte, int[] katlar)
    {
        for (int sira = 0; sira < katlar.Length; sira++)
            for (int en = 0; en < 4; en++)
            {
                int kat = Mathf.Max(0, katlar[sira] - (en == 3 && sira % 2 == 0 ? 1 : 0));
                for (int k = 0; k < kat; k++)
                {
                    var c = Kont(Vector3.zero, 0, KONT[(sira * 2 + en + k) % KONT.Length]);
                    c.transform.SetParent(gemi, false); c.transform.localPosition = new Vector3(-3.3f + sira * 1.27f, guverte + k * 0.52f, -0.78f + en * 0.52f);
                }
            }
    }

    static GameObject Kont(Vector3 p, float ry, string renk) => Model("Konteyner", p, ry, renk);

    static GameObject Model(string ad, Vector3 p, float ry, string govde = null, float olcek = 1f)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL + ad + ".fbx");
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
