"""Compare the in-game captures using Blender 4.5's video sequencer."""
from pathlib import Path
import bpy
import sys

root = Path.cwd()
out = root / "Evidence/ActionStudy"
font = bpy.data.fonts.load("C:/Windows/Fonts/malgunbd.ttf")
scene = bpy.context.scene
seq = scene.sequence_editor_create()
width, height = (1600, 540)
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


def take(phase, key, start, channel, frames):
    images = root / "Temp" / ("Hands" + phase)
    files = [f"{key}-{i:02}.jpg" for i in frames]
    assert (images / files[0]).is_file()
    track = seq.strips.new_image(key, str(images / files[0]), channel, start)
    for name in files[1:]:
        assert (images / name).is_file()
        track.elements.append(name)
    track.frame_final_duration = len(files)
    track.blend_type = 'ALPHA_OVER'
    track.transform.scale_x = 768 / track.elements[0].orig_width
    track.transform.scale_y = 432 / track.elements[0].orig_height
    track.transform.offset_x = -394 if channel == 1 else 394
    return start + len(files)


at = 1
def pair(a, b, frames, title, left='직전 버전', right='이번 수정'):
    global at
    take(*a, at, 1, frames)
    end = take(*b, at, 2, frames)
    caption(left, 4, at, end, .254, .95)
    caption(right, 5, at, end, .746, .95, gold)
    caption(title, 3, at, end, .5, .05)
    at = end


def compare(key, label, before='Final', after='Reed', count=50):
    for repeat in (1, 2):
        speed = '기본 속도' if repeat == 1 else '절반 속도'
        frames = [i for i in range(count) for _ in range(repeat)]
        pair((before, key), (after, key), frames, label + '    /    ' + speed)


spear = ('Final', 'StoneSpear'), ('Reed', 'StoneSpear')
pair(*spear, [0]*54, '돌창을 들었을 때')
pair(*spear, [0]*54, '앞손의 엄지와 검지    /    같은 배율로 확대')
for strip in seq.strips:
    if strip.frame_start == 55 and strip.type == 'IMAGE':
        x = 832 if strip.channel == 1 else 861
        y = 46 if strip.channel == 1 else 0
        strip.crop.min_x = x
        strip.crop.max_x = 1920 - 768 - x
        strip.crop.min_y = y
        strip.crop.max_y = 1080 - 432 - y
        strip.transform.scale_x = strip.transform.scale_y = 1
        strip.transform.offset_x += 576 - x
        strip.transform.offset_y += 324 - y
pair(*spear, [12]*42, '창을 어깨까지 들어 올리는 순간')
compare('StoneSpear', '돌창 던지기')
pair(*spear, [i for i in range(3, 29) for _ in range(4)], '손에서 손으로    /    4배 느리게')
compare('Jab', '가까운 적 찌르기', 'FinalFight', 'ReedFight')
compare('Axe', '돌도끼 휘두르기')
pair(('FinalFight','Axe'), ('ReedFight','Axe'), [i for i in range(38) for _ in range(2)], '돌도끼로 늑대를 맞혔을 때    /    절반 속도')
compare('Axe', '돌도끼 연속 베기', 'ReleaseCombo', 'ReedCombo', 96)
for key, label in [('Torch', '횃불'), ('Sword', '쇠칼'), ('Sabre', '강철도'), ('LongBlade', '장도')]:
    old, new = ('Final','Reed') if key == 'Torch' else ('Grip3Arms','HiltArms')
    pair((old, key), (new, key), [i for i in range(39) for _ in range(2)], label + '    /    절반 속도')
for key, label in [('Sword', '쇠칼'), ('Sabre', '강철도'), ('LongBlade', '장도')]:
    take('HiltCuts', key, at, 1, list(range(50))*2)
    take('HiltCuts', key, at, 2, [i//2 for i in range(100)])
    caption('기본 속도', 4, at, at+100, .254, .95)
    caption('절반 속도', 5, at, at+100, .746, .95, gold)
    caption(label+'    /    연속 베기', 3, at, at+100, .5, .05)
    at += 100
scene.frame_end = at - 1
scene.render.image_settings.file_format = "JPEG"
scene.render.image_settings.quality = 95
scene.frame_set(1)
scene.render.filepath = str(out / "Rest.jpg")
bpy.ops.render.render(write_still=True)
scene.frame_set(56)
scene.render.filepath = str(out / "Detail.jpg")
bpy.ops.render.render(write_still=True)
scene.frame_set(120)
scene.render.filepath = str(out / "Aim.jpg")
bpy.ops.render.render(write_still=True)
if "--preview" not in sys.argv:
    scene.render.image_settings.file_format = "FFMPEG"
    scene.render.ffmpeg.format = "MPEG4"
    scene.render.ffmpeg.codec = "H264"
    scene.render.ffmpeg.constant_rate_factor = "MEDIUM"
    scene.render.ffmpeg.ffmpeg_preset = "REALTIME"
    scene.render.filepath = str(out / "Compare.mp4")
    bpy.ops.render.render(animation=True)
    movie = bpy.data.movieclips.load(scene.render.filepath)
    print("Video", movie.frame_duration, tuple(movie.size))
    assert movie.frame_duration == at - 1 and tuple(movie.size) == (width, height)
