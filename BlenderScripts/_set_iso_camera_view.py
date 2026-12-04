"""Ensure isometric half-open camera is active and view aligned."""
import bpy
import math
from mathutils import Vector, Euler

BLEND = "/Users/carmenmak/My project/BlenderScripts/HK_FoldingDesk_Room.blend"
OUT = "/Users/carmenmak/My project/BlenderScripts/_verify/iso_camera.png"


def ensure_iso_camera():
    root = bpy.data.objects.get("HKDeskRoom_Root")
    origin = root.matrix_world.translation if root else Vector((0, 0, 0))

    cam_data = bpy.data.cameras.get("HK_CamData") or bpy.data.cameras.new("HK_CamData")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 6.2

    cam = bpy.data.objects.get("HK_Cam")
    if cam is None:
        cam = bpy.data.objects.new("HK_Cam", cam_data)
        bpy.context.scene.collection.objects.link(cam)
    else:
        cam.data = cam_data

    dist = 8.0
    el = math.radians(35.264)
    target = origin + Vector((0.15, -0.15, 0.55))
    cam.location = target + Vector((
        dist * math.cos(el) * math.cos(math.radians(35)),
        dist * math.cos(el) * math.sin(math.radians(35)),
        dist * math.sin(el),
    ))
    cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()

    sc = bpy.context.scene
    sc.camera = cam
    sc.frame_set(1)

    # Align all 3D viewports to camera
    for area in bpy.context.screen.areas:
        if area.type != "VIEW_3D":
            continue
        for space in area.spaces:
            if space.type != "VIEW_3D":
                continue
            space.region_3d.view_perspective = "CAMERA"
            space.lock_camera = False

    # Quick still for chat
    for eng in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT", "CYCLES"):
        try:
            sc.render.engine = eng
            break
        except TypeError:
            continue
    sc.render.resolution_x = 1280
    sc.render.resolution_y = 720
    sc.render.filepath = OUT
    bpy.ops.render.render(write_still=True)
    bpy.ops.wm.save_mainfile()
    print("ISO_CAM_OK", cam.location, tuple(cam.rotation_euler), "ortho", cam_data.ortho_scale)


if __name__ == "__main__":
    ensure_iso_camera()
