"""Launch helper: enable MCP for Blender, build room, start server."""
import bpy
import addon_utils
import os

SCRIPT = "/Users/carmenmak/My project/BlenderScripts/HK_FoldingDesk_Room.py"
BLEND = "/Users/carmenmak/My project/BlenderScripts/HK_FoldingDesk_Room.blend"


def enable_mcp():
    for mod in ("blender_mcp", "addon"):
        try:
            addon_utils.enable(mod, default_set=True, persistent=True)
            print("enabled", mod)
        except Exception as e:
            print("enable fail", mod, e)


def start_mcp():
    enable_mcp()
    sc = bpy.context.scene
    try:
        sc.blendermcp_auto_start_server = True
    except Exception as e:
        print("auto_start prop:", e)
    try:
        if getattr(sc, "blendermcp_server_running", False):
            print("MCP already running")
            return True
        bpy.ops.blendermcp.start_server()
        print("MCP started")
        return True
    except Exception as e:
        print("MCP start error:", e)
        return False


def run_build():
    with open(SCRIPT, "r", encoding="utf-8") as f:
        code = f.read()
    ns = {"__name__": "__not_main__", "__file__": SCRIPT}
    exec(compile(code, SCRIPT, "exec"), ns)
    ns["build"]()
    try:
        os.makedirs(os.path.dirname(BLEND), exist_ok=True)
        bpy.ops.wm.save_as_mainfile(filepath=BLEND)
        print("Saved", BLEND)
    except Exception as e:
        print("save error", e)


if __name__ == "__main__":
    ok = start_mcp()
    run_build()
    # ensure server after scene props exist
    if not getattr(bpy.context.scene, "blendermcp_server_running", False):
        start_mcp()
    print("LAUNCH_OK mcp=", getattr(bpy.context.scene, "blendermcp_server_running", None))
