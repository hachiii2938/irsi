"""
Rebuild Imp_FoldingDesk fold from original Tripo FBX parts (kept separate).
Only tripo_part_0 (writing board) is hinged; cabinet parts stay fixed.
Preserves Imp_FoldingDesk root world transform so other furniture/camera stay put.
"""
from __future__ import annotations

import math
import os

import bpy
from mathutils import Euler, Matrix, Vector

FBX = "/Users/carmenmak/My project/BlenderScripts/ImportedFurniture/folding_table/tripo_convert_5d0673fa-4ded-4de7-96bf-82ea1f35379f.fbx"
OUT_OPEN = "/Users/carmenmak/My project/BlenderScripts/_verify/desk_fold_open.png"
OUT_CLOSED = "/Users/carmenmak/My project/BlenderScripts/_verify/desk_fold_closed.png"


def world_bbox_meshes(meshes):
    pts = []
    for ob in meshes:
        mw = ob.matrix_world
        for c in ob.bound_box:
            pts.append(mw @ Vector(c))
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return mn, mx, mx - mn, (mn + mx) * 0.5


def mesh_bbox(ob):
    return world_bbox_meshes([ob])


def clear_anim(ob):
    if ob.animation_data:
        ob.animation_data_clear()


def link_to_col(ob, col):
    for c in list(ob.users_collection):
        try:
            c.objects.unlink(ob)
        except RuntimeError:
            pass
    if ob.name not in col.objects:
        col.objects.link(ob)


def delete_hierarchy(root):
    """Delete root and all descendants."""
    objs = []

    def walk(o):
        for c in list(o.children):
            walk(c)
        objs.append(o)

    walk(root)
    for o in objs:
        bpy.data.objects.remove(o, do_unlink=True)


def all_meshes_under(root):
    out = []

    def walk(o):
        if o.type == "MESH":
            out.append(o)
        for c in o.children:
            walk(c)

    walk(root)
    return out


def setup():
    old_root = bpy.data.objects.get("Imp_FoldingDesk")
    if old_root is None:
        raise RuntimeError("Imp_FoldingDesk not found")

    # Preserve placement via old world bbox (root matrix alone is not enough after re-import)
    old_meshes = all_meshes_under(old_root)
    old_mn, old_mx, old_sz, old_center = world_bbox_meshes(old_meshes)
    print("old desk bbox mn", tuple(round(x, 3) for x in old_mn), "mx", tuple(round(x, 3) for x in old_mx))
    saved_parent = old_root.parent
    col = old_root.users_collection[0] if old_root.users_collection else bpy.context.scene.collection
    # Keep old yaw if any
    old_yaw = old_root.matrix_world.to_euler("XYZ").z

    delete_hierarchy(old_root)

    # Fresh import — keep parts separate (do NOT join)
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=FBX, automatic_bone_orientation=True)
    imported = [o for o in bpy.data.objects if o not in before]
    print("imported", len(imported), [o.name for o in imported if o.type == "MESH"])

    roots = [o for o in imported if o.parent is None]
    if len(roots) == 1 and roots[0].type == "EMPTY":
        root = roots[0]
    else:
        root = bpy.data.objects.new("Imp_FoldingDesk", None)
        root.empty_display_type = "PLAIN_AXES"
        link_to_col(root, col)
        for o in roots:
            mw = o.matrix_world.copy()
            o.parent = root
            o.matrix_world = mw
    root.name = "Imp_FoldingDesk"
    link_to_col(root, col)
    for o in imported:
        link_to_col(o, col)

    if saved_parent:
        mw = root.matrix_world.copy()
        root.parent = saved_parent
        root.matrix_world = mw

    # Match old desk footprint: uniform scale + move
    bpy.context.view_layer.update()
    meshes = all_meshes_under(root)
    mn, mx, sz, center = world_bbox_meshes(meshes)
    sx = old_sz.x / max(sz.x, 1e-4)
    sy = old_sz.y / max(sz.y, 1e-4)
    szs = old_sz.z / max(sz.z, 1e-4)
    s = min(sx, sy, szs)
    root.scale = root.scale * s
    root.rotation_euler[2] = old_yaw
    bpy.context.view_layer.update()
    meshes = all_meshes_under(root)
    mn, mx, sz, center = world_bbox_meshes(meshes)
    root.location += Vector((
        old_center.x - center.x,
        old_center.y - center.y,
        old_mn.z - mn.z,
    ))
    bpy.context.view_layer.update()
    meshes = all_meshes_under(root)
    mn, mx, sz, center = world_bbox_meshes(meshes)
    print("new desk bbox mn", tuple(round(x, 3) for x in mn), "mx", tuple(round(x, 3) for x in mx))

    meshes = all_meshes_under(root)
    print("desk meshes", len(meshes))
    for m in meshes:
        mn, mx, sz, c = mesh_bbox(m)
        print(
            " ",
            m.name,
            "verts",
            len(m.data.vertices),
            "size",
            tuple(round(x, 3) for x in sz),
            "center",
            tuple(round(x, 3) for x in c),
        )

    # Writing board = flattest large part (part_0 style)
    candidates = []
    for m in meshes:
        mn, mx, sz, c = mesh_bbox(m)
        flat = sz.z / max(max(sz.x, sz.y), 1e-6)
        area = sz.x * sz.y
        candidates.append((flat, -area, -len(m.data.vertices), m, mn, mx, sz, c))
    candidates.sort()
    # Prefer flat + large area + many verts
    flap = None
    for flat, _neg_area, _neg_v, m, mn, mx, sz, c in candidates:
        if len(m.data.vertices) >= 100000 and flat < 0.45 and min(sz.x, sz.y) > 0.35:
            flap = m
            flap_info = (mn, mx, sz, c)
            print("FLAP", m.name, "flat", round(flat, 3), "size", tuple(round(x, 3) for x in sz))
            break
    if flap is None:
        # fallback: most verts among flat parts
        for flat, _a, _v, m, mn, mx, sz, c in candidates:
            if flat < 0.5:
                flap = m
                flap_info = (mn, mx, sz, c)
                print("FLAP fallback", m.name)
                break
    if flap is None:
        raise RuntimeError("Could not find writing board part")

    flap.name = "Imp_DeskFlap"

    # Largest remaining = cabinet base; others = upper body pieces
    others = [m for m in meshes if m != flap]
    others.sort(key=lambda m: len(m.data.vertices), reverse=True)
    if others:
        others[0].name = "Imp_DeskCabinet"
        for i, m in enumerate(others[1:], 1):
            if not m.name.startswith("Imp_"):
                m.name = f"Imp_DeskPart_{i}"

    # Hinge: along edge of flap nearest the vertical cabinet parts (tall non-flap meshes)
    tall = []
    for m in others:
        mn, mx, sz, c = mesh_bbox(m)
        if sz.z > 0.2 and len(m.data.vertices) > 5000:
            tall.append((c, mn, mx, sz, m))
    f_mn, f_mx, f_sz, f_c = flap_info

    if tall:
        # average center of tall parts = cabinet body
        cab_c = sum((t[0] for t in tall), Vector((0, 0, 0))) / len(tall)
        print("cabinet body center", tuple(round(x, 3) for x in cab_c))
        # Flap face midpoints; pick closest to cabinet center
        faces = [
            Vector((f_mn.x, (f_mn.y + f_mx.y) * 0.5, f_mx.z)),
            Vector((f_mx.x, (f_mn.y + f_mx.y) * 0.5, f_mx.z)),
            Vector(((f_mn.x + f_mx.x) * 0.5, f_mn.y, f_mx.z)),
            Vector(((f_mn.x + f_mx.x) * 0.5, f_mx.y, f_mx.z)),
        ]
        hinge_loc = min(faces, key=lambda p: (p - cab_c).length)
    else:
        # fallback: flap edge toward Imp_DeskCabinet
        cab = bpy.data.objects.get("Imp_DeskCabinet")
        cab_c = mesh_bbox(cab)[3] if cab else f_c + Vector((0, 0.2, 0))
        faces = [
            Vector(((f_mn.x + f_mx.x) * 0.5, f_mn.y, f_mx.z)),
            Vector(((f_mn.x + f_mx.x) * 0.5, f_mx.y, f_mx.z)),
        ]
        hinge_loc = min(faces, key=lambda p: (p - cab_c).length)

    print("hinge", tuple(round(x, 4) for x in hinge_loc))

    # Remove old hinge name collision
    old_h = bpy.data.objects.get("Imp_DeskHinge")
    if old_h:
        bpy.data.objects.remove(old_h, do_unlink=True)

    hinge = bpy.data.objects.new("Imp_DeskHinge", None)
    hinge.empty_display_type = "PLAIN_AXES"
    hinge.empty_display_size = 0.1
    link_to_col(hinge, col)
    hinge.parent = root
    hinge.matrix_world = Matrix.Translation(hinge_loc)

    # Parent ONLY flap
    mw = flap.matrix_world.copy()
    flap.parent = hinge
    flap.matrix_world = mw

    bpy.context.view_layer.update()
    hinge_inv = hinge.matrix_world.inverted()
    flap_center_local = hinge_inv @ mesh_bbox(flap)[3]
    print("flap center local", tuple(round(x, 4) for x in flap_center_local))

    # Rotate so free end of flap lifts toward +Z (fold up to close)
    open_eul = Euler((0, 0, 0))
    lx, ly, lz = flap_center_local
    if abs(ly) >= abs(lx):
        # flap along local Y from hinge
        sign = 1.0 if ly >= 0 else -1.0
        closed_eul = Euler((math.radians(90.0) * sign, 0, 0))
        print("fold axis X*", sign)
    else:
        sign = -1.0 if lx >= 0 else 1.0
        closed_eul = Euler((0, math.radians(90.0) * sign, 0))
        print("fold axis Y*", sign)

    clear_anim(hinge)
    hinge.rotation_mode = "XYZ"
    for fr, eul in ((1, open_eul), (40, closed_eul), (80, open_eul)):
        hinge.rotation_euler = eul
        hinge.keyframe_insert(data_path="rotation_euler", frame=fr)

    if hinge.animation_data and hinge.animation_data.action:
        hinge.animation_data.action.name = "DeskFold"
        act = hinge.animation_data.action
        fcurves = list(getattr(act, "fcurves", []) or [])
        if not fcurves:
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
    hinge.rotation_euler = open_eul

    for n in ("DeskFlap", "DeskStayL", "DeskStayR"):
        o = bpy.data.objects.get(n)
        if o:
            o.hide_set(True)
            o.hide_viewport = True
            o.hide_render = True

    # Sanity: at closed, flap should move; cabinet should not
    sc.frame_set(40)
    bpy.context.view_layer.update()
    flap_closed = mesh_bbox(flap)
    sc.frame_set(1)
    bpy.context.view_layer.update()
    flap_open = mesh_bbox(flap)
    cab = bpy.data.objects.get("Imp_DeskCabinet")
    print(
        "open flap z",
        round(flap_open[3].z, 3),
        "closed flap z",
        round(flap_closed[3].z, 3),
        "cab z",
        round(mesh_bbox(cab)[3].z, 3) if cab else None,
    )
    print("SETUP_OK flap=", flap.name, "hinge=", hinge.name, "parts", len(meshes))
    return hinge


def render_frame(frame, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    sc = bpy.context.scene
    sc.frame_set(frame)
    bpy.context.view_layer.update()
    cam = sc.camera or bpy.data.objects.get("HK_Cam")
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
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print("rendered", path)


if __name__ == "__main__":
    hinge = setup()
    render_frame(1, OUT_OPEN)
    render_frame(40, OUT_CLOSED)
    sc = bpy.context.scene
    sc.frame_set(1)
    hinge.rotation_euler = (0, 0, 0)
    bpy.ops.wm.save_mainfile()
    print("SAVED")
