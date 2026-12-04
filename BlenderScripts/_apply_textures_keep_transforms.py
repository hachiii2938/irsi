"""
Apply image textures to existing HK desk room objects.
Does NOT rebuild geometry or change object transforms.
"""
from __future__ import annotations

import bpy
import os
from mathutils import Vector

TEX_DIR = "/Users/carmenmak/My project/BlenderScripts/textures"
OUT_PREVIEW = "/Users/carmenmak/My project/BlenderScripts/_verify/iso_camera_textured.png"


def load_img(name):
    path = os.path.join(TEX_DIR, name)
    if not os.path.isfile(path):
        raise FileNotFoundError(path)
    img = bpy.data.images.load(path, check_existing=True)
    img.colorspace_settings.name = "sRGB"
    return img


def make_tex_mat(name, img, rough=0.5, metal=0.0, scale=2.0, bump_img=None, bump_str=0.15, emit=0.0):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    out.location = (500, 0)
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (200, 0)
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.location = (-400, 0)
    tex.image = img
    tex.interpolation = "Closest" if "tile" in name.lower() or "floor" in name.lower() else "Smart"
    mapping = nt.nodes.new("ShaderNodeMapping")
    mapping.location = (-600, 0)
    mapping.inputs["Scale"].default_value = (scale, scale, scale)
    coord = nt.nodes.new("ShaderNodeTexCoord")
    coord.location = (-800, 0)

    nt.links.new(coord.outputs["UV"], mapping.inputs["Vector"])
    nt.links.new(mapping.outputs["Vector"], tex.inputs["Vector"])
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = rough
    if "Metallic" in bsdf.inputs:
        bsdf.inputs["Metallic"].default_value = metal
    if emit > 0 and "Emission Strength" in bsdf.inputs:
        bsdf.inputs["Emission Strength"].default_value = emit
        if "Emission Color" in bsdf.inputs:
            # keep base as emission tint lightly
            pass

    if bump_img is not None:
        bump_tex = nt.nodes.new("ShaderNodeTexImage")
        bump_tex.location = (-400, -280)
        bump_tex.image = bump_img
        try:
            bump_tex.image.colorspace_settings.name = "Non-Color"
        except Exception:
            pass
        bump = nt.nodes.new("ShaderNodeBump")
        bump.location = (0, -200)
        bump.inputs["Strength"].default_value = bump_str
        nt.links.new(mapping.outputs["Vector"], bump_tex.inputs["Vector"])
        nt.links.new(bump_tex.outputs["Color"], bump.inputs["Height"])
        nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])

    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return m


def make_emit_mat(name, color, strength):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    em = nt.nodes.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = (*color, 1)
    em.inputs["Strength"].default_value = strength
    nt.links.new(em.outputs["Emission"], out.inputs["Surface"])
    return m


def make_color_mat(name, rgb, rough=0.45, metal=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = None
    for n in nt.nodes:
        if n.type == "BSDF_PRINCIPLED":
            bsdf = n
            break
    if bsdf is None:
        nt.nodes.clear()
        bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
        out = nt.nodes.new("ShaderNodeOutputMaterial")
        nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    bsdf.inputs["Base Color"].default_value = (*rgb, 1)
    bsdf.inputs["Roughness"].default_value = rough
    if "Metallic" in bsdf.inputs:
        bsdf.inputs["Metallic"].default_value = metal
    return m


def ensure_uv(ob):
    if ob.type != "MESH":
        return
    me = ob.data
    if me.uv_layers:
        return
    # smart project
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=66.0, island_margin=0.02)
    bpy.ops.object.mode_set(mode="OBJECT")


def assign(ob, mat):
    if ob.type != "MESH":
        return
    ensure_uv(ob)
    me = ob.data
    if me.materials:
        me.materials[0] = mat
        for i in range(1, len(me.materials)):
            me.materials[i] = mat
    else:
        me.materials.append(mat)


def match_mat(name, mats):
    n = name.lower()
    rules = [
        (("hk_floor",), mats["floor"]),
        (("hk_wall", "hk_ceil"), mats["wall"]),
        (("hk_bedframe", "deskcabinet", "deskback", "deskshelf", "deskdiv", "deskflap",
          "chairback", "chairleg", "hk_posterf", "hk_lowtable", "deskbook"), mats["wood"]),
        (("hk_night", "hk_wood", "deskbox", "deskpot"), mats["wood_light"]),
        (("hk_duvet", "hk_pat", "hk_bedding"), mats["bedding"]),
        (("hk_mattress", "hk_pillow"), mats["pillow"]),
        (("hk_locker",), mats["locker"]),
        (("chairseat",), mats["seat"]),
        (("hk_door",), mats["door"]),
        (("hk_metal", "hk_winframe", "hk_bar", "hk_handle", "hk_cord", "deskstay", "hk_radio"), mats["metal"]),
        (("hk_plant", "deskplant"), mats["plant"]),
        (("hk_neon", "hk_glow", "hk_pgglow", "hk_lampglow", "hk_pglow"), mats["glow"]),
        (("hk_city", "hk_nightcity"), mats["night"]),
        (("hk_winglass",), mats["glass"]),
        (("hk_red", "hk_xing", "hk_lockerfu", "fu"), mats["red"]),
        (("hk_clock",), mats["clock"]),
        (("hk_alarm", "hk_white"), mats["white"]),
        (("hk_poster",), mats["poster"]),
        (("hk_green", "hk_lampshade", "hk_pendant", "deskbox"), mats["green"]),
        (("deskpot", "hk_pot"), mats["pot"]),
    ]
    for keys, mat in rules:
        if any(k in n for k in keys):
            return mat
    return None


def build_materials():
    floor_img = load_img("hk_floor_tiles.png")
    bump_img = load_img("hk_floor_bump.png")
    wood_img = load_img("hk_wood_dark.png")
    wood_l_img = load_img("hk_wood_light.png")
    bed_img = load_img("hk_bedding.png")
    wall_img = load_img("hk_wall.png")
    locker_img = load_img("hk_locker_metal.png")
    seat_img = load_img("hk_seat_fabric.png")

    return {
        "floor": make_tex_mat("HKTex_Floor", floor_img, rough=0.55, scale=3.5, bump_img=bump_img, bump_str=0.25),
        "wall": make_tex_mat("HKTex_Wall", wall_img, rough=0.75, scale=2.0),
        "wood": make_tex_mat("HKTex_Wood", wood_img, rough=0.4, scale=1.8),
        "wood_light": make_tex_mat("HKTex_WoodLight", wood_l_img, rough=0.42, scale=1.8),
        "bedding": make_tex_mat("HKTex_Bedding", bed_img, rough=0.7, scale=2.2),
        "locker": make_tex_mat("HKTex_Locker", locker_img, rough=0.35, metal=0.35, scale=1.2),
        "seat": make_tex_mat("HKTex_Seat", seat_img, rough=0.6, scale=2.0),
        "pillow": make_color_mat("HKTex_Pillow", (0.93, 0.91, 0.87), 0.75),
        "door": make_color_mat("HKTex_Door", (0.28, 0.42, 0.28), 0.45),
        "metal": make_color_mat("HKTex_Metal", (0.08, 0.08, 0.08), 0.3, metal=0.7),
        "plant": make_color_mat("HKTex_Plant", (0.16, 0.45, 0.18), 0.55),
        "pot": make_color_mat("HKTex_Pot", (0.55, 0.32, 0.18), 0.5),
        "green": make_color_mat("HKTex_Green", (0.16, 0.42, 0.28), 0.35),
        "red": make_color_mat("HKTex_Red", (0.78, 0.12, 0.10), 0.5),
        "night": make_color_mat("HKTex_Night", (0.04, 0.05, 0.10), 0.9),
        "glass": make_color_mat("HKTex_Glass", (0.55, 0.65, 0.75), 0.05),
        "clock": make_color_mat("HKTex_Clock", (0.92, 0.90, 0.84), 0.4),
        "white": make_color_mat("HKTex_White", (0.92, 0.92, 0.90), 0.45),
        "poster": make_color_mat("HKTex_Poster", (0.58, 0.42, 0.32), 0.55),
        "glow": make_emit_mat("HKTex_Glow", (1.0, 0.88, 0.6), 6.0),
    }


def apply_all():
    mats = build_materials()
    count = 0
    for ob in list(bpy.data.objects):
        if ob.type != "MESH":
            continue
        # only touch room-ish objects
        n = ob.name
        if not (n.startswith("HK_") or n.startswith("Desk") or n.startswith("Chair")):
            continue
        mat = match_mat(n, mats)
        if mat is None:
            continue
        assign(ob, mat)
        count += 1
    print("TEXTURIZED", count, "meshes")
    return count


def render_preview():
    sc = bpy.context.scene
    cam = sc.camera or bpy.data.objects.get("HK_Cam")
    if cam:
        sc.camera = cam
    for eng in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT", "CYCLES"):
        try:
            sc.render.engine = eng
            break
        except TypeError:
            continue
    sc.render.resolution_x = 1600
    sc.render.resolution_y = 900
    sc.render.filepath = OUT_PREVIEW
    bpy.ops.render.render(write_still=True)
    print("PREVIEW", OUT_PREVIEW)


def set_camera_view():
    for window in bpy.context.window_manager.windows:
        for area in window.screen.areas:
            if area.type != "VIEW_3D":
                continue
            space = area.spaces.active
            if space.type == "VIEW_3D":
                space.region_3d.view_perspective = "CAMERA"


if __name__ == "__main__":
    apply_all()
    bpy.ops.wm.save_mainfile()
    render_preview()
    try:
        set_camera_view()
    except Exception as e:
        print("cam view:", e)
    print("APPLY_TEXTURES_OK")
