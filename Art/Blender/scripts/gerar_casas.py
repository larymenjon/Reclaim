# Gera as casas (simples e multifamiliar) em 4 etapas cada:
# E0 lote demarcado, E1 fundacao, E2 estrutura, E3 completa.
# Cada etapa vira UM objeto (malha unica, varios materiais) com a origem
# no centro do chao, pronto para exportar ao Unity.
# Rodar dentro do Blender: exec(open(caminho, encoding="utf8").read())
import bpy, bmesh, math, random
from mathutils import Vector as V, Matrix, Euler

# ------------------------------------------------------------ materiais
MATS = {}
MAT_SPEC = {
    "Madeira_Clara":   ((0.19, 0.115, 0.06), 0.85, 0.0),
    "Madeira_Media":   ((0.12, 0.07, 0.035), 0.85, 0.0),
    "Madeira_Escura":  ((0.065, 0.038, 0.02), 0.90, 0.0),
    "Madeira_Velha":   ((0.14, 0.125, 0.105), 0.90, 0.0),
    "Zinco":           ((0.19, 0.20, 0.21), 0.50, 0.5),
    "Zinco_Ferrugem":  ((0.19, 0.075, 0.03), 0.80, 0.3),
    "Ferrugem_Escura": ((0.095, 0.045, 0.022), 0.90, 0.2),
    "Concreto":        ((0.20, 0.20, 0.19), 0.95, 0.0),
    "Terra":           ((0.085, 0.055, 0.032), 1.00, 0.0),
    "Grama":           ((0.06, 0.07, 0.022), 1.00, 0.0),
    "Corda":           ((0.45, 0.37, 0.24), 1.00, 0.0),
    "Pedra":           ((0.13, 0.125, 0.115), 0.95, 0.0),
    "Tijolo":          ((0.17, 0.05, 0.03), 0.90, 0.0),
    "Vidro":           ((0.04, 0.06, 0.07), 0.15, 0.0),
    "Saco":            ((0.36, 0.28, 0.17), 1.00, 0.0),
    "Barril":          ((0.07, 0.11, 0.18), 0.50, 0.6),
    "Planta":          ((0.06, 0.16, 0.03), 0.90, 0.0),
    "Metal_Escuro":    ((0.06, 0.06, 0.06), 0.50, 0.8),
}


def setup_materials():
    for n, (c, r, mt) in MAT_SPEC.items():
        m = bpy.data.materials.get(n) or bpy.data.materials.new(n)
        try:
            m.use_nodes = True
        except Exception:
            pass
        bsdf = next((nd for nd in m.node_tree.nodes if nd.bl_idname == "ShaderNodeBsdfPrincipled"), None)
        if bsdf:
            bsdf.inputs["Base Color"].default_value = (*c, 1)
            bsdf.inputs["Roughness"].default_value = r
            bsdf.inputs["Metallic"].default_value = mt
        m.diffuse_color = (*c, 1)
        m.roughness = r
        m.metallic = mt
        MATS[n] = m


WOODS = ["Madeira_Clara", "Madeira_Media", "Madeira_Escura", "Madeira_Velha"]


def wood(rng, w=(3, 3, 2, 2)):
    return rng.choices(WOODS, weights=w)[0]


def rotz(a):
    return Matrix.Rotation(a, 4, 'Z')


def rotx(a):
    return Matrix.Rotation(a, 4, 'X')


def T(p):
    return Matrix.Translation(V(p))


def frange(a, b, step):
    out = []
    x = a
    while x <= b + 1e-6:
        out.append(x)
        x += step
    return out


# ------------------------------------------------------------ builder
class B:
    def __init__(s, name, seed):
        s.name = name
        s.bm = bmesh.new()
        s.mats = []
        s.rng = random.Random(seed)

    def mi(s, mname):
        m = MATS[mname]
        if m not in s.mats:
            s.mats.append(m)
        return s.mats.index(m)

    def _assign(s, verts, mname):
        i = s.mi(mname)
        for f in {f for v in verts for f in v.link_faces}:
            f.material_index = i

    def box(s, size, loc, mname, rot=(0, 0, 0)):
        Mx = T(loc) @ Euler(rot).to_matrix().to_4x4() @ Matrix.Diagonal((size[0], size[1], size[2], 1))
        r = bmesh.ops.create_cube(s.bm, size=1.0, matrix=Mx)
        s._assign(r['verts'], mname)

    def boxM(s, size, Mx, mname):
        r = bmesh.ops.create_cube(s.bm, size=1.0, matrix=Mx @ Matrix.Diagonal((size[0], size[1], size[2], 1)))
        s._assign(r['verts'], mname)

    def beam(s, p1, p2, w, h, mname, ext=0.0):
        p1, p2 = V(p1), V(p2)
        d = p2 - p1
        q = V((0, 0, 1)).rotation_difference(d)
        Mx = T((p1 + p2) / 2) @ q.to_matrix().to_4x4() @ Matrix.Diagonal((w, h, d.length + ext, 1))
        r = bmesh.ops.create_cube(s.bm, size=1.0, matrix=Mx)
        s._assign(r['verts'], mname)

    def cyl(s, loc, r, h, mname, segs=12, rot=(0, 0, 0), r2=None):
        Mx = T(loc) @ Euler(rot).to_matrix().to_4x4()
        res = bmesh.ops.create_cone(s.bm, cap_ends=True, cap_tris=False, segments=segs,
                                    radius1=r, radius2=r if r2 is None else r2, depth=h, matrix=Mx)
        s._assign(res['verts'], mname)

    def blob(s, loc, size, mname, rotz_=0.0, jitter=0.12, subd=1):
        rng = s.rng
        Mx = T(loc) @ rotz(rotz_) @ Matrix.Diagonal((size[0], size[1], size[2], 1))
        res = bmesh.ops.create_icosphere(s.bm, subdivisions=subd, radius=0.5, matrix=Mx)
        if jitter:
            for v in res['verts']:
                v.co += V((rng.uniform(-1, 1) * size[0], rng.uniform(-1, 1) * size[1],
                           rng.uniform(-1, 1) * size[2])) * jitter
        s._assign(res['verts'], mname)

    def rock(s, x, y, r):
        rng = s.rng
        s.blob((x, y, r * 0.15), (r * 2, r * rng.uniform(1.3, 2), r * rng.uniform(0.8, 1.3)),
               "Pedra", rng.uniform(0, 6), 0.15)

    def tuft(s, x, y, z=0.0):
        rng = s.rng
        for _ in range(rng.randint(3, 6)):
            h = rng.uniform(0.12, 0.32)
            s.cyl((x + rng.uniform(-0.09, 0.09), y + rng.uniform(-0.09, 0.09), z + h / 2), 0.03, h,
                  "Grama", segs=4, r2=0.0, rot=(rng.uniform(-0.4, 0.4), rng.uniform(-0.4, 0.4), 0))

    def sheet(s, w, L, Mx, mname, amp=0.022, period=0.11, t=0.008):
        """telha/chapa ondulada: ondas ao longo do X local, comprimento no Y local"""
        n = max(2, int(w / period * 4))
        xs = [-w / 2 + w * i / n for i in range(n + 1)]
        zs = [amp * math.sin(2 * math.pi * x / period) for x in xs]
        bm = s.bm
        rows = []
        for y in (-L / 2, L / 2):
            top = [bm.verts.new(Mx @ V((x, y, z + t / 2))) for x, z in zip(xs, zs)]
            bot = [bm.verts.new(Mx @ V((x, y, z - t / 2))) for x, z in zip(xs, zs)]
            rows.append((top, bot))
        (t0, b0), (t1, b1) = rows
        fs = []
        for i in range(n):
            fs.append(bm.faces.new((t0[i], t0[i + 1], t1[i + 1], t1[i])))
            fs.append(bm.faces.new((b0[i + 1], b0[i], b1[i], b1[i + 1])))
            fs.append(bm.faces.new((b0[i], b0[i + 1], t0[i + 1], t0[i])))
            fs.append(bm.faces.new((t1[i], t1[i + 1], b1[i + 1], b1[i])))
        fs.append(bm.faces.new((t0[0], t1[0], b1[0], b0[0])))
        fs.append(bm.faces.new((b0[n], b1[n], t1[n], t0[n])))
        i = s.mi(mname)
        for f in fs:
            f.material_index = i

    def ground(s, sx, sy, N=56, edge=0.4):
        rng, bm = s.rng, s.bm
        top, out = [], []
        p = 5
        for k in range(N):
            a = 2 * math.pi * k / N
            c, sn = math.cos(a), math.sin(a)
            r = (abs(c) ** p / (sx / 2) ** p + abs(sn) ** p / (sy / 2) ** p) ** (-1 / p)
            r *= rng.uniform(0.94, 1.04)
            top.append(bm.verts.new((c * r, sn * r, 0.0)))
            ro = r + edge * rng.uniform(0.5, 1.5)
            out.append(bm.verts.new((c * ro, sn * ro, -0.07)))
        bot = [bm.verts.new((v.co.x, v.co.y, -0.14)) for v in out]
        it, ig = s.mi("Terra"), s.mi("Grama")
        f = bm.faces.new(top); f.material_index = it
        f = bm.faces.new(list(reversed(bot))); f.material_index = it
        for k in range(N):
            j = (k + 1) % N
            f = bm.faces.new((top[k], out[k], out[j], top[j]))
            f.material_index = ig if rng.random() < 0.45 else it
            f = bm.faces.new((out[k], bot[k], bot[j], out[j])); f.material_index = it
        for k in range(0, N, 2):
            if rng.random() < 0.6:
                v = out[k].co
                fk = rng.uniform(0.86, 0.97)
                s.tuft(v.x * fk, v.y * fk, -0.04)

    def finish(s, col, loc):
        bmesh.ops.recalc_face_normals(s.bm, faces=s.bm.faces[:])
        old = bpy.data.objects.get(s.name)
        if old:
            bpy.data.objects.remove(old, do_unlink=True)
        me = bpy.data.meshes.new(s.name)
        s.bm.to_mesh(me)
        s.bm.free()
        for m in s.mats:
            me.materials.append(m)
        ob = bpy.data.objects.new(s.name, me)
        col.objects.link(ob)
        ob.location = loc
        return ob


# ------------------------------------------------------------ paredes
class Wall:
    def __init__(w, p0, p1, n):
        w.p0, w.p1, w.n = V(p0), V(p1), V(n)
        w.L = (w.p1 - w.p0).length
        w.d = (w.p1 - w.p0).normalized()
        w.ang = math.atan2(w.d.y, w.d.x)

    def at(w, u, off, z):
        return w.p0 + w.d * u + w.n * off + V((0, 0, z))


def walls_rect(W, D):
    """frente(-Y), direita(+X), fundos(+Y), esquerda(-X); u cresce no sentido anti-horario"""
    return {
        "frente": Wall((-W / 2, -D / 2, 0), (W / 2, -D / 2, 0), (0, -1, 0)),
        "dir":    Wall((W / 2, -D / 2, 0), (W / 2, D / 2, 0), (1, 0, 0)),
        "fundo":  Wall((W / 2, D / 2, 0), (-W / 2, D / 2, 0), (0, 1, 0)),
        "esq":    Wall((-W / 2, D / 2, 0), (-W / 2, -D / 2, 0), (-1, 0, 0)),
    }


def gable_top(w, D, wallTop, rise):
    half = D / 2

    def f(u):
        y = w.at(u, 0, 0).y
        return wallTop + max(0.0, rise * (1 - abs(y) / half))
    return f


def studs(b, w, z0, z1, openings=(), spacing=0.6, top=None, sz=0.09, urange=None, plates=True):
    rng = b.rng
    us = [0.045] + frange(spacing, w.L - 0.15, spacing) + [w.L - 0.045]
    for u in us:
        if urange and not (urange[0] <= u <= urange[1]):
            continue
        zt = top(u) if top else z1
        m = wood(rng, (3, 3, 2, 1))
        hit = [o for o in openings if o[0] - 0.05 < u < o[1] + 0.05]
        if hit:
            o = hit[0]
            if o[2] > z0 + 0.05:
                b.box((sz, sz, o[2] - z0), w.at(u, 0, (z0 + o[2]) / 2), m, (0, 0, w.ang))
            if zt > o[3] + 0.17:
                b.box((sz, sz, zt - o[3] - 0.12), w.at(u, 0, (o[3] + 0.12 + zt) / 2), m, (0, 0, w.ang))
        else:
            b.box((sz, sz, zt - z0), w.at(u, 0, (z0 + zt) / 2), m, (0, 0, w.ang))
    for o in openings:
        if urange and not (urange[0] <= (o[0] + o[1]) / 2 <= urange[1]):
            continue
        m = wood(rng, (3, 3, 2, 1))
        for uu in (o[0] - 0.05, o[1] + 0.05):
            b.box((sz, sz, z1 - z0), w.at(uu, 0, (z0 + z1) / 2), m, (0, 0, w.ang))
        b.box((o[1] - o[0] + 0.2, sz, 0.12), w.at((o[0] + o[1]) / 2, 0, o[3] + 0.06), m, (0, 0, w.ang))
        if o[2] > z0 + 0.1:
            b.box((o[1] - o[0] + 0.2, sz, 0.07), w.at((o[0] + o[1]) / 2, 0, o[2] - 0.035), m, (0, 0, w.ang))
    if plates:
        u0, u1 = urange if urange else (0, w.L)
        m = wood(rng, (3, 3, 2, 1))
        b.box((u1 - u0, sz * 1.5, 0.06), w.at((u0 + u1) / 2, 0, z0 + 0.03), m, (0, 0, w.ang))
        if not top:
            b.box((u1 - u0, sz * 1.5, 0.07), w.at((u0 + u1) / 2, 0, z1 - 0.035), m, (0, 0, w.ang))


def clad(b, w, z0, z1, openings=(), top=None, off=0.07, urange=None, ragged=0.0,
         mats=None, bw=(0.14, 0.26), weights=(3, 3, 2, 2), skip=0.0):
    rng = b.rng
    u, uend = urange if urange else (-off - 0.01, w.L + off + 0.01)
    while u < uend - 0.02:
        bwid = min(rng.uniform(*bw), uend - u)
        uc = u + bwid / 2
        u += bwid
        if skip and rng.random() < skip:
            continue
        zt = (top(uc) if top else z1) - (rng.uniform(0, ragged) if ragged else 0)
        m = rng.choice(mats) if mats else wood(rng, weights)
        o2 = off + rng.uniform(-0.008, 0.008)
        segs = [(z0 + rng.uniform(0, 0.03), zt)]
        for o in openings:
            if o[0] < uc < o[1]:
                segs = [(segs[0][0], o[2]), (o[3], zt)]
        for za, zb in segs:
            if zb - za > 0.03:
                b.box((bwid - 0.014, 0.025, zb - za), w.at(uc, o2, (za + zb) / 2), m, (0, 0, w.ang))


def wall_sheet(b, w, u, z, width, height, mname, off=0.1):
    """chapa de zinco pregada na parede (remendo)"""
    Mx = T(w.at(u, off, z)) @ rotz(w.ang) @ rotx(math.pi / 2)
    b.sheet(width, height, Mx, mname, amp=0.018)


def window(b, w, o, off=0.09, glass=True, fm="Madeira_Velha", shutter=False):
    u0, u1, zb, zt = o
    uc, ww, hh, t = (u0 + u1) / 2, u1 - u0, zt - zb, 0.07
    R = (0, 0, w.ang)
    b.box((ww + 2 * t + 0.06, 0.09, t), w.at(uc, off + 0.01, zb - t / 2), fm, R)
    b.box((ww + 2 * t, 0.06, t), w.at(uc, off, zt + t / 2), fm, R)
    b.box((t, 0.06, hh), w.at(u0 - t / 2, off, (zb + zt) / 2), fm, R)
    b.box((t, 0.06, hh), w.at(u1 + t / 2, off, (zb + zt) / 2), fm, R)
    if glass:
        b.box((ww, 0.01, hh), w.at(uc, off - 0.035, (zb + zt) / 2), "Vidro", R)
        b.box((0.035, 0.04, hh), w.at(uc, off - 0.015, (zb + zt) / 2), fm, R)
        b.box((ww, 0.04, 0.035), w.at(uc, off - 0.015, (zb + zt) / 2), fm, R)
    if shutter:
        b.box((ww * 0.45, 0.03, hh * 1.02), w.at(u0 - t - ww * 0.24, off + 0.02, (zb + zt) / 2),
              wood(b.rng), R)


def door(b, w, o, off=0.09, fm="Madeira_Velha"):
    u0, u1, zb, zt = o
    uc, ww, hh, t = (u0 + u1) / 2, u1 - u0, zt - zb, 0.08
    R = (0, 0, w.ang)
    b.box((ww + 2 * t, 0.07, t), w.at(uc, off, zt + t / 2), fm, R)
    b.box((t, 0.07, hh), w.at(u0 - t / 2, off, (zb + zt) / 2), fm, R)
    b.box((t, 0.07, hh), w.at(u1 + t / 2, off, (zb + zt) / 2), fm, R)
    n = 5
    for i in range(n):
        uu = u0 + ww * (i + 0.5) / n
        b.box((ww / n - 0.01, 0.035, hh), w.at(uu, off - 0.03, (zb + zt) / 2),
              b.rng.choice(["Madeira_Escura", "Madeira_Media"]), R)
    for zz in (zb + 0.35, zt - 0.35):
        b.box((ww - 0.06, 0.03, 0.1), w.at(uc, off - 0.005, zz), "Madeira_Escura", R)
    b.box((0.04, 0.05, 0.04), w.at(u1 - 0.12, off + 0.02, zb + 1.0), "Metal_Escuro", R)


def corner_trims(b, W, D, z0, z1, off=0.075, mname="Madeira_Velha"):
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.box((0.13, 0.13, z1 - z0), (sx * (W / 2 + off), sy * (D / 2 + off), (z0 + z1) / 2), mname)


# ------------------------------------------------------------ piso
def blocks(b, W, D, top_z, nx, ny, size=0.36, interior=True):
    rng = b.rng
    xs = [-W / 2 + 0.2 + (W - 0.4) * i / (nx - 1) for i in range(nx)]
    ys = [-D / 2 + 0.2 + (D - 0.4) * j / (ny - 1) for j in range(ny)]
    for i, x in enumerate(xs):
        for j, y in enumerate(ys):
            edge = i in (0, nx - 1) or j in (0, ny - 1)
            if not edge and not interior:
                continue
            h = top_z + 0.05
            b.box((size, size, h), (x, y, top_z - h / 2), "Concreto", (0, 0, rng.uniform(-0.05, 0.05)))


def deck(b, W, D, floorZ, x_range=None, y_range=None, joists=True, plank_w=0.17):
    rng = b.rng
    x0, x1 = x_range if x_range else (-W / 2 - 0.03, W / 2 + 0.03)
    y0, y1 = y_range if y_range else (-D / 2 - 0.03, D / 2 + 0.03)
    sz = 0.13
    zs = floorZ - 0.035 - sz - sz / 2      # sill
    zj = floorZ - 0.035 - sz / 2           # joist
    if joists:
        for y in (y0 + 0.1, y1 - 0.1):
            b.box((x1 - x0, sz, sz), ((x0 + x1) / 2, y, zs), wood(rng, (2, 3, 3, 1)))
        for x in (x0 + 0.1, x1 - 0.1):
            b.box((sz, y1 - y0, sz), (x, (y0 + y1) / 2, zs), wood(rng, (2, 3, 3, 1)))
        for x in frange(x0 + 0.1, x1 - 0.1, 0.6):
            b.box((0.08, y1 - y0, sz), (x, (y0 + y1) / 2, zj), wood(rng, (2, 3, 3, 1)))
    y = y0
    while y < y1 - 0.01:
        pw = min(plank_w * rng.uniform(0.85, 1.1), y1 - y)
        x = x0
        while x < x1 - 0.01:
            L = min(rng.uniform(1.4, 3.2), x1 - x)
            if x1 - (x + L) < 0.5:
                L = x1 - x
            b.box((L - 0.01, pw - 0.014, 0.035), (x + L / 2, y + pw / 2, floorZ - 0.0175 + rng.uniform(-0.004, 0.004)),
                  wood(rng, (3, 3, 1, 2)))
            x += L
        y += pw


def steps(b, xc, width, y_edge, top_z, direction=-1, run=0.3):
    rng = b.rng
    n = max(2, round(top_z / 0.2))
    rise = top_z / n
    for i in range(n - 1):
        z = rise * (i + 1)
        depth = run * (n - 1 - i)
        yc = y_edge + direction * depth / 2
        b.box((width, depth, 0.05), (xc, yc, z - 0.025), wood(rng))
    for sx in (-1, 1):
        b.beam((xc + sx * (width / 2 - 0.05), y_edge, top_z - 0.05),
               (xc + sx * (width / 2 - 0.05), y_edge + direction * run * (n - 1), 0.0), 0.06, 0.14, "Madeira_Escura")


# ------------------------------------------------------------ telhado (duas aguas, cumeeira em X)
def rafters(b, x0, x1, D, wallTop, rise, ohy, spacing=0.6, xr=None):
    rng = b.rng
    half = D / 2
    tan = rise / half
    ridge = wallTop + rise
    for x in frange(x0 + 0.05, x1 - 0.05, spacing):
        if xr and not (xr[0] <= x <= xr[1]):
            continue
        m = wood(rng, (3, 3, 2, 1))
        for sg in (1, -1):
            b.beam((x, 0, ridge), (x, sg * (half + ohy), wallTop - ohy * tan), 0.07, 0.13, m)
    a, c = (xr if xr else (x0, x1))
    b.box((c - a, 0.1, 0.16), ((a + c) / 2, 0, ridge + 0.02), wood(rng))
    for sg in (1, -1):
        b.box((c - a, 0.1, 0.1), ((a + c) / 2, sg * half, wallTop + 0.05), wood(rng))


def roof_sheets(b, x0, x1, D, wallTop, rise, ohy, sides=(1, -1), xr=None, lift=0.1,
                weights=(4, 4, 2), cap=True, fascia=True, slope_frac=1.0,
                mats=("Zinco", "Zinco_Ferrugem", "Ferrugem_Escura")):
    rng = b.rng
    half = D / 2
    a = math.atan(rise / half)
    ridge = wallTop + rise
    Ls = (half + ohy) / math.cos(a)
    x = x0
    while x < x1 - 0.05:
        sw = min(rng.uniform(0.75, 1.0), x1 - x)
        xc = x + sw / 2
        x += sw
        if xr and not (xr[0] <= xc <= xr[1]):
            continue
        for sg in sides:
            nseg = rng.choice([1, 2, 2])
            segL = Ls / nseg
            for k in range(nseg):
                if (k + 0.5) * segL > Ls * slope_frac + 0.01:
                    continue
                m = rng.choices(list(mats), weights)[0]
                sc = (k + 0.5) * segL
                yy = sg * sc * math.cos(a)
                zz = ridge + lift - sc * math.sin(a) + k * 0.014 + (0.01 if m == "Zinco" else 0)
                Mx = T((xc + rng.uniform(-0.02, 0.02), yy, zz)) @ rotx(-sg * a + rng.uniform(-0.015, 0.015)) \
                    @ rotz(rng.uniform(-0.02, 0.02))
                b.sheet(sw + 0.07, segL + 0.1, Mx, m)
    a0, a1 = xr if xr else (x0, x1)
    if cap:
        for sg in (1, -1):
            Mx = T(((a0 + a1) / 2, sg * 0.09, ridge + lift + 0.035)) @ rotx(-sg * a)
            b.boxM((a1 - a0 + 0.05, 0.24, 0.02), Mx, "Ferrugem_Escura")
    if fascia:
        for sg in sides:
            b.box((a1 - a0, 0.03, 0.16), ((a0 + a1) / 2, sg * (half + ohy), wallTop - ohy * math.tan(a) + 0.02),
                  "Madeira_Velha")


def leanto(b, x0, x1, y_wall, z_wall, depth, z_low, sg=-1, posts=None, post_m="Madeira_Media",
           sheets=True, xr=None):
    """meia-agua saindo da parede (y_wall) para fora (sg)"""
    rng = b.rng
    run = depth
    drop = z_wall - z_low
    a = math.atan2(drop, run)
    L = math.hypot(run, drop)
    for x in frange(x0 + 0.05, x1 - 0.05, 0.7):
        b.beam((x, y_wall, z_wall), (x, y_wall + sg * (depth + 0.15), z_low - 0.15 * math.tan(a)), 0.06, 0.11,
               wood(rng))
    b.box((x1 - x0, 0.1, 0.12), ((x0 + x1) / 2, y_wall + sg * (depth - 0.1), z_low - 0.06), wood(rng))
    if posts:
        for px in posts:
            b.box((0.12, 0.12, z_low - 0.12), (px, y_wall + sg * (depth - 0.1), (z_low - 0.12) / 2), post_m)
    if sheets:
        x = x0
        while x < x1 - 0.05:
            sw = min(rng.uniform(0.75, 1.0), x1 - x)
            xc = x + sw / 2
            x += sw
            if xr and not (xr[0] <= xc <= xr[1]):
                continue
            m = rng.choices(["Zinco", "Zinco_Ferrugem", "Ferrugem_Escura"], (4, 4, 2))[0]
            Mx = T((xc, y_wall + sg * (L + 0.2) / 2 * math.cos(a), z_wall + 0.09 - (L + 0.2) / 2 * math.sin(a))) \
                @ rotx(sg * -a if sg > 0 else a) @ rotz(rng.uniform(-0.02, 0.02))
            b.sheet(sw + 0.06, L + 0.25, Mx, m)


# ------------------------------------------------------------ props
def barrel(b, x, y, m="Barril", z=0.0, tipped=False):
    if tipped:
        b.cyl((x, y, z + 0.28), 0.28, 0.85, m, 14, rot=(math.pi / 2, 0, b.rng.uniform(0, 3)))
        return
    b.cyl((x, y, z + 0.43), 0.28, 0.85, m, 14)
    for zz in (0.12, 0.43, 0.74):
        b.cyl((x, y, z + zz), 0.29, 0.035, "Metal_Escuro", 14)


def crate(b, x, y, s=0.5, z=0.0, r=0.0):
    m = wood(b.rng, (3, 2, 1, 2))
    b.box((s, s, s), (x, y, z + s / 2), m, (0, 0, r))
    Mx = T((x, y, z + s / 2)) @ rotz(r)
    for sg in (1, -1):
        b.boxM((s + 0.02, 0.02, 0.06), Mx @ T((0, sg * (s / 2 + 0.005), s / 2 - 0.05)), "Madeira_Escura")
        b.boxM((s + 0.02, 0.02, 0.06), Mx @ T((0, sg * (s / 2 + 0.005), -s / 2 + 0.05)), "Madeira_Escura")
        b.boxM((0.06, 0.02, s * 1.35), Mx @ T((0, sg * (s / 2 + 0.006), 0)) @ Matrix.Rotation(sg * 0.785, 4, 'Y'),
               "Madeira_Escura")


def plank_pile(b, x, y, r=0.0, n=6, L=2.0):
    rng = b.rng
    Mx = T((x, y, 0)) @ rotz(r)
    k = 0
    for layer in range(3):
        for i in range(n - layer * 2):
            if k >= n + 4:
                break
            yy = (i - (n - layer * 2) / 2) * 0.17
            b.boxM((L * rng.uniform(0.85, 1.0), 0.15, 0.04),
                   Mx @ T((rng.uniform(-0.1, 0.1), yy, 0.02 + layer * 0.045)) @ rotz(rng.uniform(-0.05, 0.05)),
                   wood(rng))
            k += 1


def loose_planks(b, x, y, n=2):
    rng = b.rng
    for _ in range(n):
        b.box((rng.uniform(1.0, 1.8), 0.15, 0.035), (x + rng.uniform(-0.3, 0.3), y + rng.uniform(-0.3, 0.3), 0.02),
              wood(rng), (0, 0, rng.uniform(-0.6, 0.6)))


def leaning_sheet(b, x, y, r, m="Zinco", w=0.9, L=1.8, tilt=1.25):
    Mx = T((x, y, math.sin(tilt) * L / 2)) @ rotz(r) @ rotx(tilt)
    b.sheet(w, L, Mx, m)


def sandbags(b, x0, x1, y, rows=3, r=0.0):
    rng = b.rng
    Mx0 = T((x0, y, 0)) @ rotz(r)
    L = x1 - x0
    for row in range(rows):
        n = max(1, int((L - row * 0.25) / 0.46))
        for i in range(n):
            u = row * 0.125 + (i + 0.5) * 0.46
            p = Mx0 @ V((u, rng.uniform(-0.02, 0.02), 0.07 + row * 0.13))
            b.blob(p, (0.5, 0.3, 0.16), "Saco", r + rng.uniform(-0.08, 0.08), 0.05, 2)


def fence(b, pts, h=0.9, pickets=True, spacing=1.2, z0=0.0):
    rng = b.rng
    for p, q in zip(pts[:-1], pts[1:]):
        p, q = V(p), V(q)
        d = q - p
        L = d.length
        n = max(1, round(L / spacing))
        for i in range(n + 1):
            c = p + d * (i / n)
            b.box((0.09, 0.09, h + 0.05), (c.x, c.y, z0 + (h + 0.05) / 2 - 0.03), "Madeira_Escura",
                  (rng.uniform(-0.04, 0.04), rng.uniform(-0.04, 0.04), 0))
        for zz in (h * 0.35, h * 0.8):
            b.beam((p.x, p.y, z0 + zz), (q.x, q.y, z0 + zz + rng.uniform(-0.03, 0.03)), 0.04, 0.08, wood(rng),
                   ext=0.08)
        if pickets:
            ang = math.atan2(d.y, d.x)
            nn = int(L / 0.16)
            for i in range(nn):
                if rng.random() < 0.12:
                    continue
                c = p + d * ((i + 0.5) / nn)
                hh = h * rng.uniform(0.8, 1.0)
                b.box((0.09, 0.025, hh), (c.x, c.y, z0 + hh / 2), wood(rng, (2, 2, 1, 3)),
                      (rng.uniform(-0.05, 0.05), 0, ang))


def garden(b, x0, x1, y0, y1):
    rng = b.rng
    b.box((x1 - x0 - 0.1, y1 - y0 - 0.1, 0.12), ((x0 + x1) / 2, (y0 + y1) / 2, 0.04), "Terra")
    for x in frange(x0 + 0.3, x1 - 0.25, 0.35):
        for y in frange(y0 + 0.3, y1 - 0.25, 0.4):
            if rng.random() < 0.85:
                s = rng.uniform(0.18, 0.32)
                b.blob((x + rng.uniform(-0.05, 0.05), y, 0.12 + s * 0.3), (s, s, s * 0.8),
                       rng.choice(["Planta", "Planta", "Grama"]), rng.uniform(0, 6), 0.2)
    fence(b, [(x0, y0), (x1, y0), (x1, y1), (x0, y1), (x0, y0)], h=0.7, spacing=1.0)


def ladder(b, base, top, w=0.45):
    base, top = V(base), V(top)
    side = (top - base).cross(V((0, 0, 1))).normalized() * (w / 2)
    for sg in (1, -1):
        b.beam(base + side * sg, top + side * sg, 0.06, 0.08, "Madeira_Media")
    L = (top - base).length
    for i in range(1, int(L / 0.3)):
        c = base + (top - base) * (i * 0.3 / L)
        b.beam(c - side * 1.1, c + side * 1.1, 0.04, 0.04, "Madeira_Clara")


def stake_lot(b, W, D, extra=(), rope_z=0.38):
    """estacas com corda demarcando o retangulo W x D (+ linhas extras)"""
    rng = b.rng
    hw, hd = W / 2 + 0.2, D / 2 + 0.2
    corners = [(-hw, -hd), (hw, -hd), (hw, hd), (-hw, hd)]
    ring = []
    for i in range(4):
        p, q = V(corners[i]), V(corners[(i + 1) % 4])
        n = max(1, round((q - p).length / 2.5))
        for k in range(n):
            ring.append(p + (q - p) * (k / n))
    tops = []
    for p in ring:
        h = rng.uniform(0.5, 0.65)
        tilt = (rng.uniform(-0.06, 0.06), rng.uniform(-0.06, 0.06), rng.uniform(0, 1))
        b.box((0.07, 0.07, h), (p.x, p.y, h / 2 - 0.05), wood(rng, (2, 3, 1, 2)), tilt)
        tops.append(V((p.x, p.y, rope_z + rng.uniform(-0.03, 0.03))))
    for i in range(len(tops)):
        b.beam(tops[i], tops[(i + 1) % len(tops)], 0.015, 0.015, "Corda")
    for (p, q) in extra:
        for c in (p, q):
            b.box((0.06, 0.06, 0.45), (c[0], c[1], 0.17), wood(rng))
        b.beam((p[0], p[1], 0.3), (q[0], q[1], 0.3), 0.012, 0.012, "Corda")
    # linha de giz/riscos no chao (cal) - tiras finas claras
    for (p, q) in zip(corners, corners[1:] + corners[:1]):
        p = V(p) * 0.93
        q = V(q) * 0.93
        b.beam((p.x, p.y, 0.006), (q.x, q.y, 0.006), 0.05, 0.004, "Corda")


def scatter(b, W, D, n_rocks=8, n_tufts=6, keep_out=None):
    rng = b.rng
    for _ in range(n_rocks):
        x, y = rng.uniform(-W / 2, W / 2), rng.uniform(-D / 2, D / 2)
        if keep_out and abs(x) < keep_out[0] and abs(y) < keep_out[1]:
            continue
        b.rock(x, y, rng.uniform(0.06, 0.16))
    for _ in range(n_tufts):
        x, y = rng.uniform(-W / 2, W / 2), rng.uniform(-D / 2, D / 2)
        if keep_out and abs(x) < keep_out[0] and abs(y) < keep_out[1]:
            continue
        b.tuft(x, y)


# ============================================================ CASA SIMPLES
S = dict(W=6.0, D=5.0, floorZ=0.5, wallH=2.5, rise=1.45, ohx=0.35, ohy=0.45, GX=10.5, GY=10.0)


def simples_openings(floorZ):
    f = floorZ
    return {
        "frente": [(1.2, 2.1, f, f + 2.05), (3.6, 4.6, f + 0.9, f + 1.9)],
        "dir":    [(1.9, 2.9, f + 0.9, f + 1.9)],
        "fundo":  [(2.4, 3.4, f + 0.9, f + 1.9)],
        "esq":    [(1.8, 2.8, f + 0.9, f + 1.9)],
    }


def simples(stage, col, loc):
    W, D, fz, wh, rise, ohx, ohy = S["W"], S["D"], S["floorZ"], S["wallH"], S["rise"], S["ohx"], S["ohy"]
    top = fz + wh
    names = ["E0_Lote", "E1_Fundacao", "E2_Estrutura", "E3_Completa"]
    b = B("Casa_Simples_" + names[stage], 1000 + stage)
    rng = b.rng
    b.ground(S["GX"], S["GY"])
    if stage == 0:
        stake_lot(b, W, D)
        scatter(b, W + 2, D + 2, 10, 8)
        loose_planks(b, -W / 2 - 0.9, D / 2 - 0.5, 2)
        b.rock(W / 2 - 0.3, -D / 2 + 0.4, 0.2)
        return b.finish(col, loc)

    # fundacao (comum as etapas 1-3)
    b.rng = random.Random(42)
    blocks(b, W, D, fz - 0.035 - 0.26, 4, 3)
    deck(b, W, D, fz)
    b.rng = rng
    walls = walls_rect(W, D)
    ops = simples_openings(fz)

    if stage == 1:
        for (x, y) in [(-W / 2 + 0.05, -D / 2 + 0.05), (W / 2 - 0.05, -D / 2 + 0.05),
                       (-W / 2 + 0.05, D / 2 - 0.05), (W / 2 - 0.05, D / 2 - 0.05), (0.2, D / 2 - 0.05)]:
            h = rng.uniform(0.6, 1.1)
            b.box((0.1, 0.1, h), (x, y, fz + h / 2), wood(rng))
        b.box((W * 0.45, 0.06, 0.12), (-W / 4, D / 2 - 0.05, fz + 0.55), wood(rng))
        b.box((0.06, D * 0.5, 0.12), (W / 2 - 0.05, D / 4, fz + 0.5), wood(rng))
        plank_pile(b, 0.6, -D / 2 - 1.3, 0.05, 6, 2.2)
        crate(b, W / 2 + 0.8, -D / 2 - 0.4, 0.55, r=0.3)
        b.box((0.36, 0.36, 0.3), (-W / 2 - 0.7, -D / 2 - 0.6, 0.15), "Concreto", (0, 0, 0.4))
        b.box((0.36, 0.36, 0.3), (-W / 2 - 0.65, -D / 2 - 0.15, 0.15), "Concreto", (0, 0, 0.1))
        scatter(b, W + 2.5, D + 2.5, 10, 6, keep_out=(W / 2 + 0.2, D / 2 + 0.2))
        return b.finish(col, loc)

    # paredes
    if stage == 2:
        for k, w in walls.items():
            gt = gable_top(w, D, top, rise) if k in ("dir", "esq") else None
            studs(b, w, fz, top, ops[k], top=gt)
        b.rng = random.Random(7)
        clad(b, walls["fundo"], fz, top, ops["fundo"], ragged=0.05)
        clad(b, walls["esq"], fz, top, ops["esq"], urange=(-0.08, 3.4), ragged=0.6)
        clad(b, walls["frente"], fz, top, ops["frente"], urange=(-0.08, 1.15), ragged=0.9)
        clad(b, walls["frente"], fz, fz + 1.0, ops["frente"], urange=(4.7, 5.3), ragged=0.4)
        b.rng = rng
        rafters(b, -W / 2 - ohx, W / 2 + ohx, D, top, rise, ohy)
        roof_sheets(b, -W / 2 - ohx, W / 2 + ohx, D, top, rise, ohy, sides=(1,), xr=(0.9, W), cap=False,
                    fascia=False)
        roof_sheets(b, -W / 2 - ohx, W / 2 + ohx, D, top, rise, ohy, sides=(-1,), xr=(2.0, W), cap=False,
                    fascia=False, slope_frac=0.55)
        steps(b, -1.35, 1.0, -D / 2 - 0.05, fz)
        barrel(b, 1.4, -D / 2 - 0.6)
        crate(b, 2.1, -D / 2 - 0.9, 0.5, r=0.2)
        crate(b, W / 2 + 0.75, D / 2 - 0.6, 0.45, r=-0.3)
        leaning_sheet(b, W / 2 + 0.25, -0.6, math.pi / 2, "Zinco", tilt=1.3)
        plank_pile(b, -W / 2 - 1.0, -0.8, math.pi / 2, 5, 2.0)
        scatter(b, W + 2.5, D + 2.5, 6, 6, keep_out=(W / 2 + 0.3, D / 2 + 0.3))
        return b.finish(col, loc)

    # etapa 3 completa
    for k, w in walls.items():
        gt = gable_top(w, D, top, rise) if k in ("dir", "esq") else None
        clad(b, w, fz - 0.12, top, ops[k], top=gt)
    corner_trims(b, W, D, fz - 0.15, top)
    for k, w in walls.items():
        for o in ops[k]:
            if o[2] <= fz + 0.01:
                door(b, w, o)
            else:
                window(b, w, o, shutter=(k == "dir"))
    wall_sheet(b, walls["dir"], 3.9, fz + 0.75, 1.3, 1.3, "Zinco_Ferrugem")
    wall_sheet(b, walls["esq"], 0.8, fz + 1.6, 0.9, 1.1, "Zinco")
    wall_sheet(b, walls["fundo"], 4.9, fz + 0.6, 1.0, 1.0, "Ferrugem_Escura")
    rafters(b, -W / 2 - ohx, W / 2 + ohx, D, top, rise, ohy, spacing=1.2)
    roof_sheets(b, -W / 2 - ohx, W / 2 + ohx, D, top, rise, ohy)
    # chamine de tijolo (agua dos fundos)
    a = math.atan(rise / (D / 2))
    cy = 0.9
    zr = top + rise - cy * math.tan(a)
    b.box((0.55, 0.55, 1.5), (1.4, cy, zr + 0.35), "Tijolo")
    b.box((0.66, 0.66, 0.1), (1.4, cy, zr + 1.12), "Concreto")
    # varanda da porta
    px0, px1 = -2.55, -0.25
    deck(b, W, D, fz, x_range=(px0, px1), y_range=(-D / 2 - 1.25, -D / 2 - 0.02), plank_w=0.16)
    for x in (px0 + 0.1, px1 - 0.1):
        b.box((0.3, 0.3, fz - 0.2), (x, -D / 2 - 1.1, (fz - 0.2) / 2), "Concreto")
    steps(b, -1.35, 1.0, -D / 2 - 1.27, fz)
    leanto(b, px0 - 0.1, px1 + 0.1, -D / 2 - 0.05, fz + 2.3, 1.35, fz + 2.0, sg=-1, posts=(px0 + 0.1, px1 - 0.1))
    for x in (px0 + 0.1, px1 - 0.1):
        b.box((0.1, 0.1, 2.0), (x, -D / 2 - 1.15, fz + 1.0), "Madeira_Media")
    b.box((0.06, 1.1, 0.07), (px0 + 0.1, -D / 2 - 0.6, fz + 0.85), "Madeira_Velha")
    # horta cercada + cerca + props
    garden(b, 0.4, 4.0, -D / 2 - 2.6, -D / 2 - 0.35)
    fence(b, [(-W / 2 - 0.9, -D / 2 - 1.6), (-W / 2 - 0.9, D / 2 + 0.4), (-W / 2 + 0.6, D / 2 + 1.1)], h=0.9)
    barrel(b, W / 2 + 0.5, -D / 2 + 0.3, "Barril")
    barrel(b, W / 2 + 0.55, -D / 2 + 0.95, "Zinco_Ferrugem")
    crate(b, -W / 2 - 0.45, -D / 2 - 0.4, 0.45, r=0.2)
    crate(b, W / 2 + 0.6, D / 2 - 0.4, 0.5, r=0.5)
    crate(b, W / 2 + 0.6, D / 2 - 0.4, 0.38, z=0.5, r=0.8)
    loose_planks(b, -W / 2 - 0.4, D / 2 + 0.6, 1)
    scatter(b, W + 3, D + 3, 4, 6, keep_out=(W / 2 + 0.6, D / 2 + 1.4))
    return b.finish(col, loc)


# ============================================================ CASA MULTIFAMILIAR (2 andares)
F = dict(W=8.0, D=6.5, floorZ=0.6, h1=2.75, wallH2=2.5, rise=1.7, ohx=0.4, ohy=0.5, GX=13.0, GY=13.0)


def familias_openings(f, z2):
    return {
        "frente": [(0.45, 1.25, f + 0.9, f + 1.9), (1.75, 2.65, f, f + 2.05), (3.15, 4.85, f + 0.9, f + 1.9),
                   (5.35, 6.25, f, f + 2.05), (6.75, 7.55, f + 0.9, f + 1.9)],
        "dir":    [(2.9, 3.9, f + 0.9, f + 1.9)],
        "fundo":  [(1.6, 2.6, f + 0.9, f + 1.9), (5.4, 6.4, f + 0.9, f + 1.9)],
        "esq":    [(2.5, 3.5, f + 0.9, f + 1.9)],
    }, {
        "frente": [(0.7, 1.7, z2 + 0.9, z2 + 1.9), (3.55, 4.45, z2, z2 + 2.05), (6.3, 7.3, z2 + 0.9, z2 + 1.9)],
        "dir":    [(2.6, 3.6, z2 + 0.9, z2 + 1.9)],
        "fundo":  [(1.6, 2.6, z2 + 0.9, z2 + 1.9), (5.4, 6.4, z2 + 0.9, z2 + 1.9)],
        "esq":    [(1.4, 2.4, z2 + 0.9, z2 + 1.9), (4.0, 5.0, z2 + 0.9, z2 + 1.9)],
    }


def concrete_pillars(b, W, D, z1, rebar=False):
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * (W / 2 + 0.02), sy * (D / 2 + 0.02)
            b.box((0.36, 0.36, z1), (x, y, z1 / 2), "Concreto")
            if rebar:
                for dx in (-0.1, 0.1):
                    for dy in (-0.1, 0.1):
                        b.cyl((x + dx, y + dy, z1 + 0.25), 0.012, 0.5, "Ferrugem_Escura", 6,
                              rot=(b.rng.uniform(-0.1, 0.1), b.rng.uniform(-0.1, 0.1), 0))


def floor_band(b, W, D, z2):
    for sy in (-1, 1):
        b.box((W + 0.2, 0.16, 0.26), (0, sy * (D / 2 + 0.06), z2 - 0.13), "Madeira_Escura")
    for sx in (-1, 1):
        b.box((0.16, D + 0.2, 0.26), (sx * (W / 2 + 0.06), 0, z2 - 0.13), "Madeira_Escura")


def balcony(b, x0, x1, y_wall, z, depth=1.1, panel=True):
    rng = b.rng
    deck(b, 0, 0, z, x_range=(x0, x1), y_range=(y_wall - depth, y_wall - 0.02), joists=False, plank_w=0.15)
    b.box((x1 - x0, 0.14, 0.18), ((x0 + x1) / 2, y_wall - depth + 0.07, z - 0.12), "Madeira_Escura")
    yr = y_wall - depth + 0.05
    for x in frange(x0 + 0.05, x1 - 0.05, (x1 - x0 - 0.1) / 6):
        b.box((0.07, 0.07, 1.0), (x, yr, z + 0.5), "Madeira_Media")
    for sx in (x0 + 0.05, x1 - 0.05):
        b.box((0.07, depth, 0.07), (sx, y_wall - depth / 2, z + 0.98), "Madeira_Media")
        b.box((0.07, depth, 0.07), (sx, y_wall - depth / 2, z + 0.5), "Madeira_Media")
    b.box((x1 - x0, 0.09, 0.07), ((x0 + x1) / 2, yr, z + 1.0), "Madeira_Media")
    b.box((x1 - x0, 0.06, 0.06), ((x0 + x1) / 2, yr, z + 0.5), "Madeira_Media")
    if panel:
        for i, x in enumerate(frange(x0 + 0.1, x1 - 0.6, 0.85)):
            m = rng.choice(["Zinco_Ferrugem", "Ferrugem_Escura", "Zinco"])
            Mx = T((x + 0.42, yr - 0.03, z + 0.5)) @ rotx(math.pi / 2)
            b.sheet(0.85, 0.75, Mx, m, amp=0.016)


def familias(stage, col, loc):
    W, D, fz, h1, wh2, rise, ohx, ohy = F["W"], F["D"], F["floorZ"], F["h1"], F["wallH2"], F["rise"], F["ohx"], F["ohy"]
    z2 = fz + h1
    top = z2 + wh2
    names = ["E0_Lote", "E1_Fundacao", "E2_Estrutura", "E3_Completa"]
    b = B("Casa_Familias_" + names[stage], 2000 + stage)
    rng = b.rng
    b.ground(F["GX"], F["GY"])
    if stage == 0:
        stake_lot(b, W, D, extra=[((-W / 2 - 0.2, 0.3), (W / 2 + 0.2, 0.3))])
        scatter(b, W + 2, D + 2, 12, 8)
        loose_planks(b, W / 2 + 1.0, -D / 2 + 0.6, 2)
        loose_planks(b, -W / 2 - 1.1, D / 2 - 0.2, 1)
        b.box((0.36, 0.36, 0.3), (-W / 2 - 1.0, -D / 2 - 0.9, 0.12), "Concreto", (0.2, 0, 0.4))
        return b.finish(col, loc)

    walls = walls_rect(W, D)
    o1, o2 = familias_openings(fz, z2)
    porch_y0 = -D / 2 - 1.45
    # fundacao: viga baldrame de concreto + blocos internos + piso
    b.rng = random.Random(77)
    bz = fz - 0.035 - 0.26
    for k, w in walls.items():
        segs = [(0, w.L)]
        u = 0.9
        cuts = []
        while u < w.L - 0.9:
            cuts.append(u)
            u += 2.1
        a = 0
        for c in cuts:
            b.box((c - a, 0.3, bz + 0.05), w.at((a + c) / 2, -0.12, bz / 2 - 0.0), "Concreto", (0, 0, w.ang))
            b.box((0.3, 0.3, bz * 0.4), w.at(c + 0.15, -0.12, bz * 0.2), "Concreto", (0, 0, w.ang))
            a = c + 0.3
        b.box((w.L - a, 0.3, bz + 0.05), w.at((a + w.L) / 2, -0.12, bz / 2), "Concreto", (0, 0, w.ang))
    blocks(b, W - 0.6, D - 0.6, bz, 4, 3, interior=True)
    deck(b, W, D, fz)
    b.rng = rng

    if stage == 1:
        concrete_pillars(b, W, D, 1.2, rebar=True)
        # andaime/marco de madeira no perimetro
        posts = []
        for x in frange(-W / 2 + 0.2, W / 2 - 0.2, (W - 0.4) / 4):
            posts += [(x, -D / 2 + 0.1), (x, D / 2 - 0.1)]
        for y in frange(-D / 2 + 1.8, D / 2 - 1.8, 1.4):
            posts += [(-W / 2 + 0.1, y), (W / 2 - 0.1, y)]
        for (x, y) in posts:
            h = 1.6 if abs(y) > D / 2 - 0.3 else 1.6
            b.box((0.11, 0.11, h), (x, y, fz + h / 2), wood(rng))
        for sy in (-1, 1):
            b.box((W - 0.2, 0.08, 0.13), (0, sy * (D / 2 - 0.1), fz + 1.55), wood(rng))
            b.box((W - 0.2, 0.06, 0.1), (0, sy * (D / 2 - 0.1), fz + 0.85), wood(rng))
        b.box((0.08, D - 0.2, 0.13), (W / 2 - 0.1, 0, fz + 1.55), wood(rng))
        b.box((0.08, D - 0.2, 0.13), (-W / 2 + 0.1, 0, fz + 1.55), wood(rng))
        b.beam((-W / 2 + 0.2, -D / 2 + 0.05, fz + 0.1), (-W / 2 + 2.1, -D / 2 + 0.05, fz + 1.5), 0.06, 0.12,
               "Madeira_Media")
        b.beam((W / 2 - 0.05, D / 2 - 0.2, fz + 0.1), (W / 2 - 0.05, D / 2 - 1.8, fz + 1.5), 0.06, 0.12,
               "Madeira_Media")
        plank_pile(b, -1.5, porch_y0 + 0.1, 0.0, 7, 2.4)
        crate(b, 0.9, porch_y0 + 0.2, 0.55, r=0.2)
        crate(b, 1.55, porch_y0 + 0.05, 0.5, r=-0.3)
        barrel(b, 2.3, porch_y0 + 0.3, "Barril")
        b.box((0.36, 0.36, 0.3), (W / 2 + 0.8, -1.0, 0.15), "Concreto", (0, 0, 0.3))
        b.box((0.36, 0.36, 0.3), (W / 2 + 0.85, -0.55, 0.15), "Concreto", (0, 0, 0.1))
        b.box((0.36, 0.36, 0.3), (W / 2 + 0.82, -0.78, 0.45), "Concreto", (0, 0, 0.6))
        scatter(b, W + 3, D + 3, 10, 6, keep_out=(W / 2 + 0.3, D / 2 + 0.3))
        return b.finish(col, loc)

    # varanda terrea (comum 2 e 3)
    deck(b, W, D, fz, x_range=(-W / 2 - 0.2, W / 2 + 0.2), y_range=(porch_y0, -D / 2 - 0.02), plank_w=0.16)
    for x in (-W / 2 - 0.05, -1.6, 1.6, W / 2 + 0.05):
        b.box((0.3, 0.3, fz - 0.2), (x, porch_y0 + 0.15, (fz - 0.2) / 2), "Concreto")
    steps(b, 0.0, 1.3, porch_y0 - 0.02, fz)
    floor_band(b, W, D, z2)

    if stage == 2:
        concrete_pillars(b, W, D, z2 + 0.6)
        for k, w in walls.items():
            studs(b, w, fz, z2 - 0.26, o1[k])
            gt = gable_top(w, D, top, rise) if k in ("dir", "esq") else None
            studs(b, w, z2, top, o2[k], top=gt)
        b.rng = random.Random(9)
        clad(b, walls["frente"], fz - 0.1, z2 - 0.05, o1["frente"], ragged=0.2)
        clad(b, walls["esq"], fz - 0.1, z2 - 0.05, o1["esq"])
        clad(b, walls["fundo"], fz - 0.1, z2 - 0.05, o1["fundo"])
        clad(b, walls["dir"], fz - 0.1, z2 - 0.05, o1["dir"], urange=(-0.08, 3.9), ragged=0.8)
        clad(b, walls["fundo"], z2, top, o2["fundo"], ragged=0.1)
        clad(b, walls["esq"], z2, top, o2["esq"], top=gable_top(walls["esq"], D, top, rise), urange=(-0.08, 3.6),
             ragged=0.9)
        clad(b, walls["frente"], z2, top, o2["frente"], urange=(-0.08, 2.2), ragged=1.0)
        wall_sheet(b, walls["frente"], 4.0, fz + 0.5, 1.4, 0.8, "Zinco_Ferrugem")
        b.rng = rng
        rafters(b, -W / 2 - ohx, W / 2 + ohx, D, top, rise, ohy)
        roof_sheets(b, -W / 2 - ohx, W / 2 + ohx, D, top, rise, ohy, sides=(1,), xr=(-W, 0.8), cap=False,
                    fascia=False)
        roof_sheets(b, -W / 2 - ohx, W / 2 + ohx, D, top, rise, ohy, sides=(-1,), xr=(-W, -1.4), cap=False,
                    fascia=False, slope_frac=0.6)
        # estrutura das varandas
        for x in (-W / 2 - 0.05, -1.6, 1.6, W / 2 + 0.05):
            b.box((0.12, 0.12, z2 - fz), (x, porch_y0 + 0.15, (fz + z2) / 2), "Madeira_Media")
        leanto(b, 1.6, W / 2 + 0.3, -D / 2 - 0.05, fz + 2.5, 1.45, fz + 2.15, sg=-1)
        leanto(b, -W / 2 - 0.3, -1.6, -D / 2 - 0.05, fz + 2.5, 1.45, fz + 2.15, sg=-1, sheets=False)
        ladder(b, (-W / 2 - 1.0, 1.0, 0), (-W / 2 - 0.12, 1.0, z2 + 0.8))
        barrel(b, W / 2 + 0.6, porch_y0 + 0.4, "Zinco_Ferrugem")
        barrel(b, W / 2 + 1.0, -1.0, "Barril", tipped=True)
        crate(b, -W / 2 - 0.6, porch_y0 + 0.3, 0.5, r=0.3)
        crate(b, -W / 2 - 0.8, porch_y0 - 0.3, 0.45, r=-0.2)
        plank_pile(b, W / 2 + 1.2, D / 2 - 0.6, math.pi / 2, 6, 2.2)
        leaning_sheet(b, -W / 2 - 0.25, -0.8, -math.pi / 2, "Zinco_Ferrugem", tilt=1.3)
        scatter(b, W + 3, D + 3, 6, 6, keep_out=(W / 2 + 0.4, D / 2 + 1.6))
        return b.finish(col, loc)

    # etapa 3 completa
    concrete_pillars(b, W, D, top + 0.05)
    for k, w in walls.items():
        clad(b, w, fz - 0.12, z2 - 0.05, o1[k], off=0.07)
        gt = gable_top(w, D, top, rise) if k in ("dir", "esq") else None
        clad(b, w, z2 + 0.08, top, o2[k], top=gt, off=0.07, weights=(2, 3, 2, 3))
        for o in o1[k] + o2[k]:
            if o[2] <= fz + 0.01 or abs(o[2] - z2) < 0.01:
                door(b, w, o)
            else:
                window(b, w, o, shutter=(k == "esq" and o[2] > z2))
    wall_sheet(b, walls["dir"], 1.2, z2 + 1.0, 1.6, 1.6, "Zinco_Ferrugem")
    wall_sheet(b, walls["dir"], 5.3, fz + 0.8, 1.1, 1.3, "Zinco")
    wall_sheet(b, walls["esq"], 5.4, fz + 0.9, 1.0, 1.4, "Ferrugem_Escura")
    wall_sheet(b, walls["fundo"], 3.9, z2 + 1.2, 1.3, 1.2, "Zinco")
    rafters(b, -W / 2 - ohx, W / 2 + ohx, D, top, rise, ohy, spacing=1.3)
    roof_sheets(b, -W / 2 - ohx, W / 2 + ohx, D, top, rise, ohy)
    # chamine metalica
    a = math.atan(rise / (D / 2))
    cy = 1.0
    zr = top + rise - cy * math.tan(a)
    b.cyl((1.6, cy, zr + 0.6), 0.14, 1.4, "Zinco", 12)
    b.cyl((1.6, cy, zr + 1.35), 0.24, 0.1, "Metal_Escuro", 12, r2=0.05)
    b.box((0.6, 0.5, 0.25), (-2.2, D / 2 - 0.9, top + 0.6), "Zinco_Ferrugem", (a, 0, 0))  # remendo/claraboia
    # varandas
    for x in (-W / 2 - 0.05, -1.6, 1.6, W / 2 + 0.05):
        b.box((0.13, 0.13, z2 - fz), (x, porch_y0 + 0.15, (fz + z2) / 2), "Madeira_Media")
    leanto(b, 1.6, W / 2 + 0.3, -D / 2 - 0.05, fz + 2.5, 1.45, fz + 2.15, sg=-1)
    leanto(b, -W / 2 - 0.3, -1.6, -D / 2 - 0.05, fz + 2.5, 1.45, fz + 2.15, sg=-1)
    balcony(b, -1.75, 1.75, -D / 2 - 0.02, z2, depth=1.45)
    for x in (-W / 2 - 0.1, W / 2 + 0.1):
        b.box((0.07, 1.3, 0.07), (x, porch_y0 + 0.75, fz + 0.9), "Madeira_Velha")
    # sacos de areia, barris, caixas
    sandbags(b, -W / 2 - 0.6, -2.0, porch_y0 - 0.35, rows=3)
    sandbags(b, 1.0, W / 2 + 0.6, porch_y0 - 0.35, rows=2)
    sandbags(b, W / 2 + 0.45, W / 2 + 2.3, -0.5, rows=3, r=math.pi / 2)
    barrel(b, -W / 2 - 0.55, -0.2, "Barril")
    barrel(b, -W / 2 - 0.6, 0.45, "Zinco_Ferrugem")
    crate(b, W / 2 + 0.7, D / 2 - 0.4, 0.5, r=0.3)
    crate(b, -1.0, porch_y0 + 0.4, 0.45, z=fz, r=0.15)
    fence(b, [(-W / 2 - 1.0, D / 2 + 0.2), (-W / 2 - 1.0, 1.4)], h=0.9)
    scatter(b, W + 3.5, D + 3.5, 4, 6, keep_out=(W / 2 + 1.2, D / 2 + 2.2))
    return b.finish(col, loc)


# ============================================================ cena
def get_col(name, parent):
    c = bpy.data.collections.get(name)
    if not c:
        c = bpy.data.collections.new(name)
        parent.children.link(c)
    return c


def build_all(spacing_x=15.0, row_y=-17.0):
    setup_materials()
    root = get_col("Construcoes", bpy.context.scene.collection)
    cs = get_col("Casa_Simples", root)
    cf = get_col("Casa_Familias", root)
    out = []
    for st in range(4):
        out.append(simples(st, cs, (st * spacing_x, 0, 0)).name)
        out.append(familias(st, cf, (st * spacing_x, row_y, 0)).name)
    return out
