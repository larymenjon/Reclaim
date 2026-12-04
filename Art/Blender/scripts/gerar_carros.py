# Carros abandonados com lataria lisa (no lugar dos carros de caixas do gerar_ambiente.py).
#
# A carroceria é um loft: seções transversais ao longo do comprimento (assoalho, saia, ombro na linha
# de cintura e a estufa dos vidros sobre a cabine), com caixas de roda recortadas, depois uma
# subdivisão Catmull-Clark para arredondar. Vidros, para-choques, faróis e lanternas são materiais
# próprios; manchas de ferrugem saem de um ruído 3D. Pneus e aros são os escaneados do Poly Haven
# (old_tyre, rusted_wheel_rim_01). A pintura usa a foto rusty_painted_metal (família Pintura).
#
# Rodar no Blender (realismo.blend):
#   g = {}; exec(open(r".../gerar_carros.py", encoding="utf8").read(), g); g["exportar_carros"]()
import json
import math
import os

import bmesh
import bpy
from mathutils import Vector, noise

_HERE = r"F:\RECLAIM 2026\reclaim\Art\Blender\scripts"
exec(open(os.path.join(_HERE, "compor_sucata.py"), encoding="utf8").read(), globals())
_tf = {}
exec(open(os.path.join(_HERE, "texturas_fotos.py"), encoding="utf8").read(), _tf)
MANIFESTO_AMB = os.path.join(RAIZ, "environment_materials.json")

# material: (família da foto, cor linear, metálico, suavidade)
MATS_CARRO = {
    "Carro_Azul": ("Lataria", (0.03, 0.06, 0.11), 0.3, 0.45),
    "Carro_Bege": ("Lataria", (0.25, 0.21, 0.14), 0.3, 0.4),
    "Carro_Verde": ("Lataria", (0.045, 0.08, 0.05), 0.3, 0.4),
    "Carro_Branco": ("Lataria", (0.36, 0.35, 0.32), 0.3, 0.45),
    "Carro_Vermelho": ("Lataria", (0.17, 0.025, 0.02), 0.3, 0.45),
    "Carro_Ferrugem": ("Ferrugem", (0.07, 0.04, 0.025), 0.2, 0.12),
    "Carro_Queimado": ("Ferrugem", (0.028, 0.022, 0.019), 0.1, 0.05),
    "Carro_Plastico": ("Concreto", (0.022, 0.022, 0.024), 0.0, 0.3),
    "Carro_Vidro": ("Concreto", (0.03, 0.04, 0.045), 0.0, 0.85),
    "Carro_Farol": ("Concreto", (0.35, 0.34, 0.3), 0.0, 0.8),
    "Carro_Lanterna": ("Concreto", (0.2, 0.02, 0.015), 0.0, 0.7),
}


def _escala(fam):
    return _tf["ESCALA"].get(fam, _tf["FOTOS"].get(fam, (None, 2.0))[1])


def _material(nome):
    m = bpy.data.materials.get(nome)
    if m is None:
        m = bpy.data.materials.new(nome)
        fam, cor, met, suav = MATS_CARRO[nome]
        m.diffuse_color = (*cor, 1)
        m.use_nodes = True
        b = m.node_tree.nodes.get("Principled BSDF")
        if b:
            b.inputs["Base Color"].default_value = (*cor, 1)
            b.inputs["Metallic"].default_value = met
            b.inputs["Roughness"].default_value = 1 - suav
    return m


def _manifesto_carros():
    with open(MANIFESTO_AMB, encoding="utf8") as f:
        dados = json.load(f)
    itens = {e["name"]: e for e in dados["items"]}
    for nome, (fam, cor, met, suav) in MATS_CARRO.items():
        itens[nome] = {"name": nome, "family": fam, "color": list(cor), "textureMean": 0.3,
                       "metallic": met, "smoothness": suav, "emission": [0, 0, 0],
                       "transparent": nome == "Carro_Vidro", "cutout": False}
    dados["items"] = sorted(itens.values(), key=lambda e: e["name"])
    with open(MANIFESTO_AMB, "w", encoding="utf8") as f:
        json.dump(dados, f, indent=1)


def _interp(pts, x):
    if x <= pts[0][0]:
        return pts[0][1]
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        if x <= x1:
            t = (x - x0) / (x1 - x0)
            t = t * t * (3 - 2 * t)  # suaviza as quebras do perfil
            return y0 + (y1 - y0) * t
    return pts[-1][1]


class Modelo:
    """Medidas de um carro (x = comprimento, frente em +x)."""

    def __init__(self, tipo="sedan"):
        self.tipo = tipo
        if tipo == "picape":
            self.L, self.W = 5.1, 1.86
            self.cintura = [(-2.55, 0.92), (-2.4, 1.02), (0.0, 1.04), (1.2, 1.0), (2.35, 0.9), (2.55, 0.72)]
            self.teto = [(-0.95, 0.0), (-0.85, 1.72), (0.45, 1.72), (1.15, 0.0)]  # x, altura (0 = sem estufa)
            self.rodas = (1.6, -1.55)
        elif tipo == "hatch":
            self.L, self.W = 3.95, 1.68
            self.cintura = [(-1.97, 0.86), (-1.85, 0.98), (0.0, 1.0), (0.95, 0.95), (1.8, 0.84), (1.97, 0.66)]
            self.teto = [(-1.85, 0.0), (-1.7, 1.42), (0.3, 1.46), (1.05, 0.0)]
            self.rodas = (1.3, -1.25)
        else:
            self.L, self.W = 4.55, 1.76
            self.cintura = [(-2.27, 0.8), (-2.12, 0.95), (-1.2, 0.98), (0.9, 0.96), (2.1, 0.84), (2.27, 0.66)]
            self.teto = [(-1.25, 0.0), (-0.6, 1.4), (0.45, 1.42), (1.2, 0.0)]
            self.rodas = (1.45, -1.35)
        self.R = 0.30   # raio do pneu escaneado
        self.chao = 0.30

    def belt(self, x):
        return _interp(self.cintura, x)

    def top(self, x):
        t = self.teto
        b = self.belt(x)
        if x <= t[0][0] or x >= t[-1][0]:
            return b
        if x < t[1][0]:
            k = (x - t[0][0]) / (t[1][0] - t[0][0])
            return b + (t[1][1] - b) * math.sin(k * math.pi / 2) ** 1.4
        if x <= t[2][0]:
            return t[1][1] + (t[2][1] - t[1][1]) * (x - t[1][0]) / (t[2][0] - t[1][0])
        k = (t[3][0] - x) / (t[3][0] - t[2][0])
        return b + (t[2][1] - b) * math.sin(k * math.pi / 2) ** 1.25

    def fundo(self, x):
        z = self.chao
        for xw in self.rodas:
            d = x - xw
            r = self.R + 0.08
            if abs(d) < r:
                z = max(z, self.R + math.sqrt(r * r - d * d) - 0.02)
        return z

    def meia_largura(self, x):
        u = abs(2 * x / self.L)
        return self.W / 2 * (1 - 0.16 * u ** 7)


def carroceria(md, mat_corpo, vidro=True):
    """Malha da lataria (antes da subdivisão). Devolve (bmesh, índices de material por nome)."""
    bm = bmesh.new()
    nomes = [mat_corpo, "Carro_Vidro" if vidro else "Carro_Queimado"]
    N = 44
    xs = [(-md.L / 2) + md.L * (i / (N - 1)) for i in range(N)]
    aneis = []
    for x in xs:
        hw = md.meia_largura(x)
        zb = md.fundo(x)
        be = md.belt(x)
        tp = md.top(x)
        estufa = tp > be + 0.04
        hr = hw * 0.8
        meio = [(0.0, zb), (hw - 0.1, zb), (hw, zb + 0.09), (hw + 0.01, (zb + be) / 2), (hw - 0.01, be - 0.05),
                (hw - 0.04, be)]
        if estufa:
            meio += [(hr + 0.02, tp - 0.06), (hr - 0.08, tp), (0.0, tp + 0.02)]
        else:
            meio += [((hw - 0.04) * 0.66, be + 0.012), ((hw - 0.04) * 0.33, be + 0.02), (0.0, be + 0.022)]
        anel = [(y, z) for (y, z) in meio] + [(-y, z) for (y, z) in reversed(meio[1:-1])]
        aneis.append([bm.verts.new((x, y, z)) for (y, z) in anel])
    n = len(aneis[0])
    vidro_i = set()
    for i in range(N - 1):
        x_med = (xs[i] + xs[i + 1]) / 2
        tem_estufa = md.top(x_med) > md.belt(x_med) + 0.04
        for j in range(n):
            a, b = aneis[i][j], aneis[i][(j + 1) % n]
            c, d = aneis[i + 1][(j + 1) % n], aneis[i + 1][j]
            f = bm.faces.new((a, b, c, d))
            f.material_index = 0
            # laterais da estufa (do ombro até a beira do teto) viram vidro: faixa 5 de cada lado
            if tem_estufa and j in (5, n - 6):
                f.material_index = 1
    # para-brisa e vigia: faixas inclinadas da estufa sobre o eixo
    bm.faces.ensure_lookup_table()
    for f in bm.faces:
        c = f.calc_center_median()
        if f.material_index == 0 and md.top(c.x) > md.belt(c.x) + 0.08 and c.z > md.belt(c.x) + 0.03:
            nz = f.normal.z
            if abs(f.normal.x) > 0.35 and nz < 0.93:
                f.material_index = 1
    # tampas das pontas
    bm.faces.new(list(reversed(aneis[0])))
    bm.faces.new(aneis[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm, nomes


def caixa(bm, tam, loc, mi, chanfro=0.025, rot_z=0.0):
    r = bmesh.ops.create_cube(bm, size=1.0)
    for v in r["verts"]:
        v.co = Vector((v.co.x * tam[0], v.co.y * tam[1], v.co.z * tam[2]))
        if rot_z:
            v.co.rotate(Euler((0, 0, rot_z)))
        v.co += Vector(loc)
    faces = list({f for v in r["verts"] for f in v.link_faces})
    for f in faces:
        f.material_index = mi
    if chanfro:
        edges = list({e for f in faces for e in f.edges})
        bmesh.ops.bevel(bm, geom=edges, offset=chanfro, segments=2, affect="EDGES", profile=0.5)


def montar_carro(nome, md, cor, semente=1, queimado=False, ferrugem=0.35, carga=False):
    rng = random.Random(semente)
    bm, nomes = carroceria(md, "Carro_Queimado" if queimado else cor, vidro=not queimado)
    me = bpy.data.meshes.new(nome + "_lat")
    bm.to_mesh(me)
    bm.free()
    for nm in nomes:
        me.materials.append(_material(nm))
    o = bpy.data.objects.new(nome + "_lat", me)
    bpy.context.scene.collection.objects.link(o)
    sub = o.modifiers.new("sub", "SUBSURF")
    sub.levels = 1
    sub.render_levels = 1
    dg = bpy.context.evaluated_depsgraph_get()
    liso = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.meshes.remove(me)

    bm = bmesh.new()
    bm.from_mesh(liso)
    for nm in ("Carro_Ferrugem", "Carro_Plastico", "Carro_Farol", "Carro_Lanterna"):
        if nm not in nomes:
            nomes.append(nm)
            liso.materials.append(_material(nm))
    idx = {nm: i for i, nm in enumerate(nomes)}
    # ferrugem: manchas de ruído na saia, nas pontas e nas bordas das caixas de roda
    off = Vector((rng.uniform(0, 50), rng.uniform(0, 50), rng.uniform(0, 50)))
    for f in bm.faces:
        if f.material_index != 0:
            continue
        c = f.calc_center_median()
        baixo = max(0.0, 1 - (c.z - md.chao) / 0.55)
        borda = max(0.0, abs(2 * c.x / md.L) - 0.75) * 2
        n = noise.noise(c * 2.3 + off) + 0.5 * noise.noise(c * 6.0 + off)
        if queimado:
            continue
        if n + ferrugem * (baixo + borda) * 1.2 > 0.8 + (1 - ferrugem) * 0.5:
            f.material_index = idx["Carro_Ferrugem"]
    # para-choques, faróis, lanternas, retrovisores
    L, hw = md.L, md.W / 2
    pc = "Carro_Ferrugem" if queimado else "Carro_Plastico"
    for s in (1, -1):
        caixa(bm, (0.16, md.W * 0.97, 0.2), (s * (L / 2 - 0.02), 0, md.chao + 0.2), idx[pc], 0.05)
        for ly in (1, -1):
            if s > 0:
                caixa(bm, (0.05, 0.34, 0.12), (L / 2 - 0.07, ly * (hw - 0.27), md.belt(L / 2 - 0.1) - 0.12),
                      idx["Carro_Queimado" if queimado else "Carro_Farol"], 0.015)
            else:
                caixa(bm, (0.05, 0.3, 0.13), (-L / 2 + 0.05, ly * (hw - 0.22), md.belt(-L / 2 + 0.1) - 0.1),
                      idx["Carro_Queimado" if queimado else "Carro_Lanterna"], 0.015)
    xr = md.teto[-1][0] - 0.12
    for ly in (1, -1):
        caixa(bm, (0.08, 0.16, 0.1), (xr, ly * (md.meia_largura(xr) + 0.07), md.belt(xr) + 0.08), idx[pc], 0.02)
    # UV em caixa, em metros / escala da família de cada material
    uv = bm.loops.layers.uv.get("UVMap") or bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        fam = MATS_CARRO[nomes[f.material_index]][0]
        e = _escala(fam)
        nrm = f.normal
        ax = max(range(3), key=lambda i: abs(nrm[i]))
        a, b = {2: (0, 1), 0: (1, 2), 1: (0, 2)}[ax]
        for lp in f.loops:
            lp[uv].uv = (lp.vert.co[a] / e, lp.vert.co[b] / e)
    if queimado:
        # sem pneus: a lataria desce até os aros
        bmesh.ops.translate(bm, verts=bm.verts, vec=(0, 0, -0.1))
    bm.to_mesh(liso)
    bm.free()

    c = Composicao(nome, semente)
    _juntar_malha(c, liso)
    bpy.data.meshes.remove(liso)
    # rodas: pneu escaneado + aro enferrujado; carros largados ficam com pneu murcho e meio afundado
    for xw in md.rodas:
        for ly in (1, -1):
            y = ly * (hw - 0.14)
            afunda = rng.uniform(0.02, 0.06)
            if not queimado:
                c.por("pneu", (xw, y, -afunda), (0, 0, rng.uniform(0, 0.2)), (1.0, 1.15, 0.95))
            z_aro = -0.02 if queimado else md.R - 0.2 - afunda * 0.6
            c.por("aro", (xw, y + ly * 0.01, z_aro), (0, 0, 0 if ly > 0 else math.pi))
    if carga:
        # carga amarrada sobre a tampa da caçamba (entre a cabine e a traseira)
        xb = md.teto[0][0]
        zb = md.belt(xb - 0.5)
        c.por("tambor3", (xb - 0.45, 0.4, zb), (0, 0, 0.4))
        c.por("caixote", (xb - 1.15, -0.35, zb), (0, 0, 0.2))
        c.por("pneu", (xb - 1.2, 0.45, zb + 0.08), (math.pi / 2, 0, 0))
    return c


def _juntar_malha(c, me):
    me2 = me.copy()
    mapa = []
    for m in me2.materials:
        if m not in c.mats:
            c.mats.append(m)
        mapa.append(c.mats.index(m))
    for p in me2.polygons:
        p.material_index = mapa[p.material_index]
    c.bm.from_mesh(me2)
    bpy.data.meshes.remove(me2)


CARROS = {
    # nome: (tipo, material da pintura, semente, queimado, ferrugem, carga)
    "Carro_Sedan_Azul": ("sedan", "Carro_Azul", 3, False, 0.35, False),
    "Carro_Sedan_Bege": ("sedan", "Carro_Bege", 5, False, 0.55, False),
    "Carro_Hatch_Vermelho": ("hatch", "Carro_Vermelho", 7, False, 0.45, False),
    "Carro_Hatch_Branco": ("hatch", "Carro_Branco", 9, False, 0.6, False),
    "Carro_Picape_Verde": ("picape", "Carro_Verde", 11, False, 0.5, True),
    "Carro_Queimado": ("sedan", "Carro_Azul", 13, True, 0.0, False),
}


def exportar_carros(nomes=None):
    import json as _json
    _cache.clear()
    _manifesto_carros()
    col_saida = bpy.data.collections.get("Carros_R") or bpy.data.collections.new("Carros_R")
    if col_saida.name not in bpy.context.scene.collection.children:
        bpy.context.scene.collection.children.link(col_saida)
    for o in list(col_saida.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    with open(MANIFESTO, encoding="utf8") as f:
        feitos = {e["name"]: e for e in _json.load(f)["items"]}
    rel = {}
    for nome, (tipo, cor, sem, queim, ferr, carga) in CARROS.items():
        if nomes and nome not in nomes:
            continue
        c = montar_carro(nome, Modelo(tipo), cor, sem, queim, ferr, carga)
        me = c.malha()
        o = bpy.data.objects.new(nome, me)
        col_saida.objects.link(o)
        for i, m in enumerate(list(me.materials)):
            if m.name.startswith("PH_") or m.name in MATS_CARRO:
                continue
            entrada = _texturas(m, feitos)
            novo = bpy.data.materials.get(entrada["name"]) or m.copy()
            novo.name = entrada["name"]
            me.materials[i] = novo
        for p in me.polygons:
            p.use_smooth = True
        rel[nome] = sum(len(p.vertices) - 2 for p in me.polygons)
        _exportar(o, os.path.join(RAIZ, "Props", nome + ".fbx"))
    with open(MANIFESTO, "w", encoding="utf8") as f:
        _json.dump({"items": list(feitos.values())}, f, indent=1)
    for me in _cache.values():
        bpy.data.meshes.remove(me)
    _cache.clear()
    return rel
