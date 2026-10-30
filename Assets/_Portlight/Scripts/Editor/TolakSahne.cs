using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Premium minimal sahne kurucu yardımcıları (Tolak/Minimal + Tolak/Gokyuzu shader'ları).
// Konsept sahneleri bu sınıfı kullanır: Yeni → Mat... → K/P/Koni → Ortam → Kamera → Post → Kaydet.
public static class TS
{
    public static readonly Dictionary<string, Material> M = new();
    public static Transform Kok;
    static string sahneAd;

    public static void Yeni(string ad)
    {
        AssetDatabase.Refresh(); M.Clear(); sahneAd = ad;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Kok = new GameObject(ad).transform;
    }
    public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    /// renk: ana ton, golge: gölgede varılacak ton. hdr > 1: parlayan (bloom) yüzey.
    public static void Mat(string ad, string renk, string golge, float golgeGucu = 0.45f, float alt = 0.12f, float hdr = 1f, float yMax = 4f)
    {
        var yol = $"Assets/Settings/K_{sahneAd}_{ad}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find("Tolak/Minimal")); AssetDatabase.CreateAsset(m, yol); }
        var r = Hex(renk); var g = Hex(golge);
        m.SetColor("_BaseColor", r * hdr);
        m.SetColor("_ShadeColor", new Color(Mathf.Clamp01(g.r / Mathf.Max(0.05f, r.r)), Mathf.Clamp01(g.g / Mathf.Max(0.05f, r.g)), Mathf.Clamp01(g.b / Mathf.Max(0.05f, r.b))));
        m.SetFloat("_ShadowStrength", golgeGucu); m.SetFloat("_HeightDark", alt); m.SetFloat("_HeightMin", 0); m.SetFloat("_HeightMax", yMax);
        EditorUtility.SetDirty(m); M[ad] = m;
    }
    public static Transform G(string ad, Vector3 p, float ry = 0, Transform par = null)
    {
        var g = new GameObject(ad).transform; g.SetParent(par != null ? par : Kok, false); g.localPosition = p; g.localRotation = Quaternion.Euler(0, ry, 0); return g;
    }
    public static GameObject P(PrimitiveType t, string mat, Vector3 p, Vector3 s, Vector3 rot = default, Transform par = null)
    {
        var o = GameObject.CreatePrimitive(t); Object.DestroyImmediate(o.GetComponent<Collider>());
        o.transform.SetParent(par != null ? par : Kok, false); o.transform.localPosition = p; o.transform.localRotation = Quaternion.Euler(rot); o.transform.localScale = s;
        o.GetComponent<MeshRenderer>().sharedMaterial = M[mat]; return o;
    }
    public static GameObject K(string mat, Vector3 p, Vector3 s, float ry = 0, Transform par = null) => P(PrimitiveType.Cube, mat, p, s, new Vector3(0, ry, 0), par);
    public static GameObject Sil(string mat, Vector3 p, float cap, float yuk, Transform par = null) => P(PrimitiveType.Cylinder, mat, p, new Vector3(cap, yuk / 2f, cap), default, par);

    /// Düz yüzeyli koni/piramit (taban merkezi p). dilim=4 → piramit.
    public static GameObject Koni(string mat, Vector3 p, float r, float h, int dilim = 10, Transform par = null, float ry = 0)
    {
        var v = new List<Vector3>(); var tri = new List<int>();
        for (int i = 0; i < dilim; i++)
        {
            float a0 = i * Mathf.PI * 2 / dilim, a1 = (i + 1) * Mathf.PI * 2 / dilim;
            var b0 = new Vector3(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r); var b1 = new Vector3(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r);
            int k = v.Count; v.Add(b0); v.Add(new Vector3(0, h, 0)); v.Add(b1); tri.AddRange(new[] { k, k + 1, k + 2 });
            k = v.Count; v.Add(b0); v.Add(b1); v.Add(Vector3.zero); tri.AddRange(new[] { k, k + 1, k + 2 });
        }
        var mesh = new Mesh { name = "Koni" }; mesh.SetVertices(v); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var o = new GameObject("Koni"); o.transform.SetParent(par != null ? par : Kok, false); o.transform.localPosition = p; o.transform.localRotation = Quaternion.Euler(0, ry, 0);
        o.AddComponent<MeshFilter>().sharedMesh = mesh; o.AddComponent<MeshRenderer>().sharedMaterial = M[mat]; return o;
    }

    public static void Ortam(string gunesRenk, Vector3 gunesAci, float gunesGuc, string ambUst, string ambUfuk, string ambAlt,
        string gokUst, string gokUfuk, string gokAlt, string sis, float sisBas, float sisSon)
    {
        var gunes = new GameObject("Gunes").AddComponent<Light>(); gunes.type = LightType.Directional; gunes.transform.rotation = Quaternion.Euler(gunesAci);
        gunes.color = Hex(gunesRenk); gunes.intensity = gunesGuc; gunes.shadows = LightShadows.Soft; gunes.shadowStrength = 1f; gunes.shadowBias = 0.05f; gunes.shadowNormalBias = 0.4f;
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = Hex(ambUst); RenderSettings.ambientEquatorColor = Hex(ambUfuk); RenderSettings.ambientGroundColor = Hex(ambAlt);
        var gok = new Material(Shader.Find("Tolak/Gokyuzu")); gok.SetColor("_Top", Hex(gokUst)); gok.SetColor("_Horizon", Hex(gokUfuk)); gok.SetColor("_Bottom", Hex(gokAlt));
        var yol = $"Assets/Settings/K_{sahneAd}_Gok.mat"; AssetDatabase.DeleteAsset(yol); AssetDatabase.CreateAsset(gok, yol); RenderSettings.skybox = gok;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = Hex(sis); RenderSettings.fogStartDistance = sisBas; RenderSettings.fogEndDistance = sisSon;
    }
    public static void Kamera(float boyut, Vector3 hedef, float rx = 32, float ry = 45)
    {
        var cam = new GameObject("Kamera").AddComponent<Camera>(); cam.tag = "MainCamera";
        cam.orthographic = true; cam.orthographicSize = boyut; cam.nearClipPlane = 0.1f; cam.farClipPlane = 300;
        cam.transform.rotation = Quaternion.Euler(rx, ry, 0); cam.transform.position = hedef - cam.transform.forward * 80f; cam.clearFlags = CameraClearFlags.Skybox;
        var cd = cam.GetUniversalAdditionalCameraData(); cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; cd.antialiasingQuality = AntialiasingQuality.High;
    }
    public static void Post(float pozlama = 0.2f, float kontrast = -4f, float doygunluk = -6f, float sicaklik = 4f, float bloom = 0.15f, float vinyet = 0.16f)
    {
        var profil = ScriptableObject.CreateInstance<VolumeProfile>();
        profil.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
        var ca = profil.Add<ColorAdjustments>(true); ca.postExposure.Override(pozlama); ca.contrast.Override(kontrast); ca.saturation.Override(doygunluk);
        var bl = profil.Add<Bloom>(true); bl.threshold.Override(1.0f); bl.intensity.Override(bloom); bl.scatter.Override(0.65f);
        var vg = profil.Add<Vignette>(true); vg.intensity.Override(vinyet); vg.smoothness.Override(0.6f);
        profil.Add<WhiteBalance>(true).temperature.Override(sicaklik);
        var yol = $"Assets/Settings/K_{sahneAd}_Post.asset"; AssetDatabase.DeleteAsset(yol); AssetDatabase.CreateAsset(profil, yol);
        foreach (var c in profil.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, profil); }
        var vol = new GameObject("PostProcess").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = profil;
        if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) { urp.shadowDistance = 120; urp.msaaSampleCount = 4; urp.supportsHDR = true; EditorUtility.SetDirty(urp); }
    }
    public static void Kaydet()
    {
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), $"Assets/Scenes/Konsept_{sahneAd}.unity");
        Debug.Log($"Konsept sahnesi kuruldu: {sahneAd}");
    }
}
