"""
Incremental patch on saved HK_FoldingDesk_Room.blend:
- Cut door opening in left wall
- Hinge HK_Door open
- Add corridor beyond -X
Does not rebuild furniture or change unrelated transforms.
"""
from __future__ import annotations

import bpy
import math
import os
from mathutils import Vector, Euler, Matrix

COL = "Scene_HKDeskRoom"
OUT_PREVIEW = "/Users/carmenmak/My project/BlenderScripts/_verify/door_corridor_open.png"
TEX_DIR = "/Users/carmenmak/My project/BlenderScripts/textures"

# Room dims used by original build
W, D, H = 3.8, 3.4, 2.6
WALL_T = 0.08
DOOR_W = 0.85   # along Y
DOOR_H = 2.05
DOOR_Y = 0.95   # center Y of opening
DOOR_Z = 1.05   # center Z of opening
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


def remove_by_prefix(prefixes):
    for o in list(bpy.data.objects):
        if any(o.name.startswith(p) for p in prefixes):
            bpy.data.objects.remove(o, do_unlink=True)


def mesh_box(col, name, size, loc, material=None, parent=None, rot=(0, 0, 0)):
    # replace if exists
    old = bpy.data.objects.get(name)
    if old:
        bpy.data.objects.remove(old, do_unlink=True)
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
        mesh.materials.clear()
        mesh.materials.append(material)
    return ob


def ensure_uv(ob):
    if ob.type != "MESH":
        return
    if ob.data.uv_layers:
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


def mat_fallback(name, rgb, rough=0.5):
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*rgb, 1)
        bsdf.inputs["Roughness"].default_value = rough
    m.diffuse_color = (*rgb, 1)
    return m


def resolve_mats():
    wall = bpy.data.materials.get("HKTex_Wall") or bpy.data.materials.get("HK_Wall") or mat_fallback("HK_Wall", (0.80, 0.75, 0.66), 0.75)
    floor = bpy.data.materials.get("HKTex_Floor") or bpy.data.materials.get("HK_Tile") or mat_fallback("HK_Tile", (0.45, 0.5, 0.4), 0.55)
    door = bpy.data.materials.get("HKTex_Door") or bpy.data.materials.get("HK_Door") or mat_fallback("HK_Door", (0.28, 0.42, 0.28), 0.45)
    ceil = bpy.data.materials.get("HKTex_Wall") or bpy.data.materials.get("HK_Ceil") or mat_fallback("HK_Ceil", (0.85, 0.80, 0.72), 0.8)
    wood = bpy.data.materials.get("HKTex_WoodLight") or bpy.data.materials.get("HK_Wood2") or mat_fallback("HK_Wood2", (0.42, 0.26, 0.14), 0.42)
    red = bpy.data.materials.get("HKTex_Red") or bpy.data.materials.get("HK_Red") or mat_fallback("HK_Red", (0.78, 0.12, 0.10), 0.5)
    metal = bpy.data.materials.get("HKTex_Metal") or bpy.data.materials.get("HK_Metal") or mat_fallback("HK_Metal", (0.08, 0.08, 0.08), 0.3)
    return {
        "wall": wall, "floor": floor, "door": door, "ceil": ceil,
        "wood": wood, "red": red, "metal": metal,
    }


def rebuild_left_wall_with_opening(col, root, M):
    """Replace solid left wall with three panels around door opening."""
    # remove old solid left wall
    old = bpy.data.objects.get("HK_WallLeft")
    if old:
        bpy.data.objects.remove(old, do_unlink=True)
    remove_by_prefix(("HK_WallLeft_", "HK_DoorFrame"))

    x = -W / 2
    y0 = DOOR_Y - DOOR_W * 0.5
    y1 = DOOR_Y + DOOR_W * 0.5
    z0 = DOOR_Z - DOOR_H * 0.5  # ~0.025
    z1 = DOOR_Z + DOOR_H * 0.5  # ~2.075

    # panel south of door (smaller Y)
    south_h = y0 - (-D / 2)
    if south_h > 0.05:
        cy = (-D / 2 + y0) * 0.5
        mesh_box(col, "HK_WallLeft_S", (WALL_T, south_h, H), (x, cy, H / 2), M["wall"], root)

    # panel north of door (larger Y)
    north_h = (D / 2) - y1
    if north_h > 0.05:
        cy = (y1 + D / 2) * 0.5
        mesh_box(col, "HK_WallLeft_N", (WALL_T, north_h, H), (x, cy, H / 2), M["wall"], root)

    # lintel above door
    lintel_h = H - z1
    if lintel_h > 0.02:
        mesh_box(
            col, "HK_WallLeft_Lintel", (WALL_T, DOOR_W + 0.04, lintel_h),
            (x, DOOR_Y, z1 + lintel_h * 0.5), M["wall"], root,
        )

    # optional strip below door if gap
    if z0 > 0.04:
        mesh_box(
            col, "HK_WallLeft_Sill", (WALL_T, DOOR_W + 0.04, z0),
            (x, DOOR_Y, z0 * 0.5), M["wall"], root,
        )

    # door frame
    frame_t = 0.05
    mesh_box(col, "HK_DoorFrame_L", (0.06, frame_t, DOOR_H + 0.06), (x + 0.02, y0, DOOR_Z), M["wood"], root)
    mesh_box(col, "HK_DoorFrame_R", (0.06, frame_t, DOOR_H + 0.06), (x + 0.02, y1, DOOR_Z), M["wood"], root)
    mesh_box(col, "HK_DoorFrame_T", (0.06, DOOR_W + 0.08, frame_t), (x + 0.02, DOOR_Y, z1), M["wood"], root)


def open_door_on_hinge(col, root, M):
    """Parent door to hinge at back edge (smaller Y) and swing open into room (+X)."""
    remove_by_prefix(("DoorHinge",))

    door = bpy.data.objects.get("HK_Door")
    xing = bpy.data.objects.get("HK_Xing")

    # hinge at room-side of opening, south jamb (door swings inward +X, open ~-95° around Z if door was in YZ plane)
    # Original door: thin in X, wide in Y — lies in YZ plane on left wall.
    # Rotation around Z: positive opens toward +X? Right-hand: +Z rot takes +X to +Y.
    # Door slab at x≈-W/2, extends in Y. Hinge at y=y0 (south). Open into room means door leaf moves toward +X.
    # Local: hinge at world (-W/2+0.04, y0, 0), door center relative (0.03, DOOR_W/2, DOOR_Z) when closed.
    hinge = bpy.data.objects.new("DoorHinge", None)
    hinge.empty_display_type = "PLAIN_AXES"
    hinge.empty_display_size = 0.12
    link(col, hinge)
    hinge.parent = root
    hinge.location = Vector((-W / 2 + 0.04, DOOR_Y - DOOR_W * 0.5, 0.0))

    if door is None:
        door = mesh_box(
            col, "HK_Door", (0.06, DOOR_W, DOOR_H),
            (0.03, DOOR_W * 0.5, DOOR_Z), M["door"], hinge,
        )
    else:
        # keep mesh, reparent with world transform preserved then set local
        mw = door.matrix_world.copy()
        door.parent = hinge
        door.matrix_parent_inverse = hinge.matrix_world.inverted()
        # then place closed local then rotate hinge
        door.matrix_basis = Matrix.Identity(4)
        door.location = Vector((0.03, DOOR_W * 0.5, DOOR_Z))
        door.rotation_euler = Euler((0, 0, 0))
        if door.data.materials:
            door.data.materials[0] = M["door"]

    if xing is not None:
        mw = xing.matrix_world.copy()
        xing.parent = door
        xing.matrix_parent_inverse = door.matrix_world.inverted()
        # put sticker on outer face of door
        xing.location = Vector((-0.04, 0.0, 0.55))
        xing.rotation_euler = Euler((0, 0, math.radians(45)))
    else:
        mesh_box(
            col, "HK_Xing", (0.02, 0.16, 0.16),
            (-0.04, 0.0, DOOR_Z + 0.55), M["red"], door,
            rot=(0, 0, math.radians(45)),
        )

    # Open: rotate hinge so door swings into room (+X side)
    # Door extends +Y from hinge; +90° around Z maps +Y -> -X (into corridor). -90° maps +Y -> +X (into room).
    hinge.rotation_euler = Euler((0, 0, math.radians(-95)))
    print("Door opened on DoorHinge, rot_z=-95deg")
    return hinge


def build_corridor(col, root, M):
    remove_by_prefix(("HK_Corridor_",))

    # Corridor extends -X from left wall outer face
    wall_x = -W / 2
    # corridor center
    cx = wall_x - CORR_LEN * 0.5
    # align corridor Y with door opening, slightly wider
    cy = DOOR_Y

    # floor
    mesh_box(
        col, "HK_Corridor_Floor", (CORR_LEN, CORR_W, 0.05),
        (cx, cy, -0.025), M["floor"], root,
    )
    # ceiling
    mesh_box(
        col, "HK_Corridor_Ceil", (CORR_LEN, CORR_W, 0.05),
        (cx, cy, CORR_H + 0.025), M["ceil"], root,
    )
    # side walls (along X): at cy ± CORR_W/2
    mesh_box(
        col, "HK_Corridor_WallA", (CORR_LEN, 0.07, CORR_H),
        (cx, cy - CORR_W * 0.5, CORR_H * 0.5), M["wall"], root,
    )
    mesh_box(
        col, "HK_Corridor_WallB", (CORR_LEN, 0.07, CORR_H),
        (cx, cy + CORR_W * 0.5, CORR_H * 0.5), M["wall"], root,
    )
    # far end wall
    mesh_box(
        col, "HK_Corridor_End", (0.07, CORR_W, CORR_H),
        (wall_x - CORR_LEN, cy, CORR_H * 0.5), M["wall"], root,
    )
    # slight turn stub at end (L hint)
    mesh_box(
        col, "HK_Corridor_Turn", (1.0, CORR_W * 0.55, CORR_H),
        (wall_x - CORR_LEN + 0.45, cy + CORR_W * 0.35, CORR_H * 0.5), M["wall"], root,
    )
    # skirting / depth cue
    mesh_box(
        col, "HK_Corridor_SkirtingA", (CORR_LEN * 0.98, 0.03, 0.08),
        (cx, cy - CORR_W * 0.5 + 0.04, 0.04), M["wood"], root,
    )
    mesh_box(
        col, "HK_Corridor_SkirtingB", (CORR_LEN * 0.98, 0.03, 0.08),
        (cx, cy + CORR_W * 0.5 - 0.04, 0.04), M["wood"], root,
    )

    # weak corridor point light
    ld = bpy.data.lights.get("HK_CorridorLightData") or bpy.data.lights.new("HK_CorridorLightData", "POINT")
    ld.energy = 25
    ld.color = (1.0, 0.92, 0.75)
    light = bpy.data.objects.get("HK_Corridor_Light")
    if light is None:
        light = bpy.data.objects.new("HK_Corridor_Light", ld)
        link(col, light)
    else:
        link(col, light)
    light.parent = root
    light.location = (cx, cy, CORR_H - 0.35)

    # UV for corridor meshes
    for o in bpy.data.objects:
        if o.name.startswith("HK_Corridor_") and o.type == "MESH":
            ensure_uv(o)


def render_preview():
    os.makedirs(os.path.dirname(OUT_PREVIEW), exist_ok=True)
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


def patch():
    col = get_col()
    root = get_root()
    if root is None:
        # create root if missing
        root = bpy.data.objects.new("HKDeskRoom_Root", None)
        link(col, root)
        root.location = (0, 0, 0)
    M = resolve_mats()
    rebuild_left_wall_with_opening(col, root, M)
    open_door_on_hinge(col, root, M)
    build_corridor(col, root, M)
    # UV wall panels too
    for o in bpy.data.objects:
        if o.name.startswith("HK_WallLeft_") or o.name.startswith("HK_DoorFrame"):
            ensure_uv(o)
    bpy.ops.wm.save_mainfile()
    print("PATCH_OK door open + corridor")


if __name__ == "__main__":
    patch()
    render_preview()
