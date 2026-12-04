import bpy

OUT = "/Users/carmenmak/My project/Assets/Art/Characters/Player/PlayerCharacter.fbx"
WALK_ACTION = "mixamo.com.003_remap"  # the walk action on the CloudRig control rig

rig = bpy.data.objects["rig"]
mesh = bpy.data.objects["character_3d_model"]
act = bpy.data.actions[WALK_ACTION]

# assign walk + set frame range to the action
if not rig.animation_data:
    rig.animation_data_create()
rig.animation_data.action = act
f0, f1 = act.frame_range
scn = bpy.context.scene
scn.frame_start = int(f0)
scn.frame_end = int(f1)
print("WALK_RANGE:", scn.frame_start, scn.frame_end)

# sanity: mesh still follows rig at mid-stride (humanoid dims, no explosion)
scn.frame_set(scn.frame_start + (scn.frame_end - scn.frame_start) // 2)
dg = bpy.context.evaluated_depsgraph_get()
ev = mesh.evaluated_get(dg)
vs = ev.to_mesh().vertices
zs = [v.co.z for v in vs]
ev.to_mesh_clear()
print("MESH_Z:", round(min(zs), 2), round(max(zs), 2))

for o in bpy.context.scene.objects:
    o.select_set(False)
mesh.select_set(True)
rig.select_set(True)
bpy.context.view_layer.objects.active = rig

bpy.ops.export_scene.fbx(
    filepath=OUT,
    use_selection=True,
    object_types={"ARMATURE", "MESH"},
    add_leaf_bones=False,
    bake_anim=True,
    bake_anim_use_all_actions=False,
    bake_anim_simplify_factor=0.0,
)
print("EXPORTED", OUT)
