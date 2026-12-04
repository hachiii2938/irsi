"""
Import Leartes HDRPDemo cyberpunk city layout into islands.blend.
Run: Blender --background islands_work.blend --python this_script.py
"""
import json
import os
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Quaternion, Vector

ROOT = Path(__file__).resolve().parent
LAYOUT = ROOT / "demo_layout.json"
ATLAS = ROOT / "Assets/LeartesStudios/LowPolyCyberpunkCity/HDRP/Art/Textures/T_Atlas_B.png"
OUT_BLEND = ROOT / "islands_work.blend"
LOG = ROOT / "import_demo.log"

COLLECTION_NAME = "CyberpunkDemoCity"
ROOT_NAME = "CyberpunkDemo_Root"
TEMPLATE_COL = "_CyberpunkFBXTemplates"


def log(msg):
    line = str(msg)
    print(line)
    with open(LOG, "a", encoding="utf-8") as f:
        f.write(line + "\n")


def unity_pos_to_blender(p):
    x, y, z = p
    return Vector((x, -z, y))


def unity_quat_to_blender(q):
    # Unity xyzw -> Blender xyzw after Y-up to Z-up
    x, y, z, w = q
    return Quaternion((w, x, -z, y))


def ensure_collection(name, parent=None):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        if parent is None:
            bpy.context.scene.collection.children.link(col)
        else:
            parent.children.link(col)
    return col


def clear_old():
    # Remove previous import if re-run
    for name in (ROOT_NAME,):
        obj = bpy.data.objects.get(name)
        if obj:
            bpy.data.objects.remove(obj, do_unlink=True)
    for cname in (COLLECTION_NAME, TEMPLATE_COL):
        col = bpy.data.collections.get(cname)
        if col:
            for obj in list(col.objects):
                bpy.data.objects.remove(obj, do_unlink=True)
            # unlink nested
            for child in list(col.children):
                for obj in list(child.objects):
                    bpy.data.objects.remove(obj, do_unlink=True)
                bpy.data.collections.remove(child)
            bpy.data.collections.remove(col)


def make_atlas_material():
    mat = bpy.data.materials.get("M_CyberAtlas")
    if mat is None:
        mat = bpy.data.materials.new("M_CyberAtlas")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tex = nt.nodes.new("ShaderNodeTexImage")
    out.location = (300, 0)
    bsdf.location = (0, 0)
    tex.location = (-300, 0)
    if ATLAS.exists():
        img = bpy.data.images.load(str(ATLAS), check_existing=True)
        tex.image = img
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def apply_material(obj, mat):
    if obj.type != "MESH":
        for c in obj.children_recursive:
            if c.type == "MESH":
                apply_material(c, mat)
        return
    if obj.data.materials:
        for i in range(len(obj.data.materials)):
            obj.data.materials[i] = mat
    else:
        obj.data.materials.append(mat)


def import_fbx_template(fbx_path, template_col, cache):
    if fbx_path in cache:
        return cache[fbx_path]
    before = set(bpy.data.objects)
    # Keep Unity axis in file; we convert transforms ourselves and meshes
    # come in with Blender's default FBX conversion which matches typical Unity exports.
    bpy.ops.import_scene.fbx(
        filepath=fbx_path,
        axis_forward="-Z",
        axis_up="Y",
        global_scale=1.0,
        use_image_search=False,
        ignore_leaf_bones=True,
        automatic_bone_orientation=False,
    )
    new_objs = [o for o in bpy.data.objects if o not in before]
    if not new_objs:
        cache[fbx_path] = None
        return None

    # Prefer a root empty / armature / first object without parent among new
    roots = [o for o in new_objs if o.parent is None]
    if not roots:
        roots = new_objs[:1]
    root = roots[0]
    # If multiple roots, parent them under a new empty template
    if len(roots) > 1:
        empty = bpy.data.objects.new(Path(fbx_path).stem + "_TPL", None)
        template_col.objects.link(empty)
        for r in roots:
            r.parent = empty
        root = empty

    # Move all new objects into template collection (hidden)
    for o in new_objs:
        for c in list(o.users_collection):
            c.objects.unlink(o)
        if o.name not in template_col.objects:
            template_col.objects.link(o)
    if root.name not in template_col.objects:
        template_col.objects.link(root)

    # Hide templates
    root.hide_set(True)
    root.hide_render = True
    cache[fbx_path] = root
    return root


def duplicate_hierarchy(src, dest_col, name):
    """Deep copy object hierarchy; returns new root."""
    mapping = {}

    def copy_obj(o, parent):
        new = o.copy()
        if o.data:
            new.data = o.data  # share mesh data (instancing) for memory
        dest_col.objects.link(new)
        new.parent = parent
        new.matrix_parent_inverse = o.matrix_parent_inverse.copy()
        mapping[o] = new
        for ch in o.children:
            copy_obj(ch, new)
        return new

    new_root = copy_obj(src, None)
    new_root.name = name
    new_root.hide_set(False)
    new_root.hide_render = False
    for o in mapping.values():
        o.hide_set(False)
        o.hide_render = False
    return new_root


def existing_islands_bounds():
    """Rough bounds of non-cyberpunk mesh content for placement offset."""
    mins = Vector((1e9, 1e9, 1e9))
    maxs = Vector((-1e9, -1e9, -1e9))
    found = False
    for obj in bpy.data.objects:
        if obj.type != "MESH":
            continue
        if obj.name.startswith("Cyberpunk") or obj.hide_get():
            continue
        for corner in obj.bound_box:
            w = obj.matrix_world @ Vector(corner)
            mins.x = min(mins.x, w.x)
            mins.y = min(mins.y, w.y)
            mins.z = min(mins.z, w.z)
            maxs.x = max(maxs.x, w.x)
            maxs.y = max(maxs.y, w.y)
            maxs.z = max(maxs.z, w.z)
            found = True
    if not found:
        return None
    return mins, maxs


def main():
    if LOG.exists():
        LOG.unlink()
    log("=== Cyberpunk demo import start ===")
    data = json.loads(LAYOUT.read_text())
    instances = data["instances"]
    log(f"layout instances: {len(instances)}")

    clear_old()
    city_col = ensure_collection(COLLECTION_NAME)
    template_col = ensure_collection(TEMPLATE_COL, parent=city_col)
    template_col.hide_viewport = True
    template_col.hide_render = True

    root = bpy.data.objects.new(ROOT_NAME, None)
    city_col.objects.link(root)

    mat = make_atlas_material()
    cache = {}
    placed = 0
    failed = 0

    unique_fbx = sorted(set(i["fbx"] for i in instances))
    log(f"unique fbx to import: {len(unique_fbx)}")
    for i, fbx in enumerate(unique_fbx):
        if not os.path.isfile(fbx):
            log(f"MISSING {fbx}")
            cache[fbx] = None
            continue
        try:
            import_fbx_template(fbx, template_col, cache)
        except Exception as e:
            log(f"IMPORT FAIL {fbx}: {e}")
            cache[fbx] = None
        if (i + 1) % 20 == 0:
            log(f"imported templates {i+1}/{len(unique_fbx)}")

    log("placing instances...")
    for idx, inst in enumerate(instances):
        tpl = cache.get(inst["fbx"])
        if tpl is None:
            failed += 1
            continue
        name = inst["name"] or Path(inst["fbx"]).stem
        # unique name
        base = name
        n = 1
        while bpy.data.objects.get(name):
            name = f"{base}.{n:03d}"
            n += 1
        obj = duplicate_hierarchy(tpl, city_col, name)
        obj.parent = root
        # Use Unity transforms converted into Blender space as local under root.
        # FBX imported with axis_forward=-Z axis_up=Y keeps Unity mesh orientation,
        # so Unity local TRS maps cleanly after Y-up→Z-up conversion on the values.
        obj.location = unity_pos_to_blender(inst["position"])
        obj.rotation_mode = "QUATERNION"
        obj.rotation_quaternion = unity_quat_to_blender(inst["rotation"])
        obj.scale = Vector(inst["scale"])
        apply_material(obj, mat)
        placed += 1
        if (idx + 1) % 500 == 0:
            log(f"placed {idx+1}/{len(instances)}")

    # Offset city beside existing islands
    bounds = existing_islands_bounds()
    if bounds:
        mins, maxs = bounds
        island_center = (mins + maxs) * 0.5
        island_size = maxs - mins
        # Place city to the +X side of islands with a gap
        # First compute city local bounds under root
        bpy.context.view_layer.update()
        # Rough: move root so city sits beside island
        offset_x = maxs.x + max(island_size.x * 0.2, 50.0)
        root.location = Vector((offset_x, island_center.y, mins.z + 0.05))
        log(f"island bounds {mins} .. {maxs}")
        log(f"root placed at {root.location}")
    else:
        root.location = Vector((0, 0, 0.05))
        log("no island meshes found; root at origin")

    bpy.ops.wm.save_as_mainfile(filepath=str(OUT_BLEND))
    log(f"saved {OUT_BLEND}")
    log(f"done placed={placed} failed={failed}")


if __name__ == "__main__":
    try:
        main()
    except Exception as e:
        log(f"FATAL: {e}")
        raise
