import bpy
import os
import math

SRC = r"C:\Users\mary\AppData\Local\Temp\opencode\farm3d_refs\innerscene_tractor.glb"
DST = r"C:\kawwi\farm3dclod\Assets\Resources\Models\Vehicles\Tractor.fbx"
os.makedirs(os.path.dirname(DST), exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=SRC)

# The source uses a tiny palette texture and white material factors. Unity's
# FBX importer does not reconnect those embedded textures reliably, so bake
# the palette into flat material colors. This also matches the low-poly look.
PALETTE = {
    "Kit leaf": (0.10, 0.28, 0.13),
    "Kit leaf_light": (0.16, 0.40, 0.18),
    "Kit dark": (0.08, 0.09, 0.10),
    "Kit metal": (0.42, 0.44, 0.47),
    "Kit gold": (0.82, 0.60, 0.10),
    "Kit black": (0.04, 0.04, 0.045),
}
for mat in bpy.data.materials:
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    bsdf = nodes.get("Principled BSDF")
    if bsdf is None:
        continue
    for node in list(nodes):
        if node.type == 'TEX_IMAGE':
            nodes.remove(node)
    color = PALETTE.get(mat.name, (0.5, 0.5, 0.5))
    bsdf.inputs["Base Color"].default_value = (color[0], color[1], color[2], 1.0)
    bsdf.inputs["Roughness"].default_value = 0.8
    bsdf.inputs["Metallic"].default_value = 0.15 if "metal" in mat.name.lower() else 0.0
    mat.diffuse_color = (color[0], color[1], color[2], 1.0)

# The source tractor faces -X and its hitch is at +X. Rotate so the front
# points to -Y in Blender, which becomes +Z after the FBX-to-Unity conversion.
for obj in bpy.context.scene.objects:
    if obj.type == 'MESH':
        obj.rotation_mode = 'XYZ'
        obj.rotation_euler[2] += math.radians(90.0)

bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(
    filepath=DST,
    use_selection=True,
    object_types={'MESH'},
    apply_unit_scale=True,
    apply_scale_options='FBX_SCALE_ALL',
    axis_forward='-Z',
    axis_up='Y',
    bake_anim=False,
    path_mode='COPY',
    embed_textures=True,
)
print("EXPORTED=" + DST)
