# Props e pilhas de sucata montados com peças escaneadas do Poly Haven (CC0): barreira de concreto,
# pneus, aros enferrujados, tambores, latões de lixo, hidrante, caixas de luz, botijão, galões,
# TV, gerador e sacos de lixo. Substitui as versões feitas de caixas do gerar_ambiente.py.
#
# Cada peça-fonte é reduzida uma vez (orçamento por peça) e posta com a base no chão; as composições
# copiam essas peças com posição/rotação/escala e saem num FBX só, com os materiais PH_ do
# importar_polyhaven (mesmo manifesto, mesmas texturas).
#
# Rodar no Blender (com o realismo.blend aberto e as coleções PH_<id> importadas):
#   g = {}; exec(open(r".../compor_sucata.py", encoding="utf8").read(), g); g["exportar_sucata"]()
import math
import os
import random
import re

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

_HERE = r"F:\RECLAIM 2026\reclaim\Art\Blender\scripts"
exec(open(os.path.join(_HERE, "importar_polyhaven.py"), encoding="utf8").read(), globals())

# peça-fonte: (coleção, regex dos objetos, triângulos alvo)
FONTES = {
    "barreira": ("PH_concrete_road_barrier_02", r".*", 1800),
    "pneu": ("PH_old_tyre", r".*", 900),
    "aro": ("PH_rusted_wheel_rim_01", r".*", 900),
    "latao": ("PH_metal_trash_can", r"metal_trash_can_rust", 1800),
    "hidrante": ("PH_fire_hydrant", r".*_aged$", 2000),
    "caixa_luz": ("PH_utility_box_01", r".*", 1200),
    "caixa_luz2": ("PH_utility_box_02", r".*", 1500),
    "saco": ("PH_trashbag", r".*", 900),
    "botijao": ("PH_propane_tank", r".*", 1000),
    "galao": ("PH_metal_jerrycan", r".*", 900),
    "tambor1": ("PH_Barrel_01", r".*", 1200),
    "tambor2": ("PH_Barrel_02", r".*", 1200),
    "tambor3": ("PH_barrel_03", r".*", 1200),
    "lata": ("PH_can_rusted", r".*", 250),
    "tv": ("PH_television_02", r".*", 900),
    "caixote_plastico": ("PH_plastic_crate_03", r".*", 1200),
    "gerador": ("PH_portable_generator", r".*", 2500),
    "caixote": ("PH_wooden_crate_01", r".*", 1500),
    "papelao": ("PH_cardboard_box_01", r".*", 600),
    "porta_aco": ("PH_rollershutter_door", r"rollershutter_door_graffiti", 600),
    "rocha": ("PH_rock_moss_set_02", r"rock_moss_set_02_rock10", 1200),
}

_cache = {}


def fonte(chave):
    """Malha da peça-fonte reduzida, centrada em XY e com a base em z = 0 (cacheada)."""
    if chave in _cache:
        return _cache[chave]
    colnome, rx, alvo = FONTES[chave]
    col = bpy.data.collections[colnome]
    pad = re.compile(rx)
    nomes = [o.name for o in col.objects if o.type == "MESH" and pad.fullmatch(o.name)]
    me = _juntar("F_" + chave, col, nomes)
    o = bpy.data.objects.new("F_" + chave, me)
    bpy.context.scene.collection.objects.link(o)
    tris = sum(len(p.vertices) - 2 for p in me.polygons)
    for _ in range(4):
        if tris <= alvo * 1.05:
            break
        mod = o.modifiers.new("dec", "DECIMATE")
        mod.ratio = alvo / tris
        mod.use_collapse_triangulate = True
        dg = bpy.context.evaluated_depsgraph_get()
        novo = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
        o.modifiers.clear()
        o.data = novo
        bpy.data.meshes.remove(me)
        me = novo
        tris = sum(len(p.vertices) - 2 for p in me.polygons)
    bpy.data.objects.remove(o, do_unlink=True)
    cs = [v.co for v in me.vertices]
    mn = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs)))
    mx = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
    me.transform(Matrix.Translation((-(mn.x + mx.x) / 2, -(mn.y + mx.y) / 2, -mn.z)))
    _cache[chave] = me
    return me


def dims(chave):
    me = fonte(chave)
    cs = [v.co for v in me.vertices]
    return Vector((max(c.x for c in cs) - min(c.x for c in cs), max(c.y for c in cs) - min(c.y for c in cs),
                   max(c.z for c in cs)))


class Composicao:
    def __init__(self, nome, semente=1):
        self.nome = nome
        self.rng = random.Random(semente)
        self.bm = bmesh.new()
        self.mats = []

    def por(self, chave, loc=(0, 0, 0), rot=(0, 0, 0), escala=1.0):
        """Copia a peça-fonte. rot em radianos (XYZ); a base da peça fica em loc.z antes de girar."""
        me = fonte(chave).copy()
        s = escala if isinstance(escala, (tuple, list)) else (escala, escala, escala)
        me.transform(Matrix.Translation(loc) @ Euler(rot).to_matrix().to_4x4() @
                     Matrix.Diagonal((s[0], s[1], s[2], 1)))
        mapa = []
        for m in me.materials:
            if m not in self.mats:
                self.mats.append(m)
            mapa.append(self.mats.index(m))
        for p in me.polygons:
            p.material_index = mapa[p.material_index] if mapa else 0
        self.bm.from_mesh(me)
        bpy.data.meshes.remove(me)

    def deitado(self, chave, x, y, ang, escala=1.0, eixo="x"):
        """Peça tombada de lado (tambor, botijão, latão): gira 90° e apoia no chão."""
        d = dims(chave) * escala
        if eixo == "x":
            self.por(chave, (x, y, d.y / 2), (math.pi / 2, 0, ang), escala)
        else:
            self.por(chave, (x, y, d.x / 2), (0, math.pi / 2, ang), escala)

    def malha(self):
        me = bpy.data.meshes.new(self.nome)
        self.bm.to_mesh(me)
        self.bm.free()
        for m in self.mats:
            me.materials.append(m)
        return me


# ------------------------------------------------------------ composições
def tambores(c):
    r = c.rng
    c.por("tambor1", (-0.3, 0.1, 0), (0, 0, r.uniform(0, 6)))
    c.por("tambor2", (0.3, 0.25, 0), (0, 0, r.uniform(0, 6)))
    c.por("tambor3", (0.05, -0.4, 0), (0, 0, r.uniform(0, 6)))
    c.deitado("tambor2", 0.9, -0.3, 0.4)
    c.por("lata", (0.55, 0.6, 0), (0, 0, 1.0))


def pilha_pneus(c):
    r = c.rng
    h = dims("pneu").y
    for i in range(5):
        c.por("pneu", (r.uniform(-0.05, 0.05), r.uniform(-0.05, 0.05), h / 2 + i * h * 0.92),
              (math.pi / 2 + r.uniform(-0.06, 0.06), r.uniform(-0.06, 0.06), r.uniform(0, 6)))
    for i in range(3):
        c.por("pneu", (0.7 + i * 0.05, -0.3 + i * 0.05, h / 2 + i * h * 0.92), (math.pi / 2, 0, r.uniform(0, 6)))
    c.por("pneu", (-0.55, 0.35, 0.28), (0.25, 0, 0.6))  # um encostado
    c.por("aro", (0.35, 0.6, 0), (math.pi / 2, 0, 0.3))


def barreira(c):
    c.por("barreira", (0, 0, 0))


def barreiras(c):
    r = c.rng
    L = dims("barreira").x
    c.por("barreira", (-L * 0.52, 0, 0), (0, 0, r.uniform(-0.05, 0.05)))
    c.por("barreira", (L * 0.52, 0.12, 0), (0, 0, r.uniform(0.08, 0.2)))
    c.por("barreira", (L * 1.35, 0.9, 0.22), (0, -1.35, 0.7))  # tombada
    c.por("saco", (-L * 0.2, 0.55, 0), (0, 0, 2))


def lixeiras(c):
    r = c.rng
    c.por("latao", (0, 0, 0), (0, 0, r.uniform(0, 6)))
    c.deitado("latao", 0.85, 0.2, 0.9)
    for i in range(3):
        c.por("saco", (r.uniform(-0.6, 0.6), r.uniform(0.4, 0.9), 0), (0, 0, r.uniform(0, 6)), r.uniform(0.85, 1.1))
    c.por("lata", (0.4, -0.5, 0), (math.pi / 2, 0, 1.2))


def hidrante(c):
    c.por("hidrante", (0, 0, 0))


def caixa_luz(c):
    c.por("caixa_luz2", (0, 0, 0))
    c.por("caixa_luz", (0.85, 0.05, 0), (0, 0, 0.05))


def botijoes(c):
    r = c.rng
    c.por("botijao", (0, 0, 0), (0, 0, r.uniform(0, 6)))
    c.por("botijao", (0.4, 0.1, 0), (0, 0, r.uniform(0, 6)))
    c.deitado("botijao", 0.1, 0.55, 1.4)
    c.por("galao", (-0.4, 0.2, 0), (0, 0, 0.3))
    c.por("galao", (-0.45, -0.25, 0), (0, 0, 1.9))


def sucata_metal(c):
    r = c.rng
    c.deitado("tambor1", -0.6, 0.3, 0.3)
    c.deitado("tambor3", 0.4, 0.9, 2.1)
    c.por("tambor2", (0.9, -0.6, 0), (0, 0, 1))
    for i in range(4):
        c.por("pneu", (r.uniform(-0.8, 0.8), r.uniform(-0.7, 0.7), i * 0.05),
              (math.pi / 2 + r.uniform(-1.7, -1.4), 0, r.uniform(0, 6)))
    for i in range(3):
        c.por("aro", (r.uniform(-0.7, 0.7), r.uniform(-0.7, 0.7), 0.3), (r.uniform(1.2, 1.9), 0, r.uniform(0, 6)))
    c.por("porta_aco", (0.0, -0.9, 0.05), (1.35, 0.1, 0.2), 0.85)
    # camada de cima: pneu deitado com tambor tombado por cima, encostado na porta
    c.por("pneu", (-0.05, 0.05, 0.08), (math.pi / 2, 0, 0.4))
    c.por("pneu", (-0.05, 0.05, 0.24), (math.pi / 2 + 0.08, 0, 1.4))
    c.por("tambor2", (-0.1, 0.0, 0.32 + 0.25), (math.pi / 2, 0.15, 0.8))
    for i in range(6):
        c.por("lata", (r.uniform(-0.9, 0.9), r.uniform(-0.9, 0.9), 0), (r.choice((0, math.pi / 2)), 0, r.uniform(0, 6)))
    c.por("galao", (1.3, 0.4, 0), (math.pi / 2, 0, 0.6))
    c.por("caixote_plastico", (-1.2, -0.7, 0), (0, 0, 0.5))


def sucata_eletro(c):
    r = c.rng
    c.por("gerador", (0.2, 0.3, 0), (0, 0, 0.4))
    c.por("tv", (-0.7, 0.4, 0), (0, 0, -0.3))
    c.por("tv", (-0.5, -0.5, 0.0), (math.pi / 2, 0, 1.0))
    c.deitado("caixa_luz", 0.9, -0.5, 1.9, eixo="y")
    for i in range(4):
        c.por("saco", (r.uniform(-0.8, 0.8), r.uniform(-0.8, 0.8), 0), (0, 0, r.uniform(0, 6)), r.uniform(0.8, 1.1))
    c.por("caixote_plastico", (1.1, 0.6, 0), (0, 0, 0.2))
    c.por("caixote_plastico", (1.1, 0.6, 0.27), (0, 0, 0.35))
    c.por("papelao", (-1.2, 0.9, 0), (0, 0, 0.8))
    for i in range(4):
        c.por("lata", (r.uniform(-0.9, 0.9), r.uniform(-0.9, 0.9), 0), (r.choice((0, math.pi / 2)), 0, r.uniform(0, 6)))


def sucata_carro(c):
    r = c.rng
    for i in range(4):
        c.por("pneu", (r.uniform(-0.8, 0.8), r.uniform(-0.8, 0.8), i * 0.04),
              (math.pi / 2 + r.uniform(-1.7, -1.4), 0, r.uniform(0, 6)))
    for i in range(4):
        c.por("aro", (r.uniform(-0.8, 0.8), r.uniform(-0.8, 0.8), 0.2), (r.uniform(1.3, 1.8), 0, r.uniform(0, 6)))
    c.por("pneu", (0.5, 0.2, 0), (math.pi / 2, 0, 0.3))
    c.por("aro", (0.5, 0.2, 0.0), (math.pi / 2, 0, 0.3), 1.35)
    c.por("porta_aco", (-0.3, 0.6, 0.05), (1.4, 0, 1.2), 0.8)
    c.deitado("tambor3", 1.2, -0.8, 0.6)
    c.por("galao", (-1.1, -0.9, 0), (0, 0, 0.9))
    c.por("galao", (-0.8, -1.1, 0), (math.pi / 2, 0, 2.3))


COMPOSICOES = {
    # nome no jogo: (função, pasta, semente)
    "Tambores": (tambores, "Props", 3),
    "Pilha_Pneus": (pilha_pneus, "Props", 5),
    "Barreira_Concreto": (barreiras, "Props", 7),
    "Barreira_Simples": (barreira, "Props", 1),
    "Lixeiras": (lixeiras, "Props", 11),
    "Hidrante": (hidrante, "Props", 1),
    "Caixa_Luz": (caixa_luz, "Props", 1),
    "Botijoes": (botijoes, "Props", 13),
    "Sucata_Metal": (sucata_metal, "Sucata", 17),
    "Sucata_Eletro": (sucata_eletro, "Sucata", 19),
    "Sucata_Carro": (sucata_carro, "Sucata", 23),
}


def exportar_sucata(nomes=None):
    import json
    _cache.clear()
    col_saida = bpy.data.collections.get("Sucata_R") or bpy.data.collections.new("Sucata_R")
    if col_saida.name not in bpy.context.scene.collection.children:
        bpy.context.scene.collection.children.link(col_saida)
    for o in list(col_saida.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    # manifesto atual (as peças do importar_polyhaven) + os materiais novos
    with open(MANIFESTO, encoding="utf8") as f:
        feitos = {e["name"]: e for e in json.load(f)["items"]}
    relatorio = {}
    for nome, (fn, pasta, semente) in COMPOSICOES.items():
        if nomes and nome not in nomes:
            continue
        c = Composicao(nome, semente)
        fn(c)
        me = c.malha()
        o = bpy.data.objects.new(nome, me)
        col_saida.objects.link(o)
        for i, m in enumerate(list(me.materials)):
            if m.name.startswith("PH_"):
                continue
            entrada = _texturas(m, feitos)
            novo_m = bpy.data.materials.get(entrada["name"]) or m.copy()
            novo_m.name = entrada["name"]
            me.materials[i] = novo_m
        for p in me.polygons:
            p.use_smooth = True
        relatorio[nome] = sum(len(p.vertices) - 2 for p in me.polygons)
        _exportar(o, os.path.join(RAIZ, pasta, nome + ".fbx"))
    with open(MANIFESTO, "w", encoding="utf8") as f:
        json.dump({"items": list(feitos.values())}, f, indent=1)
    for me in _cache.values():
        bpy.data.meshes.remove(me)
    _cache.clear()
    return relatorio
