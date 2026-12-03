import bpy
import os
from mathutils import Vector

SRC = r"C:\Users\mary\AppData\Local\Temp\opencode\farm3d_refs\innerscene_tractor.glb"
OUT_DIR = r"C:\kawwi\farm3dclod\_downloads"
os.makedirs(OUT_DIR, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=SRC)

print("=== OBJECTS ===")
tri_total = 0
for obj in bpy.context.scene.objects:
    if obj.type == 'MESH':
        mesh = obj.data
        mesh.calc_loop_triangles()
        tris = len(mesh.loop_triangles)
        tri_total += tris
        bb = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
        mins = Vector((min(v.x for v in bb), min(v.y for v in bb), min(v.z for v in bb)))
        maxs = Vector((max(v.x for v in bb), max(v.y for v in bb), max(v.z for v in bb)))
        mats = [m.name if m else "None" for m in mesh.materials]
        print(f"MESH {obj.name!r} tris={tris} loc={tuple(round(v,3) for v in obj.location)} "
              f"min={tuple(round(v,3) for v in mins)} max={tuple(round(v,3) for v in maxs)} mats={mats}")
    else:
        print(f"{obj.type} {obj.name!r} loc={tuple(round(v,3) for v in obj.location)}")

print(f"TOTAL_TRIS={tri_total}")

# Overall bounds
all_bb = []
for obj in bpy.context.scene.objects:
    if obj.type == 'MESH':
        all_bb.extend([obj.matrix_world @ Vector(c) for c in obj.bound_box])
if all_bb:
    mins = Vector((min(v.x for v in all_bb), min(v.y for v in all_bb), min(v.z for v in all_bb)))
    maxs = Vector((max(v.x for v in all_bb), max(v.y for v in all_bb), max(v.z for v in all_bb)))
    print(f"BOUNDS min={tuple(round(v,3) for v in mins)} max={tuple(round(v,3) for v in maxs)} "
          f"size={tuple(round(maxs[i]-mins[i],3) for i in range(3))}")

# Render a quick workbench preview from an isometric angle.
scene = bpy.context.scene
scene.render.engine = 'BLENDER_WORKBENCH'
scene.render.resolution_x = 800
scene.render.resolution_y = 600
scene.render.resolution_percentage = 100
scene.display.shading.light = 'STUDIO'
scene.display.shading.color_type = 'MATERIAL'
scene.display.shading.show_shadows = True

bpy.ops.object.camera_add(location=(5.5, -5.5, 3.6))
cam = bpy.context.object
cam.data.type = 'ORTHO'
cam.data.ortho_scale = 7.0
direction = Vector((0, 0, 0.9)) - cam.location
cam.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
scene.camera = cam

scene.render.filepath = os.path.join(OUT_DIR, "tractor_preview.png")
bpy.ops.render.render(write_still=True)
print("PREVIEW=" + scene.render.filepath)
