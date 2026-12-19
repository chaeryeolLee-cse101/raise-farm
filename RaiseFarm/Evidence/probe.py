import bpy, pathlib
out = pathlib.Path(__file__).resolve().parents[1] / 'Assets/RaiseFarm/NightProbe.fbx'
assert not out.exists()
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete()
bpy.ops.mesh.primitive_cube_add(size=1)
assert len(bpy.context.active_object.data.vertices) == 8
bpy.ops.export_scene.fbx(filepath=str(out), use_selection=True, object_types={'MESH'})
