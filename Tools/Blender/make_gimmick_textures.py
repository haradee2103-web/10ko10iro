# 十個十色: ギミック(氷・木・金属・ひびの床・鉄格子・スイッチ・装置)のテクスチャを Blender で作る。
#
# 使い方(リポジトリのルートで):
#   "C:\Program Files\Blender Foundation\Blender 5.1\blender.exe" --background --factory-startup ^
#       --python Tools/Blender/make_gimmick_textures.py
#
# しくみ
#   1. Blender のノイズ・ボロノイ(4D)を「ドーナツ形の座標」で読み、1枚の上下左右がつながる(タイルできる)模様にする
#   2. 平面にその値を焼き付けて(Cycles の Emit ベイク)、数値として取り出す
#   3. gimmick_tex_compose.py が、焼いた値から Albedo / Normal / Mask を組み立てる(板張り・リベット・ルーンなどの形もここ)
# 書き出し先: Assets/Textures/Gimmick/<種類>_Albedo.png / _Normal.png / _Mask.png
#   Mask: R 金属 / G くぼみの影(AO) / B 色が付いて光る所 / A なめらかさ
# Unity 側では JikkoToiro/Gimmick シェーダーが、箱の大きさに合わせて(引き伸ばさずに)貼る。
import math
import os
import sys
import time
import traceback

import bpy
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.normpath(os.path.join(HERE, "..", ".."))
OUT_DIR = os.path.join(REPO, "Assets", "Textures", "Gimmick")
LOG_DIR = os.path.join(REPO, "Logs", "Blender")
SIZE = 1024
sys.path.insert(0, HERE)
import gimmick_tex_compose as G  # noqa: E402

TAU = math.pi * 2.0


def log(msg):
    print(msg)
    with open(os.path.join(LOG_DIR, "gimmick_log.txt"), "a", encoding="utf-8") as f:
        f.write(msg + "\n")


# ---------------------------------------------------------------- シーン
def setup():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 1
    if hasattr(sc.cycles, "use_denoising"):
        sc.cycles.use_denoising = False
    sc.render.bake.margin = 0
    bpy.ops.mesh.primitive_plane_add(size=1.0)
    ob = bpy.context.active_object
    mat = bpy.data.materials.new("Bake")
    mat.use_nodes = True
    ob.data.materials.append(mat)
    return ob, mat


def math_node(nt, op, a, b=None):
    n = nt.nodes.new("ShaderNodeMath")
    n.operation = op
    if isinstance(a, (int, float)):
        n.inputs[0].default_value = a
    else:
        nt.links.new(a, n.inputs[0])
    if b is not None:
        if isinstance(b, (int, float)):
            n.inputs[1].default_value = b
        else:
            nt.links.new(b, n.inputs[1])
    return n.outputs[0]


def torus_coords(nt, sep, su, sv):
    """UV(0〜1)を 4D のドーナツ面に写す。u 方向に su 個、v 方向に sv 個の模様が並び、端どうしがつながる。"""
    u, v = sep.outputs[0], sep.outputs[1]
    au = math_node(nt, "MULTIPLY", u, TAU)
    av = math_node(nt, "MULTIPLY", v, TAU)
    ru, rv = su / TAU, sv / TAU
    x = math_node(nt, "MULTIPLY", math_node(nt, "COSINE", au), ru)
    y = math_node(nt, "MULTIPLY", math_node(nt, "SINE", au), ru)
    z = math_node(nt, "MULTIPLY", math_node(nt, "COSINE", av), rv)
    w = math_node(nt, "MULTIPLY", math_node(nt, "SINE", av), rv)
    comb = nt.nodes.new("ShaderNodeCombineXYZ")
    nt.links.new(x, comb.inputs[0])
    nt.links.new(y, comb.inputs[1])
    nt.links.new(z, comb.inputs[2])
    return comb.outputs[0], w


def set_input(node, name, value):
    s = node.inputs.get(name)
    if s is not None:
        s.default_value = value


def field_socket(nt, sep, spec):
    kind, su, sv, detail, rough, extra = spec
    vec, w = torus_coords(nt, sep, su, sv)
    if kind == "noise":
        n = nt.nodes.new("ShaderNodeTexNoise")
        n.noise_dimensions = "4D"
        if hasattr(n, "noise_type"):
            n.noise_type = "FBM"
        if hasattr(n, "normalize"):
            n.normalize = True
        set_input(n, "Scale", 1.0)
        set_input(n, "Detail", float(detail))
        set_input(n, "Roughness", float(rough))
        set_input(n, "Distortion", 0.0)
        nt.links.new(vec, n.inputs["Vector"])
        nt.links.new(w, n.inputs["W"])
        return n.outputs["Fac"]
    n = nt.nodes.new("ShaderNodeTexVoronoi")
    n.voronoi_dimensions = "4D"
    n.feature = "DISTANCE_TO_EDGE" if kind == "edge" else "F1"
    if kind != "edge":
        n.distance = "EUCLIDEAN"
    set_input(n, "Scale", 1.0)
    set_input(n, "Randomness", float(extra))
    nt.links.new(vec, n.inputs["Vector"])
    nt.links.new(w, n.inputs["W"])
    return n.outputs["Distance"]


def bake_fields(ob, mat, specs):
    """specs(最大3つ)の値を R/G/B に入れて焼き、(SIZE, SIZE, 3) の配列で返す。"""
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    emi = nt.nodes.new("ShaderNodeEmission")
    set_input(emi, "Strength", 1.0)
    comb = nt.nodes.new("ShaderNodeCombineColor")
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(tc.outputs["UV"], sep.inputs[0])
    for i, spec in enumerate(specs):
        nt.links.new(field_socket(nt, sep, spec), comb.inputs[i])
    nt.links.new(comb.outputs[0], emi.inputs["Color"])
    nt.links.new(emi.outputs[0], out.inputs["Surface"])

    img = bpy.data.images.new("bake", SIZE, SIZE, alpha=False, float_buffer=True)
    img.colorspace_settings.name = "Non-Color"
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    for n in nt.nodes:
        n.select = False
    tex.select = True
    nt.nodes.active = tex

    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.bake(type="EMIT", margin=0, use_clear=True)

    arr = np.empty(SIZE * SIZE * 4, dtype=np.float32)
    img.pixels.foreach_get(arr)
    bpy.data.images.remove(img)
    return arr.reshape(SIZE, SIZE, 4)[..., :3].astype(np.float64)


def save_png(path, data):
    n = data.shape[0]
    rgba = np.ones((n, n, 4), dtype=np.float32)
    rgba[..., :data.shape[2]] = np.clip(data, 0.0, 1.0)
    img = bpy.data.images.new(os.path.basename(path), n, n, alpha=True, float_buffer=False)
    img.colorspace_settings.name = "Non-Color"   # 値をそのまま書く(Albedo は sRGB の値で作ってある)
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    os.makedirs(LOG_DIR, exist_ok=True)
    open(os.path.join(LOG_DIR, "gimmick_log.txt"), "w", encoding="utf-8").close()
    done = os.path.join(LOG_DIR, "gimmick_done.txt")
    if os.path.exists(done):
        os.remove(done)
    t0 = time.time()
    try:
        ob, mat = setup()
        log(f"Blender {bpy.app.version_string} / size {SIZE}")
        for name, compose in G.COMPOSERS.items():
            t = time.time()
            items = list(G.FIELDS[name].items())
            fields = {}
            for i in range(0, len(items), 3):
                chunk = items[i:i + 3]
                arr = bake_fields(ob, mat, [spec for _, spec in chunk])
                for j, (key, _) in enumerate(chunk):
                    fields[key] = arr[..., j]
            for key, f in fields.items():
                log(f"  {name}.{key}: min {f.min():.3f} max {f.max():.3f} mean {f.mean():.3f}")
            maps = compose(fields, SIZE)
            for kind, data in maps.items():
                save_png(os.path.join(OUT_DIR, f"{name}_{kind}.png"), data)
            log(f"{name}: {time.time() - t:.1f}s")
        with open(done, "w", encoding="utf-8") as f:
            f.write(f"ok {time.time() - t0:.1f}s")
    except Exception:
        tb = traceback.format_exc()
        log(tb)
        with open(done, "w", encoding="utf-8") as f:
            f.write("error\n" + tb)


main()
