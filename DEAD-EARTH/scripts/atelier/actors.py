"""Original field operators. Joint offsets are shared with both runtime players."""
from geometry import *

ink, black, buckle, seam, silver = '13191c','20282a','4b5150','353b39','95a59b'
strap, field, rescue, bright = '4e5043','6a6a55','cd4624','ff632e'


def firearm(pistol=False):
    gun=Part('K9' if pistol else 'AR4')
    gun.panel(ink,(0,0,0),(.052,.135,.079))
    for j in range(6):
        gun.panel(seam,(0,-.052+j*.012,-.009),(.056,.004,.06),0,4)
    if pistol:
        gun.panel(black,(0,.084,.06),(.05,.066,.23))
        gun.panel(buckle,(0,.104,.06),(.051,.03,.22))
        gun.panel(ink,(0,.127,.145),(.009,.027,.018),0,4)
        gun.rod(ink,(0,.098,.15),(0,.098,.184),.017)
        return gun
    gun.rod(ink,(0,.09,-.295),(0,.09,.75),.027,n=9)
    gun.panel(seam,(0,.088,-.22),(.068,.077,.167))
    gun.panel(ink,(0,.05,-.3),(.063,.16,.029))
    gun.rod(black,(0,-.005,-.287),(0,.066,-.105),.027)
    gun.panel(black,(0,.082,.048),(.084,.101,.265))
    gun.panel(seam,(0,.112,.065),(.093,.056,.25))
    gun.panel(black,(0,.087,.338),(.076,.099,.32),.29)
    gun.panel(buckle,(0,.01,.123),(.055,.159,.081))
    gun.panel(black,(0,-.093,.129),(.057,.097,.084))
    gun.panel(ink,(0,-.135,.129),(.06,.033,.087))
    for x in [-.027,.027]:
        for z in [.102,.123,.144]: gun.panel(ink,(x,-.045,z),(.004,.136,.005),0,4)
    for j in range(12):
        gun.panel(buckle,(0,.14,.18+j*.027),(.061,.013,.012),0,4)
        for x in [-.037,.037]: gun.panel(ink,(x,.11,.2+j*.025),(.006,.02,.016),0,4)
    gun.panel(ink,(0,.151,.042),(.068,.036,.093))
    gun.rod(ink,(0,.198,-.044),(0,.198,.135),.043,n=12)
    for z in [-.047,.09]: gun.rod(buckle,(0,.198,z),(0,.198,z+.025),.049,n=12)
    gun.rod('285359',(0,.198,-.047),(0,.198,-.05),.036,n=10)
    gun.rod(black,(0,.09,.66),(0,.09,.77),.036,n=8)
    gun.panel(ink,(0,.135,.516),(.021,.125,.038))
    gun.panel(black,(0,.053,.438),(.072,.08,.089))
    gun.rod(silver,(.03,.054,.4),(.03,.054,.485),.012)
    return gun


def head(h,guard,scientist,pilot,kind):
    skin,hair={
        'Cypher':('a67352','412f21'),'Medix':('704837','181a1b'),
        'Blaze':('c3906b','855431'),'Shadow':('9e7259','251e1d'),
        'Crow':('c68d6c','8b8375'),'Marlowe':('cfa583','d3d2be'),
        'Eldraski':('d5a280','746b60')
    }.get(kind,('b47758','201b1b'))
    h.rings(skin,[(-.013,.065,.064,0,.041),(.035,.085,.093,0,.031),(.094,.104,.106,0,.015),
                  (.16,.097,.112),(.211,.088,.097),(.244,.057,.066)],n=16,power=.79)
    if not guard and kind!='Shadow':
        h.rings(tint(hair,1.15),[(-.02,.048,.044,0,.076),(-.002,.074,.069,0,.05),
                (.03,.087,.077,0,.048),(.057,.092,.084,0,.035)],12,.75,.06)
        h.panel('603e32',(0,.045,.124),(.054,.007,.011),.14)
        h.rings(skin,[(.071,.022,.012,0,.123),(.082,.019,.02,0,.122),(.134,.009,.008,0,.115)],7)
        h.rings(hair,[(.152,.103,.111,0,-.01),(.204,.111,.124,0,-.004),(.251,.098,.111),(.278,.05,.06)],16,.85,.1)
        for j in range(21 if kind not in ('Medix','Blaze','Crow','Marlowe') else 0):
            x=random.uniform(-.095,.094)
            z=random.uniform(-.042,.092)
            h.rod(tint(hair,random.uniform(.95,1.4)),(x,.205,z),(x-.021,.277-2.8*x*x,z+.024),.03,.003,4)
    else:
        h.rings(ink,[(-.028,.087,.088,0,.03),(.038,.111,.122,0,.026),(.074,.115,.133,0,.011),(.116,.106,.123)],12)
    for s in [-1,1]:
        h.orb(skin,(s*.098,.09,-.004),(.021,.038,.022),7,5)
        if not guard:
            h.panel('542e24',(s*.044,.111,.114),(.049,.017,.011))
            h.panel('b9ae96',(s*.044,.11,.12),(.03,.008,.006),0)
            h.panel(ink,(s*.041,.11,.124),(.011,.009,.004),0)
            h.rod(hair,(s*.018,.127,.122),(s*.073,.138,.11),.009,.007)
        if not scientist and kind!='Crow':
            h.panel(ink,(s*.109,.109,-.009),(.054,.119,.085),.25)
            h.panel(seam,(s*.131,.109,-.007),(.019,.089,.06))
            h.rod(ink,(s*.119,.124,-.025),(s*.095,.24,-.025),.012)
            h.rod('111619',(s*.095,.24,-.025),(s*.042,.283,-.025),.018)
            h.rod(black,(s*.042,.283,-.025),(0,.29,-.025),.018)
        if guard or scientist or kind=='Shadow':
            h.panel(black,(s*.056,.12,.122),(.102,.063,.024),.4)
            h.panel('9b552f' if guard else '426660' if kind=='Shadow' else '526268',(s*.054,.124,.135),(.089,.042,.013),.2)
    if kind=='Crow':
        h.rings('232b34',[(.164,.119,.126),(.202,.131,.151),(.272,.17,.166,0,.025),(.291,.153,.134,0,.048)],n=16)
        h.rings('b39a67',[(.175,.133,.154),(.187,.134,.155)],n=16)
        h.panel(ink,(0,.162,.13),(.242,.023,.16),.46,12)
        h.orb('d4b278',(0,.227,.175),(.025,.031,.007))
    elif kind=='Shadow':
        h.rings('424a34',[(.164,.149,.134),(.244,.16,.142),(.291,.141,.156),(.326,.085,.094)],12,jitter=.13)
        for i in range(20):
            a=.65+i*.265
            h.rod(random.choice(['525339','464a31','696347']),(sin(a)*.143,.241,cos(a)*.16),
                  (sin(a)*.171,random.uniform(-.043,.174),cos(a)*.189),.03,.011,4)
    elif kind=='Blaze':
        for s in [-1,1]:
            h.panel(ink,(s*.056,.209,.12),(.116,.067,.036))
            h.panel('cf8f4e',(s*.054,.211,.14),(.091,.047,.022))
    if not scientist and kind!='Crow':
        h.rod(black,(-.126,.08,.01),(-.107,.038,.132),.006)
        h.rod(ink,(-.107,.038,.132),(-.055,.038,.143),.01,.013)
    if guard or pilot:
        h.rings('725745' if guard else '7b8586',[(.145,.144,.151),(.207,.141,.157),(.272,.12,.128),(.319,.067,.075)],12)
        h.rings(black,[(.14,.147,.157),(.167,.147,.157)],12)
        h.panel(buckle,(0,.22,.157),(.079,.084,.044))


def soldier(kind):
    guard=kind in ('Sentry','Warden')
    heavy=kind=='Warden'
    scientist=kind in ('Eldraski','Marlowe')
    pilot=kind=='Airman'
    top,kit,cloth,web,accent={
        'Ajax':('323d3e','3a403b','414a45','585e51',bright),
        'Airman':('ae5435','655f50','8a553c','837660','e1d9bc'),
        'Sentry':('797261','323637','786e5e','5b5141','da3120'),
        'Warden':('444443','634b3d','48403c','705244','e63922'),
        'Eldraski':('c7c6b6','a6a8a5','5d6261','7a8181','287d8b'),
        'Cypher':('435363','252f37','2b3844','566170','8ac9d4'),
        'Shadow':('3c4c37','424332','494933','75735c','b1ba8b'),
        'Medix':('747b70','617071','454e41','a49272','eb582b'),
        'Blaze':('52402d','65503a','4e422e','8a755c','efac45'),
        'Crow':('272d38','202535','252c35','48505c','d3ae73'),
        'Marlowe':('384147','c4c4c1','303339','342925','9a2c24'),
    }[kind]
    actor=Part(kind)
    hip=actor.part('Hips',(0,.936,0))
    hip.rings(cloth,[(-.14,.156,.11,0,-.002),(-.045,.197,.138,0,-.016),(.084,.177,.126)],12,.82)
    hip.rings(black,[(-.03,.202,.146,0,-.01),(.038,.199,.14,0,-.01)],12,.74)
    hip.panel(buckle,(0,0,.138),(.106,.054,.022),0)
    for s,side in [(-1,'R'),(1,'L')]:
        leg=hip.part('Thigh'+side,(s*.105,-.047,0))
        leg.rings(cloth,[(-.44,.076,.082,s*.037,.008),(-.387,.088,.096,s*.034,.017),(-.35,.079,.097,s*.03,.005),
                        (-.314,.092,.109,s*.03,.002),(-.172,.102,.11,s*.017,-.014),(-.087,.11,.117,s*.009,-.018),
                        (-.069,.107,.122,s*.007,-.02),(.036,.101,.112,0,-.025)],11,.88,.048)
        leg.panel(kit,(s*.11,-.205,0),(.061,.174,.148))
        leg.panel(web,(s*.139,-.155,0),(.026,.073,.152))
        leg.rings(black,[(-.325,.095,.111,s*.03),(-.295,.095,.112,s*.03)],9)
        leg.panel(ink,(s*.033,-.392,.085),(.132,.151,.059),.26)
        leg.panel(buckle,(s*.033,-.389,.11),(.109,.12,.027),.3)
        calf=leg.part('Calf'+side,(s*.035,-.409,.01))
        calf.rings(cloth,[(-.339,.053,.068),(-.29,.085,.079,0,-.03),(-.261,.068,.085,0,-.017),
                         (-.23,.077,.085,0,-.029),(-.11,.09,.099,0,-.024),(-.044,.069,.08),(.025,.072,.078)],10,.88,.04)
        calf.rings(ink,[(-.463,.073,.091,0,-.01),(-.394,.063,.092),(-.292,.067,.082,0,-.019),(-.262,.078,.093,0,-.02)],10)
        calf.rings(black,[(-.465,.076,.144,0,.046),(-.399,.075,.144,0,.047),(-.369,.071,.089,0,.022)],10,.58)
        calf.panel(ink,(0,-.46,.043),(.156,.039,.305))
        for j in range(4):
            calf.panel(seam,(0,-.363+j*.018,.077-j*.003),(.082,.007,.017),0)
        hip.panel(kit,(s*.193,-.038,-.062),(.09,.16,.128),.21)
        hip.panel(web,(s*.202,.009,-.064),(.092,.05,.133),.17)
    body=hip.part('Spine',(0,.022,0))
    body.rings(top,[(-.021,.168,.12),(.082,.196,.128),(.18,.163,.125),(.34,.23,.139),(.452,.265,.131),
                   (.517,.226,.116,0,-.007),(.546,.12,.101,0,-.008)],14,.76,.03)
    body.rod('825541',(0,.49,0),(0,.637,.013),.092,.076,10)
    body.rings(kit,[(.494,.153,.12),(.558,.137,.122),(.582,.106,.085)],12)
    head(body.part('Head',(0,.573,.031)),guard,scientist,pilot,kind)
    if kind in ('Crow','Marlowe'):
        body.rings(top,[(-.103,.221,.153),(.064,.194,.152),(.345,.219,.153),(.481,.237,.156)],12,.73)
        body.face('dbdfd6',(-.093,.488,.163),(0,.23,.171),(.093,.488,.163),both=True)
        body.rod(accent,(0,.485,.178),(0,.292,.173),.021,.034,4)
        for s in [-1,1]:
            body.rod(kit,(s*.152,.48,.148),(s*.008,.188,.179),.032,.007,4)
            body.panel(accent,(s*.191,.513,0),(.128,.024,.092))
        if kind=='Crow':
            for i in range(6):body.panel(['ba4e38','d2b64c','3b76a4'][i%3],(.077+(i%3)*.023,.324+(i//3)*.018,.164),(.021,.017,.006),0,4)
    elif scientist:
        body.panel(accent,(-.11,.343,.128),(.06,.09,.018))
        body.panel('ededdd',(-.11,.353,.142),(.045,.052,.008))
        body.rings(top,[(-.268,.279,.196,0,-.041),(.112,.202,.149)],12)
    else:
        body.rings(kit,[(.06,.199,.15),(.19,.204,.16),(.37,.223,.171),(.47,.219,.144)],12,.55)
        body.panel(ink,(0,.366,.17),(.237,.136,.018))
        for k in range(4):
            body.panel(web,((k-1.5)*.076,.205,.177),(.071,.155,.082))
            body.panel(kit,((k-1.5)*.076,.251,.21),(.073,.075,.026))
        for s in [-1,1]:
            body.rod(web,(s*.167,.37,.147),(s*.148,.537,0),.045)
            body.rod(kit,(s*.148,.537,0),(s*.151,.442,-.169),.049)
            body.panel(buckle,(s*.163,.415,.128),(.081,.071,.058),.13)
        pack=body.part('Pack',(0,.273,-.196))
        pack.panel(black,(0,0,0),(.397,.48,.212),.33,12)
        pack.panel(kit,(0,.064,-.064),(.374,.361,.228),.32,12)
        pack.panel(web,(0,-.09,-.158),(.31,.208,.113),.36,12)
        for y in [-.14,-.085,-.03,.049,.113]:
            pack.panel(tint(kit,.85),(0,y,-.213 if y<0 else -.18),(.302,.034,.023),.1)
            for s in [-1,0,1]:pack.panel(web,(s*.083,y,-.226 if y<0 else -.192),(.031,.036,.01),0,4)
        for s in [-1,1]:
            pack.panel(black,(s*.119,.003,-.202),(.038,.421,.035),.13)
            pack.panel(buckle,(s*.119,.028,-.221),(.046,.045,.015))
            pack.panel(ink,(s*.119,.028,-.228),(.032,.026,.007),0)
        pack.panel(ink,(0,.133,-.197),(.132,.072,.023))
        for x in [-.025,.005]:
            pack.rod(accent,(x-.008,.108,-.214),(x+.01,.157,-.214),.009,n=4)
        pack.panel(ink,(.193,.093,-.044),(.092,.269,.14))
        pack.panel(buckle,(.199,.158,-.053),(.095,.039,.148))
        pack.rod(ink,(.182,.188,-.031),(.229,.702,-.078),.009,.004)
        pack.rod(black,(.182,.178,-.03),(.191,.318,-.042),.018,.014)
        pack.rod(buckle,(-.193,-.138,-.07),(-.193,.078,-.07),.062,n=9)
        pack.rod(ink,(-.193,.067,-.07),(-.193,.109,-.07),.034,n=7)
        for y in [-.081,.023]:pack.rod(black,(-.193,y,-.07),(-.193,y+.021,-.07),.064,n=9)
        if kind=='Ajax':
            # The two rescue chevrons on the field pack are the same visual cue as the key art.
            pack.panel('192020',(0,.128,-.218),(.195,.116,.026),.21)
            for x in [-.029,.011]:
                pack.rod('f65a28',(x-.008,.087,-.238),(x+.024,.168,-.238),.012,n=5)
            if not Part.mobile:
                for s in [-1,1]:
                    pack.rod('969781',(s*.145,.205,-.105),(s*.171,.129,-.153),.006)
                    for j in range(5):
                        pack.panel('74705a',(s*.089,-.078+j*.02,-.226),(.016,.008,.011),0,4)
                for j in range(5):
                    pack.rod('48544f',(-.143+.061*j,-.17,-.131),(-.143+.061*j,-.243,-.108),.026,.023,8)
                last=(.235,.115,-.057)
                for j in range(1,13):
                    nxt=(.223-.096*j/12,.115+.228*j/12,-.057+.103*j/12-.153*sin(j*pi/12))
                    pack.rod(ink,last,nxt,.006,n=5);last=nxt
        if kind=='Medix':
            for z in [-.448,.194]:
                body.panel('dfd6bb',(0,.359,z),(.154,.125,.015))
                for a,b in [(.09,.029),(.029,.09)]:body.panel(accent,(0,.359,z*1.05),(a,b,.02),0)
        if kind=='Blaze':
            for j in range(7):
                body.rod('b56142',(-.154+.046*j,.31,.199),(-.154+.046*j,.414,.199),.018)
                body.rod('cfb775',(-.154+.046*j,.408,.199),(-.154+.046*j,.435,.199),.018)
        if kind=='Shadow':
            for i in range(43):
                a=i*2.4
                body.rod(random.choice(['515532','4e5138','667044']),(sin(a)*.179,.492,cos(a)*.114),
                         (sin(a)*.315,random.uniform(.24,.425),cos(a)*.231),.04,.011,4)
    arms=body.part('Arms',(0,.451,0))
    for s,side in [(-1,'R'),(1,'L')]:
        arm=arms.part('Upper'+side,(s*.234,0,0))
        arm.rings(top,[(-.244,.076,.076,s*.06,.122),(-.197,.094,.092,s*.057,.104),(-.162,.091,.098,s*.043,.071),
                       (-.064,.104,.114,s*.031,.044),(.021,.097,.106,s*.024,.014),(.064,.071,.07,s*.019,0)],11,.87,.06)
        arm.panel(kit,(s*.122,-.106,.045),(.044,.168,.152),.38)
        if heavy: arm.panel('6c6152',(s*.112,-.003,0),(.13,.19,.208),.43)
        arm.panel(black,(s*.143,-.09,.048),(.014,.115,.133),.38)
        for j in [-.015,.017]: arm.rod(accent,(s*.156,-.126,j+.035),(s*.156,-.055,j+.064),.011,n=4)
        fore=arm.part('Fore'+side,(s*.06,-.218,.125))
        wrist=(.131,.111,.162) if s<0 else (-.381,.101,.345)
        d=np.array(wrist)
        fore.rod(top,(0,0,0),d*.85,.079,.055,9)
        fore.rod(kit,d*.15,d*.41,.082,.077,9)
        fore.rod(ink,d*.76,d*.92,.069,.067,8)
        fore.orb(black,d,(.067,.06,.073),8,5)
        for j in range(4):
            fore.rod(ink,(d[0]-.027,d[1]+.015*j-.033,d[2]+.031),
                     (d[0]+.047,d[1]+.015*j-.036,d[2]+.039),.012,n=5)
    arms.part('Mount',(-.152,-.102,.291))
    return actor


def motion(name, length, stride=0, bend=0, lean=0, carry=14):
    def pose(t):
        phase=t*tau
        beat=sin(phase)
        action=sin(pi*t)**2
        down=0
        bob=.003*beat-.00084*stride*(1-cos(2*phase))
        lift=0
        roll=yaw=0
        pitch=carry
        if name=='Reload': pitch+=32*action; roll=24*action
        if name=='Fire':
            pulse=sin(pi*t**.54)**4
            pitch-=8*pulse;down=-3.3*pulse;roll=1.8*pulse
        if name=='Land':
            down=8*action;lift=-.105*action; pitch+=11*action
        if name=='Swap': pitch+=46*action;roll=-19*action
        if name=='Hit': down=-15*action
        if name=='Use': down=40*action; lift=-.15*action
        if name=='Fall': down=-86*t; lift=-.76*t; roll=8*t
        if name=='Jump': down=8*action; pitch+=13*action
        if name=='Look': yaw=51*beat
        if name=='Radio': pitch+=21*action
        data={'HipsPos':(stride*.00042*beat, .936+bob-bend*.0045+lift,0),
              'Hips':(down,stride*.105*beat,0),'Spine':(lean+1.2*beat,-.16*stride*beat,0),
              'Head':(-.68*lean-beat,yaw+.07*stride*beat,0), 'Arms':(pitch-lean+1.1*beat,0,roll),
              'UpperL':(24*action if name=='Reload' else 0,0,0),
              'ForeL':(15*action if name=='Reload' else 0,-20*action if name=='Reload' else 0,0),
              'ForeR':(-80*action if name=='Radio' else 0,0,0)}
        for s,side in [(-1,'R'),(1,'L')]:
            flex=(26 if name=='Land' else 28+6*s if name=='Jump' else 0)*action
            knee=stride*max(0,cos(phase)*s)*1.06
            data['Thigh'+side]=(-bend-s*stride*beat-flex-knee*.34,0,0)
            data['Calf'+side]=(bend*1.86+knee+flex*1.85,0,0)
        return data
    return (name,length,pose)


clips=[motion('Idle',3.2),motion('Walk',1,23,1,5),motion('Run',.59,43,3,14,36),
       motion('Aim',2.4,0,0,3,0),motion('Strafe',.84,21,2,4,0),motion('Low',2,0,42,18,13),
       motion('Stalk',1.1,17,42,18,8),motion('Reload',1.7),motion('Jump',.68),motion('Use',.91),
       motion('Hit',.39),motion('Fall',1.2),motion('Look',3.5),motion('Radio',1.94),
       motion('Fire',.19,0,1,4,0),motion('Land',.28),motion('Swap',.38),motion('Jog',.74,33,2,10,22)]


if __name__=='__main__':
    for name in ['Ajax','Sentry','Warden','Airman','Eldraski','Medix','Shadow','Blaze','Cypher','Crow','Marlowe']:
        export(soldier(name), clips)
    export(firearm())
    export(firearm(True))
    Part.mobile=True
    for name in ['Ajax','Sentry','Warden','Airman','Eldraski']:
        actor=soldier(name)
        actor.name+='Mobile'
        export(actor,clips)