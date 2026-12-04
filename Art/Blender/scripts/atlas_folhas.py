# Atlas de galhos e capim do Reclaim, renderizados no Blender a partir de folhas fotografadas
# (Poly Haven, CC0) e de agulhas modeladas uma a uma. Cada célula do atlas é um "cartão" usado
# nas copas das árvores (gerar_arvores.py): base do galho no meio da borda de baixo da célula.
#
#   T_Amb_Galhos_A/_N  2x2: [0] folhas verdes  [1] folhas verde-escuras  [2] folhas secas  [3] pinheiro
#   T_Amb_Capim_A/_N   2x2: tufos de capim (grass_medium_02) vistos de lado, [3] capim seco
#
# Rodar no Blender (arquivo realismo.blend):
#   g = {}; exec(open(r".../atlas_folhas.py", encoding="utf8").read(), g); g["gerar_atlas"]()
import math
import os
import random

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

PH = r"C:\Users\laary\AppData\Local\Temp\claude\s\308187406135\ph"
FOLHAS_IMG = os.path.join(PH, "island_tree_02", "island_tree_02_leaves_diff_2k.jpg")
SAIDA = r"F:\RECLAIM 2026\reclaim\Assets\Art\Environment\Textures"
CELULA = 1024  # pixels por célula; atlas 2x2 = 2048
CENA = "Atlas"


# ---------------------------------------------------------------- folhas recortadas da foto

def recortes_folhas(caminho=FOLHAS_IMG, passo=8):
    """Caixas (u0, v0, u1, v1) de cada folha da foto (fundo preto), por componentes conexos."""
    img = bpy.data.images.load(caminho, check_existing=True)
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    m = px[::passo, ::passo, :3].max(axis=2) > 0.12
    hh, ww = m.shape
    visto = np.zeros_like(m)
    caixas = []
    for y0 in range(hh):
        for x0 in range(ww):
            if not m[y0, x0] or visto[y0, x0]:
                continue
            pilha = [(y0, x0)]
            visto[y0, x0] = True
            ys, xs = [], []
            while pilha:
                y, x = pilha.pop()
                ys.append(y)
                xs.append(x)
                for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    ny, nx = y + dy, x + dx
                    if 0 <= ny < hh and 0 <= nx < ww and m[ny, nx] and not visto[ny, nx]:
                        visto[ny, nx] = True
                        pilha.append((ny, nx))
            if len(ys) < 200:  # talos soltos e sujeira
                continue
            caixas.append((min(xs) / ww, min(ys) / hh, (max(xs) + 1) / ww, (max(ys) + 1) / hh))
    return img, caixas


# ---------------------------------------------------------------- materiais de render

def _mat_albedo(nome, img=None, cor=None, tint_attr=True):
    """Emissão = cor sem luz (albedo). Alpha binário pelo brilho da foto (fundo preto)."""
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    emis = nt.nodes.new("ShaderNodeEmission")
    transp = nt.nodes.new("ShaderNodeBsdfTransparent")
    mix = nt.nodes.new("ShaderNodeMixShader")
    if img is not None:
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = img
        tex.interpolation = "Cubic"
        sep = nt.nodes.new("ShaderNodeSeparateColor")
        nt.links.new(tex.outputs["Color"], sep.inputs[0])
        mx1 = nt.nodes.new("ShaderNodeMath"); mx1.operation = "MAXIMUM"
        mx2 = nt.nodes.new("ShaderNodeMath"); mx2.operation = "MAXIMUM"
        nt.links.new(sep.outputs[0], mx1.inputs[0]); nt.links.new(sep.outputs[1], mx1.inputs[1])
        nt.links.new(mx1.outputs[0], mx2.inputs[0]); nt.links.new(sep.outputs[2], mx2.inputs[1])
        gt = nt.nodes.new("ShaderNodeMath"); gt.operation = "GREATER_THAN"; gt.inputs[1].default_value = 0.06
        nt.links.new(mx2.outputs[0], gt.inputs[0])
        nt.links.new(gt.outputs[0], mix.inputs[0])
        cor_sock = tex.outputs["Color"]
    else:
        mix.inputs[0].default_value = 1.0
        rgb = nt.nodes.new("ShaderNodeRGB")
        rgb.outputs[0].default_value = (*cor, 1.0)
        cor_sock = rgb.outputs[0]
    if tint_attr:
        attr = nt.nodes.new("ShaderNodeAttribute")
        attr.attribute_name = "tint"
        mul = nt.nodes.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"
        mul.inputs["Factor"].default_value = 1.0
        nt.links.new(cor_sock, mul.inputs["A"]); nt.links.new(attr.outputs["Color"], mul.inputs["B"])
        cor_sock = mul.outputs["Result"]
    nt.links.new(cor_sock, emis.inputs["Color"])
    nt.links.new(transp.outputs[0], mix.inputs[1])
    nt.links.new(emis.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], out.inputs["Surface"])
    m.surface_render_method = "DITHERED"
    return m


def _passar_para_normal(m):
    """Troca a cor da emissão pela normal (espaço da câmera de cima: X, Y da imagem, Z para fora)."""
    nt = m.node_tree
    emis = next(n for n in nt.nodes if n.type == "EMISSION")
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    # face de trás vira para a câmera
    sinal = nt.nodes.new("ShaderNodeMath"); sinal.operation = "MULTIPLY_ADD"
    sinal.inputs[1].default_value = -2.0; sinal.inputs[2].default_value = 1.0
    nt.links.new(geo.outputs["Backfacing"], sinal.inputs[0])
    vira = nt.nodes.new("ShaderNodeVectorMath"); vira.operation = "SCALE"
    nt.links.new(geo.outputs["Normal"], vira.inputs[0])
    nt.links.new(sinal.outputs[0], vira.inputs["Scale"])
    vm = nt.nodes.new("ShaderNodeVectorMath"); vm.operation = "MULTIPLY_ADD"
    vm.inputs[1].default_value = (0.5, 0.5, 0.5); vm.inputs[2].default_value = (0.5, 0.5, 0.5)
    nt.links.new(vira.outputs[0], vm.inputs[0])
    for l in list(emis.inputs["Color"].links):
        nt.links.remove(l)
    nt.links.new(vm.outputs[0], emis.inputs["Color"])


# ---------------------------------------------------------------- geometria dos galhos

def _tubo(bm, pts, r0, r1, lados=5, tint=None, layer=None):
    """Tubo afinando de r0 a r1 por uma polilinha."""
    aneis = []
    for i, p in enumerate(pts):
        t = i / (len(pts) - 1)
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        a = d.orthogonal().normalized()
        b = d.cross(a)
        r = r0 + (r1 - r0) * t
        aneis.append([bm.verts.new(p + (a * math.cos(k / lados * 2 * math.pi) + b * math.sin(k / lados * 2 * math.pi)) * r)
                      for k in range(lados)])
    for i in range(len(aneis) - 1):
        for k in range(lados):
            f = bm.faces.new((aneis[i][k], aneis[i][(k + 1) % lados], aneis[i + 1][(k + 1) % lados], aneis[i + 1][k]))
            if layer is not None:
                for lp in f.loops:
                    lp[layer] = tint
    return aneis


def _curva(p0, d, comp, curv, n=8, rng=random):
    pts, p, d = [p0.copy()], p0.copy(), d.normalized()
    for _ in range(n):
        d = (d + Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1))) * curv).normalized()
        p = p + d * (comp / n)
        pts.append(p.copy())
    return pts


def _folha(bm, uvl, tl, base, d, lado, comp, caixa, tint, giro):
    """Folha = grade 3x2 com leve dobra na nervura, UV na caixa da foto (talo para baixo)."""
    u0, v0, u1, v1 = caixa
    larg = comp * (u1 - u0) / max(v1 - v0, 1e-3)
    d = d.normalized()
    n0 = Vector((0, 0, 1))
    lado = (lado - d * lado.dot(d)).normalized()
    # gira a folha em torno do próprio eixo (visto de cima fica mais estreita)
    lado = (lado * math.cos(giro) + n0 * math.sin(giro)).normalized()
    up = d.cross(lado).normalized()
    if up.z < 0:
        up = -up
    vs = []
    for j in range(3):  # ao longo
        t = j / 2
        linha = []
        for i in range(3):  # através
            s = i / 2 - 0.5
            p = base + d * (comp * t) + lado * (larg * s) - up * (abs(s) * larg * 0.25)
            linha.append((bm.verts.new(p), (u0 + (u1 - u0) * (i / 2), v0 + (v1 - v0) * t)))
        vs.append(linha)
    for j in range(2):
        for i in range(2):
            quad = (vs[j][i], vs[j][i + 1], vs[j + 1][i + 1], vs[j + 1][i])
            f = bm.faces.new([q[0] for q in quad])
            for lp, q in zip(f.loops, quad):
                lp[uvl].uv = q[1]
                lp[tl] = tint


def galho_folhas(nome, caixas, seed, seca=False, escuro=False, densidade=1.0):
    """Galho de 1 m (de y=-0.5 a 0.5 no plano XY) com folhas da foto."""
    rng = random.Random(seed)
    bm = bmesh.new()
    uvl = bm.loops.layers.uv.new("UVMap")
    tl = bm.loops.layers.float_color.new("tint")
    caule_cor = (0.32, 0.26, 0.18, 1) if not seca else (0.36, 0.30, 0.22, 1)

    def tint_folha():
        if seca:
            h = rng.random()
            base = (1.25, 0.78, 0.32) if h < 0.5 else ((1.05, 0.62, 0.30) if h < 0.8 else (0.85, 0.80, 0.42))
        elif escuro:
            base = (0.62, 0.78, 0.62)
        else:
            base = (1.0, 1.0, 0.95)
        k = rng.uniform(0.75, 1.15)
        return (base[0] * k, base[1] * k, base[2] * k, 1)

    caule = _curva(Vector((0, -0.5, 0)), Vector((rng.uniform(-0.1, 0.1), 1, 0)), 0.92, 0.12, 10, rng)
    _tubo(bm, caule, 0.011, 0.003, 6, caule_cor, tl)
    ramos = [caule]
    n_ramos = rng.randint(5, 7)
    for k in range(n_ramos):
        t = 0.12 + 0.72 * k / n_ramos + rng.uniform(-0.03, 0.03)
        p = caule[int(t * (len(caule) - 1))]
        lado = 1 if k % 2 else -1
        d = Vector((lado * rng.uniform(0.7, 1.2), rng.uniform(0.6, 1.1), rng.uniform(-0.1, 0.25)))
        comp = rng.uniform(0.22, 0.36) * (1.15 - t * 0.5)
        r = _curva(p, d, comp, 0.18, 6, rng)
        _tubo(bm, r, 0.006, 0.002, 4, caule_cor, tl)
        ramos.append(r)
    for r in ramos:
        n = int(len(r) * 1.6 * densidade)
        for i in range(n):
            if seca and rng.random() < 0.25:
                continue
            t = 0.25 + 0.75 * i / max(n - 1, 1)
            idx = min(int(t * (len(r) - 1)), len(r) - 2)
            p = r[idx]
            d_ramo = (r[idx + 1] - r[idx]).normalized()
            lado = Vector((-d_ramo.y, d_ramo.x, 0)) * (1 if i % 2 else -1)
            d = (d_ramo * 0.6 + lado + Vector((0, 0, rng.uniform(-0.2, 0.4)))).normalized()
            comp = rng.uniform(0.10, 0.15)
            _folha(bm, uvl, tl, p, d, d.cross(Vector((0, 0, 1))), comp, rng.choice(caixas), tint_folha(),
                   rng.uniform(-0.9, 0.9))
        ponta = r[-1]
        dp = (r[-1] - r[-2]).normalized()
        _folha(bm, uvl, tl, ponta, dp, dp.cross(Vector((0, 0, 1))), 0.12, rng.choice(caixas), tint_folha(), 0)
    me = bpy.data.meshes.new(nome)
    bm.to_mesh(me)
    bm.free()
    return me


def galho_pinheiro(nome, seed):
    """Galho de pinheiro: ramos com centenas de agulhas finas (quads), em 1 m."""
    rng = random.Random(seed)
    bm = bmesh.new()
    tl = bm.loops.layers.float_color.new("tint")
    caule = _curva(Vector((0, -0.5, 0)), Vector((0, 1, 0)), 0.95, 0.06, 12, rng)
    _tubo(bm, caule, 0.014, 0.004, 6, (0.075, 0.05, 0.032, 1), tl)
    ramos = [(caule, 1.0)]
    for k in range(16):
        t = 0.06 + 0.86 * k / 16
        p = caule[int(t * (len(caule) - 1))]
        lado = 1 if k % 2 else -1
        d = Vector((lado * rng.uniform(0.8, 1.3), rng.uniform(0.5, 0.9), rng.uniform(-0.15, 0.15)))
        comp = rng.uniform(0.20, 0.34) * (1.1 - t * 0.6)
        r = _curva(p, d, comp, 0.08, 6, rng)
        _tubo(bm, r, 0.006, 0.002, 4, (0.075, 0.05, 0.032, 1), tl)
        ramos.append((r, 0.8))
    for r, dens in ramos:
        comp_total = sum((r[i + 1] - r[i]).length for i in range(len(r) - 1))
        n = int(comp_total * 760 * dens)
        for _ in range(n):
            t = rng.uniform(0.05, 1.0)
            idx = min(int(t * (len(r) - 1)), len(r) - 2)
            p = r[idx].lerp(r[idx + 1], rng.random())
            d_ramo = (r[idx + 1] - r[idx]).normalized()
            ang = rng.uniform(0, 2 * math.pi)
            perp = d_ramo.orthogonal().normalized()
            perp = Matrix.Rotation(ang, 3, d_ramo) @ perp
            d = (perp * 1.0 + d_ramo * 0.7).normalized()
            L = rng.uniform(0.035, 0.06)
            w = 0.0017
            side = d.cross(Vector((0, 0, 1))).normalized() * w
            a = bm.verts.new(p - side); b = bm.verts.new(p + side)
            c = bm.verts.new(p + d * L + side * 0.2); e = bm.verts.new(p + d * L - side * 0.2)
            f = bm.faces.new((a, b, c, e))
            g = rng.uniform(0.7, 1.25)
            if rng.random() > 0.05:
                base_c, ponta_c = (0.018 * g, 0.034 * g, 0.014 * g), (0.05 * g, 0.085 * g, 0.03 * g)
            else:  # agulha seca
                base_c, ponta_c = (0.09 * g, 0.06 * g, 0.025 * g), (0.16 * g, 0.11 * g, 0.045 * g)
            for lp, c in zip(f.loops, (base_c, base_c, ponta_c, ponta_c)):
                lp[tl] = (*c, 1)
    me = bpy.data.meshes.new(nome)
    bm.to_mesh(me)
    bm.free()
    return me


# ---------------------------------------------------------------- render das células

def _cena():
    sc = bpy.data.scenes.get(CENA) or bpy.data.scenes.new(CENA)
    for o in list(sc.collection.all_objects):
        bpy.data.objects.remove(o, do_unlink=True)
    sc.render.engine = "BLENDER_EEVEE"
    sc.render.resolution_x = sc.render.resolution_y = CELULA
    sc.render.resolution_percentage = 100
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    sc.eevee.taa_render_samples = 32
    sc.world = None
    cam_d = bpy.data.cameras.new("AtlasCam")
    cam_d.type = "ORTHO"
    cam = bpy.data.objects.new("AtlasCam", cam_d)
    sc.collection.objects.link(cam)
    sc.camera = cam
    return sc, cam


def _render_celula(sc, cam, obj, tamanho, centro, arquivo, normal):
    cam.data.ortho_scale = tamanho
    cam.location = (centro[0], centro[1], 10)
    cam.rotation_euler = (0, 0, 0)
    sc.view_settings.view_transform = "Raw" if normal else "Standard"
    sc.view_settings.look = "None"
    sc.render.filepath = arquivo
    for o in sc.collection.all_objects:
        o.hide_render = o.type == "MESH" and o is not obj
    with bpy.context.temp_override(scene=sc):
        bpy.ops.render.render(write_still=True, scene=sc.name)


def _montar(arquivos, destino, normal):
    """Junta 4 renders (ordem: baixo-esq, baixo-dir, cima-esq, cima-dir em pixels do Blender)."""
    n = CELULA
    atlas = np.zeros((2 * n, 2 * n, 4), dtype=np.float32)
    for k, f in enumerate(arquivos):
        img = bpy.data.images.load(f, check_existing=False)
        px = np.array(img.pixels[:], dtype=np.float32).reshape(n, n, 4)
        bpy.data.images.remove(img)
        cx, cy = k % 2, 1 - k // 2  # célula 0 no canto de cima-esquerda da imagem final
        atlas[cy * n:(cy + 1) * n, cx * n:(cx + 1) * n] = px
    if normal:
        # fundo neutro (0.5,0.5,1) onde não há folha; alpha fica no albedo
        a = atlas[..., 3:4]
        atlas[..., :3] = atlas[..., :3] * a + np.array([0.5, 0.5, 1.0]) * (1 - a)
        atlas[..., 3] = 1
    else:
        # sangra a cor para dentro do fundo transparente (evita borda escura nos mipmaps)
        a = atlas[..., 3:4]
        cor = atlas[..., :3].copy()
        peso = a.copy()
        for _ in range(6):
            soma = np.zeros_like(cor); pes = np.zeros_like(peso)
            for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                soma += np.roll(np.roll(cor * peso, dy, 0), dx, 1)
                pes += np.roll(np.roll(peso, dy, 0), dx, 1)
            vazio = peso[..., 0] < 0.5
            nova = soma / np.maximum(pes, 1e-4)
            cor[vazio] = nova[vazio]
            peso[vazio] = np.minimum(pes[vazio], 1)
        atlas[..., :3] = cor
    img = bpy.data.images.new(os.path.basename(destino)[:-4], 2 * n, 2 * n, alpha=True)
    img.colorspace_settings.name = "Non-Color"
    img.pixels.foreach_set(atlas.ravel())
    img.filepath_raw = destino
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def _objeto(sc, me, mat):
    me.materials.clear()
    me.materials.append(mat)
    o = bpy.data.objects.new(me.name, me)
    sc.collection.objects.link(o)
    return o


def gerar_atlas():
    os.makedirs(SAIDA, exist_ok=True)
    tmp = os.path.join(bpy.app.tempdir, "atlas")
    os.makedirs(tmp, exist_ok=True)
    sc, cam = _cena()
    img, caixas = recortes_folhas()
    m_folha = _mat_albedo("Atlas_Folha", img=img)
    m_cor = _mat_albedo("Atlas_Cor", cor=(1, 1, 1))

    galhos = [
        _objeto(sc, galho_folhas("Galho_Verde", caixas, 11), m_folha),
        _objeto(sc, galho_folhas("Galho_Escuro", caixas, 23, escuro=True, densidade=1.2), m_folha),
        _objeto(sc, galho_folhas("Galho_Seco", caixas, 37, seca=True, densidade=0.8), m_folha),
        _objeto(sc, galho_pinheiro("Galho_Pinheiro", 5), m_cor),
    ]
    # cada galho fica centrado na célula: y de -0.5 a 0.5, célula de 1.04 m
    capim = _capim_objetos(sc)

    feitos = {}
    for nome, objs, tam, centros in (("Galhos", galhos, 1.04, [(0, 0.0)] * 4), ("Capim", capim[0], capim[1], capim[2])):
        for normal in (False, True):
            arquivos = []
            for k, o in enumerate(objs):
                if normal:
                    o.data.materials[0] = o.data.materials[0].copy()
                    _passar_para_normal(o.data.materials[0])
                f = os.path.join(tmp, "%s_%d_%s.png" % (nome, k, "n" if normal else "a"))
                _render_celula(sc, cam, o, tam, centros[k], f, normal)
                arquivos.append(f)
            _montar(arquivos, os.path.join(SAIDA, "T_Amb_%s_%s.png" % (nome, "N" if normal else "A")), normal)
        feitos[nome] = len(objs)
    return {"folhas_na_foto": len(caixas), "feitos": feitos}


# ---------------------------------------------------------------- capim (vista de lado)

def _capim_objetos(sc):
    """Tufos de capim do Poly Haven deitados no plano XY (vista de lado vira vista de cima)."""
    col = bpy.data.collections.get("PH_grass_medium_02")
    fontes = sorted([o for o in col.objects if o.type == "MESH"], key=lambda o: -o.dimensions.z)[:3]
    objs, centros = [], []
    for k, src in enumerate(fontes + [fontes[0]]):
        me = src.data.copy()
        me.transform(src.matrix_world)
        # base no chão, de pé em Z -> deita: Z vira Y, Y vira -Z
        bb = [v.co for v in me.vertices]
        zmin = min(v.z for v in bb)
        cx = sum(v.x for v in bb) / len(bb); cy = sum(v.y for v in bb) / len(bb)
        me.transform(Matrix.Translation((-cx, -cy, -zmin)))
        me.transform(Matrix.Rotation(math.radians(-90), 4, "X"))
        altura = max(v.co.y for v in me.vertices)
        escala = 0.92 / altura
        me.transform(Matrix.Scale(escala, 4))
        me.transform(Matrix.Translation((0, -0.5, 0)))
        mat = src.data.materials[0].copy()
        if k == 3:  # capim seco: puxa para palha
            _tingir(mat, (1.25, 0.95, 0.55))
        _emissivo(mat)
        me.materials.clear()
        me.materials.append(mat)
        o = bpy.data.objects.new("Capim_%d" % k, me)
        sc.collection.objects.link(o)
        objs.append(o)
        centros.append((0, 0))
    return objs, 1.04, centros


def _tingir(mat, fator):
    nt = mat.node_tree
    tex = next(n for n in nt.nodes if n.type == "TEX_IMAGE" and n.image and "diff" in n.image.name)
    mul = nt.nodes.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"
    mul.inputs["Factor"].default_value = 1.0
    mul.inputs["B"].default_value = (*fator, 1)
    for l in list(tex.outputs["Color"].links):
        nt.links.new(mul.outputs["Result"], l.to_socket)
    nt.links.new(tex.outputs["Color"], mul.inputs["A"])


def _emissivo(mat):
    """Troca o BSDF importado por emissão da cor base, mantendo o alpha da textura."""
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    out = next(n for n in nt.nodes if n.type == "OUTPUT_MATERIAL")
    emis = nt.nodes.new("ShaderNodeEmission")
    transp = nt.nodes.new("ShaderNodeBsdfTransparent")
    mix = nt.nodes.new("ShaderNodeMixShader")
    cor_links = bsdf.inputs["Base Color"].links
    if cor_links:
        nt.links.new(cor_links[0].from_socket, emis.inputs["Color"])
    alpha_links = bsdf.inputs["Alpha"].links
    if alpha_links:
        gt = nt.nodes.new("ShaderNodeMath"); gt.operation = "GREATER_THAN"; gt.inputs[1].default_value = 0.5
        nt.links.new(alpha_links[0].from_socket, gt.inputs[0])
        nt.links.new(gt.outputs[0], mix.inputs[0])
    else:
        mix.inputs[0].default_value = 1
    nt.links.new(transp.outputs[0], mix.inputs[1])
    nt.links.new(emis.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], out.inputs["Surface"])
    mat.surface_render_method = "DITHERED"
