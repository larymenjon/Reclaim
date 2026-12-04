# Cenario pos-apocaliptico: arvores (vivas, secas, pinheiros), mudas e tocos, arbustos,
# pilhas de sucata e entulho, carros abandonados, postes, placas, cacambas e ruinas
# (casa de tijolo, sobrado, predio de concreto desabado, posto de gasolina).
# Cada peca vira UM objeto com origem no centro do chao, na colecao Ambiente/<grupo>.
# Rodar no Blender:
#   g = {}; exec(open(r".../gerar_ambiente.py", encoding="utf8").read(), g); g["build_ambiente"]()
#   g["exportar_ambiente"]()
import os, json
_HERE = r"F:\RECLAIM 2026\reclaim\Art\Blender\scripts"
exec(open(os.path.join(_HERE, "gerar_producao.py"), encoding="utf8").read(), globals())
exec(open(os.path.join(_HERE, "texturas_construcoes.py"), encoding="utf8").read(), globals())

ASSETS = r"F:\RECLAIM 2026\reclaim\Assets"
OUT = os.path.join(ASSETS, "Art", "Environment")

MAT_SPEC.update({
    "Folha_Verde":    ((0.045, 0.075, 0.022), 0.85, 0.0),
    "Folha_Escura":   ((0.022, 0.045, 0.018), 0.85, 0.0),
    "Folha_Seca":     ((0.11, 0.075, 0.025), 0.90, 0.0),
    "Folha_Pinheiro": ((0.018, 0.04, 0.022), 0.85, 0.0),
    "Casca_Cinza":    ((0.085, 0.08, 0.072), 1.00, 0.0),
    "Madeira_Corte":  ((0.30, 0.20, 0.11), 0.90, 0.0),
    "Asfalto":        ((0.045, 0.045, 0.045), 0.95, 0.0),
    "Borracha":       ((0.018, 0.018, 0.018), 0.90, 0.0),
    "Pintura_Azul":   ((0.035, 0.07, 0.13), 0.55, 0.3),
    "Pintura_Bege":   ((0.28, 0.24, 0.16), 0.60, 0.3),
    "Pintura_Verde":  ((0.05, 0.09, 0.055), 0.60, 0.3),
    "Pintura_Branca": ((0.40, 0.39, 0.36), 0.55, 0.3),
    "Fuligem":        ((0.018, 0.016, 0.014), 1.00, 0.1),
    "Reboco":         ((0.30, 0.27, 0.22), 0.95, 0.0),
    "Reboco_Azul":    ((0.11, 0.16, 0.19), 0.95, 0.0),
    "Telha_Ceramica": ((0.20, 0.07, 0.04), 0.90, 0.0),
    "Musgo":          ((0.035, 0.06, 0.018), 1.00, 0.0),
    "Lixo":           ((0.03, 0.03, 0.032), 0.60, 0.0),
    # cartoes com recorte (texturas proprias em Environment/Textures)
    "Folhagem_Verde":  ((0.05, 0.085, 0.025), 0.80, 0.0),
    "Folhagem_Escura": ((0.028, 0.055, 0.02), 0.80, 0.0),
    "Folhagem_Seca":   ((0.13, 0.085, 0.03), 0.85, 0.0),
    "Agulhas":         ((0.022, 0.048, 0.026), 0.80, 0.0),
    "Agulhas_Seco":    ((0.10, 0.06, 0.025), 0.85, 0.0),
    "Capim_Verde":     ((0.07, 0.085, 0.03), 0.90, 0.0),
    "Capim_Seco":      ((0.17, 0.13, 0.065), 0.90, 0.0),
})
RECORTE = {"Folhagem_Verde": "Folhas", "Folhagem_Escura": "Folhas", "Folhagem_Seca": "Folhas",
           "Agulhas": "Agulhas", "Agulhas_Seco": "Agulhas", "Capim_Verde": "Capim", "Capim_Seco": "Capim"}
MEDIAS_RECORTE = {}
FAMILIA.update({
    "Folha_Verde": "Grama", "Folha_Escura": "Grama", "Folha_Seca": "Grama", "Folha_Pinheiro": "Grama",
    "Musgo": "Grama", "Casca_Cinza": "Casca", "Madeira_Corte": "Madeira",
    "Asfalto": "Concreto", "Borracha": "Concreto", "Fuligem": "Concreto", "Reboco": "Concreto",
    "Reboco_Azul": "Concreto", "Lixo": "Tecido",
    "Pintura_Azul": "Metal", "Pintura_Bege": "Metal", "Pintura_Verde": "Metal", "Pintura_Branca": "Metal",
    "Telha_Ceramica": "Tijolo",
})


# ------------------------------------------------------------ utilitarios
def smooth_last(b, verts):
    for f in {f for v in verts for f in v.link_faces}:
        f.smooth = True


def limb(b, p1, p2, r1, r2, m, segs=7):
    p1, p2 = V(p1), V(p2)
    d = p2 - p1
    if d.length < 1e-4:
        return
    q = V((0, 0, 1)).rotation_difference(d)
    Mx = T((p1 + p2) / 2) @ q.to_matrix().to_4x4()
    res = bmesh.ops.create_cone(b.bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r1, radius2=r2,
                                depth=d.length * 1.04, matrix=Mx)
    b._assign(res['verts'], m)
    smooth_last(b, res['verts'])


def sblob(b, loc, size, m, rz=0.0, jitter=0.18, subd=2):
    rng = b.rng
    Mx = T(loc) @ rotz(rz) @ Matrix.Diagonal((size[0], size[1], size[2], 1))
    res = bmesh.ops.create_icosphere(b.bm, subdivisions=subd, radius=0.5, matrix=Mx)
    for v in res['verts']:
        v.co += V((rng.uniform(-1, 1) * size[0], rng.uniform(-1, 1) * size[1], rng.uniform(-1, 1) * size[2])) * jitter
    b._assign(res['verts'], m)
    smooth_last(b, res['verts'])


FOLHAGEM = {"Folha_Verde": "Folhagem_Verde", "Folha_Escura": "Folhagem_Escura", "Folha_Seca": "Folhagem_Seca"}
CAPIM = {"Grama": "Capim_Verde", "Folha_Seca": "Capim_Seco", "Musgo": "Capim_Verde"}


def card(b, c, normal, up, w, h, m, base=False):
    """cartao de folhagem (textura com recorte), dupla face. base=True: c e o meio da borda de baixo"""
    n = V(normal).normalized()
    u = V(up) - n * V(up).dot(n)
    if u.length < 1e-4:
        u = n.orthogonal()
    u.normalize()
    r = u.cross(n)
    c = V(c) + (u * (h / 2) if base else V((0, 0, 0)))
    pts = [c - r * w / 2 - u * h / 2, c + r * w / 2 - u * h / 2, c + r * w / 2 + u * h / 2, c - r * w / 2 + u * h / 2]
    uvs = [(0, 0), (1, 0), (1, 1), (0, 1)]
    uvl = b.bm.loops.layers.uv.get("UVMap") or b.bm.loops.layers.uv.new("UVMap")
    mi = b.mi(m)
    for order in ((0, 1, 2, 3), (0, 3, 2, 1)):
        vs = [b.bm.verts.new(pts[i]) for i in order]
        f = b.bm.faces.new(vs)
        f.material_index = mi
        f.smooth = True
        for lp, i in zip(f.loops, order):
            lp[uvl].uv = uvs[i]


def leafy(b, c, rad, m, n=6, flat=0.75, axis=(0, 0, 0)):
    """copa: cachos de cartoes de folhas virados para fora do centro da arvore"""
    rng = b.rng
    m = FOLHAGEM.get(m, m)
    c = V(c)
    ax = V(axis)
    for _ in range(n * 5):
        o = V((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-0.6, 0.8))) * rad * 0.6
        p = c + o
        out = p - V((ax.x, ax.y, p.z - 1.0))  # para fora do tronco e um pouco para cima
        nrm = (out.normalized() * 0.6 + V((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-0.2, 1))) * 0.7)
        s = rad * rng.uniform(1.0, 1.5)
        card(b, p, nrm, V((rng.uniform(-0.5, 0.5), rng.uniform(-0.5, 0.5), 1)), s, s, m)


def branch(b, p, d, L, r, depth, m, tips, gnarl=0.35, segs=3, droop=0.0):
    rng = b.rng
    cur, dv, rr = V(p), V(d).normalized(), r
    for _ in range(segs):
        dv = (dv + V((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-0.4, 0.6) - droop)) * gnarl).normalized()
        nxt = cur + dv * (L / segs)
        r2 = max(rr * 0.8, 0.012)
        limb(b, cur, nxt, rr, r2, m, 7 if rr > 0.08 else 5)
        cur, rr = nxt, r2
    tips.append((cur, dv, depth))
    if depth <= 0:
        return
    k = rng.randint(2, 3)
    perp = dv.orthogonal().normalized()
    base = rng.uniform(0, 2 * math.pi)
    for j in range(k):
        ang = rng.uniform(0.45, 0.95)
        side = Matrix.Rotation(base + j * 2 * math.pi / k + rng.uniform(-0.4, 0.4), 3, dv) @ perp
        cd = (dv * math.cos(ang) + side * math.sin(ang)).normalized()
        branch(b, cur, cd, L * rng.uniform(0.55, 0.75), rr * 0.72, depth - 1, m, tips, gnarl, segs, droop)


def roots(b, r, m, n=5):
    rng = b.rng
    for i in range(n):
        a = 2 * math.pi * i / n + rng.uniform(-0.3, 0.3)
        L = r * rng.uniform(2.2, 3.4)
        limb(b, (0, 0, r * 1.4), (math.cos(a) * L, math.sin(a) * L, -0.08), r * 0.55, r * 0.12, m, 6)


def grass(b, x, y, n=1, h=(0.35, 0.8), m="Grama", z=0.0):
    """touceira de capim: 3 cartoes cruzados"""
    rng = b.rng
    m = CAPIM.get(m, m)
    for _ in range(n):
        cx, cy = x + rng.uniform(-0.3, 0.3), y + rng.uniform(-0.3, 0.3)
        hh = rng.uniform(*h)
        a0 = rng.uniform(0, math.pi)
        for k in range(3):
            a = a0 + k * math.pi / 3
            card(b, (cx, cy, z - 0.03), (math.cos(a), math.sin(a), 0), (rng.uniform(-0.15, 0.15), 0, 1),
                 hh * rng.uniform(1.2, 1.7), hh, m, base=True)


def weeds(b, x0, x1, y0, y1, n, m=("Grama", "Folha_Seca", "Grama")):
    rng = b.rng
    for _ in range(n):
        grass(b, rng.uniform(x0, x1), rng.uniform(y0, y1), 1, m=rng.choice(m))


def ivy(b, p0, p1, z0, z1, n, off):
    """hera subindo na parede: manchas achatadas de folhagem"""
    rng = b.rng
    p0, p1 = V((p0[0], p0[1], 0)), V((p1[0], p1[1], 0))
    d = p1 - p0
    ang = math.atan2(d.y, d.x)
    nrm = V((-math.sin(ang), math.cos(ang), 0))
    for _ in range(n):
        u = rng.random()
        z = rng.uniform(z0, z1) * (1 - 0.5 * rng.random())
        c = p0 + d * u + nrm * off
        s = rng.uniform(0.35, 0.8)
        sblob(b, (c.x, c.y, z), (s, s * 0.35, s * 1.2), rng.choice(["Folha_Escura", "Musgo", "Folha_Verde"]),
              ang, 0.2, 1)


def chunk(b, x, y, z, s, m):
    rng = b.rng
    b.box((s * rng.uniform(0.6, 1.4), s * rng.uniform(0.6, 1.2), s * rng.uniform(0.3, 0.8)), (x, y, z), m,
          (rng.uniform(-0.6, 0.6), rng.uniform(-0.6, 0.6), rng.uniform(0, 6)))


def rubble(b, x, y, rad, n, hmax=0.8, mats=("Concreto", "Concreto_Escuro", "Tijolo", "Reboco")):
    rng = b.rng
    for _ in range(n):
        a = rng.uniform(0, 2 * math.pi)
        d = rad * math.sqrt(rng.random())
        px, py = x + math.cos(a) * d, y + math.sin(a) * d
        pz = hmax * (1 - d / rad) * rng.uniform(0.3, 1.0)
        m = rng.choice(mats)
        if m == "Tijolo" and rng.random() < 0.6:
            b.box((0.22, 0.1, 0.06), (px, py, pz), m, (rng.uniform(-0.8, 0.8), rng.uniform(-0.8, 0.8), rng.uniform(0, 6)))
        else:
            chunk(b, px, py, pz, rng.uniform(0.15, 0.55), m)
    for _ in range(max(1, n // 12)):
        a = rng.uniform(0, 6)
        d = rad * rng.uniform(0, 0.6)
        p = V((x + math.cos(a) * d, y + math.sin(a) * d, hmax * 0.4))
        limb(b, p, p + V((rng.uniform(-0.4, 0.4), rng.uniform(-0.4, 0.4), rng.uniform(0.3, 0.9))), 0.012, 0.01,
             "Ferrugem_Escura", 4)


def ruin_wall(b, p0, p1, h, t, openings=(), m="Tijolo", plaster=None, collapse=0.6, strip=0.22, z0=0.0,
              ivy_n=0):
    """parede quebrada: faixas verticais com altura irregular e um rombo maior.
    openings: (u0, u1, z_baixo, z_cima) em metros ao longo da parede"""
    rng = b.rng
    p0, p1 = V((p0[0], p0[1], 0)), V((p1[0], p1[1], 0))
    d = p1 - p0
    L = d.length
    u_ = d.normalized()
    ang = math.atan2(d.y, d.x)
    nrm = V((-u_.y, u_.x, 0))
    n = max(1, int(L / strip))
    c = rng.uniform(0.15, 0.85) * L
    w = rng.uniform(0.15, 0.4) * L
    walk = 0.0
    for i in range(n):
        x = (i + 0.5) * L / n
        # quebra irregular: passeio aleatorio suave + rombo maior em volta de c
        walk = 0.75 * walk + rng.gauss(0, 0.16)
        hh = h * (1 - collapse * math.exp(-((x - c) / w) ** 2)) - abs(walk) - rng.uniform(0, 0.08)
        if rng.random() < 0.05:
            hh *= rng.uniform(0.5, 0.85)
        hh = max(hh, 0.15)
        spans = [(0.0, hh)]
        for (o0, o1, zb, zt) in openings:
            if o0 <= x <= o1:
                spans = [(0.0, min(zb, hh))]
                if hh > zt:
                    spans.append((zt, hh))
        pos = p0 + u_ * x
        for (a, bz) in spans:
            if bz - a < 0.05:
                continue
            b.box((L / n + 0.01, t, bz - a), (pos.x, pos.y, z0 + (a + bz) / 2), m, (0, 0, ang))
            if plaster and rng.random() < 0.75:
                top = a + (bz - a) * rng.uniform(0.55, 1.0)
                b.box((L / n + 0.012, 0.025, top - a), (pos.x + nrm.x * (t / 2 + 0.012), pos.y + nrm.y * (t / 2 + 0.012),
                                                       z0 + (a + top) / 2), plaster, (0, 0, ang))
    if ivy_n:
        ivy(b, p0, p1, z0 + 0.2, z0 + h * 0.8, ivy_n, t / 2 + 0.1)


def wheel(b, p, r=0.33, w=0.22, flat=True, rim="Aco", tire=True):
    x, y, z = p
    if tire:
        b.cyl((x, y, z), r, w, "Borracha", 14, rot=(math.pi / 2, 0, 0))
    b.cyl((x, y, z), r * 0.6, w + 0.02, rim, 10, rot=(math.pi / 2, 0, 0))


def tapered(b, size, loc, m, top=(1.0, 1.0), shift=(0.0, 0.0), rot=(0, 0, 0)):
    """caixa com a face de cima encolhida/deslocada (cabine, capo)"""
    Mx = T(loc) @ Euler(rot).to_matrix().to_4x4()
    res = bmesh.ops.create_cube(b.bm, size=1.0)
    for v in res['verts']:
        x, y, z = v.co
        if z > 0:
            x, y = x * top[0] + shift[0], y * top[1] + shift[1]
        v.co = Mx @ V((x * size[0], y * size[1], z * size[2]))
    b._assign(res['verts'], m)


# ------------------------------------------------------------ arvores
def arvore_folhosa(name, seed, dry=0.0, H=4.0):
    b = B(name, seed)
    rng = b.rng
    bark = "Casca"
    roots(b, 0.3, bark)
    tips = []
    trunk_top = V((rng.uniform(-0.3, 0.3), rng.uniform(-0.3, 0.3), H))
    limb(b, (0, 0, -0.2), (0, 0, H * 0.5), 0.36, 0.3, bark, 9)
    limb(b, (0, 0, H * 0.5), trunk_top, 0.3, 0.24, bark, 9)
    k = rng.randint(3, 4)
    for j in range(k):
        a = j * 2 * math.pi / k + rng.uniform(-0.4, 0.4)
        d = V((math.cos(a) * 0.7, math.sin(a) * 0.7, 1.0))
        branch(b, trunk_top, d, rng.uniform(2.6, 3.4), 0.2, 2, bark, tips, 0.3)
    for (p, dv, depth) in tips:
        if depth == 0:
            leaf = "Folha_Seca" if rng.random() < dry else rng.choice(["Folha_Verde", "Folha_Verde", "Folha_Escura"])
            if rng.random() < 0.85 * (1 - dry * 0.6):
                leafy(b, p + V((0, 0, 0.3)), rng.uniform(1.2, 1.8), leaf, rng.randint(2, 4))
    return b


def arvore_morta(name, seed, H=3.5, broken=True):
    b = B(name, seed)
    rng = b.rng
    bark = "Casca_Cinza"
    roots(b, 0.26, bark)
    tips = []
    limb(b, (0, 0, -0.2), (0, 0, H), 0.3, 0.2, bark, 8)
    if broken:
        limb(b, (0, 0, H), (0.15, 0.05, H + 1.6), 0.2, 0.12, bark, 8)
        top = V((0.15, 0.05, H + 1.6))
        # tronco partido: lascas
        for i in range(5):
            a = i * 1.25
            limb(b, top, top + V((math.cos(a) * 0.08, math.sin(a) * 0.08, rng.uniform(0.15, 0.5))), 0.06, 0.005,
                 "Madeira_Velha", 4)
    for j in range(rng.randint(3, 5)):
        a = rng.uniform(0, 2 * math.pi)
        z = rng.uniform(H * 0.55, H + 1.2)
        branch(b, (0, 0, z), (math.cos(a), math.sin(a), rng.uniform(0.3, 1.0)), rng.uniform(1.6, 2.8), 0.12,
               2, bark, tips, 0.45, droop=0.15)
    return b


def pinheiro(name, seed, H=10.0):
    b = B(name, seed)
    rng = b.rng
    roots(b, 0.24, "Casca", 4)
    limb(b, (0, 0, -0.2), (0, 0, H), 0.3, 0.04, "Casca", 8)
    # miolo escuro fino para a copa nao ficar transparente de longe
    Mx = T((0, 0, H * 0.62))
    res = bmesh.ops.create_cone(b.bm, cap_ends=True, cap_tris=False, segments=8, radius1=1.0, radius2=0.05,
                                depth=H * 0.72, matrix=Mx)
    b._assign(res['verts'], "Folha_Pinheiro")
    smooth_last(b, res['verts'])
    tiers = rng.randint(10, 13)
    for i in range(tiers):
        t = i / (tiers - 1)
        z = H * (0.25 + 0.72 * t)
        r = 2.4 * (1 - t) ** 0.85 + 0.3
        k = max(4, int(8 - t * 3))
        a0 = rng.uniform(0, 6)
        dead = rng.random() < 0.08
        for j in range(k):
            a = a0 + j * 2 * math.pi / k + rng.uniform(-0.3, 0.3)
            d = V((math.cos(a), math.sin(a), 0))
            tip = V((0, 0, z)) + d * r + V((0, 0, -r * rng.uniform(0.15, 0.35)))
            limb(b, (0, 0, z), tip, 0.05, 0.015, "Casca", 4)
            if dead:
                continue
            for s in (0.35, 0.65, 0.92):
                p = V((0, 0, z)).lerp(tip, s)
                w = r * rng.uniform(0.55, 0.8)
                card(b, p, V((rng.uniform(-0.3, 0.3), rng.uniform(-0.3, 0.3), 1)) + d * 0.4,
                     d + V((0, 0, -0.2)), w, w * 1.15, "Agulhas_Seco" if rng.random() < 0.06 else "Agulhas")
    card(b, (0, 0, H + 0.1), (1, 0.3, 0), (0, 0, 1), 0.7, 1.2, "Agulhas")
    card(b, (0, 0, H + 0.1), (-0.3, 1, 0), (0, 0, 1), 0.7, 1.2, "Agulhas")
    return b


def muda(name, seed):
    b = B(name, seed)
    rng = b.rng
    limb(b, (0, 0, -0.05), (0.05, 0, 1.3), 0.05, 0.02, "Casca", 6)
    for _ in range(3):
        leafy(b, (rng.uniform(-0.25, 0.25), rng.uniform(-0.25, 0.25), rng.uniform(1.0, 1.5)), 0.35, "Folha_Verde", 2)
    b.ground(0.7, 0.7, 20, 0.15)
    return b


def toco(name, seed, r=0.34):
    b = B(name, seed)
    rng = b.rng
    roots(b, r * 0.8, "Casca", 5)
    h = rng.uniform(0.4, 0.6)
    b.cyl((0, 0, h / 2 - 0.1), r, h + 0.2, "Casca", 12)
    b.cyl((0, 0, h + 0.01), r * 0.9, 0.04, "Madeira_Corte", 12)
    for i in range(4):
        a = rng.uniform(0, 6)
        b.box((0.06, 0.03, rng.uniform(0.08, 0.2)), (math.cos(a) * r * 0.6, math.sin(a) * r * 0.6, h + 0.05),
              "Madeira_Corte", (rng.uniform(-0.3, 0.3), 0, a))
    return b


def arbusto(name, seed, seco=False):
    b = B(name, seed)
    rng = b.rng
    for _ in range(rng.randint(3, 5)):
        s = rng.uniform(0.6, 1.0)
        m = "Folha_Seca" if seco and rng.random() < 0.7 else rng.choice(["Folha_Verde", "Folha_Escura"])
        leafy(b, (rng.uniform(-0.6, 0.6), rng.uniform(-0.6, 0.6), s * 0.55), s, m, 2)
    for _ in range(4):
        a = rng.uniform(0, 6)
        limb(b, (0, 0, 0), (math.cos(a) * 0.9, math.sin(a) * 0.9, rng.uniform(0.6, 1.2)), 0.03, 0.01, "Casca_Cinza", 4)
    weeds(b, -1, 1, -1, 1, 4)
    return b


def capim(name, seed):
    b = B(name, seed)
    weeds(b, -0.8, 0.8, -0.8, 0.8, 9, ("Grama", "Folha_Seca", "Folha_Seca", "Grama"))
    return b


# ------------------------------------------------------------ sucata e entulho
def sucata_metal(name, seed):
    b = B(name, seed)
    b.ground(3.6, 3.2, 40, 0.3)
    scrap_pile(b, 0, 0, 1.5, 70, 0.0, 1.1)
    leaning_sheet(b, 1.1, -0.5, 0.8, "Zinco_Ferrugem", 1.0, 1.7, 1.1)
    tire_stack(b, -1.3, 0.8, 2)
    weeds(b, -1.8, 1.8, -1.6, 1.6, 6)
    return b


def sucata_carro(name, seed):
    b = B(name, seed)
    rng = b.rng
    b.ground(3.8, 3.4, 40, 0.3)
    # bloco do motor, portas e rodas soltas
    b.box((0.7, 0.55, 0.5), (0.1, 0.2, 0.25), "Ferrugem_Escura", (0, 0, 0.3))
    for i in range(3):
        limb(b, (0.1 + i * 0.15, 0.2, 0.5), (0.1 + i * 0.15, 0.25, 0.75), 0.05, 0.05, "Aco", 6)
    for i in range(3):
        p = (rng.uniform(-1.2, 1.2), rng.uniform(-1.0, 1.0), 0.35 + i * 0.05)
        tapered(b, (1.1, 0.06, 0.8), p, rng.choice(["Pintura_Azul", "Pintura_Bege", "Zinco_Ferrugem"]),
                rot=(rng.uniform(1.2, 1.5), 0, rng.uniform(0, 6)))
    for i in range(4):
        wheel(b, (rng.uniform(-1.3, 1.3), rng.uniform(-1.2, 1.2), 0.12 + i * 0.03), 0.33, 0.22,
              rim=rng.choice(["Aco", "Ferrugem_Escura"]))
    b.cyl((-0.9, -0.4, 0.06), 0.05, 1.6, "Ferrugem_Escura", 6, rot=(math.pi / 2, 0, 0.4))
    scrap_pile(b, 0.4, -0.6, 1.0, 30, 0.0, 0.6)
    weeds(b, -1.8, 1.8, -1.6, 1.6, 6)
    return b


def sucata_eletro(name, seed):
    b = B(name, seed)
    rng = b.rng
    b.ground(3.6, 3.4, 40, 0.3)
    # geladeira deitada, maquina de lavar, fogao
    b.box((0.7, 1.7, 0.7), (-0.6, 0.2, 0.35), "Pintura_Branca", (0, 0, 0.2))
    b.box((0.05, 1.5, 0.6), (-0.97, 0.13, 0.4), "Zinco_Ferrugem", (0, 0, 0.2))
    b.box((0.62, 0.6, 0.85), (0.7, 0.7, 0.42), "Pintura_Branca", (0.05, 0, 0.6))
    b.cyl((0.7, 0.39, 0.5), 0.2, 0.04, "Vidro", 14, rot=(math.pi / 2, 0, 0.6))
    b.box((0.6, 0.6, 0.85), (0.7, -0.6, 0.42), "Metal_Escuro", (0, 0.2, -0.3))
    barrels(b, [(-0.2, -1.1, True), (1.4, -0.1)], ("Zinco_Ferrugem", "Ferrugem_Escura", "Barril"))
    leaning_sheet(b, 0.1, 1.3, 0.1, "Zinco", 1.0, 1.6, 1.15)
    scrap_pile(b, 0.0, -0.1, 1.1, 35, 0.0, 0.6)
    weeds(b, -1.8, 1.8, -1.6, 1.6, 6)
    return b


def entulho(name, seed, rad=1.7):
    b = B(name, seed)
    rng = b.rng
    b.ground(rad * 2.2, rad * 2.0, 40, 0.3)
    rubble(b, 0, 0, rad, 80, 1.0)
    # pedaco de laje com ferragem
    b.box((1.6, 1.1, 0.14), (0.3, 0.2, 0.5), "Concreto", (0.35, 0.2, 0.7))
    for i in range(5):
        p = V((0.3 + rng.uniform(-0.6, 0.6), 0.2 + rng.uniform(-0.4, 0.4), 0.55))
        limb(b, p, p + V((rng.uniform(-0.3, 0.3), rng.uniform(-0.3, 0.3), rng.uniform(0.3, 0.7))), 0.012, 0.01,
             "Ferrugem_Escura", 4)
    weeds(b, -rad, rad, -rad, rad, 7)
    return b


# ------------------------------------------------------------ props
def carro(name, seed, paint="Pintura_Azul", queimado=False, picape=False):
    b = B(name, seed)
    rng = b.rng
    body = "Fuligem" if queimado else paint
    trim = "Ferrugem_Escura" if queimado else "Aco"
    L, W = (5.0, 1.85) if picape else (4.4, 1.75)
    zb = 0.32 if queimado else 0.36   # pneus murchos: carro mais baixo
    # assoalho e saias
    b.box((L, W, 0.5), (0, 0, zb + 0.25), body)
    # capo e porta-malas inclinados
    tapered(b, (1.2, W - 0.04, 0.16), (L / 2 - 0.62, 0, zb + 0.58), body, top=(0.92, 0.96), shift=(-0.03, 0))
    if not picape:
        tapered(b, (0.9, W - 0.04, 0.16), (-L / 2 + 0.47, 0, zb + 0.58), body, top=(0.9, 0.96), shift=(0.03, 0))
    # cabine: vidros escuros e colunas
    cab_L = 1.7 if picape else 2.3
    cx = 0.55 if picape else -0.1
    glass = "Fuligem" if queimado else "Vidro"
    tapered(b, (cab_L, W - 0.12, 0.55), (cx, 0, zb + 0.78), glass, top=(0.72, 0.86), shift=(-0.07, 0))
    b.box((cab_L * 0.72, (W - 0.12) * 0.86, 0.05), (cx - 0.07 * cab_L, 0, zb + 1.07), body)
    for sx in (-0.5, 0.5):
        for sy in (-1, 1):
            p0 = V((cx + sx * cab_L, sy * (W - 0.12) / 2, zb + 0.5))
            p1 = V((cx - 0.07 * cab_L + sx * cab_L * 0.72, sy * (W - 0.12) * 0.43, zb + 1.06))
            b.beam(p0, p1, 0.07, 0.07, body)
    if picape:
        # cacamba aberta
        x0, x1 = -L / 2 + 0.05, cx - cab_L / 2 - 0.05
        for sy in (-1, 1):
            b.box((x1 - x0, 0.06, 0.45), ((x0 + x1) / 2, sy * (W / 2 - 0.03), zb + 0.72), body)
        b.box((0.06, W, 0.45), (x0, 0, zb + 0.72), body)
        scrap_pile(b, (x0 + x1) / 2, 0, 0.6, 10, zb + 0.5, 0.3)
    # para-choques, farois
    for sx in (-1, 1):
        b.box((0.12, W + 0.04, 0.16), (sx * (L / 2 + 0.03), 0, zb + 0.3), trim)
        for sy in (-1, 1):
            b.box((0.04, 0.3, 0.12), (sx * (L / 2 + 0.005), sy * (W / 2 - 0.25), zb + 0.5),
                  "Fuligem" if queimado else ("Pintura_Branca" if sx > 0 else "Tinta_Vermelha"))
    # rodas (queimado: so aro)
    for sx in (-1, 1):
        for sy in (-1, 1):
            wheel(b, (sx * (L / 2 - 0.85), sy * (W / 2 - 0.08), 0.27 if not queimado else 0.22), 0.33, 0.22,
                  rim=trim, tire=not queimado)
    # manchas de ferrugem e amassados
    if not queimado:
        for _ in range(6):
            sy = rng.choice((-1, 1))
            b.box((rng.uniform(0.2, 0.6), 0.012, rng.uniform(0.1, 0.25)),
                  (rng.uniform(-L / 2 + 0.3, L / 2 - 0.3), sy * (W / 2 + 0.004), zb + rng.uniform(0.15, 0.4)),
                  "Zinco_Ferrugem")
        for _ in range(3):
            b.box((rng.uniform(0.3, 0.7), rng.uniform(0.3, 0.7), 0.012),
                  (rng.uniform(-L / 2 + 0.4, L / 2 - 0.4), rng.uniform(-0.5, 0.5), zb + 0.505), "Zinco_Ferrugem")
    # folhas e mato em volta
    weeds(b, -L / 2 - 0.4, L / 2 + 0.4, -W / 2 - 0.4, W / 2 + 0.4, 8)
    if rng.random() < 0.6:
        sblob(b, (rng.uniform(-1, 1), W / 2 + 0.25, 0.35), (0.9, 0.6, 0.7), "Folha_Escura", 0, 0.25)
    return b


def poste(name, seed, lean=0.0, caido=False):
    b = B(name, seed)
    rng = b.rng
    H = 8.0
    if caido:
        M = T((-H / 2, 0, 0.16)) @ Matrix.Rotation(math.radians(88), 4, "Y")
    else:
        M = Matrix.Rotation(lean, 4, "Y")

    def P(x, y, z):
        return M @ V((x, y, z))
    limb(b, P(0, 0, -0.3), P(0, 0, H), 0.15, 0.12, "Madeira_Velha", 8)
    b.boxM((0.12, 2.0, 0.12), M @ T((0, 0, H - 0.5)), "Madeira_Velha")
    for y in (-0.85, -0.3, 0.3, 0.85):
        p = P(0, y, H - 0.35)
        b.cyl(tuple(p), 0.05, 0.14, "Vidro", 8)
    # transformador
    b.boxM((0.4, 0.4, 0.6), M @ T((0.3, 0, H - 1.6)), "Metal_Escuro")
    # fios pendurados soltos
    for y in (-0.85, 0.85):
        p = P(0, y, H - 0.35)
        q = V((p.x + rng.uniform(-1.5, 1.5), p.y + rng.uniform(1.0, 2.0) * (1 if y > 0 else -1), 0.02))
        mid = (p + q) / 2 + V((0, 0, 0.0 if caido else -0.6))
        limb(b, p, mid, 0.015, 0.015, "Borracha", 4)
        limb(b, mid, q, 0.015, 0.015, "Borracha", 4)
    if caido:
        rubble(b, -H / 2 + 0.2, 0, 0.8, 12, 0.3)
    weeds(b, -1, 1, -1, 1, 3)
    return b


def placa(name, seed, tipo="pare"):
    b = B(name, seed)
    rng = b.rng
    bend = rng.uniform(0.1, 0.3)
    p0, p1 = V((0, 0, -0.2)), V((0, 0, 1.4))
    p2 = p1 + V((math.sin(bend), 0, math.cos(bend))) * 1.2
    limb(b, p0, p1, 0.035, 0.035, "Aco", 8)
    limb(b, p1, p2, 0.035, 0.035, "Aco", 8)
    Mx = T(p2 + V((0, -0.04, 0.3))) @ Matrix.Rotation(bend, 4, 'Y') @ rotz(rng.uniform(-0.3, 0.3))
    if tipo == "pare":
        res = bmesh.ops.create_cone(b.bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.38, radius2=0.38,
                                    depth=0.03, matrix=Mx @ rotx(math.pi / 2) @ rotz(math.pi / 8))
        b._assign(res['verts'], "Tinta_Vermelha")
    else:
        b.boxM((1.4, 0.03, 0.7), Mx, "Pintura_Verde")
        b.boxM((1.2, 0.035, 0.08), Mx @ T((0, 0, 0.12)), "Pintura_Branca")
    b.boxM((0.4, 0.04, 0.2), Mx @ T((0.1, 0, -0.1)), "Zinco_Ferrugem")
    weeds(b, -0.5, 0.5, -0.5, 0.5, 3)
    return b


def barreira_concreto(name, seed, n=3):
    b = B(name, seed)
    rng = b.rng
    for i in range(n):
        x = (i - (n - 1) / 2) * 2.05
        r = rng.uniform(-0.15, 0.15)
        tapered(b, (2.0, 0.6, 0.85), (x, rng.uniform(-0.15, 0.15), 0.42), "Concreto", top=(1.0, 0.33),
                rot=(0, 0, r))
        b.box((1.0, 0.02, 0.1), (x, -0.25, 0.55), "Amarelo_Sinal", (0.35, 0, r))
    rubble(b, 0, 0.6, 0.8, 10, 0.2)
    weeds(b, -3, 3, -0.8, 0.8, 5)
    return b


def cacamba(name, seed):
    b = B(name, seed)
    rng = b.rng
    tapered(b, (2.0, 1.3, 1.1), (0, 0, 0.6), "Container_Azul", top=(1.08, 1.12))
    b.box((2.1, 1.4, 0.05), (0, -0.2, 1.3), "Zinco_Ferrugem", (0.45, 0, 0))
    for sx in (-0.8, 0.8):
        for sy in (-0.5, 0.5):
            b.cyl((sx, sy, 0.06), 0.06, 0.12, "Borracha", 8)
    for _ in range(7):
        sblob(b, (rng.uniform(-1.6, 1.6), rng.uniform(0.7, 1.4) * rng.choice((-1, 1)), 0.2), (0.45, 0.4, 0.38), "Lixo",
              rng.uniform(0, 6), 0.2, 1)
    weeds(b, -1.4, 1.4, -1.0, 1.0, 4)
    return b


def pneus(name, seed):
    b = B(name, seed)
    rng = b.rng
    for (x, y, n) in ((0, 0, 4), (0.7, 0.2, 2), (-0.6, 0.5, 3)):
        for i in range(n):
            b.cyl((x + rng.uniform(-0.04, 0.04), y, 0.08 + i * 0.17), 0.32, 0.17, "Borracha", 14)
    b.cyl((0.4, -0.7, 0.32), 0.32, 0.2, "Borracha", 14, rot=(math.pi / 2, 0.2, 0.5))
    weeds(b, -1, 1, -1, 1, 4)
    return b


def tambores(name, seed):
    b = B(name, seed)
    barrels(b, [(0, 0), (0.6, 0.1), (0.3, 0.6), (-0.6, -0.3, True)], ("Barril", "Zinco_Ferrugem", "Ferrugem_Escura",
                                                                     "Amarelo_Sinal"))
    weeds(b, -1, 1, -1, 1, 4)
    return b


def cerca_quebrada(name, seed):
    b = B(name, seed)
    rng = b.rng
    x = -3.0
    while x < 3.0:
        if rng.random() < 0.8:
            tilt = rng.uniform(-0.35, 0.35) if rng.random() < 0.4 else 0
            b.box((0.1, 0.1, 1.3), (x, 0, 0.5), "Madeira_Velha", (tilt, 0, 0))
        x += 1.2
    for z in (0.35, 0.8):
        x0 = -3.0
        while x0 < 2.9:
            x1 = min(3.0, x0 + rng.uniform(0.8, 2.4))
            if rng.random() < 0.7:
                b.box((x1 - x0, 0.03, 0.1), ((x0 + x1) / 2, 0.06, z + rng.uniform(-0.08, 0.05)), "Madeira_Velha",
                      (rng.uniform(-0.1, 0.1), 0, 0))
            x0 = x1 + rng.uniform(0, 0.8)
    for _ in range(3):
        b.box((rng.uniform(0.8, 1.6), 0.03, 0.1), (rng.uniform(-2.5, 2.5), rng.uniform(0.3, 0.8), 0.03),
              "Madeira_Velha", (0, 0, rng.uniform(-0.5, 0.5)))
    weeds(b, -3, 3, -0.6, 0.6, 8)
    return b


# ------------------------------------------------------------ ruinas
def ruina_casa(name, seed):
    b = B(name, seed)
    rng = b.rng
    W, D, H, t = 8.0, 6.0, 2.9, 0.22
    b.ground(W + 3, D + 3, 56, 0.5)
    b.box((W + 0.2, D + 0.2, 0.2), (0, 0, 0.06), "Concreto_Escuro")
    x0, x1, y0, y1 = -W / 2, W / 2, -D / 2, D / 2
    ruin_wall(b, (x0, y0), (x1, y0), H, t, [(1.0, 1.9, 0.2, 2.1), (4.6, 5.8, 0.9, 2.0)], plaster="Reboco",
              collapse=0.55, z0=0.15, ivy_n=6)
    ruin_wall(b, (x1, y0), (x1, y1), H, t, [(2.2, 3.4, 0.9, 2.0)], plaster="Reboco", collapse=0.3, z0=0.15, ivy_n=4)
    ruin_wall(b, (x1, y1), (x0, y1), H, t, [(1.5, 2.7, 0.9, 2.0), (5.0, 6.0, 0.9, 2.0)], plaster="Reboco",
              collapse=0.85, z0=0.15, ivy_n=5)
    ruin_wall(b, (x0, y1), (x0, y0), H, t, [], plaster="Reboco", collapse=0.4, z0=0.15, ivy_n=3)
    ruin_wall(b, (0.5, y0), (0.5, y1 - 2.2), H * 0.9, 0.15, [], m="Tijolo", collapse=0.5, z0=0.15)
    # chamine
    b.box((0.6, 0.6, H + 1.1), (x0 + 0.5, y1 - 0.5, (H + 1.1) / 2 + 0.15), "Tijolo")
    # vigas do telhado caidas e telhas
    for i in range(4):
        x = x0 + 1.5 + i * 1.7
        b.beam((x, y0 + 0.2, H * rng.uniform(0.6, 0.95)), (x + rng.uniform(-0.6, 0.6), y1 - rng.uniform(1.0, 3.0), 0.25),
               0.12, 0.16, "Madeira_Velha")
    for _ in range(30):
        b.box((0.42, 0.26, 0.03), (rng.uniform(x0, x1), rng.uniform(y0, y1), rng.uniform(0.2, 0.5)), "Telha_Ceramica",
              (rng.uniform(-0.5, 0.5), rng.uniform(-0.5, 0.5), rng.uniform(0, 6)))
    rubble(b, 1.8, 1.5, 1.6, 40, 0.9)
    rubble(b, x0 + 1.5, y0 - 0.6, 1.0, 15, 0.4)
    weeds(b, x0, x1, y0, y1, 18)
    weeds(b, x0 - 1.3, x1 + 1.3, y0 - 1.3, y1 + 1.3, 14)
    # arvore crescendo dentro
    tips = []
    limb(b, (-2.4, 1.2, 0.1), (-2.2, 1.0, 2.2), 0.13, 0.09, "Casca", 7)
    branch(b, (-2.2, 1.0, 2.2), (0.3, -0.2, 1), 1.6, 0.08, 1, "Casca", tips, 0.4)
    for (p, dv, d) in tips:
        if d == 0:
            leafy(b, p, 0.9, "Folha_Verde", 3)
    return b


def ruina_sobrado(name, seed):
    b = B(name, seed)
    rng = b.rng
    W, D, H, t = 7.0, 7.0, 2.8, 0.22
    b.ground(W + 3, D + 3, 56, 0.5)
    b.box((W + 0.2, D + 0.2, 0.2), (0, 0, 0.06), "Concreto_Escuro")
    x0, x1, y0, y1 = -W / 2, W / 2, -D / 2, D / 2
    # pilares e laje do 2o andar (metade desabada)
    for (x, y) in ((x0, y0), (x1, y0), (x1, y1), (x0, y1), (0, y0), (0, y1)):
        hh = 2 * H + 0.3 if x <= 0 else H + rng.uniform(0.3, 1.2)
        pillar(b, x, y, hh, 0.3, rebar=(x > 0), band=False, z0=0.15)
    for ix in range(5):
        for iy in range(5):
            x = x0 + (ix + 0.5) * W / 5
            y = y0 + (iy + 0.5) * D / 5
            if x > 0.3 and rng.random() < 0.85:
                continue
            if rng.random() < 0.1:
                continue
            b.box((W / 5 + 0.01, D / 5 + 0.01, 0.16), (x, y, H + 0.23 + rng.uniform(-0.04, 0.02)), "Concreto",
                  (rng.uniform(-0.03, 0.03), rng.uniform(-0.03, 0.03), 0))
    # laje pendurada
    b.box((3.2, D - 0.6, 0.16), (1.9, 0, H * 0.55), "Concreto", (0, math.radians(38), 0))
    ruin_wall(b, (x0, y0), (0, y0), 2 * H, t, [(1.0, 2.2, 0.2, 2.1), (1.0, 2.2, H + 0.9, H + 2.0)],
              plaster="Reboco_Azul", collapse=0.25, z0=0.15, ivy_n=6)
    ruin_wall(b, (0, y0), (x1, y0), H, t, [(1.2, 2.4, 0.9, 2.0)], plaster="Reboco_Azul", collapse=0.7, z0=0.15)
    ruin_wall(b, (x0, y1), (x0, y0), 2 * H, t, [(2.5, 3.6, H + 0.9, H + 2.0)], plaster="Reboco_Azul", collapse=0.35,
              z0=0.15, ivy_n=7)
    ruin_wall(b, (x1, y1), (x0, y1), H * 1.4, t, [(4.4, 5.6, 0.9, 2.0)], plaster="Reboco_Azul", collapse=0.8,
              z0=0.15, ivy_n=3)
    # escada para o nada
    for i in range(9):
        b.box((0.9, 0.3, 0.2), (x0 + 0.6, y0 + 1.5 + i * 0.28, 0.2 + i * 0.3), "Concreto_Escuro")
    rubble(b, 2.2, 0.5, 2.3, 70, 1.3)
    weeds(b, x0, x1, y0, y1, 16)
    weeds(b, x0 - 1.3, x1 + 1.3, y0 - 1.3, y1 + 1.3, 14)
    return b


def ruina_predio(name, seed):
    b = B(name, seed)
    rng = b.rng
    nx, ny, sx, sy, fh = 4, 3, 4.0, 4.5, 3.2
    W, D = (nx - 1) * sx, (ny - 1) * sy
    x0, y0 = -W / 2, -D / 2
    b.ground(W + 5, D + 5, 64, 0.6)
    b.box((W + 0.6, D + 0.6, 0.25), (0, 0, 0.08), "Concreto_Escuro")
    floors = 3
    # altura de cada pilar: lado direito desabou
    for i in range(nx):
        for j in range(ny):
            x, y = x0 + i * sx, y0 + j * sy
            if i == nx - 1:
                hh = rng.uniform(0.6, 2.2)
                rb = True
            elif i == nx - 2 and j == 0:
                hh = fh * 1 + rng.uniform(0.5, 1.5)
                rb = True
            else:
                hh = fh * floors + 0.2
                rb = rng.random() < 0.3
            pillar(b, x, y, hh, 0.42, rebar=rb, band=False, z0=0.2)
    # lajes em placas, com buracos e bordas quebradas
    tile = 1.33
    for f in range(1, floors + 1):
        z = f * fh + 0.2
        for ix in range(int(W / tile)):
            for iy in range(int(D / tile)):
                x = x0 + (ix + 0.5) * tile
                y = y0 + (iy + 0.5) * tile
                if x > x0 + 2 * sx + 0.2:
                    continue
                if x > x0 + sx + 0.2 and y < y0 + sy and f > 1:
                    continue
                if rng.random() < 0.06 + 0.05 * f:
                    continue
                b.box((tile + 0.01, tile + 0.01, 0.22), (x, y, z + rng.uniform(-0.03, 0.01)), "Concreto",
                      (rng.uniform(-0.02, 0.02), rng.uniform(-0.02, 0.02), 0))
    # lajes caidas umas sobre as outras (efeito panqueca)
    for k, (z, a) in enumerate(((0.6, 0.1), (1.2, -0.18), (1.9, 0.32))):
        b.box((sx - 0.2, D + 0.2, 0.22), (x0 + 2.5 * sx + rng.uniform(-0.3, 0.3), rng.uniform(-0.4, 0.4), z), "Concreto",
              (rng.uniform(-0.08, 0.08), a, rng.uniform(-0.1, 0.1)))
    b.box((sx, 3.0, 0.22), (x0 + 1.6 * sx, y0 + 1.6, fh * 1.1), "Concreto", (0.55, 0.15, 0))
    # paredes de vedacao, quebradas
    for f in range(floors):
        z0 = f * fh + 0.3
        for i in range(nx - 1):
            if i == nx - 2 and f > 0:
                continue
            for j in (0, ny - 1):
                y = y0 + j * sy
                if rng.random() < 0.25:
                    continue
                ruin_wall(b, (x0 + i * sx + 0.25, y), (x0 + (i + 1) * sx - 0.25, y), fh - 0.3, 0.2,
                          [(0.8, 2.6, 0.9, 2.3)], m=rng.choice(["Tijolo", "Reboco", "Tijolo"]),
                          plaster="Reboco" if rng.random() < 0.5 else None, collapse=rng.uniform(0.2, 0.9), z0=z0,
                          ivy_n=3 if f == 0 else 0)
        for j in range(ny - 1):
            if rng.random() < 0.35:
                continue
            ruin_wall(b, (x0, y0 + j * sy + 0.25), (x0, y0 + (j + 1) * sy - 0.25), fh - 0.3, 0.2, [(1.0, 2.8, 0.9, 2.3)],
                      m="Tijolo", plaster="Reboco", collapse=rng.uniform(0.2, 0.8), z0=z0, ivy_n=2)
    rubble(b, x0 + 2.6 * sx, 0, 4.0, 180, 1.6)
    rubble(b, x0 + 0.5 * sx, y0 - 1.0, 1.5, 25, 0.5)
    # vegetacao tomando conta
    weeds(b, x0 - 2, x0 + W + 2, y0 - 2, y0 + D + 2, 40)
    for _ in range(4):
        sblob(b, (rng.uniform(x0, x0 + W), rng.choice((y0 - 1.0, y0 + D + 1.0)), 0.4), (1.2, 0.9, 0.8),
              rng.choice(["Folha_Escura", "Folha_Verde"]), rng.uniform(0, 6), 0.25)
    for j in (y0 - 0.25, y0 + D + 0.25):
        ivy(b, (x0, j), (x0 + 2 * sx, j), 0.5, fh * 2.5, 12, 0.1)
    return b


def ruina_posto(name, seed):
    b = B(name, seed)
    rng = b.rng
    b.ground(18, 14, 64, 0.6)
    tiles(b, -7.5, 7.5, -5.5, 5.5, 0.08, 1.5, ("Asfalto", "Asfalto", "Concreto_Escuro"))
    # cobertura sobre 4 pilares, um entortado: a cobertura cede
    for (x, y, h) in ((-4, -2.5, 4.6), (4, -2.5, 4.6), (4, 2.5, 4.6), (-4, 2.5, 3.2)):
        lean = 0.18 if h < 4 else 0.0
        limb(b, (x, y, 0.1), (x + lean, y, h), 0.22, 0.2, "Pintura_Branca", 8)
    b.box((11, 7.5, 0.6), (0, 0, 4.6), "Pintura_Branca", (math.radians(-10), math.radians(-6), 0))
    b.box((11.1, 0.12, 0.3), (0, -3.72, 4.5), "Tinta_Vermelha", (math.radians(-10), math.radians(-6), 0))
    # bombas
    for x in (-1.8, 1.8):
        b.box((0.9, 0.55, 1.5), (x, 0, 0.85), rng.choice(["Tinta_Vermelha", "Pintura_Branca"]), (0, 0, rng.uniform(-0.1, 0.1)))
        b.box((1.2, 0.8, 0.12), (x, 0, 0.14), "Concreto")
        b.box((0.5, 0.57, 0.4), (x, 0, 1.2), "Vidro")
    b.box((0.9, 0.55, 1.5), (5.5, 1.0, 0.3), "Tinta_Vermelha", (math.radians(84), 0, 0.5))  # bomba derrubada
    # lojinha em ruinas
    sx0, sx1, sy0, sy1 = -7.0, -2.5, 4.2, 7.0
    ruin_wall(b, (sx0, sy0), (sx1, sy0), 3.0, 0.2, [(0.6, 3.6, 0.8, 2.6)], m="Reboco", collapse=0.3, z0=0.05, ivy_n=3)
    ruin_wall(b, (sx1, sy0), (sx1, sy1), 3.0, 0.2, [], m="Reboco", collapse=0.5, z0=0.05)
    ruin_wall(b, (sx1, sy1), (sx0, sy1), 3.0, 0.2, [], m="Reboco", collapse=0.6, z0=0.05, ivy_n=3)
    ruin_wall(b, (sx0, sy1), (sx0, sy0), 3.0, 0.2, [(0.8, 1.8, 0.1, 2.1)], m="Reboco", collapse=0.2, z0=0.05)
    rubble(b, -4.8, 5.6, 1.6, 30, 0.6, ("Reboco", "Concreto", "Vidro"))
    # totem com o preco, enferrujado
    b.box((0.3, 0.3, 6.0), (6.5, -5.0, 3.0), "Aco")
    b.box((1.8, 0.25, 2.2), (6.5, -5.0, 5.4), "Tinta_Vermelha", (0, math.radians(8), 0.2))
    b.box((1.5, 0.27, 0.5), (6.5, -5.0, 5.0), "Pintura_Branca", (0, math.radians(8), 0.2))
    # mato rompendo o asfalto
    weeds(b, -7.5, 7.5, -5.5, 5.5, 45, ("Grama", "Folha_Seca", "Grama", "Musgo"))
    for _ in range(5):
        sblob(b, (rng.uniform(-7, 7), rng.uniform(-5, 5), 0.3), (1.0, 0.8, 0.7), rng.choice(["Folha_Escura", "Folha_Verde"]),
              rng.uniform(0, 6), 0.25)
    for _ in range(14):
        a = rng.uniform(0, 6)
        x, y = rng.uniform(-7, 7), rng.uniform(-5, 5)
        b.box((rng.uniform(0.8, 2.5), 0.03, 0.012), (x, y, 0.13), "Fuligem", (0, 0, a))  # rachaduras
    return b


# ------------------------------------------------------------ texturas com recorte
TEX_AMB = os.path.join(OUT, "Textures")


def _pincel(val, alpha, cx, cy, ang, L, W, v, ponta=0.8):
    """folha/folha de capim: forma afinando nas pontas, nervura central mais escura"""
    n = val.shape[0]
    r = int(L) + 3
    x0, x1 = max(0, int(cx - r)), min(n, int(cx + r))
    y0, y1 = max(0, int(cy - r)), min(n, int(cy + r))
    if x0 >= x1 or y0 >= y1:
        return
    yy, xx = np.mgrid[y0:y1, x0:x1]
    X, Y = xx - cx, yy - cy
    c, s = math.cos(ang), math.sin(ang)
    u = X * c + Y * s
    w = -X * s + Y * c
    t = np.clip(u / L, 0, 1)
    hw = W * np.sin(np.pi * t) ** ponta
    m = (u >= 0) & (u <= L) & (np.abs(w) <= hw)
    k = np.abs(w) / np.maximum(hw, 1e-3)
    shade = v * (0.8 + 0.2 * (1 - k)) * (0.85 + 0.15 * t)
    shade = np.where(np.abs(w) < max(0.8, W * 0.08), shade * 0.7, shade)
    val[y0:y1, x0:x1] = np.where(m, shade, val[y0:y1, x0:x1])
    alpha[y0:y1, x0:x1] = np.where(m, 1.0, alpha[y0:y1, x0:x1])


def _linha(val, alpha, p0, p1, wd, v):
    n = val.shape[0]
    L = math.hypot(p1[0] - p0[0], p1[1] - p0[1])
    for i in range(int(L) + 1):
        t = i / max(L, 1)
        x, y = p0[0] + (p1[0] - p0[0]) * t, p0[1] + (p1[1] - p0[1]) * t
        r = max(1, int(wd * (1 - 0.6 * t)))
        xa, xb, ya, yb = max(0, int(x) - r), min(n, int(x) + r + 1), max(0, int(y) - r), min(n, int(y) + r + 1)
        val[ya:yb, xa:xb] = v
        alpha[ya:yb, xa:xb] = 1.0


def _tex_folhas(n, rng):
    val, a = np.zeros((n, n)), np.zeros((n, n))
    c = (n * 0.5, n * 0.5)
    _linha(val, a, (n * 0.5, n * 0.98), (n * 0.5, n * 0.35), n * 0.008, 0.25)
    for _ in range(10):
        ang = rng.uniform(0, 2 * math.pi)
        _linha(val, a, (n * 0.5, n * 0.6), (n * 0.5 + math.cos(ang) * n * 0.33, n * 0.55 + math.sin(ang) * n * 0.33),
               n * 0.004, 0.25)
    for _ in range(260):
        rr = n * 0.4 * math.sqrt(rng.random())
        th = rng.uniform(0, 2 * math.pi)
        cx, cy = c[0] + math.cos(th) * rr, c[1] + math.sin(th) * rr * 0.92
        ang = th + rng.uniform(-0.9, 0.9)
        L = n * rng.uniform(0.07, 0.11)
        _pincel(val, a, cx, cy, ang, L, L * rng.uniform(0.28, 0.4), rng.uniform(0.45, 1.0))
    return val, a


def _tex_agulhas(n, rng):
    val, a = np.zeros((n, n)), np.zeros((n, n))
    for _ in range(9):
        x0 = n * rng.uniform(0.3, 0.7)
        y0 = n * 0.98
        ang = -math.pi / 2 + rng.uniform(-0.6, 0.6)
        L = n * rng.uniform(0.55, 0.85)
        x1, y1 = x0 + math.cos(ang) * L, y0 + math.sin(ang) * L
        _linha(val, a, (x0, y0), (x1, y1), n * 0.005, 0.3)
        steps = int(L / (n * 0.012))
        for i in range(steps):
            t = i / steps
            px, py = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
            ln = n * 0.09 * (1 - 0.6 * t)
            for sg in (-1, 1):
                _pincel(val, a, px, py, ang + sg * rng.uniform(0.6, 0.95), ln, n * 0.004,
                        rng.uniform(0.5, 1.0), 0.3)
    return val, a


def _tex_capim(n, rng):
    val, a = np.zeros((n, n)), np.zeros((n, n))
    for _ in range(70):
        x0 = n * rng.uniform(0.08, 0.92)
        ang = -math.pi / 2 + rng.uniform(-0.45, 0.45) * (abs(x0 / n - 0.5) * 1.6 + 0.3)
        L = n * rng.uniform(0.4, 0.95)
        _pincel(val, a, x0, n * 1.0, ang, L, n * rng.uniform(0.008, 0.016), rng.uniform(0.45, 1.0), 0.35)
    return val, a


def gerar_texturas_recorte(n=512):
    os.makedirs(TEX_AMB, exist_ok=True)
    rng = random.Random(9)
    for nome, fn in (("Folhas", _tex_folhas), ("Agulhas", _tex_agulhas), ("Capim", _tex_capim)):
        val, a = fn(n, rng)
        lin = val ** 2.2
        MEDIAS_RECORTE[nome] = float(lin[a > 0.5].mean())
        img = bpy.data.images.get("T_Amb_%s_A" % nome) or bpy.data.images.new("T_Amb_%s_A" % nome, n, n, alpha=True)
        if img.size[0] != n:
            img.scale(n, n)
        rgba = np.dstack([val, val, val, a])[::-1].astype(np.float32)  # Blender guarda de baixo para cima
        img.pixels.foreach_set(rgba.ravel())
        img.filepath_raw = os.path.join(TEX_AMB, "T_Amb_%s_A.png" % nome)
        img.file_format = 'PNG'
        img.alpha_mode = 'STRAIGHT'
        img.save()
    return MEDIAS_RECORTE


def uv_caixa_amb(obj):
    """UV em caixa, menos nos cartoes de folhagem (que ja saem com UV 0..1)"""
    me = obj.data
    uv_name = "UVMap"
    keep = {}
    if me.uv_layers.get(uv_name):
        lay = me.uv_layers[uv_name].data
        for p in me.polygons:
            mat = obj.material_slots[p.material_index].material if p.material_index < len(obj.material_slots) else None
            if mat and mat.name in RECORTE:
                for li in p.loop_indices:
                    keep[li] = tuple(lay[li].uv)
    uv_caixa(obj)
    lay = me.uv_layers[uv_name].data
    for li, uv in keep.items():
        lay[li].uv = uv


def materiais_recorte_preview():
    for m in bpy.data.materials:
        fam = RECORTE.get(m.name)
        if fam is None:
            continue
        nt = m.node_tree
        bsdf = next(nd for nd in nt.nodes if nd.bl_idname == "ShaderNodeBsdfPrincipled")
        for nd in [nd for nd in nt.nodes if nd.name.startswith("RC_")]:
            nt.nodes.remove(nd)
        c = MAT_SPEC[m.name][0]
        media = max(MEDIAS_RECORTE.get(fam, 0.5), 0.05)
        img = nt.nodes.new("ShaderNodeTexImage")
        img.name = "RC_Alb"
        img.image = bpy.data.images.get("T_Amb_%s_A" % fam)
        mult = nt.nodes.new("ShaderNodeMix")
        mult.name = "RC_Mult"
        mult.data_type = "RGBA"
        mult.blend_type = "MULTIPLY"
        mult.inputs[0].default_value = 1.0
        mult.inputs[7].default_value = (min(c[0] / media, 1), min(c[1] / media, 1), min(c[2] / media, 1), 1)
        nt.links.new(img.outputs["Color"], mult.inputs[6])
        nt.links.new(mult.outputs[2], bsdf.inputs["Base Color"])
        nt.links.new(img.outputs["Alpha"], bsdf.inputs["Alpha"])
        try:
            m.surface_render_method = 'DITHERED'
        except Exception:
            pass
        m.use_backface_culling = False


# ------------------------------------------------------------ montagem
PECAS = {
    "Arvores": [
        ("Arvore_Folhosa_A", lambda n: arvore_folhosa(n, 101)),
        ("Arvore_Folhosa_B", lambda n: arvore_folhosa(n, 102, 0.1, 4.6)),
        ("Arvore_Folhosa_C", lambda n: arvore_folhosa(n, 103, 0.0, 3.4)),
        ("Arvore_Outono_A", lambda n: arvore_folhosa(n, 104, 0.8)),
        ("Arvore_Morta_A", lambda n: arvore_morta(n, 111)),
        ("Arvore_Morta_B", lambda n: arvore_morta(n, 112, 4.5, False)),
        ("Pinheiro_A", lambda n: pinheiro(n, 121)),
        ("Pinheiro_B", lambda n: pinheiro(n, 122, 12.0)),
        ("Muda_A", lambda n: muda(n, 131)),
        ("Toco_A", lambda n: toco(n, 141)),
        ("Toco_B", lambda n: toco(n, 142, 0.42)),
        ("Arbusto_A", lambda n: arbusto(n, 151)),
        ("Arbusto_B", lambda n: arbusto(n, 152, True)),
        ("Capim_A", lambda n: capim(n, 161)),
    ],
    "Sucata": [
        ("Sucata_Metal", lambda n: sucata_metal(n, 201)),
        ("Sucata_Carro", lambda n: sucata_carro(n, 202)),
        ("Sucata_Eletro", lambda n: sucata_eletro(n, 203)),
        ("Entulho_A", lambda n: entulho(n, 211)),
        ("Entulho_B", lambda n: entulho(n, 212, 1.3)),
    ],
    "Props": [
        ("Carro_Sedan_Azul", lambda n: carro(n, 301, "Pintura_Azul")),
        ("Carro_Sedan_Bege", lambda n: carro(n, 302, "Pintura_Bege")),
        ("Carro_Picape_Verde", lambda n: carro(n, 303, "Pintura_Verde", picape=True)),
        ("Carro_Queimado", lambda n: carro(n, 304, queimado=True)),
        ("Poste_Inclinado", lambda n: poste(n, 311, 0.22)),
        ("Poste_Caido", lambda n: poste(n, 312, caido=True)),
        ("Placa_Pare", lambda n: placa(n, 321, "pare")),
        ("Placa_Estrada", lambda n: placa(n, 322, "estrada")),
        ("Barreira_Concreto", lambda n: barreira_concreto(n, 331)),
        ("Cacamba", lambda n: cacamba(n, 341)),
        ("Pilha_Pneus", lambda n: pneus(n, 351)),
        ("Tambores", lambda n: tambores(n, 361)),
        ("Cerca_Quebrada", lambda n: cerca_quebrada(n, 371)),
    ],
    "Ruinas": [
        ("Ruina_Casa", lambda n: ruina_casa(n, 401)),
        ("Ruina_Sobrado", lambda n: ruina_sobrado(n, 402)),
        ("Ruina_Predio", lambda n: ruina_predio(n, 403)),
        ("Ruina_Posto", lambda n: ruina_posto(n, 404)),
    ],
}


def build_ambiente(row_y=-140.0):
    setup_materials()
    raiz = get_col("Ambiente", bpy.context.scene.collection)
    feitos = []
    y = row_y
    for grupo, pecas in PECAS.items():
        col = get_col("Amb_" + grupo, raiz)
        x = 0.0
        for nome, fn in pecas:
            b = fn(nome)
            ob = b.finish(col, (x, y, 0))
            uv_caixa_amb(ob)
            feitos.append(nome)
            x += 26.0 if grupo == "Ruinas" else 10.0
        y -= 30.0
    return feitos


def _manifesto(mats):
    media = {}
    try:
        with open(os.path.join(ASSETS, "Art", "Buildings", "buildings_materials.json"), encoding="utf8") as f:
            for it in json.load(f)["items"]:
                media[it["family"]] = it["textureMean"]
    except Exception:
        pass
    items = []
    for m in sorted(mats, key=lambda m: m.name):
        c, r, mt = MAT_SPEC[m.name]
        recorte = RECORTE.get(m.name)
        fam = recorte or FAMILIA.get(m.name, "Concreto")
        items.append({"name": m.name, "family": fam, "color": list(c),
                      "textureMean": MEDIAS_RECORTE.get(fam, 0.5) if recorte else media.get(fam, 0.5),
                      "metallic": mt, "smoothness": 1.0 - r, "emission": [0, 0, 0],
                      "transparent": m.name == "Vidro", "cutout": bool(recorte)})
    return {"items": items}


def exportar_ambiente():
    feitos, mats = [], set()
    for grupo, pecas in PECAS.items():
        pasta = os.path.join(OUT, grupo)
        os.makedirs(pasta, exist_ok=True)
        for nome, _ in pecas:
            ob = bpy.data.objects.get(nome)
            if ob is None:
                continue
            loc = ob.location.copy()
            ob.location = (0, 0, 0)
            bpy.ops.object.select_all(action='DESELECT')
            ob.select_set(True)
            bpy.context.view_layer.objects.active = ob
            bpy.ops.export_scene.fbx(filepath=os.path.join(pasta, nome + ".fbx"), use_selection=True,
                                     apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
                                     axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                     mesh_smooth_type='FACE', use_mesh_modifiers=True, add_leaf_bones=False,
                                     use_tspace=True, path_mode='STRIP')
            ob.location = loc
            mats.update(s.material for s in ob.material_slots if s.material)
            feitos.append(nome)
    with open(os.path.join(OUT, "environment_materials.json"), "w", encoding="utf8") as f:
        json.dump(_manifesto(mats), f, indent=1)
    return feitos
