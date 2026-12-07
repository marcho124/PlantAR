"""Ekspor batch file .blend ke .fbx untuk Unity (tanpa mengubah file .blend asli)."""

import argparse
import os
import sys
import bpy

# Pemetaan nama file .blend ke ID PlantData / nama file .fbx target
BLEND_TO_ID = {
    "Bambu.blend": "bambu",
    "Buah Naga.blend": "buah_naga",
    "Pohon Durian.blend": "durian",
    "Pohon Kakao.blend": "kakao",
    "Pohon Kopi.blend": "kopi",
    "Pohon Mangga GrowthAnimation.blend": "mangga",
    "Pohon Pepaya.blend": "pepaya",
    "Pohon Pisang.blend": "pisang",
    "Pohon Rica.blend": "cabai",
    "Pohon Sawit GrowthAnimation.blend": "sawit",
}

HELPER_PREFIXES = ("Preview_", "Helper_", "Label_")


def is_helper_object(obj):
    if obj.type in ("CAMERA", "LIGHT", "FONT"):
        return True
    name = obj.name
    if any(name.startswith(prefix) for prefix in HELPER_PREFIXES):
        return True
    for col in obj.users_collection:
        cname = col.name
        if "Preview" in cname or "Scene_Helpers" in cname:
            return True
    return False


def unhide_layer_collections(layer_col):
    layer_col.exclude = False
    layer_col.hide_viewport = False
    for child in layer_col.children:
        unhide_layer_collections(child)


def has_root_location_keyframe(obj):
    if not obj.animation_data or not obj.animation_data.action:
        return False
    action = obj.animation_data.action
    # Blender 5.x layered actions atau legacy fcurves
    fcurves = getattr(action, "fcurves", None)
    if fcurves is not None:
        return any(fc.data_path == "location" for fc in fcurves)
    return False


def export_blend_file(blend_path, out_fbx_path):
    # Buka .blend dalam mode baca-saja (tidak pernah memanggil save_mainfile)
    bpy.ops.wm.open_mainfile(filepath=blend_path)

    view_layer = bpy.context.view_layer
    unhide_layer_collections(view_layer.layer_collection)
    for col in bpy.data.collections:
        col.hide_viewport = False

    bpy.ops.object.select_all(action="DESELECT")

    exported_objs = []
    for obj in bpy.data.objects:
        if is_helper_object(obj):
            continue

        # Pastikan objek dapat diseleksi dan terlihat saat ekspor
        obj.hide_viewport = False
        obj.hide_set(False)

        # Pusatkan root tahap tanaman ke origin (0, 0) di memori agar tepat di atas marker AR
        if obj.parent is None and not has_root_location_keyframe(obj):
            obj.location.x = 0.0
            obj.location.y = 0.0

        if obj.type in ("MESH", "ARMATURE", "EMPTY"):
            obj.select_set(True)
            exported_objs.append(obj)

    os.makedirs(os.path.dirname(out_fbx_path), exist_ok=True)

    # Aktifkan bake_anim_use_all_actions hanya untuk model berbasis Armature dengan jumlah action wajar
    # agar model dengan ratusan mesh & action individual tidak mengalami perkalian silang O(N*M)
    has_armature = any(o.type == "ARMATURE" for o in exported_objs)
    bake_all_actions = has_armature and len(bpy.data.actions) <= 20

    bpy.ops.export_scene.fbx(
        filepath=out_fbx_path,
        use_selection=True,
        object_types={"EMPTY", "ARMATURE", "MESH"},
        apply_scale_options="FBX_SCALE_ALL",
        use_space_transform=True,
        bake_space_transform=True,
        axis_forward="-Z",
        axis_up="Y",
        use_mesh_modifiers=True,
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_nla_strips=True,
        bake_anim_use_all_actions=bake_all_actions,
        path_mode="COPY",
        embed_textures=True,
    )
    print(f"[OK] {os.path.basename(blend_path)} -> {out_fbx_path} ({len(exported_objs)} objek)", flush=True)


def parse_args():
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    else:
        argv = []
    parser = argparse.ArgumentParser(description="Ekspor .blend ke .fbx untuk Unity")
    parser.add_argument("--input", default="aset3DAR", help="Folder sumber file .blend")
    parser.add_argument("--output", default="Assets/Models", help="Folder tujuan file .fbx")
    return parser.parse_args(argv)


def main():
    args = parse_args()
    input_dir = os.path.abspath(args.input)
    output_dir = os.path.abspath(args.output)

    if not os.path.isdir(input_dir):
        print(f"[ERROR] Folder input tidak ditemukan: {input_dir}", file=sys.stderr)
        sys.exit(1)

    files = sorted(f for f in os.listdir(input_dir) if f.lower().endswith(".blend"))
    if not files:
        print(f"[ERROR] Tidak ada file .blend di: {input_dir}", file=sys.stderr)
        sys.exit(1)

    for fname in files:
        blend_path = os.path.join(input_dir, fname)
        out_stem = BLEND_TO_ID.get(fname, os.path.splitext(fname)[0].lower().replace(" ", "_"))
        out_fbx_path = os.path.join(output_dir, f"{out_stem}.fbx")
        export_blend_file(blend_path, out_fbx_path)


if __name__ == "__main__":
    main()
