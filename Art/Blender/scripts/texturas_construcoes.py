# Texturas e UVs das construções do Reclaim.
#
# Gera texturas que repetem sem emenda (ruído por FFT é periódico por construção), em tons de
# cinza: o Unity multiplica pela cor do material, então uma textura serve a várias cores.
# Cada família tem albedo (_A) e normal map (_N). Depois mapeia UV em caixa, em escala de mundo,
# com o veio da madeira seguindo o lado mais comprido de cada face.
#
# Uso no Blender (com gerar_casas.py / gerar_producao.py já executados):
#   exec(open(r".../texturas_construcoes.py", encoding="utf-8").read())
#   gerar_texturas(r"F:/RECLAIM 2026/reclaim/Assets/Art/Buildings/Textures")
#   aplicar_em_tudo()

import math
import os

import bmesh
import bpy
import numpy as np

TEX_SIZE = 512

# Família de textura de cada material, e quantos metros a textura cobre.
FAMILIA = {
    "Madeira_Clara": "Madeira", "Madeira_Media": "Madeira", "Madeira_Escura": "Madeira",
    "Madeira_Velha": "Madeira", "Casca": "Casca",
    "Zinco": "Metal", "Zinco_Ferrugem": "Metal", "Ferrugem_Escura": "Metal", "Zinco_Verde": "Metal",
    "Metal_Escuro": "Metal", "Aco": "Metal", "Barril": "Metal", "Container_Vermelho": "Metal",
    "Container_Azul": "Metal", "Amarelo_Sinal": "Metal", "Tinta_Vermelha": "Metal", "Tinta_Branca": "Metal",
    "Placa": "Metal",
    "Concreto": "Concreto", "Concreto_Escuro": "Concreto", "Concreto_Sujo": "Concreto",
    "Tijolo": "Tijolo", "Pedra": "Pedra", "Terra": "Terra", "Grama": "Grama", "Planta": "Grama",
    "Saco": "Tecido", "Corda": "Tecido",
    "Cinza_Fogueira": "Terra", "Brasa": "Terra",
}
ESCALA = {  # metros cobertos por uma repetição da textura
    "Madeira": 1.2, "Casca": 0.8, "Metal": 2.0, "Concreto": 2.5, "Tijolo": 1.0,
    "Pedra": 1.0, "Terra": 3.0, "Grama": 2.0, "Tecido": 0.5,
}
FORCA_NORMAL = {
    "Madeira": 0.5, "Casca": 2.5, "Metal": 0.6, "Concreto": 1.0, "Tijolo": 2.5,
    "Pedra": 2.0, "Terra": 1.5, "Grama": 1.2, "Tecido": 1.5,
}

_rng = np.random.default_rng(7)


def _noise(n, beta=2.0, fx=1.0, fy=1.0, seed=None):
    """Ruído 1/f^beta periódico em [0,1]. fx/fy > 1 encolhem as manchas naquele eixo."""
    rng = np.random.default_rng(seed) if seed is not None else _rng
    white = rng.standard_normal((n, n))
    ky = np.fft.fftfreq(n)[:, None] * fy
    kx = np.fft.fftfreq(n)[None, :] * fx
    k = np.sqrt(kx * kx + ky * ky)
    k[0, 0] = 1.0
    spec = np.fft.fft2(white) / (k ** (beta / 2.0))
    spec[0, 0] = 0.0
    out = np.real(np.fft.ifft2(spec))
    out -= out.min()
    return out / max(out.max(), 1e-6)


def _grid(n):
    v, u = np.mgrid[0:n, 0:n] / n
    return u, v


def _madeira(n):
    u, v = _grid(n)
    warp = _noise(n, 2.2, fx=1.0, fy=0.12, seed=11) * 3.0
    linhas = np.sin(2 * math.pi * (u * 22 + warp))
    veio = 0.5 + 0.5 * np.sign(linhas) * np.abs(linhas) ** 0.35
    fibras = _noise(n, 1.0, fx=1.0, fy=0.04, seed=12)
    manchas = _noise(n, 2.6, seed=13)
    desgaste = np.clip((_noise(n, 2.4, seed=14) - 0.55) * 3, 0, 1)
    alb = 0.62 + 0.14 * veio + 0.12 * fibras + 0.14 * (manchas - 0.5) + 0.12 * desgaste
    # Nós: alguns círculos escuros que tiram o veio do lugar.
    rng = np.random.default_rng(15)
    for _ in range(3):
        cx, cy, r = rng.random(), rng.random(), 0.018 + rng.random() * 0.02
        dx = np.minimum(np.abs(u - cx), 1 - np.abs(u - cx))
        dy = np.minimum(np.abs(v - cy), 1 - np.abs(v - cy)) * 0.55
        d = np.sqrt(dx * dx + dy * dy) / r
        alb *= 1 - 0.45 * np.exp(-d * d) - 0.12 * np.exp(-(d - 1.6) ** 2 * 3)
    alt = 0.85 * veio + 0.15 * _noise(n, 2.0, fx=1.0, fy=0.1, seed=16)
    return alb, alt


def _casca(n):
    u, v = _grid(n)
    warp = _noise(n, 2.0, fx=1.0, fy=0.2, seed=21) * 2.0
    sulcos = np.abs(np.sin(2 * math.pi * (u * 9 + warp)))
    rug = _noise(n, 1.4, seed=22)
    alb = 0.45 + 0.4 * sulcos ** 0.6 + 0.15 * (rug - 0.5)
    return alb, 0.7 * sulcos ** 0.6 + 0.3 * rug


def _metal(n):
    escorrido = _noise(n, 1.8, fx=1.0, fy=0.08, seed=31)   # manchas que descem
    manchas = _noise(n, 2.5, seed=32)
    poros = _noise(n, 1.3, seed=33)
    sujeira = np.clip((manchas - 0.45) * 2.2, 0, 1)
    alb = 0.78 + 0.16 * (escorrido - 0.5) - 0.22 * sujeira + 0.04 * (poros - 0.5)
    pits = np.clip((poros - 0.82) * 6, 0, 1) * sujeira
    alb -= 0.15 * pits
    return alb, 0.7 * manchas + 0.3 * (1 - pits)


def _concreto(n):
    graos = _noise(n, 0.9, seed=41)
    manchas = _noise(n, 2.6, seed=42)
    rachas_base = _noise(n, 2.0, seed=43)
    rachas = np.exp(-((rachas_base - 0.5) / 0.006) ** 2) * np.clip((manchas - 0.35) * 3, 0, 1)
    furos = np.clip((graos - 0.85) * 8, 0, 1)
    alb = 0.74 + 0.08 * (graos - 0.5) + 0.2 * (manchas - 0.5) - 0.3 * rachas - 0.12 * furos
    return alb, 1 - 0.8 * rachas - 0.5 * furos + 0.2 * manchas


def _tijolo(n):
    u, v = _grid(n)
    linhas, colunas = 14, 4
    row = np.floor(v * linhas)
    uu = u * colunas + 0.5 * (row % 2)
    col = np.floor(uu)
    fu, fv = uu - col, v * linhas - row
    junta_u, junta_v = 0.035 * colunas / 1.0, 0.09
    argamassa = (fu < junta_u) | (fv < junta_v)
    rng = np.random.default_rng(51)
    tons = rng.random((linhas, colunas + 1)) * 0.25
    tom = tons[row.astype(int) % linhas, col.astype(int) % (colunas + 1)]
    sujo = _noise(n, 2.2, seed=52)
    grao = _noise(n, 0.5, seed=53)
    alb = 0.72 + tom - 0.12 + 0.12 * (sujo - 0.5) + 0.08 * (grao - 0.5)
    alb = np.where(argamassa, 1.0 + 0.05 * (grao - 0.5), alb)
    alt = np.where(argamassa, 0.0, 0.8 + 0.2 * grao)
    return alb, alt


def _pedra(n):
    a = _noise(n, 2.2, seed=61)
    b = _noise(n, 0.8, seed=62)
    alb = 0.7 + 0.25 * (a - 0.5) + 0.1 * (b - 0.5)
    return alb, 0.6 * a + 0.4 * b


def _terra(n):
    torroes = _noise(n, 1.6, seed=71)
    grande = _noise(n, 2.8, seed=72)
    pedrinhas = np.clip((_noise(n, 1.0, seed=73) - 0.75) * 5, 0, 1)
    alb = 0.72 + 0.16 * (torroes - 0.5) + 0.2 * (grande - 0.5) + 0.25 * pedrinhas
    return alb, 0.5 * torroes + 0.5 * pedrinhas


def _grama(n):
    folhas = _noise(n, 0.7, fx=2.5, fy=0.6, seed=81)
    tufos = _noise(n, 2.2, seed=82)
    seca = np.clip((_noise(n, 2.6, seed=83) - 0.55) * 3, 0, 1)
    alb = 0.68 + 0.25 * (folhas - 0.5) + 0.18 * (tufos - 0.5) + 0.2 * seca
    return alb, 0.6 * folhas + 0.4 * tufos


def _tecido(n):
    u, v = _grid(n)
    k = 48
    trama = 0.5 + 0.25 * np.sin(2 * math.pi * u * k) * np.sign(np.sin(2 * math.pi * v * k / 2))
    trama += 0.25 * np.sin(2 * math.pi * v * k) * np.sign(np.sin(2 * math.pi * u * k / 2))
    sujo = _noise(n, 2.4, seed=91)
    alb = 0.7 + 0.15 * (trama - 0.5) + 0.2 * (sujo - 0.5)
    return alb, trama


GERADORES = {
    "Madeira": _madeira, "Casca": _casca, "Metal": _metal, "Concreto": _concreto, "Tijolo": _tijolo,
    "Pedra": _pedra, "Terra": _terra, "Grama": _grama, "Tecido": _tecido,
}


def _normal(alt, forca):
    dx = (np.roll(alt, -1, axis=1) - np.roll(alt, 1, axis=1)) * 0.5
    dy = (np.roll(alt, -1, axis=0) - np.roll(alt, 1, axis=0)) * 0.5
    nx, ny, nz = -dx * forca, -dy * forca, np.ones_like(alt)
    ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    return np.stack([nx / ln * 0.5 + 0.5, ny / ln * 0.5 + 0.5, nz / ln * 0.5 + 0.5], axis=-1)


def _salvar(nome, rgb, pasta, linear):
    n = rgb.shape[0]
    img = bpy.data.images.get(nome)
    if img is not None:
        bpy.data.images.remove(img)
    img = bpy.data.images.new(nome, n, n, alpha=False)
    if linear:
        img.colorspace_settings.name = "Non-Color"
    px = np.ones((n, n, 4), dtype=np.float32)
    px[..., :3] = np.flipud(rgb)  # Blender guarda de baixo para cima
    img.pixels.foreach_set(px.ravel())
    caminho = os.path.join(pasta, nome + ".png")
    img.filepath_raw = caminho
    img.file_format = "PNG"
    img.save()
    return img


MEDIAS = {}


def gerar_texturas(pasta, n=TEX_SIZE):
    os.makedirs(pasta, exist_ok=True)
    for fam, fn in GERADORES.items():
        alb, alt = fn(n)
        alb = np.clip(alb, 0.05, 1.0)
        alt = (alt - alt.min()) / max(np.ptp(alt), 1e-6)
        # A textura está em espaço sRGB: a média que importa é a linear, que multiplica a cor.
        MEDIAS[fam] = float(np.mean(alb ** 2.2))
        _salvar("T_Constr_%s_A" % fam, np.repeat(alb[..., None], 3, axis=2), pasta, False)
        _salvar("T_Constr_%s_N" % fam, _normal(alt, FORCA_NORMAL[fam] * 4.0 * n / 512), pasta, True)
    return dict(MEDIAS)


def uv_caixa(obj):
    """UV por projeção em caixa, em metros/ESCALA da família do material de cada face."""
    me = obj.data
    bm = bmesh.new()
    bm.from_mesh(me)
    uv = bm.loops.layers.uv.get("UVMap") or bm.loops.layers.uv.new("UVMap")
    mats = [s.material.name if s.material else "" for s in obj.material_slots]
    for f in bm.faces:
        mname = mats[f.material_index] if f.material_index < len(mats) else ""
        fam = FAMILIA.get(mname)
        escala = ESCALA.get(fam, 2.0)
        nrm = f.normal
        ax = max(range(3), key=lambda i: abs(nrm[i]))
        a, b = {2: (0, 1), 0: (1, 2), 1: (0, 2)}[ax]
        # O veio (eixo V da textura) acompanha o lado mais comprido da face.
        if fam in ("Madeira", "Casca"):
            longo = max(f.edges, key=lambda e: e.calc_length())
            d = longo.verts[1].co - longo.verts[0].co
            if abs(d[a]) > abs(d[b]):
                a, b = b, a
        # Deslocamento por peça, para tábuas vizinhas não repetirem o mesmo pedaço.
        off = (hash((round(f.calc_center_median()[0], 1), round(f.calc_center_median()[1], 1))) % 97) / 97.0
        for lp in f.loops:
            co = lp.vert.co
            lp[uv].uv = (co[a] / escala + off, co[b] / escala)
    bm.to_mesh(me)
    bm.free()


def materiais_com_textura(pasta):
    """Liga as texturas nos materiais do Blender (para conferir no render)."""
    for m in bpy.data.materials:
        fam = FAMILIA.get(m.name)
        if fam is None or not m.use_nodes:
            continue
        nt = m.node_tree
        bsdf = next(n for n in nt.nodes if n.bl_idname == "ShaderNodeBsdfPrincipled")
        for n in [n for n in nt.nodes if n.name.startswith("RC_")]:
            nt.nodes.remove(n)
        cor = list(bsdf.inputs["Base Color"].default_value)
        m["cor_base"] = cor[:3]
        alb = nt.nodes.new("ShaderNodeTexImage")
        alb.name = "RC_Alb"
        alb.image = bpy.data.images.get("T_Constr_%s_A" % fam)
        mult = nt.nodes.new("ShaderNodeMix")
        mult.name = "RC_Mult"
        mult.data_type = "RGBA"
        mult.blend_type = "MULTIPLY"
        mult.inputs[0].default_value = 1.0
        media = max(MEDIAS.get(fam, 0.5), 0.05)
        # Entradas 6 e 7 são A e B do tipo cor (os nomes se repetem nos tipos float e vetor).
        mult.inputs[7].default_value = (min(cor[0] / media, 1), min(cor[1] / media, 1), min(cor[2] / media, 1), 1)
        nt.links.new(alb.outputs["Color"], mult.inputs[6])
        nt.links.new(mult.outputs[2], bsdf.inputs["Base Color"])
        nimg = nt.nodes.new("ShaderNodeTexImage")
        nimg.name = "RC_Nrm"
        nimg.image = bpy.data.images.get("T_Constr_%s_N" % fam)
        nmap = nt.nodes.new("ShaderNodeNormalMap")
        nmap.name = "RC_NMap"
        nt.links.new(nimg.outputs["Color"], nmap.inputs["Color"])
        nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])


def aplicar_em_tudo():
    feitos = []
    for o in bpy.data.objects:
        if o.type == "MESH" and any(c.name in ("Casa_Simples", "Casa_Familias", "Armazem", "Madeireira",
                                               "Sucataria", "Fogueira") for c in o.users_collection):
            uv_caixa(o)
            feitos.append(o.name)
    return feitos
