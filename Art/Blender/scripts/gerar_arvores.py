# Árvores realistas do Reclaim (substituem as de gerar_ambiente.py).
#
# Tronco com raízes, galhos em 3 níveis e casca fotográfica (T_Constr_Casca*, Poly Haven); copa
# feita de cartões do atlas T_Amb_Galhos (atlas_folhas.py: galhos com folhas fotografadas e
# agulhas modeladas). As normais da copa apontam para fora do centro dela, como em jogos de
# árvore "de verdade", e cada árvore sai com _LOD0 (perto) e _LOD1 (longe) no mesmo FBX: o Unity
# monta o LODGroup sozinho pelos nomes.
#
# Rodar no Blender (realismo.blend):
#   g = {}; exec(open(r".../gerar_arvores.py", encoding="utf8").read(), g); g["gerar_arvores"]()
import json
import math
import os
import random

import bmesh
import bpy
from mathutils import Matrix, Vector

RAIZ = r"F:\RECLAIM 2026\reclaim\Assets\Art\Environment"
PASTA_FBX = os.path.join(RAIZ, "Arvores")
MANIFESTO = os.path.join(RAIZ, "environment_materials.json")
COLECAO = "Arvores_R"

# metros por unidade de UV de cada casca (tiling do photo_tiling.json já aplicado no Unity)
UNIDADE_CASCA = {"Casca": 0.8, "Casca_Pinho": 2.0, "Casca_Morta": 1.0}

# células do atlas T_Amb_Galhos (UV com v para cima): u0, v0 de cada célula de 0.5
CELULAS = {0: (0.0, 0.5), 1: (0.5, 0.5), 2: (0.0, 0.0), 3: (0.5, 0.0)}
BASE_CELULA = 0.02 / 1.04  # a base do galho fica um pouco acima da borda de baixo
CELULAS_CAPIM = CELULAS

MATERIAIS = [  # entram no environment_materials.json
    {"name": "Galhos", "family": "Galhos", "color": [0.5, 0.5, 0.5], "textureMean": 0.5,
     "metallic": 0.0, "smoothness": 0.15, "transparent": False, "cutout": True},
    {"name": "Capim_Foto", "family": "Capim", "color": [0.5, 0.5, 0.5], "textureMean": 0.5,
     "metallic": 0.0, "smoothness": 0.1, "transparent": False, "cutout": True},
    {"name": "Casca", "family": "Casca", "color": [0.085, 0.07, 0.058], "textureMean": 0.3,
     "metallic": 0.0, "smoothness": 0.12, "transparent": False, "cutout": False},
    {"name": "Casca_Pinho", "family": "Casca_Pinho", "color": [0.075, 0.06, 0.05], "textureMean": 0.3,
     "metallic": 0.0, "smoothness": 0.12, "transparent": False, "cutout": False},
    {"name": "Casca_Morta", "family": "Casca_Morta", "color": [0.12, 0.115, 0.105], "textureMean": 0.3,
     "metallic": 0.0, "smoothness": 0.1, "transparent": False, "cutout": False},
]


# ================================================================ construtor

class Arvore:
    def __init__(self, casca):
        self.casca = casca
        self.bm = bmesh.new()  # casca
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.cartoes = []  # (base, dir, lado, largura, altura, celula, nivel)

    # ---- tubos
    def tubo(self, pts, raios, lados, flare=None):
        unidade = UNIDADE_CASCA[self.casca]
        voltas = max(1, round(2 * math.pi * raios[0] / unidade))
        aneis, v_acum = [], 0.0
        a_prev = None
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            if a_prev is None:
                a = d.orthogonal().normalized()
            else:  # transporte paralelo: evita torção dos anéis
                a = (a_prev - d * a_prev.dot(d)).normalized()
            a_prev = a
            b = d.cross(a)
            if i > 0:
                v_acum += (pts[i] - pts[i - 1]).length / unidade
            anel = []
            for k in range(lados + 1):
                th = k / lados * 2 * math.pi
                r = raios[i]
                if flare is not None:
                    r *= flare(i, th)
                anel.append((self.bm.verts.new(p + (a * math.cos(th) + b * math.sin(th)) * r),
                             (k / lados * voltas, v_acum)))
            aneis.append(anel)
        for i in range(len(aneis) - 1):
            for k in range(lados):
                q = (aneis[i][k], aneis[i][k + 1], aneis[i + 1][k + 1], aneis[i + 1][k])
                f = self.bm.faces.new([x[0] for x in q])
                f.smooth = True
                for lp, x in zip(f.loops, q):
                    lp[self.uv].uv = x[1]

    def cartao(self, base, d, lado, w, h, celula, nivel=0):
        self.cartoes.append((base.copy(), d.normalized(), lado.normalized(), w, h, celula, nivel))


def caminho(p0, d, comp, passos, wander, subir, rng):
    pts, p, d = [p0.copy()], p0.copy(), d.normalized()
    for _ in range(passos):
        d = (d + Vector((rng.gauss(0, wander), rng.gauss(0, wander), rng.gauss(0, wander) + subir))).normalized()
        p = p + d * (comp / passos)
        pts.append(p.copy())
    return pts


def ponto_em(pts, t):
    f = t * (len(pts) - 1)
    i = min(int(f), len(pts) - 2)
    return pts[i].lerp(pts[i + 1], f - i), (pts[i + 1] - pts[i]).normalized()


def girar(d, ang, rng):
    eixo = d.orthogonal().normalized()
    eixo = Matrix.Rotation(rng.uniform(0, 2 * math.pi), 3, d) @ eixo
    return (Matrix.Rotation(ang, 3, eixo) @ d).normalized()


# ================================================================ espécies

def folhosa(seed, altura=11.0, celulas=(0, 1), seca=0.08, galhos=9, copa_ini=0.4):
    rng = random.Random(seed)
    arv = Arvore("Casca")
    H = altura * rng.uniform(0.9, 1.1)
    r0 = 0.024 * H + rng.uniform(0, 0.05)
    inclin = Vector((rng.gauss(0, 0.05), rng.gauss(0, 0.05), 1)).normalized()
    tronco = caminho(Vector((0, 0, -0.3)), inclin, H * 0.92, 22, 0.03, 0.02, rng)
    raios = [r0 * (1 - 0.82 * (i / 22) ** 0.9) for i in range(23)]
    fase = rng.uniform(0, 6.28)

    def flare(i, th):
        z = tronco[i].z + 0.3
        return 1 + (0.7 + 0.25 * math.sin(5 * th + fase)) * math.exp(-z / 0.45)

    arv.tubo(tronco, raios, 14, flare)
    centro = Vector((0, 0, H * (copa_ini + 1) / 2 * 0.95))

    def raio_tronco(t):
        return r0 * (1 - 0.82 * t ** 0.9)

    ouro = math.radians(137.5)
    for k in range(galhos):
        t = copa_ini + (0.88 - copa_ini) * (k + rng.random() * 0.6) / galhos
        p, dt = ponto_em(tronco, t)
        az = k * ouro + rng.uniform(-0.3, 0.3)
        elev = math.radians(rng.uniform(25, 55)) + (t - copa_ini) * 0.5
        d = Vector((math.cos(az) * math.cos(elev), math.sin(az) * math.cos(elev), math.sin(elev)))
        L1 = H * rng.uniform(0.38, 0.55) * (1.15 - 0.6 * (t - copa_ini))
        g1 = caminho(p, d, L1, 9, 0.09, 0.05, rng)
        rb = raio_tronco(t) * rng.uniform(0.45, 0.6)
        arv.tubo(g1, [rb * (1 - 0.85 * i / 9) + 0.012 for i in range(10)], 8)
        filhos = rng.randint(5, 8)
        for j in range(filhos):
            tj = 0.28 + 0.68 * (j + rng.random() * 0.5) / filhos
            pj, dj = ponto_em(g1, tj)
            d2 = girar(dj, math.radians(rng.uniform(30, 60)), rng)
            d2 = (d2 + Vector((0, 0, 0.35))).normalized()
            L2 = L1 * rng.uniform(0.38, 0.55)
            g2 = caminho(pj, d2, L2, 5, 0.12, 0.06, rng)
            r2 = rb * (1 - 0.85 * tj) * 0.65 + 0.008
            arv.tubo(g2, [r2 * (1 - 0.8 * i / 5) + 0.004 for i in range(6)], 5)
            folhas_em(arv, g2, L2, 0.15, rng, celulas, seca, centro, 1)
        folhas_em(arv, g1, L1, 0.55, rng, celulas, seca, centro, 0)
    # guia no topo
    topo = tronco[-1]
    g = caminho(topo, Vector((0, 0, 1)), H * 0.12, 4, 0.1, 0.05, rng)
    arv.tubo(g, [raios[-1] * (1 - 0.7 * i / 4) for i in range(5)], 6)
    folhas_em(arv, tronco[int(len(tronco) * 0.8):] + g[1:], H * 0.3, 0.0, rng, celulas, seca, centro, 0)
    return arv, centro


def folhas_em(arv, pts, comp, t_ini, rng, celulas, seca, centro, nivel):
    n = max(2, int(comp / 0.26))
    for i in range(n):
        t = t_ini + (1 - t_ini) * (i + rng.random()) / n
        p, d = ponto_em(pts, min(t, 1.0))
        for _ in range(3 if t > 0.6 else 2):
            dc = girar(d, math.radians(rng.uniform(15, 70)), rng)
            dc = (dc + Vector((0, 0, rng.uniform(0.0, 0.6)))).normalized()
            lado = dc.cross(Vector((rng.gauss(0, 1), rng.gauss(0, 1), rng.gauss(0, 1)))).normalized()
            s = rng.uniform(1.3, 1.9)
            cel = 2 if rng.random() < seca else rng.choice(celulas)
            arv.cartao(p - dc * 0.08, dc, lado, s, s, cel, nivel)


def pinheiro(seed, altura=14.0):
    rng = random.Random(seed)
    arv = Arvore("Casca_Pinho")
    H = altura * rng.uniform(0.85, 1.15)
    r0 = 0.016 * H + 0.04
    tronco = caminho(Vector((0, 0, -0.3)), Vector((rng.gauss(0, 0.02), rng.gauss(0, 0.02), 1)), H, 24, 0.012, 0.01, rng)
    raios = [r0 * (1 - 0.93 * i / 24) for i in range(25)]
    fase = rng.uniform(0, 6.28)

    def flare(i, th):
        z = tronco[i].z + 0.3
        return 1 + (0.45 + 0.2 * math.sin(4 * th + fase)) * math.exp(-z / 0.4)

    arv.tubo(tronco, raios, 12, flare)
    centro = Vector((0, 0, H * 0.55))
    copa_ini = rng.uniform(0.18, 0.3) * H
    z = 1.2
    while z < H - 0.4:
        t = z / H
        p, _ = ponto_em(tronco, t)
        n = rng.randint(4, 6)
        az0 = rng.uniform(0, 6.28)
        for k in range(n):
            az = az0 + k * 2 * math.pi / n + rng.uniform(-0.3, 0.3)
            if z < copa_ini:  # galhos secos quebrados embaixo
                if rng.random() < 0.5:
                    d = Vector((math.cos(az), math.sin(az), rng.uniform(-0.2, 0.1))).normalized()
                    g = caminho(p, d, rng.uniform(0.3, 1.0), 3, 0.15, -0.05, rng)
                    arv.tubo(g, [0.025, 0.018, 0.012, 0.006], 4)
                continue
            rel = (z - copa_ini) / max(H - copa_ini, 1)
            L = (1 - rel) ** 0.9 * H * 0.3 + 0.5 + rng.uniform(-0.2, 0.3)
            elev = math.radians(rng.uniform(-8, 12) + 25 * rel)
            d = Vector((math.cos(az) * math.cos(elev), math.sin(az) * math.cos(elev), math.sin(elev)))
            g = caminho(p, d, L, 6, 0.05, -0.07 * (1 - rel), rng)
            rb = max(0.02, raios[int(t * 24)] * 0.35)
            arv.tubo(g, [rb * (1 - 0.8 * i / 6) + 0.006 for i in range(7)], 5)
            m = max(2, int(L / 0.3))
            for i in range(m):
                tt = 0.2 + 0.8 * (i + rng.random() * 0.5) / m
                pc, dc = ponto_em(g, min(tt, 1))
                dc = (dc + Vector((rng.gauss(0, 0.25), rng.gauss(0, 0.25), rng.gauss(0, 0.15)))).normalized()
                lado = dc.cross(Vector((0, 0, 1)))
                if lado.length < 0.1:
                    lado = Vector((1, 0, 0))
                lado = (Matrix.Rotation(rng.uniform(-1.0, 1.0), 3, dc) @ lado.normalized())
                s = rng.uniform(1.3, 1.8) * (0.75 + 0.45 * (1 - rel))
                arv.cartao(pc - dc * 0.1, dc, lado, s * 0.9, s, 3)
        z += rng.uniform(0.42, 0.62)
    # ponta
    topo, _ = ponto_em(tronco, 1.0)
    for k in range(5):
        az = k * 1.256 + rng.uniform(-0.2, 0.2)
        dc = Vector((math.cos(az) * 0.35, math.sin(az) * 0.35, 1)).normalized()
        arv.cartao(topo - Vector((0, 0, 0.9)), dc, Vector((-math.sin(az), math.cos(az), 0)), 0.7, 1.1, 3)
    return arv, centro


def morta(seed, altura=10.0):
    rng = random.Random(seed)
    arv = Arvore("Casca_Morta")
    H = altura * rng.uniform(0.85, 1.1)
    r0 = 0.02 * H + 0.03
    tronco = caminho(Vector((0, 0, -0.3)), Vector((rng.gauss(0, 0.08), rng.gauss(0, 0.08), 1)), H * 0.8, 18, 0.05, 0.0, rng)
    raios = [r0 * (1 - 0.75 * i / 18) for i in range(19)]
    fase = rng.uniform(0, 6.28)

    def flare(i, th):
        z = tronco[i].z + 0.3
        return 1 + (0.6 + 0.3 * math.sin(4 * th + fase)) * math.exp(-z / 0.4)

    arv.tubo(tronco, raios, 12, flare)
    for k in range(rng.randint(5, 8)):
        t = rng.uniform(0.35, 0.95)
        p, _ = ponto_em(tronco, t)
        az = k * 2.4 + rng.uniform(-0.4, 0.4)
        d = Vector((math.cos(az), math.sin(az), rng.uniform(0.3, 1.2))).normalized()
        quebrado = rng.random() < 0.35
        L1 = H * rng.uniform(0.25, 0.45) * (0.45 if quebrado else 1)
        g1 = caminho(p, d, L1, 7, 0.14, 0.04, rng)
        rb = r0 * (1 - 0.75 * t) * 0.55
        arv.tubo(g1, [rb * (1 - (0.45 if quebrado else 0.88) * i / 7) + 0.008 for i in range(8)], 7)
        if quebrado:
            continue
        for j in range(rng.randint(3, 5)):
            pj, dj = ponto_em(g1, rng.uniform(0.3, 0.9))
            d2 = (girar(dj, math.radians(rng.uniform(25, 55)), rng) + Vector((0, 0, 0.3))).normalized()
            g2 = caminho(pj, d2, L1 * rng.uniform(0.3, 0.5), 4, 0.2, 0.05, rng)
            arv.tubo(g2, [rb * 0.4 + 0.006, rb * 0.3, rb * 0.18, 0.008, 0.004], 4)
            for _ in range(rng.randint(2, 3)):  # gravetos
                p3, d3 = ponto_em(g2, rng.uniform(0.4, 1))
                g3 = caminho(p3, girar(d3, 0.6, rng), rng.uniform(0.3, 0.7), 2, 0.3, 0.05, rng)
                arv.tubo(g3, [0.007, 0.004, 0.002], 3)
    return arv, Vector((0, 0, H * 0.6))


def muda(seed):
    arv, c = folhosa(seed, altura=3.0, galhos=5, copa_ini=0.3)
    return arv, c


# ================================================================ malha final

def cartoes_bm(arv, centro, fracao=1.0, escala=1.0, rng=None, capim=False):
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    normais = []
    lista = arv.cartoes
    if fracao < 1.0:
        rng = rng or random.Random(1)
        lista = [c for c in lista if rng.random() < fracao]
    for base, d, lado, w, h, cel, nivel in lista:
        w *= escala
        h *= escala
        u0, v0 = (CELULAS_CAPIM if capim else CELULAS)[cel]
        b = base - d * (h * BASE_CELULA)
        # leve dobra no meio: 2 quads por lado
        meio_off = d.cross(lado).normalized() * (0.08 * w)
        cantos = [
            (b - lado * w / 2, (u0, v0)), (b + lado * w / 2, (u0 + 0.5, v0)),
            (b + d * h / 2 + meio_off - lado * w / 2, (u0, v0 + 0.25)),
            (b + d * h / 2 + meio_off + lado * w / 2, (u0 + 0.5, v0 + 0.25)),
            (b + d * h - lado * w / 2, (u0, v0 + 0.5)), (b + d * h + lado * w / 2, (u0 + 0.5, v0 + 0.5)),
        ]
        frente = [bm.verts.new(c[0]) for c in cantos]
        tras = [bm.verts.new(c[0]) for c in cantos]  # verso com vértices próprios
        for quad in ((0, 1, 3, 2), (2, 3, 5, 4)):
            for vs, ordem in ((frente, quad), (tras, tuple(reversed(quad)))):
                f = bm.faces.new([vs[i] for i in ordem])
                for lp, i in zip(f.loops, ordem):
                    lp[uv].uv = cantos[i][1]
                    if capim:
                        n = Vector((0, 0, 1))
                    else:
                        n = (cantos[i][0] - centro)
                        n.z *= 0.6
                        n = (n.normalized() * 0.8 + Vector((0, 0, 0.35))).normalized()
                    normais.append(n)
    return bm, normais


def montar_objeto(nome, arv, centro, col, lod=0):
    """Junta casca + cartões em um objeto com 2 materiais e normais customizadas na copa."""
    bm_casca = arv.bm.copy()
    me_c = bpy.data.meshes.new(nome + "_casca")
    bm_casca.to_mesh(me_c)
    bm_casca.free()
    if lod == 1:  # casca simplificada
        tmp = bpy.data.objects.new("tmp", me_c)
        col.objects.link(tmp)
        mod = tmp.modifiers.new("dec", "DECIMATE")
        mod.ratio = 0.35
        dg = bpy.context.evaluated_depsgraph_get()
        me_c = bpy.data.meshes.new_from_object(tmp.evaluated_get(dg))
        bpy.data.objects.remove(tmp)
    bm_f, normais_f = cartoes_bm(arv, centro, fracao=0.5 if lod else 1.0, escala=1.3 if lod else 1.0)
    me = bpy.data.meshes.new(nome)
    bm = bmesh.new()
    bm.from_mesh(me_c)
    n_casca_loops = sum(len(f.loops) for f in bm.faces)
    for f in bm.faces:
        f.material_index = 0
    off = len(bm.verts)
    uvl = bm.loops.layers.uv.active or bm.loops.layers.uv.new("UVMap")
    uvf = bm_f.loops.layers.uv.active
    bm_f.verts.ensure_lookup_table()
    bm_f.verts.index_update()
    novos = [bm.verts.new(v.co) for v in bm_f.verts]
    for f in bm_f.faces:
        nf = bm.faces.new([novos[v.index] for v in f.verts])
        nf.material_index = 1
        for lp, lf in zip(nf.loops, f.loops):
            lp[uvl].uv = lf[uvf].uv
    bm_f.free()
    bm.to_mesh(me)
    # normais: casca suave do próprio mesh; copa com as normais calculadas
    me.update()
    cn = [Vector(me.corner_normals[i].vector) for i in range(len(me.loops))]
    normais = cn[:n_casca_loops] + normais_f
    me.normals_split_custom_set([tuple(n) for n in normais])
    bm.free()
    o = bpy.data.objects.new(nome, me)
    col.objects.link(o)
    return o


def _material(nome):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome)
    return m


# ================================================================ capim

def capim(seed):
    rng = random.Random(seed)
    arv = Arvore("Casca")
    for k in range(3):
        az = k * math.pi / 3 + rng.uniform(-0.2, 0.2)
        lado = Vector((math.cos(az), math.sin(az), 0))
        h = rng.uniform(0.6, 0.85)
        cel = rng.choice((0, 1, 2)) if seed % 3 else 3
        arv.cartao(Vector((rng.uniform(-0.1, 0.1), rng.uniform(-0.1, 0.1), -0.02)), Vector((0, 0, 1)), lado, h * 1.05, h, cel)
    return arv


# ================================================================ geração e exportação

ESPECIES = [
    ("Arvore_Folhosa_A", lambda: folhosa(101, 12, (0, 1))),
    ("Arvore_Folhosa_B", lambda: folhosa(202, 10, (1,), galhos=8)),
    ("Arvore_Folhosa_C", lambda: folhosa(303, 13.5, (0,), galhos=10, copa_ini=0.45)),
    ("Arvore_Outono_A", lambda: folhosa(404, 11, (2,), seca=0.0)),
    ("Pinheiro_A", lambda: pinheiro(11, 15)),
    ("Pinheiro_B", lambda: pinheiro(22, 11)),
    ("Pinheiro_C", lambda: pinheiro(33, 17)),
    ("Arvore_Morta_A", lambda: morta(7, 10)),
    ("Arvore_Morta_B", lambda: morta(8, 8)),
    ("Muda_A", lambda: muda(55)),
    ("Muda_B", lambda: pinheiro(66, 3.2)),
]


def _limpar_colecao():
    col = bpy.data.collections.get(COLECAO)
    if col is None:
        col = bpy.data.collections.new(COLECAO)
        bpy.context.scene.collection.children.link(col)
    for o in list(col.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    return col


def gerar_arvores(exportar=True):
    col = _limpar_colecao()
    for nome_m in ("Galhos", "Capim_Foto", "Casca", "Casca_Pinho", "Casca_Morta"):
        _material(nome_m)
    feitos = {}
    x = 0.0
    for nome, fn in ESPECIES:
        arv, centro = fn()
        objs = []
        for lod in (0, 1):
            o = montar_objeto("%s_LOD%d" % (nome, lod), arv, centro, col, lod)
            o.data.materials.append(bpy.data.materials[arv.casca])
            o.data.materials.append(bpy.data.materials["Galhos"])
            o.location.x = x
            objs.append(o)
        feitos[nome] = [len(o.data.polygons) for o in objs]
        x += 12
        if exportar:
            _exportar(nome, objs)
    for k in range(4):
        nome = "Capim_%s" % "ABCD"[k]
        arv = capim(k)
        bm, normais = cartoes_bm(arv, Vector((0, 0, 0)), capim=True)
        me = bpy.data.meshes.new(nome)
        bm.to_mesh(me)
        bm.free()
        me.normals_split_custom_set([tuple(n) for n in normais])
        me.materials.append(_material("Capim_Foto"))
        o = bpy.data.objects.new(nome, me)
        col.objects.link(o)
        o.location = (k * 2, -6, 0)
        feitos[nome] = len(me.polygons)
        if exportar:
            _exportar(nome, [o])
    _manifesto()
    return feitos


def _exportar(nome, objs):
    os.makedirs(PASTA_FBX, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    locs = [o.location.copy() for o in objs]
    for o in objs:
        o.location = (0, 0, 0)
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(PASTA_FBX, nome + ".fbx"), use_selection=True, object_types={"MESH"},
        apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        mesh_smooth_type="OFF", use_mesh_modifiers=True, add_leaf_bones=False, path_mode="STRIP")
    for o, l in zip(objs, locs):
        o.location = l


def _manifesto():
    with open(MANIFESTO, encoding="utf8") as f:
        dados = json.load(f)
    por_nome = {i["name"]: i for i in dados["items"]}
    for m in MATERIAIS:
        por_nome[m["name"]] = dict(m)
    dados["items"] = list(por_nome.values())
    with open(MANIFESTO, "w", encoding="utf8") as f:
        json.dump(dados, f, indent=1, ensure_ascii=False)
