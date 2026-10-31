// Portlight denge simülasyonu (GDD §8.3 tempo tablosu). Unity dışında saf C# oyun kodunu çalıştırır.
// Kullanım: dotnet run -c Release -- [gün=30] [oturum/gün=4] [dakika/oturum=8]
using System;
using System.Collections.Generic;
using Portlight;

int gunSayi = args.Length > 0 && int.TryParse(args[0], out var g0) ? g0 : 30;
int oturum = args.Length > 1 ? int.Parse(args[1]) : 4;
double dakika = args.Length > 2 ? double.Parse(args[2]) : 8;
bool franchiseYok = args.Length > 3 && args[3] == "nofr";
bool iskeleAl = !(args.Length > 4 && args[4] == "noisk");
bool ofisAl = !(args.Length > 5 && args[5] == "noofis");
if (args.Length > 0 && args[0] == "kaptan") { foreach (var k in MetaServisi.Kaptanlar) Console.WriteLine($"{k.id,2} {k.ad,-14} {k.nadir,-7} {k.rol,-7} {k.bonus}"); return; }
var r = new Random(42);
var v = new LimanVerisi();
var meta = new MetaServisi(v);
var sim = new LimanSim(v); meta.Bagla(sim);
var olay = new OlayYoneticisi(sim, 11);
var mon = new MonetizeServisi(v, meta);
var ofis = new OfisServisi(v, meta, sim);
var etk = new EtkinlikServisi(v, meta); sim.GemiAyrildi += () => etk.Ekle(EtkinlikServisi.GemiPuan, 0);
const double dt = 0.25;
double t = 0;   // oyun içi geçen toplam saniye (aktif + çevrimdışı)
var olaylar = new List<string>();
void Not(string s) { olaylar.Add($"gün {t / 86400 + 1:0.0} ({t / 3600:0.0} sa): {s}"); }
bool panamax = false, kaptan = false; int sonSv = 1;
double aktifSn = 0; int dalSay = 0;

for (int gun = 0; gun < gunSayi; gun++)
{
    long gunNo = MonetizeServisi.SezonBaslangicGun + gun; mon.Adim(gunNo * 86400, gunNo);
    meta.GorevKontrol(gunNo); meta.GirisKontrol(gunNo, r); etk.Adim(gunNo);
    for (int o = 0; o < oturum; o++)
    {
        // oturum başı: çevrimdışı kazanç (oturum araları ~ (24 sa - aktif) / oturum)
        double ara = (86400 - oturum * dakika * 60) / oturum;
        if (gun + o > 0) { sim.InsaatIlerle(ara); ofis.CevrimdisiIlerle(ara); v.kasa += Ekonomi.CevrimdisiKazanc(v, ara); v.toplam += Ekonomi.CevrimdisiKazanc(v, ara); t += ara; }
        double son = dakika * 60, kasaT = 0;
        for (double s = 0; s < son; s += dt)
        {
            etk.Uygula(v.c); sim.Adim(dt); olay.Adim(dt); meta.Adim(); ofis.Adim(dt);
            while (etk.Hazir > 0) etk.Al(r);
            if (ofisAl && v.ofis.bekleyen.Count > 0 && ofis.SozlesmeYeri) { var sn = ofis.Teklif(0, 0.1); if (sn == OfisServisi.Sonuc.KarsiTeklif) ofis.KarsiKabul(0); }
            if (ofisAl && v.ofis.ilanlar.Count > 0 && ofis.SozlesmeYeri && v.para >= v.ofis.ilanlar[0].teminat) { ofis.IhaleTeklif(0, 0.1, out _); } t += dt; aktifSn += dt;
            if (olay.Teklif != OlayYoneticisi.Tur.Yok && olay.TeklifKalan < 27) olay.Sec(true);
            // mükemmel kaldırma: her gemide bir deneme, %50 isabet (vinç kaptanı varsa %70 kendiliğinden)
            if (sim.asama == LimanSim.GemiAsama.Yanasik && sim.yanasmaSure < dt * 1.5) { var p = v.c.otoKaldirma ? 0.7 : 0.5; if (r.NextDouble() < p) { sim.kaldirmaBonus = 1.2; meta.Say(Sayac.Kaldirma, 1); } }
            kasaT += dt; if (kasaT >= 20) { kasaT = 0; if (sim.KasaTopla() > 0) meta.Say(Sayac.KasaTopla, 1); }
            // satın alma: en iyi gelir artışı / maliyet oranlı yükseltme (darboğaz önce)
            // lisans için biriktir: franchise açık, bir sonraki şehrin ★ şartı tutuyor ama para yetmiyor
            int yeni = v.meta.acikSehir + 1;
            bool biriktir = meta.FranchiseAcik && !franchiseYok && yeni < MetaServisi.Sehirler.Length && meta.YildizYeter(yeni) && v.para < meta.Lisans(yeni);
            for (int k = 0; k < 5 && !biriktir; k++)
            {
                Birim? en = null; double enOran = 0;
                foreach (Birim b in Enum.GetValues(typeof(Birim)))
                {
                    var c = Ekonomi.Maliyet(v, b); if (c > v.para) continue;
                    double once = Ekonomi.GelirSn(v); v.Arttir(b); double sonra = Ekonomi.GelirSn(v); Geri(v, b);
                    double oran = (sonra - once) / c + (b == Ekonomi.Darbogaz(v) ? 1e-9 : 0);
                    if (oran > enOran || en == null) { enOran = oran; en = b; }
                }
                // iskele: aynı oranla yarışır (yalnız eşik geçildiyse)
                if (iskeleAl && Ekonomi.IskeleAcik(v) && Ekonomi.IskeleMaliyet(v) <= v.para)
                {
                    double once = Ekonomi.GelirSn(v); v.iskele++; double sonra = Ekonomi.GelirSn(v); v.iskele--;
                    if ((sonra - once) / Ekonomi.IskeleMaliyet(v) > enOran) { sim.IskeleKur(); Not($"iskele {v.iskele} (R{v.rihtim})"); continue; }
                }
                // iskele dalları: aynı oranla yarışır (inşaat ekibi boşsa)
                if (iskeleAl && v.insaatYer < 0)
                {
                    int eY = -1, eD = -1; double eO = enOran;
                    for (int yer = 0; yer < Ekonomi.Iskele(v); yer++)
                        for (int dal = 0; dal < 3; dal++)
                        {
                            if (!Ekonomi.IskeleHazir(v, yer) || Ekonomi.DalSv(v, yer, dal) >= Ekonomi.DalMax) continue;
                            var c = Ekonomi.DalMaliyet(v, yer, dal); if (c > v.para) continue;
                            var kk = v.iskeleler[yer]; double once = Ekonomi.GelirSn(v);
                            if (dal == 0) kk.ray++; else if (dal == 1) kk.palamar++; else kk.dogrudan++;
                            double sonra = Ekonomi.GelirSn(v);
                            if (dal == 0) kk.ray--; else if (dal == 1) kk.palamar--; else kk.dogrudan--;
                            if ((sonra - once) / c > eO) { eO = (sonra - once) / c; eY = yer; eD = dal; }
                        }
                    if (eY >= 0 && sim.DalYukselt(eY, eD)) { dalSay++; continue; }
                }
                if (ofisAl && ofis.Kur()) continue;
                if (ofisAl && v.ofis.sv > 0 && v.ofis.sv < OfisServisi.MaxSv && ofis.YukseltMaliyet < v.para * 0.3) { ofis.Yukselt(); continue; }
                if (ofisAl && ofis.MasaAc()) { Not("ihale masası"); continue; }
                if (en == null || !sim.Yukselt(en.Value)) break;
                meta.Say(Sayac.Yukseltme, 1);
            }
        }
        // oturum sonu: görevler, başarımlar, sandık, kaptan ataması, franchise, ağaç
        foreach (var g in v.meta.gunluk) meta.GorevAl(g); meta.BonusAl();
        foreach (var g in v.meta.haftalik) meta.GorevAl(g);
        for (int z = 0; z < 8; z++) while (meta.BasarimAl(z)) { }
        while (v.meta.elmas >= MetaServisi.SandikElmas) { var id = meta.SandikAc(r); Not($"sandık → {MetaServisi.Kaptanlar[id].ad} ({MetaServisi.Kaptanlar[id].nadir})"); }
        foreach (var k in v.meta.kaptanlar)
        {
            var tn = MetaServisi.Kaptanlar[k.id]; int mevcut = meta.Atanan(tn.rol);
            if (mevcut < 0 || MetaServisi.KaptanBonus(tn.nadir, k.sv) > MetaServisi.KaptanBonus(MetaServisi.Kaptanlar[mevcut].nadir, meta.Kaptan(mevcut).sv)) meta.Ata(k.id);
        }
        if (gun == 0) Console.WriteLine($"  oturum {o + 1}: xp {MetaServisi.Xp(v)} R{v.rihtim} V{v.vinc} S{v.saha} T{v.tasima}");
        if (!panamax && v.rihtim >= 5) { panamax = true; Not("Panamax (rıhtım 5)"); }
        if (!kaptan && v.meta.kaptanlar.Count > 0) { kaptan = true; Not("ilk kaptan"); }
        if (meta.Seviye / 5 > sonSv / 5) Not($"Liman Sv {meta.Seviye} (şehir {v.meta.sehir + 1})"); sonSv = meta.Seviye;
        if (meta.FranchiseAcik && !franchiseYok)
        {
            int y = meta.YildizKazanc(); int hedef = meta.SonrakiSehir;
            var lis = meta.Lisans(hedef); meta.Franchise(hedef); Not($"FRANCHISE +{y}★ → şehir {hedef + 1} (lisans {Ekonomi.Sayi(lis)}) (★ toplam {v.meta.yildizToplam}, çarpan ×{MetaServisi.YildizCarpan(v.meta.yildizToplam):0.00})");
            bool aldi = true; while (aldi) { aldi = false; Dal? enD = null; int enC = int.MaxValue; foreach (Dal d in Enum.GetValues(typeof(Dal))) { if (meta.AgacKademe(d) >= MetaServisi.AgacMax[(int)d]) continue; int c = MetaServisi.AgacMaliyet(d, meta.AgacKademe(d)); if (c < enC) { enC = c; enD = d; } } if (enD != null && meta.AgacAl(enD.Value)) aldi = true; }
            sonSv = 1;
        }
    }
    Console.WriteLine($"gün {gun + 1,2}: xp {MetaServisi.Xp(v)} şehir {v.meta.sehir + 1} Sv {meta.Seviye,2}  birimler R{v.rihtim}×{v.iskele} V{v.vinc} S{v.saha} T{v.tasima}  gelir {Ekonomi.Sayi(Ekonomi.GelirSn(v))}/sn  💎{v.meta.elmas:0} ★{v.meta.yildiz}/{v.meta.yildizToplam} kaptan {v.meta.kaptanlar.Count}  sezon {mon.SezonSeviye}/30  ağaç {string.Join(",", v.meta.agac)}");
}
Console.WriteLine(); foreach (var s in olaylar) Console.WriteLine(s);
Console.WriteLine($"\niskele dalı yükseltme: {dalSay}, sözleşme+ihale tamam: {v.ofis.tamamlanan}, ihale kazanılan: {v.ofis.ihaleKazanilan}, itibar {v.ofis.itibar}");
Console.WriteLine($"\naktif oyun: {aktifSn / 3600:0.0} sa, VIP {meta.Deger(Sayac.Vip)}, soğutmalı {meta.Deger(Sayac.Sogutmali)}, konteyner {Ekonomi.Sayi(meta.Deger(Sayac.Konteyner))}");

static void Geri(LimanVerisi v, Birim b) { switch (b) { case Birim.Rihtim: v.rihtim--; break; case Birim.Vinc: v.vinc--; break; case Birim.Saha: v.saha--; break; default: v.tasima--; break; } }
