import bpy
import os
from mathutils import Vector, Euler
import math

OUT = "/Users/carmenmak/My project/BlenderScripts/_verify"
os.makedirs(OUT, exist_ok=True)

# rebuild fresh
SCRIPT = "/Users/carmenmak/My project/BlenderScripts/HK_FoldingDesk_Room.py"
with open(SCRIPT, encoding="utf-8") as f:
    ns = {"__name__": "__not_main__", "__file__": SCRIPT}
    exec(compile(f.read(), SCRIPT, "exec"), ns)
root, hinge = ns["build"]()

scene = bpy.context.scene
scene.render.engine = "BLENDER_EEVEE"
if hasattr(scene, "eevee"):
    pass
scene.render.resolution_x = 1280
scene.render.resolution_y = 720
scene.render.image_settings.file_format = "PNG"
scene.render.filepath = os.path.join(OUT, "frame_")

# camera already set; render open / mid / closed
for frame, name in ((1, "open"), (40, "closed"), (20, "mid")):
    scene.frame_set(frame)
    scene.render.filepath = os.path.join(OUT, f"desk_{name}")
    bpy.ops.render.render(write_still=True)
    print("rendered", name)

# also save blend
bpy.ops.wm.save_as_mainfile(filepath="/Users/carmenmak/My project/BlenderScripts/HK_FoldingDesk_Room.blend")
print("VERIFY_OK")
