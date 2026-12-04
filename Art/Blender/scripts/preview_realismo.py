# Materiais e cena de conferência (só no Blender) para as peças realistas: texturas de verdade,
# sol, céu e câmera. Uso: g = {}; exec(open(r".../preview_realismo.py", encoding="utf8").read(), g)
#                         g["materiais_preview"](); g["cena_preview"]("Arvores_R", (60, -95, 22))
import bpy

T = r"F:\RECLAIM 2026\reclaim\Assets\Art"
COR_CASCA = {"Casca": (0.28, 0.23, 0.19), "Casca_Pinho": (0.3, 0.22, 0.17), "Casca_Morta": (0.4, 0.38, 0.35)}
TILING = {"Casca": 0.8, "Madeira": 0.6, "Metal": 2.0, "Concreto": 0.9225, "Pedra": 0.3704, "Terra": 0.75}


def _img(p, nc=False):
    i = bpy.data.images.load(p, check_existing=True)
    if nc:
        i.colorspace_settings.name = "Non-Color"
    return i


def material_foto(mname, a, n, escala=1.0, alpha=False, cor=None):
    m = bpy.data.materials.get(mname) or bpy.data.materials.new(mname)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    b = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tc = nt.nodes.new("ShaderNodeTexCoord")
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (escala, escala, 1)
    nt.links.new(tc.outputs["UV"], mp.inputs[0])
    ta = nt.nodes.new("ShaderNodeTexImage")
    ta.image = _img(a)
    nt.links.new(mp.outputs[0], ta.inputs[0])
    tn = nt.nodes.new("ShaderNodeTexImage")
    tn.image = _img(n, True)
    nt.links.new(mp.outputs[0], tn.inputs[0])
    nm = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(tn.outputs[0], nm.inputs["Color"])
    nt.links.new(nm.outputs[0], b.inputs["Normal"])
    if cor is not None:
        mul = nt.nodes.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"
        mul.inputs["Factor"].default_value = 1
        mul.inputs["B"].default_value = (*cor, 1)
        nt.links.new(ta.outputs["Color"], mul.inputs["A"])
        nt.links.new(mul.outputs["Result"], b.inputs["Base Color"])
    else:
        nt.links.new(ta.outputs["Color"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.85
    if alpha:
        nt.links.new(ta.outputs["Alpha"], b.inputs["Alpha"])
        m.surface_render_method = "DITHERED"
    nt.links.new(b.outputs[0], out.inputs[0])
    return m


def materiais_preview():
    E = T + r"\Environment\Textures"
    B = T + r"\Buildings\Textures"
    material_foto("Galhos", E + r"\T_Amb_Galhos_A.png", E + r"\T_Amb_Galhos_N.png", alpha=True)
    material_foto("Capim_Foto", E + r"\T_Amb_Capim_A.png", E + r"\T_Amb_Capim_N.png", alpha=True)
    for c, s in (("Casca", 0.8), ("Casca_Pinho", 1.0), ("Casca_Morta", 1.0)):
        material_foto(c, B + rf"\T_Constr_{c}_A.png", B + rf"\T_Constr_{c}_N.png", s, cor=COR_CASCA[c])


def cena_preview(colecao, cam_loc, cam_rot=(1.35, 0, 0), alvo_x=60):
    sc = bpy.context.scene
    for c in sc.collection.children:
        c.hide_render = c.name != colecao
        c.hide_viewport = c.name != colecao
    col = bpy.data.collections[colecao]
    for o in col.objects:
        o.hide_render = o.name.endswith("_LOD1")
    ch = bpy.data.objects.get("Chao")
    if ch is None:
        me = bpy.data.meshes.new("Chao")
        me.from_pydata([(-150, -150, 0), (150, -150, 0), (150, 150, 0), (-150, 150, 0)], [], [(0, 1, 2, 3)])
        ch = bpy.data.objects.new("Chao", me)
    me = ch.data
    me.uv_layers.new() if not me.uv_layers else None
    for i, l in enumerate(me.uv_layers[0].data):
        co = me.vertices[me.loops[i].vertex_index].co
        l.uv = (co.x / 4, co.y / 4)
    ch.location = (alvo_x, 0, 0)
    mc = material_foto("ChaoPrev", T + r"\Buildings\Textures\T_Constr_Terra_A.png",
                       T + r"\Buildings\Textures\T_Constr_Terra_N.png", 1.0, cor=(0.55, 0.5, 0.42))
    ch.data.materials.clear()
    ch.data.materials.append(mc)
    for c in list(ch.users_collection):
        c.objects.unlink(ch)
    col.objects.link(ch)
    so = bpy.data.objects.get("Sol")
    if so is None:
        sd = bpy.data.lights.new("Sol", "SUN")
        sd.energy = 4.5
        sd.angle = 0.02
        so = bpy.data.objects.new("Sol", sd)
    for c in list(so.users_collection):
        c.objects.unlink(so)
    col.objects.link(so)
    so.rotation_euler = (0.85, 0.2, 0.8)
    w = sc.world or bpy.data.worlds.new("W")
    sc.world = w
    w.use_nodes = True
    bg = next((n for n in w.node_tree.nodes if n.type == "BACKGROUND"), None)
    if bg is None:
        bg = w.node_tree.nodes.new("ShaderNodeBackground")
        out = next((n for n in w.node_tree.nodes if n.type == "OUTPUT_WORLD"), None) or w.node_tree.nodes.new("ShaderNodeOutputWorld")
        w.node_tree.links.new(bg.outputs[0], out.inputs[0])
    bg.inputs[0].default_value = (0.55, 0.65, 0.8, 1)
    bg.inputs[1].default_value = 0.9
    cam = bpy.data.objects.get("CamPrev")
    if cam is None:
        cam = bpy.data.objects.new("CamPrev", bpy.data.cameras.new("CamPrev"))
    for c in list(cam.users_collection):
        c.objects.unlink(cam)
    col.objects.link(cam)
    cam.data.lens = 35
    cam.location = cam_loc
    cam.rotation_euler = cam_rot
    sc.camera = cam
    sc.render.engine = "BLENDER_EEVEE"
    sc.render.resolution_x = 1600
    sc.render.resolution_y = 700
    sc.view_settings.view_transform = "AgX"
    sc.eevee.taa_render_samples = 32
