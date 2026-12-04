import bpy, os

OUT_FBX = "/Users/carmenmak/My project/Assets/Art/Characters/Player/PlayerCharacter.fbx"
os.makedirs(os.path.dirname(OUT_FBX), exist_ok=True)

mesh = bpy.data.objects.get("character_3d_model")
arm = bpy.data.objects.get("Armature")  # pure mixamorig skeleton
rig = bpy.data.objects.get("rig")
assert mesh and arm, "missing mesh or Armature"

# ---- CloudRig vertex group -> mixamorig bone ----
def mixamo_name(vg):
    side = None
    base = vg
    if vg.endswith(".l"):
        side, base = "Left", vg[:-2]
    elif vg.endswith(".r"):
        side, base = "Right", vg[:-2]
    elif vg.endswith(".x"):
        base = vg[:-2]

    CENTER = {
        "root": "mixamorig:Hips",
        "spine_01": "mixamorig:Spine",
        "spine_02": "mixamorig:Spine2",
        "neck": "mixamorig:Neck",
        "head": "mixamorig:Head",
    }
    if side is None:
        return CENTER.get(base)

    PART = {
        "shoulder": "Shoulder",
        "arm_stretch": "Arm",
        "c_arm_twist_offset": "Arm",
        "forearm_stretch": "ForeArm",
        "forearm_twist": "ForeArm",
        "hand": "Hand",
        "thigh_stretch": "UpLeg",
        "thigh_twist": "UpLeg",
        "leg_stretch": "Leg",
        "leg_twist": "Leg",
        "foot": "Foot",
        "toes_01": "ToeBase",
        "thumb1": "HandThumb1", "c_thumb2": "HandThumb2", "c_thumb3": "HandThumb3",
        "index1": "HandIndex1", "c_index1_base": "HandIndex1",
        "c_index2": "HandIndex2", "c_index3": "HandIndex3",
        "middle1": "HandMiddle1", "c_middle1_base": "HandMiddle1",
        "c_middle2": "HandMiddle2", "c_middle3": "HandMiddle3",
        "ring1": "HandRing1", "c_ring1_base": "HandRing1",
        "c_ring2": "HandRing2", "c_ring3": "HandRing3",
        "pinky1": "HandPinky1", "c_pinky1_base": "HandPinky1",
        "c_pinky2": "HandPinky2", "c_pinky3": "HandPinky3",
    }
    p = PART.get(base)
    return ("mixamorig:" + side + p) if p else None


def merge_into(mesh_obj, src_name, dst_name):
    """Rename src group to dst, or merge weights if dst exists."""
    src = mesh_obj.vertex_groups.get(src_name)
    if src is None:
        return
    if src_name == dst_name:
        return
    dst = mesh_obj.vertex_groups.get(dst_name)
    if dst is None:
        src.name = dst_name
        return
    si, di = src.index, dst.index
    for v in mesh_obj.data.vertices:
        sw = 0.0
        for g in v.groups:
            if g.group == si:
                sw = g.weight
                break
        if sw <= 0.0:
            continue
        try:
            dw = dst.weight(v.index)
        except RuntimeError:
            dw = 0.0
        dst.add([v.index], min(1.0, dw + sw), "REPLACE")
    mesh_obj.vertex_groups.remove(src)


unmapped = []
for vg in list(mesh.vertex_groups):
    target = mixamo_name(vg.name)
    if target is None:
        unmapped.append(vg.name)
        continue
    merge_into(mesh, vg.name, target)

print("UNMAPPED_GROUPS:", unmapped)
print("FINAL_GROUPS:", len(mesh.vertex_groups))

# ---- Re-bind mesh to the mixamorig Armature ----
for mod in mesh.modifiers:
    if mod.type == "ARMATURE":
        mod.object = arm
mesh.parent = arm
mesh.matrix_parent_inverse = arm.matrix_world.inverted()

# Rest pose for a clean static export
if arm.animation_data:
    arm.animation_data.action = None
for pb in arm.pose.bones:
    pb.matrix_basis.identity()

# Sanity: evaluated mesh height should stay ~1.6
dg = bpy.context.evaluated_depsgraph_get()
ev = mesh.evaluated_get(dg)
zs = [v.co.z for v in ev.to_mesh().vertices]
print("MESH_Z_RANGE:", round(min(zs), 3), round(max(zs), 3))
ev.to_mesh_clear()

# ---- Export mesh + mixamorig armature (static, no anim) ----
for o in (rig,):
    if o:
        o.select_set(False)
mesh.select_set(True)
arm.select_set(True)
bpy.context.view_layer.objects.active = arm

try:
    bpy.ops.export_scene.fbx(
        filepath=OUT_FBX,
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        add_leaf_bones=False,
        bake_anim=False,
    )
except TypeError as e:
    print("retry minimal:", e)
    bpy.ops.export_scene.fbx(filepath=OUT_FBX, use_selection=True)

print("EXPORTED", OUT_FBX)
bpy.ops.wm.save_mainfile()
print("SAVED blend")
