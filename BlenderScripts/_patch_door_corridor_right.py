"""
Move door opening + open door + corridor back to the RIGHT wall (+X),
restore solid left wall. Incremental; keeps other furniture transforms.
"""
from __future__ import annotations

import bpy
import math
import os
from mathutils import Vector, Euler, Matrix

COL = "Scene_HKDeskRoom"
OUT = "/Users/carmenmak/My project/BlenderScripts/_verify/door_corridor_open.png"

W, D, H = 3.8, 3.4, 2.6
WALL_T = 0.08
# Right-wall door, shifted toward desk (DeskRoot y≈-1.2)
DOOR_W = 0.75
DOOR_H = 2.0
DOOR_Y = -0.85
DOOR_Z = 1.0
CORR_LEN = 3.6
CORR_W = 1.35
CORR_H = 2.45


def get_col():
    return bpy.data.collections.get(COL) or bpy.context.scene.collection


def get_root():
    return bpy.data.objects.get("HKDeskRoom_Root")


def link(col, ob):
    for c in list(ob.users_collection):
        try:
            c.objects.unlink(ob)
        except RuntimeError:
            pass
    col.objects.link(ob)
    return ob


def remove_names_startswith(prefixes):
    for o in list(bpy.data.objects):
        if any(o.name.startswith(p) for p in prefixes):
            bpy.data.objects.remove(o, do_unlink=True)


def mesh_box(col, name, size, loc, material=None, parent=None, rot=(0, 0, 0)):
    old = bpy.data.objects.get(name)
    if old:
        bpy.data.objects.remove(old, do_unlink=True)
    mesh = bpy.data.meshes.new(name + "_Mesh")
    sx, sy, sz = [s * 0.5 for s in size]
    verts = [
        (-sx, -sy, -sz), (sx, -sy, -sz), (sx, sy, -sz), (-sx, sy, -sz),
        (-sx, -sy, sz), (sx, -sy, sz), (sx, sy, sz), (-sx, sy, sz),
    ]
    faces = [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    ob = bpy.data.objects.new(name, mesh)
    link(col, ob)
    if parent:
        ob.parent = parent
    ob.location = Vector(loc)
    ob.rotation_euler = Euler(rot)
    if material:
        mesh.materials.clear()
        mesh.materials.append(material)
    return ob


def ensure_uv(ob):
    if ob.type != "MESH" or ob.data.uv_layers:
        return
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    try:
        bpy.ops.uv.smart_project(angle_limit=66.0, island_margin=0.02)
    except Exception:
        pass
    bpy.ops.object.mode_set(mode="OBJECT")


def mat_or(name_a, name_b, rgb, rough=0.5):
    m = bpy.data.materials.get(name_a) or bpy.data.materials.get(name_b)
    if m:
        return m
    m = bpy.data.materials.new(name_b)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*rgb, 1)
        bsdf.inputs["Roughness"].default_value = rough
    m.diffuse_color = (*rgb, 1)
    return m


def mats():
    return {
        "wall": mat_or("HKTex_Wall", "HK_Wall", (0.80, 0.75, 0.66), 0.75),
        "floor": mat_or("HKTex_Floor", "HK_Tile", (0.45, 0.5, 0.4), 0.55),
        "door": mat_or("HKTex_Door", "HK_Door", (0.28, 0.42, 0.28), 0.45),
        "ceil": mat_or("HKTex_Wall", "HK_Ceil", (0.85, 0.80, 0.72), 0.8),
        "wood": mat_or("HKTex_WoodLight", "HK_Wood2", (0.42, 0.26, 0.14), 0.42),
        "red": mat_or("HKTex_Red", "HK_Red", (0.78, 0.12, 0.10), 0.5),
    }


def restore_solid_left(col, root, M):
    remove_names_startswith(("HK_WallLeft",))
    mesh_box(col, "HK_WallLeft", (WALL_T, D, H), (-W / 2, 0, H / 2), M["wall"], root)
    ensure_uv(bpy.data.objects["HK_WallLeft"])


def build_right_wall_opening(col, root, M):
    remove_names_startswith(("HK_WallRight", "HK_DoorFrame"))
    x = W / 2
    y0 = DOOR_Y - DOOR_W * 0.5
    y1 = DOOR_Y + DOOR_W * 0.5
    z0 = DOOR_Z - DOOR_H * 0.5
    z1 = DOOR_Z + DOOR_H * 0.5

    south_h = y0 - (-D / 2)
    if south_h > 0.05:
        mesh_box(col, "HK_WallRight_S", (WALL_T, south_h, H), (x, (-D / 2 + y0) * 0.5, H / 2), M["wall"], root)
    north_h = (D / 2) - y1
    if north_h > 0.05:
        mesh_box(col, "HK_WallRight_N", (WALL_T, north_h, H), (x, (y1 + D / 2) * 0.5, H / 2), M["wall"], root)
    lintel_h = H - z1
    if lintel_h > 0.02:
        mesh_box(col, "HK_WallRight_Lintel", (WALL_T, DOOR_W + 0.04, lintel_h), (x, DOOR_Y, z1 + lintel_h * 0.5), M["wall"], root)
    if z0 > 0.04:
        mesh_box(col, "HK_WallRight_Sill", (WALL_T, DOOR_W + 0.04, z0), (x, DOOR_Y, z0 * 0.5), M["wall"], root)

    mesh_box(col, "HK_DoorFrame_L", (0.06, 0.05, DOOR_H + 0.06), (x - 0.02, y0, DOOR_Z), M["wood"], root)
    mesh_box(col, "HK_DoorFrame_R", (0.06, 0.05, DOOR_H + 0.06), (x - 0.02, y1, DOOR_Z), M["wood"], root)
    mesh_box(col, "HK_DoorFrame_T", (0.06, DOOR_W + 0.08, 0.05), (x - 0.02, DOOR_Y, z1), M["wood"], root)


def open_door_right(col, root, M):
    remove_names_startswith(("DoorHinge", "HK_Door", "HK_Xing"))
    y0 = DOOR_Y - DOOR_W * 0.5
    hinge = bpy.data.objects.new("DoorHinge", None)
    hinge.empty_display_type = "PLAIN_AXES"
    hinge.empty_display_size = 0.12
    link(col, hinge)
    hinge.parent = root
    # hinge on room-inner face of right wall, south jamb
    hinge.location = Vector((W / 2 - 0.04, y0, 0.0))

    # door leaf: thickness toward room (-X), extends +Y from hinge
    door = mesh_box(
        col, "HK_Door", (0.06, DOOR_W, DOOR_H),
        (-0.03, DOOR_W * 0.5, DOOR_Z), M["door"], hinge,
    )
    mesh_box(
        col, "HK_Xing", (0.02, 0.16, 0.16),
        (0.04, 0.0, 0.55), M["red"], door,
        rot=(0, 0, math.radians(45)),
    )
    # +95° Z: swing into room (−X)
    hinge.rotation_euler = Euler((0, 0, math.radians(95)))
    print("Door on RIGHT wall, open +95deg Z")
    return hinge


def build_corridor_right(col, root, M):
    remove_names_startswith(("HK_Corridor_",))
    wall_x = W / 2
    cx = wall_x + CORR_LEN * 0.5
    cy = DOOR_Y

    mesh_box(col, "HK_Corridor_Floor", (CORR_LEN, CORR_W, 0.05), (cx, cy, -0.025), M["floor"], root)
    mesh_box(col, "HK_Corridor_Ceil", (CORR_LEN, CORR_W, 0.05), (cx, cy, CORR_H + 0.025), M["ceil"], root)
    mesh_box(col, "HK_Corridor_WallA", (CORR_LEN, 0.07, CORR_H), (cx, cy - CORR_W * 0.5, CORR_H * 0.5), M["wall"], root)
    mesh_box(col, "HK_Corridor_WallB", (CORR_LEN, 0.07, CORR_H), (cx, cy + CORR_W * 0.5, CORR_H * 0.5), M["wall"], root)
    mesh_box(col, "HK_Corridor_End", (0.07, CORR_W, CORR_H), (wall_x + CORR_LEN, cy, CORR_H * 0.5), M["wall"], root)
    mesh_box(
        col, "HK_Corridor_Turn", (1.0, CORR_W * 0.55, CORR_H),
        (wall_x + CORR_LEN - 0.45, cy + CORR_W * 0.35, CORR_H * 0.5), M["wall"], root,
    )
    mesh_box(col, "HK_Corridor_SkirtingA", (CORR_LEN * 0.98, 0.03, 0.08), (cx, cy - CORR_W * 0.5 + 0.04, 0.04), M["wood"], root)
    mesh_box(col, "HK_Corridor_SkirtingB", (CORR_LEN * 0.98, 0.03, 0.08), (cx, cy + CORR_W * 0.5 - 0.04, 0.04), M["wood"], root)

    ld = bpy.data.lights.get("HK_CorridorLightData") or bpy.data.lights.new("HK_CorridorLightData", "POINT")
    ld.energy = 25
    ld.color = (1.0, 0.92, 0.75)
    light = bpy.data.objects.get("HK_Corridor_Light")
    if light is None:
        light = bpy.data.objects.new("HK_Corridor_Light", ld)
        link(col, light)
    light.parent = root
    light.location = (cx, cy, CORR_H - 0.35)

    for o in bpy.data.objects:
        if o.name.startswith("HK_Corridor_") or o.name.startswith("HK_WallRight_") or o.name.startswith("HK_DoorFrame"):
            if o.type == "MESH":
                ensure_uv(o)


def render_verify():
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    cd = bpy.data.cameras.get("HK_DoorVerifyCamData") or bpy.data.cameras.new("HK_DoorVerifyCamData")
    cd.lens = 28
    cam = bpy.data.objects.get("HK_DoorVerifyCam")
    if cam is None:
        cam = bpy.data.objects.new("HK_DoorVerifyCam", cd)
        bpy.context.scene.collection.objects.link(cam)
    # look toward right doorway / corridor (near desk)
    cam.location = (-0.15, -0.85, 1.35)
    target = Vector((3.2, -0.85, 1.2))
    cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
    sc = bpy.context.scene
    prev = sc.camera
    sc.camera = cam
    for eng in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT", "CYCLES"):
        try:
            sc.render.engine = eng
            break
        except TypeError:
            pass
    sc.render.resolution_x = 1600
    sc.render.resolution_y = 900
    sc.render.filepath = OUT
    bpy.ops.render.render(write_still=True)
    user = bpy.data.objects.get("HK_Cam")
    sc.camera = user if user else prev
    print("PREVIEW", OUT)


def patch():
    col = get_col()
    root = get_root()
    if root is None:
        root = bpy.data.objects.new("HKDeskRoom_Root", None)
        link(col, root)
    M = mats()
    restore_solid_left(col, root, M)
    build_right_wall_opening(col, root, M)
    open_door_right(col, root, M)
    build_corridor_right(col, root, M)
    bpy.ops.wm.save_mainfile()
    print("PATCH_OK door+corridor on RIGHT")


if __name__ == "__main__":
    patch()
    render_verify()
