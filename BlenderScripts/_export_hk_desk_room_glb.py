"""
Export HK_FoldingDesk_Room.blend → glTF binary (.glb) for Unity.
Does NOT modify any object transforms — selection export only.
"""
from __future__ import annotations

import bpy
import os
import shutil

COL = "Scene_HKDeskRoom"
PROJECT = "/Users/carmenmak/My project"
OUT_GLB = os.path.join(PROJECT, "Assets", "Models", "HKDeskRoom", "HK_FoldingDesk_Room.glb")
TEX_SRC = os.path.join(PROJECT, "BlenderScripts", "textures")
TEX_DST = os.path.join(PROJECT, "Assets", "Models", "HKDeskRoom", "Textures")


def select_room():
    col = bpy.data.collections.get(COL)
    if not col:
        raise RuntimeError(f"Collection {COL} not found")
    bpy.ops.object.select_all(action="DESELECT")
    root = bpy.data.objects.get("HKDeskRoom_Root")

    def walk(ob):
        ob.select_set(True)
        for c in ob.children:
            walk(c)

    if root:
        walk(root)
    for o in col.objects:
        o.select_set(True)
    # Ensure camera included
    cam = bpy.data.objects.get("HK_Cam")
    if cam:
        cam.select_set(True)
    if col.objects:
        bpy.context.view_layer.objects.active = next(iter(col.objects))
    print("selected", sum(1 for o in bpy.data.objects if o.select_get()))


def copy_textures():
    os.makedirs(TEX_DST, exist_ok=True)
    if not os.path.isdir(TEX_SRC):
        return
    for fn in os.listdir(TEX_SRC):
        if fn.lower().endswith((".png", ".jpg", ".jpeg")):
            shutil.copy2(os.path.join(TEX_SRC, fn), os.path.join(TEX_DST, fn))
    print("textures →", TEX_DST)


def main():
    # Do not move anything; open pose frame 1 only for consistency
    sc = bpy.context.scene
    sc.frame_set(1)
    select_room()
    copy_textures()
    os.makedirs(os.path.dirname(OUT_GLB), exist_ok=True)
    try:
        bpy.ops.file.pack_all()
    except Exception as e:
        print("pack_all:", e)

    bpy.ops.export_scene.gltf(
        filepath=OUT_GLB,
        export_format="GLB",
        use_selection=True,
        export_apply=False,
        export_texcoords=True,
        export_normals=True,
        export_materials="EXPORT",
        export_cameras=True,
        export_lights=True,
        export_animations=True,
        export_yup=True,
    )
    print("EXPORT_OK", OUT_GLB, "size", os.path.getsize(OUT_GLB) if os.path.isfile(OUT_GLB) else 0)


if __name__ == "__main__":
    main()
