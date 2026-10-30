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
}
