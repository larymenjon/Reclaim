# Fogueira em 4 etapas: E0 lote, E1 fundação (roda de pedras), E2 estrutura (lenha montada,
# apagada) e E3 completa (lenha queimando, brasas, bancos de tronco, tripé com panela).
# As chamas e a luz não são malha: o Unity põe partículas e uma luz no prefab.
# Rodar dentro do Blender: exec(open(caminho, encoding="utf8").read(), g); g["build_fogueira"]()
import os
_HERE = r"F:\RECLAIM 2026\reclaim\Art\Blender\scripts"
exec(open(os.path.join(_HERE, "gerar_producao.py"), encoding="utf8").read(), globals())

MAT_SPEC.update({
    "Cinza_Fogueira": ((0.12, 0.115, 0.11), 1.00, 0.0),
    "Carvao":         ((0.018, 0.016, 0.015), 0.90, 0.0),
    "Brasa":          ((0.9, 0.28, 0.04), 0.60, 0.0),
})

NAMES4 = ["E0_Lote", "E1_Fundacao", "E2_Estrutura", "E3_Completa"]
R_ANEL = 0.62  # raio da roda de pedras


def _emissao_brasa():
    m = bpy.data.materials.get("Brasa")
    bsdf = next(n for n in m.node_tree.nodes if n.bl_idname == "ShaderNodeBsdfPrincipled")
    bsdf.inputs["Emission Color"].default_value = (1.0, 0.32, 0.05, 1)
    bsdf.inputs["Emission Strength"].default_value = 4.0


def stone_ring(b, r=R_ANEL, n=13, two_rows=True):
    rng = b.rng
    for k in range(n):
        a = 2 * math.pi * (k + rng.uniform(-0.15, 0.15)) / n
        s = rng.uniform(0.2, 0.27)
        b.blob((math.cos(a) * r, math.sin(a) * r, s * 0.32), (s * 1.25, s, s * 0.75), "Pedra", a, 0.14)
    if two_rows:
        for k in range(n - 4):
            a = 2 * math.pi * (k + 0.5) / (n - 4)
            s = rng.uniform(0.15, 0.2)
            b.blob((math.cos(a) * r * 0.98, math.sin(a) * r * 0.98, 0.3), (s * 1.2, s, s * 0.7), "Pedra", a, 0.14)


def pit(b, burnt):
    """cova rasa no meio do anel: terra escura, ou cinza com carvão se já queimou"""
    rng = b.rng
    b.cyl((0, 0, 0.012), R_ANEL * 0.88, 0.024, "Cinza_Fogueira" if burnt else "Terra", segs=20)
    if burnt:
        for _ in range(14):
            a, d = rng.uniform(0, 6.3), rng.uniform(0, R_ANEL * 0.7)
            s = rng.uniform(0.05, 0.1)
            b.blob((math.cos(a) * d, math.sin(a) * d, 0.03), (s, s * 0.8, s * 0.5),
                   rng.choice(["Carvao", "Carvao", "Brasa"]), a, 0.2, 0)


def teepee(b, burning):
    """lenha em pirâmide: troncos apoiados no centro"""
    rng = b.rng
    n = 7
    for k in range(n):
        a = 2 * math.pi * (k + rng.uniform(-0.2, 0.2)) / n
        base = V((math.cos(a) * 0.42, math.sin(a) * 0.42, 0.04))
        top = V((math.cos(a + 0.5) * 0.05, math.sin(a + 0.5) * 0.05, rng.uniform(0.62, 0.75)))
        r = rng.uniform(0.045, 0.06)
        if burning:
            # metade de baixo queimada: carvão até perto do topo, ponta de madeira
            mid = base.lerp(top, rng.uniform(0.55, 0.75))
            _log(b, base, mid, r, "Carvao")
            _log(b, mid, top, r * 0.85, "Casca")
        else:
            _log(b, base, top, r, rng.choice(["Casca", "Madeira_Media"]))
    # gravetos e palha no miolo
    for _ in range(9):
        a = rng.uniform(0, 6.3)
        p = V((math.cos(a) * 0.18, math.sin(a) * 0.18, 0.05))
        q = V((-math.cos(a) * 0.05, -math.sin(a) * 0.05, rng.uniform(0.15, 0.3)))
        b.beam(p, q, 0.018, 0.018, "Carvao" if burning else "Madeira_Clara")
    if burning:
        for _ in range(10):
            a, d = rng.uniform(0, 6.3), rng.uniform(0, 0.22)
            s = rng.uniform(0.06, 0.11)
            b.blob((math.cos(a) * d, math.sin(a) * d, 0.06), (s, s * 0.8, s * 0.55), "Brasa", a, 0.25, 0)


def _log(b, p, q, r, m, segs=7):
    p, q = V(p), V(q)
    d = q - p
    rot = V((0, 0, 1)).rotation_difference(d).to_euler()
    b.cyl(tuple((p + q) / 2), r, d.length, m, segs=segs, rot=tuple(rot))


def log_seat(b, x, y, ang, L=1.3, r=0.17):
    """banco de tronco deitado, com cortes claros nas pontas"""
    d = V((math.cos(ang), math.sin(ang), 0)) * (L / 2)
    c = V((x, y, r * 0.85))
    _log(b, c - d, c + d, r, "Casca", segs=10)
    for sgn in (-1, 1):
        e = c + d * sgn * 1.0
        _log(b, e - d * 0.012 * sgn, e + d * 0.012 * sgn, r * 0.92, "Madeira_Clara", segs=10)


def stump(b, x, y, r=0.2, h=0.42):
    b.cyl((x, y, h / 2), r, h, "Casca", segs=10)
    b.cyl((x, y, h + 0.008), r * 0.92, 0.016, "Madeira_Clara", segs=10)


def firewood(b, x, y, ang, rows=3):
    rng = b.rng
    d = V((math.cos(ang), math.sin(ang), 0))
    nrm = V((-d.y, d.x, 0))
    for row in range(rows):
        for k in range(rows - row + 1):
            off = (k - (rows - row) / 2) * 0.15
            c = V((x, y, 0.07 + row * 0.125)) + nrm * off
            L = rng.uniform(0.55, 0.7)
            _log(b, c - d * L / 2, c + d * L / 2, 0.065, rng.choice(["Casca", "Madeira_Media"]))


def tripod(b, h=1.35, spread=0.55):
    rng = b.rng
    top = V((0, 0, h))
    for k in range(3):
        a = 2 * math.pi * k / 3 + 0.4
        b.beam((math.cos(a) * spread, math.sin(a) * spread, 0.0), top, 0.04, 0.04, "Madeira_Escura", 0.08)
    b.beam(top, (0, 0, 0.78), 0.012, 0.012, "Metal_Escuro")
    b.cyl((0, 0, 0.66), 0.17, 0.22, "Metal_Escuro", segs=12, r2=0.15)
    b.cyl((0, 0, 0.775), 0.15, 0.01, "Ferrugem_Escura", segs=12)


def fogueira(stage, col, loc):
    b = B("Fogueira_" + NAMES4[stage], 900 + stage)
    rng = b.rng
    b.ground(3.4, 3.4, edge=0.3)
    if stage == 0:
        stake_lot(b, 1.6, 1.6)
        for k in range(6):  # pedras juntadas num canto
            b.blob((0.9 + rng.uniform(-0.2, 0.2), -0.9 + rng.uniform(-0.2, 0.2), 0.08),
                   (0.26, 0.22, 0.17), "Pedra", rng.uniform(0, 6), 0.15)
        firewood(b, -0.9, 0.85, 0.6, rows=2)
        b.cyl((0, 0, 0.01), R_ANEL * 0.95, 0.02, "Terra", segs=20)
    elif stage == 1:
        pit(b, False)
        stone_ring(b, two_rows=False)
        firewood(b, -1.05, 0.75, 0.5, rows=2)
        for k in range(3):
            b.blob((1.0 + k * 0.2, -0.9, 0.08), (0.24, 0.2, 0.16), "Pedra", k, 0.15)
    elif stage == 2:
        pit(b, False)
        stone_ring(b)
        teepee(b, False)
        firewood(b, -1.1, 0.75, 0.5, rows=3)
        log_seat(b, 0.0, -1.25, 0.0)
    else:
        pit(b, True)
        stone_ring(b)
        teepee(b, True)
        tripod(b)
        log_seat(b, 0.0, -1.3, 0.0)
        log_seat(b, -1.22, 0.25, math.radians(78))
        stump(b, 1.15, 0.55)
        stump(b, 0.85, 1.05, 0.17, 0.36)
        firewood(b, -0.85, 1.05, 0.9, rows=3)
        b.box((0.28, 0.2, 0.18), (1.25, -0.75, 0.09), "Madeira_Media", (0, 0, 0.4))  # caixote
        b.cyl((1.3, -0.3, 0.15), 0.15, 0.3, "Zinco", segs=12, r2=0.17)  # balde
        b.cyl((1.3, -0.3, 0.29), 0.14, 0.01, "Vidro", segs=12)  # agua
    for _ in range(4):
        a = rng.uniform(0, 6.3)
        b.rock(math.cos(a) * 1.45, math.sin(a) * 1.45, rng.uniform(0.06, 0.1))
    return b.finish(col, loc)


def build_fogueira(x0=0.0, y=-90.0, spacing_x=6.0):
    setup_materials()
    _emissao_brasa()
    root = get_col("Construcoes", bpy.context.scene.collection)
    c = get_col("Fogueira", root)
    return [fogueira(st, c, (x0 + st * spacing_x, y, 0)).name for st in range(4)]
