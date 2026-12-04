"""
Fill missing cyberpunk pieces into islands.blend:
- emission atlas on M_CyberAtlas
- Overview scene collection
- SkySphere on Demo root
"""
import json
import os
from pathlib import Path

import bpy
from mathutils import Quaternion, Vector

ROOT = Path(__file__).resolve().parent
OVERVIEW = ROOT / "overview_layout.json"
MISSING = ROOT / "demo_missing.json"
ATLAS_B = ROOT / "Assets/LeartesStudios/LowPolyCyberpunkCity/Built_in/Art/Textures/T_Atlas_B.png"
if not ATLAS_B.exists():
    ATLAS_B = ROOT / "Assets/LeartesStudios/LowPolyCyberpunkCity/HDRP/Art/Textures/T_Atlas_B.png"
ATLAS_E = ROOT / "Assets/LeartesStudios/LowPolyCyberpunkCity/Built_in/Art/Textures/T_Atlas_E.png"
if not ATLAS_E.exists():
    ATLAS_E = ROOT / "Assets/LeartesStudios/LowPolyCyberpunkCity/HDRP/Art/Textures/T_Atlas_E.png"
SKY_FBX = ROOT / "Assets/LeartesStudios/LowPolyCyberpunkCity/Built_in/Art/Meshes/SkySphere.fbx"
LOG = ROOT / "fill_missing.log"

OV_COL = "CyberpunkOverviewCity"
OV_ROOT = "CyberpunkOverview_Root"
TPL_COL = "_CyberpunkFBXTemplates"
DEMO_ROOT = "CyberpunkDemo_Root"
DEMO_COL = "CyberpunkDemoCity"


def log(msg):
    print(msg)
    with open(LOG, "a", encoding="utf-8") as f:
        f.write(str(msg) + "\n")


def unity_pos_to_blender(p):
    x, y, z = p
    return Vector((x, -z, y))


def unity_quat_to_blender(q):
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


def upgrade_emission_material():
    mat = bpy.data.materials.get("M_CyberAtlas")
    if mat is None:
        mat = bpy.data.materials.new("M_CyberAtlas")
    mat.use_nodes = True
    nt = mat.node_tree
    # Rebuild clean graph
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tex_b = nt.nodes.new("ShaderNodeTexImage")
    tex_e = nt.nodes.new("ShaderNodeTexImage")
    out.location = (400, 0)
    bsdf.location = (100, 0)
    tex_b.location = (-300, 100)
    tex_e.location = (-300, -200)
    tex_b.label = "Atlas_B"
    tex_e.label = "Atlas_E"

    if ATLAS_B.exists():
        img_b = bpy.data.images.load(str(ATLAS_B), check_existing=True)
        tex_b.image = img_b
        try:
            img_b.pack()
        except Exception:
            pass
    if ATLAS_E.exists():
        img_e = bpy.data.images.load(str(ATLAS_E), check_existing=True)
        tex_e.image = img_e
        try:
            img_e.pack()
        except Exception:
            pass

    nt.links.new(tex_b.outputs["Color"], bsdf.inputs["Base Color"])
    # Emission — Blender 4+/5 Principled uses Emission Color / Emission Strength
    em_color = None
    em_str = None
    for name in ("Emission Color", "Emission"):
        if name in bsdf.inputs:
            em_color = bsdf.inputs[name]
            break
    if "Emission Strength" in bsdf.inputs:
        em_str = bsdf.inputs["Emission Strength"]
    if em_color is not None:
        nt.links.new(tex_e.outputs["Color"], em_color)
    if em_str is not None:
        em_str.default_value = 3.5

    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def apply_material(obj, mat):
    if obj.type == "MESH":
        if obj.data.materials:
            for i in range(len(obj.data.materials)):
                obj.data.materials[i] = mat
        else:
            obj.data.materials.append(mat)
    for c in obj.children:
        apply_material(c, mat)


def import_fbx_template(fbx_path, template_col, cache):
    if fbx_path in cache:
        return cache[fbx_path]
    if not os.path.isfile(fbx_path):
        cache[fbx_path] = None
        return None
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(
        filepath=fbx_path,
        axis_forward="-Z",
        axis_up="Y",
        global_scale=1.0,
        use_image_search=False,
        ignore_leaf_bones=True,
    )
    new_objs = [o for o in bpy.data.objects if o not in before]
    if not new_objs:
        cache[fbx_path] = None
        return None
    roots = [o for o in new_objs if o.parent is None] or new_objs[:1]
    root = roots[0]
    if len(roots) > 1:
        empty = bpy.data.objects.new(Path(fbx_path).stem + "_TPL", None)
        template_col.objects.link(empty)
        for r in roots:
            r.parent = empty
        root = empty
    for o in new_objs:
        for c in list(o.users_collection):
            c.objects.unlink(o)
        if o.name not in template_col.objects:
            template_col.objects.link(o)
    if root.name not in template_col.objects:
        template_col.objects.link(root)
    root.hide_set(True)
    root.hide_render = True
    cache[fbx_path] = root
    return root


def duplicate_hierarchy(src, dest_col, name):
    def copy_obj(o, parent):
        new = o.copy()
        if o.data:
            new.data = o.data
        dest_col.objects.link(new)
        new.parent = parent
        new.matrix_parent_inverse = o.matrix_parent_inverse.copy()
        for ch in o.children:
            copy_obj(ch, new)
        return new

    new_root = copy_obj(src, None)
    new_root.name = name
    new_root.hide_set(False)
    new_root.hide_render = False
    for o in [new_root] + list(new_root.children_recursive):
        o.hide_set(False)
        o.hide_render = False
    return new_root


def unique_name(base):
    name = base
    n = 1
    while bpy.data.objects.get(name):
        name = f"{base}.{n:03d}"
        n += 1
    return name


def clear_overview():
    obj = bpy.data.objects.get(OV_ROOT)
    if obj:
        # remove children first
        for c in list(obj.children_recursive):
            bpy.data.objects.remove(c, do_unlink=True)
        bpy.data.objects.remove(obj, do_unlink=True)
    col = bpy.data.collections.get(OV_COL)
    if col:
        for o in list(col.objects):
            bpy.data.objects.remove(o, do_unlink=True)
        for child in list(col.children):
            for o in list(child.objects):
                bpy.data.objects.remove(o, do_unlink=True)
            bpy.data.collections.remove(child)
        bpy.data.collections.remove(col)


def place_instances(instances, root, dest_col, template_col, cache, mat):
    placed = 0
    failed = 0
    unique = sorted(set(i["fbx"] for i in instances))
    for fbx in unique:
        if fbx not in cache:
            try:
                import_fbx_template(fbx, template_col, cache)
            except Exception as e:
                log(f"IMPORT FAIL {fbx}: {e}")
                cache[fbx] = None
    for inst in instances:
        tpl = cache.get(inst["fbx"])
        if tpl is None:
            failed += 1
            continue
        name = unique_name(inst["name"] or Path(inst["fbx"]).stem)
        obj = duplicate_hierarchy(tpl, dest_col, name)
        obj.parent = root
        obj.location = unity_pos_to_blender(inst["position"])
        obj.rotation_mode = "QUATERNION"
        obj.rotation_quaternion = unity_quat_to_blender(inst["rotation"])
        obj.scale = Vector(inst["scale"])
        apply_material(obj, mat)
        placed += 1
    return placed, failed


def reapply_mat_under(root, mat):
    if root is None:
        return
    apply_material(root, mat)
    for c in root.children_recursive:
        apply_material(c, mat)


def main():
    if LOG.exists():
        LOG.unlink()
    log("=== fill missing start ===")

    mat = upgrade_emission_material()
    log("emission material updated")

    # Re-apply to existing demo city
    demo_root = bpy.data.objects.get(DEMO_ROOT)
    reapply_mat_under(demo_root, mat)
    log(f"reapplied mat to demo children={len(demo_root.children) if demo_root else 0}")

    demo_col = ensure_collection(DEMO_COL)
    template_col = ensure_collection(TPL_COL, parent=demo_col)
    template_col.hide_viewport = True
    template_col.hide_render = True

    # Build cache from existing template objects if any
    cache = {}
    # Map by trying to match stem in template collection
    for o in list(template_col.objects):
        if o.parent is None:
            # guess fbx path from name
            stem = o.name.replace("_TPL", "")
            for fbx in set():
                pass

    # Add demo missing (SkySphere)
    missing = json.loads(MISSING.read_text())["instances"]
    if demo_root is None:
        demo_root = bpy.data.objects.new(DEMO_ROOT, None)
        demo_col.objects.link(demo_root)
    placed_m, failed_m = place_instances(missing, demo_root, demo_col, template_col, cache, mat)
    log(f"demo missing placed={placed_m} failed={failed_m}")

    # Overview
    clear_overview()
    ov_col = ensure_collection(OV_COL)
    ov_root = bpy.data.objects.new(OV_ROOT, None)
    ov_col.objects.link(ov_root)

    overview = json.loads(OVERVIEW.read_text())["instances"]
    placed_o, failed_o = place_instances(overview, ov_root, ov_col, template_col, cache, mat)
    log(f"overview placed={placed_o} failed={failed_o}")

    # Place overview beside demo (further +X)
    if demo_root is not None:
        ov_root.location = demo_root.location + Vector((500.0, 0.0, 0.0))
    else:
        ov_root.location = Vector((500.0, 0.0, 0.05))
    log(f"overview root at {ov_root.location}")

    # If SkySphere still missing as object, force import under demo
    if not any("SkySphere" in o.name for o in demo_root.children):
        if SKY_FBX.exists():
            tpl = import_fbx_template(str(SKY_FBX), template_col, cache)
            if tpl:
                obj = duplicate_hierarchy(tpl, demo_col, unique_name("SkySphere"))
                obj.parent = demo_root
                obj.location = Vector((0, 0, 0))
                apply_material(obj, mat)
                log("forced SkySphere under demo")

    out_path = "/Users/carmenmak/Downloads/islands.blend"
    bpy.ops.wm.save_as_mainfile(filepath=out_path)
    # also sync work copy
    work = str(ROOT / "islands_work.blend")
    bpy.ops.wm.save_as_mainfile(filepath=work)
    log(f"saved {out_path}")
    log("=== fill missing done ===")


if __name__ == "__main__":
    try:
        main()
    except Exception as e:
        log(f"FATAL: {e}")
        raise
