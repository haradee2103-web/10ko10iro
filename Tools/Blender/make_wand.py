# 十個十色: 手元のビーム発射ワンドを作って FBX に書き出す。
#
# 使い方(リポジトリのルートで):
#   "C:\Program Files\Blender Foundation\Blender 5.1\blender.exe" --background --factory-startup ^
#       --python Tools/Blender/make_wand.py -- [--out 出力先FBX] [--preview 出力フォルダ]
#
# 作るもの: Assets/Resources/Wand.fbx (Resources に置くので、実行時に Resources.Load("Wand") で読める)
#   下から 石突き(金属) → 握り(革・巻き紐) → 金属の輪 → 柄(木) → 金属の輪 → 台座(金属の受け皿と爪4本)
#   全長 約 0.34m(Unity では 0.24m に縮めて持たせる)。マテリアルは 3 つ: WandMetal / WandGrip / WandWood (Unity 側で付け替える)
#   空のオブジェクト(Unity では空の Transform になる)
#     Butt      … 石突きの端(原点)
#     GemSocket … 宝石の中心。ここに今の塗る色の宝石をはめる(直径 = GEM_R×2)
#     Tip       … ビームが出る所(宝石の先)
#   Unity では Butt→Tip の向きを見て持たせるので、軸の向き(Blender の Z 上 / Unity の Y 上)に左右されない。
import math
import os
import sys

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.normpath(os.path.join(HERE, "..", ".."))

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = os.path.join(REPO, "Assets", "Resources", "Wand.fbx")
PREVIEW = None
for i, a in enumerate(argv):
    if a == "--out":
        OUT = argv[i + 1]
    if a == "--preview":
        PREVIEW = argv[i + 1]

R = 1.5           # 太さの倍率(一人称で見た時に細く見えないよう、ゲーム向けに太めにする)
GEM_R = 0.036     # 宝石の半径(Unity でもこの大きさにそろえる)
GEM_Z = 0.278 + GEM_R * 0.8   # 宝石の中心の高さ(受け皿に少し沈める)
SEG = 40


# ---------------------------------------------------------------- 道具
def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name, color, metallic, rough):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*color, 1.0)
    b.inputs["Metallic"].default_value = metallic
    b.inputs["Roughness"].default_value = rough
    return m


def smooth(ob):
    for p in ob.data.polygons:
        p.use_smooth = True


def give(ob, m):
    ob.data.materials.clear()
    ob.data.materials.append(m)
    smooth(ob)
    return ob


def cyl(r1, r2, z0, z1, m, seg=SEG):
    bpy.ops.mesh.primitive_cone_add(vertices=seg, radius1=r1, radius2=r2, depth=z1 - z0,
                                    location=(0, 0, (z0 + z1) / 2))
    return give(bpy.context.active_object, m)


def torus(major, minor, z, m):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor, major_segments=SEG,
                                     minor_segments=12, location=(0, 0, z))
    return give(bpy.context.active_object, m)


def sphere(r, z, sz, m):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=SEG, ring_count=16, radius=r, location=(0, 0, z))
    ob = bpy.context.active_object
    ob.scale = (1, 1, sz)
    bpy.ops.object.transform_apply(scale=True)
    return give(ob, m)


def prong(angle, m):
    """宝石を抱える爪: 受け皿の縁から外へふくらみ、宝石の上で内側へ曲がる細い棒。"""
    cu = bpy.data.curves.new("Prong", "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = 0.0024 * R
    cu.bevel_resolution = 3
    cu.use_fill_caps = True
    sp = cu.splines.new("BEZIER")
    pts = [(0.017 * R, 0.276), (GEM_R * 1.12, GEM_Z - 0.004), (GEM_R * 0.62, GEM_Z + GEM_R * 0.78)]
    sp.bezier_points.add(len(pts) - 1)
    c, s = math.cos(angle), math.sin(angle)
    for bp, (r, z) in zip(sp.bezier_points, pts):
        bp.co = Vector((r * c, r * s, z))
        bp.handle_left_type = bp.handle_right_type = "AUTO"
    sp.bezier_points[0].radius = 1.3
    sp.bezier_points[-1].radius = 0.6
    ob = bpy.data.objects.new("Prong", cu)
    bpy.context.scene.collection.objects.link(ob)
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.convert(target="MESH")
    ob = bpy.context.active_object
    return give(ob, m)


def empty(name, z, parent):
    e = bpy.data.objects.new(name, None)
    e.empty_display_size = 0.01
    e.location = (0, 0, z)
    bpy.context.scene.collection.objects.link(e)
    e.parent = parent
    return e


# ---------------------------------------------------------------- 形
def build():
    metal = mat("WandMetal", (0.83, 0.62, 0.30), 1.0, 0.28)
    grip = mat("WandGrip", (0.16, 0.08, 0.05), 0.0, 0.65)
    wood = mat("WandWood", (0.30, 0.17, 0.09), 0.0, 0.45)
    parts = []

    # 石突き: 丸い金属の玉と、握りへつなぐ短い首
    parts.append(sphere(0.019 * R, 0.012, 0.75, metal))
    parts.append(cyl(0.013 * R, 0.016 * R, 0.018, 0.026, metal))
    # 握り(わずかにふくらむ)と、巻き紐(細い輪を斜めに重ねる)
    parts.append(cyl(0.0150 * R, 0.0145 * R, 0.026, 0.142, grip))
    for i in range(9):
        z = 0.034 + i * 0.0128
        t = torus(0.0152 * R, 0.0021 * R, z, grip)
        t.rotation_euler = (math.radians(8), 0, math.radians(i * 40))
        parts.append(t)
    # 金属の輪 → 木の柄(先へ細くなる) → 金属の輪
    parts.append(torus(0.0172 * R, 0.0040 * R, 0.145, metal))
    parts.append(cyl(0.0135 * R, 0.0102 * R, 0.148, 0.250, wood))
    parts.append(torus(0.0128 * R, 0.0034 * R, 0.252, metal))
    # 宝石の台座: 受け皿と、宝石を抱える爪 4 本
    parts.append(cyl(0.0105 * R, 0.0185 * R, 0.254, 0.278, metal))
    parts.append(torus(0.0182 * R, 0.0022 * R, 0.278, metal))
    for k in range(4):
        parts.append(prong(math.radians(45 + 90 * k), metal))

    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[2]
    bpy.ops.object.join()
    wand = bpy.context.active_object
    wand.name = "Wand"
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    # 法線をなめらかに(角は保つ)
    if hasattr(bpy.ops.object, "shade_auto_smooth"):
        bpy.ops.object.shade_auto_smooth(angle=math.radians(40))

    empty("Butt", 0.0, wand)
    empty("GemSocket", GEM_Z, wand)
    empty("Tip", GEM_Z + GEM_R + 0.006, wand)
    return wand


def export(wand):
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(
        filepath=OUT, use_selection=True, object_types={"MESH", "EMPTY"},
        apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
        bake_space_transform=False, mesh_smooth_type="FACE", add_leaf_bones=False,
        use_mesh_modifiers=True, path_mode="AUTO", embed_textures=False)
    print("exported", OUT)


# ---------------------------------------------------------------- 確認用の画像
def preview(wand, folder):
    os.makedirs(folder, exist_ok=True)
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.samples = 48
    sc.cycles.device = "CPU"
    sc.render.resolution_x, sc.render.resolution_y = 640, 900
    sc.render.film_transparent = False
    world = bpy.data.worlds.new("W")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.05, 0.05, 0.07, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.6
    sc.world = world
    # 宝石の代わりの透明な球(位置の確認用)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=GEM_R, location=(0, 0, GEM_Z))
    gem = bpy.context.active_object
    gm = bpy.data.materials.new("GemPreview")
    gm.use_nodes = True
    b = gm.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (0.9, 0.1, 0.15, 1)
    b.inputs["Roughness"].default_value = 0.05
    b.inputs["Transmission Weight"].default_value = 0.6
    gem.data.materials.append(gm)
    for name, loc, power in (("Key", (0.4, -0.5, 0.6), 60), ("Fill", (-0.5, -0.3, 0.2), 20), ("Rim", (0.0, 0.5, 0.5), 40)):
        ld = bpy.data.lights.new(name, "AREA")
        ld.energy = power
        ld.size = 0.4
        lo = bpy.data.objects.new(name, ld)
        lo.location = loc
        lo.rotation_euler = (Vector((0, 0, 0.17)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        sc.collection.objects.link(lo)
    cd = bpy.data.cameras.new("Cam")
    cd.lens = 70
    cam = bpy.data.objects.new("Cam", cd)
    sc.collection.objects.link(cam)
    sc.camera = cam
    for i, (loc, target) in enumerate((((0.0, -0.75, 0.2), (0, 0, 0.17)), ((0.18, -0.22, 0.42), (0, 0, 0.28)))):
        cam.location = loc
        cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = os.path.join(folder, f"wand_preview_{i}.png")
        bpy.ops.render.render(write_still=True)


clear()
w = build()
export(w)
if PREVIEW:
    preview(w, PREVIEW)
