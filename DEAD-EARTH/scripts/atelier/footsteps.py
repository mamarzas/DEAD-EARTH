"""Original granular contact sounds. Variations are different takes, not pitch-shift copies."""
from pathlib import Path
import subprocess
import numpy as np
from scipy.signal import butter,sosfilt

dest=Path(__file__).resolve().parents[2]/'Assets/Resources/Audio/SFX'
dest.mkdir(parents=True,exist_ok=True)
sr=24000
rng=np.random.default_rng(42011)
u=rng.uniform


def layer(out,start,seconds,frequencies,gain,attack=.002):
    first=int(sr*start); length=min(len(out)-first,int(sr*seconds))
    t=np.arange(length)/sr
    if isinstance(frequencies,tuple):
        y=sosfilt(butter(2,frequencies,'bandpass',fs=sr,output='sos'),rng.standard_normal(length))
        y/=max(.0001,np.std(y))
    else:
        f=frequencies
        y=np.sin(2*np.pi*f*(t-.014*np.exp(-t/.023)))
    out[first:first+length]+=gain*(1-np.exp(-t/attack))*np.exp(-4.7*t/seconds)*y


def render(name,y):
    y=np.tanh(y*.87)
    # Similar perceived power, peak headroom maintained for layered equipment and dialogue.
    y*=min(.77/max(.001,np.max(abs(y))),.085/max(.001,np.sqrt(np.mean(y*y))))
    y[-220:]*=np.linspace(1,0,220)
    subprocess.run(['ffmpeg','-loglevel','error','-y','-f','f32le','-ar',str(sr),'-ac','1','-i','pipe:0',
                    '-c:a','libvorbis','-q:a','4',str(dest/(name+'.ogg'))],input=y.astype('<f4').tobytes(),check=True)


for j in range(1,5):
    for material in ['Dune','Brush','Shale','Plank','Wash']:
        a=np.zeros(int(.51*sr))
        toe=u(.064,.128)
        layer(a,0,u(.162,.25),(58,165),u(.44,.63))
        layer(a,toe,.21,(113,309),.246)
        if material=='Dune':
            layer(a,.006,.39,(380,2900),.26,.026)
            for i in range(85):layer(a,u(.005,.24),u(.008,.042),(1600,7100),u(.019,.076))
        if material=='Brush':
            layer(a,.021,.44,(900,6100),.125,.046)
            for i in range(22):
                start=u(.009,.217)
                layer(a,start,u(.021,.145),(u(550,2700),u(3550,9210)),u(.045,.171))
                if i%6==0:layer(a,start,.065,u(610,1200),.174)
        if material=='Shale':
            for start in [0,toe]:
                layer(a,start,.13,(261,1876),.44)
                layer(a,start,.08,u(630,1250),.28)
                layer(a,start+.032,.22,(1011,4985),.1)
            for i in range(6):layer(a,u(.067,.226),.045,(1918,7087),u(.035,.12))
        if material=='Plank':
            layer(a,.008,.124,(143,1263),.5)
            for f in (144,311,727,948):layer(a,.007,u(.114,.35),f*u(.931,1.06),.21)
            layer(a,toe,.2,(167,653),.34)
        if material=='Wash':
            layer(a,0,.285,(288,874),.49)
            layer(a,.033,.414,(888,6090),.23,.047)
            for i in range(39):layer(a,u(.017,.287),u(.021,.071),u(480,2462),u(.034,.13))
        render(material+str(j),a)
    a=np.zeros(round(sr*.245))
    layer(a,0,.211,(251,1743),.086,.033)
    for i in range(4):
        t=u(.011,.088)
        layer(a,t,.071,u(780,3690),.065)
        layer(a,t,.062,(1267,5222),.12)
    render('Harness'+str(j),a)
    a=np.zeros(round(sr*.454))
    for i in range(3):
        t=u(.002,.038)+i*.075
        layer(a,t,.11,(1450,8090),.181/(i+1))
        layer(a,t,.22,u(3607,4631),.248/(i+1))
        layer(a,t,.15,u(1908,2112),.193/(i+1))
    render('Brass'+str(j),a)
print('20 shoe contacts / 4 strap rattles / 4 casing bounces')