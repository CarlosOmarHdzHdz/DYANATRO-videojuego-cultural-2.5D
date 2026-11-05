"""Register generated repairs; preserve the approved front walk verbatim.
All art is authored by image_gen; this prepares technical atlas contracts.
"""
from pathlib import Path
from statistics import median
import hashlib, importlib.util, json
from PIL import Image, ImageDraw
ROOT=Path(__file__).resolve().parents[2]
SOURCE=ROOT/'Tools/Art/Source/Dyanatro20261103Correccion'
OLD=ROOT/'Assets/Resources/Sprites/Player/Dyanatro20261029'
APPROVED=ROOT/'Assets/Resources/Sprites/Player/Dyanatro20261103'
EXPORT=ROOT/'Exports/Sprites_DYANATRO_20261103Revision'
EXPORT.mkdir(parents=True,exist_ok=True)
spec=importlib.util.spec_from_file_location('walk_prep',Path(__file__).with_name('Prepare-DyanatroWalk.py'))
prep=importlib.util.module_from_spec(spec);spec.loader.exec_module(prep)
PALETTE=Image.open(OLD/'Locomotion.png').convert('RGB').quantize(colors=64)

def slice_sheet(name,columns,rows):
    im=Image.open(SOURCE/(name+'.png')).convert('RGBA')
    return [prep.isolate(im.crop((round(c*im.width/columns),round(r*im.height/rows),round((c+1)*im.width/columns),round((r+1)*im.height/rows)))) for r in range(rows) for c in range(columns)]

def register(cells,scale=None):
    if scale is None:scale=92/median(c.getbbox()[3]-c.getbbox()[1] for c in cells)
    frames=[]
    for cell in cells:
        cut=cell.resize((round(cell.width*scale),round(cell.height*scale)),Image.Resampling.NEAREST)
        frame=Image.new('RGBA',(128,128));frame.alpha_composite(cut,(round(64-prep.head_center(cell)*scale),116-cut.getbbox()[3]))
        alpha=frame.getchannel('A');frame=frame.convert('RGB').quantize(palette=PALETTE,dither=Image.Dither.NONE).convert('RGBA');frame.putalpha(alpha);frames.append(frame)
    return frames

def palm(frame,view,walking=False,phase=0):
    points=[]
    for y in range(65 if walking else 60,92):
        for x in range(18,118):
            r,g,b,a=frame.getpixel((x,y))
            if a and r>170 and 80<g<170 and r>g*1.3 and g>b*1.3 and b<125:points.append((x,y))
    if not points:raise ValueError('No registered hand')
    # Near-hand landmarks were reviewed pose by pose in profile. The far hand
    # must not steal the grip when the near arm swings behind the torso.
    if walking and view==2:
        sx,sy=[(44,78),(49,77),(67,80),(80,72),(81,72),(80,73),(67,80),(44,77)][phase]
        distance=min((x-sx)**2+(y-sy)**2 for x,y in points)
        assert distance<=64,('Palm seed missed',view,phase,distance)
        hand=[(x,y) for x,y in points if (x-sx)**2+(y-sy)**2<=max(distance+4,25)]
    else:
        # Exclude tiny embroidery-colour islands; a palm is a connected skin cluster.
        remaining=set(points);groups=[]
        while remaining:
            group=[remaining.pop()]
            for x,y in group:
                for p in ((x-1,y),(x+1,y),(x,y-1),(x,y+1)):
                    if p in remaining:remaining.remove(p);group.append(p)
            if len(group)>=3:groups.append(group)
        if not groups:groups=[points]
        hand=(min if view in (0,1) else max)(groups,key=lambda g:sum(x for x,y in g)/len(g))
    return {'x':sum(x for x,y in hand)/len(hand),'y':sum(y for x,y in hand)/len(hand)}

def save_atlas(frames,columns,name):
    atlas=Image.new('RGBA',(columns*128,len(frames)//columns*128))
    for i,f in enumerate(frames):atlas.paste(f,((i%columns)*128,(i//columns)*128))
    assert set(atlas.getchannel('A').tobytes())=={0,255},name+' alpha'
    atlas.save(EXPORT/(name+'.png'));return atlas

def existing(name,columns,rows):
    im=Image.open(OLD/(name+'.png')).convert('RGBA')
    return [im.crop((x*128,y*128,(x+1)*128,(y+1)*128)) for y in range(rows) for x in range(columns)]

def contact(frames,columns,name):
    im=Image.new('RGB',(columns*256,len(frames)//columns*280),(32,49,40));d=ImageDraw.Draw(im)
    for i,f in enumerate(frames):
        bg=Image.new('RGBA',(128,128),(32,49,40,255));bg.alpha_composite(f);x=i%columns*256;y=i//columns*280
        im.paste(bg.resize((256,256),Image.Resampling.NEAREST).convert('RGB'),(x,y));d.text((x+8,y+260),f'{i//columns}:{i%columns}',fill='white')
    im.save(EXPORT/(name+'-contact.png'))

approved=Image.open(APPROVED/'WalkCycle.png').convert('RGBA')
walk=[approved.crop((i*128,0,(i+1)*128,128)) for i in range(8)]
for view,name in ((1,'SE3'),(2,'E2'),(3,'NE3'),(4,'N')):
    if view in (1,3):
        original=slice_sheet(name,4,2)
        # SE pose 6 has the correct far-leg passing phase; pose 2 raised the wrong leg.
        indices=[0,1,6,3] if view==1 else [0,1,2,3]
        walk.extend(register([original[i] for i in indices])+register(slice_sheet('SEFar' if view==1 else 'NEFar',2,2)))
    else:walk.extend(register(slice_sheet(name,4,2)))
atlas=save_atlas(walk,8,'WalkCycle')
assert atlas.crop((0,0,1024,128)).tobytes()==approved.crop((0,0,1024,128)).tobytes(),'Approved front walk changed'
previous=json.loads((APPROVED/'WalkCycleData.json').read_text(encoding='utf-8-sig'))
# Native-pixel palms reviewed against the labelled torso crops. In back pose 3
# the right hand is occluded by the torso; its anchor stays behind the right cuff.
reviewed_palms={
 1:[(44,79),(50,79),(62,77),(64,72),(43,77),(49,77),(61,80),(44,78)],
 2:[(49,80),(51,80),(65,81),(77,72),(77,73),(78,73),(67,79),(48,78)],
 3:[(77,73),(79,71),(76,78),(80,71),(78,69),(78,73),(70,81),(77,74)],
 4:[(79,76),(79,72),(77,73),(79,65),(78,76),(79,75),(80,77),(79,76)]}
grips=previous['grips'][:8]+[{'x':x,'y':y} for row in range(1,5) for x,y in reviewed_palms[row]]
for row in range(1,5):
    for phase,(x,y) in enumerate(reviewed_palms[row]):assert walk[row*8+phase].getpixel((x,y))[3]==255,('Palm outside sprite',row,phase)
(EXPORT/'WalkCycleData.json').write_text(json.dumps({'framesPerView':8,'cycleDistance':3.6,'grips':grips,'views':['S','SE','E','NE','N'],'approvedFrontUnchanged':True,'uniquePosesPerView':[len({hashlib.sha256(f.tobytes()).hexdigest() for f in walk[r*8:r*8+8]}) for r in range(5)]},indent=2),encoding='utf-8')

unarmed=slice_sheet('UnarmedStates',4,5);armed=slice_sheet('ArmedStates',4,5);u=[];a=[]
for view in range(5):
    uc=unarmed[view*4:view*4+4];ac=armed[view*4:view*4+4]
    u.extend(register(uc,92/(uc[0].getbbox()[3]-uc[0].getbbox()[1])))
    a.extend(register(ac,92/(ac[0].getbbox()[3]-ac[0].getbbox()[1])))
manifest=json.loads((OLD/'Frames.json').read_text(encoding='utf-8-sig'))
locomotion=existing('Locomotion',8,8);actions=existing('Actions',6,5);equipment=existing('Armed',8,5)
for row,view,mirror in [(0,0,False),(1,1,False),(2,2,True),(3,3,False),(4,4,False),(5,3,True),(6,2,False),(7,1,True)]:
    locomotion[row*8]=u[view*4].transpose(Image.Transpose.FLIP_LEFT_RIGHT) if mirror else u[view*4]
    grip=palm(u[view*4],view)
    if mirror:grip['x']=127-grip['x']
    manifest['locomotionGrips'][row*8]=grip
for view in range(5):
    equipment[view*8]=a[view*4]
    for phase in range(3):
        actions[view*6+phase]=u[view*4+phase+1];manifest['actionGrips'][view*6+phase]=palm(u[view*4+phase+1],view)
        equipment[view*8+phase+5]=a[view*4+phase+1]
save_atlas(locomotion,8,'Locomotion');save_atlas(actions,6,'Actions');save_atlas(equipment,8,'Armed')
(EXPORT/'Frames.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
contact(walk,8,'WalkCycle');contact(u,4,'UnarmedStates');contact(a,4,'ArmedStates')
for view in range(5):
    preview=[]
    for f in walk[view*8:view*8+8]:
        bg=Image.new('RGBA',(128,128),(32,49,40,255));bg.alpha_composite(f);preview.append(bg.resize((512,512),Image.Resampling.NEAREST).convert('RGB'))
    preview[0].save(EXPORT/f'Walk-{view}.gif',save_all=True,append_images=preview[1:],duration=90,loop=0)
print('Prepared 40 walk frames (approved front identical); consistent idle and 3-stage attacks; opaque alpha; registered grips.')
