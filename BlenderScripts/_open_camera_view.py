"""Open blend and force all 3D views into Camera perspective."""
import bpy


def set_camera_view():
    sc = bpy.context.scene
    cam = sc.camera or bpy.data.objects.get("HK_Cam")
    if cam is None:
        for o in bpy.data.objects:
            if o.type == "CAMERA":
                cam = o
                break
    if cam is None:
        print("NO_CAMERA")
        return
    sc.camera = cam

    # Select camera so Outliner/properties show it
    try:
        bpy.ops.object.select_all(action="DESELECT")
        cam.select_set(True)
        bpy.context.view_layer.objects.active = cam
    except Exception as e:
        print("select cam:", e)

    viewed = 0
    for window in bpy.context.window_manager.windows:
        screen = window.screen
        for area in screen.areas:
            if area.type != "VIEW_3D":
                continue
            space = area.spaces.active
            if space.type != "VIEW_3D":
                continue
            space.region_3d.view_perspective = "CAMERA"
            # Keep unlocked so user can still orbit if needed; lock optional:
            space.lock_camera = False
            viewed += 1
            # Tag redraw
            area.tag_redraw()
    print("CAMERA_VIEW_OK", cam.name, "views=", viewed, "loc=", tuple(cam.location))


# Run after UI is ready
def _deferred():
    set_camera_view()
    return None


if __name__ == "__main__":
    # Immediate + short defer for window init
    set_camera_view()
    try:
        bpy.app.timers.register(_deferred, first_interval=0.5)
    except Exception as e:
        print("timer:", e)
