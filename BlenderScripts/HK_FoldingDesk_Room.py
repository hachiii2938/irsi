"""
港風懷舊小房（參考圖）＋可折疊秘書書桌開合動畫
集合：Scene_HKDeskRoom
動畫：DeskFold（frame 1 打開 → 40 收合 → 80 再打開）
Blender 5.1+
"""

from __future__ import annotations

import bpy
import math
import os
from mathutils import Vector, Euler, Matrix

COL = "Scene_HKDeskRoom"
ANIM = "DeskFold"


def purge_collection(name: str):
    col = bpy.data.collections.get(name)
    if col:
        for o in list(col.objects):
            bpy.data.objects.remove(o, do_unlink=True)
        return col
    col = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(col)
    return col


def activate_collection(col):
    layer = bpy.context.view_layer.layer_collection
    stack = [layer]
    while stack:
        lc = stack.pop()
        if lc.collection == col:
            bpy.context.view_layer.active_layer_collection = lc
            return
        stack.extend(lc.children)


def mat(name, rgb, rough=0.45, metal=0.0, emit=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nodes = nt.nodes
    # ensure principled
    bsdf = None
    for n in nodes:
        if n.type == "BSDF_PRINCIPLED":
            bsdf = n
            break
    if bsdf is None:
        nodes.clear()
        bsdf = nodes.new("ShaderNodeBsdfPrincipled")
        out = nodes.new("ShaderNodeOutputMaterial")
        nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    if "Metallic" in bsdf.inputs:
        bsdf.inputs["Metallic"].default_value = metal
    if emit > 0 and "Emission Color" in bsdf.inputs:
        bsdf.inputs["Emission Color"].default_value = (*rgb, 1.0)
        if "Emission Strength" in bsdf.inputs:
            bsdf.inputs["Emission Strength"].default_value = emit
    # viewport display color
    m.diffuse_color = (*rgb, 1.0)
    return m


def mat_emit(name, rgb, strength):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    em = nt.nodes.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = (*rgb, 1)
    em.inputs["Strength"].default_value = strength
    nt.links.new(em.outputs["Emission"], out.inputs["Surface"])
    m.diffuse_color = (*rgb, 1.0)
    return m


def mat_tiles(name):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    chk = nt.nodes.new("ShaderNodeTexChecker")
    chk.inputs["Scale"].default_value = 14.0
    chk.inputs["Color1"].default_value = (0.32, 0.46, 0.36, 1)
    chk.inputs["Color2"].default_value = (0.70, 0.58, 0.42, 1)
    mapping = nt.nodes.new("ShaderNodeMapping")
    mapping.inputs["Rotation"].default_value[2] = math.radians(45)
    coord = nt.nodes.new("ShaderNodeTexCoord")
    nt.links.new(coord.outputs["Generated"], mapping.inputs["Vector"])
    nt.links.new(mapping.outputs["Vector"], chk.inputs["Vector"])
    nt.links.new(chk.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.55
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    m.diffuse_color = (0.45, 0.5, 0.4, 1)
    return m


def link(col, ob):
    for c in list(ob.users_collection):
        c.objects.unlink(ob)
    col.objects.link(ob)
    return ob


def empty(col, name, loc, parent=None):
    e = bpy.data.objects.new(name, None)
    e.empty_display_type = "PLAIN_AXES"
    e.empty_display_size = 0.1
    link(col, e)
    if parent:
        e.parent = parent
    e.location = loc
    return e


def mesh_box(col, name, size, loc, material=None, parent=None, rot=(0, 0, 0)):
    """size = full XYZ extents."""
    mesh = bpy.data.meshes.new(name + "_Mesh")
    sx, sy, sz = size[0] * 0.5, size[1] * 0.5, size[2] * 0.5
    verts = [
        (-sx, -sy, -sz), (sx, -sy, -sz), (sx, sy, -sz), (-sx, sy, -sz),
        (-sx, -sy, sz), (sx, -sy, sz), (sx, sy, sz), (-sx, sy, sz),
    ]
    faces = [
        (0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1),
        (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0),
    ]
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    ob = bpy.data.objects.new(name, mesh)
    link(col, ob)
    if parent:
        ob.parent = parent
    ob.location = loc
    ob.rotation_euler = Euler(rot)
    if material:
        mesh.materials.append(material)
    return ob


def mesh_cyl(col, name, radius, depth, loc, material=None, parent=None, rot=(0, 0, 0), seg=20):
    bpy.ops.mesh.primitive_cylinder_add(radius=radius, depth=depth, vertices=seg, location=(0, 0, 0))
    ob = bpy.context.active_object
    ob.name = name
    # move into collection
    link(col, ob)
    if parent:
        ob.parent = parent
    ob.location = loc
    ob.rotation_euler = Euler(rot)
    if material:
        if ob.data.materials:
            ob.data.materials[0] = material
        else:
            ob.data.materials.append(material)
    return ob


def clear_scene_defaults():
    # remove default cube/light/camera if present and unused by our col
    for nm in ("Cube", "Light", "Camera"):
        o = bpy.data.objects.get(nm)
        if o and (not o.users_collection or all(c.name != COL for c in o.users_collection)):
            # keep if already part of our room
            if o.name.startswith("HK_") or o.name.startswith("Desk"):
                continue
            bpy.data.objects.remove(o, do_unlink=True)


def build_mats():
    return {
        "wall": mat("HK_Wall", (0.80, 0.75, 0.66), 0.75),
        "ceil": mat("HK_Ceil", (0.85, 0.80, 0.72), 0.8),
        "tile": mat_tiles("HK_Tile"),
        "wood": mat("HK_Wood", (0.30, 0.17, 0.09), 0.4),
        "wood2": mat("HK_Wood2", (0.42, 0.26, 0.14), 0.42),
        "locker": mat("HK_Locker", (0.20, 0.40, 0.28), 0.35, metal=0.2),
        "metal": mat("HK_Metal", (0.08, 0.08, 0.08), 0.3, metal=0.7),
        "bed": mat("HK_Bed", (0.30, 0.50, 0.34), 0.65),
        "accent": mat("HK_Accent", (0.85, 0.72, 0.25), 0.55),
        "pillow": mat("HK_Pillow", (0.93, 0.91, 0.87), 0.7),
        "seat": mat("HK_Seat", (0.82, 0.52, 0.16), 0.5),
        "door": mat("HK_Door", (0.28, 0.42, 0.28), 0.45),
        "red": mat("HK_Red", (0.78, 0.12, 0.10), 0.5),
        "night": mat("HK_Night", (0.04, 0.05, 0.10), 0.9),
        "radio": mat("HK_Radio", (0.48, 0.48, 0.44), 0.4),
        "plant": mat("HK_Plant", (0.16, 0.45, 0.18), 0.55),
        "pot": mat("HK_Pot", (0.55, 0.32, 0.18), 0.5),
        "book1": mat("HK_Book1", (0.60, 0.15, 0.12), 0.5),
        "book2": mat("HK_Book2", (0.15, 0.28, 0.55), 0.5),
        "book3": mat("HK_Book3", (0.78, 0.66, 0.30), 0.5),
        "green": mat("HK_Green", (0.16, 0.42, 0.28), 0.35),
        "poster": mat("HK_Poster", (0.58, 0.42, 0.32), 0.55),
        "clock": mat("HK_Clock", (0.92, 0.90, 0.84), 0.4),
        "white": mat("HK_White", (0.92, 0.92, 0.90), 0.45),
        "glass": mat("HK_Glass", (0.6, 0.7, 0.8), 0.05),
        "neon_c": mat_emit("HK_NeonC", (0.2, 0.95, 1.0), 15),
        "neon_m": mat_emit("HK_NeonM", (1.0, 0.25, 0.75), 12),
        "neon_a": mat_emit("HK_NeonA", (1.0, 0.72, 0.2), 10),
        "glow": mat_emit("HK_Glow", (1.0, 0.88, 0.6), 8),
    }


def build_room(col, M, root):
    """半開娃娃屋：地板 + 後牆 + 左牆整面；右牆門洞；門打開；走廊在右側（+X）。"""
    W, D, H = 3.8, 3.4, 2.6
    wall_t = 0.08
    # 右牆門，靠近書桌（DeskRoot y≈-1.2）
    door_w, door_h = 0.75, 2.0
    door_y, door_z = -0.85, 1.0
    corr_len, corr_w, corr_h = 3.6, 1.35, 2.45

    mesh_box(col, "HK_Floor", (W, D, 0.06), (0, 0, -0.03), M["tile"], root)
    mesh_box(col, "HK_WallBack", (W, 0.08, H), (0, -D / 2, H / 2), M["wall"], root)
    mesh_box(col, "HK_WallLeft", (wall_t, D, H), (-W / 2, 0, H / 2), M["wall"], root)

    # right wall with door opening
    x = W / 2
    y0 = door_y - door_w * 0.5
    y1 = door_y + door_w * 0.5
    z0 = door_z - door_h * 0.5
    z1 = door_z + door_h * 0.5
    south_h = y0 - (-D / 2)
    if south_h > 0.05:
        mesh_box(col, "HK_WallRight_S", (wall_t, south_h, H), (x, (-D / 2 + y0) * 0.5, H / 2), M["wall"], root)
    north_h = (D / 2) - y1
    if north_h > 0.05:
        mesh_box(col, "HK_WallRight_N", (wall_t, north_h, H), (x, (y1 + D / 2) * 0.5, H / 2), M["wall"], root)
    lintel_h = H - z1
    if lintel_h > 0.02:
        mesh_box(col, "HK_WallRight_Lintel", (wall_t, door_w + 0.04, lintel_h), (x, door_y, z1 + lintel_h * 0.5), M["wall"], root)
    if z0 > 0.04:
        mesh_box(col, "HK_WallRight_Sill", (wall_t, door_w + 0.04, z0), (x, door_y, z0 * 0.5), M["wall"], root)
    mesh_box(col, "HK_DoorFrame_L", (0.06, 0.05, door_h + 0.06), (x - 0.02, y0, door_z), M["wood2"], root)
    mesh_box(col, "HK_DoorFrame_R", (0.06, 0.05, door_h + 0.06), (x - 0.02, y1, door_z), M["wood2"], root)
    mesh_box(col, "HK_DoorFrame_T", (0.06, door_w + 0.08, 0.05), (x - 0.02, door_y, z1), M["wood2"], root)

    # window + neon city（後牆）
    wx, wz = 0.65, 1.4
    wy = -D / 2 + 0.05
    mesh_box(col, "HK_WinFrame", (1.25, 0.07, 1.15), (wx, wy, wz), M["metal"], root)
    mesh_box(col, "HK_WinGlass", (1.1, 0.02, 1.0), (wx, wy + 0.04, wz), M["glass"], root)
    for i, ox in enumerate((-0.35, -0.12, 0.12, 0.35)):
        mesh_box(col, f"HK_Bar{i}", (0.03, 0.03, 0.95), (wx + ox, wy + 0.05, wz), M["metal"], root)
    mesh_box(col, "HK_City", (2.0, 0.04, 1.5), (wx, wy - 0.4, wz), M["night"], root)
    mesh_box(col, "HK_Neon1", (0.12, 0.04, 0.55), (wx - 0.4, wy - 0.32, wz + 0.1), M["neon_c"], root)
    mesh_box(col, "HK_Neon2", (0.12, 0.04, 0.4), (wx + 0.35, wy - 0.32, wz - 0.15), M["neon_m"], root)
    mesh_box(col, "HK_Neon3", (0.55, 0.04, 0.1), (wx, wy - 0.32, wz + 0.4), M["neon_a"], root)

    # door on right hinge — OPEN into room
    hinge = empty(col, "DoorHinge", (W / 2 - 0.04, y0, 0.0), root)
    door = mesh_box(col, "HK_Door", (0.06, door_w, door_h), (-0.03, door_w * 0.5, door_z), M["door"], hinge)
    mesh_box(col, "HK_Xing", (0.02, 0.16, 0.16), (0.04, 0.0, 0.55), M["red"], door, rot=(0, 0, math.radians(45)))
    hinge.rotation_euler = Euler((0, 0, math.radians(95)))

    # corridor beyond right wall (+X)
    cx = x + corr_len * 0.5
    mesh_box(col, "HK_Corridor_Floor", (corr_len, corr_w, 0.05), (cx, door_y, -0.025), M["tile"], root)
    mesh_box(col, "HK_Corridor_Ceil", (corr_len, corr_w, 0.05), (cx, door_y, corr_h + 0.025), M["ceil"], root)
    mesh_box(col, "HK_Corridor_WallA", (corr_len, 0.07, corr_h), (cx, door_y - corr_w * 0.5, corr_h * 0.5), M["wall"], root)
    mesh_box(col, "HK_Corridor_WallB", (corr_len, 0.07, corr_h), (cx, door_y + corr_w * 0.5, corr_h * 0.5), M["wall"], root)
    mesh_box(col, "HK_Corridor_End", (0.07, corr_w, corr_h), (x + corr_len, door_y, corr_h * 0.5), M["wall"], root)
    mesh_box(col, "HK_Corridor_Turn", (1.0, corr_w * 0.55, corr_h), (x + corr_len - 0.45, door_y + corr_w * 0.35, corr_h * 0.5), M["wall"], root)
    mesh_box(col, "HK_Corridor_SkirtingA", (corr_len * 0.98, 0.03, 0.08), (cx, door_y - corr_w * 0.5 + 0.04, 0.04), M["wood2"], root)
    mesh_box(col, "HK_Corridor_SkirtingB", (corr_len * 0.98, 0.03, 0.08), (cx, door_y + corr_w * 0.5 - 0.04, 0.04), M["wood2"], root)
    ld = bpy.data.lights.get("HK_CorridorLightData") or bpy.data.lights.new("HK_CorridorLightData", "POINT")
    ld.energy = 25
    ld.color = (1.0, 0.92, 0.75)
    light = bpy.data.objects.get("HK_Corridor_Light")
    if light is None:
        light = bpy.data.objects.new("HK_Corridor_Light", ld)
        link(col, light)
    light.parent = root
    light.location = (cx, door_y, corr_h - 0.35)

    return {"W": W, "D": D, "H": H}


def build_furniture(col, M, root, dims):
    D, H = dims["D"], dims["H"]
    # bed left-back
    mesh_box(col, "HK_BedFrame", (1.7, 1.0, 0.3), (-1.15, -0.9, 0.2), M["wood"], root)
    mesh_box(col, "HK_Mattress", (1.6, 0.92, 0.14), (-1.15, -0.9, 0.4), M["pillow"], root)
    mesh_box(col, "HK_Duvet", (1.5, 0.85, 0.1), (-1.1, -0.9, 0.5), M["bed"], root)
    for i, ox in enumerate((-0.4, -0.1, 0.2, 0.45, -0.25)):
        mesh_box(col, f"HK_Pat{i}", (0.12, 0.12, 0.02), (-1.1 + ox, -0.9 + (0.2 if i % 2 else -0.2), 0.56), M["accent"], root)
    mesh_box(col, "HK_Pillow", (0.5, 0.3, 0.1), (-1.6, -0.9, 0.55), M["pillow"], root)
    mesh_box(col, "HK_Night", (0.42, 0.36, 0.48), (-0.2, -1.15, 0.24), M["wood2"], root)
    mesh_cyl(col, "HK_LampShade", 0.09, 0.1, (-0.15, -1.15, 0.72), M["green"], root)
    mesh_cyl(col, "HK_LampGlow", 0.06, 0.04, (-0.15, -1.15, 0.7), M["glow"], root)
    mesh_box(col, "HK_Alarm", (0.14, 0.08, 0.06), (-0.3, -1.05, 0.52), M["white"], root)

    # locker
    mesh_box(col, "HK_Locker", (0.55, 0.48, 1.9), (0.15, -1.3, 0.95), M["locker"], root)
    mesh_box(col, "HK_LockerFu", (0.16, 0.02, 0.16), (0.15, -1.04, 1.55), M["red"], root, rot=(0, 0, math.radians(45)))
    mesh_box(col, "HK_HandleL", (0.04, 0.03, 0.08), (0.05, -1.04, 1.0), M["metal"], root)
    mesh_box(col, "HK_HandleR", (0.04, 0.03, 0.08), (0.25, -1.04, 1.0), M["metal"], root)

    # wall props
    mesh_cyl(col, "HK_Clock", 0.17, 0.04, (-1.35, -D / 2 + 0.07, 1.9), M["clock"], root, rot=(math.radians(90), 0, 0))
    mesh_box(col, "HK_PosterF", (0.48, 0.04, 0.58), (-0.75, -D / 2 + 0.06, 1.75), M["wood"], root)
    mesh_box(col, "HK_Poster", (0.4, 0.02, 0.5), (-0.75, -D / 2 + 0.09, 1.75), M["poster"], root)

    # radio table
    mesh_box(col, "HK_LowTable", (0.75, 0.42, 0.36), (1.0, 0.7, 0.18), M["wood2"], root)
    mesh_box(col, "HK_Radio", (0.4, 0.2, 0.18), (1.0, 0.7, 0.46), M["radio"], root)

    # pendant
    mesh_cyl(col, "HK_Cord", 0.012, 0.5, (0.15, 0.15, H - 0.28), M["metal"], root)
    mesh_cyl(col, "HK_Pendant", 0.24, 0.16, (0.15, 0.15, H - 0.58), M["green"], root)
    mesh_cyl(col, "HK_PGlow", 0.14, 0.05, (0.15, 0.15, H - 0.62), M["glow"], root)

    ld = bpy.data.lights.get("HK_PointData") or bpy.data.lights.new("HK_PointData", "POINT")
    ld.energy = 55
    ld.color = (1.0, 0.9, 0.7)
    light = bpy.data.objects.get("HK_Point")
    if light is None:
        light = bpy.data.objects.new("HK_Point", ld)
    link(col, light)
    light.parent = root
    light.location = (0.15, 0.15, H - 0.75)


def build_desk(col, M, root):
    """
    DeskRoot
      Cabinet (fixed)
      HingePivot  -- rotate X: 0 open (flap +Y), -90 closed (flap up covering front)
        DeskFlap
        Stay_L / Stay_R
    """
    ox, oy = 0.95, -1.2
    desk = empty(col, "DeskRoot", (ox, oy, 0), root)

    cab_w, cab_h, cab_d = 0.9, 0.75, 0.3
    cab_z = 1.0
    # body
    mesh_box(col, "DeskCabinet", (cab_w, cab_d, cab_h), (0, -cab_d * 0.5, cab_z), M["wood"], desk)
    mesh_box(col, "DeskBack", (cab_w - 0.05, 0.03, cab_h - 0.05), (0, -cab_d + 0.02, cab_z), M["wood2"], desk)
    # shelves + divider
    mesh_box(col, "DeskShelf1", (cab_w - 0.1, cab_d - 0.08, 0.03), (0, -cab_d * 0.5, cab_z - 0.1), M["wood2"], desk)
    mesh_box(col, "DeskShelf2", (cab_w - 0.1, cab_d - 0.08, 0.03), (0, -cab_d * 0.5, cab_z + 0.18), M["wood2"], desk)
    mesh_box(col, "DeskDiv", (0.03, cab_d - 0.1, 0.3), (-0.12, -cab_d * 0.5, cab_z + 0.05), M["wood2"], desk)
    for i, (mk, x) in enumerate((("book1", 0.2), ("book2", 0.32), ("book3", 0.44))):
        mesh_box(col, f"DeskBook{i}", (0.09, 0.15, 0.24), (x, -cab_d * 0.45, cab_z - 0.28), M[mk], desk)
    # top props
    mesh_cyl(col, "DeskPot", 0.06, 0.08, (-0.28, -0.05, cab_z + cab_h * 0.5 + 0.04), M["pot"], desk)
    mesh_cyl(col, "DeskPlant", 0.08, 0.14, (-0.28, -0.05, cab_z + cab_h * 0.5 + 0.15), M["plant"], desk)
    mesh_box(col, "DeskBox", (0.15, 0.11, 0.09), (0.25, -0.05, cab_z + cab_h * 0.5 + 0.05), M["green"], desk)

    # hinge at front bottom lip of cabinet (local y=0, z = bottom of cabinet)
    hinge_z = cab_z - cab_h * 0.5
    hinge = empty(col, "DeskHingePivot", (0.0, 0.0, hinge_z), desk)
    hinge.rotation_mode = "XYZ"

    flap_len, flap_t = 0.58, 0.045
    # flap extends +Y when open; thickness below hinge plane slightly
    mesh_box(
        col, "DeskFlap", (cab_w - 0.05, flap_len, flap_t),
        (0.0, flap_len * 0.5, -flap_t * 0.5),
        M["wood"], hinge,
    )
    for side, sx in (("L", -cab_w * 0.42), ("R", cab_w * 0.42)):
        stay = mesh_box(col, f"DeskStay{side}", (0.018, 0.34, 0.018), (sx, 0.25, 0.03), M["metal"], hinge)
        stay.rotation_euler = Euler((math.radians(-28), 0, 0))

    # chair
    chair = empty(col, "ChairRoot", (ox, oy + 0.95, 0), root)
    mesh_box(col, "ChairSeat", (0.42, 0.42, 0.07), (0, 0, 0.46), M["seat"], chair)
    mesh_box(col, "ChairBack", (0.42, 0.06, 0.42), (0, -0.2, 0.72), M["wood"], chair)
    for i, (cx, cy) in enumerate(((-0.16, -0.16), (0.16, -0.16), (-0.16, 0.16), (0.16, 0.16))):
        mesh_box(col, f"ChairLeg{i}", (0.05, 0.05, 0.46), (cx, cy, 0.23), M["wood"], chair)

    return hinge


def animate_fold(hinge):
    """Open=0°, Closed=-90° around local X (flap swings up)."""
    if hinge.animation_data:
        hinge.animation_data_clear()

    hinge.rotation_mode = "XYZ"
    # +90° around X: +Y flap swings up to +Z, covering cabinet front when closed
    keys = [
        (1, 0.0),
        (40, math.radians(90.0)),
        (80, 0.0),
    ]
    for fr, ang in keys:
        hinge.rotation_euler = (ang, 0.0, 0.0)
        hinge.keyframe_insert(data_path="rotation_euler", index=0, frame=fr)
        hinge.keyframe_insert(data_path="rotation_euler", index=1, frame=fr)
        hinge.keyframe_insert(data_path="rotation_euler", index=2, frame=fr)

    # Ensure action is bound (Blender 5 layered actions)
    ad = hinge.animation_data
    if ad and ad.action:
        ad.action.name = ANIM
        # try assign slot if available
        try:
            if hasattr(ad, "action_slot") and ad.action.slots:
                ad.action_slot = ad.action.slots[0]
        except Exception as e:
            print("action_slot:", e)

        # bezier
        fcurves = []
        act = ad.action
        if hasattr(act, "fcurves"):
            fcurves = list(act.fcurves)
        else:
            try:
                for layer in act.layers:
                    for strip in layer.strips:
                        for bag in getattr(strip, "channelbags", []) or []:
                            fcurves.extend(list(getattr(bag, "fcurves", [])))
            except Exception:
                pass
        for fc in fcurves:
            for kp in fc.keyframe_points:
                kp.interpolation = "BEZIER"
                kp.easing = "EASE_IN_OUT"

    sc = bpy.context.scene
    sc.frame_start = 1
    sc.frame_end = 80
    sc.frame_set(1)
    hinge.rotation_euler = (0.0, 0.0, 0.0)
    print("Anim keys:", keys)


def setup_camera(root, dims, focus_desk=True):
    """高角度等角／正交相機，對準半開角落（左後牆交角）。"""
    cam_data = bpy.data.cameras.get("HK_CamData") or bpy.data.cameras.new("HK_CamData")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 6.2
    cam = bpy.data.objects.get("HK_Cam")
    if cam is None:
        cam = bpy.data.objects.new("HK_Cam", cam_data)
        bpy.context.scene.collection.objects.link(cam)

    # 經典等角抬角，從敞開側（+X/+Y）看進左後角落
    dist = 8.0
    el = math.radians(35.264)
    target = root.matrix_world @ Vector((0.15, -0.15, 0.55))
    cam.location = target + Vector((
        dist * math.cos(el) * math.cos(math.radians(35)),
        dist * math.cos(el) * math.sin(math.radians(35)),
        dist * math.sin(el),
    ))
    direction = target - cam.location
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.camera = cam

    # 斜向主光（模擬窗光／開面光束）
    sun_data = bpy.data.lights.get("HK_SunData") or bpy.data.lights.new("HK_SunData", "SUN")
    sun_data.energy = 2.2
    sun_data.color = (1.0, 0.92, 0.8)
    sun = bpy.data.objects.get("HK_Sun")
    if sun is None:
        sun = bpy.data.objects.new("HK_Sun", sun_data)
        bpy.context.scene.collection.objects.link(sun)
    sun.location = root.matrix_world @ Vector((3.0, 3.0, 5.0))
    sun.rotation_euler = Euler((math.radians(45), math.radians(15), math.radians(-35)))

    ld = bpy.data.lights.get("HK_FillData") or bpy.data.lights.new("HK_FillData", "AREA")
    ld.energy = 18
    ld.size = 4.0
    ld.color = (0.95, 0.9, 1.0)
    fill = bpy.data.objects.get("HK_Fill")
    if fill is None:
        fill = bpy.data.objects.new("HK_Fill", ld)
        bpy.context.scene.collection.objects.link(fill)
    fill.location = root.matrix_world @ Vector((2.0, 2.2, 3.0))
    fill.rotation_euler = Euler((math.radians(-50), 0, math.radians(30)))

    world = bpy.context.scene.world or bpy.data.worlds.new("HK_World")
    bpy.context.scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        # 淺粉底，半開娃娃屋更易讀
        bg.inputs[0].default_value = (0.92, 0.78, 0.82, 1)
        bg.inputs[1].default_value = 0.85


def configure_render():
    sc = bpy.context.scene
    # Blender 5: prefer EEVEE
    for eng in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT", "CYCLES"):
        try:
            sc.render.engine = eng
            break
        except TypeError:
            continue
    sc.render.resolution_x = 1280
    sc.render.resolution_y = 720
    sc.render.film_transparent = False
    # view transform
    if hasattr(sc, "view_settings"):
        try:
            sc.view_settings.view_transform = "Standard"
        except TypeError:
            pass


def build():
    clear_scene_defaults()
    col = purge_collection(COL)
    activate_collection(col)
    M = build_mats()
    root = empty(col, "HKDeskRoom_Root", (0, 0, 0))
    dims = build_room(col, M, root)
    build_furniture(col, M, root, dims)
    hinge = build_desk(col, M, root)
    animate_fold(hinge)
    setup_camera(root, dims)
    configure_render()

    # sanity: print flap world locs at open/closed
    sc = bpy.context.scene
    flap = bpy.data.objects.get("DeskFlap")
    for fr in (1, 40):
        sc.frame_set(fr)
        bpy.context.view_layer.update()
        if flap:
            print(f"frame {fr} flap.matrix_world.translation=", flap.matrix_world.translation)
            print(f"frame {fr} hinge.rot=", tuple(hinge.rotation_euler))

    print(f"{COL} OK — play frames 1..80 for DeskFold")
    return root, hinge


def save_blend():
    path = "/Users/carmenmak/My project/BlenderScripts/HK_FoldingDesk_Room.blend"
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=path)
    print("Saved", path)


if __name__ == "__main__":
    build()
    try:
        save_blend()
    except Exception as e:
        print("save:", e)
    try:
        bpy.ops.blendermcp.start_server()
    except Exception as e:
        print("mcp:", e)
