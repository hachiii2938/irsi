"""
Setup secretary-desk fold on Imp_FoldingDesk (two Tripo meshes).
Does not move other furniture or camera.
"""
from __future__ import annotations

import bpy
import math
import os
from mathutils import Vector, Matrix, Euler

BLEND = "/Users/carmenmak/My project/BlenderScripts/HK_FoldingDesk_Room.blend"
OUT_OPEN = "/Users/carmenmak/My project/BlenderScripts/_verify/desk_fold_open.png"
OUT_CLOSED = "/Users/carmenmak/My project/BlenderScripts/_verify/desk_fold_closed.png"


def world_bbox(ob):
    mw = ob.matrix_world
    pts = [mw @ Vector(c) for c in ob.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return mn, mx, mx - mn, (mn + mx) * 0.5


def detect_flap_cabinet(meshes):
    """Flap: lower center Z and flatter (smaller Z extent relative to XY). Cabinet: taller."""
    scored = []
    for m in meshes:
        mn, mx, size, center = world_bbox(m)
        flatness = size.z / max(max(size.x, size.y), 1e-6)  # lower = flatter
        scored.append((flatness + center.z * 0.15, flatness, center.z, size, center, mn, mx, m))
    scored.sort(key=lambda t: t[0])
    # lowest score = flap
    flap_t = scored[0]
    cab_t = scored[1]
    flap, cab = flap_t[-1], cab_t[-1]
    print("FLAP", flap.name, "flatness", round(flap_t[1], 3), "z", round(flap_t[2], 3), "size", tuple(round(x, 3) for x in flap_t[3]))
    print("CAB ", cab.name, "flatness", round(cab_t[1], 3), "z", round(cab_t[2], 3), "size", tuple(round(x, 3) for x in cab_t[3]))
    return flap, cab, flap_t, cab_t


def hinge_location(flap_info, cab_info):
    """Place hinge at flap edge nearest cabinet center (horizontal mid of shared edge)."""
    f_mn, f_mx, f_size, f_center = flap_info[5], flap_info[6], flap_info[3], flap_info[4]
    c_center = cab_info[4]
    # candidates: midpoints of flap bbox faces
    faces = [
        Vector((f_mn.x, (f_mn.y + f_mx.y) * 0.5, (f_mn.z + f_mx.z) * 0.5)),  # -X
        Vector((f_mx.x, (f_mn.y + f_mx.y) * 0.5, (f_mn.z + f_mx.z) * 0.5)),  # +X
        Vector(((f_mn.x + f_mx.x) * 0.5, f_mn.y, (f_mn.z + f_mx.z) * 0.5)),  # -Y
        Vector(((f_mn.x + f_mx.x) * 0.5, f_mx.y, (f_mn.z + f_mx.z) * 0.5)),  # +Y
    ]
    # prefer edge closer to cabinet, near flap top surface height (max Z of flap for secretary hinge)
    hinge_z = f_mx.z - min(0.02, f_size.z * 0.1)
    best = None
    best_d = 1e9
    for p in faces:
        p = Vector((p.x, p.y, hinge_z))
        d = (p - c_center).length
        if d < best_d:
            best_d = d
            best = p
    # also compare against wall-back (-Y often for this room): if cab is more -Y than flap, hinge at flap -Y
    if c_center.y < f_center.y:
        cand = Vector(((f_mn.x + f_mx.x) * 0.5, f_mn.y, hinge_z))
        if (cand - c_center).length <= best_d + 0.05:
            best = cand
    print("hinge loc", tuple(round(x, 4) for x in best))
    return best


def clear_anim(ob):
    if ob.animation_data:
        ob.animation_data_clear()


def setup():
    root = bpy.data.objects.get("Imp_FoldingDesk")
    if root is None:
        raise RuntimeError("Imp_FoldingDesk not found")

    # remove old Imp_DeskHinge if re-run
    old = bpy.data.objects.get("Imp_DeskHinge")
    if old:
        bpy.data.objects.remove(old, do_unlink=True)

    meshes = [c for c in root.children if c.type == "MESH"]
    # also nested
    if len(meshes) < 2:
        meshes = [o for o in bpy.data.objects if o.type == "MESH" and (o.parent == root or (o.parent and o.parent.parent == root))]
    meshes = [c for c in root.children if c.type == "MESH"]
    if len(meshes) != 2:
        # flatten: any mesh whose name startswith tripo under root hierarchy
        meshes = []
        def walk(o):
            if o.type == "MESH" and o.name.startswith("tripo_part"):
                meshes.append(o)
            for ch in o.children:
                walk(ch)
        walk(root)
    if len(meshes) < 2:
        raise RuntimeError(f"Need 2 meshes under Imp_FoldingDesk, found {len(meshes)} {[m.name for m in meshes]}")

    # unhide
    for m in meshes:
        m.hide_set(False)
        m.hide_viewport = False
        m.hide_render = False

    flap, cab, flap_info, cab_info = detect_flap_cabinet(meshes[:2])
    flap.name = "Imp_DeskFlap"
    cab.name = "Imp_DeskCabinet"

    # collection
    col = bpy.data.collections.get("Scene_HKDeskRoom") or bpy.context.scene.collection

    hinge = bpy.data.objects.new("Imp_DeskHinge", None)
    hinge.empty_display_type = "PLAIN_AXES"
    hinge.empty_display_size = 0.12
    col.objects.link(hinge)
    hinge.parent = root
    # set world location then fix parent inverse
    hinge.matrix_world = Matrix.Translation(hinge_location(flap_info, cab_info))

    # parent flap to hinge keeping world transform
    mw = flap.matrix_world.copy()
    flap.parent = hinge
    flap.matrix_world = mw

    # ensure cabinet parented to root
    if cab.parent != root:
        mw = cab.matrix_world.copy()
        cab.parent = root
        cab.matrix_world = mw

    # Determine fold axis: rotate so flap swings UP (toward +Z)
    # Local +X rotation: +Y -> +Z (right-hand). Use +90° on X if flap extends in +Y from hinge in local space.
    # Compute flap center relative to hinge in hinge local
    bpy.context.view_layer.update()
    hinge_inv = hinge.matrix_world.inverted()
    flap_center_local = hinge_inv @ world_bbox(flap)[3]
    print("flap center local", tuple(round(x, 4) for x in flap_center_local))

    # Choose axis: dominate horizontal extent of flap from hinge
    # If flap is mostly +Y local → rotate X; if +X local → rotate -Y
    use_x = abs(flap_center_local.y) >= abs(flap_center_local.x)
    open_eul = Euler((0, 0, 0))
    if use_x:
        # if flap in +Y, +90 X lifts up; if in -Y, -90 X lifts up
        sign = 1.0 if flap_center_local.y >= 0 else -1.0
        closed_eul = Euler((math.radians(90.0) * sign, 0, 0))
        axis_note = f"X*{sign}"
    else:
        sign = -1.0 if flap_center_local.x >= 0 else 1.0  # +X flap → -90 Y lifts toward +Z
        closed_eul = Euler((0, math.radians(90.0) * sign, 0))
        axis_note = f"Y*{sign}"
    print("fold axis", axis_note)

    clear_anim(hinge)
    hinge.rotation_mode = "XYZ"
    frames = [(1, open_eul), (40, closed_eul), (80, open_eul)]
    for fr, eul in frames:
        hinge.rotation_euler = eul
        hinge.keyframe_insert(data_path="rotation_euler", frame=fr)

    if hinge.animation_data and hinge.animation_data.action:
        hinge.animation_data.action.name = "DeskFold"
        # smooth keys if possible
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

    # Keep old placeholder flap hidden
    for n in ("DeskFlap", "DeskStayL", "DeskStayR"):
        o = bpy.data.objects.get(n)
        if o:
            o.hide_set(True)
            o.hide_viewport = True
            o.hide_render = True

    # Also point legacy DeskHingePivot to same behavior for Unity fallback (copy transform link via constraint optional)
    legacy = bpy.data.objects.get("DeskHingePivot")
    if legacy:
        # leave legacy alone; Unity will prefer Imp_DeskHinge later
        pass

    print("SETUP_OK", "flap=", flap.name, "cab=", cab.name, "hinge=", hinge.name)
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
