# Texturas da estrada do Reclaim (coloridas, com recorte de alpha nas bordas):
#   T_Estrada_Terra_A/_N   rastro de terra batida: duas marcas de roda, mato no meio e nas bordas irregulares
#   T_Estrada_Asfalto_A/_N asfalto velho: rachaduras, remendos, faixa amarela apagada, mato nas frestas,
#                          bordas esfareladas
# U atravessa a estrada (0 = borda esquerda), V corre ao longo dela e repete sem emenda.
# Rodar no Blender:
#   g = {}; exec(open(r".../texturas_estrada.py", encoding="utf8").read(), g); g["gerar_texturas_estrada"]()
import os
_HERE = r"F:\RECLAIM 2026\reclaim\Art\Blender\scripts"
exec(open(os.path.join(_HERE, "texturas_construcoes.py"), encoding="utf8").read(), globals())

PASTA_ESTRADA = r"F:\RECLAIM 2026\reclaim\Assets\Art\Roads\Textures"
N_ESTRADA = 1024


def _lisa(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def _cor(*c):
    return np.array(c, dtype=np.float64)[None, None, :]


def _rastro(n):
    u, v = _grid(n)
    grande = _noise(n, 2.2, seed=301)
    medio = _noise(n, 1.3, seed=302)
    fino = _noise(n, 0.5, seed=303)
    pedras = np.clip((_noise(n, 0.8, seed=304) - 0.72) * 5, 0, 1)
    seco = _noise(n, 2.4, seed=306)
    # a trilha serpenteia um pouco ao longo do comprimento
    curva = (_noise(n, 2.8, fx=0.15, fy=1.0, seed=305) - 0.5) * 0.08
    c = u - 0.5 - curva
    rodas = np.exp(-((np.abs(c) - 0.19) / 0.055) ** 2)
    meio = np.exp(-(c / 0.07) ** 2)
    borda = np.abs(c)
    limite = 0.40 + (grande - 0.5) * 0.14 + (fino - 0.5) * 0.07
    alpha = _lisa(limite - borda, 0.0, 0.035)
    mato = _lisa(borda, 0.27, 0.40) * 0.9
    mato = np.maximum(mato, meio * _lisa(medio, 0.42, 0.62))
    mato = np.maximum(mato, _lisa(grande, 0.68, 0.85) * 0.6)
    mato = np.clip(mato * (1 - rodas * 0.85) * (0.7 + 0.6 * fino), 0, 1)
    terra = _cor(0.40, 0.30, 0.20) * (0.86 + 0.3 * (medio - 0.5) + 0.25 * (fino - 0.5))[..., None]
    terra = terra * (1 - 0.3 * rodas[..., None]) + _cor(0.47, 0.40, 0.31) * (0.35 * pedras[..., None])
    verde = _cor(0.27, 0.31, 0.14) * (1 - seco[..., None]) + _cor(0.46, 0.40, 0.24) * seco[..., None]
    verde = verde * (0.7 + 0.6 * fino[..., None])
    rgb = terra * (1 - mato[..., None]) + verde * mato[..., None]
    alt = 0.5 - 0.45 * rodas + 0.2 * meio + 0.25 * fino + 0.35 * pedras + 0.3 * mato
    return np.clip(rgb, 0, 1), alpha, alt


def _rachadura(mask, n, rng, x, y, ang, passos, larg):
    for _ in range(passos):
        ang += rng.normal(0, 0.35)
        x += math.cos(ang) * 2.0
        y += math.sin(ang) * 2.0
        if x < 2 or x > n - 3:
            break
        yi = int(y) % n
        xi = int(x)
        mask[max(0, yi - larg):yi + larg + 1, max(0, xi - larg):xi + larg + 1] = 1.0
        if rng.random() < 0.012:  # galho da rachadura
            _rachadura(mask, n, rng, x, y, ang + rng.choice((-1, 1)) * rng.uniform(0.6, 1.3),
                       int(passos * 0.4), max(0, larg - 1))


def _asfalto(n):
    rng = np.random.default_rng(41)
    u, v = _grid(n)
    medio = _noise(n, 1.8, seed=401)
    fino = _noise(n, 0.4, seed=402)
    brita = np.clip((_noise(n, 0.15, seed=403) - 0.62) * 4, 0, 1)
    grande = _noise(n, 2.4, seed=404)
    val = 0.20 + 0.07 * (medio - 0.5) + 0.05 * (fino - 0.5) + 0.10 * brita
    # remendos retangulares mais escuros/claros
    remendo = np.zeros((n, n))
    for _ in range(5):
        x0, w = rng.uniform(0.1, 0.7), rng.uniform(0.12, 0.3)
        y0, h = rng.uniform(0, 1), rng.uniform(0.08, 0.25)
        dv = np.abs(((v - y0 + 0.5) % 1.0) - 0.5)
        remendo = np.maximum(remendo, ((u > x0) & (u < x0 + w) & (dv < h / 2)) * rng.choice((-1.0, 1.0)))
    val = val + 0.05 * remendo
    # rachaduras longas e "couro de jacare" em manchas
    trinca = np.zeros((n, n))
    for _ in range(16):
        _rachadura(trinca, n, rng, rng.uniform(0.15, 0.85) * n, rng.uniform(0, n), rng.uniform(0, 2 * math.pi),
                   int(rng.uniform(60, 220)), int(rng.integers(0, 2)))
    rede = (np.abs(_noise(n, 1.4, seed=405) - 0.5) < 0.012) & (grande > 0.62)
    trinca = np.maximum(trinca, rede.astype(float))
    # mato nascendo nas frestas
    cresce = np.maximum(trinca, np.roll(trinca, 2, 0))
    cresce = np.maximum(cresce, np.roll(cresce, 2, 1)) * _lisa(_noise(n, 1.6, seed=406), 0.45, 0.6)
    # faixas pintadas, quase sumidas
    apaga = _lisa(_noise(n, 1.2, seed=407), 0.35, 0.7)
    tracejado = ((v * 3) % 1.0) < 0.55
    faixa_c = (np.abs(u - 0.5) < 0.012) & tracejado
    faixa_b = (np.abs(np.abs(u - 0.5) - 0.42) < 0.008)
    # bordas esfareladas: brita solta e terra tomando o asfalto
    borda = np.abs(u - 0.5)
    limite = 0.47 + (grande - 0.5) * 0.06 + (fino - 0.5) * 0.03
    alpha = _lisa(limite - borda, 0.0, 0.02)
    esfarela = _lisa(borda, limite - 0.06, limite - 0.005)
    rgb = np.repeat(val[..., None], 3, axis=2) * _cor(1.0, 0.98, 0.95)
    rgb = rgb * (1 - 0.65 * trinca[..., None])
    amarelo = _cor(0.55, 0.43, 0.12) * apaga[..., None] + rgb * (1 - apaga[..., None])
    branco = _cor(0.55, 0.54, 0.50) * apaga[..., None] + rgb * (1 - apaga[..., None])
    rgb = np.where(faixa_c[..., None], amarelo, rgb)
    rgb = np.where(faixa_b[..., None], branco, rgb)
    terra = _cor(0.36, 0.29, 0.20) * (0.8 + 0.4 * fino[..., None])
    rgb = rgb * (1 - esfarela[..., None] * 0.8) + terra * esfarela[..., None] * 0.8
    verde = _cor(0.24, 0.30, 0.12) * (0.7 + 0.6 * fino[..., None])
    rgb = rgb * (1 - cresce[..., None]) + verde * cresce[..., None]
    alt = 0.6 + 0.15 * brita + 0.05 * remendo - 0.6 * trinca - 0.3 * esfarela + 0.2 * cresce + 0.1 * fino
    return np.clip(rgb, 0, 1), alpha, alt


def _salvar_rgba(nome, rgb, alpha, pasta):
    n = rgb.shape[0]
    img = bpy.data.images.get(nome)
    if img is not None:
        bpy.data.images.remove(img)
    img = bpy.data.images.new(nome, n, n, alpha=True)
    px = np.dstack([rgb, alpha]).astype(np.float32)
    img.pixels.foreach_set(np.flipud(px).ravel())
    img.filepath_raw = os.path.join(pasta, nome + ".png")
    img.file_format = "PNG"
    img.alpha_mode = "STRAIGHT"
    img.save()


def gerar_texturas_estrada(n=N_ESTRADA):
    os.makedirs(PASTA_ESTRADA, exist_ok=True)
    feitos = []
    for nome, fn, forca in (("Terra", _rastro, 2.0), ("Asfalto", _asfalto, 3.0)):
        rgb, alpha, alt = fn(n)
        alt = (alt - alt.min()) / max(np.ptp(alt), 1e-6)
        _salvar_rgba("T_Estrada_%s_A" % nome, rgb, alpha, PASTA_ESTRADA)
        _salvar("T_Estrada_%s_N" % nome, _normal(alt, forca * 4.0 * n / 512), PASTA_ESTRADA, True)
        feitos.append(nome)
    return feitos
