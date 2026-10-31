using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Portlight
{
    /// Ortografik kamera: tek parmak/fare ile kaydır, iki parmak ya da tekerlekle yakınlaştır, sınırlar içinde kal.
    [RequireComponent(typeof(Camera))]
    public class KameraKontrol : MonoBehaviour
    {
        public Vector2 xSinir = new(-8, 10), zSinir = new(-12, 6);
        public float minBoyut = 9, maxBoyut = 20;
        Camera cam; Vector3 hedef; Vector2? oncekiPoz; float? oncekiMesafe; bool uiUstunde;
        Vector3? odakHedef;
        Vector2 basPoz; float basT, yol;   // dokunma (kaydırmadan kısa basış) algısı   // Odakla(): kamera yere bu noktaya yumuşakça kayar (dokununca iptal)

        void Awake() { cam = GetComponent<Camera>(); hedef = Odak(); }
        Vector3 Odak() { var r = new Ray(transform.position, transform.forward); var t = -r.origin.y / r.direction.y; return r.origin + r.direction * t; }

        /// Kamerayı dünyadaki bir noktaya yumuşakça kaydırır (yeni iskele kurulunca).
        public void Odakla(Vector3 p) => odakHedef = p;
        float sarsKalan, sarsGuc; Vector3 sarsOfset;
        /// Çok hafif kamera sarsıntısı (yalnız mükemmel kaldırma).
        public void Sars(float guc, float sure) { sarsGuc = guc; sarsKalan = sure; }
        void LateUpdate()
        {
            transform.position -= sarsOfset; sarsOfset = Vector3.zero;
            if (sarsKalan > 0) { sarsKalan -= Time.deltaTime; var r = Random.insideUnitCircle * sarsGuc; sarsOfset = transform.right * r.x + transform.up * r.y; transform.position += sarsOfset; }
        }

        void Update()
        {
            if (odakHedef.HasValue)
            {
                var o = Odak(); var d = odakHedef.Value - o; d.y = 0;
                transform.position += d * Mathf.Clamp01(Time.deltaTime * 2.5f); Sinirla();
                if (d.magnitude < 0.05f) odakHedef = null;
            }
            var ts = Touchscreen.current;
            if (ts != null && ts.touches.Count > 0 && ts.touches[0].press.wasReleasedThisFrame) Birakti(ts.touches[0].position.ReadValue());
            if (ts != null && ts.touches.Count > 0 && ts.touches[0].isInProgress)
            {
                int n = 0; foreach (var t in ts.touches) if (t.isInProgress) n++;
                if (n >= 2) { var a = ts.touches[0].position.ReadValue(); var b = ts.touches[1].position.ReadValue(); float m = Vector2.Distance(a, b); if (oncekiMesafe.HasValue) Yakinlas(oncekiMesafe.Value / Mathf.Max(1, m)); oncekiMesafe = m; oncekiPoz = null; return; }
                oncekiMesafe = null; Kaydir(ts.touches[0].position.ReadValue(), ts.touches[0].press.wasPressedThisFrame);
                return;
            }
            oncekiMesafe = null;
            var fare = Mouse.current; if (fare == null) { oncekiPoz = null; return; }
            var tekerlek = fare.scroll.ReadValue().y; if (Mathf.Abs(tekerlek) > 0.01f) Yakinlas(tekerlek > 0 ? 0.92f : 1.08f);
            if (fare.leftButton.isPressed) Kaydir(fare.position.ReadValue(), fare.leftButton.wasPressedThisFrame); else oncekiPoz = null;
            if (fare.leftButton.wasReleasedThisFrame) Birakti(fare.position.ReadValue());
        }
        void Kaydir(Vector2 p, bool yeniBasildi)
        {
            if (yeniBasildi) { basPoz = p; basT = Time.unscaledTime; yol = 0; odakHedef = null; uiUstunde = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(); oncekiPoz = p; return; }
            if (uiUstunde || !oncekiPoz.HasValue) { oncekiPoz = p; return; }
            var d = p - oncekiPoz.Value; oncekiPoz = p; yol += d.magnitude;
            float birim = cam.orthographicSize * 2 / Screen.height;
            var sag = transform.right; var ileri = Vector3.ProjectOnPlane(transform.up, Vector3.up).normalized;
            var hareket = (-sag * d.x - ileri * d.y / Mathf.Sin(transform.eulerAngles.x * Mathf.Deg2Rad)) * birim;
            transform.position += hareket; Sinirla();
        }
        /// Kısa ve kaymayan basış = dokunma: dünyadaki nesneye (iskele, ofis) iletilir.
        void Birakti(Vector2 p)
        {
            if (uiUstunde || yol > 18 || Time.unscaledTime - basT > 0.45f) return;
            if (Physics.Raycast(cam.ScreenPointToRay(p), out var hit, 500)) hit.collider.GetComponentInParent<Dokunulur>()?.Dokun();
        }
        void Yakinlas(float k) { cam.orthographicSize = Mathf.Clamp(cam.orthographicSize * k, minBoyut, maxBoyut); }
        void Sinirla()
        {
            var o = Odak(); var cx = Mathf.Clamp(o.x, xSinir.x, xSinir.y); var cz = Mathf.Clamp(o.z, zSinir.x, zSinir.y);
            transform.position += new Vector3(cx - o.x, 0, cz - o.z);
        }
    }
}
