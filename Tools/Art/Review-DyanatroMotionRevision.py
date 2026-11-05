"""Review actual Unity renders, not only distinct atlas hashes."""
from pathlib import Path
import json
from PIL import Image,ImageChops,ImageDraw
ROOT=Path(__file__).resolve().parents[2]
Q=ROOT/'output/qa/windows-20261016/project/output'
E=ROOT/'Exports/Sprites_DYANATRO_20261103Revision'
def frame(path):return Image.open(path).convert('RGB')
def gif(images,name,durations):images[0].save(E/name,save_all=True,append_images=images[1:],duration=durations,loop=0)
contact=Image.new('RGB',(8*256,8*280),(14,25,22));draw=ImageDraw.Draw(contact)
for view in range(8):
    images=[frame(Q/f'walk-review-20261030/walk-{view}-{i}.png') for i in range(8)]
    gif(images,f'Caminata-Unity-{view}.gif',90)
    armed=[frame(Q/f'motion-skin-review-20261103/walk-armed-{view}-{i}.png') for i in range(8)]
    gif(armed,f'Caminata-armada-Unity-{view}.gif',90)
    for i,im in enumerate(images):
        contact.paste(im.resize((256,256),Image.Resampling.NEAREST),(i*256,view*280));draw.text((i*256+6,view*280+260),f'Direccion {view} / paso {i}',fill='white')
    idle=frame(Q/f'motion-skin-review-20261103/idle-{view}.png')
    punches=[frame(Q/f'motion-skin-review-20261103/punch-{view}-{i}.png') for i in range(3)]
    gif([idle]+images+[idle]+punches+[idle],f'Transicion-caminar-golpear-Unity-{view}.gif',[500]+[90]*8+[250,120,130,200,600])
contact.save(E/'Ocho-direcciones-Unity.png')

state_contact=Image.new('RGB',(5*320,5*344),(14,25,22));draw=ImageDraw.Draw(state_contact)
for row,view in enumerate((0,7,6,5,4)):
    files=[Q/f'motion-skin-review-20261103/idle-{view}.png',Q/f'walk-review-20261030/walk-{view}-0.png']+[Q/f'motion-skin-review-20261103/punch-{view}-{i}.png' for i in range(3)]
    for col,p in enumerate(files):
        state_contact.paste(frame(p).resize((320,320),Image.Resampling.NEAREST),(col*320,row*344));draw.text((col*320+6,row*344+324),f'{view}: '+['Reposo','Caminar','Preparar','Golpear','Recuperar'][col],fill='white')
state_contact.save(E/'Coherencia-skin-Unity.png')

atlas=Image.open(E/'WalkCycle.png').convert('RGBA');approved=Image.open(ROOT/'Assets/Resources/Sprites/Player/Dyanatro20261103/WalkCycle.png').convert('RGBA')
assert atlas.crop((0,0,1024,128)).tobytes()==approved.crop((0,0,1024,128)).tobytes()
checks={'approvedFrontIdentical':True,'rows':[]}
for row in range(5):
    boxes=[atlas.crop((i*128,row*128,(i+1)*128,(row+1)*128)).getbbox() for i in range(8)]
    assert all(box[3]==116 for box in boxes),'Ungrounded foot'
    variation=max(b[1] for b in boxes)-min(b[1] for b in boxes);assert variation<=3,'Excessive head bounce'
    checks['rows'].append({'view':row,'groundPixel':116,'headTopRange':variation})
for outfit in ('sin-arma','armado'):
    for view in (0,4,6):
        images=[frame(Q/f'breathing-review-20261103/{outfit}-{view}-{i}.png') for i in range(16)]
        gif(images,f'Respiracion-Unity-{outfit}-{view}.gif',200)
        difference=ImageChops.difference(images[0],images[8]);assert difference.getbbox()
        box=ImageChops.difference(images[0],Image.new('RGB',images[0].size,images[0].getpixel((0,0)))).getbbox()
        bottom=round(box[3]-(box[3]-box[1])*.2);assert difference.crop((0,bottom,640,640)).getbbox() is None
(E/'Revision_visual.json').write_text(json.dumps(checks,indent=2),encoding='utf-8')
print('PASS: eight-direction rendered previews; pure punch transitions; front unchanged; feet baseline stable; head bounce <=3px; breathing feet unchanged.')
