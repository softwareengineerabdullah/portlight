using UnityEngine;

namespace Portlight
{
    /// Dünyada dokunulabilen nesne (iskele, ofis): KameraKontrol kısa basışta Dokun() çağırır.
    public class Dokunulur : MonoBehaviour
    {
        public int iskele = -1;   // ≥0: iskele kartını açar
        public bool ofis;         // ofis panelini açar
        public void Dokun()
        {
            var o = PortlightOyun.Ornek; if (!o || !o.arayuz) return;
            if (iskele >= 0) o.arayuz.IskeleKartAc(iskele);
            else if (ofis) o.arayuz.OfisAc();
        }
    }
}
