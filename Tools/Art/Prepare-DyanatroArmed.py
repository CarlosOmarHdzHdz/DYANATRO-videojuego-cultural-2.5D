"""Slice the authored armed sheet into 128px cells, preserving the drawn poses."""
from pathlib import Path
from PIL import Image
import json

root = Path(__file__).resolve().parents[2]
source = root / 'Tools/Art/Source/Dyanatro20261029/armado.png'
dest = root / 'Assets/Resources/Sprites/Player/Dyanatro20261029'
exports = root / 'Exports/Sprites_DYANATRO_20261029'
im = Image.open(source).convert('RGBA')

def isolate(cell):
    # Retain the largest connected opaque silhouette; discard generation debris.
    alpha = cell.getchannel('A').point(lambda a: 255 if a >= 200 else 0)
    w,h = cell.size
    points = {(x,y) for y in range(h) for x in range(w) if alpha.getpixel((x,y))}
    largest = set()
    while points:
        seed=points.pop(); group={seed}; stack=[seed]
        while stack:
            x,y=stack.pop()
            for p in ((x-1,y),(x+1,y),(x,y-1),(x,y+1)):
                if p in points: points.remove(p); group.add(p); stack.append(p)
        if len(group)>len(largest): largest=group
    mask=Image.new('L',cell.size)
    for p in largest: mask.putpixel(p,255)
    cell.putalpha(mask)
    return cell

frames=[]
for row in range(5):
    cells=[isolate(im.crop((round(col*im.width/8),round(row*im.height/5),
                           round((col+1)*im.width/8)+(48 if col==6 else 0),round((row+1)*im.height/5)))) for col in range(8)]
    bounds=cells[0].getbbox()
    scale=92/(bounds[3]-bounds[1])
    for col,cell in enumerate(cells):
        box=cell.getbbox()
        head_x=(im.width/8)*(.51 if col==6 else .55)
        cut=cell.crop(box)
        cut=cut.resize((round(cut.width*scale),round(cut.height*scale)),Image.Resampling.NEAREST)
        x=round(64-(head_x-box[0])*scale);y=116-cut.height
        if col==6: x=min(x,126-cut.width)
        if x<0 or x+cut.width>128 or y<0: raise ValueError(('Clipped cell',row,col,x,y,cut.size))
        frame=Image.new('RGBA',(128,128));frame.alpha_composite(cut,(x,y));frames.append(frame)

# Use the existing family palette to keep outfit colors consistent.
palette=Image.open(dest/'Locomotion.png').convert('RGB').quantize(colors=64)
sheet=Image.new('RGBA',(1024,640))
for i,frame in enumerate(frames):
    alpha=frame.getchannel('A')
    frame=frame.convert('RGB').quantize(palette=palette,dither=Image.Dither.NONE).convert('RGBA')
    frame.putalpha(alpha);frames[i]=frame
    sheet.alpha_composite(frame,((i%8)*128,(i//8)*128))
sheet.save(dest/'Armed.png');sheet.save(exports/'Armed.png')
for name,sequence,durations in [('caminar_con_arma',[17,18,19,20],[145]*4),
                                ('ataque_con_arma',[16,21,22,23,16],[250,150,120,170,250])]:
    images=[]
    for i in sequence:
        bg=Image.new('RGBA',(128,128),(28,42,38,255));bg.alpha_composite(frames[i])
        images.append(bg.convert('RGB').resize((512,512),Image.Resampling.NEAREST))
    images[0].save(exports/(name+'.gif'),save_all=True,append_images=images[1:],duration=durations,loop=0)
print('Prepared 40 armed frames, 128px each.')

jump_source=Image.open(source.with_name('saltos.png')).convert('RGBA')
jump_frames=[]
for row in range(4):
    for view in range(5):
        w,h=jump_source.size
        cell=isolate(jump_source.crop((round(view*w/5),round(row*h/4),round((view+1)*w/5),round((row+1)*h/4))))
        base=isolate(jump_source.crop((round(view*w/5),0,round((view+1)*w/5),round(h/4))))
        box=cell.getbbox();base_box=base.getbbox();scale=92/(base_box[3]-base_box[1])
        cut=cell.crop(box).resize((round((box[2]-box[0])*scale),round((box[3]-box[1])*scale)),Image.Resampling.NEAREST)
        x=round(64-((w/5)*[.54,.52,.53,.51,.52][view]-box[0])*scale);y=116-cut.height
        if x<0 or x+cut.width>128 or y<0:raise ValueError(('Jump clipped',row,view))
        frame=Image.new('RGBA',(128,128));frame.alpha_composite(cut,(x,y));alpha=frame.getchannel('A')
        frame=frame.convert('RGB').quantize(palette=palette,dither=Image.Dither.NONE).convert('RGBA');frame.putalpha(alpha)
        jump_frames.append(frame)
jump_sheet=Image.new('RGBA',(640,512))
for i,frame in enumerate(jump_frames):jump_sheet.alpha_composite(frame,((i%5)*128,(i//5)*128))
jump_sheet.save(dest/'Jump.png');jump_sheet.save(exports/'Jump.png')
print('Prepared 20 jumping frames: ascent/descent, unarmed/armed, five facings.')
