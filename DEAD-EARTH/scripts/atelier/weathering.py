"""Bake portable PBR inputs. R/G/B in packed data = occlusion, roughness, metalness."""
from geometry import ROOT, RES, np
from PIL import Image,ImageDraw
from scipy.ndimage import gaussian_filter
from surfaces import noise,tile,normal

source=ROOT/'scripts/atelier/source/TidalFloor.jpg'
folder=RES/'Textures'
rng=np.random.default_rng(241)


def albedo(name,a):
    out=Image.fromarray(np.asarray(np.clip(a,0,255),dtype=np.uint8))
    out.save(folder/(name+'.jpg'),quality=91,optimize=True)


def periodic(img):
    # Blend the opposite edges through the displaced centre. Edges retain fine detail.
    for axis in (0,1):
        n=img.shape[axis]
        w=np.clip((1-np.cos(np.arange(n)*np.pi*2/n))*2.7,0,1)
        w=w.reshape([n,1,1] if axis==0 else [1,n,1])
        img=img*w+(1-w)*np.roll(img,n//2,axis)
    return img


floor=periodic(np.array(Image.open(source).convert('RGB').resize((768,768)),dtype=float))
value=floor.mean(axis=2)
relief=gaussian_filter(value,.69,mode='wrap')-gaussian_filter(value,6,mode='wrap')
puddle=np.clip(noise(768,28)*.9-.15,0,1)
albedo('Tidal',floor*1.23+10)
normal('TidalN',relief*.014*(1-puddle*.66))
tile('TidalORM',np.dstack((np.minimum(251,239+1.5*relief),201+relief*.42-puddle*118,np.zeros_like(puddle))))

n=512
scratch=Image.new('L',(n,n));pen=ImageDraw.Draw(scratch)
for j in range(260):
    x,y=rng.integers(0,n,size=2);r=rng.uniform(3,32);ang=rng.uniform(-1,1)
    pen.line((x,y,x+r,y+ang*r),int(rng.uniform(45,230)),1+(j%11==0))
chips=np.asarray(scratch)/255
fine=noise(n,.49);grain=noise(n,3);edge=noise(n,17)
oxide=np.clip((grain*.39+edge*.86+fine*.145-1.16)*1.88,0,1)
wear=209+fine*9+grain*11+edge*12+chips*74
albedo('Alloy',np.dstack((wear+oxide*34,wear-oxide*61,wear-oxide*96)))
normal('AlloyN',fine*.043+oxide*.29-chips*.67)
tile('AlloyORM',np.dstack((242+grain*9-oxide*37,155+edge*25-chips*78+oxide*46,127+chips*99-oxide*108)))

crag=noise(n,9)*.76+grain*.58+fine*.33+noise(n,33)*1.22
vein=np.abs(gaussian_filter(crag,2,mode='wrap'))
groove=np.clip((.14-vein)*7,0,1)
moss=np.clip(crag*.55-.74,0,1)
base=178+crag*33+fine*13-groove*49
albedo('Basalt',np.dstack((base-moss*69,base-moss*14,base-moss*72)))
normal('BasaltN',crag*.43-groove*.23)
tile('BasaltORM',np.dstack((224+crag*19-groove*73,152+grain*26+moss*66,np.zeros_like(fine))))

# An impact burst with sparse chips, separate from the radial light sprites.
im=Image.new('RGBA',(128,128));draw=ImageDraw.Draw(im)
for i in range(35):
    a=rng.uniform(0,2*np.pi);r=rng.uniform(4,39);l=r+rng.uniform(2,23)
    def at(v):return (64+np.cos(a)*v,64+np.sin(a)*v)
    draw.line([at(r),at(l)],(255,213,137,int(rng.uniform(55,239))),2 if i%5 else 3)
im.save(folder/'Sparks.png')