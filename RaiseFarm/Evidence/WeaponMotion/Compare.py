"""Compose the two in-game captures using Blender 4.5's video sequencer."""
from pathlib import Path
import bpy
import sys

root = Path.cwd()
out = root / "Evidence/WeaponMotion"
font = bpy.data.fonts.load("C:/Windows/Fonts/malgunbd.ttf")
scene = bpy.context.scene
seq = scene.sequence_editor_create()
combat = "--combat" in sys.argv
width, height = (1280, 818) if combat else (1600, 540)
scene.render.resolution_x = width
scene.render.resolution_y = height
scene.render.resolution_percentage = 100
scene.render.use_sequencer = True
scene.render.fps = 36
scene.view_settings.view_transform = "Standard"
scene.frame_start = 1
cream = (0.94, 0.93, 0.86, 1)
gold = (1, 0.8, 0.4, 1)


def caption(text, channel, start, end, x, y, color=cream):
    label = seq.strips.new_effect(text, type='TEXT', channel=channel,
                                   frame_start=start, frame_end=end)
    label.text = text
    label.font = font
    label.font_size = 28
    label.location = (x, y)
    label.color = color
    label.blend_type = 'ALPHA_OVER'


def take(phase, key, start, channel, speed):
    images = root / "Temp" / ("Hands" + phase)
    frames = [f"{key}-{i:02}.jpg" for i in range(43) for _ in range(speed)]
    track = seq.strips.new_image(key, str(images / frames[0]), channel, start)
    for frame in frames[1:]:
        assert (images / frame).is_file()
        track.elements.append(frame)
    track.frame_final_duration = len(frames)
    track.blend_type = 'ALPHA_OVER'
    track.transform.scale_x = (1280 if combat else 768) / track.elements[0].orig_width
    track.transform.scale_y = (720 if combat else 432) / track.elements[0].orig_height
    track.transform.offset_x = 0 if combat else (-394 if channel == 1 else 394)
    return start + len(frames)


at = 1
if combat:
    for repeat in (1, 2):
        for key, title in [('Axe', '돌도끼'), ('Jab', '돌창 찌르기'), ('StoneSpear', '돌창 던지기')]:
            end = take('Contact', key, at, 1, repeat)
            caption('첫날 밤    /    ' + title, 2, at, end, .5, .968, gold)
            caption('실제 속도' if repeat == 1 else '2배 느리게', 3, at, end, .5, .031)
            at = end
else:
    for key, title in [('Axe', '돌도끼'), ('Torch', '횃불'), ('StoneSpear', '돌창 던지기')]:
        for repeat in (1, 3):
            take('Before', key, at, 1, repeat)
            end = take('After', key, at, 2, repeat)
            speed = '실제 속도' if repeat == 1 else '3배 느리게'
            caption(title + '    /    ' + speed, 3, at, end, .5, .05)
            at = end

    caption('수정 전', 4, 1, at, .254, .95)
    caption('수정 후', 5, 1, at, .746, .95, gold)
    for a, b, left, right in [
            ('BronzePike', 'Shield', '청동 창', '가죽 방패'),
            ('Sword', 'Lance', '쇠칼', '긴 쇠창'),
            ('Sabre', 'LongBlade', '강철도', '장도')]:
        start = at
        for repeat in (1, 2):
            take('Arsenal', a, at, 1, repeat)
            end = take('Arsenal', b, at, 2, repeat)
            caption('시대별 무기    /    ' + ('실제 속도' if repeat == 1 else '2배 느리게'),
                    3, at, end, .5, .05)
            at = end
        caption(left, 4, start, at, .254, .95, gold)
        caption(right, 5, start, at, .746, .95, gold)

scene.frame_end = at - 1
scene.render.image_settings.file_format = "JPEG"
scene.render.image_settings.quality = 95
scene.frame_set(16)
scene.render.filepath = str(out / ("Fight.jpg" if combat else "Compare.jpg"))
bpy.ops.render.render(write_still=True)
if "--preview" not in sys.argv:
    scene.render.image_settings.file_format = "FFMPEG"
    scene.render.ffmpeg.format = "MPEG4"
    scene.render.ffmpeg.codec = "H264"
    scene.render.ffmpeg.constant_rate_factor = "HIGH"
    scene.render.ffmpeg.ffmpeg_preset = "REALTIME"
    scene.render.filepath = str(out / ("Fight.mp4" if combat else "Weapons.mp4"))
    bpy.ops.render.render(animation=True)
    movie = bpy.data.movieclips.load(scene.render.filepath)
    print("Video", movie.frame_duration, tuple(movie.size))
    assert movie.frame_duration == at - 1 and tuple(movie.size) == (width, height)
