from geometry import RES, np
from scipy.ndimage import gaussian_filter
from PIL import Image

rng=np.random.default_rng(184)
folder=RES/'Textures'
folder.mkdir(exist_ok=True, parents=True)


def tile(name, arr):
    Image.fromarray(np.clip(arr,0,255).astype('uint8')).save(folder/(name+'.png'),optimize=True)


def noise(n,r):
    field=gaussian_filter(rng.standard_normal((n,n)),r,mode='wrap')
    return field/field.std()


def normal(name, height):
    du=np.roll(height,1,0)-np.roll(height,-1,0)
    dv=np.roll(height,1,1)-np.roll(height,-1,1)
    value=np.dstack((dv,du,np.ones_like(du)))
    tile(name, (1+value/np.linalg.norm(value,axis=2,keepdims=True))*127.5)


if __name__=='__main__':
    y,x=np.mgrid[:256,:256]
    h=noise(256,.48)*.29+np.sin(x*np.pi*.5)*np.cos(y*np.pi*.5)*.55
    fade=noise(256,3)*.45+noise(256,12)*.55
    tile('Weave',219+h*55+fade*18)
    normal('Fibre',h*.35)
    tile('Roughness',202+fade*28+h*32)
    fine, mid, low=noise(512,.7),noise(512,5),noise(512,18)
    height=.27*fine+.7*mid+1.4*low
    tile('Trail',180+fine*29+mid*15+low*20)
    normal('Grit',height*.64)