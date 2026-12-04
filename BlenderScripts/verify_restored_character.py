import bpy

mesh = bpy.data.objects.get("character_3d_model")
rig = bpy.data.objects.get("rig")
arm = bpy.data.objects.get("Armature")

print("OBJECTS:", [o.name for o in bpy.data.objects])
print("MESH_MODS:", [(m.type, getattr(m, "object", None).name if getattr(m, "object", None) else None) for m in mesh.modifiers])
print("VGROUPS:", len(mesh.vertex_groups), "sample:", sorted(vg.name for vg in mesh.vertex_groups)[:8])
print("ACTIONS:", [a.name for a in bpy.data.actions])
print("RIG_ACTION:", rig.animation_data.action.name if rig and rig.animation_data and rig.animation_data.action else None)
print("ARM_ACTION:", arm.animation_data.action.name if arm and arm.animation_data and arm.animation_data.action else None)

dg = bpy.context.evaluated_depsgraph_get()

def mesh_dims():
    ev = mesh.evaluated_get(dg)
    vs = ev.to_mesh().vertices
    xs = [v.co.x for v in vs]; ys = [v.co.y for v in vs]; zs = [v.co.z for v in vs]
    ev.to_mesh_clear()
    return (round(max(xs)-min(xs),3), round(max(ys)-min(ys),3), round(max(zs)-min(zs),3))

bpy.context.scene.frame_set(1)
print("DIMS_FRAME1:", mesh_dims())
bpy.context.scene.frame_set(20)
print("DIMS_FRAME20:", mesh_dims())
bpy.context.scene.frame_set(1)
print("VERIFY_DONE")
