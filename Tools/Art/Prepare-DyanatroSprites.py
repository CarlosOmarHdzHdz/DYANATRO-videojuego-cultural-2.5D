"""Normalize reviewed sprite sheets into fixed 128px cells; never invent poses."""
from pathlib import Path
from PIL import Image, ImageOps, ImageDraw
import json, hashlib

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'Exports/Sprites_DYANATRO_20261029'
INPUT = ROOT / 'Tools/Art/Source/Dyanatro20261029'
DEST = ROOT / 'Assets/Resources/Sprites/Player/Dyanatro20261029'
DEST.mkdir(parents=True, exist_ok=True)
SOURCE.mkdir(parents=True, exist_ok=True)

def clean(im):
    im = im.convert('RGBA')
    data = []
    head_limit = int(im.height * .46)
    for index, (r,g,b,a) in enumerate(im.getdata()):
        # The source has a vivid magenta matte. The old broad hue test also
        # removed the dark violet/navy vest, leaving holes visible in-game.
        head = index // im.width < head_limit
        key = (r >= (65 if head else 90) and b >= (65 if head else 90)
               and g < min(r,b) * (.45 if head else .55) and abs(r-b) < 65)
        data.append((r,g,b,0 if key else a))
    im.putdata(data)
    return im

def cell(im, col, row, cols, rows):
    edges = row_edges(im, rows)
    return clean(im.crop((round(col*im.width/cols), edges[row],
                         round((col+1)*im.width/cols), edges[row+1])))

_edges={}
def row_edges(im, rows):
    key=id(im)
    if key in _edges:return _edges[key]
    mask=clean(im).getchannel('A')
    counts=[sum(1 for v in mask.crop((0,y,im.width,y+1)).getdata() if v) for y in range(im.height)]
    runs=[];start=None
    for y,count in enumerate(counts+[0]):
        if count>3 and start is None:start=y
        if count<=3 and start is not None:
            if y-start>10:runs.append((start,y))
            start=None
    if len(runs)!=rows:raise ValueError(f'Expected {rows} separated rows; got {runs}')
    result=[0]+[(runs[i-1][1]+runs[i][0])//2 for i in range(1,rows)]+[im.height]
    _edges[key]=result
    return result

def head_x(im):
    box = im.getbbox()
    points = [(x,y) for y in range(box[1], round(box[1]+(box[3]-box[1])*.23))
              for x in range(box[0],box[2]) if im.getpixel((x,y))[3]>0]
    return sum(x for x,y in points)/len(points) if points else (box[0]+box[2])/2

def place(im, scale, centered_head=True):
    box = im.getbbox()
    if not box: raise ValueError('Empty cell')
    center = head_x(im) if centered_head else (box[0]+box[2])/2
    cut = im.crop(box)
    cut = cut.resize((round(cut.width*scale),round(cut.height*scale)),Image.Resampling.NEAREST)
    x=round(64-(center-box[0])*scale); y=116-cut.height
    if x<2 or x+cut.width>126 or y<2: raise ValueError(f'Clipped pose {x,y,cut.size}')
    out=Image.new('RGBA',(128,128)); out.alpha_composite(cut,(x,y))
    return out

def without_headband(frame, back=False):
    """Replace the remaining red band in rear hair with neighbouring hair pixels."""
    original = frame.copy()
    def band_colour(r, g, b, a):
        return a > 0 and r >= 72 and g <= 55 and b <= 64 and r > g * 2 and r > b * 1.55
    for y in range(37, 54):
        for x in range(38, 91):
            colour = original.getpixel((x, y))
            if not band_colour(*colour):
                continue
            replacement = None
            for radius in range(1, 11):
                # Hair immediately above the band retains the same light and
                # texture as this part of the head in every animation frame.
                for dx, dy in ((0,-radius),(-radius,-radius),(radius,-radius),
                               (-radius,0),(radius,0),(0,radius)):
                    sx, sy = x + dx, y + dy
                    if sx < 0 or sx >= 128 or sy < 0 or sy >= 128:
                        continue
                    sampled = original.getpixel((sx, sy))
                    if sampled[3] and not band_colour(*sampled):
                        replacement = sampled
                        break
                if replacement is not None:
                    break
            if replacement is not None:
                frame.putpixel((x, y), replacement)
    if back:
        # The rear source also has a short red knot below the hair. Replace
        # its centre with the neighbouring dark vest, leaving its embroidery.
        for y in range(52, 64):
            for x in range(58, 73):
                colour = original.getpixel((x, y))
                if not (colour[3] and 70 <= colour[0] < 145
                        and colour[1] <= 70 and colour[2] <= 75
                        and colour[0] > colour[1] * 1.7):
                    continue
                if y <= 56:
                    neighbours = [original.getpixel((sx, y - 8)) for sx in range(max(43, x - 6), min(86, x + 7))
                                  if original.getpixel((sx, y - 8))[3] and
                                  not band_colour(*original.getpixel((sx, y - 8)))]
                else:
                    neighbours = [original.getpixel((sx, y + 7)) for sx in range(max(43, x - 8), min(86, x + 9))
                                  if original.getpixel((sx, y + 7))[3] and
                                  original.getpixel((sx, y + 7))[2] > original.getpixel((sx, y + 7))[0] * 1.2]
                if neighbours:
                    frame.putpixel((x, y), neighbours[len(neighbours) // 2])
    return frame

def repair_locomotion_pinholes(frame, row):
    """Seal tiny matte holes inside the vest or sash, never open pose gaps."""
    if row not in (0, 1, 4, 6):
        return frame, 0
    width, height = frame.size
    alpha = frame.getchannel('A').tobytes()
    seen = bytearray(width * height)
    pixels = frame.load()
    repaired = 0
    for start, value in enumerate(alpha):
        if value or seen[start]:
            continue
        seen[start] = 1
        pending = [start]
        component = []
        touches_edge = False
        while pending:
            point = pending.pop()
            component.append(point)
            x, y = point % width, point // width
            touches_edge |= x == 0 or y == 0 or x == width - 1 or y == height - 1
            for ny in range(max(0, y - 1), min(height, y + 2)):
                for nx in range(max(0, x - 1), min(width, x + 2)):
                    neighbour = ny * width + nx
                    if not alpha[neighbour] and not seen[neighbour]:
                        seen[neighbour] = 1
                        pending.append(neighbour)
        if touches_edge or len(component) > 15:
            continue
        low_y = min(point // width for point in component)
        high_y = max(point // width for point in component)
        if row in (0, 1) and 75 <= low_y and high_y <= 85:
            colour = (99, 13, 47, 255)  # Red sash, adjacent to the hand.
        elif row == 4 and 53 <= low_y and high_y <= 80:
            colour = (30, 25, 47, 255)  # Opaque navy back of the vest.
        elif row == 6 and 55 <= low_y and high_y <= 65:
            colour = (43, 31, 44, 255)  # Side seam of the vest.
        else:
            continue
        for point in component:
            pixels[point % width, point // width] = colour
        repaired += 1
    return frame, repaired

def neutralize_hair_matte(frame):
    """Replace the two residual magenta edge colours with matching hair browns."""
    original = frame.copy()
    source = original.load()
    target = frame.load()
    replaced = 0
    for y in range(15, 55):
        for x in range(25, 100):
            colour = source[x, y][:3]
            if colour not in ((56, 13, 43), (75, 13, 54)):
                continue
            if not any(source[x + dx, y + dy][3] == 0
                       for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1))):
                continue
            target[x, y] = (40, 18, 31, 255) if colour == (56, 13, 43) else (73, 32, 19, 255)
            replaced += 1
    return frame, replaced

def grip(im, left=False):
    box=im.getbbox(); candidates=[]
    for y in range(round(box[1]+(box[3]-box[1])*.36),round(box[1]+(box[3]-box[1])*.77)):
        for x in range(box[0],box[2]):
            r,g,b,a=im.getpixel((x,y))
            if a and r>135 and g>65 and r>g*1.18 and g>b*1.3 and b<155:
                candidates.append((x,y))
    if not candidates:return {'x':64,'y':78}
    extreme=(min if left else max)(x for x,y in candidates)
    points=[(x,y) for x,y in candidates if abs(x-extreme)<=5]
    return {'x':sum(x for x,y in points)/len(points),'y':sum(y for x,y in points)/len(points)}

walk=Image.open(INPUT/'locomocion_sin_bandana.png')
# Source inspection: provider returned 10 columns, with duplicate idle at column 5.
walk_cols=[0,1,3,2,4,8,9,7]
locomotion=[]
repaired_pinholes=0
for row in range(8):
    base=cell(walk,0,row,10,8); box=base.getbbox(); scale=92/(box[3]-box[1])
    for col in walk_cols:
        frame = place(cell(walk,col,row,10,8),scale)
        if row in (3,4,5):
            frame = without_headband(frame, back=(row == 4))
        frame, repaired = repair_locomotion_pinholes(frame, row)
        repaired_pinholes += repaired
        locomotion.append(frame)

actions=Image.open(INPUT/'acciones_sin_bandana.png')
action_frames=[]
# Five canonical facings: front, front-right, right, rear-right, back.
for view in range(5):
    base=cell(actions,view,0,5,6); box=base.getbbox(); scale=92/(box[3]-box[1])
    for action in range(6):
        frame = place(cell(actions,view,action,5,6),scale,action!=5)
        action_frames.append(without_headband(frame, back=(view == 4)) if view in (3,4) else frame)

# A shared palette prevents color drift between locomotion and action sprites.
all_frames=locomotion+action_frames
palette_sheet=Image.new('RGB',(128*len(all_frames),128),(30,25,30))
for i,im in enumerate(all_frames):palette_sheet.paste(im,(i*128,0),im)
palette=palette_sheet.quantize(colors=64,method=Image.Quantize.MEDIANCUT)
recoloured_hair_edges=0
for i,im in enumerate(all_frames):
    alpha=im.getchannel('A'); q=im.convert('RGB').quantize(palette=palette,dither=Image.Dither.NONE).convert('RGBA');q.putalpha(alpha)
    q, replaced = neutralize_hair_matte(q)
    recoloured_hair_edges += replaced
    all_frames[i]=q
locomotion=all_frames[:64]; action_frames=all_frames[64:]

def save_sheet(frames,cols,name):
    result=Image.new('RGBA',(128*cols,128*((len(frames)+cols-1)//cols)))
    for i,im in enumerate(frames): result.alpha_composite(im,((i%cols)*128,(i//cols)*128))
    result.save(DEST/name);result.save(SOURCE/name)

save_sheet(locomotion,8,'Locomotion.png'); save_sheet(action_frames,6,'Actions.png')
metadata={'cellSize':128,'standingHeight':92,'ground':12,
          'locomotionGrips':[grip(im,left=(i//8==2)) for i,im in enumerate(locomotion)],
          'actionGrips':[grip(im) for im in action_frames]}
# Reviewed landmarks: raised fists fall above the torso search band.
for view,(jump_hand,hurt_hand) in enumerate(zip(
        [(91,41),(85,50),(86,56),(91,56),(85,40)],
        [(97,53),(97,59),(94,57),(97,57),(95,69)])):
    for action,point in [(3,jump_hand),(4,hurt_hand)]:
        metadata['actionGrips'][view*6+action]={'x':point[0],'y':point[1]}
(DEST/'Frames.json').write_text(json.dumps(metadata,indent=2),encoding='utf-8')
# Native-size animation previews enlarged only with nearest neighbor.
for name,frames in [('caminar',[locomotion[6*8+c] for c in range(2,8)]),
                    ('ataque',[locomotion[6*8],*action_frames[12:15],locomotion[6*8]]),
                    ('acciones',action_frames[12:18])]:
    imgs=[]
    for im in frames:
        bg=Image.new('RGBA',(128,128),(28,42,38,255));bg.alpha_composite(im)
        imgs.append(bg.convert('RGB').resize((512,512),Image.Resampling.NEAREST))
    imgs[0].save(SOURCE/(name+'.gif'),save_all=True,append_images=imgs[1:],duration=130,loop=0)
manifest=[]
for asset_id,filename,label in [
    ('330fc618-c7c9-467f-b85e-3107578cbe67','locomocion_fuente.png','Source locomotion: raw, pixel postprocessing rejected'),
    ('8a6815e4-6678-4855-8bac-11e1a6220618','acciones_fuente.png','Source actions: facing correction required')]:
    if (SOURCE/filename).exists():
        manifest.append({'asset_id':asset_id,'sha12':hashlib.sha256((SOURCE/filename).read_bytes()).hexdigest()[:12],'label':label})
if manifest:
    (SOURCE/'spritecook-assets.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
print('Prepared',len(all_frames),'frames, each 128x128; shared 64-color palette;',
      repaired_pinholes,'small clothing pinholes sealed;',
      recoloured_hair_edges,'magenta hair-edge pixels recoloured.')
