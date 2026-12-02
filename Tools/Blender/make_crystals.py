# 十個十色: 塗れる物(Paintable)用の水晶モデルを作って FBX に書き出す。
#
# 使い方(リポジトリのルートで):
#   "C:\Program Files\Blender Foundation\Blender 5.1\blender.exe" --background --factory-startup ^
#       --python Tools/Blender/make_crystals.py -- [--preview 出力フォルダ]
#
# 作るもの(Assets/Models/Crystal/)
#   CrystalBlock.fbx  ガラスのクリスタルキューブ(Unity の Cube の代わり)。
#                     中心が原点、-0.5〜0.5 の立方体にぴったり収まる。平らでなめらかな6面と、細く丸めた辺
#   CrystalOrb.fbx    カット面の球(Unity の Sphere の代わり)。直径1
# 決まりごと
#   - 当たり判定(BoxCollider / SphereCollider)と見た目がずれないよう、外形は元の Cube / Sphere に収める
#   - 縦横比の違うスケールで引き伸ばされても崩れないよう、辺の丸みは細く(BEVEL_WIDTH)
#   - キューブは面を平らに保ったまま辺だけなめらかに光るよう、法線を「硬く」する(Bevel の Harden Normals)
#   - オーブはカット面がはっきり見えるよう、法線を面ごとに平らにする
# 透明感はモデルではなく Unity の水晶シェーダー(JikkoToiro/Crystal)が出す(後ろの景色を屈折させて透かす)。
# --preview を付けると、ガラスの材質で単体と引き伸ばした状態のプレビュー画像も書き出す。

import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.normpath(os.path.join(HERE, "..", ".."))
OUT_DIR = os.path.join(REPO, "Assets", "Models", "Crystal")

BLOCK = "CrystalBlock"
ORB = "CrystalOrb"
BEVEL_WIDTH = 0.028   # 辺の丸みの幅(1×1×1 の時のメートル)
BEVEL_SEGMENTS = 3    # 丸みの分割数


# ---------------------------------------------------------------- シーン
def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.scene.unit_settings.scale_length = 1.0


def link(ob):
    bpy.context.scene.collection.objects.link(ob)
    return ob


def activate(ob):
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob


# ---------------------------------------------------------------- 形
def block_object():
    """ガラスのキューブ: 立方体の12本の辺を細く丸める。面は平らなまま(法線を硬くする)。"""
    me = bpy.data.meshes.new(BLOCK)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bm.to_mesh(me)
    bm.free()
    ob = link(bpy.data.objects.new(BLOCK, me))
    for p in me.polygons:
        p.use_smooth = True
    mod = ob.modifiers.new("Bevel", "BEVEL")
    mod.width = BEVEL_WIDTH
    mod.segments = BEVEL_SEGMENTS
    mod.limit_method = "NONE"
    mod.harden_normals = True
    mod.miter_outer = "MITER_ARC"
    activate(ob)
    bpy.ops.object.modifier_apply(modifier=mod.name)
    return ob


def orb_object():
    """カット面の球: ローポリのアイコスフィア(80面)。頂点を半径 0.5 に置くので直径1の球に収まる。"""
    me = bpy.data.meshes.new(ORB)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=0.5)  # bmesh の 2 = UI の「細分化 1」
    for v in bm.verts:
        v.co = v.co.normalized() * 0.5
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = False
    return link(bpy.data.objects.new(ORB, me))


BUILDERS = {BLOCK: block_object, ORB: orb_object}


def export_fbx(ob, path):
    activate(ob)
    # Unity 向け: Y が上・-Z が前、軸の変換は頂点に焼き込む(Unity で回転 0・スケール 1 になる)
    # 法線はメッシュのもの(キューブは硬くした法線、オーブは面ごと)をそのまま書き出す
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
        mesh_smooth_type="OFF",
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
    corners = sum(len(p.vertices) for p in me.polygons)
    print(f"[crystal] {ob.name}: verts {len(me.vertices)} faces {len(me.polygons)} tris {tris} "
          f"corners {corners} bounds {tuple(round(c, 4) for c in lo)} .. {tuple(round(c, 4) for c in hi)}")


# ---------------------------------------------------------------- プレビュー(写真のクリスタルキューブに寄せる)
def glass_material():
    m = bpy.data.materials.new("PreviewGlass")
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (0.96, 0.98, 1.0, 1)
    bsdf.inputs["Roughness"].default_value = 0.0
    bsdf.inputs["IOR"].default_value = 1.5
    bsdf.inputs["Transmission Weight"].default_value = 1.0
    return m


def setup_render(path, cam_loc, cam_target, lens=50, size=(1600, 900)):
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 96
    sc.cycles.use_denoising = True
    sc.cycles.max_bounces = 16
    sc.cycles.transmission_bounces = 16
    sc.cycles.glossy_bounces = 8
    sc.render.resolution_x, sc.render.resolution_y = size
    sc.render.filepath = path
    sc.view_settings.view_transform = "AgX"

    world = bpy.data.worlds.new("W")
    sc.world = world
    nt = world.node_tree
    bg = nt.nodes["Background"]
    # 写真のような暗いスタジオ: 黒い背景に、上からの細長い光(反射で辺が光る)
    grad = nt.nodes.new("ShaderNodeTexGradient")
    grad.gradient_type = "SPHERICAL"
    mapping = nt.nodes.new("ShaderNodeMapping")
    coord = nt.nodes.new("ShaderNodeTexCoord")
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color = (0.0, 0.0, 0.0, 1)
    ramp.color_ramp.elements[1].position = 0.35
    ramp.color_ramp.elements[1].color = (0.03, 0.035, 0.045, 1)
    nt.links.new(coord.outputs["Generated"], mapping.inputs["Vector"])
    nt.links.new(mapping.outputs["Vector"], grad.inputs["Vector"])
    nt.links.new(grad.outputs["Fac"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], bg.inputs["Color"])

    cam_data = bpy.data.cameras.new("Cam")
    cam_data.lens = lens
    cam = link(bpy.data.objects.new("Cam", cam_data))
    cam.location = cam_loc
    cam.rotation_euler = (Vector(cam_target) - Vector(cam_loc)).to_track_quat("-Z", "Y").to_euler()
    sc.camera = cam

    def area(name, loc, energy, size_, sx=None, target=(0, 0, 0.5)):
        ld = bpy.data.lights.new(name, "AREA")
        ld.energy = energy
        ld.shape = "RECTANGLE"
        ld.size = size_
        ld.size_y = sx if sx else size_
        lo = link(bpy.data.objects.new(name, ld))
        lo.location = loc
        lo.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()

    area("Top", (0, 0, 6), 900, 6, 1.2)
    area("Back", (0, 6, 2.5), 700, 5, 0.6)
    area("Side", (-6, -2, 2), 250, 3, 3)
    area("Under", (0.3, -0.6, 0.02), 60, 0.4, 0.4, target=(0, 0, 1.5))

    # 黒い光沢の床(写真の台の映り込み)
    floor = bpy.data.meshes.new("Floor")
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=80)
    bm.to_mesh(floor)
    bm.free()
    link(bpy.data.objects.new("Floor", floor))
    fm = bpy.data.materials.new("FloorMat")
    fm.use_nodes = True
    fb = fm.node_tree.nodes["Principled BSDF"]
    fb.inputs["Base Color"].default_value = (0.01, 0.01, 0.012, 1)
    fb.inputs["Roughness"].default_value = 0.08
    floor.materials.append(fm)


def place(name, mat, loc, scale=(1, 1, 1), rot=(0, 0, 0)):
    # Blender は Z が上。Unity のスケール (x, y, z) = Blender の (x, z, y)
    ob = BUILDERS[name]()
    ob.location = loc
    ob.scale = scale
    ob.rotation_euler = [math.radians(a) for a in rot]
    ob.data.materials.append(mat)
    return ob


def render_previews(out_dir):
    os.makedirs(out_dir, exist_ok=True)

    # 1枚目: 写真と同じく角を手前に向けたキューブ(と、少し傾けたもの・オーブ)
    clear_scene()
    mat = glass_material()
    place(BLOCK, mat, (0, 0, 0.5), rot=(0, 0, 45))
    place(BLOCK, mat, (-1.7, 0.6, 0.5), rot=(0, 0, 15))
    place(ORB, mat, (1.6, 0.5, 0.5))
    setup_render(os.path.join(out_dir, "glass_single.png"), (0, -4.6, 1.9), (0, 0, 0.45), lens=50)
    bpy.ops.render.render(write_still=True)

    # 2枚目: 引き伸ばし(Unity の 8×4×1 の壁・2×0.5×2 の送風機・1×1×1・0.6×0.6×0.6 の箱)
    clear_scene()
    mat = glass_material()
    place(BLOCK, mat, (0, 1.5, 2.0), scale=(8, 1, 4))
    place(BLOCK, mat, (-2.6, -1.6, 0.25), scale=(2, 2, 0.5), rot=(0, 0, 10))
    place(BLOCK, mat, (0.2, -1.8, 0.5), rot=(0, 0, 30))
    place(BLOCK, mat, (1.9, -1.7, 0.3), scale=(0.6, 0.6, 0.6), rot=(0, 0, -20))
    place(ORB, mat, (3.6, -1.5, 0.5))
    setup_render(os.path.join(out_dir, "glass_stretched.png"), (5.5, -13, 4.5), (0, 0, 1.2), lens=40, size=(1600, 900))
    bpy.ops.render.render(write_still=True)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    preview_dir = argv[argv.index("--preview") + 1] if "--preview" in argv else None

    os.makedirs(OUT_DIR, exist_ok=True)
    for name, build in BUILDERS.items():
        clear_scene()
        ob = build()
        report(ob)
        export_fbx(ob, os.path.join(OUT_DIR, name + ".fbx"))
        print(f"[crystal] wrote {name}.fbx")

    if preview_dir:
        render_previews(preview_dir)
        print(f"[crystal] previews in {preview_dir}")


main()
