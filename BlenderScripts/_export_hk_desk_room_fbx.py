"""
Export saved HK_FoldingDesk_Room.blend → Unity FBX (no rebuild).
Keeps user door/transforms. Bakes DeskHingePivot fold anim if present / recreates keys.
"""
from __future__ import annotations

import bpy
import math
import os
import shutil

COL = "Scene_HKDeskRoom"
PROJECT = "/Users/carmenmak/My project"
OUT_MODELS = os.path.join(PROJECT, "Assets", "Models", "HKDeskRoom", "HK_FoldingDesk_Room.fbx")
OUT_RES = os.path.join(PROJECT, "Assets", "Resources", "HKDeskRoom", "HK_FoldingDesk_Room.fbx")
TEX_SRC = os.path.join(PROJECT, "BlenderScripts", "textures")
TEX_DST = os.path.join(PROJECT, "Assets", "Models", "HKDeskRoom", "Textures")


def ensure_desk_fold_anim():
    """Keep existing Imp_DeskHinge DeskFold if present. Do not move furniture."""
    hinge = bpy.data.objects.get("Imp_DeskHinge") or bpy.data.objects.get("DeskHingePivot")
    if hinge is None:
        print("WARN: no desk hinge — skip anim bake")
        return
    sc = bpy.context.scene
    sc.frame_set(1)
    # If Imp_DeskHinge already has keys, leave transforms/anim alone
    if hinge.name == "Imp_DeskHinge" and hinge.animation_data and hinge.animation_data.action:
        print("DeskFold already on Imp_DeskHinge — leave as-is")
        return
    hinge.rotation_mode = "XYZ"
    open_e = hinge.rotation_euler.copy()
    closed_e = open_e.copy()
    closed_e.x = open_e.x + math.radians(90.0)
    if hinge.animation_data:
        hinge.animation_data_clear()
    for fr, eul in ((1, open_e), (40, closed_e), (80, open_e)):
        hinge.rotation_euler = eul
        hinge.keyframe_insert(data_path="rotation_euler", frame=fr)
    if hinge.animation_data and hinge.animation_data.action:
        hinge.animation_data.action.name = "DeskFold"
    hinge.rotation_euler = open_e
    sc.frame_start = 1
    sc.frame_end = 80
    sc.frame_set(1)
    print("DeskFold keys OK on", hinge.name)


def select_collection(name):
    col = bpy.data.collections.get(name)
    if not col:
        raise RuntimeError(f"Collection {name} not found")
    bpy.ops.object.select_all(action="DESELECT")
    count = 0
    for o in col.objects:
        o.select_set(True)
        count += 1
    # also nested via parent outside col? select all descendants of root
    root = bpy.data.objects.get("HKDeskRoom_Root")
    if root:
        def walk(ob):
            ob.select_set(True)
            for c in ob.children:
                walk(c)
        walk(root)
    if col.objects:
        bpy.context.view_layer.objects.active = next(iter(col.objects))
    print("selected", count, "collection objs (+ hierarchy)")
    return col


def copy_textures():
    os.makedirs(TEX_DST, exist_ok=True)
    if not os.path.isdir(TEX_SRC):
        return
    for fn in os.listdir(TEX_SRC):
        if fn.lower().endswith((".png", ".jpg", ".jpeg")):
            shutil.copy2(os.path.join(TEX_SRC, fn), os.path.join(TEX_DST, fn))
    print("textures →", TEX_DST)


def export_fbx(path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    # pack images when possible so Unity gets embeds; also path COPY
    try:
        bpy.ops.file.pack_all()
    except Exception as e:
        print("pack_all:", e)
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        apply_scale_options="FBX_SCALE_ALL",
        object_types={"MESH", "EMPTY", "ARMATURE", "CAMERA", "LIGHT", "OTHER"},
        bake_anim=True,
        bake_anim_use_all_actions=False,
        bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True,
        add_leaf_bones=False,
        path_mode="COPY",
        embed_textures=True,
        axis_forward="-Z",
        axis_up="Y",
    )
    print("exported", path, "size", os.path.getsize(path) if os.path.isfile(path) else 0)


def main():
    ensure_desk_fold_anim()
    select_collection(COL)
    copy_textures()
    export_fbx(OUT_MODELS)
    # second copy for Resources
    os.makedirs(os.path.dirname(OUT_RES), exist_ok=True)
    shutil.copy2(OUT_MODELS, OUT_RES)
    print("EXPORT_OK", OUT_MODELS)


if __name__ == "__main__":
    main()
