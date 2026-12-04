"""
復古汽水箱 + CRT 電視（參考圖風格；標示為中性條紋／無商標字樣）
- 紅色格狀箱、內嵌瓶身＋紅瓶蓋、CRT 圓角機身、黑前面板、隆起螢幕、右側雙旋鈕、頂部天線、左下小按鈕
- 第四箱上可選留聲機喇叭
集合：Props_RetroSoda ；執行後會嘗試匯出到 Unity Assets/Models + Resources
"""

from __future__ import annotations

import bpy
import math
import os
from mathutils import Vector

COL = "Props_RetroSoda"


def ensure_collection(name: str):
    col = bpy.data.collections.get(name)
    if col:
        for o in list(col.objects):
            bpy.data.objects.remove(o, do_unlink=True)
    else:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)

    layer = bpy.context.view_layer.layer_collection
    stack = [layer]
    while stack:
        lc = stack.pop()
        if lc.collection == col:
            bpy.context.view_layer.active_layer_collection = lc
            return col
        stack.extend(lc.children)
    return col


def mat_color(name: str, rgb, rough=0.45, metal=0.0, alpha=1.0):
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*rgb, alpha)
        bsdf.inputs["Roughness"].default_value = rough
        if "Metallic" in bsdf.inputs:
            bsdf.inputs["Metallic"].default_value = metal
        if alpha < 0.999 and "Alpha" in bsdf.inputs:
            bsdf.inputs["Alpha"].default_value = alpha
    if alpha < 0.999:
        m.blend_method = "BLEND"
    return m


def mat_emission_screen(name: str, color, strength: float):
    """CRT 螢幕發光（可再在 Unity 用 Shader 加雪花）。"""
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    em = nt.nodes.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = (*color, 1)
    em.inputs["Strength"].default_value = strength
    nt.links.new(em.outputs["Emission"], out.inputs["Surface"])
    return m


def link(col, ob):
    try:
        if ob.name not in col.objects:
            col.objects.link(ob)
    except RuntimeError:
        pass
    master = bpy.context.scene.collection
    try:
        if ob.name in master.objects:
            master.objects.unlink(ob)
    except RuntimeError:
        pass


def build_crate(idx: int, mat_red, mat_white, mat_lbl, mat_glass, mat_cap, col):
    """紅色塑膠箱：前後格狀直條 + 側向支撐 + 白色側標帶 + 6 瓶"""
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 0))
    ob = bpy.context.active_object
    ob.name = f"Prop_CokeCrate_{idx:02d}"
    ob.scale = (0.53, 0.74, 0.31)
    bpy.ops.object.transform_apply(scale=True)
    mod = ob.modifiers.new("Bevel", "BEVEL")
    mod.width = 0.016
    mod.segments = 2
    mod.limit_method = "ANGLE"
    mod.angle_limit = math.radians(50)
    bpy.ops.object.modifier_apply(modifier="Bevel")

    me = ob.data
    me.materials.append(mat_red)
    me.materials.append(mat_white)
    me.materials.append(mat_lbl)
    for p in me.polygons:
        n = p.normal
        if abs(n.z) > 0.85:
            p.material_index = 0
        elif abs(n.x) > 0.7:
            p.material_index = 2
        else:
            p.material_index = 0

    def add_bar(x, y, z, sx, sy, sz):
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(x, y, z))
        b = bpy.context.active_object
        b.scale = (sx, sy, sz)
        bpy.ops.object.transform_apply(scale=True)
        b.parent = ob
        b.data.materials.append(mat_red)
        link(col, b)
        return b

    # 前後：3 直欄（參考圖直向格）
    for side, yo in ((1, 0.18), (-1, -0.18)):
        for i in range(3):
            u = (i - 1) * 0.14
            add_bar(u, yo * 0.96, 0.06, 0.042, 0.025, 0.12)

    # 左右窄邊條
    for side, xo in ((1, 0.24), (-1, -0.24)):
        add_bar(xo * 0.96, 0, 0.06, 0.022, 0.32, 0.1)

    def add_bottle_parts(cx, cz, bi):
        bpy.ops.mesh.primitive_cylinder_add(
            vertices=12, radius=0.024, depth=0.072, location=(cx, 0, cz)
        )
        bottle_obj = bpy.context.active_object
        bottle_obj.name = f"{ob.name}_Bottle_{bi:02d}"
        bpy.ops.object.transform_apply(scale=True)
        bottle_obj.parent = ob
        bottle_obj.data.materials.append(mat_glass)
        bpy.ops.mesh.primitive_cylinder_add(
            vertices=10, radius=0.016, depth=0.018, location=(cx, 0, cz + 0.045)
        )
        cap = bpy.context.active_object
        cap.name = f"{ob.name}_Cap_{bi:02d}"
        cap.parent = ob
        cap.data.materials.append(mat_cap)
        link(col, cap)
        link(col, bottle_obj)

    bi = 0
    for ci in range(3):
        for ri in range(2):
            add_bottle_parts(
                (ci - 1) * 0.125,
                (ri - 0.5) * 0.095 + 0.03,
                bi,
            )
            bi += 1

    link(col, ob)
    return ob


def build_tv(mat_body, mat_panel, mat_bezel, mat_screen, mat_chrome, col):
    root = bpy.data.objects.new("Prop_RetroTV", None)
    root.empty_display_type = "PLAIN_AXES"
    root.empty_display_size = 0.2
    link(col, root)

    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 0))
    body = bpy.context.active_object
    body.name = "Prop_RetroTV_Body"
    body.parent = root
    body.location = (0, 0, 0.175)
    body.scale = (0.5, 0.33, 0.36)
    bpy.ops.object.transform_apply(scale=True)
    s = body.modifiers.new("Subsurf", "SUBSURF")
    s.levels = 2
    c = body.modifiers.new("Cast", "CAST")
    c.factor = 0.26
    c.cast_type = "SPHERE"
    bpy.context.view_layer.objects.active = body
    bpy.ops.object.modifier_apply(modifier="Subsurf")
    bpy.ops.object.modifier_apply(modifier="Cast")
    body.data.materials.append(mat_body)
    for p in body.data.polygons:
        p.material_index = 0

    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 0))
    panel = bpy.context.active_object
    panel.name = "Prop_RetroTV_FrontPanel"
    panel.parent = body
    panel.location = (0, 0.165, 0.012)
    panel.rotation_euler = (math.radians(90), 0, 0)
    panel.scale = (0.44, 0.016, 0.34)
    panel.data.materials.append(mat_panel)
    link(col, panel)

    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3, radius=0.5, location=(0, 0, 0))
    scr = bpy.context.active_object
    scr.name = "Prop_RetroTV_Screen"
    scr.parent = body
    scr.location = (0, 0.152, 0.02)
    scr.rotation_euler = (math.radians(82), 0, 0)
    scr.scale = (0.42, 0.12, 0.3)
    scr.data.materials.append(mat_screen)
    link(col, scr)

    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 0))
    bez = bpy.context.active_object
    bez.name = "Prop_RetroTV_Bezel"
    bez.parent = body
    bez.location = (0, 0.149, 0.02)
    bez.rotation_euler = (math.radians(90), 0, 0)
    bez.scale = (0.45, 0.01, 0.35)
    bez.data.materials.append(mat_bezel)
    link(col, bez)

    for i, ky in enumerate((-0.1, 0.09)):
        bpy.ops.mesh.primitive_cylinder_add(
            vertices=28, radius=0.038, depth=0.022, location=(0, 0, 0)
        )
        kn = bpy.context.active_object
        kn.name = f"Prop_RetroTV_Knob_{i}"
        kn.parent = body
        kn.location = (0.15, 0.179, ky)
        kn.rotation_euler = (0, math.radians(90), 0)
        kn.data.materials.append(mat_chrome)
        link(col, kn)

    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 0))
    pwr = bpy.context.active_object
    pwr.name = "Prop_RetroTV_PowerBtn"
    pwr.parent = body
    pwr.scale = (0.018, 0.012, 0.018)
    pwr.location = (0.12, 0.182, -0.11)
    pwr.rotation_euler = (math.radians(90), 0, 0)
    pwr.data.materials.append(mat_chrome)
    link(col, pwr)

    # 天線（參考圖：由機頂後側伸出，兩段漸細）
    for seg in range(2):
        bpy.ops.mesh.primitive_cylinder_add(
            vertices=10,
            radius=0.0085 - seg * 0.0018,
            depth=0.11 - seg * 0.02,
            location=(0, 0, 0),
        )
        ant = bpy.context.active_object
        ant.name = f"Prop_RetroTV_Antenna_{seg}"
        ant.parent = body
        ant.location = (0.2, -0.04, 0.2 + seg * 0.1)
        ant.rotation_euler = (math.radians(18 - seg * 6), 0, math.radians(12))
        ant.data.materials.append(mat_chrome)
        link(col, ant)

    return root


def build_gramophone(mat_blk, mat_brass, col, location):
    root = bpy.data.objects.new("Prop_Gramophone", None)
    root.location = location
    link(col, root)

    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 0))
    base = bpy.context.active_object
    base.name = "Gramo_Base"
    base.parent = root
    base.scale = (0.16, 0.11, 0.035)
    base.location = (0, 0, 0.018)
    base.data.materials.append(mat_blk)
    link(col, base)

    bpy.ops.mesh.primitive_cone_add(
        vertices=20, radius1=0.018, radius2=0.1, depth=0.16, location=(0, 0, 0)
    )
    horn = bpy.context.active_object
    horn.name = "Gramo_Horn"
    horn.parent = root
    horn.location = (0, 0, 0.08)
    horn.rotation_euler = (math.radians(-38), 0, 0)
    horn.data.materials.append(mat_brass)
    link(col, horn)
    return root


def export_fbx(paths):
    col = bpy.data.collections.get(COL)
    if not col:
        return
    bpy.ops.object.select_all(action="DESELECT")
    for o in col.objects:
        o.select_set(True)
    if not col.objects:
        return
    bpy.context.view_layer.objects.active = next(iter(col.objects))
    for p in paths:
        os.makedirs(os.path.dirname(p), exist_ok=True)
        bpy.ops.export_scene.fbx(
            filepath=p,
            use_selection=True,
            apply_scale_options="FBX_SCALE_ALL",
            object_types={"MESH", "EMPTY"},
            bake_anim=False,
        )


def main():
    col = ensure_collection(COL)

    mat_red = mat_color("Mat_Crate_Red", (0.78, 0.06, 0.08), 0.42)
    mat_white = mat_color("Mat_Crate_WhitePart", (0.95, 0.95, 0.96), 0.55)
    mat_lbl = mat_color("Mat_Crate_LabelStripe", (0.9, 0.9, 0.92), 0.5)
    mat_glass = mat_color("Mat_Bottle_Glass", (0.05, 0.1, 0.05), 0.15, alpha=0.35)
    mat_cap = mat_color("Mat_Bottle_Cap", (0.75, 0.08, 0.08), 0.35)
    mat_tv = mat_color("Mat_TV_Red", (0.7, 0.09, 0.11), 0.38)
    mat_panel = mat_color("Mat_TV_Panel", (0.03, 0.03, 0.04), 0.42)
    mat_bezel = mat_color("Mat_TV_Bezel", (0.02, 0.02, 0.025), 0.28)
    mat_scr = mat_emission_screen("Mat_TV_Screen", (0.45, 0.72, 0.95), 3.4)
    mat_chrome = mat_color("Mat_TV_Chrome", (0.9, 0.9, 0.92), 0.18, metal=0.85)

    offs = [
        Vector((0, 0, 0)),
        Vector((0, 0, 0.33)),
        Vector((0, 0, 0.66)),
        Vector((0.7, -0.26, 0)),
    ]
    base = Vector((0, 0, 0.2))
    crates = []
    for i, off in enumerate(offs):
        c = build_crate(i, mat_red, mat_white, mat_lbl, mat_glass, mat_cap, col)
        c.location = base + off
        crates.append(c)

    top_z = crates[2].location.z + 0.19
    tv = build_tv(mat_tv, mat_panel, mat_bezel, mat_scr, mat_chrome, col)
    tv.location = Vector((crates[2].location.x, crates[2].location.y, top_z + 0.02))

    gram = build_gramophone(
        mat_color("Mat_GramoBody", (0.04, 0.04, 0.05), 0.45),
        mat_color("Mat_GramoBrass", (0.82, 0.62, 0.18), 0.25, metal=0.7),
        col,
        crates[3].location + Vector((0, 0, 0.23)),
    )

    _ = gram

    root_dir = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
    export_fbx(
        [
            os.path.join(root_dir, "Assets", "Models", "RetroProps", "RetroSodaTV_Props.fbx"),
            os.path.join(root_dir, "Assets", "Resources", "RetroProps", "RetroSodaTV_Props.fbx"),
        ]
    )
    print("RetroSodaTV_Props OK (reference-style), exported.")


if __name__ == "__main__":
    main()
