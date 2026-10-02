import bpy, math
bpy.ops.wm.open_mainfile(filepath="voxel_desk.blend")
sc = bpy.context.scene
sc.render.engine = "BLENDER_WORKBENCH"
sc.display.shading.light = "STUDIO"; sc.display.shading.color_type = "MATERIAL"
sc.render.resolution_x, sc.render.resolution_y = 800, 600
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
cam.location = (3.2, -3.0, 2.6); cam.rotation_euler = (math.radians(60), 0, math.radians(45))
sc.collection.objects.link(cam); sc.camera = cam
import os; sc.render.filepath = os.path.abspath("voxel_desk.png")
bpy.ops.render.render(write_still=True)
