"""Modular island library. Bake repeated foliage to single surfaces for instancing."""
from geometry import *

R=random.uniform
pick=random.choice
black,steel,olive,brass,red,white = '1c2427','475153','606347','b2a677','eb4920','dedcc9'


def vector(a, d, y): return (sin(a)*d, y, cos(a)*d)


def rock(k,height,base):
    item=Part(k)
    rows=[(-.09,1,1),(.19,1,.98),(.62,.81,.74),(.91,.58,.61),(1,.29,.34)]
    item.rings([tint(base,t) for t in [.55,.62,.81,.95,1.09]],
               [(h*height,a,b,R(-.13,.13),R(-.14,.14)) for h,a,b in rows],9,.79,.19)
    return item


def blade(item,origin,a,l,w,up,drop,c, palm=False):
    def at(t,s,d=0):
        breadth=(.18+max(0,sin(pi*t))**.55)*w
        x,y,z=origin
        return (x+sin(a)*l*t+cos(a)*breadth*s, y+up*t-drop*t*t+d, z+cos(a)*l*t-sin(a)*breadth*s)
    if palm:
        item.rod('706541',origin,at(.48,0),.05,.023,4)
        for j in range(12):
            t=j/12
            for s in [-1,1]:
                end=min(1.06,t+.19)
                item.face(tint(c,R(.8,1.26)),at(t,0),at(t+.1,0),at(end,s,-R(.08,.41)),
                          at(end-.054,s*.92,-.24),both=True)
    else:
        for s in [-1,1]:
            item.face(tint(c,.79 if s==1 else 1.02),origin,at(.46,s,-w*.43),at(.52,0),both=True)
            item.face(c,at(.52,0),at(.46,s,-w*.43),at(.8,s*.77,-w*.35),at(1,0),both=True)


def plants():
    for k in range(2):
        p=Part(['Palm','Fan'][k]); h=6+k*2
        rings=[]
        for i in range(10):
            t=i/9; r=.22*(1-.34*t)+.21*(i==0)
            rings.append((t*h,r,r,t*t*1.8,sin(t*pi)*.51))
        p.rings([tint('645040',R(.72,1.23)) for i in rings],rings,8,jitter=.09)
        top=(1.8,h,0)
        for i in range(14):
            a=i*2.41; t=i/14
            blade(p,top,a,R(2.65,4.62)-t*.74,R(.44,.61),t*4.8+R(.1,.71),R(1.5,2.7),
                  pick(['4a6535','3c5b37','546a3e','354932','70824a']),True)
        for i in range(7): p.orb('675030',vector(i,.27,-.18) + np.array(top),(.22,.33,.21),6,4)
        export(p)
    p=Part('Kapok')
    p.rings('4b4536',[(-.2,1.05,.85),(.64,.51,.58),(2,.34,.41,-.1),(4,.28,.26,.25),(7,.18,.21,0,-.32),(11,.11,.09)],8,jitter=.16)
    for i in range(6):
        p.rod('534535',(0,1.4,0),vector(i,1.32,-.05),.26,.1)
        a=i*2.33
        tip=vector(a,R(1.91,3.3),R(7,10))
        p.rod('4e4937',(0,tip[1]-2,0),tip,.231,.07,6)
        p.orb(pick(['354935','405940','304933']),tip,(2.62,1.92,2.63),7,4,.34)
        for j in range(12):
            blade(p,tip,j*2.4,R(2,3.84),.48,R(.28,2),1.42,pick(['3f5733','536838','607941']))
        p.rod('38522d',tip,(tip[0]+.04,tip[1]-R(2,6),tip[2]),.038,.016,4)
    export(p)
    p=Part('Fern')
    for i in range(16):
        blade(p,(0,0,0),i*2.35,R(.36,1.16),R(.09,.22),R(.6,1.75),R(.37,.74),pick(['446536','709448','406237','4a6d42','6b8047']))
    export(p)
    p=Part('Reeds')
    for i in range(26):
        x,z=R(-.61,.61),R(-.61,.61)
        p.face(pick(['5f784b','657345','8e9454','495e39','7c7d4c']),(x-.043,-.04,z),(x+.025,-.04,z),
               (x+R(-.21,.18),R(.18,.63),z+R(-.12,.12)),both=True)
    export(p)


def cases():
    for k,c in [('Crate',olive),('Medic','de6937'),('Cache','676760')]:
        p=Part(k)
        p.panel(c,(0,.44,0),(1.36,.84,.926),.11)
        p.panel(tint(c,.67),(0,.782,0),(1.388,.132,.958),.3)
        for s in [-1,1]:
            p.panel(black,(s*.51,.433,0),(.079,.879,.98),.07)
            p.panel(steel,(s*.51,.672,-.496),(.102,.149,.045),.17)
            p.panel(black,(s*.51,.659,.496),(.102,.123,.045),0)
            for z in [-.464,.464]:
                p.panel(white,(0,.425,z),(.126,.401,.023) if k=='Medic' else (.18,.04,.018),0)
                p.panel(white,(0,.425,z),(.401,.126,.025) if k=='Medic' else (.412,.075,.019),0)
        export(p)
    for k in ['Radio','Jammer','Flare','Map','Tracker']:
        p=Part(k)
        p.panel(olive,(0,.273,0),(.863,.565,.642),.21)
        p.panel(black,(0,.569,0),(.872,.08,.662))
        if k=='Map':
            p.panel('e8e0bd',(0,.626,0),(.754,.022,.527))
            p.panel('976b53',(0,.643,.06),(.524,.023,.028))
            p.rod(white,(-.328,.63,.274),(-.328,.63,-.267),.066)
        elif k=='Flare':
            for i in range(3):
                p.rod(steel,(i*.15-.15,.56,0),(i*.15-.15,.94,0),.069)
                p.rod('e74822',(i*.15-.15,.763,0),(i*.15-.15,.822,0),.073)
        else:
            p.panel(steel,(0,.78,0),(.631,.32,.372))
            p.panel(black,(0,.797,.181),(.55,.219,.048))
            p.panel('82c5b5',(.063,.83,.211),(.227,.087,.012),0)
            for i in range(5): p.rod(brass,(-.227+i*.079,.737,.18),(-.227+i*.079,.737,.237),.022)
            p.rod(steel,(.23,.887,0),(.263,1.86,0),.025,.011)
            p.orb(red,(.263,1.86,0),(.037,.043,.037),6,4)
            if k!='Radio':
                for i in range(5):p.rod(black,(-.239+i*.081,.88,0),(-.239+i*.081,1.38+i*.17,0),.028,.017)
        export(p)
    p=Part('Bags')
    for i in range(3):
        for j in range(4):
            x=j*.74-1.15+.16*(i%2)
            p.orb(pick(['807558','696448','918467']),(x,.177+i*.285,R(-.09,.09)),(.46,.201,.37),8,5,.11)
    export(p)
    p=Part('Trunk')
    p.rod('65503a',(-2.7,.28,0),(2.3,.39,0),.33,.27,10)
    p.rod('503a28',(1.1,.38,0),(.72,1.052,-.38),.15,.083,7)
    p.rod('968359',(2.3,.39,0),(2.31,.39,0),.22,n=10)
    export(p)


def buildings():
    t=Part('Mast')
    for i in range(3):
        for j in range(6):
            a=i*tau/3; b=(i+1)*tau/3
            start=vector(a,1-.11*j,j*2); end=vector(a,.89-.11*j,j*2+2)
            c=steel if j%2==0 else '91462f'
            t.rod(c,start,end,.081,.066,5)
            t.rod(c,end,vector(b,1-.11*j,j*2),.037,n=4)
            t.rod(c,end,vector(b,.89-.11*j,j*2+2),.046,n=4)
    t.rod(black,(0,11,0),(0,14,0),.061)
    t.orb(red,(0,14,0),(.121,.19,.121))
    for i in [-1,1]:t.panel(white,(i*.42,11,0),(.31,1.66,.21))
    t.rod(brass,(0,8,0),(0,8.433,1),.18,.82,12)
    export(t)
    t=Part('Watch')
    for s in [-1,1]:
        for k in [-1,1]:
            t.rod(steel,(s*1.69,0,k*1.69),(s*1.23,7,k*1.23),.126,n=4)
            t.rod(steel,(s*1.69,0,k*1.69),(-s*1.33,4.78,k*1.34),.072,n=4)
            t.rod(steel,(s*1.69,0,k*1.69),(s*1.33,4.78,-k*1.34),.072,n=4)
            t.rod(steel,(s*1.33,4.78,k*1.33),(s*1.33,7,k*1.33),.068,n=4)
            t.panel(black,(s*1.32,5.25,k*.78),(.11,.912,1.48),0)
            t.panel(olive,(s*.78,5.25,k*1.32),(1.47,.912,.11),0)
        t.panel(steel,(0,6.71,s*1.34),(1.22,.42,.24),0)
        t.panel('ffe0a5',(0,6.71,s*1.49),(1.03,.29,.05),0)
    t.panel(steel,(0,4.73,0),(3.62,.22,3.62),0)
    t.panel(black,(0,7,0),(3.42,.19,3.42),0)
    export(t)
    p=Part('Cabin')
    p.panel('585f56',(0,1.385,0),(4.75,2.75,4.1),0)
    for i in [-1,1]:
        for s in [-1,1]:
            p.panel(black,(s*2.34,1.44,i*2.03),(.16,2.88,.15),0)
            p.panel(black,(s*2.388,1.64,i*.95),(.109,.96,1.55),0)
            p.panel('384d55',(s*2.443,1.64,i*.95),(.056,.77,1.34),0)
            p.panel(black,(s*2.462,1.64,i*.95),(.06,.76,.067),0)
        for x in range(-12,13): p.panel(steel,(x*.184,1.334,i*2.051),(.046,2.68,.052),0,4)
        p.panel(black,(0,1.17,i*2.11),(1.37,2.33,.094),0)
        p.panel('474c44',(0,1.126,i*2.157),(1.15,2.185,.04),0)
        p.panel('eaae5f',(0,2.47,i*2.104),(.87,.12,.17),0)
        p.panel(black,(.35,1.092,i*2.205),(.19,.33,.105),0)
    p.panel(black,(0,2.79,0),(5.28,.19,4.61),0)
    export(p)
    p=Part('Shelter')
    for s in [-1,1]:
        p.panel(olive,(s*2,.91,0),(.134,1.81,5),0)
        p.face('69694f',(s*2,1.82,-2.51),(s*2,1.82,2.51),(0,2.91,2.54),(0,2.91,-2.54),both=True)
        for q in [-1,1]:
            p.face('585940',(0,2.91,q*2.5),(s*2,1.82,q*2.5),(0,1.82,q*2.5),both=True)
            p.panel(olive,(s*1.47,.91,q*2.5),(1.07,1.82,.11),0)
        for z in [-2.52,0,2.52]:
            p.rod(black,(s*2.03,1.851,z),(0,2.96,z),.044)
            p.rod(black,(s*2.03,1.851,z),(s*2.03,0,z),.044)
    export(p)


def wreck():
    t=Part('Wreck')
    t.rings(['181d1f','303a36','383f39','242c2b','202324','35413d'],[(.06,.89,1.88,0,.16),(.51,1.196,2.814,0,.31),
           (1.23,1.42,3.36,0,.37),(1.54,1.413,3.33,0,.38),(2.48,1.308,2.87,0,.147),(2.758,1.156,2.04)],14,.72,.048)
    for s in [-1,1]:
        t.face('182e3a',(s*.061,1.518,3.802),(s*1.181,1.58,3.357),(s*1.114,2.574,2.717),(s*.061,2.579,3.134),both=True)
        t.rod(black,(s*.04,1.54,3.844),(s*.04,2.602,3.092),.068)
        t.panel('141b1d',(s*1.391,1.422,.381),(.15,1.891,2.32),.33)
        t.panel('36505a',(s*1.372,1.981,2.15),(.094,.853,1.18))
        t.panel(steel,(s*1.43,1.36,-1.536),(.116,1.769,1.33),0)
        t.panel('263332',(s*1.439,1.7,-1.556),(.128,.944,.919))
        t.rod(steel,(s*.81,2.87,1.377),(s*.81,2.87,-1.866),.478,n=13)
        t.rod(black,(s*.81,2.87,1.38),(s*.81,2.87,1.41),.369,n=12)
        t.rod(steel,(s*.81,2.87,-1.789),(s*.913,2.82,-2.513),.362,.312,10)
        for q in [-1,1]:
            t.rod(steel,(s*1.08,.72,q*1.76),(s*1.6,.012,q*2.03),.091)
            t.rod(black,(s*1.46,.108,q*2.03),(s*1.74,.108,q*2.03),.411,n=13)
        t.rod(brass,(s*1.17,.392,-1.794),(s*1.17,.392,1.876),.062)
    t.rod(steel,(0,1.521,-2.24),(.52,2.21,-6.07),.861,.341,9)
    t.rod(black,(.54,2.2,-6.07),(.583,2.28,-6.827),.338,.31)
    t.rod(black,(0,2.709,-.235),(.03,3.78,-.264),.174)
    for i in range(4):
        t.rod(steel,(0,3.569,-.275),vector(i*1.56+.48,.77,3.62),.146)
        if i!=0:t.rod(black,vector(i*1.56+.48,.77,3.62),vector(i*1.56+.48,3.3+i*.73,3.108-i*.61),.197,.122,4)
    p=Part('Wreck');p.append(t,(0,.18,0),tilt=-.346)
    export(p)
    t=Part('Debris')
    for i in range(7):
        a=R(0,tau); b=R(.1,.79)
        t.face(pick([black,steel,olive,brass]),vector(a,b*.47,0),vector(a+.35,b*1.7,.045),vector(a+1,b,.194),both=True)
    export(t)


if __name__=='__main__':
    plants(); cases(); buildings(); wreck()
    export(rock('Basalt',1.27,'686868'))
    export(rock('Reef',.7,'6d6c60'))
    export(rock('Ridge',1.86,'3a493f'))
    export(rock('Granite',1.321,'514f4a'))