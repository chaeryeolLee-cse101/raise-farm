"""Compare the in-game captures using Blender 4.5's video sequencer."""
from pathlib import Path
import bpy
import sys

root = Path.cwd()
out = root / "Evidence/FollowThrough"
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
def pair(a, b, frames, title, left='이전', right='수정 후'):
    global at
    take(*a, at, 1, frames)
    end = take(*b, at, 2, frames)
    caption(left, 4, at, end, .254, .95)
    caption(right, 5, at, end, .746, .95, gold)
    caption(title, 3, at, end, .5, .05)
    at = end


def compare(key, title, fight=False):
    left = 'Contact' if fight else 'Original'
    right = 'FinalFight' if fight else 'Final'
    for repeat in (1, 2):
        speed = '실제 속도' if repeat == 1 else '2배 느리게'
        frames = [i for i in range(43 if fight else 50) for _ in range(repeat)]
        pair((left, key), (right, key), frames, title + '    /    ' + speed)


pair(('Original','StoneSpear'), ('Final','StoneSpear'), [0]*54, '돌창    /    대기 자세')
pair(('Original','StoneSpear'), ('Final','StoneSpear'), [0]*54, '돌창    /    손과 자루 확대')
for strip in seq.strips:
    if strip.frame_start == 55 and strip.type == 'IMAGE':
        x = 965 if strip.channel == 1 else 830
        strip.crop.min_x = x
        strip.crop.max_x = 1920 - 768 - x
        strip.crop.min_y = 42
        strip.crop.max_y = 1080 - 432 - 42
        strip.transform.scale_x = strip.transform.scale_y = 1
        strip.transform.offset_x += 576 - x
        strip.transform.offset_y += 324 - 42
compare('StoneSpear', '왼손을 풀고 오른손으로 던지기')
compare('Jab', '두 손으로 찌르기', True)
compare('Axe', '돌도끼')
compare('Torch', '횃불')
pair(('ReleaseCombo','Axe'), ('FinalFight','Axe'), range(43), '돌도끼    /    첫 타격', '허공에서', '늑대를 맞혔을 때')
take('ReleaseCombo', 'Axe', at, 1, range(96))
take('ReleaseCombo', 'Axe', at, 2, [i//2 for i in range(96)])
caption('연속 공격', 4, at, at+96, .254, .95)
caption('연속 공격    /    2배 느리게', 5, at, at+96, .746, .95, gold)
caption('첫 타격에서 반대 방향으로 이어 베기', 3, at, at+96, .5, .05)
at += 96
for a,b,left,right in [('BronzePike','Lance','청동 창','긴 쇠창'),('Sword','Sabre','쇠칼','강철도')]:
    pair(('Grip3Arms',a), ('Grip3Arms',b), [i for i in range(43) for _ in range(2)], '2배 느리게', left, right)
pair(('Original','Walk'), ('FinalWalk','Walk'), [i for i in [0,1,2,4] for _ in range(28)],
     '걷기만 할 때    /    밭과 개울에서 찍은 정지 화면')
scene.frame_end = at - 1
scene.render.image_settings.file_format = "JPEG"
scene.render.image_settings.quality = 95
scene.frame_set(1)
scene.render.filepath = str(out / "Rest.jpg")
bpy.ops.render.render(write_still=True)
scene.frame_set(56)
scene.render.filepath = str(out / "Detail.jpg")
bpy.ops.render.render(write_still=True)
if "--preview" not in sys.argv:
    scene.render.image_settings.file_format = "FFMPEG"
    scene.render.ffmpeg.format = "MPEG4"
    scene.render.ffmpeg.codec = "H264"
    scene.render.ffmpeg.constant_rate_factor = "HIGH"
    scene.render.ffmpeg.ffmpeg_preset = "REALTIME"
    scene.render.filepath = str(out / "Compare.mp4")
    bpy.ops.render.render(animation=True)
    movie = bpy.data.movieclips.load(scene.render.filepath)
    print("Video", movie.frame_duration, tuple(movie.size))
    assert movie.frame_duration == at - 1 and tuple(movie.size) == (width, height)
