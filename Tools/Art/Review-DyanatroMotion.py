"""Assemble previews from actual Unity QA renders; no character-art changes."""
from pathlib import Path
import json
from PIL import Image, ImageChops, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
QA = ROOT / 'output/qa/windows-20261016/project/output'
EXPORT = ROOT / 'Exports/Sprites_DYANATRO_20261103'
EXPORT.mkdir(parents=True, exist_ok=True)

def gif(frames, name, duration):
    frames[0].save(EXPORT / name, save_all=True, append_images=frames[1:], duration=duration, loop=0)

contact = Image.new('RGB', (4*384, 6*408), (20,31,29))
draw = ImageDraw.Draw(contact)
measurements = {}
for outfit in ('sin-arma','armado'):
    for view in (0,4,6):
        frames = [Image.open(QA / f'breathing-review-20261103/{outfit}-{view}-{i}.png').convert('RGB') for i in range(16)]
        gif(frames, f'Respiracion-Unity-{outfit}-{view}.gif', 200)
        diff = ImageChops.difference(frames[0],frames[8])
        assert diff.getbbox() is not None, f'No rendered breathing: {outfit} {view}'
        # The bottom 20% of the rendered silhouette must stay exactly still.
        silhouette = ImageChops.difference(frames[0], Image.new('RGB',frames[0].size,frames[0].getpixel((0,0)))).getbbox()
        feet_top = round(silhouette[3] - (silhouette[3]-silhouette[1])*.20)
        feet_diff = diff.crop((0,feet_top,diff.width,diff.height)).getbbox()
        measurements[f'{outfit}-{view}'] = {'changed_bounds':diff.getbbox(),'feet_unchanged':feet_diff is None}
        assert feet_diff is None, f'Rendered feet moved: {outfit} {view}'
        row = (0 if outfit == 'sin-arma' else 3) + (0,4,6).index(view)
        for column, beat in enumerate((0,4,8,12)):
            contact.paste(frames[beat].resize((384,384),Image.Resampling.NEAREST),(column*384,row*408))
            draw.text((column*384+8,row*408+388),f'{outfit} / vista {view} / {beat*.2:.1f} s',fill='white')
contact.save(EXPORT/'Respiracion-Unity-contact.png')

walk_contact=Image.new('RGB',(8*256,3*280),(20,31,29));draw=ImageDraw.Draw(walk_contact)
for row,view in enumerate((0,6,4)):
    frames = [Image.open(QA/f'walk-review-20261030/walk-{view}-{i}.png').convert('RGB') for i in range(8)]
    gif(frames,f'Caminata-Unity-{view}.gif',90)
    for i,frame in enumerate(frames):
        walk_contact.paste(frame.resize((256,256),Image.Resampling.NEAREST),(i*256,row*280))
        draw.text((i*256+8,row*280+260),f'Vista {view} / paso {i+1}',fill='white')
walk_contact.save(EXPORT/'Caminata-Unity-contact.png')
(EXPORT/'Revision_visual.json').write_text(json.dumps(measurements,indent=2),encoding='utf-8')
print('Unity previews assembled. Breathing visible; lower feet pixel-identical in all six cases.')
