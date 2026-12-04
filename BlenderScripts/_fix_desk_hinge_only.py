"""
Fix Imp_DeskHinge pivot only.
Hard rules: do NOT move Imp_FoldingDesk / Imp_Chair (or their non-hinge children transforms).
No FBX reimport.
"""
from __future__ import annotations

import math
import os

import bpy
from mathutils import Euler, Matrix, Vector

OUT_OPEN = "/Users/carmenmak/My project/BlenderScripts/_verify/desk_fold_open.png"
OUT_CLOSED = "/Users/carmenmak/My project/BlenderScripts/_verify/desk_fold_closed.png"


def world_bbox(ob):
    mw = ob.matrix_world
    pts = [mw @ Vector(c) for c in ob.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return mn, mx, mx - mn, (mn + mx) * 0.5


def clear_anim(ob):
    if ob.animation_data:
        ob.animation_data_clear()


def mat_close(a: Matrix, b: Matrix, eps=1e-5) -> bool:
    for i in range(4):
        for j in range(4):
            if abs(a[i][j] - b[i][j]) > eps:
                return False
    return True


def setup():
    sc = bpy.context.scene
    sc.frame_set(1)
    bpy.context.view_layer.update()

    root = bpy.data.objects.get("Imp_FoldingDesk")
    chair = bpy.data.objects.get("Imp_Chair")
    flap = bpy.data.objects.get("Imp_DeskFlap")
    hinge = bpy.data.objects.get("Imp_DeskHinge")
    part1 = bpy.data.objects.get("Imp_DeskPart_1")

    if not root or not flap or not hinge:
        raise RuntimeError("Missing Imp_FoldingDesk / Imp_DeskFlap / Imp_DeskHinge")

    # Snapshot transforms that must not change
    root_mw_before = root.matrix_world.copy()
    chair_mw_before = chair.matrix_world.copy() if chair else None

    # Unparent flap keep world transform
    if flap.parent == hinge:
        mw = flap.matrix_world.copy()
        flap.parent = root
        flap.matrix_world = mw

    # Unparent any other hinge children back to root (keep transform)
    for ch in list(hinge.children):
        mw = ch.matrix_world.copy()
        ch.parent = root
        ch.matrix_world = mw

    clear_anim(hinge)
    hinge.rotation_euler = (0, 0, 0)
    bpy.context.view_layer.update()

    f_mn, f_mx, f_sz, f_c = world_bbox(flap)
    print("flap mn", tuple(round(x, 4) for x in f_mn), "mx", tuple(round(x, 4) for x in f_mx))

    # Hinge at cabinet MOUTH (Part_1 face toward user/free end of flap), top of flap.
    # Not the far wall-side edge of the board (that folds the lid behind the cubbies).
    if part1:
        p_mn, p_mx, p_sz, p_c = world_bbox(part1)
        print("part1 mn", tuple(round(x, 4) for x in p_mn), "mx", tuple(round(x, 4) for x in p_mx))
        # Free end of flap = Y edge farther from cabinet center
        free_y = f_mx.y if abs(f_mx.y - p_c.y) >= abs(f_mn.y - p_c.y) else f_mn.y
        # Cabinet face toward that free end
        hinge_y = p_mx.y if free_y >= p_c.y else p_mn.y
        # Keep hinge within flap Y span
        hinge_y = min(max(hinge_y, f_mn.y), f_mx.y)
        print("free_y", round(free_y, 4), "hinge_y", round(hinge_y, 4))
    else:
        hinge_y = f_mn.y

    hinge_loc = Vector(((f_mn.x + f_mx.x) * 0.5, hinge_y, f_mx.z))
    print("hinge_loc", tuple(round(x, 4) for x in hinge_loc))

    # Place hinge without touching root transform
    if hinge.parent != root:
        hinge.parent = root
    hinge.matrix_world = Matrix.Translation(hinge_loc)
    bpy.context.view_layer.update()

    # Parent ONLY flap
    mw = flap.matrix_world.copy()
    flap.parent = hinge
    flap.matrix_world = mw
    bpy.context.view_layer.update()

    if list(hinge.children) != [flap]:
        raise RuntimeError(f"Hinge children must be only flap, got {[c.name for c in hinge.children]}")

    hinge_inv = hinge.matrix_world.inverted()
    flap_local = hinge_inv @ world_bbox(flap)[3]
    print("flap center local", tuple(round(x, 4) for x in flap_local))

    # Fold about local X so free end lifts to +Z
    open_eul = Euler((0, 0, 0))
    if abs(flap_local.y) < 1e-4 and abs(flap_local.x) < 1e-4:
        raise RuntimeError("Flap center coincides with hinge; cannot pick axis")

    if abs(flap_local.y) >= abs(flap_local.x):
        sign = 1.0 if flap_local.y >= 0 else -1.0
        closed_eul = Euler((math.radians(90.0) * sign, 0, 0))
        print("fold axis X*", sign)
    else:
        # Unexpected for this desk orientation; still lift toward +Z
        sign = -1.0 if flap_local.x >= 0 else 1.0
        closed_eul = Euler((0, math.radians(90.0) * sign, 0))
        print("fold axis Y*", sign)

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

    sc.frame_start = 1
    sc.frame_end = 80
    sc.frame_set(1)
    hinge.rotation_euler = open_eul
    bpy.context.view_layer.update()

    # Assert only flap moves 1 -> 40
    def centers():
        out = {}
        for o in [flap] + [c for c in root.children if c.type == "MESH"]:
            out[o.name] = world_bbox(o)[3].copy()
        return out

    c1 = centers()
    sc.frame_set(40)
    bpy.context.view_layer.update()
    c40 = centers()
    moved = []
    for name, p1 in c1.items():
        d = (c40[name] - p1).length
        if d > 0.01:
            moved.append((name, round(d, 4)))
    print("moved 1->40", moved)
    if len(moved) != 1 or moved[0][0] != "Imp_DeskFlap":
        raise RuntimeError(f"Expected only Imp_DeskFlap to move, got {moved}")

    # Assert desk/chair roots unchanged
    if not mat_close(root.matrix_world, root_mw_before):
        raise RuntimeError("Imp_FoldingDesk matrix_world changed — abort")
    if chair and chair_mw_before is not None and not mat_close(chair.matrix_world, chair_mw_before):
        raise RuntimeError("Imp_Chair matrix_world changed — abort")

    print(
        "SETUP_OK hinge",
        tuple(round(x, 4) for x in hinge.matrix_world.translation),
        "desk",
        tuple(round(x, 4) for x in root.matrix_world.translation),
        "chair",
        tuple(round(x, 4) for x in chair.matrix_world.translation) if chair else None,
    )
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
