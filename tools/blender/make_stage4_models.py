import bpy
import os
import math
from mathutils import Vector

OUT_DIR = r"C:\kawwi\farm3dclod\Assets\Resources\Models\Vehicles"
PREVIEW = r"C:\kawwi\farm3dclod\_downloads\stage4_models_preview.png"
os.makedirs(OUT_DIR, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1.0


def material(name, color, rough=0.85, metal=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (color[0], color[1], color[2], 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    mat.diffuse_color = (color[0], color[1], color[2], 1.0)
    return mat


M = {
    "red": material("Paint Red", (0.55, 0.09, 0.07)),
    "green": material("Paint Green", (0.10, 0.28, 0.13)),
    "yellow": material("Paint Yellow", (0.82, 0.60, 0.10)),
    "orange": material("Paint Orange", (0.72, 0.30, 0.07)),
    "metal": material("Metal", (0.42, 0.44, 0.47), 0.55, 0.3),
    "dark": material("Dark Metal", (0.10, 0.11, 0.12), 0.7, 0.2),
    "tire": material("Tire", (0.035, 0.035, 0.04), 0.95),
    "glass": material("Glass", (0.16, 0.34, 0.42), 0.25, 0.1),
}


def select_only(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def apply_transforms(obj):
    select_only(obj)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)


def box(name, loc, size, mat, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    obj = bpy.context.object
    obj.name = name
    obj.scale = size
    obj.rotation_euler = rot
    apply_transforms(obj)
    obj.data.materials.append(mat)
    return obj


def cylinder(name, loc, radius, depth, mat, axis='Z', verts=10, rot_extra=(0, 0, 0)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc)
    obj = bpy.context.object
    obj.name = name
    if axis == 'X':
        obj.rotation_euler[1] = math.radians(90)
    elif axis == 'Y':
        obj.rotation_euler[0] = math.radians(90)
    obj.rotation_euler[0] += rot_extra[0]
    obj.rotation_euler[1] += rot_extra[1]
    obj.rotation_euler[2] += rot_extra[2]
    apply_transforms(obj)
    obj.data.materials.append(mat)
    return obj


def cone(name, loc, r1, r2, depth, mat, verts=10):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2, depth=depth, location=loc)
    obj = bpy.context.object
    obj.name = name
    apply_transforms(obj)
    obj.data.materials.append(mat)
    return obj


def join(objs, name):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objs:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    joined = bpy.context.object
    joined.name = name
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    return joined


def export(obj, filename):
    select_only(obj)
    path = os.path.join(OUT_DIR, filename)
    bpy.ops.export_scene.fbx(
        filepath=path,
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
    tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    print(f"EXPORTED {path} tris={tris}")
    return path


def part_box(objs, *args, **kwargs):
    obj = box(*args, **kwargs)
    objs.append(obj)
    return obj


def part_cyl(objs, *args, **kwargs):
    obj = cylinder(*args, **kwargs)
    objs.append(obj)
    return obj


def part_cone(objs, *args, **kwargs):
    obj = cone(*args, **kwargs)
    objs.append(obj)
    return obj


# ---------------------------------------------------------------------------
# Combine: front is -Y, header is a separate object so Unity can lower it.
# ---------------------------------------------------------------------------
body = []
part_box(body, "Combine chassis", (0, 0.5, 0.78), (2.6, 5.8, 0.45), M["dark"])
part_box(body, "Combine body", (0, 0.4, 1.52), (2.8, 4.9, 1.05), M["green"])
part_box(body, "Grain tank", (0, 1.55, 2.18), (2.3, 1.9, 0.55), M["green"])
part_box(body, "Engine deck", (0, 2.75, 1.35), (2.1, 1.0, 0.85), M["dark"])
part_box(body, "Cab", (0, -1.35, 2.28), (1.9, 1.55, 1.5), M["green"])
part_box(body, "Cab glass front", (0, -2.14, 2.36), (1.55, 0.06, 1.05), M["glass"])
part_box(body, "Cab glass left", (-0.96, -1.35, 2.36), (0.05, 1.2, 1.0), M["glass"])
part_box(body, "Cab glass right", (0.96, -1.35, 2.36), (0.05, 1.2, 1.0), M["glass"])
part_box(body, "Roof", (0, -1.35, 3.1), (2.1, 1.75, 0.14), M["yellow"])
part_box(body, "Front axle", (0, -1.1, 0.82), (3.0, 0.25, 0.28), M["metal"])
part_box(body, "Rear axle", (0, 2.3, 0.65), (2.6, 0.22, 0.22), M["metal"])
part_box(body, "Unloading auger", (1.35, 1.4, 2.45), (2.2, 0.28, 0.28), M["yellow"])
part_cyl(body, "Auger tip", (2.45, 1.4, 2.45), 0.16, 0.28, M["dark"], axis='Z', verts=8)
part_cyl(body, "Front wheel L", (-1.5, -1.0, 0.9), 0.9, 0.55, M["tire"], axis='X', verts=12)
part_cyl(body, "Front wheel R", (1.5, -1.0, 0.9), 0.9, 0.55, M["tire"], axis='X', verts=12)
part_cyl(body, "Front hub L", (-1.5, -1.0, 0.9), 0.38, 0.58, M["yellow"], axis='X', verts=10)
part_cyl(body, "Front hub R", (1.5, -1.0, 0.9), 0.38, 0.58, M["yellow"], axis='X', verts=10)
part_cyl(body, "Rear wheel L", (-1.2, 2.5, 0.55), 0.55, 0.4, M["tire"], axis='X', verts=10)
part_cyl(body, "Rear wheel R", (1.2, 2.5, 0.55), 0.55, 0.4, M["tire"], axis='X', verts=10)
part_box(body, "Ladder", (1.05, -0.45, 1.45), (0.35, 0.08, 1.2), M["metal"])
combine_body = join(body, "CombineBody")

header = []
part_box(header, "Header pan", (0, -3.45, 0.55), (6.0, 1.1, 0.32), M["yellow"])
part_box(header, "Header back", (0, -2.95, 0.85), (6.0, 0.22, 0.5), M["green"])
part_cyl(header, "Header reel", (0, -3.65, 1.22), 0.36, 6.0, M["metal"], axis='X', verts=10)
part_box(header, "Header left divider", (-3.02, -3.25, 0.55), (0.12, 1.4, 0.5), M["dark"])
part_box(header, "Header right divider", (3.02, -3.25, 0.55), (0.12, 1.4, 0.5), M["dark"])
part_box(header, "Feeder house", (0, -2.45, 0.95), (1.2, 0.8, 0.7), M["green"])
combine_header = join(header, "CombineHeader")
export(combine_body, "Combine.fbx")
export(combine_header, "CombineHeader.fbx")


# ---------------------------------------------------------------------------
# Trailer: hitch at origin, body behind (+Y in Blender).
# ---------------------------------------------------------------------------
tr = []
part_box(tr, "Drawbar", (0, 0.45, 0.48), (0.24, 0.95, 0.14), M["dark"])
part_box(tr, "Trailer chassis", (0, 3.0, 0.65), (2.2, 4.8, 0.22), M["dark"])
part_box(tr, "Trailer floor", (0, 3.0, 0.86), (2.4, 4.5, 0.2), M["metal"])
part_box(tr, "Trailer left wall", (-1.17, 3.0, 1.42), (0.12, 4.5, 1.0), M["red"])
part_box(tr, "Trailer right wall", (1.17, 3.0, 1.42), (0.12, 4.5, 1.0), M["red"])
part_box(tr, "Trailer front wall", (0, 0.78, 1.42), (2.4, 0.12, 1.0), M["red"])
part_box(tr, "Trailer back wall", (0, 5.22, 1.42), (2.4, 0.12, 1.0), M["red"])
part_box(tr, "Trailer rim L", (-1.17, 3.0, 1.94), (0.18, 4.5, 0.1), M["yellow"])
part_box(tr, "Trailer rim R", (1.17, 3.0, 1.94), (0.18, 4.5, 0.1), M["yellow"])
part_box(tr, "Trailer front rim", (0, 0.78, 1.94), (2.4, 0.18, 0.1), M["yellow"])
part_box(tr, "Trailer back rim", (0, 5.22, 1.94), (2.4, 0.18, 0.1), M["yellow"])
part_box(tr, "Trailer stand", (0, 1.0, 0.3), (0.12, 0.12, 0.55), M["metal"])
for i, y in enumerate((1.7, 4.2)):
    for sx in (-1, 1):
        part_cyl(tr, f"Wheel {i} {'L' if sx < 0 else 'R'}", (sx * 1.13, y, 0.46), 0.46, 0.3, M["tire"], axis='X', verts=12)
        part_cyl(tr, f"Hub {i} {'L' if sx < 0 else 'R'}", (sx * 1.13, y, 0.46), 0.2, 0.32, M["yellow"], axis='X', verts=8)
trailer = join(tr, "Trailer")
export(trailer, "Trailer.fbx")


# ---------------------------------------------------------------------------
# Plow: hitch at origin, three bottoms, 3 m working width.
# ---------------------------------------------------------------------------
pl = []
part_box(pl, "Plow drawbar", (0, 0.45, 0.42), (0.2, 0.9, 0.14), M["dark"])
part_box(pl, "Plow beam", (0, 1.55, 0.56), (0.24, 2.4, 0.18), M["red"])
part_box(pl, "Plow crossbar", (0, 2.6, 0.52), (3.0, 0.18, 0.18), M["red"])
for i, x in enumerate((-1.0, 0.0, 1.0)):
    part_box(pl, f"Shank {i}", (x, 2.62, 0.33), (0.09, 0.09, 0.5), M["metal"])
    part_box(pl, f"Share {i}", (x, 2.5, 0.16), (0.55, 0.9, 0.07), M["metal"], rot=(math.radians(22), 0, 0))
    part_box(pl, f"Moldboard {i}", (x + 0.2, 2.35, 0.32), (0.08, 0.7, 0.45), M["dark"], rot=(math.radians(18), 0, math.radians(18)))
plow = join(pl, "Plow")
export(plow, "Plow.fbx")


# ---------------------------------------------------------------------------
# Seeder: hitch at origin, 4 m width, row of discs.
# ---------------------------------------------------------------------------
sd = []
part_box(sd, "Seeder drawbar", (0, 0.45, 0.45), (0.2, 0.9, 0.14), M["dark"])
part_box(sd, "Seeder frame", (0, 1.55, 0.55), (4.0, 1.5, 0.14), M["green"])
part_box(sd, "Seed hopper", (0, 1.25, 1.06), (3.8, 1.25, 0.85), M["green"])
part_box(sd, "Hopper lid", (0, 1.25, 1.53), (3.9, 1.35, 0.08), M["yellow"])
part_box(sd, "Seeder rear bar", (0, 2.3, 0.32), (4.0, 0.12, 0.12), M["metal"])
for i in range(8):
    x = -1.75 + i * 0.5
    part_cyl(sd, f"Seed disc {i}", (x, 2.3, 0.24), 0.22, 0.08, M["metal"], axis='X', verts=8)
    part_box(sd, f"Seed tube {i}", (x, 2.15, 0.55), (0.07, 0.07, 0.5), M["dark"])
seeder = join(sd, "Seeder")
export(seeder, "Seeder.fbx")


# ---------------------------------------------------------------------------
# Fertilizer spreader: hitch at origin, spinning disc, 8 m pattern.
# ---------------------------------------------------------------------------
sp = []
part_box(sp, "Spreader drawbar", (0, 0.45, 0.45), (0.2, 0.9, 0.14), M["dark"])
part_box(sp, "Spreader frame", (0, 1.45, 0.55), (1.9, 1.5, 0.14), M["orange"])
part_cyl(sp, "Spreader hopper", (0, 1.2, 1.12), 0.9, 1.0, M["orange"], axis='Z', verts=10)
part_cone(sp, "Spreader hopper top", (0, 1.2, 1.62), 0.92, 0.45, 0.35, M["orange"], verts=10)
part_cyl(sp, "Spinner disc", (0, 1.95, 0.48), 0.38, 0.07, M["metal"], axis='Z', verts=12)
part_box(sp, "Spinner vanes", (0, 1.95, 0.55), (0.7, 0.08, 0.1), M["dark"])
for sx in (-0.55, 0.55):
    part_cyl(sp, f"Spreader wheel {'L' if sx < 0 else 'R'}", (sx, 1.3, 0.38), 0.38, 0.24, M["tire"], axis='X', verts=10)
spreader = join(sp, "Spreader")
export(spreader, "Spreader.fbx")

# ---------------------------------------------------------------------------
# Group preview: line the exported models up and render one overview.
# ---------------------------------------------------------------------------
models = [combine_body, combine_header, trailer, plow, seeder, spreader]
offsets = [(-6.5, 0, 0), (-6.5, -5.5, 0), (-1.0, 0, 0), (2.8, 0, 0), (5.6, 0, 0), (8.4, 0, 0)]
for obj, offset in zip(models, offsets):
    obj.location = (obj.location.x + offset[0], obj.location.y + offset[1], obj.location.z + offset[2])

scene.render.engine = 'BLENDER_WORKBENCH'
scene.render.resolution_x = 1400
scene.render.resolution_y = 700
scene.display.shading.light = 'STUDIO'
scene.display.shading.color_type = 'MATERIAL'
scene.display.shading.show_shadows = True
bpy.ops.object.camera_add(location=(6.0, -18.0, 10.5))
cam = bpy.context.object
cam.data.type = 'ORTHO'
cam.data.ortho_scale = 22.0
direction = Vector((0.0, 0.0, 1.2)) - cam.location
cam.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
scene.camera = cam
scene.render.filepath = PREVIEW
bpy.ops.render.render(write_still=True)
print("PREVIEW=" + PREVIEW)
