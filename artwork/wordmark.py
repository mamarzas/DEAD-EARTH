from pathlib import Path
import numpy as np
from scipy.ndimage import gaussian_filter as blur
from PIL import Image, ImageFont, ImageDraw
base=Path(__file__).resolve().parent
dest=base.parent/'DEAD-EARTH/Assets/Resources/Art'
font=ImageFont.truetype(str(base/'Anton-Regular.ttf'),380)
rng=np.random.default_rng(152)
mask=Image.new('L',(3000,500))
pen=ImageDraw.Draw(mask)
x=10
for t in 'DEAD-EARTH':
    if t=='-':
        x+=8; stripe=x; x+=126
        continue
    pen.text((x,6),t,anchor='lt',font=font,fill=255)
    x+=round(pen.textlength(t,font=font))+4
box=mask.getbbox()
pen.rectangle((stripe,(box[3]//2)-15,stripe+98,(box[3]//2)+32),fill=255)
alpha=np.asarray(mask,dtype=float)
rgba=np.zeros(alpha.shape+(4,),float)
rgba[:,:,:3]=[240,239,232];rgba[:,stripe:stripe+104,:3]=[247,75,41]
def field(s):
    f=blur(rng.standard_normal(alpha.shape),s)
    return f/f.std()
wear=field(.55)*.8+field(1.65)*.61+field(4)*.24+field(12)*.19
tone=field(16)*.017+field(4)*.028+field(.48)*.043+field(62)*.017
rgba[:,:,:3]*=1+np.clip(tone,-.29,.16)[:,:,None]
scratches=Image.new('L',mask.size)
draw=ImageDraw.Draw(scratches)
for i in range(1400):
    x,y=rng.integers(0,box[2]),rng.integers(0,box[3])
    d=float(rng.pareto(2)+.3)*10
    draw.line((x,y,x+d,y-d*rng.uniform(-.16,1.1)),int(rng.integers(53,209)),1 if i%7 else 2)
edge=(255-blur(alpha,4))*.0045
rgba[:,:,3]=alpha-np.asarray(scratches)-np.clip((wear+edge-1.46)*253,0,253)
im=Image.fromarray(np.clip(rgba,0,255).astype('uint8'),'RGBA').crop(box)
im=im.resize((1650,round(im.height/im.width*1650)),Image.Resampling.LANCZOS)
im.save(dest/'DeadEarth.png',optimize=True)
im.thumbnail((670,200)); bg=Image.new('RGB',im.size,'#101a22');bg.paste(im,mask=im.getchannel('A'));bg.save(base/'proof.png')