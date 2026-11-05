"""Prepare the reviewed eight-phase walk without per-frame scale or floor snapping."""
from pathlib import Path
from statistics import median
from PIL import Image, ImageDraw
import json

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'Tools/Art/Source/Dyanatro20261030'
LEGACY = ROOT / 'Assets/Resources/Sprites/Player/Dyanatro20261029'
EXPORT = ROOT / 'Exports/Sprites_DYANATRO_20261030'
DEST = EXPORT
EXPORT.mkdir(exist_ok=True)

def isolate(cell):
    cell = cell.convert('RGBA')
    data = list(cell.getdata())
    w, h = cell.size
    points = {i for i, (r,g,b,a) in enumerate(data)
              if a >= 224 and not (r > 225 and g < 65 and b < 50)
              and not (g > 130 and b > 130 and g > r*1.6 and b > r*1.6)}
    largest = set()
    while points:
        start = points.pop()
        group, pending = {start}, [start]
        while pending:
            p = pending.pop()
            x, y = p % w, p // w
            for nx, ny in ((x-1,y),(x+1,y),(x,y-1),(x,y+1)):
                q = ny*w+nx
                if 0 <= nx < w and 0 <= ny < h and q in points:
                    points.remove(q); group.add(q); pending.append(q)
        if len(group) > len(largest): largest = group
    cell.putalpha(Image.frombytes('L', (w,h), bytes(255 if i in largest else 0 for i in range(w*h))))
    return cell

def head_center(cell):
    x0,y0,x1,y1 = cell.getbbox()
    points = [(x,y) for y in range(y0, y0+int((y1-y0)*.23)) for x in range(x0,x1)
              if cell.getpixel((x,y))[3]]
    return sum(x for x,y in points)/len(points)

def normalize(cells, palette):
    scale = 92 / median(c.getbbox()[3]-c.getbbox()[1] for c in cells)
    floor = median(c.getbbox()[3] for c in cells)
    frames = []
    for cell in cells:
        cut = cell.resize((round(cell.width*scale),round(cell.height*scale)),Image.Resampling.NEAREST)
        frame = Image.new('RGBA',(128,128))
        x, y = round(64-head_center(cell)*scale), round(116-floor*scale)
        frame.alpha_composite(cut,(x,y))
        alpha = frame.getchannel('A')
        frame = frame.convert('RGB').quantize(palette=palette,dither=Image.Dither.NONE).convert('RGBA')
        frame.putalpha(alpha); frames.append(frame)
    return frames

def grip(frame, view):
    points=[]
    for y in range(65,88):
        for x in range(32,100):
            r,g,b,a=frame.getpixel((x,y))
            if a and r>170 and 80<g<170 and r>g*1.3 and g>b*1.3 and b<125:
                points.append((x,y))
    if not points: raise ValueError('No hand found on walking frame')
    edge=(min if view in (0,1) else max)(x for x,y in points)
    hand=[(x,y) for x,y in points if (x<=edge+5 if view in (0,1) else x>=edge-5)]
    return {'x':sum(x for x,y in hand)/len(hand),'y':sum(y for x,y in hand)/len(hand)}

def prepare(name, target):
    source = Image.open(SOURCE / name).convert('RGBA')
    palette = Image.open(LEGACY / 'Locomotion.png').convert('RGB').quantize(colors=64)
    frames = []
    for row in range(5):
        cells = [isolate(source.crop((round(col*source.width/8),round(row*source.height/5),
                                     round((col+1)*source.width/8),round((row+1)*source.height/5)))) for col in range(8)]
        # One scale and one floor per facing: retain the authored down/up motion.
        frames.extend(normalize(cells,palette))
    front_back=Image.open(SOURCE/'WalkFrontBack.png').convert('RGBA')
    for source_row, target_row in ((0,0),(1,4)):
        cells=[isolate(front_back.crop((round(col*front_back.width/4),round(source_row*front_back.height/2),
                                      round((col+1)*front_back.width/4),round((source_row+1)*front_back.height/2)))) for col in range(4)]
        keys=normalize(cells,palette)
        frames[target_row*8:(target_row+1)*8]=[keys[i//2] for i in range(8)]
    atlas = Image.new('RGBA',(1024,640))
    for i,frame in enumerate(frames): atlas.alpha_composite(frame,((i%8)*128,(i//8)*128))
    atlas.save(DEST / target); atlas.save(EXPORT / target)
    grips=[grip(f,i//8) for i,f in enumerate(frames)]
    # Reviewed palm centres in profile; cuff and trouser shadows share skin hues.
    for i,(x,y) in enumerate([(64,82),(64,82),(64,82),(65,82),(66,83),(65,82),(64,80),(65,82)]):
        grips[16+i]={'x':x,'y':y}
    (EXPORT/'WalkCycleData.json').write_text(json.dumps({'framesPerView':8,'cycleDistance':3.6,
        'uniquePosesPerView':[4,8,8,8,4],'grips':grips},indent=2),encoding='utf-8')
    contact = Image.new('RGB',(8*256,5*280),(43,67,56)); draw = ImageDraw.Draw(contact)
    for i,frame in enumerate(frames):
        bg=Image.new('RGBA',(128,128),(43,67,56,255));bg.alpha_composite(frame)
        x,y=(i%8)*256,(i//8)*280
        contact.paste(bg.resize((256,256),Image.Resampling.NEAREST).convert('RGB'),(x,y))
        draw.text((x+5,y+5),f'{i//8}:{i%8+1}',fill='white')
    contact.save(EXPORT / (Path(target).stem+'-contact.png'))
    for view in range(5):
        preview=[]
        for frame in frames[view*8:(view+1)*8]:
            bg=Image.new('RGBA',(128,128),(43,67,56,255));bg.alpha_composite(frame)
            preview.append(bg.resize((512,512),Image.Resampling.NEAREST).convert('RGB'))
        preview[0].save(EXPORT/f'{Path(target).stem}-{view}.gif',save_all=True,append_images=preview[1:],duration=85,loop=0)
    return frames

if __name__ == '__main__':
    frames = prepare('WalkGuided.png', 'WalkCycle.png')
    print('Prepared 40 walk frames with a shared scale and floor per view.')
