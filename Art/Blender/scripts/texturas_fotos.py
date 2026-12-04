# Texturas fotográficas (Poly Haven, CC0) no lugar das procedurais das construções e do cenário.
#
# Cada família T_Constr_<fam>_A/_N vira uma foto escaneada. O albedo mantém parte da cor da foto
# (SATURACAO) e o resto vira neutro, porque o Unity ainda multiplica pela cor de cada material
# (Container_Azul, Zinco, Tinta_Vermelha... usam a mesma família Metal).
# A foto cobre TAMANHO metros; o UV das peças cobre ESCALA metros por repetição. A razão vai para
# photo_tiling.json e os scripts do Unity aplicam no tiling do material.
#
# Rodar no Blender:
#   g = {}; exec(open(r".../texturas_fotos.py", encoding="utf8").read(), g); g["gerar_texturas_fotos"]()
import json
import os

import bpy
import numpy as np

PH = r"C:\Users\laary\AppData\Local\Temp\claude\s\308187406135\ph\tex"
PASTA = r"F:\RECLAIM 2026\reclaim\Assets\Art\Buildings\Textures"
TILING_JSON = os.path.join(PASTA, "photo_tiling.json")
MANIFESTOS = [
    r"F:\RECLAIM 2026\reclaim\Assets\Art\Buildings\buildings_materials.json",
    r"F:\RECLAIM 2026\reclaim\Assets\Art\Environment\environment_materials.json",
]
N = 1024

# família: (id Poly Haven, metros cobertos pela foto, quanto da cor original fica)
FOTOS = {
    "Madeira": ("weathered_planks", 2.0, 0.45),
    "Casca": ("bark_brown_02", 1.0, 0.6),
    "Metal": ("rusty_metal_02", 1.0, 0.55),
    "Concreto": ("concrete_wall_008", 2.71, 0.35),
    "Tijolo": ("red_brick_03", 1.0, 0.7),
    "Pedra": ("rock_face_03", 2.7, 0.5),
    "Terra": ("dry_ground_01", 4.0, 0.6),
    "Grama": ("sparse_grass", 2.0, 0.6),
    # famílias novas do cenário
    "Reboco": ("damaged_plaster", 1.85, 0.55),
    "Asfalto": ("road_damaged", 2.2, 0.7),
    "Telha": ("clay_roof_tiles_02", 2.5, 0.7),
    "Pintura": ("rusty_painted_metal", 2.2, 0.5),
    "Ferrugem": ("rust_coarse_01", 2.2, 0.8),
    "Tabua": ("old_planks_02", 2.0, 0.6),
    "Entulho": ("concrete_debris", 2.0, 0.6),
    "Zinco": ("rusty_corrugated_iron", 2.0, 0.6),
    "Casca_Pinho": ("pine_bark", 2.0, 0.6),
    "Casca_Morta": ("bark_willow", 1.0, 0.5),
    "Lataria": ("blue_metal_plate", 1.5, 0.12),
}
ESCALA = {  # metros por repetição no UV (texturas_construcoes.py); as novas usam o tamanho da foto
    "Madeira": 1.2, "Casca": 0.8, "Metal": 2.0, "Concreto": 2.5, "Tijolo": 1.0,
    "Pedra": 1.0, "Terra": 3.0, "Grama": 2.0, "Tecido": 0.5,
}


def _carregar(caminho):
    img = bpy.data.images.load(caminho, check_existing=False)
    img.colorspace_settings.name = "Non-Color"
    if img.size[0] != N:
        img.scale(N, N)
    px = np.array(img.pixels[:], dtype=np.float32).reshape(N, N, 4)[..., :3]
    bpy.data.images.remove(img)
    return px  # valores do arquivo (sRGB para o albedo), linha 0 = base da imagem


def _salvar(nome, rgb):
    img = bpy.data.images.get(nome)
    if img is not None:
        bpy.data.images.remove(img)
    img = bpy.data.images.new(nome, N, N, alpha=False)
    img.colorspace_settings.name = "Non-Color"
    px = np.dstack([np.clip(rgb, 0, 1), np.ones((N, N))]).astype(np.float32)
    img.pixels.foreach_set(px.ravel())
    img.filepath_raw = os.path.join(PASTA, nome + ".png")
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def gerar_texturas_fotos():
    medias, tiling, feitos = {}, {}, []
    for fam, (pid, tamanho, sat) in FOTOS.items():
        base = os.path.join(PH, pid, pid + "_%s_2k.jpg")
        srgb = _carregar(base % "diff")
        lin = srgb ** 2.2
        m = lin.reshape(-1, 3).mean(0)
        neutro = lin / np.maximum(m, 1e-4) * m.mean()
        mix = neutro * (1 - sat) + lin * sat
        # Brilho médio fixo: a cor do material (cor / média) não estoura acima de 1.
        mix = mix * (0.3 / max(float(mix.mean()), 1e-4))
        alb = np.clip(mix, 0, 1) ** (1 / 2.2)
        _salvar("T_Constr_%s_A" % fam, alb)
        _salvar("T_Constr_%s_N" % fam, _carregar(base % "nor_gl"))
        medias[fam] = float(np.mean(alb ** 2.2))
        tiling[fam] = round(ESCALA.get(fam, tamanho) / tamanho, 4)
        feitos.append(fam)

    with open(TILING_JSON, "w", encoding="utf8") as f:
        json.dump({"items": [{"family": k, "scale": v} for k, v in tiling.items()]}, f, indent=1)

    # textureMean dos manifestos acompanha a textura nova (cor final = cor do material)
    for caminho in MANIFESTOS:
        if not os.path.exists(caminho):
            continue
        with open(caminho, encoding="utf8") as f:
            dados = json.load(f)
        for item in dados.get("items", []):
            if item.get("family") in medias and not item.get("cutout"):
                item["textureMean"] = round(medias[item["family"]], 4)
        with open(caminho, "w", encoding="utf8") as f:
            json.dump(dados, f, indent=1, ensure_ascii=False)
    return {"feitos": feitos, "medias": {k: round(v, 3) for k, v in medias.items()}, "tiling": tiling}
