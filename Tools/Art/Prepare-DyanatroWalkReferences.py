"""Slice and register the walk art made from the user's 3 November pose guides.

Art is authored with image generation. This step only prepares alpha, palette,
frame rectangles and grip landmarks for the game; it never invents new poses.
"""
from pathlib import Path
from statistics import median
import hashlib
import importlib.util
import json
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'Tools/Art/Source/Dyanatro20261103/WalkFromReferences.png'
EXPORT = ROOT / 'Exports/Sprites_DYANATRO_20261103'
EXPORT.mkdir(parents=True, exist_ok=True)
spec = importlib.util.spec_from_file_location('walk_prep', Path(__file__).with_name('Prepare-DyanatroWalk.py'))
previous = importlib.util.module_from_spec(spec)
spec.loader.exec_module(previous)

def prepare():
    source = Image.open(SOURCE).convert('RGBA')
    cells = [previous.isolate(source.crop((round(col * source.width / 8), round(row * source.height / 5),
                                          round((col + 1) * source.width / 8), round((row + 1) * source.height / 5))))
             for row in range(5) for col in range(8)]
    assert all(cell.getbbox() is not None for cell in cells), 'Empty generated frame'
    palette = Image.open(ROOT / 'Assets/Resources/Sprites/Player/Dyanatro20261029/Locomotion.png').convert('RGB').quantize(colors=64)
    frames = []
    for row in range(5):
        # One scale per view avoids front/profile size changes. Register each
        # supporting foot to the ground without changing individual pose scale.
        scale = 92 / median(c.getbbox()[3] - c.getbbox()[1] for c in cells[row*8:(row+1)*8])
        for cell in cells[row*8:(row+1)*8]:
            cut = cell.resize((round(cell.width*scale),round(cell.height*scale)),Image.Resampling.NEAREST)
            frame = Image.new('RGBA',(128,128))
            frame.alpha_composite(cut,(round(64-previous.head_center(cell)*scale),116-cut.getbbox()[3]))
            alpha = frame.getchannel('A')
            frame = frame.convert('RGB').quantize(palette=palette,dither=Image.Dither.NONE).convert('RGBA')
            frame.putalpha(alpha);frames.append(frame)
    grips = [previous.grip(frame,i//8) for i,frame in enumerate(frames)]
    atlas = Image.new('RGBA',(1024,640))
    for i,frame in enumerate(frames): atlas.alpha_composite(frame,((i%8)*128,(i//8)*128))
    signatures = [len({hashlib.sha256(f.tobytes()).hexdigest() for f in frames[row*8:(row+1)*8]}) for row in range(5)]
    assert signatures == [8]*5, f'Repeated frames: {signatures}'
    assert set(atlas.getchannel('A').tobytes()) == {0,255}, 'Translucent imported art'
    atlas.save(EXPORT/'WalkCycle.png')
    (EXPORT/'WalkCycleData.json').write_text(json.dumps({
        'framesPerView':8,'cycleDistance':3.6,'uniquePosesPerView':signatures,'grips':grips,
        'sourceReferences':['caminando1.png','caminando2.png','caminando3.png'],
        'views':['S','SE','E','NE','N']},indent=2),encoding='utf-8')
    contact = Image.new('RGB',(8*256,5*280),(37,55,45));draw=ImageDraw.Draw(contact)
    for i,frame in enumerate(frames):
        bg = Image.new('RGBA',(128,128),(37,55,45,255));bg.alpha_composite(frame)
        x,y=(i%8)*256,(i//8)*280
        contact.paste(bg.resize((256,256),Image.Resampling.NEAREST).convert('RGB'),(x,y))
        draw.text((x+10,y+258),f'{["S","SE","E","NE","N"][i//8]} / {i%8+1}',fill='white')
    contact.save(EXPORT/'WalkCycle-contact.png')
    for row in range(5):
        preview=[]
        for frame in frames[row*8:(row+1)*8]:
            bg=Image.new('RGBA',(128,128),(37,55,45,255));bg.alpha_composite(frame)
            preview.append(bg.resize((512,512),Image.Resampling.NEAREST).convert('RGB'))
        preview[0].save(EXPORT/f'WalkCycle-{row}.gif',save_all=True,append_images=preview[1:],duration=90,loop=0)
    print('Prepared 40 distinct walk poses; binary alpha; constant scale per view; registered supporting feet.')

if __name__ == '__main__': prepare()
