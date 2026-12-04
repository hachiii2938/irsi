import bpy, json, os
from mathutils import Vector

OUT_DIR = "/Users/carmenmak/My project/Assets/Models/Islands"
JSON_PATH = os.path.join(OUT_DIR, "island_layout.json")
os.makedirs(OUT_DIR, exist_ok=True)

scene = bpy.context.scene
dg = bpy.context.evaluated_depsgraph_get()

def coll(name):
    c = bpy.data.collections.get(name)
    return list(c.objects) if c else []

base = bpy.data.objects.get("main_island_base")
island2 = bpy.data.objects.get("island2")
island1 = bpy.data.objects.get("island1")
island3 = bpy.data.objects.get("island3")

main_objs = ([base] if base else []) + coll("RoundTailorIsland") + coll("RI_Decor")
i2_objs = ([island2] if island2 else []) + coll("Island2Diorama") + coll("I2_Decor")
distant_objs = [o for o in (island1, island3) if o]

print("MAIN_COUNT:", len(main_objs), "I2_COUNT:", len(i2_objs), "DISTANT_COUNT:", len(distant_objs))

def world_bbox(objs):
    mn = Vector((1e9, 1e9, 1e9)); mx = Vector((-1e9, -1e9, -1e9))
    for o in objs:
        if o.type != 'MESH':
            continue
        ev = o.evaluated_get(dg)
        m = ev.to_mesh()
        for v in m.vertices:
            w = ev.matrix_world @ v.co
            mn = Vector(map(min, mn, w)); mx = Vector(map(max, mx, w))
        ev.to_mesh_clear()
    return mn, mx

layout = {"objects": {}}
for name, group in (("MainIsland", main_objs), ("Island2Diorama", i2_objs), ("DistantIslands", distant_objs)):
    if not group:
        continue
    mn, mx = world_bbox(group)
    layout[name] = {"bbox_min": [round(v,3) for v in mn], "bbox_max": [round(v,3) for v in mx],
                    "center": [round(v,3) for v in ((mn+mx)/2)], "top_z": round(mx.z, 3)}

for o in scene.objects:
    n = o.name
    if n.startswith(("Portal_Cyan", "Portal_Pink", "Portal_Gold", "Portal_I2",
                     "TailorShop_Building", "Building_", "I2_Root", "RoundIsland_Base", "I2_Platform")):
        layout["objects"][n] = {"pos": [round(v,3) for v in o.matrix_world.translation]}

with open(JSON_PATH, "w") as f:
    json.dump(layout, f, indent=1)
print("JSON_WRITTEN")

def export(objs, path):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH', 'EMPTY'}, add_leaf_bones=False)
    print("EXPORTED", os.path.basename(path))

export(main_objs, os.path.join(OUT_DIR, "MainIsland.fbx"))
export(i2_objs, os.path.join(OUT_DIR, "Island2Diorama.fbx"))
if distant_objs:
    export(distant_objs, os.path.join(OUT_DIR, "DistantIslands.fbx"))
print("DONE")
