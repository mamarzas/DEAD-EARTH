"""Authored route shared with the native scene and field player."""
from geometry import *
from math import hypot
import re

random.seed(207)
R=random.uniform
pick=random.choice
props=[]
targets=[]
enemies=[]


def place(kind,x,z,a=None,s=1,r=0,h=0,y=0):
    props.append(dict(kind=kind,x=round(x,2),y=round(y,2),z=round(z,2),a=round(R(0,360) if a is None else a),
                      s=round(s,2),r=round(s*r,2),h=round(s*h,2)))


def mark(idx, x, z, model, en, fa, action, command):
    targets.append(dict(id=idx,x=x,z=z,model=model,en=en,fa=fa,action=action,command=command))


def patrol(code,x,z,x2,z2,heavy=False):
    enemies.append(dict(id=code,x=x,z=z,x2=x2,z2=z2,model='Warden' if heavy else 'Sentry'))


mark('shore.radio',0,7,'Radio','Recover the field radio','بازیابی رادیوی صحرایی','Recover radio','برداشتن رادیو')
mark('shore.medkit',5,17,'Medic','Find the trauma kit','پیدا کردن کیت درمان','Take field kit','برداشتن کیت')
mark('shore.cache',-1,30,'Cache','Collect weapons from the cache','برداشتن سلاح از صندوق','Equip weapons','مسلح شدن')
mark('shore.reach_relay',3,73,'Airman','Reach the injured airman at the relay','رسیدن به خلبان زخمی در ایستگاه رله','Investigate signal','بررسی سیگنال')
mark('forest.map',-9,91,'Map','Collect the forest map','برداشتن نقشه جنگل','Take route map','برداشتن نقشه')
mark('forest.patrol',6,117,'Radio','Observe the outpost patrol','زیر نظر گرفتن گشت پایگاه','Intercept patrol','شنود گشت')
mark('forest.disruptor',-6,147,'Jammer','Disable the communications jammer','از کار انداختن مختل‌کننده','Shut down','خاموش کردن')
mark('forest.free_eldraski',8,164,'Eldraski','Free Dr. Eldraski','آزاد کردن دکتر الدراسکی','Release restraints','باز کردن دست‌بند')
mark('forest.trace',2,176,'Radio','Reconstruct the erased transmission','بازسازی پیام حذف‌شده','Echo Trace','پژواک')
mark('escape.smoke',-5,196,'Flare','Deploy smoke at the river path','ایجاد پوشش دود در مسیر رودخانه','Deploy smoke','پرتاب دودزا')
mark('escape.cave',0,224,'Map','Navigate the river cave','گذر از غار رودخانه','Mark exit','علامت خروج')
mark('escape.scout',7,247,'Tracker','Disable the scout beacon','غیرفعال کردن ردیاب دیده‌بان','Cut signal','قطع سیگنال')
mark('escape.extract',-4,278,'Flare','Signal extraction at the river','ارسال علامت خروج کنار رودخانه','Light flare','روشن کردن منور')

patrol('beach.a',-4,46,6,43)
patrol('beach.b',11,60,1,64)
patrol('ridge.a',-12,107,-3,102)
patrol('station.a',9,137,1,131)
patrol('station.b',-8,153,0,143,True)
patrol('station.c',14,161,0,157)
patrol('river.a',4,203,-6,209)
patrol('river.b',1,234,-5,236,True)
patrol('river.c',-11,256,7,262)
patrol('river.d',11,267,2,272)

source=(RES.parent/'Scripts/Story/CampaignContent.cs').read_text()
catalog=re.findall(r'new CampaignMission\("(.*?)",(\d),"(.*?)","(.*?)","(.*?)",new\[\]\{(.*?)\}',source)
title=['Shore Landing','Fog Forest','Forest Escape','Ridge Rally','Silent Convoy','Relay Station','Perimeter',
       'Ash Archive','The Witness','Broken Command','Shadow Signal',"Crow's Tribunal",'Core Descent','Last Transmission','Last Signal']
missions=[dict(id=m[0],chapter=int(m[1]),en=title[i],fa=m[2],premise=m[3],location=m[4],ids=json.loads('['+m[5]+']')) for i,m in enumerate(catalog)]
assert len(missions)==15
assert [p['id'] for p in targets]==sum([m['ids'] for m in missions[:3]],[])
choices=[]
for data in re.findall(r'new CampaignChoice\((.*?)\)',source):
    v=json.loads('['+data+']')
    choices.append(dict(zip(['id','question','a','b','trustA','trustB','evidenceA','evidenceB','survivorA','survivorB','stealthA','stealthB'],v)))
assert len(choices)==6

# Shoreline and supply trail.
place('Wreck',-5.3,12,149,1,2.18,3)
for i in range(24): place('Debris',R(-8.8,7),R(3,22),s=R(.21,1.1))
for x,z in [(8,11),(9,11),(-6,25),(-5,26),(1.6,30),(2.8,30),(-2,66),(7,81),(-8,89),(-7,89),(-7,90),(9,118),(6,162)]:
    place('Crate',x,z,9,1,.7,.88)
for x,z,a in [(8,14,2),(9,5,34),(12,24,60),(7,32,-28),(-8,34,135),(-7,48,31),(13,38,123),(7,51,-13),(10,57,21),(-5,62,49)]:
    place(pick(['Palm','Fan']),x,z,a,R(.91,1.34),.24,4)
for x,z,s in [(-6,22,2),(10,18,3),(7,9,1.65),(-6,37,1.72),(6,39,1.42),(-4,54,2.31),
              (8,62,2.3),(-9,68,1.9),(1,95,2.1),(-9,126,1.72),(8,125,2.24),(4,155,1.63),
              (5,172,1.4),(4,191,2.24),(-8,201,1.61),(11,251,1.94),(-6,253,1.5),(3,268,1.2)]:
    place('Basalt',x,z,None,s,.78,1.18)
for x,z,a in [(2,37,13),(2,53,-6),(-2,116,28),(1,143,0),(5,148,0),(-8,158,22),(-1,199,-4),(-2,242,5),(5,256,18)]:
    place('Bags',x,z,a,1,1.15,.94)
for x,z,a in [(9,32,5),(-4,98,79),(-5,132,15),(-3,183,69),(8,241,38)]:
    place('Trunk',x,z,a,1,.85,.91)
for x,z,a in [(10,70,0),(-12,50,-18),(10,139,-30),(-12,155,25),(9,258,-12)]:
    place('Watch',x,z,a,1,1.68,5)
for x,z in [(-3,77),(-11,142),(13,174),(-10,274)]:place('Mast',x,z,153,1,.8,2)
for x,z,a in [(3,78,177),(-11,134,110),(8,169,181),(-3,178,143),(-12,264,162)]:
    place('Cabin',x,z,a,1,2.62,3)
for x,z,a in [(-10,83,36),(5,139,0),(13,151,8),(-13,167,63),(9,193,23)]:
    place('Shelter',x,z,a,1,2.37,2.64)
for j in range(10):
    z=210+j*3.1
    for s in [-1,1]:
        place('Granite',s*9.87,z,None,6,.87,1.1,-1.8)
        place('Basalt',s*7.8,z,None,R(2.1,3.3),.85,1.2)
    place('Granite',0,z,None,7.48,0,0,5.32+R(-.31,.28))


def dist(x,z,p,q):
    u,v=q['x']-p['x'],q['z']-p['z']
    t=max(0,min(1,((x-p['x'])*u+(z-p['z'])*v)/max(.001,u*u+v*v)))
    return hypot(x-p['x']-t*u,z-p['z']-t*v)


def route(x,z):
    return min(dist(x,z,p,q) for p,q in zip(targets,targets[1:]))


def clear(x,z):
    if min([dist(x,z,p,dict(x=p['x2'],z=p['z2'])) for p in enemies])<1.4: return False
    return not any(hypot(x-p['x'],z-p['z'])<p['r']+1.23 for p in props if p['r'])


for side in [-1,1]:
    for z in range(-12,304,4):
        if side==-1 and z<53: continue
        place(pick(['Ridge','Granite','Basalt']),side*R(22.4,27),z,None,R(4,7),0,0,-.67)
        place('Ridge',side*R(41,82),z,None,R(12,28),0,0,-4)
        if z<50: place('Palm',side*R(14,18),z,None,R(1,2))
        else:
            for i in range(2):place(pick(['Kapok','Fan']),side*R(16,23),z+R(-2,2),None,R(1,1.5))
for i in range(132):
    x,z=R(-16,16),R(65,278)
    if 207<z<239 or route(x,z)<2.65 or not clear(x,z): continue
    if 128<z<174 and abs(x)<11:continue
    if i%4==0:place('Reef',x,z,None,R(1.1,2.04),.82,.58)
    else:place(pick(['Kapok','Fan','Palm']),x,z,None,R(.66,1.18),.27,4)
for i in range(1270):
    x,z=R(-19,19),R(1,284)
    if 207<z<240 or (x<5 and z<36) or (x<-7 and z<54) or route(x,z)<1.61: continue
    if i%6==0: place('Reef',x,z,None,R(.18,.73))
    else: place('Fern' if i%2 else 'Reeds',x,z,None,R(.48,1.37) if z>61 or x>8 else R(.23,.64))
for i in range(13):
    place('Reef',R(-19,-9),R(-14,52),None,R(.51,2.76),0,0,-.21)
for x in [-46,-18,6,31,49]:place('Ridge',x,323,None,R(15,31))

from fieldkit import dress
dress(place)
layout=dict(targets=targets,enemies=enemies,props=props,missions=missions,choices=choices)
(RES/'Landing.json').write_text(json.dumps(layout,ensure_ascii=False,indent=1)+'\n')
print(len(targets),'sites',len(props),'placements',len(enemies),'patrols')