import bpy, os

TEXDIR = "/Users/carmenmak/My project/Assets/Art/Characters/Player/Textures"

for img in bpy.data.images:
    if img.packed_file is not None:
        print("ALREADY_PACKED:", img.name)
        continue
    # point missing files at the Player/Textures copies by basename
    base = os.path.basename(img.filepath) if img.filepath else img.name
    cand = os.path.join(TEXDIR, base)
    if not os.path.exists(img.filepath) and os.path.exists(cand):
        img.filepath = cand
        img.reload()
    try:
        img.pack()
        print("PACKED:", img.name)
    except Exception as e:
        print("PACK_FAIL:", img.name, e)

bpy.ops.wm.save_mainfile()
print("SAVED")
