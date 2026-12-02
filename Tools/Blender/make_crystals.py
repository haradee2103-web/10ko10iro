# 十個十色: 塗れる物(Paintable)用の水晶モデルを作って FBX に書き出す。
#
# 使い方(リポジトリのルートで):
#   "C:\Program Files\Blender Foundation\Blender 5.1\blender.exe" --background --factory-startup ^
#       --python Tools/Blender/make_crystals.py -- [--preview 出力フォルダ]
#
# 作るもの(Assets/Models/Crystal/)
#   CrystalBlockA/B/C.fbx  Unity の Cube と同じ大きさ(中心が原点、-0.5〜0.5 の立方体にぴったり)
#   CrystalOrb.fbx         Unity の Sphere と同じ大きさ(直径1)
# 決まりごと
#   - 当たり判定(BoxCollider / SphereCollider)と見た目がずれないよう、外形は元の Cube / Sphere に収める
#   - 縦横比の違うスケールで引き伸ばされても崩れないよう、面取り・カット面は浅く小さく
#   - カット面がはっきり見えるよう法線は面ごとに平ら(フラットシェーディング)
#   - ブロックは全部「立方体の対称形」(軸を入れ替えても同じ形)なので、どの向きに引き伸ばしても同じ見え方になる
# --preview を付けると、単体と引き伸ばした状態のプレビュー画像も書き出す。

import itertools
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.normpath(os.path.join(HERE, "..", ".."))
OUT_DIR = os.path.join(REPO, "Assets", "Models", "Crystal")

# ---------------------------------------------------------------- 形の定義
# ブロックは「点の集まりの凸包」で作る。P(a, b, c) は (a, b, c) の並べ替えと符号違いをすべて集めた点。
# a = 0.5 の点が各面のテーブル(いちばん外の平らな面)の角になり、外形がちょうど -0.5〜0.5 に収まる。
BLOCKS = {
    # A: クッションカット。広いテーブルのまわりに浅い斜面、辺に細い面取り、角に小さな三角
    "CrystalBlockA": [(0.5, 0.40, 0.40), (0.478, 0.478, 0.36), (0.465, 0.465, 0.465)],
    # B: ステップカット。テーブルから2段の浅い段で辺へ下りる
    "CrystalBlockB": [(0.5, 0.35, 0.35), (0.49, 0.43, 0.43), (0.476, 0.476, 0.41), (0.464, 0.464, 0.464)],
    # C: ブリリアント風。各面の辺の中ほどに菱形のカット面が並ぶ
    "CrystalBlockC": [(0.5, 0.30, 0.30), (0.484, 0.44, 0.0), (0.47, 0.47, 0.33), (0.46, 0.46, 0.46)],
}
ORB = "CrystalOrb"


def perm_points(a, b, c):
    pts = set()
    for perm in set(itertools.permutations((a, b, c))):
        for sx, sy, sz in itertools.product((1, -1), repeat=3):
            pts.add((round(perm[0] * sx, 6), round(perm[1] * sy, 6), round(perm[2] * sz, 6)))
    return pts


def hull_mesh(name, point_sets):
    pts = set()
    for s in point_sets:
        pts |= perm_points(*s)
    bm = bmesh.new()
    for p in pts:
        bm.verts.new(p)
    bmesh.ops.convex_hull(bm, input=bm.verts[:])
    # 同じ平面の三角形をまとめて、カット面を1枚の多角形にする
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(0.5), verts=bm.verts[:], edges=bm.edges[:])
    loose = [v for v in bm.verts if not v.link_faces]
    if loose:
        bmesh.ops.delete(bm, geom=loose, context="VERTS")
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    return me


def orb_mesh(name):
    # ローポリのアイコスフィア(80面。bmesh の subdivisions=2 が Blender の UI の「細分化 1」にあたる)。
    # 頂点を半径 0.5 に置くので直径1の球にちょうど収まる(面の中心は少し内側 ≒ 0.47)。
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=0.5)
    for v in bm.verts:
        v.co = v.co.normalized() * 0.5
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    return me


def flat(me):
    for p in me.polygons:
        p.use_smooth = False
    return me


# ---------------------------------------------------------------- シーン
def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.scene.unit_settings.scale_length = 1.0


def make_object(me, name=None):
    ob = bpy.data.objects.new(name or me.name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def export_fbx(ob, path):
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    # Unity 向け: Y が上・-Z が前、軸の変換は頂点に焼き込む(Unity で回転 0・スケール 1 になる)
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"MESH"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        use_tspace=False,
        add_leaf_bones=False,
        bake_anim=False,
        use_custom_props=False,
        path_mode="STRIP",
    )


def report(ob):
    me = ob.data
    xs = [v.co for v in me.vertices]
    lo = Vector((min(v.x for v in xs), min(v.y for v in xs), min(v.z for v in xs)))
    hi = Vector((max(v.x for v in xs), max(v.y for v in xs), max(v.z for v in xs)))
    tris = sum(len(p.vertices) - 2 for p in me.polygons)
    # Unity で面ごとに法線を分けた時の頂点数(= 各面の角の数の合計)
    split = sum(len(p.vertices) for p in me.polygons)
    print(f"[crystal] {ob.name}: verts {len(me.vertices)} faces {len(me.polygons)} tris {tris} "
          f"unity-verts~{split} bounds {tuple(round(c, 4) for c in lo)} .. {tuple(round(c, 4) for c in hi)}")


# ---------------------------------------------------------------- プレビュー
def crystal_material():
    m = bpy.data.materials.new("PreviewCrystal")
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (0.35, 0.5, 0.75, 1)
    bsdf.inputs["Roughness"].default_value = 0.18
    bsdf.inputs["Metallic"].default_value = 0.0
    if "Coat Weight" in bsdf.inputs:
        bsdf.inputs["Coat Weight"].default_value = 0.6
    return m


def setup_render(path, cam_loc, cam_target, ortho=None, size=(1600, 900)):
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 48
    sc.cycles.use_denoising = True
    sc.render.resolution_x, sc.render.resolution_y = size
    sc.render.film_transparent = False
    sc.render.filepath = path
    sc.view_settings.view_transform = "AgX" if "AgX" in [i.identifier for i in sc.view_settings.bl_rna.properties["view_transform"].enum_items] else "Filmic"

    world = bpy.data.worlds.new("W")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.05, 0.055, 0.07, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 1.0
    sc.world = world

    cam_data = bpy.data.cameras.new("Cam")
    if ortho:
        cam_data.type = "ORTHO"
        cam_data.ortho_scale = ortho
    else:
        cam_data.lens = 50
    cam = bpy.data.objects.new("Cam", cam_data)
    sc.collection.objects.link(cam)
    cam.location = cam_loc
    d = Vector(cam_target) - Vector(cam_loc)
    cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    sc.camera = cam

    def light(name, kind, loc, energy, size_=1.0, rot_target=None):
        ld = bpy.data.lights.new(name, kind)
        ld.energy = energy
        if kind == "AREA":
            ld.size = size_
        lo = bpy.data.objects.new(name, ld)
        sc.collection.objects.link(lo)
        lo.location = loc
        if rot_target is not None:
            lo.rotation_euler = (Vector(rot_target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()

    # 色違いの太陽光を3方向から当てて、向きの違うカット面が違う色に光るようにする
    def sun(name, rot, energy, color):
        ld = bpy.data.lights.new(name, "SUN")
        ld.energy = energy
        ld.color = color
        ld.angle = math.radians(3)
        lo = bpy.data.objects.new(name, ld)
        sc.collection.objects.link(lo)
        lo.rotation_euler = [math.radians(a) for a in rot]

    sun("Key", (50, 0, 35), 3.0, (1.0, 0.92, 0.8))
    sun("Fill", (65, 0, -70), 1.4, (0.55, 0.7, 1.0))
    sun("Rim", (-60, 0, 10), 1.2, (1.0, 0.7, 0.9))
    light("Soft", "AREA", (0, -8, 9), 600, 10, cam_target)

    floor = bpy.data.meshes.new("Floor")
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=60)
    bm.to_mesh(floor)
    bm.free()
    fo = bpy.data.objects.new("Floor", floor)
    sc.collection.objects.link(fo)
    fm = bpy.data.materials.new("FloorMat")
    fm.use_nodes = True
    fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.12, 0.12, 0.13, 1)
    fm.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.6
    floor.materials.append(fm)
    return fo


def place(me, mat, loc, scale=(1, 1, 1), rot_z=0.0):
    # Blender は Z が上。Unity のスケール (x, y, z) = Blender の (x, z, y)
    ob = bpy.data.objects.new(me.name + "_p", me)
    bpy.context.scene.collection.objects.link(ob)
    ob.location = loc
    ob.scale = scale
    ob.rotation_euler = (0, 0, rot_z)
    if not me.materials:
        me.materials.append(mat)
    return ob


def render_previews(meshes, out_dir):
    os.makedirs(out_dir, exist_ok=True)
    names = list(BLOCKS.keys())

    # 1枚目: 単体(1×1×1 のブロック3種とオーブ)
    clear_scene()
    mat = crystal_material()
    for i, k in enumerate(names + [ORB]):
        place(meshes_fresh(k), mat, (i * 1.6 - 2.4, 0, 0.5), rot_z=math.radians(25))
    setup_render(os.path.join(out_dir, "crystal_single.png"), (0, -7.5, 3.6), (0, 0, 0.4))
    bpy.ops.render.render(write_still=True)

    # 2枚目: 引き伸ばし(Unity の 8×4×1 の壁・2×0.5×2 の送風機・0.6×0.6×0.6 の小箱を3種それぞれ)
    clear_scene()
    mat = crystal_material()
    for i, k in enumerate(names):
        x = (i - 1) * 9.5
        place(meshes_fresh(k), mat, (x, 0, 2.0), scale=(8, 1, 4))           # 壁 8×4×1
        place(meshes_fresh(k), mat, (x - 2.2, -2.6, 0.25), scale=(2, 2, 0.5))  # 送風機 2×0.5×2
        place(meshes_fresh(k), mat, (x + 1.6, -2.6, 0.5), scale=(1, 1, 1), rot_z=math.radians(20))
        place(meshes_fresh(k), mat, (x + 3.2, -2.6, 0.3), scale=(0.6, 0.6, 0.6), rot_z=math.radians(-15))
    place(meshes_fresh(ORB), mat, (-13.5, -2.6, 0.5))
    place(meshes_fresh(ORB), mat, (13.8, -2.6, 1.0), scale=(2, 2, 2))
    setup_render(os.path.join(out_dir, "crystal_stretched.png"), (16, -34, 14), (0, 0, 1.0), size=(1920, 1000))
    bpy.ops.render.render(write_still=True)


_builders = {}


def meshes_fresh(k):
    return flat(_builders[k]())


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    preview_dir = None
    if "--preview" in argv:
        preview_dir = argv[argv.index("--preview") + 1]

    for k, sets in BLOCKS.items():
        _builders[k] = (lambda k=k, sets=sets: hull_mesh(k, sets))
    _builders[ORB] = lambda: orb_mesh(ORB)

    os.makedirs(OUT_DIR, exist_ok=True)
    for k in list(BLOCKS.keys()) + [ORB]:
        clear_scene()
        ob = make_object(meshes_fresh(k), k)
        report(ob)
        export_fbx(ob, os.path.join(OUT_DIR, k + ".fbx"))
        print(f"[crystal] wrote {k}.fbx")

    if preview_dir:
        render_previews({k: None for k in _builders}, preview_dir)
        print(f"[crystal] previews in {preview_dir}")


main()
