"""
Prepare Auto-Rig Pro character animations for multi-clip FBX export.

- Rename the active Action on object "rig" to CURRENT_ACTION_NAME
- Enable Fake User on character remapped Actions
- Push kept Actions onto separate NLA tracks on "rig"
- List leftover Mixamo / duplicate armature candidates (no delete)
- Configure ARP export: HUMANOID + NLA bake
"""

import bpy

# --- config ---
RIG_NAME = "rig"
CURRENT_ACTION_NAME = "walk"


def _is_kept_action(action, renamed_names):
    """Keep remapped ARP actions (and the renamed current clip)."""
    if action.name in renamed_names:
        return True
    if "_remap" in action.name:
        return True
    return False


def _is_raw_mixamo_action(action):
    name = action.name
    if "_remap" in name:
        return False
    if name.startswith("mixamo.com") or name.lower().startswith("mixamo"):
        return True
    return False


def prepare_arp_nla_export():
    print("=== ARP NLA export prepare ===")

    rig = bpy.data.objects.get(RIG_NAME)
    if rig is None or rig.type != "ARMATURE":
        raise RuntimeError(f'Armature object "{RIG_NAME}" not found')

    # 1) Rename current action + fake user
    renamed_names = set()
    if rig.animation_data is None:
        rig.animation_data_create()

    current = rig.animation_data.action
    if current is not None:
        old_name = current.name
        if current.name != CURRENT_ACTION_NAME:
            current.name = CURRENT_ACTION_NAME
        current.use_fake_user = True
        renamed_names.add(current.name)
        print(f"Renamed active Action: {old_name!r} -> {current.name!r} (fake_user=True)")
    else:
        print(f'No active Action on "{RIG_NAME}" to rename')

    # Always treat configured name as kept
    renamed_names.add(CURRENT_ACTION_NAME)

    # 2) Fake user on kept character actions; report excluded Mixamo
    kept = []
    excluded = []
    for action in bpy.data.actions:
        if _is_kept_action(action, renamed_names):
            action.use_fake_user = True
            kept.append(action)
            print(f"KEEP + fake_user: {action.name!r}")
        else:
            excluded.append(action)
            tag = "mixamo_raw" if _is_raw_mixamo_action(action) else "other"
            print(f"EXCLUDE ({tag}): {action.name!r} users={action.users} fake={action.use_fake_user}")

    # Stable order: walk first, then other remaps by name
    def sort_key(a):
        if a.name == CURRENT_ACTION_NAME:
            return (0, a.name)
        return (1, a.name)

    kept = sorted(set(kept), key=sort_key)

    # 3) Push down to NLA (clear existing tracks on rig first)
    ad = rig.animation_data
    while ad.nla_tracks:
        ad.nla_tracks.remove(ad.nla_tracks[0])

    for action in kept:
        track = ad.nla_tracks.new()
        track.name = action.name
        start = int(action.frame_range[0])
        strip = track.strips.new(action.name, start, action)
        strip.name = action.name
        print(
            f"NLA track {track.name!r}: frames "
            f"{int(action.frame_range[0])}–{int(action.frame_range[1])}"
        )

    # Clear active action after push-down
    ad.action = None
    print(f'Cleared active Action on "{RIG_NAME}" (NLA only)')

    # 4) List cleanup candidates (do not delete)
    candidates = []
    wgt_count = 0
    for ob in bpy.data.objects:
        name_l = ob.name.lower()
        if ob.name == "Armature" and ob.type == "ARMATURE":
            candidates.append(ob.name)
        elif "mixamorig" in name_l:
            candidates.append(ob.name)
        elif ob.name == "rig.001":
            candidates.append(ob.name)
        elif ob.name.startswith("WGT-rig.001"):
            wgt_count += 1

    # Mixamo armature by bone name
    for ob in bpy.data.objects:
        if ob.type != "ARMATURE" or ob.name in candidates:
            continue
        if any(b.name.startswith("mixamorig") for b in ob.data.bones):
            if ob.name not in candidates:
                candidates.append(ob.name)

    print("=== Cleanup candidates (NOT deleted) ===")
    for name in candidates:
        print(f"  - {name}")
    if wgt_count:
        print(f"  - {wgt_count} objects named WGT-rig.001_* (widget leftovers)")
    if not candidates and not wgt_count:
        print("  (none)")

    # 5) ARP export settings
    sc = bpy.context.scene
    arp_ok = hasattr(bpy.ops, "arp") or hasattr(bpy.ops, "arp_export_scene")
    if hasattr(sc, "arp_export_rig_type"):
        sc.arp_export_rig_type = "HUMANOID"
        sc.arp_bake_anim = True
        sc.arp_bake_type = "NLA"
        sc.arp_bake_only_active = False
        # Keep existing engine if set; default Unity for this project
        if hasattr(sc, "arp_engine_type"):
            # leave as-is if already UNITY/UNREAL/etc.; ensure UNITY if empty/invalid
            try:
                _ = sc.arp_engine_type
            except Exception:
                sc.arp_engine_type = "UNITY"
        print("ARP export props set:")
        print(f"  arp_export_rig_type = {sc.arp_export_rig_type}")
        print(f"  arp_bake_anim = {sc.arp_bake_anim}")
        print(f"  arp_bake_type = {sc.arp_bake_type}")
        print(f"  arp_bake_only_active = {sc.arp_bake_only_active}")
        if hasattr(sc, "arp_engine_type"):
            print(f"  arp_engine_type = {sc.arp_engine_type}")
    else:
        print("WARNING: ARP scene export properties not found")

    print("=== Summary ===")
    print(f"Kept Actions: {[a.name for a in kept]}")
    print(f"Excluded Actions: {[a.name for a in excluded]}")
    print(f"NLA tracks on rig: {[t.name for t in rig.animation_data.nla_tracks]}")
    print(f"ARP ops available: {arp_ok}")
    print(
        "Next step (manual): File → Export → Auto-Rig Pro FBX "
        "(Humanoid + NLA already configured; do not auto-open file dialog)."
    )
    print("=== DONE ===")
    return {
        "kept": [a.name for a in kept],
        "excluded": [a.name for a in excluded],
        "nla": [t.name for t in rig.animation_data.nla_tracks],
        "candidates": candidates,
        "wgt_count": wgt_count,
    }


if __name__ == "__main__":
    prepare_arp_nla_export()
