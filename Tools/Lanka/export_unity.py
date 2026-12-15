"""Export the approved architecture from the standalone Blender source to Unity FBX."""
from pathlib import Path
import bpy

root = Path(__file__).resolve().parents[2]
source = root / "3DExports/Lanka/Blender/Lanka_CrownGate.blend"
destination = root / "Assets/Art/Environment/Lanka/Models/Lanka_CrownGate.fbx"
destination.parent.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(source))

for obj in bpy.data.objects:
    obj.select_set(False)
selected = []
for collection in bpy.data.collections:
    if collection.name.startswith(("01 •", "02 •", "03 •", "04 •")):
        for obj in collection.objects:
            if obj.type == "MESH":
                obj.select_set(True)
                selected.append(obj)

if not selected:
    raise RuntimeError("No architectural meshes found")
bpy.context.view_layer.objects.active = selected[0]
bpy.ops.export_scene.fbx(
    filepath=str(destination),
    use_selection=True,
    apply_unit_scale=True,
    axis_forward="-Z",
    axis_up="Y",
    add_leaf_bones=False,
    use_mesh_modifiers=True,
    bake_anim=False,
    path_mode="AUTO",
)
print(f"Exported {len(selected)} architectural objects to {destination}")
