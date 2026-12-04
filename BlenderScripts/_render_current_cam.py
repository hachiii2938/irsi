"""Render current saved scene camera to a new reference still (no rebuild)."""
import bpy
import os

OUT = "/Users/carmenmak/My project/BlenderScripts/_verify/iso_camera_current.png"
os.makedirs(os.path.dirname(OUT), exist_ok=True)

sc = bpy.context.scene
cam = sc.camera or bpy.data.objects.get("HK_Cam")
if cam is None:
    # fallback: first camera object
    for o in bpy.data.objects:
        if o.type == "CAMERA":
            cam = o
            break
if cam is None:
    raise RuntimeError("No camera found in saved blend")
sc.camera = cam

for eng in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT", "CYCLES"):
    try:
        sc.render.engine = eng
        break
    except TypeError:
        continue

sc.render.resolution_x = 1600
sc.render.resolution_y = 900
sc.render.image_settings.file_format = "PNG"
sc.render.filepath = OUT
bpy.ops.render.render(write_still=True)
print("RENDER_OK", OUT, "cam=", cam.name, "loc=", tuple(cam.location), "frame=", sc.frame_current)
