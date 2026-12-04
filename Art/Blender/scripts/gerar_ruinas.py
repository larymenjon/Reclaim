# Ruínas e entulho mais realistas, aproveitando as plantas do gerar_ambiente.py (casa, sobrado,
# prédio, posto) mas trocando o que deixava tudo com cara de blocos:
#   - parede: uma casca contínua, com o topo quebrado em degraus de fiada de tijolo (antes eram
#     faixas de 22 cm com alturas soltas);
#   - reboco: lâmina dos dois lados que descasca perto da quebra e em manchas, mostrando o tijolo;
#   - entulho: pedaços irregulares com a foto concrete_debris sobre um monte, mais tijolos soltos;
#   - sem o disco de terra, os tufos de cilindro, a hera de bolhas e o mato de cartão (o terreno do
#     Unity e o cenário espalhado já cobrem isso).
# Os materiais seguem o manifesto environment_materials.json (famílias com foto do Poly Haven).
#
# Rodar no Blender (realismo.blend):
#   g = {}; exec(open(r".../gerar_ruinas.py", encoding="utf8").read(), g); g["exportar_ruinas"]()
import json
import math
import os

_HERE = r"F:\RECLAIM 2026\reclaim\Art\Blender\scripts"
exec(open(os.path.join(_HERE, "gerar_ambiente.py"), encoding="utf8").read(), globals())
from mathutils import noise as _noise  # noqa: E402

MAT_SPEC.update({
    "Entulho": ((0.15, 0.145, 0.135), 0.95, 0.0),
    # reboco velho e sujo: a foto já é clara, o branco puro estourava
    "Reboco": ((0.2, 0.185, 0.16), 0.95, 0.0),
    "Reboco_Azul": ((0.085, 0.12, 0.14), 0.95, 0.0),
})
FAMILIA.update({"Reboco": "Reboco", "Reboco_Azul": "Reboco", "Entulho": "Entulho"})

FIADA = 0.075  # altura de uma fiada de tijolo + argamassa


# ------------------------------------------------------------ parede contínua
def _prisma(b, Pf, Pb, mi):
    """Prisma de 8 vértices: Pf = 4 pontos da face da frente (base esq, base dir, topo dir, topo esq)
    e Pb os mesmos atrás."""
    bm = b.bm
    f = [bm.verts.new(p) for p in Pf]
    k = [bm.verts.new(p) for p in Pb]
    faces = [
        (f[0], f[1], f[2], f[3]), (k[1], k[0], k[3], k[2]),  # frente, trás
        (f[3], f[2], k[2], k[3]), (k[0], k[1], f[1], f[0]),  # topo, base
        (k[0], f[0], f[3], k[3]), (f[1], k[1], k[2], f[2]),  # lados
    ]
    for q in faces:
        try:
            bm.faces.new(q).material_index = mi
        except ValueError:
            pass


def ruin_wall(b, p0, p1, h, t, openings=(), m="Tijolo", plaster=None, collapse=0.6, strip=0.22, z0=0.0,
              ivy_n=0):
    rng = b.rng
    p0, p1 = V((p0[0], p0[1], 0)), V((p1[0], p1[1], 0))
    d = p1 - p0
    L = d.length
    u_ = d.normalized()
    nrm = V((-u_.y, u_.x, 0))
    n = max(2, int(L / 0.12))
    xs = [L * i / n for i in range(n + 1)]
    c = rng.uniform(0.15, 0.85) * L
    w = rng.uniform(0.15, 0.4) * L
    tijolo = m == "Tijolo"
    # altura nas divisas das colunas: passeio aleatório + rombo, em degraus de fiada no tijolo
    H, walk = [], 0.0
    for x in xs:
        walk = 0.8 * walk + rng.gauss(0, 0.09)
        hh = h * (1 - collapse * math.exp(-((x - c) / w) ** 2)) - abs(walk)
        if rng.random() < 0.04:
            hh *= rng.uniform(0.6, 0.9)
        hh = max(hh, 0.2)
        if tijolo:
            hh = round(hh / FIADA) * FIADA + rng.uniform(-0.01, 0.01)
        H.append(min(hh, h))
    mi = b.mi(m)

    def ponto(x, off, z):
        q = p0 + u_ * x + nrm * off
        return V((q.x, q.y, z0 + z))

    def vaos(k):
        """Trechos cheios (base, topo esq, topo dir) da coluna k, descontando portas e janelas."""
        xm = (xs[k] + xs[k + 1]) / 2
        hl, hr = H[k], H[k + 1]
        trechos = [(0.0, hl, hr)]
        for (o0, o1, zb, zt) in openings:
            if o0 <= xm <= o1:
                trechos = []
                if zb > 0.05:
                    trechos.append((0.0, min(zb, hl), min(zb, hr)))
                if min(hl, hr) > zt + 0.05:
                    trechos.append((zt, hl, hr))
        return trechos

    for k in range(n):
        x0, x1 = xs[k], xs[k + 1]
        for (a, tl, tr) in vaos(k):
            Pf = [ponto(x0, t / 2, a), ponto(x1, t / 2, a), ponto(x1, t / 2, tr), ponto(x0, t / 2, tl)]
            Pb = [ponto(x0, -t / 2, a), ponto(x1, -t / 2, a), ponto(x1, -t / 2, tr), ponto(x0, -t / 2, tl)]
            _prisma(b, Pf, Pb, mi)

    if plaster:
        mp = b.mi(plaster)
        for lado, semente in ((1, rng.uniform(0, 99)), (-1, rng.uniform(0, 99))):
            off = lado * (t / 2 + 0.012)
            esp = 0.022 * lado
            for k in range(n):
                x0, x1 = xs[k], xs[k + 1]
                # topo do reboco: cai abaixo da quebra; base: manchas descascadas embaixo
                lim = []
                for x, hh in ((x0, H[k]), (x1, H[k + 1])):
                    q = p0 + u_ * x
                    s = _noise.noise(V((q.x * 0.9, q.y * 0.9, semente)))
                    s2 = _noise.noise(V((q.x * 2.7, q.y * 2.7, semente + 5)))
                    topo = hh - 0.06 - max(0.0, s) * 0.9 - abs(s2) * 0.25
                    base = max(0.0, 0.25 + s2 * 0.9) * 0.6
                    if s < -0.35:  # mancha grande sem reboco
                        topo = base
                    lim.append((base, topo))
                for (a, tl, tr) in vaos(k):
                    bl, br = max(a, lim[0][0]), max(a, lim[1][0])
                    ul, ur = min(tl, lim[0][1]), min(tr, lim[1][1])
                    if ul - bl < 0.03 or ur - br < 0.03:
                        continue
                    Pf = [ponto(x0, off + esp / 2, bl), ponto(x1, off + esp / 2, br), ponto(x1, off + esp / 2, ur),
                          ponto(x0, off + esp / 2, ul)]
                    Pb = [ponto(x0, off - esp / 2, bl), ponto(x1, off - esp / 2, br), ponto(x1, off - esp / 2, ur),
                          ponto(x0, off - esp / 2, ul)]
                    if lado < 0:
                        Pf, Pb = Pb, Pf
                    _prisma(b, Pf, Pb, mp)


# ------------------------------------------------------------ entulho
def chunk(b, x, y, z, s, m):
    rng = b.rng
    m = "Entulho" if m in ("Concreto", "Concreto_Escuro") else m
    b.blob((x, y, z), (s * rng.uniform(0.8, 1.6), s * rng.uniform(0.7, 1.3), s * rng.uniform(0.35, 0.8)), m,
           rng.uniform(0, 6), 0.28, 1)


_rubble_orig = rubble


def rubble(b, x, y, rad, n, hmax=0.8, mats=("Concreto", "Concreto_Escuro", "Tijolo", "Reboco")):
    # monte de base (achatado e irregular) sob os pedaços soltos
    b.blob((x, y, hmax * 0.12), (rad * 1.9, rad * 1.7, hmax * 0.9), "Entulho", b.rng.uniform(0, 6), 0.18, 2)
    _rubble_orig(b, x, y, rad, n, hmax, mats)


def weeds(*a, **k):
    pass


def ivy(*a, **k):
    pass


def sblob(*a, **k):
    pass


def leafy(*a, **k):
    pass


def _sem_chao(self, *a, **k):
    pass


# ------------------------------------------------------------ exportação
def exportar_ruinas(nomes=None):
    setup_materials()
    for nome in ("Entulho",):
        if nome not in MATS:
            c, r, mt = MAT_SPEC[nome]
            mat = bpy.data.materials.get(nome) or bpy.data.materials.new(nome)
            mat.diffuse_color = (*c, 1)
            MATS[nome] = mat
    B.ground = _sem_chao
    pecas = [p for p in PECAS["Ruinas"]] + [p for p in PECAS["Sucata"] if p[0].startswith("Entulho")]
    col = bpy.data.collections.get("Ruinas_R") or bpy.data.collections.new("Ruinas_R")
    if col.name not in bpy.context.scene.collection.children:
        bpy.context.scene.collection.children.link(col)
    for o in list(col.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    usados, rel = set(), {}
    for nome, fn in pecas:
        if nomes and nome not in nomes:
            continue
        b = fn(nome)
        ob = b.finish(col, (0, 0, 0))
        uv_caixa_amb(ob)
        grupo = "Ruinas" if nome.startswith("Ruina") else "Sucata"
        bpy.ops.object.select_all(action="DESELECT")
        ob.select_set(True)
        bpy.context.view_layer.objects.active = ob
        bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, grupo, nome + ".fbx"), use_selection=True,
                                 apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                                 axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                                 mesh_smooth_type="FACE", use_mesh_modifiers=True, add_leaf_bones=False,
                                 use_tspace=True, path_mode="STRIP")
        usados.update(s.material for s in ob.material_slots if s.material)
        rel[nome] = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    # junta no manifesto do cenário sem apagar o que os outros scripts escreveram
    caminho = os.path.join(OUT, "environment_materials.json")
    with open(caminho, encoding="utf8") as f:
        dados = json.load(f)
    itens = {e["name"]: e for e in dados["items"]}
    with open(os.path.join(ASSETS, "Art", "Buildings", "buildings_materials.json"), encoding="utf8") as f:
        medias = {it["family"]: it["textureMean"] for it in json.load(f)["items"]}
    for e in _manifesto(usados)["items"]:
        if not e["cutout"]:
            e["textureMean"] = medias.get(e["family"], 0.3)
        itens[e["name"]] = e
    dados["items"] = sorted(itens.values(), key=lambda e: e["name"])
    with open(caminho, "w", encoding="utf8") as f:
        json.dump(dados, f, indent=1)
    return rel
