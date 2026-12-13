"""把 build_rocks.py 輸出的 FBX 排成一排，用 Workbench（頂點色）拍一張預覽圖。
  blender -b --factory-startup -P tools/blender/red_earth/preview.py -- <FBX 資料夾> <輸出 png>
"""
import bpy, sys, os, math
args = sys.argv[sys.argv.index("--") + 1:]
src, out = args[0], args[1]
bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete()
x = 0.0
for name in ["RedCliff0", "RedCliff1", "RedCliff2", "RedSpire0", "RedSpire1", "RedBoulder0", "RedBoulder1", "RedBoulder2", "RedBoulder3"]:
    bpy.ops.import_scene.fbx(filepath=os.path.join(src, name + ".fbx"))
    ob = bpy.context.selected_objects[0]
    s = 2.0 if "Boulder" in name else 1.0
    ob.scale = (ob.scale[0] * s, ob.scale[1] * s, ob.scale[2] * s)
    w = 6.5 if "Cliff" in name else (2.8 if "Spire" in name else 2.4)
    ob.location = (x + w * 0.5, 0, 0)
    x += w
sc = bpy.context.scene
sc.render.engine = "BLENDER_WORKBENCH"
sc.display.shading.light = "STUDIO"
sc.display.shading.color_type = "VERTEX"
sc.display.shading.show_shadows = True
sc.display.shading.show_cavity = True
sc.render.resolution_x, sc.render.resolution_y = 1600, 700
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
sc.collection.objects.link(cam); sc.camera = cam
cam.location = (x * 0.5 - 6, -26, 15)
cam.rotation_euler = (math.radians(62), 0, math.radians(-12))
cam.data.lens = 30
sc.render.filepath = out
bpy.ops.render.render(write_still=True)
print("PREVIEW", out)
