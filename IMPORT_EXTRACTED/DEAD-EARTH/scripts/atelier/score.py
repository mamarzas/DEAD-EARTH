"""Original Red Bay score and foley, rendered locally to Vorbis. No third-party samples."""
import numpy as np
from scipy.signal import butter,sosfilt
from pathlib import Path
import subprocess
from math import pi

sr=24000
root=Path(__file__).resolve().parents[2]/'Assets/Resources/Audio'
rng=np.random.default_rng(4969)


def time(seconds): return np.arange(round(seconds*sr))/sr
def sine(hz,t): return np.sin(2*pi*hz*t)
def env(t,decay,attack=.002):return (1-np.exp(-t/attack))*np.exp(-t/decay)


def band(t,lo,hi):
    raw=rng.normal(size=len(t))
    data=sosfilt(butter(3,[lo,hi],btype='bandpass',output='sos',fs=sr),raw)
    return data/max(.001,data.std())


def put(dst,src,start=0,level=1,loop=False):
    i=round(start*sr)%len(dst);n=min(len(dst)-i,len(src))
    dst[i:i+n]+=level*src[:n]
    if loop and n<len(src): dst[:len(src)-n]+=level*src[n:]


def save(kind,name,y,level=.85,stereo=False):
    path=root/kind/(name+'.ogg');path.parent.mkdir(exist_ok=True,parents=True)
    fade=min(len(y)//4,480)
    y[:fade//10]*=np.linspace(0,1,fade//10);y[-fade:]*=np.linspace(1,0,fade)
    if stereo:
        y=np.stack([y+.12*np.roll(y,326)+.11*np.roll(y,1058),y+.17*np.roll(y,595)+.09*np.roll(y,1644)],axis=1)
    y=np.tanh(y/(np.abs(y).max()+.00001)*1.47)*level
    subprocess.run(['ffmpeg','-loglevel','error','-y','-f','f32le','-ar',str(sr),'-ac',str(2 if stereo else 1),'-i','pipe:0','-codec:a','libvorbis','-q:a','2.7',str(path)],input=y.astype('<f4').tobytes(),check=True)


def transient(name,duration,events):
    y=time(duration)*0
    for offset,sig,peak,decay,volume in events:
        t=time(duration-offset)
        if sig>0:
            layer=np.sin(2*pi*(peak*t+(sig-peak)*.036*(1-np.exp(-t/.036))))
        else:layer=band(t,-sig,peak)
        put(y,layer*env(t,decay,.0005),offset,volume)
    save('SFX',name,y)


def foley():
    transient('Select',.135,[(0,1570,1180,.015,.4),(0,-2300,7400,.009,.23),(.022,420,355,.017,.24)])
    transient('Confirm',.24,[(0,845,622,.021,.92),(.027,-160,4080,.027,.34),(.061,1298,1100,.039,.46),(.055,245,129,.031,.95)])
    transient('Checkpoint',.93,[(0,-150,4100,.065,.26),(.08,330,330,.119,.63),(.19,493,493,.17,.55),(.32,659,659,.21,.43)])
    transient('Alert',.8,[(0,442,501,.106,.72),(.097,-792,830,.085,.28),(.22,577,608,.1,.71),(.24,960,1077,.075,.22)])
    transient('Scanner',1.36,[(0,-380,3415,.23,.27),(0,72,121,.31,.8),(.077,280,840,.4,.24),(.42,977,500,.31,.16)])
    transient('Found',1.72,[(0,205,82,.56,1),(0,-227,5167,.18,.15),(.06,334,330,.43,.53),(.14,503,494,.46,.4),(.27,743,740,.4,.45),(.41,990,988,.28,.38)])
    for name,k in [('Rifle',1),('Pistol',1.45),('Hostile',.75)]:
        transient(name,.79,[(0,264*k,65*k,.055,2.9),(0,-147,1470*k,.069,1.5),(.001,-1411,7770,.026,1.89),(.024,-95,486,.062,2.35),(.066,-456,8500,.011,.45),(.129,-170,2550,.08,.52),(.21,-220,1030,.16,.31)])
    transient('Crash',3.48,[(0,281,36,.56,1.76),(0,-74,5650,.38,.92),(.06,-29,139,.7,2.1),(.17,-5041,9753,.48,.44),(.3,374,122,.34,.3),(.64,-84,448,.38,1.39),(.92,-48,918,.75,.57)])
    transient('Down',2,[(0,133,36,.38,1.66),(.095,-40,260,.28,.8),(.33,96,47,.28,.79),(.1,2069,1880,.68,.058)])
    transient('Impact',.49,[(0,-261,6300,.048,.53),(0,870,410,.044,.51),(.013,1840,1380,.085,.21),(.044,-1810,6650,.11,.12)])
    transient('Smoke',2.59,[(0,239,55,.21,1),(.01,-68,1093,.25,.81),(.144,-864,5841,.58,.41)])
    transient('Interference',1.06,[(0,-232,1855,.131,.87),(.15,-410,4873,.066,.53),(.31,1190,790,.29,.26),(.47,-478,2607,.213,.74)])
    transient('Radio',.26,[(0,-320,3893,.052,.7),(.024,1420,1120,.032,.74),(.043,-877,2620,.069,.73)])
    transient('Empty',.12,[(0,-1601,7351,.018,.57),(.029,376,185,.014,.59)])
    clicks=[(0,-1201,7347,.018,.72),(.022,733,249,.018,.66),(.051,-550,4231,.023,.55),(.063,301,150,.037,1)]
    transient('Equip',.42,clicks+[(s+.142,t*.68,p,d,a*.65) for s,t,p,d,a in clicks])
    transient('Reload',1.67,clicks+[(.26,-279,861,.142,.21),(.71,-933,2761,.107,.2)]+[(s+b,t,p,d,a) for s,t,p,d,a in clicks for b in [.89,1.28,1.379]])
    transient('Health',.88,[(0,-609,2741,.101,.31),(.217,180,231,.16,.4),(.36,381,454,.17,.69),(.402,684,684,.094,.43)])
    transient('Jump',.48,[(0,-103,532,.11,.24),(.082,-290,2962,.079,.27),(.131,-966,3674,.041,.09)])
    transient('Hurt',.5,[(0,180,52,.124,.95),(.024,-68,538,.09,.85),(.042,-484,3234,.083,.24)])
    for key,f,k in [('Sand',3600,.16),('Leaves',8746,.22),('Stone',1890,.08),('Land',2200,.15)]:
        transient(key,.48,[(0,-74,193,.052,.95),(.032,-312,f,.04,.54),(.116,-145,491,.042,.49),(.061,-942,f,.083,k),(.18,-1596,6323,.057,k*.69)])


def air():
    t=time(16)
    waves=(.34+.22*sine(.25,t)+.089*sine(.4375,t)+.051*sine(.5625,t))
    wind=band(t,100,437)*.34*(.77+.11*sine(.3125,t))+band(t,1805,6244)*.056
    thunder=band(t,31,98)*.24*np.maximum(0,sine(.0625,t))**7
    save('Ambience','Coast',wind+band(t,184,2432)*waves+thunder+band(t,70,98)*.15,.74,True)
    save('Ambience','Cave',np.roll(wind,17443)*.66+band(t,290,1700)*.24+thunder*.61+np.sin(2*pi*74*t)*.078,.72,True)
    save('Ambience','Rotor',band(t,47,1170)*(.46+.23*sine(19,t))+sine(42,t)*.27+sine(76,t)*.13+wind,.89,True)
    save('Ambience','Static',band(t,392,3079)*.32+band(t,67,103)*.44+sine(93,t)*.105+.11*sine(980,t)*np.maximum(0,sine(.5,t))**21,.53)
    birds=wind+band(t,5100,5500)*(.026+.018*sine(6,t))
    for sec in [.3,1.08,4.36,4.73,7.5,10.37,13.84,14.02]:
        a=time(.27);base=rng.uniform(1699,3100)
        song=np.sin(tick(a,base+410*sine(3.6,a)+60*sine(24,a)))*np.sin(a*pi/.27)**1.7
        put(birds,song,sec,.116);put(birds,song,sec+.093,.054)
    save('Ambience','Jungle',birds*.73+thunder, .62,True)


def tick(t,freq):return 2*pi*np.cumsum(np.broadcast_to(freq,t.shape))/sr
def hz(n):return 440*2**((n-69)/12)


def compose(name,bpm,bass,theme,drums,air):
    beat=60/bpm
    y=time(beat*32)*0
    for i,note in enumerate(bass):
        # Two slow bows and a sub-bass pedal underneath the broken four-note signal.
        t=time(beat*10)
        swell=np.sin(pi*t/t[-1])**1.38
        bow=np.zeros_like(t)
        for offset,amp in [(0,.82),(12,.53),(19,.24),(24,.14),(31,.11),(36,.07)]:
            f=hz(note+offset)
            for detune in [-.002,.0025]:
                bow+=amp*np.sin(tick(t,f*(1+detune+.0023*sine(2.97+i*.1,t)))+rng.uniform(0,pi))
        put(y,bow*swell,(i*8-1)*beat,loop=True)
    for bar,n in enumerate(theme):
        if n==0: continue
        f=hz(n);t=time(beat*6.9)
        bell=(sine(f,t)+.27*sine(f*2.001,t)+.13*sine(f*3.006,t)+.054*sine(f*6.013,t))*env(t,beat*1.35,.025+air*.091)
        bell+=.33*sine(f*.501,t)*env(t,beat*2.1,.13)
        put(y,bell,(bar*32/len(theme)+.52)*beat,.58,True)
    if drums:
        for i in range(32):
            t=time(beat*.86)
            pulse=(np.sin(tick(t,46+100*np.exp(-32*t)))+band(t,80,660)*.144)*env(t,.162,.005)
            if i%4 in (0,3):put(y,pulse,i*beat,drums*(.8 if i%4 else 1.26))
            if i%4==2:put(y,band(t,117,2387)*env(t,.13,.01),i*beat,.21*drums)
            if drums>.6:
                put(y,band(t,3297,5786)*env(t,.036,.004),(i+.5)*beat,.18)
                put(y,sine(hz(bass[i//8]+12),t)*env(t,.12),i*beat,.45)
    y+=band(y,419,1340)*.035*air
    for delay,gain in [(.123,.18),(.229,.15),(.358,.17),(.552,.13),(.847,.119),(1.08,.09)]:y+=gain*np.roll(y,int(delay*sr))
    save('Music',name,y,.75,True)


foley();air()
scores=[
 ('Menu',66,[26,22,29,24],[62,69,65,64,0,57,60,62,65,0,67,64,60,0,57,0],.22,1),
 ('Insertion',94,[26,26,25,22],[50,57,55,0,53,50,49,57],.52,.65),
 ('Mayday',124,[26,25,24,23],[62,61,57,64,65,61,58,55,54,50,0,49],1,.07),
 ('Shore',70,[26,29,24,31],[69,65,64,0,60,62,0,55],0,1.6),
 ('Canopy',75,[31,26,27,24],[62,74,0,70,0,69,62,0,67,65,63,0,62,60,0,0],.23,1),
 ('Suspense',70,[26,25,26,22],[62,0,61,0,50,0,57,0],.13,.4),
 ('Stealth',93,[24,24,27,26],[48,0,60,50,0,51,48,0,53,51,0,0,62,0,57,0],.53,.03),
 ('Combat',136,[26,22,24,25],[50,62,53,52,57,0,58,60,53,48,50,57,58,57,49,52],1.7,0),
 ('Echo',82,[26,31,24,26],[81,77,76,0,74,0,72,0],0,1.3),
 ('Trust',68,[29,24,26,22],[65,64,60,67,69,0,65,62,0,57,62,0],0,.57),
 ('Reveal',74,[26,27,24,22],[50,62,0,63,0,60,67,65,58,0,57,0],.18,1.36),
 ('Escape',119,[26,26,29,31],[62,57,62,65,64,57,0,60,65,72,69,65,67,62,65,60],.84,.2),
 ('Transition',88,[26,29,22,24],[50,57,62,60,53,0,57,62,69,67,64,60],.29,.72),
 ('Ending',63,[26,22,29,24],[62,69,65,64,62,57,58,60,65,69,72,77,76,72,67,62],0,1.3),
]
for args in scores:
    compose(*args);print(args[0],flush=True)