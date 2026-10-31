using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Portlight
{
    /// Hava olaylarının görüntüsü: fırtınada yağmur + kararan ışık + daha sert dalga, siste daralan görüş, buzlanmada kar
    /// (fiyortta hafif kar hep yağar). Etkiler yumuşakça açılıp kapanır. GunDongusu'ndan sonra çalışır (LateUpdate)
    /// ve onun her karede yazdığı ışık/sis değerlerini çarpar.
    public class HavaEfekt : MonoBehaviour
    {
        public Material parcacik;   // yumuşak daire, saydam (OyunSahnesi kurar)
        public Light gunes; public Volume volume;
        public float Firtina { get; private set; }
        public float Sis { get; private set; }
        public float Kar { get; private set; }
        ParticleSystem yagmur, kar, pus; ColorAdjustments ca; float sisBas, sisSon, kontrast0, doyg0; Color filtre0 = Color.white; Camera cam;
        static readonly Color SisRenk = new(0.80f, 0.83f, 0.85f), FirtinaSis = new(0.55f, 0.6f, 0.66f);

        void Start()
        {
            cam = Camera.main; sisBas = RenderSettings.fogStartDistance; sisSon = RenderSettings.fogEndDistance;
            if (volume && volume.profile && volume.profile.TryGet(out ca)) { kontrast0 = ca.contrast.value; doyg0 = ca.saturation.value; filtre0 = ca.colorFilter.overrideState ? ca.colorFilter.value : Color.white; ca.contrast.overrideState = ca.saturation.overrideState = ca.colorFilter.overrideState = true; }
            yagmur = Sistem("Yagmur", 0.6f, 0.045f, new Color(0.92f, 0.95f, 1f, 0.26f), true);
            kar = Sistem("Kar", 7f, 0.13f, new Color(1f, 1f, 1f, 0.9f), false);
            // pus: suyun ve rıhtımın üstünde yavaşça sürüklenen büyük yumuşak sis kümeleri (ortografik kamerada sis mesafesi işe yaramaz)
            pus = Sistem("Pus", 14f, 1f, new Color(0.93f, 0.95f, 0.96f, 0.22f), false);
            var pm = pus.main; pm.startSize = new ParticleSystem.MinMaxCurve(7f, 14f); pm.maxParticles = 160; pm.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            var pv = pus.velocityOverLifetime; pv.x = new ParticleSystem.MinMaxCurve(0.4f, 1.1f); pv.y = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f); pv.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            var psh = pus.shape; psh.scale = new Vector3(60, 3, 60);
            var col = pus.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.25f), new GradientAlphaKey(1, 0.75f), new GradientAlphaKey(0, 1) }); col.color = gr;
        }

        ParticleSystem Sistem(string ad, float omur, float boyut, Color renk, bool cizgi)
        {
            var go = new GameObject(ad); go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = omur; m.startSpeed = 0; m.startSize = boyut; m.startColor = renk; m.maxParticles = cizgi ? 900 : 700;
            m.simulationSpace = ParticleSystemSimulationSpace.World; m.playOnAwake = false;
            var e = ps.emission; e.rateOverTime = 0;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(44, 0.1f, 44);
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            if (cizgi) { v.x = 8f; v.y = -30f; v.z = 0f; }   // ~15° eğik
            else { v.x = new ParticleSystem.MinMaxCurve(0.2f, 1.2f); v.y = new ParticleSystem.MinMaxCurve(-2.8f, -1.6f); v.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f); }
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = parcacik; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            if (cizgi) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.03f; r.lengthScale = 1f; }
            ps.Play(); return ps;
        }

        void LateUpdate()
        {
            var oyun = PortlightOyun.Ornek; var o = oyun ? oyun.Olay : null; if (o == null) return;
            bool fiyort = (oyun.Veri.meta?.sehir ?? 0) == 1;
            float hf = o.FirtinaKalan > 0 ? 1 : o.Teklif == OlayYoneticisi.Tur.Firtina ? 0.35f : 0;
            float hs = o.SisKalan > 0 ? 1 : o.Teklif == OlayYoneticisi.Tur.Sis ? 0.4f : 0;
            float hk = o.BuzKalan > 0 ? 1 : o.Teklif == OlayYoneticisi.Tur.Buz ? 0.5f : fiyort ? 0.18f : 0;
            float dt = Time.deltaTime;
            Firtina = Mathf.MoveTowards(Firtina, hf, dt * 0.4f); Sis = Mathf.MoveTowards(Sis, hs, dt * 0.3f); Kar = Mathf.MoveTowards(Kar, hk, dt * 0.4f);

            // görüş: sis ve fırtına sisi limana yaklaştırır (kamera ~80 birim uzakta)
            float g = Mathf.Max(Sis, Firtina * 0.55f);
            RenderSettings.fogStartDistance = Mathf.Lerp(sisBas, 52, g); RenderSettings.fogEndDistance = Mathf.Lerp(sisSon, 104, g);
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(RenderSettings.fogColor, SisRenk, Sis * 0.7f), FirtinaSis, Firtina * 0.6f);
            // ışık: fırtınada güneş ve ortam kararır, pozlama düşer
            if (gunes) gunes.intensity *= 1 - 0.6f * Firtina;
            float k = 1 - 0.32f * Firtina;
            RenderSettings.ambientSkyColor *= k; RenderSettings.ambientEquatorColor *= k; RenderSettings.ambientGroundColor *= k;
            if (ca != null)
            {
                // pus: kontrast ve doygunluk düşer, görüntü açık gri-maviye kayar
                ca.postExposure.value += 0.12f * Sis - 0.35f * Firtina;
                ca.contrast.value = kontrast0 - 28 * Sis - 6 * Firtina; ca.saturation.value = doyg0 - 30 * Sis - 18 * Firtina;
                ca.colorFilter.value = Color.Lerp(filtre0, new Color(0.9f, 0.94f, 0.98f), Sis * 0.6f);
            }
            oyun.dalga = 1 + 3f * Firtina;
            // fırtına: gökyüzü ve su koyu petrole kayar, liman ışıkları (gece parlaması) sıcak yanar
            if (Firtina > 0.001f)
            {
                var gok = RenderSettings.skybox; var petrol = new Color(0.2f, 0.29f, 0.34f); float f = Firtina * 0.65f;
                if (gok) { gok.SetColor("_Top", Color.Lerp(gok.GetColor("_Top"), petrol * 0.8f, f)); gok.SetColor("_Horizon", Color.Lerp(gok.GetColor("_Horizon"), petrol * 1.4f, f)); gok.SetColor("_Bottom", Color.Lerp(gok.GetColor("_Bottom"), petrol, f)); }
                if (oyun.gun && oyun.gun.su) { var su = oyun.gun.su; su.SetColor("_Shallow", Color.Lerp(su.GetColor("_Shallow"), petrol * 1.5f, f * 0.6f)); su.SetColor("_Deep", Color.Lerp(su.GetColor("_Deep"), petrol * 0.7f, f * 0.6f)); }
                Shader.SetGlobalFloat("_TolakGece", Mathf.Max(Shader.GetGlobalFloat("_TolakGece"), 0.4f * Firtina));
            }

            // parçacıklar kameranın baktığı yerin üstünde
            if (cam)
            {
                var ray = new Ray(cam.transform.position, cam.transform.forward); float t = -ray.origin.y / ray.direction.y; var odak = ray.origin + ray.direction * t;
                transform.position = odak + Vector3.up * 16f;
            }
            var ey = yagmur.emission; ey.rateOverTime = 900 * Firtina;
            var ek = kar.emission; ek.rateOverTime = 110 * Kar;
            var ep = pus.emission; ep.rateOverTime = 9 * Mathf.Max(Sis, Firtina * 0.3f);
            pus.transform.position = transform.position + Vector3.down * 14f;
        }
    }
}
