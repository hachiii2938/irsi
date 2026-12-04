"""
Import Tripo FBX furniture into existing HK_FoldingDesk_Room.blend.
Replaces placeholder bed / locker / chair / desk visuals; keeps walls, door, corridor.
"""
from __future__ import annotations

import bpy
import math
import os
from mathutils import Vector, Matrix

ROOT = "/Users/carmenmak/My project/BlenderScripts/ImportedFurniture"
BLEND_OUT = "/Users/carmenmak/My project/BlenderScripts/HK_FoldingDesk_Room.blend"
PREVIEW = "/Users/carmenmak/My project/BlenderScripts/_verify/room_with_imported_furniture.png"
COL = "Scene_HKDeskRoom"

ASSETS = {
    "bed": {
        "fbx": os.path.join(ROOT, "bed", "tripo_convert_f6aa7f67-6fc4-4b7c-8ac6-a5e9f9a7f2ad.fbx"),
        "name": "Imp_Bed",
        "target_names": ("HK_BedFrame", "HK_Mattress", "HK_Duvet", "HK_Pillow", "HK_Pat"),
        "ref_objects": ("HK_BedFrame", "HK_Mattress", "HK_Duvet"),
        "target_size": Vector((1.7, 1.0, 0.55)),  # approx XYZ extents
        "fallback_loc": Vector((-1.15, -0.9, 0.0)),
        "up_axis_fix": True,
    },
    "closet": {
        "fbx": os.path.join(ROOT, "closet", "tripo_convert_33a9a794-468e-4900-b8d6-1d498e48e04e.fbx"),
        "name": "Imp_Closet",
        "target_names": ("HK_Locker", "HK_LockerFu", "HK_Handle"),
        "ref_objects": ("HK_Locker",),
        "target_size": Vector((0.55, 0.48, 1.9)),
        "fallback_loc": Vector((0.15, -1.3, 0.0)),
        "up_axis_fix": True,
    },
    "chair": {
        "fbx": os.path.join(ROOT, "chair", "tripo_convert_f2f7f22d-9b5a-4c6e-837a-1e0449907a54.fbx"),
        "name": "Imp_Chair",
        "target_names": ("ChairRoot", "ChairSeat", "ChairBack", "ChairLeg"),
        "ref_objects": ("ChairRoot", "ChairSeat"),
        "target_size": Vector((0.45, 0.45, 0.9)),
        "fallback_loc": Vector((0.95, -0.35, 0.0)),
        "up_axis_fix": True,
    },
    "desk": {
        "fbx": os.path.join(ROOT, "folding_table", "tripo_convert_5d0673fa-4ded-4de7-96bf-82ea1f35379f.fbx"),
        "name": "Imp_FoldingDesk",
        "target_names": (
            "DeskCabinet", "DeskBack", "DeskShelf", "DeskDiv", "DeskBook",
            "DeskPlant", "DeskPot", "DeskBox", "DeskFlap", "DeskStay",
        ),
        # Keep DeskRoot / DeskHingePivot empties for Unity wiring; hide meshes only
        "ref_objects": ("DeskRoot", "DeskCabinet", "DeskFlap"),
        "target_size": Vector((0.95, 0.85, 0.95)),
        "fallback_loc": Vector((0.95, -1.2, 0.0)),
        "up_axis_fix": True,
        "keep_empties": ("DeskRoot", "DeskHingePivot", "ChairRoot"),
    },
}


def link_to_col(ob, col):
    for c in list(ob.users_collection):
        try:
            c.objects.unlink(ob)
        except RuntimeError:
            pass
    if ob.name not in col.objects:
        col.objects.link(ob)


def world_bbox(objects):
    pts = []
    for ob in objects:
        if ob.type != "MESH":
            continue
        mw = ob.matrix_world
        for c in ob.bound_box:
            pts.append(mw @ Vector(c))
    if not pts:
        return None, None
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return mn, mx


def hide_placeholders(prefixes):
    for ob in list(bpy.data.objects):
        if any(ob.name.startswith(p) for p in prefixes):
            # keep empties that are hinge/root markers for Unity
            if ob.type == "EMPTY" and ob.name in ("DeskRoot", "DeskHingePivot", "ChairRoot", "DoorHinge", "HKDeskRoom_Root"):
                continue
            ob.hide_viewport = True
            ob.hide_render = True
            # also disable for export clarity
            ob.hide_set(True)


def remove_previous_imports():
    for ob in list(bpy.data.objects):
        if ob.name.startswith("Imp_"):
            bpy.data.objects.remove(ob, do_unlink=True)


def import_fbx(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path, automatic_bone_orientation=True)
    after = [o for o in bpy.data.objects if o not in before]
    return after


def make_root(name, imported, col, parent_root):
    # Prefer a single empty parent for the import
    roots = [o for o in imported if o.parent is None]
    if len(roots) == 1 and roots[0].type == "EMPTY":
        root = roots[0]
        root.name = name
    else:
        root = bpy.data.objects.new(name, None)
        root.empty_display_type = "PLAIN_AXES"
        link_to_col(root, col)
        for o in roots:
            o.parent = root
            # keep world transform
            o.matrix_parent_inverse = root.matrix_world.inverted()
    link_to_col(root, col)
    if parent_root:
        # parent under room root keeping world
        mw = root.matrix_world.copy()
        root.parent = parent_root
        root.matrix_world = mw
    for o in imported:
        link_to_col(o, col)
    return root


def fit_to_target(root, imported, target_size, target_loc, target_z_min=0.0):
    meshes = [o for o in imported if o.type == "MESH"] + ([root] if root.type == "MESH" else [])
    # include all descendants
    all_mesh = []
    def walk(ob):
        if ob.type == "MESH":
            all_mesh.append(ob)
        for c in ob.children:
            walk(c)
    walk(root)
    mn, mx = world_bbox(all_mesh)
    if mn is None:
        root.location = target_loc
        return
    size = mx - mn
    # avoid zero
    sx = target_size.x / max(size.x, 1e-4)
    sy = target_size.y / max(size.y, 1e-4)
    sz = target_size.z / max(size.z, 1e-4)
    # uniform-ish scale: use min of XY and Z-aware
    s = min(sx, sy, sz)
    # slightly prefer fitting height for tall furniture
    if target_size.z > 1.2:
        s = min(sx, sy, sz) * 0.95
    root.scale = root.scale * s
    bpy.context.view_layer.update()

    # recompute and place: center XY on target, feet on floor z=0
    walk(root)
    all_mesh = []
    walk(root)
    mn, mx = world_bbox(all_mesh)
    center = (mn + mx) * 0.5
    # move so bottom sits on floor and XY matches target
    delta = Vector((
        target_loc.x - center.x,
        target_loc.y - center.y,
        target_z_min - mn.z,
    ))
    root.location = root.location + delta
    bpy.context.view_layer.update()
    print(f"  fitted {root.name}: scale={s:.4f} size_was={tuple(size)} -> loc={tuple(root.location)}")


def ref_location(names, fallback):
    pts = []
    for n in names:
        o = bpy.data.objects.get(n)
        if o is None:
            continue
        if o.type == "MESH":
            mn, mx = world_bbox([o])
            if mn:
                pts.append((mn + mx) * 0.5)
                pts[-1].z = mn.z
        else:
            pts.append(o.matrix_world.translation.copy())
    if not pts:
        return fallback
    c = sum(pts, Vector((0, 0, 0))) / len(pts)
    return c


def place_asset(key, spec, col, room_root):
    path = spec["fbx"]
    if not os.path.isfile(path):
        print("MISSING", path)
        return None
    print("Importing", key, path)
    imported = import_fbx(path)
    if not imported:
        print("  no objects imported")
        return None
    root = make_root(spec["name"], imported, col, room_root)
    hide_placeholders(spec["target_names"])
    loc = ref_location(spec["ref_objects"], spec["fallback_loc"])
    # Desk: face into room; chair near desk
    fit_to_target(root, imported, spec["target_size"], loc, target_z_min=0.0)

    # Orient desk/closet toward room center-ish
    if key == "desk":
        # wall-mounted desk typically faces -Y or +Y; nudge rotation if needed
        root.rotation_euler[2] = math.radians(0)
    elif key == "chair":
        # face desk (toward -Y)
        root.rotation_euler[2] = math.radians(180)
    elif key == "closet":
        root.rotation_euler[2] = math.radians(0)
    elif key == "bed":
        root.rotation_euler[2] = math.radians(90)

    bpy.context.view_layer.update()
    # feet on floor again after rotation
    all_mesh = []
    def walk(ob):
        if ob.type == "MESH":
            all_mesh.append(ob)
        for c in ob.children:
            walk(c)
    walk(root)
    mn, mx = world_bbox(all_mesh)
    if mn is not None:
        root.location.z += -mn.z
    return root


def render_preview():
    os.makedirs(os.path.dirname(PREVIEW), exist_ok=True)
    sc = bpy.context.scene
    cam = sc.camera or bpy.data.objects.get("HK_Cam") or bpy.data.objects.get("HK_DoorVerifyCam")
    if cam:
        sc.camera = cam
    for eng in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT", "CYCLES"):
        try:
            sc.render.engine = eng
            break
        except TypeError:
            pass
    sc.render.resolution_x = 1600
    sc.render.resolution_y = 900
    sc.render.filepath = PREVIEW
    bpy.ops.render.render(write_still=True)
    print("PREVIEW", PREVIEW)


def main():
    col = bpy.data.collections.get(COL)
    if col is None:
        raise RuntimeError("Scene_HKDeskRoom collection missing — open HK_FoldingDesk_Room.blend")
    room_root = bpy.data.objects.get("HKDeskRoom_Root")
    remove_previous_imports()

    for key, spec in ASSETS.items():
        place_asset(key, spec, col, room_root)

    # nightstand / lamp near bed can stay as placeholders
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_OUT)
    print("Saved", BLEND_OUT)
    render_preview()
    print("IMPORT_FURNITURE_OK")


if __name__ == "__main__":
    main()
