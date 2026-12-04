# Predios de producao: Armazem, Madeireira e Sucataria em 5 etapas:
# E0 lote, E1 fundacao, E2 estrutura, E3 completa, E4 melhorada.
# Reaproveita os utilitarios de gerar_casas.py (mesma pasta).
# Rodar dentro do Blender: exec(open(caminho, encoding="utf8").read(), g); g["build_producao"]()
import os
_HERE = r"F:\RECLAIM 2026\reclaim\Art\Blender\scripts"
exec(open(os.path.join(_HERE, "gerar_casas.py"), encoding="utf8").read(), globals())

MAT_SPEC.update({
    "Concreto_Escuro":    ((0.11, 0.105, 0.095), 0.95, 0.0),
    "Concreto_Sujo":      ((0.115, 0.085, 0.06), 0.95, 0.0),
    "Amarelo_Sinal":      ((0.33, 0.21, 0.015), 0.70, 0.1),
    "Tinta_Vermelha":     ((0.22, 0.025, 0.018), 0.80, 0.0),
    "Tinta_Branca":       ((0.42, 0.40, 0.36), 0.85, 0.0),
    "Zinco_Verde":        ((0.10, 0.15, 0.12), 0.60, 0.4),
    "Placa":              ((0.38, 0.33, 0.24), 0.90, 0.0),
    "Container_Vermelho": ((0.17, 0.035, 0.022), 0.75, 0.3),
    "Container_Azul":     ((0.045, 0.07, 0.11), 0.70, 0.4),
    "Aco":                ((0.11, 0.11, 0.115), 0.55, 0.7),
    "Casca":              ((0.075, 0.05, 0.032), 1.00, 0.0),
    "Luz_Janela":         ((0.9, 0.55, 0.2), 0.50, 0.0),
})

NAMES5 = ["E0_Lote", "E1_Fundacao", "E2_Estrutura", "E3_Completa", "E4_Melhorada"]


# ------------------------------------------------------------ utilitarios extras
def walls_box(x0, x1, y0, y1):
    return {
        "frente": Wall((x0, y0, 0), (x1, y0, 0), (0, -1, 0)),
        "dir":    Wall((x1, y0, 0), (x1, y1, 0), (1, 0, 0)),
        "fundo":  Wall((x1, y1, 0), (x0, y1, 0), (0, 1, 0)),
        "esq":    Wall((x0, y1, 0), (x0, y0, 0), (-1, 0, 0)),
    }


def pipe(b, p1, p2, r, m="Aco", segs=8):
    p1, p2 = V(p1), V(p2)
    d = p2 - p1
    q = V((0, 0, 1)).rotation_difference(d)
    Mx = T((p1 + p2) / 2) @ q.to_matrix().to_4x4()
    res = bmesh.ops.create_cone(b.bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r, radius2=r,
                                depth=d.length, matrix=Mx)
    b._assign(res['verts'], m)


def pipeline(b, pts, r=0.07, m="Aco"):
    for p, q in zip(pts[:-1], pts[1:]):
        pipe(b, p, q, r, m)
    for p in pts[1:-1]:
        b.blob(p, (r * 2.6, r * 2.6, r * 2.6), m, 0, 0.0)


def tiles(b, x0, x1, y0, y1, z=0.12, size=1.3, mats=("Concreto_Sujo", "Concreto_Sujo", "Concreto_Escuro"),
          h=0.14,
          holes=0.0):
    rng = b.rng
    nx, ny = max(1, round((x1 - x0) / size)), max(1, round((y1 - y0) / size))
    sx, sy = (x1 - x0) / nx, (y1 - y0) / ny
    for i in range(nx):
        for j in range(ny):
            if holes and rng.random() < holes:
                continue
            b.box((sx - 0.04, sy - 0.04, h), (x0 + (i + 0.5) * sx, y0 + (j + 0.5) * sy, z - h / 2 + rng.uniform(-0.012, 0.012)),
                  rng.choice(mats), (rng.uniform(-0.006, 0.006), rng.uniform(-0.006, 0.006), 0))


def pallet(b, x, y, z=0.0, r=0.0, tilt=0.0):
    rng = b.rng
    Mx = T((x, y, z)) @ rotz(r) @ rotx(tilt)
    for yy in (-0.45, 0, 0.45):
        b.boxM((1.2, 0.1, 0.1), Mx @ T((0, yy, 0.05)), "Madeira_Media")
    for i in range(6):
        b.boxM((0.13, 1.02, 0.025), Mx @ T((-0.52 + i * 0.208, 0, 0.113)), wood(rng, (3, 2, 1, 2)))


def crate_stack(b, x, y, z=0.0, r=0.0, n=3):
    rng = b.rng
    Mx = T((x, y, z)) @ rotz(r)
    spots = [(0, 0, 0), (0.62, 0, 0), (0.3, 0, 1), (0, 0.62, 0), (0.62, 0.62, 0), (0.3, 0.6, 1)]
    for i in range(n):
        dx, dy, lay = spots[i]
        p = Mx @ V((dx, dy, 0))
        crate(b, p.x, p.y, rng.uniform(0.5, 0.6), z=z + lay * 0.58, r=r + rng.uniform(-0.1, 0.1))


def pillar(b, x, y, h, s=0.4, rebar=False, band=True, z0=0.0, m="Concreto"):
    b.box((s, s, h), (x, y, z0 + h / 2), m)
    if band:
        b.box((s + 0.04, s + 0.04, 0.55), (x, y, z0 + 0.3), "Zinco_Ferrugem")
        b.box((s + 0.03, s + 0.03, 0.08), (x, y, z0 + h - 0.6), "Metal_Escuro")
    if rebar:
        for dx in (-s * 0.27, s * 0.27):
            for dy in (-s * 0.27, s * 0.27):
                b.cyl((x + dx, y + dy, z0 + h + 0.25), 0.013, 0.5, "Ferrugem_Escura", 6,
                      rot=(b.rng.uniform(-0.12, 0.12), b.rng.uniform(-0.12, 0.12), 0))


def ramp(b, x_edge, yc, width, z, length, axis="x", direction=-1):
    rng = b.rng
    n = int(width / 0.2)
    for i in range(n):
        o = -width / 2 + (i + 0.5) * width / n
        if axis == "x":
            p1, p2 = (x_edge, yc + o, z - 0.02), (x_edge + direction * length, yc + o, 0.02)
        else:
            p1, p2 = (yc + o, x_edge, z - 0.02), (yc + o, x_edge + direction * length, 0.02)
        b.beam(p1, p2, 0.04, width / n - 0.015, wood(rng, (2, 3, 1, 3)))


def hazard(b, cx, cy, z0, z1, s, axis_rot=0.0, step=0.25):
    i = 0
    z = z0
    while z < z1 - 0.01:
        b.box((s, s, min(step, z1 - z)), (cx, cy, z + min(step, z1 - z) / 2),
              "Amarelo_Sinal" if i % 2 == 0 else "Metal_Escuro", (0, 0, axis_rot))
        z += step
        i += 1


def rollup(b, w, uc, z0, width, height, off=0.06, stripes=False):
    Mx = T(w.at(uc, off, z0 + height / 2)) @ rotz(w.ang) @ rotx(math.pi / 2) @ rotz(math.pi / 2)
    b.sheet(height, width, Mx, "Aco", amp=0.02, period=0.16)
    R = (0, 0, w.ang)
    b.box((width + 0.5, 0.5, 0.45), w.at(uc, off + 0.15, z0 + height + 0.22), "Aco", R)
    for uu in (uc - width / 2 - 0.08, uc + width / 2 + 0.08):
        b.box((0.16, 0.16, height + 0.1), w.at(uu, off + 0.05, z0 + height / 2), "Metal_Escuro", R)
    if stripes:
        n = 10
        for i in range(n):
            uu = uc - width / 2 + (i + 0.5) * width / n
            b.box((width / n, 0.03, 0.45), w.at(uu, off + 0.05, z0 + 0.35),
                  "Amarelo_Sinal" if i % 2 == 0 else "Metal_Escuro", R)


def sign(b, w, uc, zc, size=1.2, icon="caixa"):
    R = (0, 0, w.ang)
    b.box((size * 1.3, 0.05, size), w.at(uc, 0.16, zc), "Placa", R)
    b.box((size * 1.36, 0.04, size * 1.06), w.at(uc, 0.14, zc), "Ferrugem_Escura", R)
    s = size * 0.28
    if icon == "caixa":
        for (du, dz, sw, sh) in [(0, s, 2 * s, 0.06), (0, -s, 2 * s, 0.06), (-s, 0, 0.06, 2 * s), (s, 0, 0.06, 2 * s),
                                 (0, 0, 0.06, 2 * s), (0, s * 0.5, 2 * s, 0.05)]:
            b.box((sw, 0.02, sh), w.at(uc + du, 0.19, zc + dz), "Metal_Escuro", R)
    elif icon == "reciclar":
        for k in range(3):
            a = k * 2 * math.pi / 3 + math.pi / 2
            p0 = (math.cos(a) * s, math.sin(a) * s)
            p1 = (math.cos(a + 2.1) * s, math.sin(a + 2.1) * s)
            c0, c1 = w.at(uc + p0[0], 0.19, zc + p0[1]), w.at(uc + p1[0], 0.19, zc + p1[1])
            b.beam(c0, c1, 0.07, 0.02, "Planta")
    elif icon == "serra":
        pass


def container(b, x, y, r, m, L=4.0, Wd=1.7, H=1.8, z=0.0, open_end=False):
    Mx = T((x, y, z)) @ rotz(r)
    b.boxM((L - 0.04, Wd - 0.04, H - 0.04), Mx @ T((0, 0, H / 2)), m)
    for sg in (1, -1):
        b.sheet(L - 0.2, H - 0.2, Mx @ T((0, sg * (Wd / 2 - 0.005), H / 2)) @ rotx(math.pi / 2), m, amp=0.03,
                period=0.28, t=0.02)
    b.sheet(Wd - 0.2, L - 0.2, Mx @ T((0, 0, H - 0.005)) @ rotz(math.pi / 2), m, amp=0.02, period=0.3, t=0.02)
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.boxM((0.12, 0.12, H), Mx @ T((sx * (L / 2 - 0.06), sy * (Wd / 2 - 0.06), H / 2)), "Metal_Escuro")
        b.boxM((0.12, Wd, 0.12), Mx @ T((sx * (L / 2 - 0.06), 0, H - 0.06)), "Metal_Escuro")
        b.boxM((0.12, Wd, 0.12), Mx @ T((sx * (L / 2 - 0.06), 0, 0.06)), "Metal_Escuro")
    for sy in (-1, 1):
        b.boxM((L, 0.12, 0.12), Mx @ T((0, sy * (Wd / 2 - 0.06), H - 0.06)), "Metal_Escuro")
        b.boxM((L, 0.12, 0.12), Mx @ T((0, sy * (Wd / 2 - 0.06), 0.06)), "Metal_Escuro")
    for k in (-0.35, -0.12, 0.12, 0.35):
        b.boxM((0.04, 0.04, H - 0.25), Mx @ T((-L / 2 - 0.01, k * Wd, H / 2)), "Aco")


def scrap_pile(b, x, y, rad=1.0, n=40, z=0.0, hmax=0.9):
    rng = b.rng
    for _ in range(n):
        a = rng.uniform(0, 2 * math.pi)
        d = rad * math.sqrt(rng.random())
        px, py = x + math.cos(a) * d, y + math.sin(a) * d
        pz = z + hmax * (1 - d / rad) * rng.uniform(0.4, 1.0)
        m = rng.choice(["Ferrugem_Escura", "Zinco_Ferrugem", "Aco", "Metal_Escuro", "Zinco", "Container_Azul"])
        k = rng.random()
        rot = (rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(0, 6))
        if k < 0.45:
            b.box((rng.uniform(0.2, 0.7), rng.uniform(0.05, 0.3), rng.uniform(0.03, 0.2)), (px, py, pz), m, rot)
        elif k < 0.7:
            b.cyl((px, py, pz), rng.uniform(0.04, 0.16), rng.uniform(0.3, 0.9), m, 8, rot=rot)
        elif k < 0.85:
            b.cyl((px, py, pz), rng.uniform(0.22, 0.3), 0.14, "Metal_Escuro", 12, rot=rot, r2=None)  # pneu/roda
        else:
            b.blob((px, py, pz), (rng.uniform(0.2, 0.5),) * 3, m, rng.uniform(0, 6), 0.25)


def tire_stack(b, x, y, n=3):
    for i in range(n):
        b.cyl((x + b.rng.uniform(-0.03, 0.03), y, 0.08 + i * 0.17), 0.32, 0.17, "Metal_Escuro", 14)


def barrels(b, pts, mats=("Barril", "Zinco_Ferrugem", "Ferrugem_Escura")):
    for i, p in enumerate(pts):
        barrel(b, p[0], p[1], b.rng.choice(mats), tipped=(len(p) > 2 and p[2]))


def railing(b, pts, z, h=1.0, m="Amarelo_Sinal", spacing=0.9):
    for p, q in zip(pts[:-1], pts[1:]):
        p, q = V(p), V(q)
        d = q - p
        n = max(1, round(d.length / spacing))
        for i in range(n + 1):
            c = p + d * (i / n)
            b.box((0.05, 0.05, h), (c.x, c.y, z + h / 2), m)
        for zz in (h, h * 0.5):
            b.beam((p.x, p.y, z + zz), (q.x, q.y, z + zz), 0.045, 0.045, m, ext=0.05)


def sheet_clad(b, w, z0, z1, openings=(), urange=None, off=0.05, mats=None, pw=(0.8, 1.05), skip=0.0):
    rng = b.rng
    mats = mats or ["Zinco", "Zinco_Ferrugem", "Ferrugem_Escura", "Zinco"]
    u, uend = urange if urange else (-0.02, w.L + 0.02)
    while u < uend - 0.05:
        bw = min(rng.uniform(*pw), uend - u)
        uc = u + bw / 2
        u += bw
        if skip and rng.random() < skip:
            continue
        m = rng.choice(mats)
        segs = [(z0, z1)]
        for o in openings:
            if o[0] - 0.1 < uc < o[1] + 0.1:
                segs = [(z0, o[2]), (o[3], z1)]
        for za, zb in segs:
            if zb - za > 0.15:
                wall_sheet(b, w, uc, (za + zb) / 2, bw + 0.05, zb - za, m, off=off + rng.uniform(-0.01, 0.01))


def saw_blade(b, c, axis, r=0.6, teeth=24):
    c = V(c)
    q = V((0, 0, 1)).rotation_difference(V(axis))
    R4 = q.to_matrix().to_4x4()
    res = bmesh.ops.create_cone(b.bm, cap_ends=True, cap_tris=False, segments=32, radius1=r, radius2=r, depth=0.03,
                                matrix=T(c) @ R4)
    b._assign(res['verts'], "Zinco")
    res = bmesh.ops.create_cone(b.bm, cap_ends=True, cap_tris=False, segments=12, radius1=r * 0.18,
                                radius2=r * 0.18, depth=0.08, matrix=T(c) @ R4)
    b._assign(res['verts'], "Metal_Escuro")
    for k in range(teeth):
        a = 2 * math.pi * k / teeth
        Mx = T(c) @ R4 @ rotz(a) @ T((r + 0.035, 0, 0)) @ rotz(0.5)
        b.boxM((0.09, 0.05, 0.028), Mx, "Zinco")
    for k in range(4):
        a = 2 * math.pi * k / 4 + 0.4
        Mx = T(c) @ R4 @ rotz(a) @ T((r * 0.55, 0, 0))
        b.boxM((r * 0.12, r * 0.12, 0.04), Mx, "Ferrugem_Escura")


def log_pile(b, x, y, r=0.0, rows=3, L=3.0):
    rng = b.rng
    Mx = T((x, y, 0)) @ rotz(r)
    for row in range(rows):
        n = rows - row + 2
        for i in range(n):
            rad = rng.uniform(0.15, 0.2)
            yy = (i - (n - 1) / 2) * 0.36
            zz = 0.17 + row * 0.31
            p = Mx @ V((rng.uniform(-0.15, 0.15), yy, zz))
            b.cyl(p, rad, L * rng.uniform(0.9, 1.05), "Casca", 10, rot=(0, math.pi / 2, r))
    for sg in (1, -1):
        b.boxM((0.12, 0.12, rows * 0.33 + 0.2), Mx @ T((sg * L * 0.3, (rows + 2) * 0.2 + 0.1, rows * 0.17)),
               "Madeira_Escura")
        b.boxM((0.12, 0.12, rows * 0.33 + 0.2), Mx @ T((sg * L * 0.3, -(rows + 2) * 0.2 - 0.1, rows * 0.17)),
               "Madeira_Escura")


def barrier(b, x, y, r=0.0, L=1.4):
    Mx = T((x, y, 0)) @ rotz(r)
    for sg in (1, -1):
        for t in (1, -1):
            b.boxM((0.06, 0.06, 0.95), Mx @ T((sg * (L / 2 - 0.1), t * 0.18, 0.45)) @ rotx(t * 0.38), "Madeira_Escura")
    n = 6
    for i in range(n):
        b.boxM((L / n, 0.04, 0.22), Mx @ T((-L / 2 + (i + 0.5) * L / n, 0, 0.72)),
               "Tinta_Vermelha" if i % 2 == 0 else "Tinta_Branca")


def sawhorse(b, x, y, r=0.0):
    Mx = T((x, y, 0)) @ rotz(r)
    b.boxM((1.2, 0.12, 0.1), Mx @ T((0, 0, 0.72)), "Madeira_Media")
    for sx in (-0.45, 0.45):
        for t in (1, -1):
            b.boxM((0.07, 0.07, 0.8), Mx @ T((sx, t * 0.14, 0.36)) @ rotx(t * 0.35), "Madeira_Escura")


def water_tower(b, x, y, H=3.2, r=0.75, m="Zinco_Ferrugem"):
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.beam((x + sx * 0.9, y + sy * 0.9, 0), (x + sx * 0.6, y + sy * 0.6, H), 0.14, 0.14, "Madeira_Media")
    for z in (H * 0.35, H * 0.7):
        for (p, q) in [((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))]:
            k = 0.9 - 0.3 * z / H
            b.beam((x + p[0] * k, y + p[1] * k, z), (x + q[0] * k, y + q[1] * k, z), 0.08, 0.08, "Madeira_Escura",
                   ext=0.1)
    b.box((1.7, 1.7, 0.12), (x, y, H + 0.06), "Madeira_Velha")
    b.cyl((x, y, H + 0.12 + 0.8), r, 1.6, m, 16)
    for zz in (0.3, 0.8, 1.3):
        b.cyl((x, y, H + 0.12 + zz), r + 0.02, 0.05, "Metal_Escuro", 16)
    b.cyl((x, y, H + 1.92 + 0.25), r + 0.05, 0.5, "Zinco", 16, r2=0.08)
    pipeline(b, [(x + r * 0.8, y, H + 0.4), (x + r + 0.3, y, H + 0.4), (x + r + 0.3, y, 0.3)], 0.06)


def claw(b, x, y, z):
    b.box((0.55, 0.55, 0.4), (x, y, z + 0.2), "Aco")
    b.box((0.35, 0.35, 0.25), (x, y, z + 0.5), "Ferrugem_Escura")
    for k in range(4):
        a = k * math.pi / 2 + math.pi / 4
        d = V((math.cos(a), math.sin(a), 0))
        p0 = V((x, y, z + 0.05)) + d * 0.22
        p1 = p0 + d * 0.38 + V((0, 0, -0.35))
        p2 = p1 + d * 0.02 + V((0, 0, -0.42))
        p3 = p2 - d * 0.3 + V((0, 0, -0.18))
        for pa, pb in ((p0, p1), (p1, p2), (p2, p3)):
            b.beam(pa, pb, 0.1, 0.12, "Ferrugem_Escura", ext=0.08)


def gantry(b, legs, H, claw_t=0.5, claw_z=2.4):
    (x0, y0), (x1, y1) = legs
    for (x, y) in legs:
        b.box((0.4, 0.4, H), (x, y, H / 2), "Ferrugem_Escura")
        b.box((0.7, 0.7, 0.15), (x, y, 0.08), "Concreto")
        hazard(b, x, y, 0.3, 1.8, 0.44)
    p0, p1 = V((x0, y0, H + 0.25)), V((x1, y1, H + 0.25))
    d = (p1 - p0).normalized()
    b.beam(p0 - d * 0.5, p1 + d * 0.5, 0.45, 0.5, "Zinco_Ferrugem")
    b.beam(p0 - d * 0.5 + V((0, 0, 0.3)), p1 + d * 0.5 + V((0, 0, 0.3)), 0.5, 0.1, "Metal_Escuro")
    for (p, sg) in ((V((x0, y0, 0)), 1), (V((x1, y1, 0)), -1)):
        b.beam(p + V((0, 0, H - 1.2)), p + d * sg * 1.1 + V((0, 0, H)), 0.15, 0.15, "Ferrugem_Escura")
    c = p0.lerp(p1, claw_t)
    b.box((0.7, 0.7, 0.35), (c.x, c.y, H - 0.1), "Aco")
    for o in (-0.12, 0.12):
        b.beam((c.x + o, c.y, H - 0.25), (c.x + o, c.y, claw_z + 0.7), 0.025, 0.025, "Metal_Escuro")
    claw(b, c.x, c.y, claw_z)


def fence_panels(b, pts, h=1.9, gap=None, mats=None):
    """muro de chapas/tabuas montado em postes"""
    rng = b.rng
    mats = mats or ["Zinco", "Zinco_Ferrugem", "Ferrugem_Escura", "Amarelo_Sinal", "Container_Azul", "Zinco"]
    for p, q in zip(pts[:-1], pts[1:]):
        p, q = V(p), V(q)
        d = q - p
        L = d.length
        dn = d.normalized()
        ang = math.atan2(d.y, d.x)
        n = max(1, round(L / 1.6))
        for i in range(n):
            a, c = p + d * (i / n), p + d * ((i + 1) / n)
            mid = (a + c) / 2
            if gap and gap[0] <= (mid.x if abs(dn.x) > 0.5 else mid.y) <= gap[1] and \
                    (abs(dn.x) > 0.5 and abs(mid.y - gap[2]) < 0.3 or abs(dn.y) > 0.5 and abs(mid.x - gap[2]) < 0.3):
                continue
            seg = (c - a).length
            hh = h * rng.uniform(0.85, 1.05)
            k = rng.random()
            if k < 0.6:
                m = rng.choice(mats)
                Mx = T((mid.x, mid.y, hh / 2 + 0.05)) @ rotz(ang) @ rotx(math.pi / 2) @ rotz(rng.uniform(-0.03, 0.03))
                b.sheet(seg + 0.06, hh, Mx, m, amp=0.025, period=0.14)
                if m == "Amarelo_Sinal":
                    for t in range(3):
                        Mx2 = T((mid.x, mid.y, 0.4 + t * 0.55)) @ rotz(ang) @ T((0, -0.04, 0)) @ Matrix.Rotation(0.7, 4, 'Y')
                        b.boxM((0.18, 0.02, 0.8), Mx2, "Metal_Escuro")
            else:
                nb = int(seg / 0.2)
                for j in range(nb):
                    cc = a + (c - a) * ((j + 0.5) / nb)
                    hb = hh * rng.uniform(0.85, 1.0)
                    b.box((seg / nb - 0.02, 0.03, hb), (cc.x, cc.y, hb / 2 + 0.03), wood(rng, (1, 2, 2, 4)),
                          (0, 0, ang))
            b.box((0.12, 0.12, h + 0.2), (a.x, a.y, (h + 0.2) / 2), rng.choice(["Madeira_Escura", "Ferrugem_Escura"]))
        b.box((0.12, 0.12, h + 0.2), (q.x, q.y, (h + 0.2) / 2), "Madeira_Escura")
        for zz in (0.35, h - 0.15):
            b.beam((p.x, p.y, zz), (q.x, q.y, zz), 0.06, 0.08, "Madeira_Escura", ext=0.1)


def truss_web(b, x, D, top, rise):
    half = D / 2
    ridge = top + rise
    m = "Madeira_Media"
    b.beam((x, -half, top), (x, half, top), 0.12, 0.16, m, ext=0.2)
    b.beam((x, 0, top), (x, 0, ridge), 0.12, 0.12, m)
    for sg in (1, -1):
        b.beam((x, 0, top), (x, sg * half * 0.5, top + rise * 0.5), 0.1, 0.1, m)
        b.beam((x, sg * half * 0.5, top), (x, sg * half * 0.5, top + rise * 0.5), 0.08, 0.08, m)
        for k in (-0.12, 0.12):  # chapas de ligacao
            b.box((0.02, 0.3, 0.3), (x + k * 0.6, sg * half * 0.5, top), "Metal_Escuro")


def purlins(b, x0, x1, D, top, rise, fr=(0.15, 0.5, 0.85), m="Madeira_Media"):
    half = D / 2
    for sg in (1, -1):
        for f in fr:
            b.box((x1 - x0, 0.09, 0.09), ((x0 + x1) / 2, sg * half * f, top + rise * (1 - f) + 0.09), m)


# ============================================================ ARMAZEM
A = dict(W=10.0, D=8.0, slab=0.3, wallH=3.6, rise=1.7, ohx=0.4, ohy=0.5, GX=15.0, GY=13.5)


def armazem(stage, col, loc):
    W, D, sz, wh, rise, ohx, ohy = A["W"], A["D"], A["slab"], A["wallH"], A["rise"], A["ohx"], A["ohy"]
    top = sz + wh
    b = B("Armazem_" + NAMES5[stage], 3000 + stage)
    rng = b.rng
    b.ground(A["GX"], A["GY"])
    if stage == 0:
        stake_lot(b, W, D)
        pallet(b, W / 2 + 1.1, -D / 2 - 0.9, r=0.3)
        pallet(b, W / 2 + 1.15, -D / 2 - 0.85, z=0.13, r=0.1)
        b.box((0.4, 0.4, 0.3), (-W / 2 - 1.0, -D / 2 - 0.9, 0.12), "Concreto", (0.1, 0, 0.4))
        b.box((0.4, 0.4, 0.3), (-W / 2 - 0.6, -D / 2 - 1.1, 0.12), "Concreto", (0, 0.1, 0.1))
        loose_planks(b, -W / 2 - 1.0, D / 2 - 0.5, 2)
        scatter(b, W + 2, D + 2, 12, 8)
        return b.finish(col, loc)

    # laje de concreto em placas (comum E1-E4)
    b.rng = random.Random(301)
    b.box((W + 0.6, D + 0.6, sz - 0.12), (0, 0, (sz - 0.12) / 2 - 0.01), "Concreto_Escuro")
    tiles(b, -W / 2 - 0.25, W / 2 + 0.25, -D / 2 - 0.25, D / 2 + 0.25, z=sz, size=1.35)
    for _ in range(40):
        t = rng.uniform(-1, 1)
        side = rng.randint(0, 3)
        x, y = [(t * W / 2, -D / 2 - 0.45), (t * W / 2, D / 2 + 0.45), (-W / 2 - 0.45, t * D / 2),
                (W / 2 + 0.45, t * D / 2)][side]
        b.rock(x, y, rng.uniform(0.07, 0.16))
    b.rng = rng
    px = [-W / 2, -W / 6, W / 6, W / 2]
    pil = [(x, y) for x in px for y in (-D / 2, D / 2)]
    walls = walls_rect(W, D)
    door_o = (D / 2 - 1.6, D / 2 + 1.6, sz, sz + 3.2)   # no oitao esquerdo (-X)

    if stage == 1:
        for (x, y) in pil:
            pillar(b, x, y, 1.5, rebar=True, band=False)
        for (x, y) in [(-W / 2, 0), (W / 2, 0)]:
            pillar(b, x, y, 1.0, s=0.34, rebar=True, band=False)
        fence(b, [(-W / 2 + 0.3, D / 2 + 0.05), (-W / 6 - 0.3, D / 2 + 0.05)], h=0.9, pickets=False, z0=sz)
        fence(b, [(W / 6 + 0.3, D / 2 + 0.05), (W / 2 - 0.3, D / 2 + 0.05)], h=0.9, pickets=False, z0=sz)
        fence(b, [(W / 2 + 0.05, D / 2 - 0.3), (W / 2 + 0.05, 0.3)], h=0.9, pickets=True, z0=sz)
        fence(b, [(-W / 6 + 0.3, -D / 2 - 0.05), (-W / 2 + 0.3, -D / 2 - 0.05), (-W / 2 - 0.05, -D / 2 + 0.3),
                  (-W / 2 - 0.05, -1.0)], h=0.9, pickets=True, z0=sz)
        crate_stack(b, 1.0, -D / 2 + 0.6, sz, 0.05, 3)
        crate_stack(b, 2.6, -D / 2 + 0.6, sz, -0.05, 2)
        crate(b, 3.6, -D / 2 + 1.6, 0.6, z=sz, r=0.3)
        pallet(b, 3.8, -D / 2 - 1.0, r=0.2, tilt=0.0)
        pallet(b, 4.2, -D / 2 - 1.2, z=0.13, r=-0.1)
        pallet(b, 0.4, D / 2 - 1.0, z=sz, r=0.1)
        b.box((1.6, 0.9, 0.5), (-2.8, D / 2 - 0.9, sz + 0.25), "Concreto_Escuro", (0, 0, 0.05))  # blocos empilhados
        b.box((1.4, 0.8, 0.4), (-2.8, D / 2 - 0.9, sz + 0.7), "Concreto", (0, 0, 0.12))
        barrel(b, -W / 2 - 0.6, -D / 2 - 0.4)
        ramp(b, -W / 2 - 0.25, 0.0, 2.4, sz, 1.0)
        scatter(b, W + 3, D + 3, 6, 8, keep_out=(W / 2 + 0.6, D / 2 + 0.6))
        return b.finish(col, loc)

    # pilares + vigas (E2-E4)
    for (x, y) in pil:
        pillar(b, x, y, top + 0.05)
    girt_z = [sz + 1.7, top - 0.08]
    for sy in (-1, 1):
        for z in girt_z:
            b.box((W, 0.16, 0.2), (0, sy * (D / 2 + 0.14), z), "Madeira_Media")
            for x in px:
                b.box((0.5, 0.04, 0.32), (x, sy * (D / 2 + 0.23), z), "Metal_Escuro")
    for sx in (-1, 1):
        for z in girt_z:
            b.box((0.16, D, 0.2), (sx * (W / 2 + 0.14), 0, z), "Madeira_Media")
    for x in px:
        truss_web(b, x, D, top, rise)
    rafters(b, -W / 2 - ohx, W / 2 + ohx, D, top, rise, ohy, spacing=1.25)
    purlins(b, -W / 2 - ohx, W / 2 + ohx, D, top, rise)

    if stage == 2:
        b.rng = random.Random(33)
        roof_sheets(b, -W / 2 - ohx, W / 2 + ohx, D, top, rise, ohy, sides=(1,), xr=(-0.6, W), cap=False,
                    fascia=False, lift=0.17)
        roof_sheets(b, -W / 2 - ohx, W / 2 + ohx, D, top, rise, ohy, sides=(-1,), xr=(1.2, W), cap=False,
                    fascia=False, lift=0.17, slope_frac=0.75)
        b.rng = rng
        for w_ in (walls["fundo"],):
            for u in (1.0, 4.0, 7.3):
                b.beam(w_.at(u, 0.14, sz + 0.1), w_.at(u + 1.4, 0.14, sz + 1.65), 0.1, 0.1, "Madeira_Media")
        clad(b, walls["fundo"], sz, sz + 1.6, urange=(0.3, 3.0), off=0.05, ragged=0.4, weights=(1, 2, 2, 4))
        clad(b, walls["dir"], sz, sz + 1.6, urange=(0.3, 2.5), off=0.05, ragged=0.5, weights=(1, 2, 2, 4))
        crate_stack(b, -3.0, D / 2 - 1.2, sz, 0.0, 6)
        crate_stack(b, 0.2, D / 2 - 1.0, sz, 0.1, 4)
        crate_stack(b, 2.6, 1.0, sz, -0.1, 3)
        for i, (x, y) in enumerate([(3.6, -1.6), (3.9, -0.2), (-1.0, -1.8)]):
            pallet(b, x, y, z=sz, r=0.1 * i)
            pallet(b, x, y, z=sz + 0.13, r=0.1 * i + 0.05)
        crate_stack(b, W / 2 - 1.4, D / 2 - 1.2, sz, 0.2, 2)
        barrels(b, [(-W / 2 - 0.5, -D / 2 - 0.6), (-W / 2 - 0.2, -D / 2 - 1.1), (W / 2 + 0.55, -D / 2 - 0.5)])
        ramp(b, -W / 2 - 0.25, 0.0, 2.6, sz, 1.1)
        scatter(b, W + 3, D + 3, 4, 8, keep_out=(W / 2 + 0.6, D / 2 + 0.6))
        return b.finish(col, loc)

    # E3/E4 completo
    ops = {"frente": [(6.3, 7.3, sz + 1.9, sz + 2.8)], "fundo": [(2.0, 3.0, sz + 1.95, sz + 2.8)],
           "dir": [(3.4, 4.6, sz + 1.95, sz + 2.8)], "esq": [door_o]}
    for k, w in walls.items():
        gt = gable_top(w, D, top, rise) if k in ("dir", "esq") else None
        clad(b, w, sz - 0.05, top, ops[k], top=gt, off=0.06, weights=(1, 2, 2, 4), bw=(0.18, 0.3))
        for o in ops[k]:
            if o is not door_o:
                window(b, w, o, off=0.1)
    for (w, u, z, ww, hh, m) in [(walls["frente"], 2.4, sz + 1.0, 1.6, 1.4, "Zinco"),
                                 (walls["frente"], 8.6, sz + 2.6, 1.2, 1.1, "Zinco_Ferrugem"),
                                 (walls["dir"], 1.4, sz + 0.9, 1.4, 1.5, "Ferrugem_Escura"),
                                 (walls["esq"], 0.9, sz + 2.4, 1.0, 1.2, "Zinco")]:
        wall_sheet(b, w, u, z, ww, hh, m, off=0.11)
    rollup(b, walls["esq"], D / 2, sz, 3.2, 3.2, stripes=(stage == 4))
    sign(b, walls["esq"], D / 2, top + 0.65, 1.1)
    b.rng = random.Random(34)
    roof_sheets(b, -W / 2 - ohx, W / 2 + ohx, D, top, rise, ohy, lift=0.17)
    b.rng = rng
    # anexo (escritorio) com meia-agua no lado da frente
    ax0, ax1, ay = 1.2, 4.9, -D / 2 - 2.2
    aw = walls_box(ax0, ax1, ay, -D / 2)
    tiles(b, ax0 - 0.1, ax1 + 0.1, ay - 0.1, -D / 2, z=sz, size=1.2)
    zh, zl = top - 0.7, sz + 2.5

    def slope_top(w):
        def f(u):
            y = w.at(u, 0, 0).y
            return zl + (zh - zl) * (y - ay) / (-D / 2 - ay)
        return f
    a_ops = {"frente": [(0.5, 1.4, sz, sz + 2.05), (2.2, 3.1, sz + 1.0, sz + 1.9)], "esq": [], "dir": [(0.6, 1.5, sz + 1.0, sz + 1.8)]}
    for k in ("frente", "esq", "dir"):
        w = aw[k]
        if k == "frente":
            clad(b, w, sz - 0.05, zl, a_ops[k], off=0.06, weights=(2, 3, 2, 2))
        else:
            clad(b, w, sz - 0.05, zh, a_ops[k], top=slope_top(w), off=0.06, weights=(2, 3, 2, 2))
        for o in a_ops[k]:
            (door if o[2] <= sz + 0.01 else window)(b, w, o, off=0.1)
    for (x, y) in [(ax0, ay), (ax1, ay)]:
        b.box((0.14, 0.14, zl - sz), (x, y, (sz + zl) / 2), "Madeira_Media")
    leanto(b, ax0 - 0.3, ax1 + 0.3, -D / 2 - 0.25, zh + 0.05, 2.45, zl + 0.05, sg=-1)
    crate_stack(b, -W / 2 + 0.6, -D / 2 - 1.1, 0.0, 0.0, 3)
    crate_stack(b, -2.5, -D / 2 - 0.9, 0.0, 0.2, 2)
    crate(b, ax1 + 0.6, ay + 0.3, 0.6, r=0.2)
    barrels(b, [(-W / 2 - 0.55, -D / 2 - 0.3), (-0.6, -D / 2 - 0.7), (-0.0, -D / 2 - 0.55)])
    pallet(b, W / 2 + 0.9, 1.5, r=1.4, tilt=0.0)
    fence(b, [(W / 2 + 0.8, -1.0), (W / 2 + 0.8, D / 2 + 0.6), (W / 2 - 1.0, D / 2 + 1.1)], h=1.0)
    ramp(b, -W / 2 - 0.25, 0.0, 3.2, sz, 1.1)
    if stage == 4:
        # silo + tubulacao, respiros, caixa d'agua no telhado, quadros eletricos
        sx_, sy_ = W / 2 + 1.5, -1.4
        b.cyl((sx_, sy_, 0.15), 1.15, 0.3, "Concreto")
        b.cyl((sx_, sy_, 0.3 + 2.4), 1.0, 4.8, "Zinco", 20)
        b.cyl((sx_, sy_, 5.1 + 0.4), 1.02, 0.8, "Zinco_Ferrugem", 20, r2=0.25)
        for zz in (1.0, 2.2, 3.4, 4.6):
            b.cyl((sx_, sy_, 0.3 + zz), 1.03, 0.07, "Metal_Escuro", 20)
        ladder(b, (sx_ + 1.05, sy_ - 0.3, 0.0), (sx_ + 1.05, sy_ - 0.3, 5.2), w=0.4)
        pipeline(b, [(sx_, sy_, 5.9), (sx_, sy_, 6.3), (W / 2 - 0.6, sy_, 6.3), (W / 2 - 0.6, sy_, top + 0.6)], 0.1)
        pipeline(b, [(sx_ - 0.9, sy_ + 0.5, 1.2), (W / 2 + 0.2, sy_ + 0.5, 1.2), (W / 2 + 0.2, sy_ + 0.5, top - 0.3)], 0.08)
        for x in (-3.0, 0.5, 3.4):
            b.box((0.5, 0.5, 0.6), (x, 0, top + rise + 0.45), "Zinco_Ferrugem")
            b.box((0.7, 0.7, 0.12), (x, 0, top + rise + 0.8), "Metal_Escuro")
        tx = -W / 2 + 1.6
        zt = top + rise * (1 - 1.6 / (D / 2)) + 0.1
        for sxx in (-0.5, 0.5):
            for syy in (-0.5, 0.5):
                b.beam((tx + sxx, 1.6 + syy, zt - 0.2), (tx + sxx, 1.6 + syy, top + rise + 0.6), 0.1, 0.1, "Aco")
        b.box((1.3, 1.3, 1.0), (tx, 1.6, top + rise + 1.1), "Zinco")
        pipeline(b, [(tx + 0.6, 1.6, top + rise + 0.9), (tx + 1.6, 1.6, top + rise + 0.9)], 0.07)
        for i, x in enumerate((ax1 + 0.25, ax1 + 0.85)):
            b.box((0.55, 0.45, 1.5), (x, -D / 2 - 0.4, 0.75), "Container_Azul")
            b.box((0.5, 0.02, 1.3), (x, -D / 2 - 0.63, 0.78), "Aco")
        pipeline(b, [(ax1 + 0.25, -D / 2 - 0.4, 1.5), (ax1 + 0.25, -D / 2 - 0.4, top - 0.4), (ax1 + 0.25, -D / 2 - 0.2, top - 0.4)], 0.04, "Metal_Escuro")
        container(b, -W / 2 + 0.2, D / 2 + 1.6, 0.0, "Container_Azul", L=3.6, Wd=1.6, H=1.7)
    scatter(b, W + 3.5, D + 4, 4, 8, keep_out=(W / 2 + 2.6, D / 2 + 2.4))
    return b.finish(col, loc)


# ============================================================ MADEIREIRA
MD = dict(W=7.0, D=5.0, floorZ=0.6, wallH=3.0, rise=1.8, ohx=0.4, ohy=0.45, GX=15.0, GY=12.5)


def madeireira(stage, col, loc):
    W, D, fz, wh, rise, ohx, ohy = MD["W"], MD["D"], MD["floorZ"], MD["wallH"], MD["rise"], MD["ohx"], MD["ohy"]
    top = fz + wh
    b = B("Madeireira_" + NAMES5[stage], 4000 + stage)
    rng = b.rng
    b.ground(MD["GX"], MD["GY"])
    dx0, dx1, dy0, dy1 = -W / 2 - 2.4, W / 2 + 0.3, -D / 2 - 2.2, D / 2 + 0.2
    if stage == 0:
        stake_lot(b, dx1 - dx0 - 0.4, dy1 - dy0 - 0.4)
        log_pile(b, -1.0, D / 2 + 1.6, 0.0, 2, 3.0)
        barrier(b, -2.0, dy0 - 0.9, 0.1)
        loose_planks(b, W / 2 + 1.0, -D / 2, 2)
        scatter(b, W + 4, D + 4, 12, 8)
        return b.finish(col, loc)

    walls = walls_rect(W, D)
    if stage == 1:
        # grelha de vigas sobre pedras
        for y in (dy0 + 0.1, -D / 2, 0.0, D / 2, dy1 - 0.1):
            b.box((dx1 - dx0, 0.2, 0.2), ((dx0 + dx1) / 2, y, 0.22), wood(rng, (0, 3, 3, 0)))
        for x in frange(dx0 + 0.1, dx1 - 0.1, (dx1 - dx0 - 0.2) / 5):
            b.box((0.2, dy1 - dy0, 0.2), (x, (dy0 + dy1) / 2, 0.42), wood(rng, (0, 3, 3, 0)))
            for y in (dy0 + 0.1, 0.0, dy1 - 0.1):
                b.rock(x, y, 0.18)
        for (x, y, h) in [(-W / 2, -D / 2, 2.0), (W / 2, -D / 2, 1.6), (-W / 2, D / 2, 2.0), (W / 2, D / 2, 2.0),
                          (dx0 + 0.1, dy0 + 0.1, 1.2), (dx0 + 0.1, dy1 - 0.1, 1.0), (0.0, D / 2, 1.5)]:
            b.box((0.18, 0.18, h), (x, y, 0.5 + h / 2), wood(rng, (1, 3, 2, 1)))
            b.box((0.24, 0.02, 0.24), (x, y - 0.1, 0.5 + h * 0.6), "Metal_Escuro")
        b.box((W + 0.2, 0.18, 0.2), (0, D / 2, 2.3), "Madeira_Media")
        b.box((0.18, D + 0.2, 0.2), (W / 2, 0, 2.4), "Madeira_Media")
        b.beam((W / 2, -D / 2 + 0.2, 0.6), (W / 2, -D / 2 + 1.4, 2.0), 0.1, 0.12, "Madeira_Media")
        b.box((1.2, 1.0, 0.5), (dx0 - 0.4, 0.2, 0.3), "Madeira_Velha", (0, 0, 0.1))  # tapume
        log_pile(b, -1.0, D / 2 + 1.7, 0.0, 3, 3.2)
        barrier(b, -0.6, dy0 - 0.7, 0.05)
        ramp(b, dy0 - 0.0, 1.5, 1.0, 0.55, 1.0, axis="y")
        loose_planks(b, W / 2 + 1.2, -D / 2 - 0.5, 2)
        scatter(b, W + 5, D + 5, 10, 8, keep_out=(W / 2 + 2.5, D / 2 + 2.3))
        return b.finish(col, loc)

    # piso (E2-E4)
    b.rng = random.Random(401)
    for x in frange(dx0 + 0.15, dx1 - 0.15, (dx1 - dx0 - 0.3) / 5):
        for y in (dy0 + 0.15, -D / 2, 0.0, D / 2):
            b.box((0.36, 0.36, fz - 0.25), (x, y, (fz - 0.25) / 2), "Concreto")
    deck(b, W, D, fz, x_range=(dx0, dx1), y_range=(dy0, dy1))
    b.rng = rng
    steps(b, -2.6, 1.1, dy0 - 0.02, fz)
    posts_x = frange(-W / 2, W / 2, W / 4)
    # estrutura pesada
    for x in posts_x:
        for y in (-D / 2, D / 2):
            b.box((0.2, 0.2, wh), (x, y, fz + wh / 2), "Madeira_Media")
    for y in (-D / 2 + 1.25, 0.0, D / 2 - 1.25):
        for x in (-W / 2, W / 2):
            b.box((0.18, 0.18, wh), (x, y, fz + wh / 2), "Madeira_Media")
    for sy in (-1, 1):
        b.box((W + 0.3, 0.22, 0.24), (0, sy * D / 2, top - 0.05), "Madeira_Escura")
    for sx in (-1, 1):
        b.box((0.22, D + 0.3, 0.24), (sx * W / 2, 0, top - 0.05), "Madeira_Escura")
        b.box((0.18, 0.18, rise), (sx * W / 2, 0, top + rise / 2), "Madeira_Media")

    if stage == 2:
        for x in (-W / 2, 0.0, W / 2):
            truss_web(b, x, D, top, rise)
        rafters(b, -W / 2 - ohx, W / 2 + ohx, D, top, rise, ohy, spacing=1.75)
        for (p, q) in [((-W / 2, -D / 2), (-W / 2 + 1.2, -D / 2)), ((W / 2, D / 2), (W / 2 - 1.2, D / 2)),
                       ((-W / 2, D / 2), (-W / 2, D / 2 - 1.2))]:
            b.beam((p[0], p[1], fz + 0.1), (q[0], q[1], top - 0.2), 0.1, 0.14, "Madeira_Clara")
        clad(b, walls["fundo"], fz - 0.1, fz + 1.6, urange=(0.5, 3.5), ragged=0.5, off=0.13)
        window(b, walls["fundo"], (4.4, 5.4, fz + 1.2, fz + 2.1), glass=False, off=0.15)
        # telheiro da serra (frente-direita)
        leanto(b, 0.4, W / 2 + 0.35, -D / 2 - 0.1, top - 0.3, 2.1, fz + 2.3, sg=-1,
               posts=(0.5, W / 2 + 0.2))
        b.box((2.2, 1.0, 0.85), (2.2, -D / 2 - 1.1, fz + 0.42), "Aco")
        saw_blade(b, (2.2, -D / 2 - 1.1, fz + 1.0), (0, 1, 0), r=0.55)
        b.box((0.5, 0.5, 0.5), (3.3, -D / 2 - 1.1, fz + 0.6), "Metal_Escuro")
        fence(b, [(W / 2 + 0.25, -D / 2 - 0.3), (W / 2 + 0.25, dy0 + 0.1)], h=0.9, z0=fz)
        sawhorse(b, 1.4, dy0 - 0.8, 0.2)
        steps(b, 0.9, 1.0, dy0 - 0.02, fz)
        log_pile(b, -1.0, D / 2 + 1.6, 0.0, 3, 3.2)
        barrier(b, -1.0, dy0 - 1.3, 0.05)
        barrier(b, 2.3, dy0 - 1.4, -0.1)
        crate(b, W / 2 - 0.6, -D / 2 - 0.5, 0.5, z=fz, r=0.2)
        b.rock(dx0 - 0.3, dy0 + 0.3, 0.25)
        b.rock(dx0 - 0.5, 0.8, 0.2)
        scatter(b, W + 5, D + 5, 6, 8, keep_out=(W / 2 + 2.5, D / 2 + 2.3))
        return b.finish(col, loc)

    # E3/E4
    ops = {"frente": [(2.6, 3.6, fz, fz + 2.1), (4.8, 5.8, fz + 1.1, fz + 2.0)],
           "dir":    [(1.9, 3.1, fz + 1.1, fz + 2.0)],
           "fundo":  [(1.5, 2.5, fz + 1.1, fz + 2.0), (4.5, 5.5, fz + 1.1, fz + 2.0)],
           "esq":    [(1.2, 3.8, fz + 0.9, fz + 1.4)]}
    for k, w in walls.items():
        gt = gable_top(w, D, top, rise) if k in ("dir", "esq") else None
        clad(b, w, fz - 0.1, top, ops[k], top=gt, off=0.13, weights=(3, 4, 2, 1), bw=(0.2, 0.32))
        for o in ops[k]:
            if o[2] <= fz + 0.01:
                door(b, w, o, off=0.17)
            elif k != "esq":
                window(b, w, o, off=0.18)
    # janela comprida da serraria (abertura de saida de tabuas)
    b.box((0.05, 2.6, 0.5), (-W / 2 - 0.05, -0.15, fz + 1.15), "Madeira_Escura")
    for w_ in (walls["frente"], walls["fundo"]):
        b.box((W + 0.3, 0.12, 0.2), (0, w_.p0.y + w_.n.y * 0.22, fz + 1.4), "Madeira_Escura")
    saw_blade(b, (-W / 2 - 0.24, 0.0, top + 0.75), (1, 0, 0), r=0.72)
    b.box((0.05, 1.6, 0.3), (-W / 2 - 0.22, 0, top - 0.25), "Placa")
    roof_mats = ("Zinco", "Zinco_Ferrugem", "Ferrugem_Escura", "Zinco_Verde")
    rafters(b, -W / 2 - ohx, W / 2 + ohx, D, top, rise, ohy, spacing=1.75)
    roof_sheets(b, -W / 2 - ohx, W / 2 + ohx, D, top, rise, ohy, mats=roof_mats,
                weights=(3, 4, 2, 3 if stage == 4 else 0))
    # alpendre na frente toda
    leanto(b, dx0 + 0.05, W / 2 + 0.4, -D / 2 - 0.1, top - 0.3, 2.2, fz + 2.45, sg=-1,
           posts=(dx0 + 0.15, -W / 2 - 0.1, -1.0, 1.2, W / 2 + 0.25))
    # esteira de toras com serra
    cy = -D / 2 - 1.15
    for x in frange(dx0 + 0.3, -0.6, 0.9):
        for sy in (-0.4, 0.4):
            b.box((0.1, 0.1, 0.65), (x, cy + sy, fz + 0.33), "Metal_Escuro")
    for sy in (-0.42, 0.42):
        b.box((-0.6 - dx0 - 0.2, 0.08, 0.14), ((dx0 + 0.2 - 0.6) / 2, cy + sy, fz + 0.7), "Aco")
    for x in frange(dx0 + 0.35, -0.7, 0.35):
        b.cyl((x, cy, fz + 0.72), 0.06, 0.8, "Zinco", 8, rot=(math.pi / 2, 0, 0))
    b.cyl((dx0 + 1.6, cy, fz + 0.95), 0.2, 2.6, "Casca", 10, rot=(0, math.pi / 2, 0))
    b.cyl((dx0 + 0.6, cy - 0.05, fz + 0.94), 0.19, 1.4, "Casca", 10, rot=(0, math.pi / 2, 0.05))
    b.box((0.6, 1.1, 0.9), (-0.6, cy, fz + 1.15), "Aco")
    saw_blade(b, (-0.45, cy, fz + 1.0), (1, 0, 0), r=0.45)
    # guarda-corpo do deck, chamine de tijolo, props
    fence(b, [(dx0 + 0.05, dy0 + 0.6), (dx0 + 0.05, dy1 - 0.05), (-W / 2 - 0.3, dy1 - 0.05)], h=0.95, z0=fz,
          pickets=False)
    fence(b, [(dx0 + 0.05, dy0 + 0.05), (-3.3, dy0 + 0.05)], h=0.95, z0=fz, pickets=False)
    fence(b, [(-1.9, dy0 + 0.05), (W / 2 + 0.25, dy0 + 0.05)], h=0.95, z0=fz, pickets=False)
    chx, chy = W / 2 + 0.45, 0.9
    b.box((0.75, 0.75, top + rise + 0.4), (chx, chy, (top + rise + 0.4) / 2), "Pedra")
    b.box((0.6, 0.6, 0.9), (chx, chy, top + rise + 0.85), "Tijolo")
    b.box((0.75, 0.75, 0.1), (chx, chy, top + rise + 1.32), "Concreto")
    pipeline(b, [(W / 2 + 0.1, -0.6, fz + 1.6), (W / 2 + 0.6, -0.6, fz + 1.6), (W / 2 + 0.6, 0.45, fz + 1.6)], 0.11)
    log_pile(b, -1.0, D / 2 + 1.6, 0.0, 3, 3.2)
    crate(b, 1.8, -D / 2 - 1.4, 0.6, z=fz, r=0.15)
    crate(b, 0.6, dy0 + 0.5, 0.5, z=fz, r=-0.2)
    barrel(b, 2.8, dy0 + 0.45, "Barril", z=fz)
    b.box((0.9, 0.6, 1.0), (3.2, -D / 2 - 0.5, fz + 0.5), "Metal_Escuro")  # motor
    b.cyl((3.2, -D / 2 - 0.85, fz + 0.6), 0.25, 0.1, "Ferrugem_Escura", 12, rot=(math.pi / 2, 0, 0))
    if stage == 4:
        water_tower(b, W / 2 + 2.0, D / 2 - 0.2, H=3.0)
        # grua de coluna com gancho
        gx, gy = dx0 + 0.25, dy0 + 0.25
        b.box((0.22, 0.22, 4.4), (gx, gy, fz + 2.2), "Madeira_Media")
        b.beam((gx, gy, fz + 4.2), (gx + 2.2, gy, fz + 4.2), 0.18, 0.2, "Madeira_Media", ext=0.2)
        b.beam((gx, gy, fz + 3.0), (gx + 1.2, gy, fz + 4.15), 0.12, 0.12, "Madeira_Escura")
        hx = gx + 1.9
        for i in range(10):
            b.box((0.05, 0.1, 0.12), (hx, gy, fz + 4.05 - i * 0.12), "Metal_Escuro", (0, 0, (i % 2) * 1.57))
        b.box((0.16, 0.1, 0.22), (hx, gy, fz + 2.75), "Aco")
        b.cyl((hx, gy, fz + 2.55), 0.12, 0.05, "Aco", 10, rot=(math.pi / 2, 0, 0))
        # segunda chamine metalica e caixas no telhado
        b.cyl((1.5, D / 2 - 1.0, top + rise), 0.16, 2.6, "Aco", 12)
        b.cyl((1.5, D / 2 - 1.0, top + rise + 1.35), 0.28, 0.12, "Metal_Escuro", 12, r2=0.06)
        for x in (-2.0, -0.6):
            b.box((0.45, 0.4, 0.35), (x, -0.9, top + rise * (1 - 0.9 / (D / 2)) + 0.35), "Zinco_Ferrugem")
        sawhorse(b, 1.0, dy0 - 0.9, 0.3)
        crate(b, W / 2 + 1.0, -D / 2 - 1.2, 0.55, r=0.4)
    scatter(b, W + 5, D + 5, 5, 8, keep_out=(W / 2 + 2.6, D / 2 + 2.4))
    return b.finish(col, loc)


# ============================================================ SUCATARIA
SC = dict(W=11.0, D=9.0, GX=14.5, GY=12.5)


def sucataria(stage, col, loc):
    W, D = SC["W"], SC["D"]
    b = B("Sucataria_" + NAMES5[stage], 5000 + stage)
    rng = b.rng
    b.ground(SC["GX"], SC["GY"])
    if stage == 0:
        stake_lot(b, W - 0.4, D - 0.4)
        tire_stack(b, W / 2 + 0.9, -D / 2 + 1.0, 3)
        scrap_pile(b, -W / 2 - 0.6, D / 2 - 1.0, 0.7, 12, hmax=0.4)
        barrel(b, W / 2 + 0.7, -D / 2 - 0.2, "Ferrugem_Escura", tipped=True)
        scatter(b, W + 2, D + 2, 12, 8)
        return b.finish(col, loc)

    # piso e muro (E1-E4)
    b.rng = random.Random(501)
    tiles(b, -W / 2 + 0.2, W / 2 - 0.2, -D / 2 + 0.2, D / 2 - 0.2, z=0.12, size=1.4,
          mats=("Concreto_Sujo", "Concreto_Escuro", "Concreto_Escuro"), holes=0.08)
    fence_panels(b, [(-W / 2, -D / 2), (-W / 2, D / 2), (W / 2, D / 2), (W / 2, -D / 2), (1.9, -D / 2)])
    fence_panels(b, [(-0.9, -D / 2), (-W / 2, -D / 2)])
    b.rng = rng
    for x in (-0.9, 1.9):
        b.box((0.2, 0.2, 2.4), (x, -D / 2, 1.2), "Ferrugem_Escura")
    gantry(b, [(-W / 2 + 0.7, D / 2 - 0.9), (-W / 2 + 0.7, -0.6)], 4.4, claw_t=0.45, claw_z=2.5)
    container(b, 2.3, D / 2 - 1.15, 0.0, "Container_Vermelho", L=4.2)
    # gerador
    gx, gy = -W / 2 + 1.0, -1.7
    b.box((1.2, 0.9, 1.1), (gx, gy, 0.12 + 0.55), "Aco")
    b.box((1.25, 0.95, 0.1), (gx, gy, 0.12 + 1.12), "Metal_Escuro")
    for i in range(5):
        b.box((0.9, 0.02, 0.05), (gx, gy - 0.46, 0.4 + i * 0.12), "Metal_Escuro")
    pipe(b, (gx + 0.3, gy, 1.2), (gx + 0.3, gy, 1.7), 0.05, "Metal_Escuro")

    if stage == 1:
        scrap_pile(b, -2.4, 1.5, 1.2, 45, z=0.12, hmax=0.8)
        scrap_pile(b, 1.0, -1.0, 0.9, 25, z=0.12, hmax=0.5)
        barrels(b, [(-W / 2 + 0.6, -D / 2 + 0.6), (-W / 2 + 1.2, -D / 2 + 0.6, True), (W / 2 - 0.6, 0.6),
                    (2.0, -D / 2 + 0.7)])
        tire_stack(b, W / 2 - 0.8, -D / 2 + 1.0, 3)
        tire_stack(b, -0.5, -D / 2 + 0.9, 2)
        pallet(b, 3.6, -1.5, z=0.12, r=0.3)
        crate(b, W / 2 - 0.8, 1.8, 0.6, z=0.12)
        crate(b, W / 2 - 0.8, 1.8, 0.45, z=0.72, r=0.4)
        b.box((0.7, 0.5, 1.4), (-W / 2 + 0.6, D / 2 - 2.4, 0.82), "Container_Azul")  # armario
        scatter(b, W + 2.5, D + 2.5, 8, 10, keep_out=(W / 2 + 0.3, D / 2 + 0.3))
        return b.finish(col, loc)

    # predio de processamento (direita-frente)
    bx0, bx1, by0, by1 = 0.8, 5.0, -3.6, 0.6
    zf, z2, zr = 0.15, 2.7, 5.0
    bw = walls_box(bx0, bx1, by0, by1)
    cols = [(x, y) for x in (bx0, (bx0 + bx1) / 2, bx1) for y in (by0, (by0 + by1) / 2, by1)
            if not (x == (bx0 + bx1) / 2 and y == (by0 + by1) / 2)]
    for (x, y) in cols:
        b.box((0.24, 0.24, zr), (x, y, zr / 2), "Ferrugem_Escura")
    for z in (z2, zr):
        for k, w in bw.items():
            b.box((w.L + 0.24, 0.2, 0.24), w.at(w.L / 2, 0, z - 0.12), "Ferrugem_Escura", (0, 0, w.ang))
    deck(b, 0, 0, z2, x_range=(bx0, bx1), y_range=(by0, by1), joists=False)
    # torre da tremonha sobre o telhado
    tx0, tx1, ty0, ty1 = 2.2, 3.7, -2.4, -0.9
    for x in (tx0, tx1):
        for y in (ty0, ty1):
            b.box((0.16, 0.16, 2.0), (x, y, zr + 1.0), "Ferrugem_Escura")
    for z in (zr + 1.0, zr + 2.0):
        for (p, q) in [((tx0, ty0), (tx1, ty0)), ((tx1, ty0), (tx1, ty1)), ((tx1, ty1), (tx0, ty1)),
                       ((tx0, ty1), (tx0, ty0))]:
            b.beam((p[0], p[1], z), (q[0], q[1], z), 0.12, 0.12, "Ferrugem_Escura", ext=0.12)
    b.beam((tx0, ty0, zr), (tx1, ty0, zr + 1.0), 0.08, 0.08, "Ferrugem_Escura")
    b.beam((tx1, ty1, zr), (tx1, ty0, zr + 1.0), 0.08, 0.08, "Ferrugem_Escura")
    # esteira inclinada
    c0, c1 = V((-3.4, -1.6, 0.4)), V((bx0 - 0.1, -1.6, 3.4))
    for sy in (-0.4, 0.4):
        b.beam(c0 + V((0, sy, 0)), c1 + V((0, sy, 0)), 0.1, 0.16, "Ferrugem_Escura")
    for t in (0.0, 0.35, 0.7):
        p = c0.lerp(c1, t)
        for sy in (-0.4, 0.4):
            b.box((0.1, 0.1, p.z), (p.x, p.y + sy, p.z / 2), "Ferrugem_Escura")
    # plataforma da prensa (embaixo da garra)
    px0, px1, py0, py1, pz = -4.3, -1.6, 0.2, 2.6, 1.2
    for x in (px0, px1):
        for y in (py0, py1):
            b.box((0.16, 0.16, pz), (x, y, pz / 2), "Ferrugem_Escura")
    deck(b, 0, 0, pz, x_range=(px0, px1), y_range=(py0, py1), joists=False, plank_w=0.2)
    b.beam((px1, py0, pz), (px1 + 1.5, py0 - 0.0, 0.12), 0.04, 0.9, "Ferrugem_Escura")  # rampa

    if stage == 2:
        sheet_clad(b, bw["fundo"], zf, z2, urange=(0.0, 2.6))
        sheet_clad(b, bw["dir"], zf, z2, urange=(0.0, 4.2), skip=0.3)
        sheet_clad(b, bw["frente"], zf, z2, urange=(2.5, 4.2))
        # telheiro pequeno a esquerda do predio
        sx0, sx1, sy0, sy1 = -0.8, 0.7, -3.6, -2.0
        sw_ = walls_box(sx0, sx1, sy0, sy1)
        for k in ("frente", "esq"):
            sheet_clad(b, sw_[k], 0.12, 2.2, [(0.4, 1.2, 0.12, 2.0)] if k == "frente" else (),
                       mats=["Container_Vermelho", "Zinco_Ferrugem", "Zinco"])
        for i, xx in enumerate(frange(sx0 - 0.1, sx1 + 0.1, 0.85)):
            b.sheet(0.9, sy1 - sy0 + 0.5, T((xx + 0.4, (sy0 + sy1) / 2, 2.35)) @ rotx(0.15),
                    rng.choice(["Zinco", "Zinco_Ferrugem"]))
        # meia cobertura no telhado
        for xx in frange(bx0, 2.8, 0.9):
            b.sheet(0.95, by1 - by0 + 0.4, T((xx + 0.45, (by0 + by1) / 2, zr + 0.1)) @ rotx(0.06),
                    rng.choice(["Zinco", "Zinco_Ferrugem", "Ferrugem_Escura"]))
        scrap_pile(b, -2.9, 1.4, 1.0, 35, z=pz, hmax=0.6)
        scrap_pile(b, -2.0, -2.6, 0.8, 20, z=0.12, hmax=0.5)
        container(b, W / 2 - 0.95, 1.9, math.pi / 2, "Container_Azul", L=2.6, Wd=1.5, H=1.6)
        barrels(b, [(-W / 2 + 0.6, -D / 2 + 0.6), (-W / 2 + 1.2, -D / 2 + 0.6, True), (-0.3, 1.0), (0.3, 1.2)])
        tire_stack(b, -0.5, -D / 2 + 0.9, 3)
        scatter(b, W + 2.5, D + 2.5, 6, 10, keep_out=(W / 2 + 0.3, D / 2 + 0.3))
        return b.finish(col, loc)

    # E3/E4
    ops = {"frente": [(1.3, 2.4, zf, zf + 2.2), (3.0, 3.8, z2 + 0.8, z2 + 1.6)],
           "dir": [(1.4, 2.4, z2 + 0.8, z2 + 1.6)],
           "fundo": [(1.2, 2.0, zf + 1.0, zf + 1.8)],
           "esq": [(1.7, 2.9, z2 + 0.4, z2 + 1.4), (0.3, 1.2, zf + 1.0, zf + 1.8)]}
    for k, w in bw.items():
        sheet_clad(b, w, zf, zr, ops[k], off=0.16)
        for o in ops[k]:
            if o[2] <= zf + 0.01:
                door(b, w, o, off=0.2, fm="Aco")
            elif not (k == "esq" and o[2] > z2):
                window(b, w, o, off=0.22, fm="Metal_Escuro")
    b.box((bx1 - bx0 + 0.4, by1 - by0 + 0.4, 0.12), ((bx0 + bx1) / 2, (by0 + by1) / 2, zr + 0.06), "Concreto_Escuro")
    for xx in frange(bx0 - 0.2, bx1 - 0.3, 0.9):
        b.sheet(0.95, by1 - by0 + 0.4, T((xx + 0.45, (by0 + by1) / 2, zr + 0.16)) @ rotx(0.04),
                rng.choice(["Zinco", "Zinco_Ferrugem", "Ferrugem_Escura"]))
    # tremonha fechada + funil
    tw = walls_box(tx0, tx1, ty0, ty1)
    for k, w in tw.items():
        sheet_clad(b, w, zr + 0.2, zr + 1.9, off=0.08, pw=(0.7, 0.8))
    res = bmesh.ops.create_cone(b.bm, cap_ends=True, cap_tris=False, segments=4, radius1=0.6, radius2=1.25,
                                depth=0.9, matrix=T(((tx0 + tx1) / 2, (ty0 + ty1) / 2, zr + 2.45)) @ rotz(math.pi / 4))
    b._assign(res['verts'], "Zinco_Ferrugem")
    # esteira com sucata
    b.beam(c0 + V((0, 0, 0.12)), c1 + V((0, 0, 0.12)), 0.05, 0.75, "Metal_Escuro")
    for i in range(14):
        p = c0.lerp(c1, (i + 0.5) / 14) + V((0, rng.uniform(-0.2, 0.2), 0.25))
        b.box((rng.uniform(0.15, 0.35), rng.uniform(0.1, 0.3), rng.uniform(0.06, 0.18)), p,
              rng.choice(["Ferrugem_Escura", "Aco", "Zinco_Ferrugem"]), (rng.uniform(-1, 1), 0.4, rng.uniform(0, 3)))
    scrap_pile(b, -2.9, 1.4, 1.1, 50, z=pz, hmax=0.9)
    b.box((1.2, 1.0, 1.0), (-1.8, -0.5, 0.62), "Aco")  # prensa
    b.box((1.3, 1.1, 0.25), (-1.8, -0.5, 1.25), "Amarelo_Sinal")
    # casinha da balanca/escritorio
    sx0, sx1, sy0, sy1 = -0.8, 0.7, -3.6, -2.0
    sw_ = walls_box(sx0, sx1, sy0, sy1)
    for k in ("frente", "esq", "fundo"):
        o = [(0.35, 1.15, 0.12, 2.0)] if k == "frente" else ()
        sheet_clad(b, sw_[k], 0.12, 2.25, o, mats=["Container_Vermelho", "Zinco_Ferrugem", "Zinco"])
        for oo in o:
            door(b, sw_[k], oo, off=0.1, fm="Aco")
    for xx in frange(sx0 - 0.15, sx1, 0.85):
        b.sheet(0.9, sy1 - sy0 + 0.5, T((xx + 0.42, (sy0 + sy1) / 2, 2.38)) @ rotx(0.15),
                rng.choice(["Zinco", "Zinco_Ferrugem"]))
    container(b, W / 2 - 0.95, 1.9, math.pi / 2, "Container_Azul", L=2.6, Wd=1.5, H=1.6)
    barrels(b, [(-W / 2 + 0.6, -D / 2 + 0.6), (-W / 2 + 1.2, -D / 2 + 0.6, True), (-0.3, 1.0), (0.3, 1.2),
                (W / 2 - 0.6, -D / 2 + 0.6)])
    tire_stack(b, -0.5, -D / 2 + 0.9, 3)
    if stage == 4:
        b.cyl((4.3, -0.2, zr + 2.2), 0.3, 4.4, "Zinco", 14)
        for zz in (1.0, 2.2, 3.4):
            b.cyl((4.3, -0.2, zr + zz), 0.33, 0.08, "Metal_Escuro", 14)
        b.cyl((4.3, -0.2, zr + 4.45), 0.38, 0.12, "Metal_Escuro", 14)
        b.box((0.7, 0.7, 1.2), ((tx0 + tx1) / 2, (ty0 + ty1) / 2, zr + 3.4), "Ferrugem_Escura")
        b.cyl(((tx0 + tx1) / 2, (ty0 + ty1) / 2, zr + 4.3), 0.22, 0.7, "Tijolo", 12)
        railing(b, [(bx0 - 0.1, by0 - 0.1), (bx1 + 0.1, by0 - 0.1), (bx1 + 0.1, by1 + 0.1), (bx0 - 0.1, by1 + 0.1),
                    (bx0 - 0.1, by0 - 0.1)], zr + 0.12)
        railing(b, [(px0, py0), (px0, py1), (px1, py1)], pz)
        railing(b, [(tx0 - 0.1, ty0 - 0.1), (tx1 + 0.1, ty0 - 0.1), (tx1 + 0.1, ty1 + 0.1)], zr + 2.0, h=0.8)
        sign(b, bw["frente"], 1.3, z2 + 1.2, 1.2, icon="reciclar")
        # tanque vertical
        tkx, tky = W / 2 - 0.8, -0.6
        b.cyl((tkx, tky, 1.25), 0.55, 2.2, "Zinco", 16)
        b.cyl((tkx, tky, 2.5), 0.57, 0.3, "Zinco_Ferrugem", 16, r2=0.2)
        pipeline(b, [(tkx, tky, 2.65), (tkx, tky, 3.1), (bx1 + 0.25, tky, 3.1)], 0.08)
        container(b, -1.0, D / 2 - 1.1, 0.0, "Container_Azul", L=3.4, Wd=1.6, H=1.7)
        container(b, 2.3, D / 2 - 1.15, 0.0, "Zinco", L=3.6, Wd=1.6, H=1.6, z=1.8)
        b.box((0.9, 0.6, 1.2), (bx1 + 0.0, by0 - 0.55, 0.72), "Container_Azul")
    scatter(b, W + 2.5, D + 2.5, 6, 10, keep_out=(W / 2 + 0.3, D / 2 + 0.3))
    return b.finish(col, loc)


# ============================================================ cena
def build_producao(spacing_x=17.0, y0=-36.0, dy=-18.0):
    setup_materials()
    root = get_col("Construcoes", bpy.context.scene.collection)
    out = []
    for i, (nome, fn) in enumerate([("Armazem", armazem), ("Madeireira", madeireira), ("Sucataria", sucataria)]):
        c = get_col(nome, root)
        for st in range(5):
            out.append(fn(st, c, (st * spacing_x, y0 + i * dy, 0)).name)
    return out
