# Peças escaneadas do Poly Haven (CC0) para o Reclaim: tocos, troncos caídos, arbustos, samambaias,
# rochas, tambores, caixotes, carro coberto, poste e alambrado.
#
# Os modelos já estão importados no realismo.blend (coleções PH_<id>, do glTF 2k). Este script:
#   - junta as partes de cada peça, reduz os polígonos para um orçamento de jogo e põe a base no chão;
#   - grava as texturas de cada material em Assets/Art/Environment/PolyHaven/Textures no formato do
#     URP: _A (albedo + alpha, com AO embutida), _N (normal OpenGL) e _M (R = metal, A = suavidade);
#   - exporta um FBX por peça com o nome do catálogo (Toco_, Arbusto_, Rocha_, Carro_, Cerca_...)
#     e escreve polyhaven_materials.json para o EnvironmentArtSetup montar os materiais.
#
# Rodar no Blender:
#   g = {}; exec(open(r".../importar_polyhaven.py", encoding="utf8").read(), g); g["exportar_polyhaven"]()
import json
import os

import bpy
import numpy as np
from mathutils import Matrix, Vector

RAIZ = r"F:\RECLAIM 2026\reclaim\Assets\Art\Environment"
PASTA_TEX = os.path.join(RAIZ, "PolyHaven", "Textures")
MANIFESTO = os.path.join(RAIZ, "PolyHaven", "polyhaven_materials.json")
TEX = 1024
# Máscaras de recorte baixadas à parte (o glTF do Poly Haven não traz alpha): material -> arquivo
PASTA_ALPHA = r"C:\Users\laary\AppData\Local\Temp\claude\s\308187406135\ph\alpha"
ALPHAS = {
    "shrub_02": "shrub_02_alpha.jpg",
    "fern_02": "fern_02_alpha.jpg",
    "modular_chainlink_fence_wire": "modular_chainlink_fence_alpha.jpg",
}

# nome no jogo: (coleção, objetos (prefixo do nome), triângulos alvo, grupo/pasta, afundar no chão)
PECAS = {
    "Toco_A": ("PH_tree_stump_01", None, 3500, "Arvores", 0.04),
    "Toco_B": ("PH_tree_stump_02", None, 3500, "Arvores", 0.04),
    "Toco_Tronco_A": ("PH_dead_tree_trunk", None, 4000, "Arvores", 0.06),
    "Toco_Tronco_B": ("PH_dead_tree_trunk_02", None, 4500, "Arvores", 0.08),
    "Arbusto_A": ("PH_shrub_02", ["shrub_02_a"], 6000, "Arvores", 0.02),
    "Arbusto_B": ("PH_shrub_02", ["shrub_02_b"], 6000, "Arvores", 0.02),
    "Arbusto_C": ("PH_shrub_02", ["shrub_02_c"], 6000, "Arvores", 0.02),
    "Arbusto_D": ("PH_shrub_02", ["shrub_02_d"], 6000, "Arvores", 0.02),
    "Capim_Samambaia_A": ("PH_fern_02", ["fern_02_b"], 2400, "Arvores", 0.02),
    "Capim_Samambaia_B": ("PH_fern_02", ["fern_02_c"], 2400, "Arvores", 0.02),
    "Galhos_Secos_A": ("PH_dry_branches_medium_01", ["dry_branches_medium_01_a"], 2500, "Props", 0.03),
    "Rocha_A": ("PH_rock_moss_set_01", ["rock_moss_set_01_rock01"], 2500, "Props", 0.25),
    "Rocha_B": ("PH_rock_moss_set_01", ["rock_moss_set_01_rock04"], 2500, "Props", 0.25),
    "Rocha_C": ("PH_rock_moss_set_02", ["rock_moss_set_02_rock10"], 2000, "Props", 0.15),
    "Rocha_D": ("PH_rock_moss_set_02", ["rock_moss_set_02_rock11"], 2000, "Props", 0.15),
    "Rocha_Grande": ("PH_boulder_01", None, 3500, "Props", 0.2),
    "Barril_A": ("PH_barrel_03", None, 1500, "Props", 0.0),
    "Barril_Fogao": ("PH_barrel_stove", None, 3000, "Props", 0.0),
    "Caixote_A": ("PH_wooden_crate_01", None, 3000, "Props", 0.0),
    "Caixote_Militar": ("PH_old_military_crate", ["old_military_crate_a", "old_military_crate_lid_a",
                                                  "old_military_crate_latch_a", "old_military_crate_loop_a"], 4000, "Props", 0.0),
    "Caixa_Papelao": ("PH_cardboard_box_01", None, 1500, "Props", 0.0),
    "Poste_Rua": ("PH_street_lamp_01", None, 7000, "Props", 0.0),
    "Cerca_Alambrado": ("PH_modular_chainlink_fence", ["modular_chainlink_fence_double"], 4000, "Props", 0.0),
    "Carro_Coberto": ("PH_covered_car", None, 13000, "Props", 0.0),
}


def _fonte(sock):
    """Imagem ligada (direta ou por um nó no meio) a um soquete do BSDF."""
    if not sock.is_linked:
        return None
    n = sock.links[0].from_node
    for _ in range(4):
        if n.type == "TEX_IMAGE":
            return n.image
        ins = [i for i in n.inputs if i.is_linked]
        if not ins:
            return None
        n = ins[0].links[0].from_node
    return None


def _px(img):
    w, h = img.size
    a = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    if w != TEX:
        # reamostra simples por índice (as fontes são 2k, quadradas)
        idx = (np.arange(TEX) * (w / TEX)).astype(int)
        a = a[idx][:, idx]
    return a


def _salvar(nome, px):
    img = bpy.data.images.new(nome, TEX, TEX, alpha=True)
    img.colorspace_settings.name = "Non-Color"
    img.pixels.foreach_set(np.clip(px, 0, 1).astype(np.float32).ravel())
    img.filepath_raw = os.path.join(PASTA_TEX, nome + ".png")
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def _texturas(mat, feitos):
    """Grava _A/_N/_M de um material do glTF. Devolve a entrada do manifesto."""
    nome = "PH_" + mat.name.split(".")[0]
    if nome in feitos:
        return feitos[nome]
    b = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    base = _fonte(b.inputs["Base Color"])
    alpha_img = _fonte(b.inputs["Alpha"])
    rough_img = _fonte(b.inputs["Roughness"])
    metal_img = _fonte(b.inputs["Metallic"])
    nor_img = _fonte(b.inputs["Normal"])
    for im in (base, alpha_img, rough_img, metal_img, nor_img):
        if im is not None:
            im.colorspace_settings.name = "Non-Color"  # pixels crus do arquivo
    a = _px(base)
    corte = False
    extra = ALPHAS.get(mat.name.split(".")[0])
    if extra:
        im = bpy.data.images.load(os.path.join(PASTA_ALPHA, extra), check_existing=True)
        im.colorspace_settings.name = "Non-Color"
        a[..., 3] = _px(im)[..., 0]
        corte = True
    elif alpha_img is not None:
        al = _px(alpha_img)
        canal = al[..., 3] if alpha_img is base else al[..., 0]
        if alpha_img is not base and al[..., 3].min() < 0.99:
            canal = al[..., 3]
        a[..., 3] = canal
        corte = bool(canal.min() < 0.5)
    _salvar(nome + "_A", a)
    if nor_img is not None:
        n = _px(nor_img)
        n[..., 3] = 1
        _salvar(nome + "_N", n)
    rough = _px(rough_img)[..., 1] if rough_img is not None else np.full((TEX, TEX), 0.8)
    if rough_img is not None and rough_img is not metal_img:
        rough = _px(rough_img)[..., 0]
    metal = _px(metal_img)[..., 2] if metal_img is not None else np.zeros((TEX, TEX))
    m = np.zeros((TEX, TEX, 4), dtype=np.float32)
    m[..., 0] = metal
    m[..., 3] = 1 - rough
    _salvar(nome + "_M", m)
    feitos[nome] = {"name": nome, "cutout": corte, "normal": nor_img is not None,
                    "metallic": float(metal.mean()) > 0.02}
    return feitos[nome]


def _juntar(nome, col, prefixos):
    objs = [o for o in col.objects if o.type == "MESH" and
            (prefixos is None or any(o.name.startswith(p) for p in prefixos))]
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new(nome)
    import bmesh
    bm = bmesh.new()
    mats = []
    for o in objs:
        tmp = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
        tmp.transform(o.matrix_world)
        mapa = []
        for s in tmp.materials:
            if s not in mats:
                mats.append(s)
            mapa.append(mats.index(s))
        for p in tmp.polygons:
            p.material_index = mapa[p.material_index] if mapa else 0
        bm.from_mesh(tmp)
        bpy.data.meshes.remove(tmp)
    # o glTF chega com os vértices separados nas costuras; sem juntar, o Decimate não consegue colapsar
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bm.to_mesh(me)
    bm.free()
    for m in mats:
        me.materials.append(m)
    return me


def exportar_polyhaven(nomes=None):
    os.makedirs(PASTA_TEX, exist_ok=True)
    col_saida = bpy.data.collections.get("PolyHaven_R") or bpy.data.collections.new("PolyHaven_R")
    if col_saida.name not in bpy.context.scene.collection.children:
        bpy.context.scene.collection.children.link(col_saida)
    for o in list(col_saida.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    feitos_tex, relatorio = {}, {}
    for nome, (colnome, prefixos, alvo, grupo, afundar) in PECAS.items():
        if nomes and nome not in nomes:
            continue
        me = _juntar(nome, bpy.data.collections[colnome], prefixos)
        o = bpy.data.objects.new(nome, me)
        col_saida.objects.link(o)
        tris = sum(len(p.vertices) - 2 for p in me.polygons)
        for _ in range(4):  # o colapso às vezes para antes do alvo: repete até chegar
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
        # base no chão, centrada
        cs = [v.co for v in me.vertices]
        mn = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs)))
        mx = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
        me.transform(Matrix.Translation((-(mn.x + mx.x) / 2, -(mn.y + mx.y) / 2, -mn.z - afundar)))
        # materiais com nome PH_ e texturas no Unity
        for i, m in enumerate(list(me.materials)):
            entrada = _texturas(m, feitos_tex)
            novo_m = bpy.data.materials.get(entrada["name"]) or m.copy()
            novo_m.name = entrada["name"]
            me.materials[i] = novo_m
        for p in me.polygons:
            p.use_smooth = True
        relatorio[nome] = sum(len(p.vertices) - 2 for p in me.polygons)
        _exportar(o, os.path.join(RAIZ, grupo, nome + ".fbx"))
    with open(MANIFESTO, "w", encoding="utf8") as f:
        json.dump({"items": list(feitos_tex.values())}, f, indent=1)
    return {"tris": relatorio, "materiais": {k: v["cutout"] for k, v in feitos_tex.items()}}


def _exportar(o, caminho):
    os.makedirs(os.path.dirname(caminho), exist_ok=True)
    # a cena de conferência esconde as outras coleções; objeto escondido não é selecionado e o FBX sai vazio
    for c in o.users_collection:
        c.hide_viewport = False
    o.hide_set(False)
    o.hide_viewport = False
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(
        filepath=caminho, use_selection=True, object_types={"MESH"},
        apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        mesh_smooth_type="OFF", add_leaf_bones=False, path_mode="STRIP")
