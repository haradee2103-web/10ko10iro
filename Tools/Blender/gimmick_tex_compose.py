# 十個十色: ギミック用テクスチャの組み立て(numpy だけ。Blender からも、ほかの Python からも使える)
#
# make_gimmick_textures.py が Blender で焼いた「場」(ノイズ・ボロノイの値。どれも1枚の中でつながる=タイルできる)を受け取り、
# 1種類ごとに Albedo(RGBA) / Normal(RGB) / Mask(R 金属 / G 影(AO) / B 光る所・色の付く所 / A なめらかさ) を作る。
# 配列はすべて [行=v, 列=u]、行0が下(v=0)。値は 0〜1。Albedo は sRGB のまま書く。
import numpy as np

# 焼く場の注文: 名前 -> (種類, u方向の数, v方向の数, 細かさ, 粗さ, ゆがみ/ばらつき)
#   noise: 4D ノイズ(fBm)。0〜1 に正規化して使う
#   edge : ボロノイの「辺までの距離」(セルの大きさ1あたりの距離)
#   f1   : ボロノイの「いちばん近い点までの距離」
FIELDS = {
    "Ice": {
        "crack": ("edge", 3, 3, 0, 0.5, 1.0),
        "crack2": ("edge", 7, 7, 0, 0.5, 1.0),
        "cloud": ("noise", 3, 3, 6, 0.55, 0.0),
        "frost": ("noise", 16, 16, 8, 0.62, 0.0),
        "bubble": ("f1", 22, 22, 0, 0.5, 1.0),
        "mask": ("noise", 5, 5, 3, 0.5, 0.0),
    },
    "Wood": {
        "warp": ("noise", 1.5, 8, 4, 0.5, 0.0),
        "fine": ("noise", 3, 160, 3, 0.6, 0.0),
        "tone": ("noise", 2, 16, 3, 0.5, 0.0),
        "knot": ("f1", 3, 8, 0, 0.5, 1.0),
        "dirt": ("noise", 6, 6, 6, 0.6, 0.0),
        "pores": ("noise", 40, 400, 2, 0.5, 0.0),
    },
    "Metal": {
        "brush": ("noise", 2, 220, 3, 0.6, 0.0),
        "grime": ("noise", 4, 4, 7, 0.6, 0.0),
        "scratch": ("noise", 3, 30, 2, 0.5, 0.0),
        "scratch2": ("noise", 30, 3, 2, 0.5, 0.0),
        "spot": ("noise", 14, 14, 6, 0.6, 0.0),
        "dent": ("noise", 6, 6, 3, 0.5, 0.0),
    },
    "CrackedStone": {
        "crack": ("edge", 3, 3, 0, 0.5, 1.0),
        "crack2": ("edge", 8, 8, 0, 0.5, 1.0),
        "grain": ("noise", 7, 7, 8, 0.6, 0.0),
        "tone": ("noise", 2, 2, 4, 0.5, 0.0),
        "chip": ("f1", 18, 18, 0, 0.5, 1.0),
        "mask": ("noise", 4, 4, 3, 0.5, 0.0),
    },
    "Grate": {
        "rust": ("noise", 5, 5, 7, 0.6, 0.0),
        "fine": ("noise", 24, 24, 6, 0.6, 0.0),
        "streak": ("noise", 4, 40, 3, 0.5, 0.0),
    },
    "Plate": {
        "grain": ("noise", 6, 6, 8, 0.6, 0.0),
        "tone": ("noise", 2, 2, 4, 0.5, 0.0),
        "crack": ("edge", 5, 5, 0, 0.5, 1.0),
    },
    "Device": {
        "grime": ("noise", 4, 4, 7, 0.6, 0.0),
        "fine": ("noise", 20, 20, 6, 0.6, 0.0),
        "brush": ("noise", 2, 180, 3, 0.6, 0.0),
    },
}


# ---------------------------------------------------------------- 道具
def grid(n):
    c = (np.arange(n) + 0.5) / n
    U, V = np.meshgrid(c, c)
    return U, V


def nz(f, lo=1.0, hi=99.0):
    a, b = np.percentile(f, [lo, hi])
    return np.clip((f - a) / max(b - a, 1e-6), 0.0, 1.0)


def sstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def lerp(a, b, t):
    t = np.asarray(t)
    if np.ndim(a) == 1 or (np.ndim(a) == 3) or (np.ndim(b) == 1) or (np.ndim(b) == 3):
        if t.ndim == 2:
            t = t[..., None]
    return a + (b - a) * t


def col(*rgb):
    return np.array(rgb, dtype=np.float64)


def blur(h, sigma):
    """つながった(タイルする)ガウスぼかし。sigma はピクセル。"""
    n0, n1 = h.shape
    f0 = np.fft.fftfreq(n0)[:, None]
    f1 = np.fft.fftfreq(n1)[None, :]
    g = np.exp(-2.0 * (np.pi ** 2) * (sigma ** 2) * (f0 ** 2 + f1 ** 2))
    return np.real(np.fft.ifft2(np.fft.fft2(h) * g))


def normal_from_height(h, strength):
    """高さ(0〜1 くらい)から法線マップ(OpenGL 形式、緑が +v)。strength は1ピクセルの傾きの倍率。"""
    dx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * 0.5 * strength
    dy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * 0.5 * strength
    nx, ny, nzz = -dx, -dy, np.ones_like(h)
    ln = np.sqrt(nx * nx + ny * ny + nzz * nzz)
    return np.stack([nx / ln, ny / ln, nzz / ln], axis=-1) * 0.5 + 0.5


def cavity(h, sigma=6.0, k=4.0):
    """くぼみほど暗くなる影(AO の代わり)。"""
    d = blur(h, sigma) - h
    return 1.0 - np.clip(d * k, 0.0, 1.0)



def line(f, cover):
    """ボロノイの距離から線・点を作る。cover は全体のうち線(点)になる割合。単位に左右されない。"""
    t = max(float(np.percentile(f, cover * 100.0)), 1e-6)
    return 1.0 - sstep(0.0, t, f)


def rank(f, cover):
    """f を「cover の割合の所で 1」になる単位に直す(0 が線・点の中心)。"""
    return f / max(float(np.percentile(f, cover * 100.0)), 1e-6)


def hash1(i, seed=0.0):
    return np.mod(np.sin(i * 12.9898 + seed * 78.233) * 43758.5453, 1.0)


def pack(albedo, alpha, height, normal_strength, metal, ao, glow, smooth):
    n = albedo.shape[0]
    a = np.ones((n, n)) if alpha is None else alpha
    alb = np.concatenate([np.clip(albedo, 0, 1), np.clip(a, 0, 1)[..., None]], axis=-1)
    nor = normal_from_height(height, normal_strength)
    mask = np.stack([np.clip(metal, 0, 1) * np.ones((n, n)), np.clip(ao, 0, 1), np.clip(glow, 0, 1) * np.ones((n, n)),
                     np.clip(smooth, 0, 1)], axis=-1)
    return {"Albedo": alb, "Normal": nor, "Mask": mask}


# ---------------------------------------------------------------- 氷: 大きなひび・細かいひび・白い濁り・霜・閉じ込められた気泡
def ice(F, n):
    crack = line(F["crack"], 0.022)
    crack_glow = line(F["crack"], 0.09)          # ひびのまわりの白いにじみ
    fine = line(F["crack2"], 0.025) * sstep(0.5, 0.7, nz(F["mask"]))
    cloud = nz(F["cloud"])
    frost = nz(F["frost"])
    bubble = line(F["bubble"], 0.025) * sstep(0.55, 0.8, nz(F["mask"]) * 0.5 + cloud * 0.6)

    deep = col(0.36, 0.62, 0.82)
    clear = col(0.62, 0.84, 0.96)
    white = col(0.93, 0.97, 1.0)
    alb = lerp(deep, clear, sstep(0.2, 0.85, cloud))
    alb = lerp(alb, white, np.clip(crack_glow * 0.45 + crack * 0.8 + fine * 0.6 + sstep(0.55, 0.95, frost) * 0.35, 0, 1))
    alb = lerp(alb, white, bubble * 0.7)
    alpha = 0.2 + 0.28 * cloud + 0.4 * crack + 0.25 * fine + 0.18 * crack_glow + 0.12 * sstep(0.5, 1.0, frost) + 0.2 * bubble

    height = 0.25 * cloud + 0.06 * frost - 0.9 * crack - 0.45 * fine + 0.25 * bubble
    smooth = 0.93 - 0.35 * crack - 0.2 * fine - 0.3 * sstep(0.6, 1.0, frost)
    ao = cavity(height, 4.0, 2.5) * 0.25 + 0.75
    return pack(alb, alpha, height, 18.0, 0.0, ao, 0.0, smooth)


# ---------------------------------------------------------------- 木: 板張り(横向き 8 枚)・木目・節・継ぎ目・くぎ
def wood(F, n):
    U, V = grid(n)
    rows = 8
    rv = V * rows
    row = np.floor(rv)
    y = rv - row                                             # 板の中の位置 0〜1
    r1, r2, r3 = hash1(row, 1.0), hash1(row, 2.0), hash1(row, 3.0)
    # 継ぎ目(各段に1本、位置をずらす)
    ju = np.mod(U - r1, 1.0)
    jdist = np.minimum(ju, 1.0 - ju)                         # 継ぎ目までの u 距離(タイル単位)
    joint = 1.0 - sstep(0.0, 0.0035, jdist)
    plank = np.where(ju < 0.5, 0.0, 1.0)                     # 継ぎ目の左右で別の板
    gap = 1.0 - sstep(0.0, 0.045, np.minimum(y, 1.0 - y))   # 段の境のみぞ
    edge_round = sstep(0.0, 0.16, np.minimum(y, 1.0 - y))   # 板の角を丸める
    # 木目: 板ごとに年輪の位置をずらし、ゆがませる
    warp = nz(F["warp"]) - 0.5
    phase = (y * 3.2 + warp * 2.6 + r2 * 7.0 + plank * 3.1 + nz(F["tone"]) * 0.8) * 6.0
    rings = 0.5 + 0.5 * np.sin(phase * 2 * np.pi)
    grain = sstep(0.55, 1.0, rings) * 0.7 + nz(F["fine"]) * 0.45
    # 節
    kmask = hash1(np.floor(U * 3) + row * 7.0, 5.0) > 0.72
    kr = rank(F["knot"], 0.02)
    knot = (1.0 - sstep(0.6, 1.0, kr)) * kmask
    knot_ring = (0.5 + 0.5 * np.cos(kr * 2 * np.pi * 1.5)) * (1.0 - sstep(1.0, 3.0, kr)) * kmask
    # くぎ(継ぎ目の両側、板の上下)
    nail = np.zeros_like(U)
    for side in (-1.0, 1.0):
        nu = np.mod(r1 + side * 0.012 - U + 0.5, 1.0) - 0.5
        for yy in (0.25, 0.75):
            d = np.sqrt((nu * n) ** 2 + ((y - yy) * n / rows) ** 2)
            nail = np.maximum(nail, 1.0 - sstep(3.0, 5.0, d))

    tone = 0.82 + 0.3 * r3 + 0.12 * plank * (hash1(row, 9.0) - 0.5)
    light = col(0.62, 0.42, 0.24)
    dark = col(0.33, 0.19, 0.09)
    alb = lerp(light, dark, np.clip(grain * 0.75 + knot * 0.6 + knot_ring * 0.35, 0, 1)) * tone[..., None]
    dirt = nz(F["dirt"])
    alb = alb * (0.82 + 0.18 * dirt)[..., None]
    alb = lerp(alb, col(0.10, 0.06, 0.035), np.clip(gap + joint, 0, 1) * 0.9)
    alb = lerp(alb, col(0.30, 0.30, 0.32), nail)
    pores = nz(F["pores"])
    height = 0.55 * edge_round - 0.6 * gap - 0.5 * joint - 0.08 * grain - 0.05 * pores + 0.15 * knot + 0.25 * nail
    smooth = 0.28 + 0.12 * (1.0 - grain) - 0.1 * dirt + 0.35 * nail
    metal = 0.9 * nail
    ao = cavity(height, 6.0, 3.0)
    return pack(alb, None, height, 10.0, metal, ao, 0.0, smooth)


# ---------------------------------------------------------------- 金属: 鉄板(2×2 枚)・つなぎ目・リベット・ヘアライン・傷・汚れ
def metal(F, n):
    U, V = grid(n)
    pu, pv = U * 2, V * 2
    du = np.abs(pu - np.round(pu))
    dv = np.abs(pv - np.round(pv))
    seam = 1.0 - sstep(0.0, 0.012, np.minimum(du, dv))
    bevel = sstep(0.0, 0.05, np.minimum(du, dv))
    # リベット: つなぎ目に沿って 1 枚あたり 6 個
    rv = np.zeros_like(U)
    for (a, b) in ((pu, pv), (pv, pu)):
        along = b * 6
        c = np.abs(along - np.round(along)) / 6 / 2           # タイル単位 / 2(1 枚 = 0.5)
        across = np.abs(a - np.round(a)) / 2 - 0.022
        d = np.sqrt(c * c + across * across) * n
        rv = np.maximum(rv, 1.0 - sstep(4.5, 6.0, d))
    rdome = np.sqrt(np.clip(rv, 0, 1))
    brush = nz(F["brush"])
    grime = nz(F["grime"])
    spot = nz(F["spot"])
    s1 = 1.0 - sstep(0.0, 0.015, np.abs(nz(F["scratch"]) - 0.5))
    s2 = 1.0 - sstep(0.0, 0.012, np.abs(nz(F["scratch2"]) - 0.5))
    scratch = np.clip(s1 * sstep(0.5, 0.8, spot) + s2 * sstep(0.6, 0.85, 1 - spot), 0, 1)
    dirt = sstep(0.62, 1.0, grime) * 0.55 + seam * 0.5 + (1 - bevel) * 0.2

    steel = col(0.56, 0.58, 0.61)
    alb = steel * (0.88 + 0.12 * brush)[..., None]
    alb = lerp(alb, col(0.25, 0.23, 0.21), np.clip(dirt, 0, 1))
    alb = lerp(alb, col(0.78, 0.79, 0.8), scratch * 0.8)
    alb = lerp(alb, col(0.15, 0.15, 0.16), seam * 0.9)
    alb = lerp(alb, col(0.62, 0.62, 0.62), rdome * 0.6)
    height = 0.4 * bevel - 0.4 * seam + 0.5 * rdome - 0.06 * scratch + 0.06 * nz(F["dent"]) + 0.02 * brush
    smooth = 0.62 + 0.1 * brush - 0.42 * np.clip(dirt, 0, 1) + 0.15 * scratch
    metal_ = 0.95 - 0.55 * np.clip(dirt, 0, 1)
    ao = cavity(height, 5.0, 3.0)
    return pack(alb, None, height, 9.0, metal_, ao, 0.0, smooth)


# ---------------------------------------------------------------- ひびの床: 割れかけた石板(深いひび・細かいひび・欠け)
def cracked_stone(F, n):
    crack = line(F["crack"], 0.035)
    crack_edge = line(F["crack"], 0.09)
    fine = line(F["crack2"], 0.035) * sstep(0.4, 0.7, nz(F["mask"]))
    grain = nz(F["grain"])
    tone = nz(F["tone"])
    chip = line(F["chip"], 0.05) * sstep(0.6, 0.85, grain)
    stone = lerp(col(0.40, 0.34, 0.29), col(0.52, 0.46, 0.40), tone)
    alb = stone * (0.78 + 0.3 * grain)[..., None]
    alb = lerp(alb, col(0.30, 0.25, 0.21), crack_edge * 0.5)
    alb = lerp(alb, col(0.06, 0.04, 0.03), np.clip(crack + fine * 0.7, 0, 1))
    alb = lerp(alb, col(0.58, 0.52, 0.46), chip * 0.5)
    height = 0.35 * grain - 1.2 * crack - 0.3 * crack_edge - 0.4 * fine - 0.2 * chip
    smooth = 0.22 + 0.12 * grain - 0.15 * crack
    ao = cavity(height, 6.0, 2.5)
    return pack(alb, None, height, 12.0, 0.0, ao, 0.0, smooth)


# ---------------------------------------------------------------- 鉄格子: 縦の丸棒 4 本・横の帯 1 本(すき間は抜く)・さび
def grate(F, n):
    U, V = grid(n)
    bars, bw = 4, 0.075                                       # タイル単位の太さの半分を bw / bars で
    bu = np.abs(U * bars - np.round(U * bars)) / bars        # 棒の中心からの距離
    vbar = np.clip(1.0 - bu / (bw / 2 * 1.0), 0.0, 1.0)
    vprof = np.sqrt(np.clip(1.0 - (bu / (bw / 2)) ** 2, 0.0, 1.0))
    bv = np.abs(V - np.round(V))
    band_w = 0.05
    hband = (bv < band_w).astype(float)
    hprof = sstep(0.0, 0.015, band_w - bv)
    solid = np.clip(np.maximum(vbar > 0, hband), 0, 1)
    rust = sstep(0.5, 0.9, nz(F["rust"]) * 0.7 + nz(F["streak"]) * 0.45)
    fine = nz(F["fine"])
    iron = col(0.24, 0.24, 0.26) * (0.85 + 0.25 * fine)[..., None]
    alb = lerp(iron, col(0.40, 0.20, 0.09) * (0.8 + 0.3 * fine)[..., None], rust)
    height = np.maximum(vprof * 0.8, hprof * 0.6) * solid + (hband * 0.25) + 0.05 * fine * solid
    # 横の帯の上では棒が帯の前に出る
    height = np.where(hband > 0, np.maximum(height, 0.6 * hprof + vprof * 0.9 * (vbar > 0)), height)
    smooth = (0.5 - 0.35 * rust) * solid
    metal_ = (0.8 - 0.6 * rust) * solid
    ao = cavity(height, 4.0, 2.0)
    return pack(alb, solid, height, 14.0, metal_, ao, 0.0, smooth)


# ---------------------------------------------------------------- スイッチ: 1 面に 1 枚の石の円盤(ルーンの輪・中央のくぼみ)。B は色が付いて光る所
def plate(F, n):
    U, V = grid(n)
    x, y = U - 0.5, V - 0.5
    r = np.sqrt(x * x + y * y)
    ang = np.arctan2(y, x)
    border = np.minimum(np.minimum(U, 1 - U), np.minimum(V, 1 - V))
    bevel = sstep(0.0, 0.07, border)
    frame = (1.0 - sstep(0.075, 0.09, border)) * sstep(0.0, 0.02, border)
    ring_outer = (1.0 - sstep(0.004, 0.012, np.abs(r - 0.40)))
    ring_inner = (1.0 - sstep(0.004, 0.012, np.abs(r - 0.29)))
    # ルーン: 輪の間に 12 個の刻み(角度ごとに形を変える)
    seg = np.floor((ang / (2 * np.pi) + 0.5) * 12)
    a_in = ((ang / (2 * np.pi) + 0.5) * 12) - seg - 0.5   # -0.5〜0.5
    rr = (r - 0.345) / 0.04                                 # -1〜1 が輪の帯
    h1, h2 = hash1(seg, 11.0), hash1(seg, 13.0)
    stroke = np.zeros_like(U)
    stroke = np.maximum(stroke, (1 - sstep(0.04, 0.08, np.abs(a_in))) * (np.abs(rr) < 0.8))
    stroke = np.maximum(stroke, (1 - sstep(0.05, 0.12, np.abs(rr - (h1 - 0.5) * 1.2))) * (np.abs(a_in) < 0.3))
    stroke = np.maximum(stroke, (1 - sstep(0.04, 0.08, np.abs(a_in - (h2 - 0.5) * 0.6 - rr * 0.25))) * (np.abs(rr) < 0.7) * (h2 > 0.4))
    stroke = stroke * (np.abs(rr) < 1.0)
    center = 1.0 - sstep(0.12, 0.13, r)
    center_ring = 1.0 - sstep(0.004, 0.012, np.abs(r - 0.125))
    glow = np.clip(ring_outer + ring_inner + stroke + center_ring * 0.9 + center * 0.35, 0, 1)
    grain = nz(F["grain"])
    tone = nz(F["tone"])
    crack = line(F["crack"], 0.025) * (r > 0.43) * sstep(0.6, 0.8, tone)
    stone = lerp(col(0.34, 0.33, 0.35), col(0.45, 0.44, 0.46), tone) * (0.8 + 0.3 * grain)[..., None]
    alb = lerp(stone, col(0.16, 0.15, 0.16), np.clip(frame * 0.6 + crack, 0, 1))
    alb = lerp(alb, col(0.75, 0.75, 0.75), glow * 0.5)      # 光る所は明るめに(色は _BaseColor が付ける)
    height = 0.5 * bevel - 0.35 * frame + 0.15 * grain - 0.45 * glow - 0.2 * center - 0.3 * crack
    smooth = 0.3 + 0.15 * grain + 0.3 * glow
    ao = cavity(height, 5.0, 2.5)
    return pack(alb, None, height, 10.0, 0.0, ao, glow, smooth)


# ---------------------------------------------------------------- 装置: 黒い金属の筐体・パネル・通気口・光る導線(B)・ボルト
def device(F, n):
    U, V = grid(n)
    grime = nz(F["grime"])
    fine = nz(F["fine"])
    brush = nz(F["brush"])
    # パネル: 上下 2 段(下段はさらに左右 2 枚)
    pv = V * 2
    dv = np.abs(pv - np.round(pv)) / 2
    lower = V < 0.5
    du = np.where(lower, np.abs(U * 2 - np.round(U * 2)) / 2, np.minimum(U, 1 - U))
    panel_d = np.minimum(dv, du)
    seam = 1.0 - sstep(0.0, 0.006, panel_d)
    bevel = sstep(0.0, 0.03, panel_d)
    # 通気口: 上段の中央に横長のすき間 6 本
    vy = (V - 0.62) / 0.26
    inside = (vy > 0) & (vy < 1) & (np.abs(U - 0.5) < 0.3)
    slot_y = np.abs(vy * 6 - np.floor(vy * 6) - 0.5)
    vent = inside * (1.0 - sstep(0.18, 0.26, slot_y)) * (1.0 - sstep(0.26, 0.29, np.abs(U - 0.5)))
    # 導線: 下段の板に回路のような線(B に入れる)
    gx = np.abs(U * 8 - np.round(U * 8)) / 8
    gy = np.abs(V * 8 - np.round(V * 8)) / 8
    cellx, celly = np.floor(U * 4), np.floor(V * 4)
    pick = hash1(cellx * 4 + celly, 21.0)
    lineh = (1 - sstep(0.004, 0.008, gy)) * (pick > 0.35)
    linev = (1 - sstep(0.004, 0.008, gx)) * (pick < 0.65)
    wire = np.clip(lineh + linev, 0, 1) * lower * sstep(0.02, 0.03, panel_d)
    node = np.zeros_like(U)
    nu = np.abs(U * 8 - np.round(U * 8)) / 8
    nv = np.abs(V * 8 - np.round(V * 8)) / 8
    dnode = np.sqrt(nu * nu + nv * nv)
    node = (1 - sstep(0.012, 0.018, dnode)) * lower * (hash1(np.round(U * 8) * 9 + np.round(V * 8), 4.0) > 0.6)
    # 上段の帯(光る細い横線)
    strip = (1 - sstep(0.004, 0.008, np.abs(V - 0.56))) * (np.abs(U - 0.5) < 0.42)
    glow = np.clip(wire + node + strip, 0, 1)
    # ボルト: 各パネルの四隅
    bolt = np.zeros_like(U)
    for cu in (0.04, 0.46, 0.54, 0.96):
        for cv in (0.04, 0.46, 0.54, 0.96):
            d = np.sqrt((U - cu) ** 2 + (V - cv) ** 2) * n
            bolt = np.maximum(bolt, 1 - sstep(4.0, 5.5, d))
    case = col(0.20, 0.21, 0.23) * (0.85 + 0.15 * brush + 0.1 * fine)[..., None]
    alb = lerp(case, col(0.10, 0.10, 0.11), np.clip(sstep(0.5, 0.95, grime) * 0.6 + seam, 0, 1))
    alb = lerp(alb, col(0.04, 0.04, 0.045), vent)
    alb = lerp(alb, col(0.38, 0.38, 0.38), bolt * 0.7)
    alb = lerp(alb, col(0.55, 0.55, 0.55), glow * 0.6)
    height = 0.4 * bevel - 0.4 * seam - 0.6 * vent - 0.2 * glow + 0.4 * np.sqrt(bolt) + 0.02 * fine
    smooth = 0.5 + 0.1 * brush - 0.3 * sstep(0.5, 0.95, grime) + 0.2 * glow
    metal_ = 0.75 - 0.4 * sstep(0.5, 0.95, grime) - 0.5 * glow
    ao = cavity(height, 4.0, 3.0)
    return pack(alb, None, height, 10.0, metal_, ao, glow, smooth)


COMPOSERS = {
    "Ice": ice, "Wood": wood, "Metal": metal, "CrackedStone": cracked_stone,
    "Grate": grate, "Plate": plate, "Device": device,
}
