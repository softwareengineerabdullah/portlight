# Portlight modelleri (Blender CLI). Premium minimal: sade formlar, ince pahlar, düz renk malzemeler (P_<renk>).
# Unity tarafı malzemeleri adından tanıyıp Tolak/Minimal paletine bağlar.
# Kullanım: Blender -b -P Tools/Blender/portlight_modeller.py -- <çıktı_klasörü> [model ...]
import bpy, bmesh, sys, os, math
from mathutils import Vector

argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = argv[0] if argv else os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', '_Portlight', 'Art', 'Models')
SADECE = set(argv[1:])
os.makedirs(OUT, exist_ok=True)

def sifirla():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def mat(ad):
    m = bpy.data.materials.get(ad) or bpy.data.materials.new(ad)
    return m

def nesne(ad, bm, malzeme, pah=0.0, seg=2, par=None):
    me = bpy.data.meshes.new(ad); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(ad, me); bpy.context.collection.objects.link(o); o.data.materials.append(mat(malzeme))
    if pah > 0:
        md = o.modifiers.new('pah', 'BEVEL'); md.width = pah; md.segments = seg; md.limit_method = 'ANGLE'; md.angle_limit = math.radians(40)
    if par: o.parent = par
    return o

def kutu(ad, boyut, konum, malzeme, pah=0.012, par=None, don=(0, 0, 0)):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * boyut[0], v.co.y * boyut[1], v.co.z * boyut[2]))
    o = nesne(ad, bm, malzeme, pah, par=par); o.location = konum; o.rotation_euler = [math.radians(a) for a in don]; return o

def silindir(ad, r, h, konum, malzeme, n=20, pah=0.006, par=None, don=(0, 0, 0), r2=None):
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=n, radius1=r, radius2=r if r2 is None else r2, depth=h)
    o = nesne(ad, bm, malzeme, pah, par=par); o.location = konum; o.rotation_euler = [math.radians(a) for a in don]; return o

def kiris(ad, a, b, kalinlik, malzeme, par=None):
    """a→b arasında kare kesitli kiriş (kafes yapılar için)."""
    a, b = Vector(a), Vector(b); d = b - a; L = d.length
    o = kutu(ad, (kalinlik, kalinlik, L), (a + b) / 2, malzeme, pah=0.0, par=par)
    o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d.normalized()); return o

def birlestir(nesneler, ad):
    bpy.ops.object.select_all(action='DESELECT')
    for o in nesneler: o.select_set(True)
    bpy.context.view_layer.objects.active = nesneler[0]
    for o in nesneler:
        bpy.context.view_layer.objects.active = o
        for md in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=md.name)
    bpy.context.view_layer.objects.active = nesneler[0]
    bpy.ops.object.join(); j = bpy.context.view_layer.objects.active; j.name = ad; j.data.name = ad
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(32))
    return j

def disari(ad):
    yol = os.path.join(OUT, f'{ad}.fbx')
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=yol, use_selection=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, use_mesh_modifiers=True, mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False)
    print('->', yol)

# ------------------------------------------------------------------ KONTEYNER (20 ft, oyun ölçeği 1.22 x 0.49 x 0.52)
def konteyner():
    sifirla(); L, W, H = 1.22, 0.49, 0.52; p = []
    p.append(kutu('g', (L - 0.04, W - 0.04, H - 0.04), (0, 0, H / 2), 'P_govde', 0.006))
    # yan oluklar (uzun yüzler)
    for s in (-1, 1):
        for i in range(6):
            x = -L / 2 + 0.16 + i * (L - 0.32) / 5
            p.append(kutu('o', (0.07, 0.008, H - 0.12), (x, s * (W / 2 - 0.016), H / 2), 'P_govde', 0.003))
    # üst oluk

    # çerçeve: köşe direkleri + üst/alt raylar
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.append(kutu('k', (0.05, 0.05, H), (sx * (L / 2 - 0.025), sy * (W / 2 - 0.025), H / 2), 'P_govde', 0.004))

    for sy in (-1, 1):
        p.append(kutu('r', (L, 0.04, 0.04), (0, sy * (W / 2 - 0.02), H - 0.02), 'P_govde', 0.004))
        p.append(kutu('r', (L, 0.045, 0.05), (0, sy * (W / 2 - 0.022), 0.025), 'P_govde', 0.004))
    # kapı tarafı (+x): iki kanat çizgisi + 4 dikey kilit çubuğu
    p.append(kutu('kc', (0.006, 0.006, H - 0.1), (L / 2 - 0.004, 0, H / 2), 'P_komur', 0))
    for y in (-0.17, -0.07, 0.07, 0.17):
        p.append(silindir('kb', 0.008, H - 0.12, (L / 2 - 0.002, y, H / 2), 'P_celik', 8, 0))
    birlestir(p, 'Konteyner'); disari('Konteyner')

# ------------------------------------------------------------------ RIHTIM VİNCİ (STS)
def vinc():
    sifirla(); kok = bpy.data.objects.new('Vinc', None); bpy.context.collection.objects.link(kok)
    p = []; B = 'P_beyaz'; T = 'P_terra'; K = 'P_komur'
    ac, ar, h = 1.6, 1.5, 3.9   # ray açıklığı (y), ayak arası (x), portal yüksekliği
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.append(kutu('ayak', (0.16, 0.16, h), (sx * ar / 2, sy * ac / 2, h / 2 + 0.12), B, 0.012))
            p.append(kutu('teker', (0.42, 0.24, 0.16), (sx * ar / 2, sy * ac / 2, 0.08), K, 0.02))
        p.append(kutu('esik', (0.14, ac + 0.16, 0.18), (sx * ar / 2, 0, h + 0.1), B, 0.012))
        p.append(kutu('capraz', (0.1, ac, 0.1), (sx * ar / 2, 0, 1.6), B, 0.01))
    for sy in (-1, 1):
        p.append(kutu('portal', (ar + 0.16, 0.16, 0.2), (0, sy * ac / 2, h + 0.1), B, 0.012))
        p.append(kiris('dg', (-ar / 2, sy * ac / 2, 1.0), (ar / 2, sy * ac / 2, h - 0.2), 0.07, B))
    # bom (deniz tarafına uzanır, -y yönü) + arka uzantı
    Lb, Lr, zb = 5.2, 1.6, h + 0.55
    for sx in (-1, 1):
        p.append(kutu('kiris', (0.13, Lb + Lr, 0.3), (sx * 0.42, (Lr - Lb) / 2 - 0.0, zb), T, 0.012))
        for i in range(9):
            y = -Lb + 0.3 + i * (Lb + Lr - 0.6) / 8
            p.append(kutu('dikme', (0.05, 0.05, 0.28), (sx * 0.42, y, zb + 0.28), T, 0))
    p.append(kutu('ust', (0.95, Lb + Lr, 0.06), (0, (Lr - Lb) / 2, zb + 0.43), T, 0.008))
    # A çerçeve (apex) ve askı halatları
    apex = (0, 0.25, h + 2.2)
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.append(kiris('a', (sx * ar / 2, sy * ac / 2, h + 0.2), apex, 0.11, B))
    for y in (-Lb + 0.4, -Lb * 0.5, Lr - 0.2):
        for sx in (-1, 1):
            p.append(kiris('halat', apex, (sx * 0.42, y, zb + 0.15), 0.025, K))
    # makine dairesi (arka uzantının üstünde)
    p.append(kutu('makine', (1.0, 1.1, 0.55), (0, Lr - 0.6, zb + 0.75), B, 0.025))
    p.append(kutu('makineSerit', (1.02, 1.12, 0.07), (0, Lr - 0.6, zb + 0.6), T, 0.01))
    # kabin (bomun altında, ön tarafta)
    p.append(kutu('kabin', (0.36, 0.42, 0.32), (0.55, -0.6, zb - 0.32), B, 0.02))
    p.append(kutu('kabinCam', (0.37, 0.43, 0.11), (0.55, -0.6, zb - 0.3), 'P_cam', 0.01))
    # merdiven + yürüme yolu
    for i in range(6):
        p.append(kutu('basamak', (0.18, 0.04, 0.02), (-ar / 2 - 0.12, ac / 2 - 0.1, 0.5 + i * 0.6), K, 0))
    p.append(kutu('korkuluk', (0.04, ac, 0.04), (-ar / 2 - 0.2, 0, h + 0.38), K, 0))
    g = birlestir(p, 'VincGovde'); g.parent = kok
    # hareketli araba + spreader (ayrı nesne: M1'de animasyon)
    a = []
    a.append(kutu('araba', (0.62, 0.42, 0.2), (0, 0, 0), K, 0.015))
    for sx in (-1, 1):
        a.append(kiris('askı', (sx * 0.18, 0, -0.1), (sx * 0.18, 0, -2.2), 0.02, K))
    a.append(kutu('spreader', (1.24, 0.28, 0.08), (0, 0, -2.25), 'P_okra', 0.01))
    for sx in (-1, 1):
        a.append(kutu('spU', (0.06, 0.5, 0.06), (sx * 0.58, 0, -2.25), 'P_okra', 0.006))
    ar_ = birlestir(a, 'VincAraba'); ar_.location = (0, -2.6, zb - 0.25); ar_.parent = kok
    disari('Vinc')

# ------------------------------------------------------------------ GEMİ (konteyner gemisi, ~ 12 x 2.6)
def gemi():
    sifirla(); kok = bpy.data.objects.new('Gemi', None); bpy.context.collection.objects.link(kok)
    L, W, H = 12.0, 2.6, 1.5
    # gövde: bölümlerden loft (kıç düz, baş sivri ve hafif yükselen)
    kesit = []
    n = 26
    for i in range(n + 1):
        t = i / n; x = -L / 2 + t * L
        if t < 0.06: w = W * (0.86 + 0.14 * t / 0.06)
        elif t < 0.72: w = W
        else: u = (t - 0.72) / 0.28; w = W * max(0.02, math.cos(u * math.pi / 2) ** 0.9)
        zt = H + (0.28 * ((t - 0.85) / 0.15) ** 2 if t > 0.85 else 0)
        alt = 0.15 + (0.5 * ((t - 0.8) / 0.2) ** 1.5 if t > 0.8 else 0) + (0.25 * (1 - t / 0.06) if t < 0.06 else 0)
        kesit.append((x, w, alt, zt))
    bm = bmesh.new(); hal = []
    for (x, w, z0, z1) in kesit:
        # her kesit 6 nokta: alt kenarlarda hafif yuvarlama
        pts = [(-w / 2, z1), (-w / 2, z0 + 0.25), (-w / 2 + 0.2, z0), (w / 2 - 0.2, z0), (w / 2, z0 + 0.25), (w / 2, z1)]
        pts = [(max(-w / 2, min(w / 2, a)), b) for a, b in pts]
        hal.append([bm.verts.new((x, a, b)) for a, b in pts])
    for i in range(len(hal) - 1):
        for j in range(5): bm.faces.new((hal[i][j], hal[i + 1][j], hal[i + 1][j + 1], hal[i][j + 1]))
    for i in range(len(hal) - 1): bm.faces.new((hal[i][5], hal[i + 1][5], hal[i + 1][0], hal[i][0]))  # güverte
    bm.faces.new(list(reversed(hal[0]))); bm.faces.new(hal[-1]) if len(set(v.co.to_tuple(4) for v in hal[-1])) > 2 else None
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    gov = nesne('gövde', bm, 'P_petrol', 0.02, 2)
    # su hattı bandı (terrakota) ve güverte kenarı
    p = [gov]
    p.append(kutu('band', (L * 0.74, W + 0.02, 0.28), (-L * 0.1, 0, 0.42), 'P_terra', 0.01))
    p.append(kutu('guverte', (L * 0.7, W - 0.12, 0.04), (-L * 0.06, 0, H + 0.01), 'P_komur', 0.005))
    # köprüüstü (kıçta) — katlar + pencere bandı + baca
    bx = -L / 2 + 1.1
    for k, (w, d) in enumerate([(1.6, 2.4), (1.45, 2.3), (1.3, 2.2), (1.15, 2.6)]):
        p.append(kutu('kat', (w, d, 0.38), (bx, 0, H + 0.2 + k * 0.4), 'P_beyaz', 0.015))
    p.append(kutu('pencere', (1.17, 2.62, 0.13), (bx, 0, H + 0.2 + 3 * 0.4 + 0.05), 'P_cam', 0.01))
    p.append(kutu('kanat', (0.35, 3.2, 0.06), (bx + 0.4, 0, H + 1.42), 'P_beyaz', 0.008))
    p.append(kutu('baca', (0.5, 0.7, 0.9), (bx - 0.75, 0, H + 1.35), 'P_beyaz', 0.04))
    p.append(kutu('bacaSerit', (0.52, 0.72, 0.16), (bx - 0.75, 0, H + 1.6), 'P_terra', 0.01))
    p.append(silindir('direk', 0.03, 0.9, (bx + 0.1, 0, H + 2.1), 'P_komur', 8, 0))
    # baş direği ve ırgat
    p.append(kutu('bas', (0.5, 1.2, 0.2), (L / 2 - 1.3, 0, H + 0.2), 'P_beyaz', 0.02))
    p.append(silindir('basDirek', 0.025, 0.7, (L / 2 - 1.3, 0, H + 0.6), 'P_komur', 8, 0))
    birlestir(p, 'GemiGovde').parent = kok
    disari('Gemi')

# ------------------------------------------------------------------ RÖMORKÖR
def romorkor():
    sifirla(); p = []; L, W, H = 1.7, 0.75, 0.45
    bm = bmesh.new(); hal = []
    for i in range(13):
        t = i / 12; x = -L / 2 + t * L; w = W * (math.cos(max(0, t - 0.6) / 0.4 * math.pi / 2) ** 0.8 if t > 0.6 else 1) + 0.02; z1 = H + (0.1 * ((t - 0.7) / 0.3) ** 2 if t > 0.7 else 0)
        pts = [(-w / 2, z1), (-w / 2, 0.15), (-w / 2 + 0.08, 0.02), (w / 2 - 0.08, 0.02), (w / 2, 0.15), (w / 2, z1)]
        hal.append([bm.verts.new((x, max(-w / 2, min(w / 2, a)), b)) for a, b in pts])
    for i in range(12):
        for j in range(5): bm.faces.new((hal[i][j], hal[i + 1][j], hal[i + 1][j + 1], hal[i][j + 1]))
        bm.faces.new((hal[i][5], hal[i + 1][5], hal[i + 1][0], hal[i][0]))
    bm.faces.new(list(reversed(hal[0]))); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    p.append(nesne('g', bm, 'P_terra', 0.015))
    p.append(kutu('lastik', (L * 0.95, W + 0.06, 0.08), (0, 0, H - 0.03), 'P_komur', 0.03))
    p.append(kutu('kabin', (0.5, 0.48, 0.32), (0.05, 0, H + 0.16), 'P_beyaz', 0.02))
    p.append(kutu('cam', (0.51, 0.49, 0.09), (0.05, 0, H + 0.24), 'P_cam', 0.01))
    p.append(kutu('cati', (0.56, 0.54, 0.04), (0.05, 0, H + 0.34), 'P_komur', 0.01))
    p.append(silindir('baca', 0.06, 0.28, (-0.3, 0, H + 0.16), 'P_beyaz', 12, 0.005))
    birlestir(p, 'Romorkor'); disari('Romorkor')

# ------------------------------------------------------------------ TIR (çekici + şasi; konteyner Unity'de üstüne konur)
def tir():
    sifirla(); p = []
    p.append(kutu('sasi', (1.55, 0.36, 0.06), (-0.25, 0, 0.17), 'P_komur', 0.006))
    p.append(kutu('kabin', (0.42, 0.46, 0.42), (0.55, 0, 0.42), 'P_govde', 0.035))
    p.append(kutu('cam', (0.06, 0.4, 0.15), (0.765, 0, 0.53), 'P_cam', 0.01))
    p.append(kutu('yancam', (0.2, 0.47, 0.13), (0.62, 0, 0.53), 'P_cam', 0.01))
    p.append(kutu('tampon', (0.05, 0.48, 0.08), (0.78, 0, 0.2), 'P_komur', 0.01))
    for x in (0.55, -0.45, -0.75):
        for s in (-1, 1): p.append(silindir('teker', 0.11, 0.09, (x, s * 0.21, 0.11), 'P_komur', 16, 0.01, don=(90, 0, 0)))
    birlestir(p, 'Tir'); disari('Tir')

# ------------------------------------------------------------------ DENİZ FENERİ
def fener():
    sifirla(); p = []
    p.append(silindir('kaide', 0.62, 0.3, (0, 0, 0.15), 'P_beton', 24, 0.02))
    for i in range(5):
        z0 = 0.3 + i * 0.6; r0 = 0.42 - i * 0.04; r1 = r0 - 0.04
        p.append(silindir('govde', r0, 0.6, (0, 0, z0 + 0.3), 'P_beyaz' if i % 2 == 0 else 'P_terra', 24, 0.004, r2=r1))
    z = 3.3
    p.append(silindir('balkon', 0.36, 0.06, (0, 0, z + 0.03), 'P_komur', 24, 0.01))
    p.append(silindir('fenerOda', 0.2, 0.36, (0, 0, z + 0.24), 'P_isik', 16, 0.005))
    for a in range(8): p.append(kutu('kayit', (0.025, 0.025, 0.36), (math.cos(a * math.pi / 4) * 0.2, math.sin(a * math.pi / 4) * 0.2, z + 0.24), 'P_komur', 0))
    p.append(silindir('kubbe', 0.24, 0.22, (0, 0, z + 0.53), 'P_komur', 16, 0.005, r2=0.02))
    birlestir(p, 'Fener'); disari('Fener')

# ------------------------------------------------------------------ LİMAN OFİSİ (kasa)
def ofis():
    sifirla(); p = []
    p.append(kutu('zemin', (2.4, 1.6, 0.9), (0, 0, 0.45), 'P_beyaz', 0.02))
    p.append(kutu('camBant', (2.42, 1.62, 0.32), (0, 0, 0.55), 'P_cam', 0.01))
    p.append(kutu('ust', (1.7, 1.3, 0.7), (-0.25, 0, 1.25), 'P_beyaz', 0.02))
    p.append(kutu('ustCam', (1.72, 1.32, 0.22), (-0.25, 0, 1.3), 'P_cam', 0.01))
    p.append(kutu('cati', (1.9, 1.5, 0.06), (-0.25, 0, 1.63), 'P_terra', 0.01))
    p.append(kutu('sacak', (0.6, 1.62, 0.04), (0.95, 0, 0.92), 'P_terra', 0.006))
    p.append(silindir('anten', 0.015, 0.6, (-0.8, 0.4, 1.95), 'P_komur', 6, 0))
    birlestir(p, 'Ofis'); disari('Ofis')

# ------------------------------------------------------------------ RIHTIM MODÜLÜ (2 x 2, kenar + baba + vinç rayı)
def rihtim():
    sifirla(); p = []
    p.append(kutu('beton', (2.0, 2.0, 0.6), (0, 0, -0.3), 'P_beton', 0.015))
    p.append(kutu('kenar', (2.0, 0.12, 0.62), (0, -1.0, -0.3), 'P_rihtim', 0.02))
    p.append(kutu('cizgi', (2.0, 0.05, 0.004), (0, -0.82, 0.002), 'P_okra', 0))
    for x in (-0.6, 0.6):
        p.append(kutu('usturmaca', (0.28, 0.08, 0.32), (x, -1.08, -0.2), 'P_komur', 0.03))
    p.append(silindir('baba', 0.07, 0.12, (0, -0.9, 0.06), 'P_komur', 14, 0.01))
    p.append(silindir('babaBas', 0.1, 0.03, (0, -0.9, 0.13), 'P_komur', 14, 0.008))
    for y in (-0.55, 0.95):
        p.append(kutu('ray', (2.0, 0.04, 0.02), (0, y, 0.01), 'P_celik', 0))
    birlestir(p, 'Rihtim'); disari('Rihtim')

# ------------------------------------------------------------------ AYDINLATMA DİREĞİ
def direk():
    sifirla(); p = []
    p.append(silindir('d', 0.035, 2.4, (0, 0, 1.2), 'P_komur', 10, 0.004))
    p.append(kutu('kol', (0.5, 0.05, 0.04), (0.22, 0, 2.38), 'P_komur', 0.006))
    p.append(kutu('lamba', (0.22, 0.12, 0.05), (0.42, 0, 2.34), 'P_isik', 0.01))
    birlestir(p, 'Direk'); disari('Direk')


# ------------------------------------------------------------------ 40'LIK, SOĞUTMALI, TANK KONTEYNER
def _konteyner_govde(p, L, W, H, govde='P_govde'):
    p.append(kutu('g', (L - 0.04, W - 0.04, H - 0.04), (0, 0, H / 2), govde, 0.006))
    n = max(6, int(L / 0.2))
    for s_ in (-1, 1):
        for i in range(n):
            x = -L / 2 + 0.16 + i * (L - 0.32) / (n - 1)
            p.append(kutu('o', (0.07, 0.008, H - 0.12), (x, s_ * (W / 2 - 0.016), H / 2), govde, 0.003))
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.append(kutu('k', (0.05, 0.05, H), (sx * (L / 2 - 0.025), sy * (W / 2 - 0.025), H / 2), govde, 0.004))
    for sy in (-1, 1):
        p.append(kutu('r', (L, 0.04, 0.04), (0, sy * (W / 2 - 0.02), H - 0.02), govde, 0.004))
        p.append(kutu('r', (L, 0.045, 0.05), (0, sy * (W / 2 - 0.022), 0.025), govde, 0.004))

def konteyner40():
    sifirla(); L, W, H = 2.48, 0.49, 0.52; p = []; _konteyner_govde(p, L, W, H)
    p.append(kutu('kc', (0.006, 0.006, H - 0.1), (L / 2 - 0.004, 0, H / 2), 'P_komur', 0))
    for y in (-0.17, -0.07, 0.07, 0.17): p.append(silindir('kb', 0.008, H - 0.12, (L / 2 - 0.002, y, H / 2), 'P_celik', 8, 0))
    birlestir(p, 'Konteyner40'); disari('Konteyner40')

def konteynerSogutmali():
    sifirla(); L, W, H = 1.22, 0.49, 0.52; p = []; _konteyner_govde(p, L, W, H, 'P_beyaz')
    p.append(kutu('unite', (0.05, W - 0.1, H - 0.1), (-L / 2 - 0.005, 0, H / 2), 'P_celik', 0.006))
    for i in range(5): p.append(kutu('izgara', (0.012, W - 0.16, 0.025), (-L / 2 - 0.03, 0, 0.12 + i * 0.065), 'P_komur', 0))
    p.append(kutu('serit', (L - 0.06, W + 0.004, 0.05), (0, 0, H - 0.09), 'P_govde', 0.004))
    birlestir(p, 'KonteynerSogutmali'); disari('KonteynerSogutmali')

def konteynerTank():
    sifirla(); L, W, H = 1.22, 0.49, 0.52; p = []
    for sx in (-1, 1):
        for sy in (-1, 1): p.append(kutu('k', (0.045, 0.045, H), (sx * (L / 2 - 0.022), sy * (W / 2 - 0.022), H / 2), 'P_komur', 0.004))
        p.append(kutu('cU', (0.045, W, 0.045), (sx * (L / 2 - 0.022), 0, H - 0.022), 'P_komur', 0.004))
        p.append(kutu('cA', (0.045, W, 0.045), (sx * (L / 2 - 0.022), 0, 0.022), 'P_komur', 0.004))
    for sy in (-1, 1):
        p.append(kutu('rU', (L, 0.04, 0.04), (0, sy * (W / 2 - 0.02), H - 0.02), 'P_komur', 0.004)); p.append(kutu('rA', (L, 0.04, 0.04), (0, sy * (W / 2 - 0.02), 0.02), 'P_komur', 0.004))
    p.append(silindir('tank', 0.235, L - 0.12, (0, 0, H / 2), 'P_govde', 28, 0.05, don=(0, 90, 0)))
    for sx in (-1, 1): p.append(kutu('eyer', (0.06, W - 0.06, 0.12), (sx * (L / 2 - 0.18), 0, 0.08), 'P_komur', 0.006))
    p.append(silindir('kapak', 0.05, 0.04, (0, 0, H / 2 + 0.22), 'P_celik', 12, 0.006))
    birlestir(p, 'KonteynerTank'); disari('KonteynerTank')

# ------------------------------------------------------------------ SAHA VİNCİ (RTG: lastik tekerlekli portal)
def sahaVinci():
    sifirla(); kok = bpy.data.objects.new('SahaVinci', None); bpy.context.collection.objects.link(kok)
    p = []; Y = 'P_okra'; ac, ar, h = 2.6, 1.5, 2.55   # açıklık (y: 4 konteyner + şerit), ayak arası (x)
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.append(kutu('ayak', (0.13, 0.13, h), (sx * ar / 2, sy * ac / 2, h / 2 + 0.18), Y, 0.012))
            p.append(silindir('teker', 0.12, 0.12, (sx * ar / 2, sy * ac / 2, 0.12), 'P_komur', 16, 0.01, don=(90, 0, 0)))
        p.append(kutu('alt', (0.12, 0.14, 0.12), (sx * ar / 2, 0, 0.3), Y, 0.01))
    for sy in (-1, 1): p.append(kutu('bag', (ar + 0.13, 0.16, 0.12), (0, sy * ac / 2, 0.33), Y, 0.01))
    for sx in (-1, 1): p.append(kutu('kiris', (0.2, ac + 0.3, 0.26), (sx * ar / 2, 0, h + 0.3), Y, 0.015))
    for sy in (-1, 1): p.append(kutu('kafa', (ar + 0.2, 0.2, 0.26), (0, sy * ac / 2, h + 0.3), Y, 0.015))
    p.append(kutu('makine', (0.5, 0.5, 0.35), (ar / 2 - 0.1, ac / 2 + 0.1, h + 0.6), 'P_beyaz', 0.02))
    p.append(kutu('kabin', (0.28, 0.3, 0.26), (0.25, -ac / 2 + 0.4, h + 0.08), 'P_beyaz', 0.015)); p.append(kutu('kc', (0.29, 0.31, 0.09), (0.25, -ac / 2 + 0.4, h + 0.1), 'P_cam', 0.006))
    birlestir(p, 'SahaVinciGovde').parent = kok
    a = [kutu('araba', (0.5, 0.42, 0.16), (0, 0, 0), 'P_komur', 0.012)]
    for sx in (-1, 1): a.append(kiris('askı', (sx * 0.15, 0, -0.08), (sx * 0.15, 0, -1.4), 0.018, 'P_komur'))
    a.append(kutu('sp', (1.24, 0.26, 0.06), (0, 0, -1.43), 'P_okra', 0.008))
    ar_ = birlestir(a, 'SahaVinciAraba'); ar_.location = (0, 0.3, h + 0.3); ar_.parent = kok
    disari('SahaVinci')

# ------------------------------------------------------------------ STRADDLE CARRIER ve REACH STACKER
def straddle():
    sifirla(); p = []; Y = 'P_terra'; ar, ac, h = 1.35, 0.62, 0.95
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.append(kutu('ayak', (0.08, 0.08, h), (sx * ar / 2, sy * ac / 2, h / 2 + 0.1), Y, 0.008))
            p.append(silindir('t', 0.09, 0.08, (sx * ar / 2, sy * ac / 2, 0.09), 'P_komur', 14, 0.008, don=(90, 0, 0)))
        p.append(kutu('yan', (0.08, ac, 0.1), (sx * ar / 2, 0, h + 0.1), Y, 0.008))
    for sy in (-1, 1): p.append(kutu('ust', (ar + 0.08, 0.12, 0.14), (0, sy * ac / 2, h + 0.12), Y, 0.01))
    p.append(kutu('kabin', (0.3, 0.26, 0.3), (ar / 2 - 0.1, ac / 2 + 0.05, h + 0.36), 'P_beyaz', 0.015)); p.append(kutu('cam', (0.31, 0.27, 0.1), (ar / 2 - 0.1, ac / 2 + 0.05, h + 0.4), 'P_cam', 0.006))
    p.append(kutu('motor', (0.4, 0.2, 0.18), (-ar / 2 + 0.25, ac / 2 + 0.04, h + 0.26), 'P_beyaz', 0.012))
    birlestir(p, 'Straddle'); disari('Straddle')

def reachStacker():
    sifirla(); p = []; Y = 'P_okra'
    p.append(kutu('sasi', (1.25, 0.6, 0.25), (0, 0, 0.3), Y, 0.03))
    for x in (0.38, -0.42):
        for s_ in (-1, 1): p.append(silindir('t', 0.15, 0.13, (x, s_ * 0.3, 0.15), 'P_komur', 16, 0.012, don=(90, 0, 0)))
    p.append(kutu('kabin', (0.36, 0.34, 0.38), (-0.05, -0.08, 0.62), 'P_beyaz', 0.02)); p.append(kutu('cam', (0.37, 0.35, 0.16), (-0.05, -0.08, 0.68), 'P_cam', 0.008))
    p.append(kutu('karsi', (0.3, 0.56, 0.3), (-0.5, 0, 0.55), Y, 0.03))
    p.append(kiris('bom', (-0.35, 0.12, 0.6), (0.75, 0.12, 1.25), 0.13, Y)); p.append(kiris('piston', (0.05, 0.12, 0.45), (0.45, 0.12, 0.95), 0.05, 'P_celik'))
    p.append(kutu('spreader', (0.12, 1.1, 0.08), (0.8, 0.12, 1.2), 'P_komur', 0.008))
    birlestir(p, 'ReachStacker'); disari('ReachStacker')

# ------------------------------------------------------------------ DEPO, GÜMRÜK KAPISI
def depo():
    sifirla(); p = []; L, W, H = 4.2, 2.0, 1.1
    p.append(kutu('govde', (L, W, H), (0, 0, H / 2), 'P_beyaz', 0.02))
    for i in range(4):   # testere dişli çatı
        x = -L / 2 + L / 8 + i * L / 4
        bm = bmesh.new(); pts = [(-L / 8, 0), (L / 8, 0), (L / 8, 0.42), (-L / 8 + 0.05, 0.05)]
        a_ = [bm.verts.new((x + px, -W / 2, H + pz)) for px, pz in pts]; b_ = [bm.verts.new((x + px, W / 2, H + pz)) for px, pz in pts]
        bm.faces.new(a_[::-1]); bm.faces.new(b_)
        for j in range(4): bm.faces.new((a_[j], a_[(j + 1) % 4], b_[(j + 1) % 4], b_[j]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); p.append(nesne('dis', bm, 'P_terra', 0.01))
        p.append(kutu('cam', (0.03, W - 0.1, 0.32), (x + L / 8 - 0.02, 0, H + 0.2), 'P_cam', 0.004))
    for i in range(3): p.append(kutu('kapi', (0.7, 0.03, 0.75), (-1.2 + i * 1.2, -W / 2 - 0.005, 0.38), 'P_celik', 0.006))
    p.append(kutu('rampa', (L, 0.35, 0.12), (0, -W / 2 - 0.17, 0.06), 'P_rihtim', 0.01))
    birlestir(p, 'Depo'); disari('Depo')

def gumruk():
    sifirla(); p = []
    p.append(kutu('cati', (3.0, 1.3, 0.12), (0, 0, 1.05), 'P_beyaz', 0.02)); p.append(kutu('catiSerit', (3.02, 1.32, 0.05), (0, 0, 0.98), 'P_terra', 0.006))
    for x in (-1.0, 0.0, 1.0):
        p.append(kutu('kulube', (0.32, 0.4, 0.62), (x, 0, 0.31), 'P_beyaz', 0.015)); p.append(kutu('cam', (0.33, 0.41, 0.18), (x, 0, 0.42), 'P_cam', 0.006))
        p.append(kutu('kolon', (0.06, 0.06, 0.4), (x, 0, 0.82), 'P_celik', 0))
    for x in (-0.5, 0.5):
        p.append(kutu('bariyer', (0.04, 0.55, 0.04), (x, -0.42, 0.42), 'P_terra', 0.004)); p.append(kutu('bDir', (0.08, 0.08, 0.45), (x, -0.12, 0.22), 'P_komur', 0.006))
    birlestir(p, 'Gumruk'); disari('Gumruk')

# ------------------------------------------------------------------ TREN: lokomotif + yük vagonu
def lokomotif():
    sifirla(); p = []
    p.append(kutu('sasi', (1.9, 0.5, 0.1), (0, 0, 0.18), 'P_komur', 0.008))
    p.append(kutu('govde', (1.5, 0.46, 0.42), (-0.1, 0, 0.44), 'P_terra', 0.03)); p.append(kutu('kabin', (0.42, 0.48, 0.5), (0.62, 0, 0.48), 'P_beyaz', 0.03))
    p.append(kutu('cam', (0.43, 0.49, 0.14), (0.62, 0, 0.6), 'P_cam', 0.008)); p.append(kutu('serit', (1.52, 0.47, 0.06), (-0.1, 0, 0.3), 'P_beyaz', 0.006))
    for x in (-0.65, -0.35, 0.35, 0.65):
        for s_ in (-1, 1): p.append(silindir('t', 0.08, 0.04, (x, s_ * 0.2, 0.08), 'P_komur', 12, 0.004, don=(90, 0, 0)))
    birlestir(p, 'Lokomotif'); disari('Lokomotif')

def vagon():
    sifirla(); p = []
    p.append(kutu('platform', (2.6, 0.5, 0.08), (0, 0, 0.2), 'P_komur', 0.008))
    for x in (-1.0, 1.0):
        for s_ in (-1, 1): p.append(silindir('t', 0.08, 0.04, (x, s_ * 0.2, 0.08), 'P_komur', 12, 0.004, don=(90, 0, 0)))
    birlestir(p, 'Vagon'); disari('Vagon')

def ray():
    sifirla(); p = []
    for i in range(10): p.append(kutu('travers', (0.08, 0.7, 0.04), (-1 + 0.1 + i * 0.2, 0, 0.02), 'P_tas', 0))
    for s_ in (-1, 1): p.append(kutu('ray', (2.0, 0.035, 0.04), (0, s_ * 0.2, 0.06), 'P_celik', 0))
    birlestir(p, 'Ray'); disari('Ray')

# ------------------------------------------------------------------ TEKNELER, ŞAMANDIRA, DETAY
def yelkenli():
    sifirla(); p = []; L = 1.3
    bm = bmesh.new(); hal = []
    for i in range(11):
        t = i / 10; x = -L / 2 + t * L; w = 0.42 * (math.cos(max(0, t - 0.5) / 0.5 * math.pi / 2) ** 0.8 if t > 0.5 else 0.9 + 0.1 * t / 0.5) + 0.01
        pts = [(-w / 2, 0.22), (-w / 2 + 0.03, 0.05), (0, -0.02), (w / 2 - 0.03, 0.05), (w / 2, 0.22)]
        hal.append([bm.verts.new((x, a, b)) for a, b in pts])
    for i in range(10):
        for j in range(4): bm.faces.new((hal[i][j], hal[i + 1][j], hal[i + 1][j + 1], hal[i][j + 1]))
        bm.faces.new((hal[i][4], hal[i + 1][4], hal[i + 1][0], hal[i][0]))
    bm.faces.new(list(reversed(hal[0]))); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); p.append(nesne('g', bm, 'P_beyaz', 0.01))
    p.append(kutu('kabin', (0.36, 0.22, 0.1), (-0.1, 0, 0.27), 'P_beyaz', 0.02)); p.append(silindir('direk', 0.015, 1.5, (0.05, 0, 0.97), 'P_celik', 8, 0))
    bm = bmesh.new(); v = [bm.verts.new(q) for q in [(0.06, 0, 0.3), (0.06, 0, 1.68), (-0.5, 0, 0.32)]]; bm.faces.new(v); p.append(nesne('yelken', bm, 'P_beyaz', 0))
    bm = bmesh.new(); v = [bm.verts.new(q) for q in [(0.08, 0, 1.55), (0.62, 0, 0.26), (0.08, 0, 0.3)]]; bm.faces.new(v); p.append(nesne('flok', bm, 'P_gul', 0))
    birlestir(p, 'Yelkenli'); disari('Yelkenli')

def balikci():
    sifirla(); p = []; L = 1.2
    bm = bmesh.new(); hal = []
    for i in range(11):
        t = i / 10; x = -L / 2 + t * L; w = 0.5 * (math.cos(max(0, t - 0.6) / 0.4 * math.pi / 2) ** 0.7 if t > 0.6 else 1) + 0.01; z1 = 0.28 + (0.08 * ((t - 0.7) / 0.3) ** 2 if t > 0.7 else 0)
        pts = [(-w / 2, z1), (-w / 2 + 0.04, 0.04), (w / 2 - 0.04, 0.04), (w / 2, z1)]
        hal.append([bm.verts.new((x, a, b)) for a, b in pts])
    for i in range(10):
        for j in range(3): bm.faces.new((hal[i][j], hal[i + 1][j], hal[i + 1][j + 1], hal[i][j + 1]))
        bm.faces.new((hal[i][3], hal[i + 1][3], hal[i + 1][0], hal[i][0]))
    bm.faces.new(list(reversed(hal[0]))); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); p.append(nesne('g', bm, 'P_lacivert', 0.012))
    p.append(kutu('band', (L * 0.8, 0.52, 0.05), (-0.05, 0, 0.24), 'P_beyaz', 0.006)); p.append(kutu('kabin', (0.3, 0.3, 0.3), (-0.2, 0, 0.42), 'P_beyaz', 0.02)); p.append(kutu('cam', (0.31, 0.31, 0.09), (-0.2, 0, 0.48), 'P_cam', 0.006))
    p.append(silindir('direk', 0.012, 0.6, (0.15, 0, 0.6), 'P_komur', 6, 0)); p.append(kiris('bumba', (0.15, 0, 0.85), (0.5, 0, 0.4), 0.012, 'P_komur'))
    birlestir(p, 'Balikci'); disari('Balikci')

def samandira():
    sifirla(); p = [silindir('g', 0.14, 0.24, (0, 0, 0.12), 'P_govde', 16, 0.01, r2=0.1), silindir('t', 0.03, 0.22, (0, 0, 0.35), 'P_komur', 8, 0), kutu('isik', (0.07, 0.07, 0.07), (0, 0, 0.48), 'P_isik', 0.01)]
    birlestir(p, 'Samandira'); disari('Samandira')

def yukGrubu():
    sifirla(); p = []
    for i, (x, y) in enumerate([(0, 0), (0.42, 0), (0, 0.42)]):
        p.append(kutu('palet', (0.38, 0.38, 0.05), (x, y, 0.025), 'P_tas', 0.005)); p.append(kutu('yuk', (0.34, 0.34, 0.26 + 0.06 * i), (x, y, 0.05 + (0.26 + 0.06 * i) / 2), 'P_kum', 0.015))
    for i in range(4): p.append(silindir('varil', 0.09, 0.26, (0.5 + (i % 2) * 0.19, 0.45 + (i // 2) * 0.19, 0.13), 'P_lacivert' if i % 3 else 'P_terra', 14, 0.008))
    birlestir(p, 'YukGrubu'); disari('YukGrubu')

def kaya():
    sifirla(); import random; random.seed(3); p = []
    for i in range(7):
        b = kutu('k', (0.5 + random.random() * 0.4, 0.45 + random.random() * 0.3, 0.35 + random.random() * 0.3), ((i % 4) * 0.45 - 0.7, (i // 4) * 0.45 - 0.2, 0.15), 'P_tas', 0.06, don=(random.random() * 20, random.random() * 20, random.random() * 90))
        p.append(b)
    birlestir(p, 'Kaya'); disari('Kaya')

# ------------------------------------------------------------------ GEMİ SINIFLARI (gövde P_govde, bant P_serit: Unity'de rastgele renk)
def _govde_loft(L, W, H, sivri=0.28):
    kesit = []; n = 28
    for i in range(n + 1):
        t = i / n; x = -L / 2 + t * L
        if t < 0.06: w = W * (0.86 + 0.14 * t / 0.06)
        elif t < 1 - sivri: w = W
        else: u = (t - (1 - sivri)) / sivri; w = W * max(0.02, math.cos(u * math.pi / 2) ** 0.9)
        zt = H + (0.25 * H / 1.5 * ((t - 0.85) / 0.15) ** 2 if t > 0.85 else 0)
        alt = 0.15 + (0.5 * ((t - 0.8) / 0.2) ** 1.5 if t > 0.8 else 0) + (0.25 * (1 - t / 0.06) if t < 0.06 else 0)
        kesit.append((x, w, alt, zt))
    bm = bmesh.new(); hal = []
    for (x, w, z0, z1) in kesit:
        pts = [(-w / 2, z1), (-w / 2, z0 + 0.25), (-w / 2 + min(0.2, w * 0.3), z0), (w / 2 - min(0.2, w * 0.3), z0), (w / 2, z0 + 0.25), (w / 2, z1)]
        hal.append([bm.verts.new((x, a, b)) for a, b in pts])
    for i in range(len(hal) - 1):
        for j in range(5): bm.faces.new((hal[i][j], hal[i + 1][j], hal[i + 1][j + 1], hal[i][j + 1]))
        bm.faces.new((hal[i][5], hal[i + 1][5], hal[i + 1][0], hal[i][0]))
    bm.faces.new(list(reversed(hal[0])))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return nesne('gövde', bm, 'P_govde', 0.02, 2)

def _gemi(ad, L, W, H, kopruX, katlar, baca, ayriBaca=None):
    sifirla(); kok = bpy.data.objects.new(ad, None); bpy.context.collection.objects.link(kok)
    p = [_govde_loft(L, W, H)]
    p.append(kutu('band', (L * 0.74, W + 0.02, 0.26 * H / 1.5), (-L * 0.1, 0, 0.42 * H / 1.5), 'P_serit', 0.01))
    p.append(kutu('guverte', (L * 0.7, W - 0.12, 0.04), (-L * 0.06, 0, H + 0.01), 'P_komur', 0.005))
    for k in range(katlar):
        w = 1.5 - k * 0.12; d = W - 0.2 - k * 0.06
        p.append(kutu('kat', (w, d, 0.38), (kopruX, 0, H + 0.2 + k * 0.4), 'P_beyaz', 0.015))
    zt = H + 0.2 + (katlar - 1) * 0.4
    p.append(kutu('pencere', (1.5 - (katlar - 1) * 0.12 + 0.02, W - 0.18 - (katlar - 1) * 0.06, 0.13), (kopruX, 0, zt + 0.05), 'P_cam', 0.01))
    p.append(kutu('kanat', (0.3, W + 0.5, 0.06), (kopruX + 0.35, 0, zt + 0.22), 'P_beyaz', 0.008))
    bx = ayriBaca if ayriBaca is not None else kopruX - 0.75
    if baca == 'kare':
        p.append(kutu('baca', (0.5, 0.7, 0.9), (bx, 0, H + 1.0 if ayriBaca else zt - 0.05), 'P_beyaz', 0.04)); p.append(kutu('bacaSerit', (0.52, 0.72, 0.16), (bx, 0, (H + 1.0 if ayriBaca else zt - 0.05) + 0.25), 'P_serit', 0.01))
    else:
        p.append(silindir('baca', 0.3, 0.9, (bx, 0, H + 0.85), 'P_beyaz', 20, 0.02, r2=0.26)); p.append(silindir('bacaSerit', 0.29, 0.16, (bx, 0, H + 1.12), 'P_serit', 20, 0.006))
    p.append(silindir('direk', 0.03, 0.9, (kopruX + 0.1, 0, zt + 0.7), 'P_komur', 8, 0))
    p.append(kutu('bas', (0.5, W * 0.45, 0.2), (L / 2 - 1.3, 0, H + 0.2), 'P_beyaz', 0.02))
    birlestir(p, ad + 'Govde').parent = kok
    disari(ad)

def gemiFeeder(): _gemi('GemiFeeder', 7.6, 1.9, 1.2, -7.6 / 2 + 0.95, 3, 'kare')
def gemiPanamax(): _gemi('GemiPanamax', 12.0, 2.6, 1.5, -12.0 / 2 + 1.1, 4, 'kare')
def gemiPostPanamax(): _gemi('GemiPostPanamax', 15.0, 3.1, 1.7, -15.0 / 2 + 1.2, 5, 'yuvarlak')
def gemiMega(): _gemi('GemiMega', 18.5, 3.5, 1.9, 18.5 * 0.12, 6, 'yuvarlak', ayriBaca=-18.5 / 2 + 1.3)

# ------------------------------------------------------------------ ARAÇ ÇEŞİTLERİ (gövde P_govde)
def _teker(p, x, y, r=0.11, g=0.09):
    p.append(silindir('teker', r, g, (x, y, r), 'P_komur', 16, 0.01, don=(90, 0, 0))); p.append(silindir('jant', r * 0.5, g + 0.01, (x, y, r), 'P_celik', 10, 0, don=(90, 0, 0)))

def _cekici(p, x0=0.55):
    p.append(kutu('kabin', (0.42, 0.46, 0.42), (x0, 0, 0.42), 'P_govde', 0.035)); p.append(kutu('cam', (0.06, 0.4, 0.15), (x0 + 0.215, 0, 0.53), 'P_cam', 0.01))
    p.append(kutu('yancam', (0.2, 0.47, 0.13), (x0 + 0.07, 0, 0.53), 'P_cam', 0.01)); p.append(kutu('tampon', (0.05, 0.48, 0.08), (x0 + 0.23, 0, 0.2), 'P_komur', 0.01))
    p.append(kutu('spoyler', (0.3, 0.44, 0.08), (x0 - 0.04, 0, 0.67), 'P_govde', 0.02)); _teker(p, x0, -0.21); _teker(p, x0, 0.21)

def tirCift():
    sifirla(); p = []; _cekici(p, 1.25)
    p.append(kutu('sasi1', (1.55, 0.36, 0.06), (0.45, 0, 0.17), 'P_komur', 0.006)); p.append(kutu('sasi2', (1.55, 0.36, 0.06), (-1.25, 0, 0.17), 'P_komur', 0.006))
    p.append(kutu('cekme', (0.3, 0.06, 0.04), (-0.4, 0, 0.17), 'P_komur', 0))
    for x in (0.0, -0.3, -0.8, -1.7, -2.0):
        for sy in (-1, 1): _teker(p, x, sy * 0.2)
    birlestir(p, 'TirCift'); disari('TirCift')

def kamyon():
    sifirla(); p = []; _cekici(p, 0.5)
    p.append(kutu('sasi', (1.25, 0.4, 0.06), (-0.2, 0, 0.2), 'P_komur', 0.006))
    p.append(kutu('taban', (1.1, 0.5, 0.05), (-0.25, 0, 0.26), 'P_tas', 0.006))
    for sy in (-1, 1): p.append(kutu('yan', (1.1, 0.03, 0.16), (-0.25, sy * 0.24, 0.36), 'P_govde', 0.006))
    p.append(kutu('arka', (0.03, 0.5, 0.16), (-0.8, 0, 0.36), 'P_govde', 0.006))
    for i, (x, y, h) in enumerate([(-0.55, -0.1, 0.2), (-0.2, 0.08, 0.16), (0.05, -0.08, 0.22), (-0.55, 0.13, 0.14)]):
        p.append(kutu('kasa', (0.28, 0.2, h), (x, y, 0.28 + h / 2), 'P_kum' if i % 2 else 'P_tas', 0.012))
    for x in (-0.45, -0.65):
        for sy in (-1, 1): _teker(p, x, sy * 0.2)
    birlestir(p, 'Kamyon'); disari('Kamyon')

def kamyonet():
    sifirla(); p = []
    p.append(kutu('govde', (0.95, 0.42, 0.42), (0, 0, 0.33), 'P_govde', 0.05)); p.append(kutu('burun', (0.22, 0.4, 0.2), (0.52, 0, 0.24), 'P_govde', 0.04))
    p.append(kutu('cam', (0.05, 0.36, 0.14), (0.47, 0, 0.47), 'P_cam', 0.01)); p.append(kutu('yancam', (0.24, 0.43, 0.12), (0.33, 0, 0.46), 'P_cam', 0.008))
    p.append(kutu('serit', (0.96, 0.43, 0.04), (0, 0, 0.3), 'P_beyaz', 0.004))
    for x in (0.38, -0.32):
        for sy in (-1, 1): _teker(p, x, sy * 0.19, 0.09, 0.07)
    birlestir(p, 'Kamyonet'); disari('Kamyonet')

def _araba(ad, L, H, kabinL, kabinOff, kabinH):
    sifirla(); p = []
    p.append(kutu('govde', (L, 0.38, H), (0, 0, 0.1 + H / 2), 'P_govde', 0.05))
    p.append(kutu('kabin', (kabinL, 0.34, kabinH), (kabinOff, 0, 0.1 + H + kabinH / 2 - 0.01), 'P_govde', 0.05))
    p.append(kutu('cam', (kabinL + 0.01, 0.35, kabinH * 0.62), (kabinOff, 0, 0.1 + H + kabinH * 0.45), 'P_cam', 0.02))
    for x in (L * 0.32, -L * 0.32):
        for sy in (-1, 1): _teker(p, x, sy * 0.17, 0.075, 0.06)
    birlestir(p, ad); disari(ad)

def arabaSedan(): _araba('ArabaSedan', 0.86, 0.16, 0.42, -0.04, 0.16)
def arabaHatch(): _araba('ArabaHatch', 0.68, 0.17, 0.4, -0.08, 0.17)
def arabaSUV(): _araba('ArabaSUV', 0.82, 0.22, 0.56, -0.08, 0.2)

# ------------------------------------------------------------------ İŞÇİ (yelek P_govde, baret P_baret, ten P_ten, pantolon P_lacivert; bacaklar ayrı → yürüme)
def isci():
    sifirla(); kok = bpy.data.objects.new('Isci', None); bpy.context.collection.objects.link(kok)
    p = []
    p.append(kutu('govde', (0.12, 0.17, 0.22), (0, 0, 0.36), 'P_govde', 0.035))
    p.append(kutu('serit', (0.125, 0.175, 0.025), (0, 0, 0.33), 'P_beyaz', 0.006))
    p.append(silindir('boyun', 0.03, 0.03, (0, 0, 0.485), 'P_ten', 8, 0))
    p.append(bpy_kure('bas', 0.06, (0, 0, 0.55), 'P_ten'))
    p.append(silindir('baret', 0.068, 0.045, (0, 0, 0.6), 'P_baret', 16, 0.012, r2=0.055)); p.append(silindir('siper', 0.08, 0.008, (0.015, 0, 0.583), 'P_baret', 16, 0.003))
    for sy in (-1, 1): p.append(kutu('kol', (0.045, 0.045, 0.2), (0, sy * 0.11, 0.37), 'P_govde', 0.015))
    g = birlestir(p, 'IsciGovde'); g.parent = kok
    for ad, sy in (('BacakL', -1), ('BacakR', 1)):
        b = birlestir([kutu('bacak', (0.055, 0.06, 0.25), (0, 0, -0.125), 'P_lacivert', 0.015), kutu('bot', (0.08, 0.065, 0.04), (0.012, 0, -0.245), 'P_komur', 0.01)], ad)
        b.location = (0, sy * 0.04, 0.25); b.parent = kok
    disari('Isci')

def bpy_kure(ad, r, konum, malzeme):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=14, v_segments=10, radius=r)
    o = nesne(ad, bm, malzeme, 0); o.location = konum; return o

# ------------------------------------------------------------------ MOBİL LİMAN VİNCİ
def mobilVinc():
    sifirla(); p = []; Y = 'P_govde'
    p.append(kutu('alt', (1.4, 0.9, 0.3), (0, 0, 0.35), Y, 0.03))
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.append(kiris('ayakKol', (sx * 0.5, sy * 0.35, 0.35), (sx * 0.95, sy * 0.85, 0.15), 0.08, Y)); p.append(kutu('ped', (0.22, 0.22, 0.05), (sx * 0.95, sy * 0.85, 0.03), 'P_komur', 0.01))
    for x in (-0.45, -0.15, 0.15, 0.45):
        for sy in (-1, 1): p.append(silindir('t', 0.12, 0.1, (x, sy * 0.42, 0.13), 'P_komur', 14, 0.01, don=(90, 0, 0)))
    p.append(silindir('kule', 0.28, 1.4, (0, 0, 1.2), Y, 20, 0.01)); p.append(kutu('makine', (0.8, 0.6, 0.5), (-0.35, 0, 2.0), 'P_beyaz', 0.03))
    p.append(kutu('kabin', (0.3, 0.3, 0.32), (0.35, 0.32, 2.15), 'P_beyaz', 0.02)); p.append(kutu('kc', (0.31, 0.31, 0.12), (0.35, 0.32, 2.2), 'P_cam', 0.008))
    p.append(kiris('bom', (0.1, 0, 2.0), (3.6, 0, 4.4), 0.2, Y)); p.append(kiris('halat', (-0.6, 0, 2.6), (3.6, 0, 4.45), 0.02, 'P_komur'))
    p.append(kiris('kanca', (3.6, 0, 4.4), (3.6, 0, 2.2), 0.02, 'P_komur')); p.append(kutu('kancaBlok', (0.14, 0.14, 0.18), (3.6, 0, 2.15), 'P_okra', 0.01))
    birlestir(p, 'MobilVinc'); disari('MobilVinc')

MODELLER = dict(GemiFeeder=gemiFeeder, GemiPanamax=gemiPanamax, GemiPostPanamax=gemiPostPanamax, GemiMega=gemiMega, TirCift=tirCift, Kamyon=kamyon, Kamyonet=kamyonet, ArabaSedan=arabaSedan, ArabaHatch=arabaHatch, ArabaSUV=arabaSUV, Isci=isci, MobilVinc=mobilVinc, Konteyner40=konteyner40, KonteynerSogutmali=konteynerSogutmali, KonteynerTank=konteynerTank, SahaVinci=sahaVinci, Straddle=straddle, ReachStacker=reachStacker, Depo=depo, Gumruk=gumruk, Lokomotif=lokomotif, Vagon=vagon, Ray=ray, Yelkenli=yelkenli, Balikci=balikci, Samandira=samandira, YukGrubu=yukGrubu, Kaya=kaya, Konteyner=konteyner, Vinc=vinc, Gemi=gemi, Romorkor=romorkor, Tir=tir, Fener=fener, Ofis=ofis, Rihtim=rihtim, Direk=direk)
for ad, f in MODELLER.items():
    if not SADECE or ad in SADECE: f()
