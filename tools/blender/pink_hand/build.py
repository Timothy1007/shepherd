"""Blender 5.2 -b --factory-startup -P tools/blender/pink_hand/build.py"""
from pathlib import Path
import bpy

bpy.ops.wm.read_factory_settings(use_empty=True)
target = Path(__file__).resolve().parents[3] / 'pet-prototype/Assets/Resources/Cozy/PinkSpirit.fbx'


def puff(pos, size, tilt=0):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=16, location=pos)
    obj = bpy.context.object
    obj.scale = size
    obj.rotation_euler.y = tilt
    return obj


# 將掌心、三枚圓指和拇指融成一整顆軟糖。腕部在原點，指尖指向上方。
palm = puff((0, 0, .072), (.095, .059, .086))
puff((-.061, -.009, .142), (.036, .04, .065), -.22)
puff((.001, -.012, .156), (.037, .045, .075))
puff((.062, -.01, .139), (.036, .04, .061), .25)
puff((-.092, -.02, .081), (.04, .045, .065), -.77)
bpy.ops.object.select_all(action='SELECT')
bpy.context.view_layer.objects.active = palm
bpy.ops.object.join()
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
palm.name = 'PinkSpirit'
palm.data.remesh_voxel_size = .006
bpy.ops.object.voxel_remesh()
for kind, settings in [('SMOOTH', dict(iterations=5, factor=.8)), ('DECIMATE', dict(ratio=.24))]:
    mod = palm.modifiers.new(kind, kind)
    for key, value in settings.items():
        setattr(mod, key, value)
    bpy.ops.object.modifier_apply(modifier=mod.name)
bpy.ops.object.shade_smooth()
paint = palm.data.color_attributes.new(name='Paint', type='BYTE_COLOR', domain='POINT')
for v in palm.data.vertices:
    t = max(0, min(1, v.co.z/.23))
    paint.data[v.index].color = (.035+.06*t, .31+.52*t, 1, 1)
bpy.ops.export_scene.fbx(filepath=str(target), object_types={'MESH'}, bake_anim=False, colors_type='SRGB')
