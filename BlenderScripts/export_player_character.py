import bpy, os, shutil

SRC_BLEND = "/Users/carmenmak/My project/Assets/Art/Characters/character_3d_model_rig.blend"
TEX_SRC = "/Users/carmenmak/My project/Assets/Art/Characters/character_3d_model_updated"
OUT_DIR = "/Users/carmenmak/My project/Assets/Art/Characters/Player"
OUT_FBX = OUT_DIR + "/PlayerCharacter.fbx"

os.makedirs(OUT_DIR, exist_ok=True)
os.makedirs(OUT_DIR + "/Textures", exist_ok=True)

# 1. Pack textures into the blend so it becomes self-contained, then save.
bpy.ops.file.pack_all()
bpy.ops.wm.save_mainfile()
print("PACKED + SAVED blend")

# 2. Copy texture files for Unity material wiring (folder gets deleted later).
for f in os.listdir(TEX_SRC):
    if f.startswith("character_3d_model_") and f.rsplit(".", 1)[-1].lower() in ("jpg", "jpeg", "png"):
        shutil.copy2(os.path.join(TEX_SRC, f), OUT_DIR + "/Textures/" + f)
print("TEXTURES COPIED:", os.listdir(OUT_DIR + "/Textures"))

rig = bpy.data.objects.get("rig")
arm = bpy.data.objects.get("Armature")
mesh = bpy.data.objects.get("character_3d_model")
print("rig:", bool(rig), "armature:", bool(arm), "mesh:", bool(mesh))


def foot_bone_name(obj):
    for n in ("foot.l", "foot.L", "mixamorig:LeftFoot", "DEF-foot.l"):
        if obj.pose.bones.get(n):
            return n
    for b in obj.pose.bones:
        if "foot" in b.name.lower():
            return b.name
    return None


# 3. Score every action on both armatures: walk-in-place = big foot path, tiny net move.
results = {}
for act in bpy.data.actions:
    for obj in (rig, arm):
        if obj is None:
            continue
        fb = foot_bone_name(obj)
        if not fb:
            continue
        try:
            if obj.animation_data is None:
                obj.animation_data_create()
            obj.animation_data.action = act
            f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
            zs = []
            for f in range(f0, f1 + 1):
                bpy.context.scene.frame_set(f)
                pb = obj.pose.bones[fb]
                zs.append((obj.matrix_world @ pb.head).copy())
            path = sum((zs[i + 1] - zs[i]).length for i in range(len(zs) - 1))
            net = (zs[-1] - zs[0]).length
            results.setdefault(act.name, {})[obj.name] = (round(path, 3), round(net, 3))
        except Exception as e:
            print("action eval failed:", act.name, obj.name, e)

for an, d in results.items():
    print("ACTION", an, d)

best_act, best_score, best_obj = None, -1.0, None
for an, d in results.items():
    for obj_name, (path, net) in d.items():
        score = path / (net + 0.05)
        if score > best_score and path > 0.3:
            best_score, best_act, best_obj = score, an, obj_name
print("WALK_PICK:", best_act, "on", best_obj, "score", round(best_score, 1))

# 4. Bake chosen action on the rig (mesh is bound to rig) and export FBX.
walk = bpy.data.actions.get(best_act) if best_act else None
export_obj = rig if (rig is not None and (best_obj == "rig" or arm is None)) else arm
if export_obj is None:
    raise RuntimeError("no armature to export")

if walk is not None:
    export_obj.animation_data.action = walk
    bpy.context.scene.frame_start = int(walk.frame_range[0])
    bpy.context.scene.frame_end = int(walk.frame_range[1])

bpy.ops.object.select_all(action="DESELECT")
mesh.select_set(True)
export_obj.select_set(True)
bpy.context.view_layer.objects.active = export_obj

kwargs = dict(
    filepath=OUT_FBX,
    use_selection=True,
    object_types={"ARMATURE", "MESH"},
    add_leaf_bones=False,
    bake_anim=True,
    bake_anim_use_all_actions=False,
    bake_anim_force_startend_keying=True,
)
try:
    bpy.ops.export_scene.fbx(**kwargs)
except TypeError as e:
    print("full-args export failed, retrying minimal:", e)
    bpy.ops.export_scene.fbx(filepath=OUT_FBX, use_selection=True)

print("EXPORTED", OUT_FBX, "armature:", export_obj.name, "action:", walk.name if walk else None)
