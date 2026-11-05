"""Normalize generated reaction poses; preserve reviewed locomotion and attacks."""
from pathlib import Path
from statistics import median
from collections import Counter
import hashlib, json, shutil
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'Tools/Art/Source/Dyanatro20261105Coherencia'
PREVIOUS = ROOT / 'Assets/Resources/Sprites/Player/Dyanatro20261103Revision'
EXPORT = ROOT / 'Exports/Sprites_DYANATRO_20261105Coherencia'
EXPORT.mkdir(parents=True, exist_ok=True)

def isolate(cell):
    cell = cell.convert('RGBA')
    pixels = list(cell.getdata())
    w, h = cell.size
    points = {i for i, (r,g,b,a) in enumerate(pixels) if a >= 224
              and not (r > 225 and g < 65 and b < 50)
              and not (g > 130 and b > 130 and g > r*1.6 and b > r*1.6)}
    largest = set()
    while points:
        pending = [points.pop()]
        component = {pending[0]}
        while pending:
            at = pending.pop(); x, y = at % w, at // w
            for nx, ny in ((x-1,y),(x+1,y),(x,y-1),(x,y+1)):
                q = ny*w+nx
                if 0 <= nx < w and 0 <= ny < h and q in points:
                    points.remove(q); component.add(q); pending.append(q)
        if len(component) > len(largest): largest = component
    assert largest, 'Empty generated cell'
    cell.putalpha(Image.frombytes('L', (w,h), bytes(255 if i in largest else 0 for i in range(w*h))))
    return cell

def head_center(cell):
    x0,y0,x1,y1 = cell.getbbox()
    points = [(x,y) for y in range(y0, y0+max(1,round((y1-y0)*.23)))
              for x in range(x0,x1) if cell.getpixel((x,y))[3]]
    return sum(x for x,y in points)/len(points)

def grip(frame, view, phase):
    # Select a connected skin-colour palm below the face, not the face or strap.
    candidates = set()
    for y in range(61 if phase < 2 else 68, 89 if phase < 3 else 109):
        for x in range(15, 119):
            r,g,b,a = frame.getpixel((x,y))
            if a and r > 150 and r-g > 25 and g-b > 18 and g < 195:
                candidates.add((x,y))
    groups = []
    while candidates:
        group = [candidates.pop()]
        for x,y in group:
            for p in ((x-1,y),(x+1,y),(x,y-1),(x,y+1)):
                if p in candidates: candidates.remove(p); group.append(p)
        if len(group) >= 3: groups.append(group)
    assert groups, ('No hand landmark', view, phase)
    if phase >= 3:
        group = max(groups, key=len)
    else:
        group = (min if view < 2 else max)(groups, key=lambda pts:sum(x for x,y in pts)/len(pts))
    return {'x':sum(x for x,y in group)/len(group), 'y':sum(y for x,y in group)/len(group)}

source = Image.open(SOURCE/'Reactions_source.png').convert('RGBA')
cells = [isolate(source.crop((round(c*source.width/5),round(r*source.height/5),
                              round((c+1)*source.width/5),round((r+1)*source.height/5))))
         for r in range(5) for c in range(5)]
# One scale for every pose: crouching/falling must lower the head rather than
# being stretched to the standing height. The ground pivot stays at pixel 116.
scale = 92 / median(cells[r*5+1].getbbox()[3]-cells[r*5+1].getbbox()[1] for r in range(5))
reference = Image.open(SOURCE/'CanonicalReference.png').convert('RGBA')
palette = reference.convert('RGB').quantize(colors=64)
frames = []
for i, cell in enumerate(cells):
    small = cell.resize((round(cell.width*scale),round(cell.height*scale)), Image.Resampling.NEAREST)
    frame = Image.new('RGBA', (128,128))
    frame.alpha_composite(small, (round(64-head_center(cell)*scale),116-small.getbbox()[3]))
    alpha = frame.getchannel('A')
    frame = frame.convert('RGB').quantize(palette=palette,dither=Image.Dither.NONE).convert('RGBA')
    frame.putalpha(alpha)
    box = frame.getbbox()
    assert box and box[0] > 1 and box[2] < 127 and box[1] > 1 and box[3] == 116, (i,box)
    assert set(frame.getchannel('A').tobytes()) == {0,255}
    frames.append(frame)

atlas = Image.new('RGBA', (640,640))
for i,frame in enumerate(frames): atlas.paste(frame, ((i%5)*128,(i//5)*128))
atlas.save(EXPORT/'Reactions.png')
for name in ('Locomotion.png','Armed.png','WalkCycle.png','WalkCycleData.json'):
    shutil.copy2(PREVIOUS/name,EXPORT/name)
actions = Image.open(PREVIOUS/'Actions.png').convert('RGBA')
original_actions = actions.copy()
for view in range(5):
    for column, phase in ((3,0),(4,2),(5,4)):
        actions.paste(frames[view*5+phase], (column*128,view*128))
    assert actions.crop((0,view*128,384,(view+1)*128)).tobytes() == original_actions.crop((0,view*128,384,(view+1)*128)).tobytes()
actions.save(EXPORT/'Actions.png')
data = json.loads((PREVIOUS/'Frames.json').read_text(encoding='utf-8-sig'))
grips = [grip(frame, i//5, i%5) for i,frame in enumerate(frames)]
data['reactionGrips'] = grips
data['reactionViews'] = ['S','SE','E','NE','N']
data['reactionPhases'] = ['jump_up','jump_down','hurt','fall','fallen']
for view in range(5):
    for column, phase in ((3,0),(4,2),(5,4)):
        data['actionGrips'][view*6+column] = grips[view*5+phase]
(EXPORT/'Frames.json').write_text(json.dumps(data,indent=2),encoding='utf-8')

labels = ['Reposo actual','Caminata actual','Salto arriba','Salto abajo','Daño','Caída','En el suelo']
walk = Image.open(PREVIOUS/'WalkCycle.png').convert('RGBA')
idle = Image.open(PREVIOUS/'Locomotion.png').convert('RGBA')
idle_rows = [0,1,6,3,4]
contact = Image.new('RGB',(7*256,5*280),(25,40,34))
draw = ImageDraw.Draw(contact)
for view in range(5):
    values = [idle.crop((0,idle_rows[view]*128,128,(idle_rows[view]+1)*128)),
              walk.crop((0,view*128,128,(view+1)*128))] + frames[view*5:view*5+5]
    for column,frame in enumerate(values):
        background = Image.new('RGBA',(128,128),(25,40,34,255)); background.alpha_composite(frame)
        contact.paste(background.convert('RGB').resize((256,256),Image.Resampling.NEAREST),(column*256,view*280))
        draw.text((column*256+8,view*280+260),labels[column],fill='white')
contact.save(EXPORT/'Comparacion-estados.png')

manifest = {'source':'Tools/Art/Source/Dyanatro20261105Coherencia/Reactions_source.png',
            'source_sha256':hashlib.sha256((SOURCE/'Reactions_source.png').read_bytes()).hexdigest(),
            'generated_by':'image_gen', 'frames':25, 'cellSize':128, 'ground':116,
            'scale':scale, 'original_walk_and_attacks_preserved':True,
            'files':{p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in EXPORT.iterdir() if p.is_file() and p.name != 'provenance.json'}}
(EXPORT/'provenance.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
print(json.dumps({'export':str(EXPORT),'source_size':source.size,'scale':scale,
                  'frame_heights':[f.getbbox()[3]-f.getbbox()[1] for f in frames],
                  'grips':grips},ensure_ascii=False))
