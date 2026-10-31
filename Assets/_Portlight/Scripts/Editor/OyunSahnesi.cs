using System.IO;
using System.Linq;
using Portlight;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;
using static TS;

// Portlight oyun sahnesi (M1): hedef ekran düzeni (Palet A) + çalışma zamanı bileşenleri (simülasyon, gün döngüsü,
// kamera, arayüz) + model kataloğu. Menü: Portlight > Oyun Sahnesini Kur
public static class OyunSahnesi
{
    const string KATALOG = "Assets/_Portlight/Data/Katalog.asset";

    [MenuItem("Portlight/Oyun Sahnesini Kur")]
    public static void Kur()
    {
        HedefEkran.KurOyun();
        var dekor = new GameObject[SehirGorunum.SehirSayisi]; dekor[1] = HedefEkran.FiyortDekor();
        for (int s = 2; s < SehirGorunum.SehirSayisi; s++) dekor[s] = HedefEkran.SehirDekor(s);
        // ten tonları ve gece parlayan malzemeler
        Mat("ten1", "#E8C4A8", "#B39AA6"); Mat("ten2", "#D2A07E", "#A07E8C"); Mat("ten3", "#A8714E", "#7A566A"); Mat("ten4", "#6E4A34", "#4E3846");
        M["isik"].SetFloat("_Glow", 0); M["isik"].SetFloat("_GeceParla", 1); M["isik"].SetColor("_GlowColor", new Color(1f, 0.85f, 0.6f) * 3.2f);
        M["cam"].SetFloat("_GeceParla", 0.4f); M["cam"].SetColor("_GlowColor", new Color(1f, 0.8f, 0.55f) * 1.6f);

        // ---- katalog: tüm modeller + palet malzemeleri
        Directory.CreateDirectory("Assets/_Portlight/Data");
        var kat = AssetDatabase.LoadAssetAtPath<Katalog>(KATALOG); if (kat == null) { kat = ScriptableObject.CreateInstance<Katalog>(); AssetDatabase.CreateAsset(kat, KATALOG); }
        kat.modeller.Clear(); kat.malzemeler.Clear();
        foreach (var yol in Directory.GetFiles("Assets/_Portlight/Art/Models", "*.fbx"))
            kat.modeller.Add(new Katalog.ModelGiris { ad = Path.GetFileNameWithoutExtension(yol), prefab = AssetDatabase.LoadAssetAtPath<GameObject>(yol) });
        foreach (var kv in M) kat.malzemeler.Add(new Katalog.MalzemeGiris { ad = kv.Key, malzeme = kv.Value });
        EditorUtility.SetDirty(kat);

        // ---- çalışma zamanı kökü
        var dinamik = new GameObject("Dinamik").transform;
        var kok = new GameObject("Portlight"); var oyun = kok.AddComponent<PortlightOyun>();
        oyun.katalog = kat; oyun.dinamik = dinamik;
        oyun.vincler = HedefEkran.Vincler.ToArray();
        oyun.vincArabalari = HedefEkran.Vincler.Select(v => v.transform.Find("VincAraba")).ToArray();
        // saha konteynerleri: alttan üste (önce zemin kat), aynı katta karışık sıra → doluluk her bloğa yayılır
        var r = new System.Random(5);
        oyun.sahaKonteynerleri = HedefEkran.SahaListesi.OrderBy(o => Mathf.Round(o.transform.localPosition.y * 10)).ThenBy(_ => r.Next()).ToList();

        // ---- gün döngüsü
        var gun = kok.AddComponent<GunDongusu>(); oyun.gun = gun;
        gun.gunes = Object.FindAnyObjectByType<Light>(); gun.gok = RenderSettings.skybox; gun.su = M["su"]; gun.volume = Object.FindAnyObjectByType<Volume>();
        gun.kareler = GunDongusu.Varsayilan();

        // ---- şehir görünümü: palet (Ege / fiyort), şehir 2 dekoru
        var sg = kok.AddComponent<SehirGorunum>(); sg.dekor = dekor; sg.gun = gun; sg.malzemeler.Clear();
        foreach (var kv in HedefEkran.SehirRenk(0))
        {
            var rk = new SehirGorunum.Renk { ad = kv.Key, malzeme = M[kv.Key] };
            for (int s = 0; s < SehirGorunum.SehirSayisi; s++) { var c = HedefEkran.SehirRenk(s)[kv.Key]; rk.r[s] = Hex(c.Item1); rk.g[s] = Hex(c.Item2); }
            sg.malzemeler.Add(rk);
        }
        for (int s = 2; s < SehirGorunum.SehirSayisi; s++) sg.ogle[s] = HedefEkran.SehirOgle(s);
        oyun.gorunum = sg;

        // ---- ses: efektler, ortam döngüleri, şehir müzikleri (Tools/Ses/portlight_ses.py)
        const string SES = "Assets/_Portlight/Audio/";
        foreach (var yol in Directory.GetFiles(SES + "Muzik", "*.ogg")) { var im = (AudioImporter)AssetImporter.GetAtPath(yol); var ay = im.defaultSampleSettings; ay.loadType = AudioClipLoadType.Streaming; ay.compressionFormat = AudioCompressionFormat.Vorbis; ay.quality = 0.6f; im.defaultSampleSettings = ay; im.SaveAndReimport(); }
        var sesS = kok.AddComponent<SesServisi>(); sesS.efektler.Clear();
        foreach (var yol in Directory.GetFiles(SES + "Efekt", "*.wav")) sesS.efektler.Add(new SesServisi.Klip { ad = Path.GetFileNameWithoutExtension(yol), klip = AssetDatabase.LoadAssetAtPath<AudioClip>(yol) });
        string[] muzik = { "ege", "fiyort", "mercan", "col", "kanal", "teras" };
        for (int i = 0; i < muzik.Length; i++) sesS.muzikler[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(SES + "Muzik/" + muzik[i] + ".ogg");
        sesS.dalga = AssetDatabase.LoadAssetAtPath<AudioClip>(SES + "Ortam/dalga.ogg"); sesS.yagmur = AssetDatabase.LoadAssetAtPath<AudioClip>(SES + "Ortam/yagmur.ogg"); sesS.vinc = AssetDatabase.LoadAssetAtPath<AudioClip>(SES + "Ortam/vinc.ogg");
        oyun.ses = sesS;

        // ---- hava görselleri (yağmur, kar, sis): yumuşak daire dokulu saydam parçacık malzemesi
        var hava = new GameObject("Hava").AddComponent<HavaEfekt>(); hava.parcacik = ParcacikMalzeme(); hava.gunes = gun.gunes; hava.volume = gun.volume;

        // ---- kamera
        var cam = Camera.main; cam.orthographicSize = 12.5f;
        var kk = cam.gameObject.AddComponent<KameraKontrol>(); kk.xSinir = new Vector2(-8, 10); kk.zSinir = new Vector2(-13, 5);

        // ---- arayüz
        var cgo = new GameObject("Arayuz", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var cv = cgo.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay;
        var cs = cgo.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1170, 2532); cs.matchWidthOrHeight = 0.5f;
        var alan = new GameObject("GuvenliAlan", typeof(RectTransform)); var art = (RectTransform)alan.transform; art.SetParent(cgo.transform, false);
        art.anchorMin = Vector2.zero; art.anchorMax = Vector2.one; art.offsetMin = new Vector2(0, 40); art.offsetMax = new Vector2(0, -80);
        var ui = alan.AddComponent<ArayuzUI>(); ui.yuvarlak = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"); ui.yazi = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Portlight/UI/Fonts/Manrope-Medium.ttf"); ui.yaziKalin = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Portlight/UI/Fonts/Manrope-ExtraBold.ttf"); ui.kamera = cam;
        oyun.arayuz = ui;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        AssetDatabase.SaveAssets();
        var sahne = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.SaveScene(sahne, "Assets/_Portlight/Scenes/Oyun.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/_Portlight/Scenes/Oyun.unity", true) };
        Debug.Log("Portlight oyun sahnesi kuruldu: Assets/_Portlight/Scenes/Oyun.unity");
    }

    static Material ParcacikMalzeme()
    {
        const string DOKU = "Assets/_Portlight/Art/Parcacik.png", MAT = "Assets/_Portlight/Art/Parcacik.mat";
        if (!File.Exists(DOKU))
        {
            var t = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 31.5f; t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1 - d * d) )); }
            File.WriteAllBytes(DOKU, t.EncodeToPNG()); AssetDatabase.ImportAsset(DOKU);
            var imp = (TextureImporter)AssetImporter.GetAtPath(DOKU); imp.alphaIsTransparency = true; imp.mipmapEnabled = false; imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport();
        }
        var m = AssetDatabase.LoadAssetAtPath<Material>(MAT);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, MAT); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(DOKU)); m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_ZWrite", 0);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(m); return m;
    }
}
