#!/usr/bin/env python3
"""Portlight ses ve müzik sentezi (GDD §13, docs/Tasarim-Ses-Standartlari.md §4).

Hepsi bu dosyada sentezlenir (numpy/scipy): dış kaynak yok, telif yok. Efektler WAV (tepe -1 dB, UI < 300 ms),
ortam döngüleri ve 6 şehir müziği OGG (kesintisiz döngü). Kullanım:
    python3 Tools/Ses/portlight_ses.py [cikis_klasoru]   (varsayılan Assets/_Portlight/Audio)
"""
import os, sys
import numpy as np
import soundfile as sf
from scipy import signal

SR = 44100
rng = np.random.default_rng(1907)   # ses kimliğinin tohumu (tema: sakin liman)


# ------------------------------------------------------------ temel yapı taşları
def t(sure): return np.arange(int(SR * sure)) / SR

def zarf(n, a=0.005, d=0.1, s=0.0, r=0.2, sure=None):
    """ADSR zarfı (saniye)."""
    sure = sure or n / SR
    x = np.zeros(n); A, D, R = int(a * SR), int(d * SR), int(r * SR)
    S_len = max(0, n - A - D - R)
    parcalar = [np.linspace(0, 1, A, endpoint=False), np.linspace(1, s, D, endpoint=False), np.full(S_len, s), np.linspace(s, 0, max(1, n - A - D - S_len))]
    y = np.concatenate(parcalar)[:n]; x[:len(y)] = y; return x

def ussel(n, tau): return np.exp(-np.arange(n) / (tau * SR))

def gurultu(n, renk="pembe"):
    w = rng.standard_normal(n)
    if renk == "beyaz": return w
    b, a = signal.butter(1, 400 / (SR / 2)) if renk == "kahve" else signal.butter(1, 1500 / (SR / 2))
    return signal.lfilter(b, a, w) * (4 if renk == "kahve" else 2)

def suzgec(x, tur, f, derece=2):
    b, a = signal.butter(derece, np.array(f) / (SR / 2), btype=tur); return signal.lfilter(b, a, x)

def yanki(x, sure=1.6, karisim=0.22, on_gecikme=0.02):
    """Basit oda yankısı: üstel sönen gürültü dürtü yanıtıyla evrişim."""
    n = int(sure * SR); ir = rng.standard_normal(n) * ussel(n, sure / 5); ir = suzgec(ir, "low", 5000)
    ir[: int(on_gecikme * SR)] = 0; ir /= np.sqrt(np.sum(ir ** 2)) + 1e-9
    kuru = np.concatenate([x, np.zeros(n)]); islak = np.zeros_like(kuru); c = signal.fftconvolve(x, ir)[: len(kuru)]; islak[: len(c)] = c
    return kuru * (1 - karisim) + islak * karisim

def normalle(x, tepe_db=-1.0):
    m = np.max(np.abs(x)) + 1e-9; return x / m * (10 ** (tepe_db / 20))

def sinus(f, n, faz=0.0): return np.sin(2 * np.pi * f * np.arange(n) / SR + faz)

def marimba(f, sure=1.2, parlak=1.0):
    n = int(sure * SR); y = sinus(f, n) * ussel(n, 0.35) + 0.35 * parlak * sinus(f * 3.98, n) * ussel(n, 0.08) + 0.12 * parlak * sinus(f * 9.2, n) * ussel(n, 0.03)
    return y * zarf(n, a=0.002, d=0.01, s=1, r=0.05)

def rhodes(f, sure=2.0):
    n = int(sure * SR); trem = 1 + 0.15 * sinus(4.5, n)
    y = (sinus(f, n) + 0.3 * sinus(f * 2, n) * ussel(n, 0.4) + 0.08 * sinus(f * 7, n) * ussel(n, 0.05)) * ussel(n, 1.2) * trem
    return y * zarf(n, a=0.004, d=0.02, s=1, r=0.2)

def pad(f, sure):
    n = int(sure * SR); y = sum(sinus(f * (1 + d), n, faz=rng.random() * 6) for d in (-0.004, 0, 0.005)) / 3
    y += 0.25 * sinus(f * 2.002, n); y = suzgec(y, "low", 1800)
    return y * zarf(n, a=sure * 0.3, d=0.1, s=0.9, r=sure * 0.35)

def zil(f, sure=1.0):
    n = int(sure * SR); y = sinus(f, n) * ussel(n, 0.5) + 0.5 * sinus(f * 2.76, n) * ussel(n, 0.25) + 0.25 * sinus(f * 5.4, n) * ussel(n, 0.1)
    return y * zarf(n, a=0.002, d=0.01, s=1, r=0.1)

def tel(f, sure=1.6, parlak=0.5):
    """Karplus-Strong telli çalgı (koto / ud benzeri yumuşak tel)."""
    n = int(sure * SR); p = max(2, int(SR / f)); buf = rng.uniform(-1, 1, p); y = np.zeros(n)
    k = 0.5 + 0.49 * parlak
    for i in range(n):
        y[i] = buf[i % p]; buf[i % p] = k * buf[i % p] + (1 - k) * buf[(i + 1) % p]
        buf[i % p] *= 0.996
    return y * zarf(n, a=0.001, d=0.01, s=1, r=0.05)

def ekle(hedef, x, bas):
    s = int(bas * SR); e = min(len(hedef), s + len(x))
    if s < len(hedef): hedef[s:e] += x[: e - s]


# ------------------------------------------------------------ efektler
def kasa():
    y = np.zeros(int(0.6 * SR)); ekle(y, zil(1318.5, 0.5) * 0.6, 0); ekle(y, zil(1975.5, 0.45) * 0.5, 0.06)
    return normalle(yanki(y, 0.8, 0.18))[: int(0.55 * SR)]

def konteyner():
    n = int(0.28 * SR); govde = sinus(92, n) * ussel(n, 0.06) + 0.6 * sinus(61, n) * ussel(n, 0.09)
    tik = suzgec(gurultu(n, "beyaz"), "band", [600, 2400]) * ussel(n, 0.008) * 0.6
    return normalle(govde + tik)

def yukselt():
    y = np.zeros(int(0.42 * SR))
    for i, f in enumerate((587.3, 740.0, 880.0)): ekle(y, marimba(f, 0.3, 0.8) * (0.8 + 0.1 * i), i * 0.06)
    return normalle(y)

def kaldir_mukemmel():
    y = np.zeros(int(0.9 * SR)); ekle(y, zil(1760, 0.8), 0); ekle(y, zil(2637, 0.6) * 0.5, 0.03)
    n = int(0.12 * SR); ekle(y, suzgec(gurultu(n, "beyaz"), "high", 3000) * ussel(n, 0.03) * 0.25, 0)
    return normalle(yanki(y, 1.0, 0.2))[: int(0.85 * SR)]

def kaldir_kacti():
    n = int(0.3 * SR); y = sinus(196, n) * ussel(n, 0.08) + 0.4 * sinus(185, n) * ussel(n, 0.1)
    return normalle(suzgec(y, "low", 1200)) * 0.8

def olay():
    y = np.zeros(int(0.7 * SR)); ekle(y, rhodes(659.3, 0.5), 0); ekle(y, rhodes(880, 0.6), 0.12)
    return normalle(yanki(y, 0.9, 0.2))[: int(0.7 * SR)]

def kilometre():
    y = np.zeros(int(1.6 * SR))
    for i, f in enumerate((440, 554.4, 659.3, 880)): ekle(y, rhodes(f, 1.3) * 0.7, i * 0.07)
    ekle(y, pad(220, 1.4) * 0.5, 0)
    return normalle(yanki(y, 1.4, 0.25))[: int(1.6 * SR)]

def sandik():
    y = np.zeros(int(1.4 * SR)); notalar = (880, 1046.5, 1318.5, 1568, 2093)
    for i, f in enumerate(notalar): ekle(y, zil(f, 0.6) * (0.5 + 0.1 * i), i * 0.08)
    n = int(1.0 * SR); ekle(y, suzgec(gurultu(n, "beyaz"), "high", 5000) * zarf(n, a=0.3, d=0.1, s=0.6, r=0.5) * 0.08, 0)
    return normalle(yanki(y, 1.2, 0.25))[: int(1.4 * SR)]

def duduk():
    """Gemi düdüğü: uzaktan, alçak, yumuşak (iki ton, hafif vibrato)."""
    n = int(1.8 * SR); vib = 1 + 0.003 * sinus(5, n)
    faz1 = 2 * np.pi * np.cumsum(110 * vib) / SR; faz2 = 2 * np.pi * np.cumsum(138.6 * vib) / SR
    y = (np.sin(faz1) + 0.5 * np.sin(2 * faz1) + 0.6 * np.sin(faz2) + 0.3 * np.sin(2 * faz2)) * zarf(n, a=0.25, d=0.2, s=0.8, r=0.6)
    y = suzgec(y, "low", 900); return normalle(yanki(y, 2.0, 0.35), -4)[: int(2.4 * SR)]

def insaat():
    y = np.zeros(int(0.6 * SR))
    for i in range(3):
        n = int(0.12 * SR); vur = suzgec(gurultu(n, "beyaz"), "band", [1500, 4500]) * ussel(n, 0.015) + 0.5 * sinus(1240 + 60 * i, n) * ussel(n, 0.03)
        ekle(y, vur * (1 - 0.15 * i), i * 0.16)
    return normalle(yanki(y, 0.6, 0.15))[: int(0.6 * SR)]

def tik():
    n = int(0.05 * SR); return normalle(sinus(1800, n) * ussel(n, 0.008) + 0.3 * suzgec(gurultu(n, "beyaz"), "high", 4000) * ussel(n, 0.004)) * 0.7

def anlasma():
    y = np.zeros(int(0.9 * SR))
    for i, f in enumerate((523.3, 659.3, 784)): ekle(y, marimba(f, 0.6) * 0.8, i * 0.05)
    ekle(y, kasa()[: int(0.5 * SR)] * 0.6, 0.18)
    return normalle(yanki(y, 0.9, 0.2))[: int(0.9 * SR)]


# ------------------------------------------------------------ ortam döngüleri (kesintisiz)
def dongu_yap(x, gecis=1.0):
    """Sonu başına yumuşakça bindir: kesintisiz döngü."""
    g = int(gecis * SR); bas, son = x[:g], x[-g:]; k = np.linspace(0, 1, g)
    y = x[:-g].copy(); y[:g] = bas * k + son * (1 - k); return y

def dalga(sure=24):
    n = int((sure + 1.5) * SR); g = gurultu(n, "pembe")
    zarflar = np.zeros(n); i = 0
    while i < n:
        uz = int(rng.uniform(3.5, 6.5) * SR); w = np.sin(np.linspace(0, np.pi, uz)) ** 1.5 * rng.uniform(0.6, 1.0)
        e = min(n, i + uz); zarflar[i:e] = np.maximum(zarflar[i:e], w[: e - i]); i += int(uz * rng.uniform(0.45, 0.7))
    y = suzgec(g, "band", [120, 2200]) * (0.25 + zarflar)
    y += suzgec(gurultu(n, "beyaz"), "high", 3500) * zarflar ** 3 * 0.08   # köpük hışırtısı
    return normalle(dongu_yap(y, 1.5), -6)

def yagmur(sure=16):
    n = int((sure + 1) * SR); y = suzgec(gurultu(n, "beyaz"), "band", [800, 7000]) * 0.5
    damla = np.zeros(n)
    for _ in range(int(sure * 40)):
        i = rng.integers(0, n - 2000); m = 300; damla[i:i + m] += sinus(rng.uniform(2500, 5000), m) * ussel(m, 0.003) * rng.uniform(0.2, 0.6)
    return normalle(dongu_yap(y + damla, 1.0), -8)

def gok_gurultusu():
    n = int(4.5 * SR); y = suzgec(gurultu(n, "kahve"), "low", 180) * zarf(n, a=0.4, d=1.0, s=0.5, r=2.5)
    y *= 1 + 0.6 * suzgec(rng.standard_normal(n), "low", 6)
    return normalle(yanki(y, 2.5, 0.3), -4)[: n]

def marti():
    """Uzak martı: aşağı kayan iki-üç kısa çığlık (FM)."""
    y = np.zeros(int(1.6 * SR))
    for i in range(rng.integers(2, 4)):
        n = int(rng.uniform(0.18, 0.3) * SR); f = np.linspace(rng.uniform(1900, 2300), rng.uniform(1200, 1500), n)
        mod = 1 + 0.08 * np.sin(2 * np.pi * 38 * np.arange(n) / SR)
        s = np.sin(2 * np.pi * np.cumsum(f * mod) / SR); s = s + 0.3 * np.sin(2 * 2 * np.pi * np.cumsum(f * mod) / SR)
        ekle(y, suzgec(s, "band", [900, 4500]) * zarf(n, a=0.02, d=0.05, s=0.7, r=0.08), i * rng.uniform(0.28, 0.4))
    return normalle(yanki(y, 1.5, 0.35), -6)[: int(1.6 * SR)]

def vinc_motor(sure=4):
    n = int((sure + 0.5) * SR); y = sum(sinus(f, n) * a for f, a in ((58, 1), (116, 0.5), (174, 0.25)))
    y *= 1 + 0.1 * sinus(7, n); y += suzgec(gurultu(n, "pembe"), "low", 600) * 0.3
    return normalle(dongu_yap(y, 0.5), -10)


# ------------------------------------------------------------ müzik (6 şehir, üretken pentatonik döngü)
NOTA = {n: 440 * 2 ** ((i - 9) / 12) for i, n in enumerate(["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"])}
def fr(ad, oktav): return NOTA[ad] * 2 ** (oktav - 4)

SEHIRLER = [
    # ad, bpm, dizi (pentatonik), akorlar (kök, üçlü, beşli dizi içinden), lead çalgı, tohum
    ("ege", 84, ["D", "E", "F#", "A", "B"], [("D", "F#", "A"), ("B", "D", "F#"), ("G", "B", "D"), ("A", "C#", "E")], "marimba", 11),
    ("fiyort", 70, ["A", "C", "D", "E", "G"], [("A", "C", "E"), ("F", "A", "C"), ("C", "E", "G"), ("G", "B", "D")], "zil", 22),
    ("mercan", 92, ["G", "A", "B", "D", "E"], [("G", "B", "D"), ("E", "G", "B"), ("C", "E", "G"), ("D", "F#", "A")], "marimba", 33),
    ("col", 78, ["D", "F", "G", "A", "C"], [("D", "F", "A"), ("A#", "D", "F"), ("C", "E", "G"), ("A", "C", "E")], "tel", 44),
    ("kanal", 76, ["F", "G", "A", "C", "D"], [("F", "A", "C"), ("D", "F", "A"), ("A#", "D", "F"), ("C", "E", "G")], "rhodes", 55),
    ("teras", 68, ["E", "G", "A", "B", "D"], [("E", "G", "B"), ("C", "E", "G"), ("G", "B", "D"), ("D", "F#", "A")], "tel", 66),
]

def muzik(ad, bpm, dizi, akorlar, lead, tohum, olcu=16):
    r = np.random.default_rng(tohum); vurus = 60 / bpm; olcu_sure = 4 * vurus; toplam = olcu * olcu_sure
    y = np.zeros(int((toplam + 4) * SR))
    for o in range(olcu):
        k = akorlar[(o // 2) % len(akorlar)]; bas = o * olcu_sure
        # pad: akorun üç notası, iki ölçü boyunca
        if o % 2 == 0:
            for nota in k: ekle(y, pad(fr(nota, 3), olcu_sure * 2.2) * 0.16, bas)
        # bas: kök, 1. ve 3. vuruş
        for v in (0, 2): ekle(y, suzgec(rhodes(fr(k[0], 2), vurus * 1.6), "low", 500) * 0.35, bas + v * vurus)
        # melodi: dizide rastgele yürüyüş, sekizlik ızgara, boşluklu
        derece = r.integers(0, len(dizi))
        for s in range(8):
            if r.random() < (0.45 if s % 2 == 0 else 0.22):
                derece = int(np.clip(derece + r.choice([-2, -1, -1, 0, 1, 1, 2]), 0, len(dizi) * 2 - 1))
                f = fr(dizi[derece % len(dizi)], 4 + derece // len(dizi)); zaman = bas + s * vurus / 2
                if lead == "marimba": not_ = marimba(f, 1.0, 0.8) * 0.33
                elif lead == "zil": not_ = zil(f, 1.6) * 0.22
                elif lead == "tel": not_ = tel(f, 1.4, 0.55) * 0.35
                else: not_ = rhodes(f, 1.2) * 0.3
                ekle(y, not_ * r.uniform(0.75, 1.0), zaman)
        # hafif doku: her ölçünün sonunda yumuşak fırça (dalgaya uyumlu)
        n = int(vurus * SR); ekle(y, suzgec(gurultu(n, "pembe"), "band", [2000, 6000]) * zarf(n, a=vurus * 0.6, d=0.05, s=0.3, r=vurus * 0.3) * 0.03, bas + 3 * vurus)
    y = yanki(y, 2.2, 0.28)
    # döngü: kuyruğu başa bindir
    L = int(toplam * SR); kuyruk = y[L: L + int(3 * SR)]; y = y[:L].copy(); y[: len(kuyruk)] += kuyruk
    st = np.stack([y, np.roll(y, int(0.012 * SR))], axis=1)   # hafif stereo genişlik
    return normalle(st, -3)


def main():
    cikis = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "../../Assets/_Portlight/Audio")
    os.makedirs(os.path.join(cikis, "Efekt"), exist_ok=True); os.makedirs(os.path.join(cikis, "Ortam"), exist_ok=True); os.makedirs(os.path.join(cikis, "Muzik"), exist_ok=True)
    efekt = dict(kasa=kasa, konteyner=konteyner, yukselt=yukselt, kaldir_mukemmel=kaldir_mukemmel, kaldir_kacti=kaldir_kacti, olay=olay,
                 kilometre=kilometre, sandik=sandik, duduk=duduk, insaat=insaat, tik=tik, anlasma=anlasma, gok=gok_gurultusu, marti=marti)
    for ad, f in efekt.items():
        x = f(); k = int(0.015 * SR); x[-k:] *= np.linspace(1, 0, k)   # sonda tık olmasın
        sf.write(os.path.join(cikis, "Efekt", ad + ".wav"), x.astype(np.float32), SR, subtype="PCM_16"); print("efekt", ad, f"{len(x) / SR:.2f} sn")
    for ad, f in dict(dalga=dalga, yagmur=yagmur, vinc=vinc_motor).items():
        x = f(); sf.write(os.path.join(cikis, "Ortam", ad + ".ogg"), x.astype(np.float32), SR, format="OGG", subtype="VORBIS"); print("ortam", ad, f"{len(x) / SR:.1f} sn")
    for s in SEHIRLER:
        x = muzik(*s); sf.write(os.path.join(cikis, "Muzik", s[0] + ".ogg"), x.astype(np.float32), SR, format="OGG", subtype="VORBIS"); print("müzik", s[0], f"{len(x) / SR:.1f} sn")

if __name__ == "__main__":
    main()
