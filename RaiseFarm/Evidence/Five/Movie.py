"""Run Blender in background from the Unity directory after Clips.cs."""
import bpy, csv, pathlib
root = pathlib.Path.cwd()
files = root / "Temp/FiveMovie"
out = root / "Evidence/Five"
with open(out / "takes.csv", encoding="utf8") as f:
    rows = list(csv.DictReader(f))
assert {r["age"] for r in rows} == set("01234")
scene = bpy.context.scene
seq = scene.sequence_editor_create()
track = seq.strips.new_image("Five",str(files / "00000.jpg"),1,1)
for i in range(1,len(rows)):
    track.elements.append(f"{i:05d}.jpg")
track.frame_final_duration=len(rows)
scene.frame_start=1
scene.frame_end=len(rows)
scene.render.resolution_x=1280
scene.render.resolution_y=720
scene.render.resolution_percentage=100
scene.render.use_sequencer=True
scene.render.fps=24
scene.view_settings.view_transform="Standard"
track.transform.scale_x=1280.0/track.elements[0].orig_width
track.transform.scale_y=720.0/track.elements[0].orig_height
print("Timeline",track.frame_duration,track.frame_final_duration,track.elements[0].orig_width)
scene.frame_set(len(rows)-48)
scene.render.image_settings.file_format="PNG"
scene.render.filepath=str(files/"check.png")
bpy.ops.render.render(write_still=True)
scene.render.image_settings.file_format="FFMPEG"
scene.render.ffmpeg.format="MPEG4"
scene.render.ffmpeg.codec="H264"
scene.render.ffmpeg.constant_rate_factor="HIGH"
scene.render.ffmpeg.ffmpeg_preset="REALTIME"
scene.render.filepath=str(out / "FarmTools.mp4")
bpy.ops.render.render(animation=True)
movie=bpy.data.movieclips.load(scene.render.filepath)
print("Video",movie.frame_duration,tuple(movie.size))
assert movie.frame_duration==len(rows) and tuple(movie.size)==(1280,720)
