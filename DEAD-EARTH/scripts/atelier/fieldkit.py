"""Chapter 01 set dressing. Coordinates use the same unit and naming scheme as Landing.json."""
import random
from math import sin,cos,pi
from geometry import Part,export,tint

frame='343d3b'
iron='192123'
web='68614a'
brass='b6ad85'
amber='f16a21'


def fieldkit():
    p=Part('Triage')
    p.panel(frame,(0,.89,0),(2.1,.068,.81))
    for s in [-1,1]:
        for z in [-.32,.32]:p.rod(iron,(.86*s,.86,z),(.94*s,.01,z),.036)
        p.rod(web,(s*.83,.31,-.33),(s*.83,.31,.33),.036)
    p.panel('d2c9ab',(-.11,.939,.08),(.49,.011,.32),0)
    for i in range(5):
        x=.29+i*.145
        p.rod('dbceaf',(x,.92,.124),(x,1.143,.124),.059,n=8)
        p.rod('c67636' if i%2 else frame,(x,1.141,.124),(x,1.18,.124),.048,n=8)
        p.rod('98402a',(x,1.02,.124),(x,1.08,.124),.06,n=8)
    p.panel('94977b',(-.669,1.002,-.02),(.448,.163,.503))
    p.panel('cc4222',(-.669,1.089,-.02),(.059,.016,.21),0)
    p.panel('cc4222',(-.669,1.09,-.02),(.21,.015,.059),0)
    export(p)
    p=Part('Walkway')
    for i in range(19):
        z=-1.91+i*.211
        p.panel(tint('766453',random.uniform(.73,1.03)),(0,-.018,z),(4.8,.076,.202),.12)
        for s in [-1,1]:
            if i%4<2:p.panel('c48546',(s*2.26,.022,z),(.174,.01,.196),0,4)
            p.rod('414542',(s*1.822,.014,z),(s*1.822,.026,z),.018,n=5)
    export(p)
    p=Part('Portal')
    for s in [1,-1]:
        p.rings('504d42',[(-.45,2.2,1.9,s*6.8,0),(2,2.42,1.83,s*6.82,-.8),
             (4,2.22,2.26,s*5.84,.52),(6,2.54,1.86,s*4.16,.44),(7.7,1.92,1.8,s*4.005,.519)],9,.8,.13)
        p.rod('655f53',(s*6.2,5.32,0),(s*3,6,0),1.38,1.56,9)
    p.rod('595343',(-3.5,5.635,.5),(3.37,5.854,.2),1.38,1.68,8)
    for i in range(11):
        x=-4.05+.72*i
        p.rod('465041',(x,6.48,.27),(x,6.91+.328*sin(i),.48),.932,.685,7)
    export(p)
    p=Part('Diesel')
    for i in [-1,1]:
        p.rod(iron,(-.062,.194,.324*i),(.177,.194,.324*i),.18,n=12)
        for j in [-1,1]:
            p.rod(frame,(.612*j,.17,.356*i),(.612*j,1.042,.356*i),.034)
            p.rod(frame,(.612*i,.64+j*.4,-.356),(.612*i,.64+j*.4,.356),.036)
            p.rod(frame,(-.612,.64+j*.4,.356*i),(.612,.64+j*.4,.356*i),.034)
    p.panel('a2632a',(0,.896,0),(1.21,.246,.693))
    p.panel(iron,(-.231,.558,0),(.587,.456,.548))
    p.panel('61665a',(.317,.544,0),(.46,.47,.561))
    p.rod(iron,(-.28,1.002,.18),(-.28,1.073,.18),.084,n=8)
    for k in range(7):p.panel(frame,(-.431+k*.063,.55,.282),(.032,.341,.06),0,4)
    for a in [-1,1]:
        p.rod(iron,(.331+.097*a,.583,.273),(.331+.097*a,.583,.313),.075,n=8)
        p.rod(brass,(.331+.097*a,.583,.311),(.331+.097*a,.583,.318),.053,n=8)
    export(p)
    p=Part('Buoy')
    p.rod('343636',(0,-.096,0),(0,1.352,0),.055,.045,n=8)
    for y in [.15,.37,.72,1.1]:p.rod('d47541',(0,y,0),(0,y+.075,0),.063,n=8)
    p.panel(frame,(0,1.17,0),(.63,.34,.067))
    for a in [1,-1]:
        p.panel(amber,(0,1.17,.042*a),(.56,.28,.02))
        for k in [-.11,.07]:p.rod(iron,(k-.065,1.074,.06*a),(k+.047,1.271,.06*a),.038,n=4)
    p.rod(iron,(0,1.34,0),(0,1.411,0),.094,n=8)
    p.rod('ffb052',(0,1.41,0),(0,1.51,0),.069,.061,n=8)
    export(p)
    p=Part('Flood')
    for i in range(3):
        a=i*pi*2/3
        p.rod(frame,(.748*sin(a),0,.748*cos(a)),(0,1.44,0),.047)
    p.rod(iron,(0,.15,0),(0,4.23,0),.049)
    p.rod(frame,(-.68,4.25,0),(.68,4.25,0),.061)
    for s in [-1,1]:
        p.panel(frame,(.393*s,4.48,0),(.711,.485,.31))
        p.panel('f8dfab',(.393*s,4.47,.162),(.592,.361,.04))
        for k in range(4):p.panel('bfb98b',(.393*s,4.36+k*.08,.187),(.574,.012,.01),0,4)
    export(p)
    p=Part('Rib')
    # Dripping clusters joined to the cave roof.
    for i in range(19):
        x=random.uniform(-2.2,2.2);z=random.uniform(-1.82,1.82); length=random.uniform(.35,2.97)
        p.rod(tint('6d6556',random.uniform(.64,1.04)),(x,0,z),(x+.137,-length,z-.03),length*.265,.017,n=7)
    export(p)
    p=Part('Rack')
    for a in [-1,1]:
        for b in [-1,1]:p.rod(iron,(.782*a,0,.286*b),(.782*a,1.96,.286*b),.04,n=4)
    for i in range(4):
        p.panel(frame,(0,.22+.54*i,0),(1.66,.083,.62),0)
        if i==3:continue
        for j in [-.52,0,.52]:
            p.panel('66664a' if j else '484944',(j,.402+.54*i,0),(.449,.3,.479))
            p.panel('272d2c',(j,.5+.54*i,.24),(.451,.081,.02),0,4)
            p.panel('cdb880',(j,.388+.54*i,.244),(.207,.056,.012),0,4)
    export(p)
    p=Part('Flotsam')
    for i in range(9):
        z=random.uniform(-1.81,1.43);x=random.uniform(-.484,.494);length=random.uniform(.32,1.7)
        p.rod(tint('877058',random.uniform(.69,1.12)),(x,.034,z),(x+.241,.051,z+length),.074,.024,5)
        for j in range(3):
            side=j*.36-.51
            p.face('9d896c',(x,.01,z),(x+side,.014,z+.41),(x+side*.75,.035,z+.682),both=True)
    export(p)
    p=Part('Barrels')
    for i,(x,z) in enumerate([(-.38,0),(.37,0),(-.016,.629)]):
        p.rod(['704232','4f584b','414a4b'][i],(x,.032,z),(x,.941,z),.297,n=14)
        for y in [.029,.316,.643,.915]:p.rod(iron,(x,y,z),(x,y+.041,z),.309,n=14)
        p.rod('bfac68',(x,.758,z),(x,.838,z),.301,n=14)
        p.rod(frame,(x+.163,.932,z),(x+.163,.973,z),.048,n=6)
    export(p)
    p=Part('Bromeliad')
    for i in range(24):
        a=i*2.4;length=.25+i*.026;height=1.08-i*.033
        def at(t,w,h):return (sin(a)*length*t+cos(a)*w,h,cos(a)*length*t-sin(a)*w)
        color=tint('994027' if i<7 else '46724b',random.uniform(.62,1.3))
        for s in [-1,1]:
            p.face(color,(0,0,0),at(.4,0,height*.84),at(.4,s*.067,height*.72),both=True)
            p.face(color,at(.4,0,height*.84),at(.4,s*.067,height*.72),at(1,0,height),both=True)
    export(p)


def dress(put):
    for x,z in [(3,72),(3,76),(3,80),(8,161),(8,165),(8,169)]:put('Walkway',x,z,0)
    put('Portal',0,207.6,180);put('Portal',0,238.2,0)
    for x,z in [(6.2,19),(-2,80),(10,164)]:put('Triage',x,z,182,1,.62,.97)
    for x,z in [(5,79),(-8,148),(10,193)]:put('Diesel',x,z,132,1,.56,1.05)
    for x,z in [(-.96,7.94),(4.73,15.52),(-2.22,31),(5.08,72),(-8,93),(3,141),(-4,197),(2.44,212),(-3.12,231),(9,246),(-2.53,278)]:
        put('Buoy',x,z,185,1,.12,1.51)
    for x,z in [(-6.7,42),(6.8,65),(-3.5,132),(13.05,159),(-5.42,172),(3.51,238)]:put('Flood',x,z,205,1,.16,4.63)
    for x,z in [(-12,139),(9,173),(3,81)]:put('Rack',x,z,165,1,.73,1.82)
    for x,z in [(8,17),(10,55),(-10,131),(-10,150),(14,166),(-11,272)]:put('Barrels',x,z,122,1,.65,.94)
    for i in range(8):put('Flotsam',-7.64+sin(i*1.74),2+i*5.72,5+i*4)
    for i in range(9):put('Rib',2.55*cos(i*2.5),211+i*3.15,28*i,.9,0,0,5.64)
    for z in range(18,279,7):
        if 208<=z<=239:continue
        put('Bromeliad',(1 if z%2 else -1)*(8+6.16*abs(sin(z))),z,z*12,1.26)


if __name__=='__main__':
    random.seed(866)
    fieldkit()