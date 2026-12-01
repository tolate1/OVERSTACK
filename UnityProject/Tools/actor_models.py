"""U1.2 native actor geometry, authored from OVERSTACK's existing silhouettes.
Source coordinate system: XY plan, negative Y forward, positive Z height.
All layers are genuine beveled solids, not textured quads.
"""
import math
from art.hauler470 import Model, MATERIALS
# Reuse the cargo/weapon material library; hostile actors have a related
# oxidized bronze / graphite palette rather than identical red placeholders.
MATERIALS.update({
    'hull':((107,139,139),.33,30),'hullrim':((196,201,178),.38,34),
    'hostile':((128,91,77),.24,24),'hostilerim':((194,157,122),.36,30),
    'reactor':((100,168,177),.30,30),'redcore':((219,131,72),.22,18),
    'deck':((48,57,54),.10,12),'deckwarm':((58,53,45),.10,12),
    'deckbio':((43,58,50),.10,12),'decksignal':((46,52,63),.14,18),
    'deckice':((61,76,80),.18,20),'caution':((164,129,67),.12,12)
})

def mirror(points,side):
    return [(x*side,y) for x,y in points]

def rotated(points,angle,x=0,y=0):
    c,s=math.cos(angle),math.sin(angle)
    return [(a*c-b*s+x,a*s+b*c+y) for a,b in points]

def plate(m,points,z0,z1,mat='hull',rim='hullrim'):
    m.shell(points,z0,z1,mat,.08,rim)

def fastener(m,x,y,z,mat='alloy'):
    m.ring(x,y,z,.045,.026,mat,segments=8)

def nozzle(m,x,y,z,r,hostile=False):
    m.ring(x,y,z,r,.19,'alloy','y',12)
    m.ring(x,y+.19,z,r*.80,.045,'rubber','y',12)
    m.ring(x,y+.235,z,r*.52,.032,'copper','y',12)
    m.ring(x,y+.267,z,r*.32,.023,'redcore' if hostile else 'reactor','y',12)

def cockpit(m,points,z0,z1):
    plate(m,points,z0,z1,'glass','alloy')

def ribs(m,x,y,w,n,z):
    for k in range(n):
        m.box(x,y+k*.14,w,.045,z,z+.045,'dark',.008,'alloy')

def hardpoint(m,x,y,z):
    m.box(x,y,.58,.64,z-.10,z,'alloy',.07,'dark')
    m.box(x,y,.42,.48,z,z+.025,'rubber',.035,'dark')
    for s in (-1,1):
        for t in (-1,1):fastener(m,x+s*.23,y+t*.23,z)

# Shared battle scale: approximately four model units from nose to stern.
# Distinct source silhouettes: scout central pointed nose + paired wings,
# tank rectangular tracked cheeks, striker swept wings, vector outrigger
# thrusters, frontier long central barrel spine. Last two are new
# reconstructions rather than recovered original mesh files.
HARDPOINTS={
    'scout':(0,.35,.81),'tank':(0,.1,.97),'striker':(0,.16,.72),
    'vector':(0,.20,.73),'frontier':(0,.48,.84)
}
def player(kind):
    m=Model()
    if kind=='scout':
        main=[(-.54,-1.03),(0,-1.86),(.54,-1.03),(.70,.47),(.47,1.35),(-.47,1.35),(-.70,.47)]
        for s in (-1,1):
            wing=mirror([(.39,-.93),(1.29,-.46),(1.10,1.08),(.57,1.34),(.38,.51)],s)
            plate(m,wing,.10,.53,'dark','alloy')
            plate(m,mirror([(.50,-1.06),(1.20,-.44),(1.00,.84),(.69,1.03),(.46,.39)],s),.53,.70)
            m.box(s*.86,.31,.30,.81,.70,.77,'armour',.035,'alloy');ribs(m,s*.86,.05,.22,4,.77)
            nozzle(m,s*.73,1.12,.32,.23)
    elif kind=='tank':
        main=[(-.74,-1.24),(.74,-1.24),(.91,1.24),(-.91,1.24)]
        for s in (-1,1):
            m.box(s*1.25,0,.98,3.0,.07,.63,'dark',.17,'alloy')
            plate(m,mirror([(.84,-1.50),(1.65,-1.30),(1.65,1.18),(.84,1.42)],s),.63,.88,'hull','hullrim')
            for i in range(9):m.box(s*1.68,-1.17+i*.29,.16,.16,.16,.57,'rubber',.025,'dark')
            m.box(s*1.18,.32,.48,.92,.88,.95,'armour',.06,'alloy');ribs(m,s*1.18,.08,.37,5,.95)
            nozzle(m,s*1.20,1.45,.32,.30)
        m.box(0,-1.30,.43,1.17,.65,.85,'alloy',.06,'dark')
    elif kind=='striker':
        main=[(0,-2.05),(.39,-.96),(.43,.88),(0,1.42),(-.43,.88),(-.39,-.96)]
        for s in (-1,1):
            plate(m,mirror([(.20,-1.21),(1.85,.94),(1.38,1.46),(.50,.75)],s),.08,.46)
            plate(m,mirror([(.49,-.13),(1.26,.79),(1.00,1.24),(.50,.88)],s),.46,.57,'dark','alloy')
            m.box(s*.85,.91,.26,.56,.14,.53,'armour',.04,'alloy');nozzle(m,s*.85,1.24,.30,.19)
    elif kind=='vector':
        main=[(0,-1.92),(.49,-.82),(.43,.80),(0,1.38),(-.43,.80),(-.49,-.82)]
        for s in (-1,1):
            plate(m,mirror([(.31,-.74),(1.53,-.34),(1.80,.81),(1.22,1.55),(.39,.66)],s),.10,.36,'dark','alloy')
            plate(m,mirror([(.86,-.76),(1.43,-.46),(1.70,.92),(1.30,1.44),(.92,.94)],s),.36,.63,'hull','hullrim')
            m.box(s*1.29,.40,.45,.95,.63,.74,'armour',.06,'alloy');ribs(m,s*1.29,.09,.35,5,.74)
            nozzle(m,s*1.31,1.25,.32,.28)
            m.box(s*.74,.17,.22,.86,.37,.45,'alloy',.035,'dark')
    elif kind=='frontier':
        main=[(-.38,-1.62),(0,-2.25),(.38,-1.62),(.57,-.12),(.42,1.40),(-.42,1.40),(-.57,-.12)]
        for s in (-1,1):
            plate(m,mirror([(.37,-.67),(1.12,-.25),(1.16,.65),(.76,1.31),(.35,.91)],s),.08,.52,'hull','hullrim')
            m.box(s*.78,.43,.37,1.06,.52,.67,'dark',.04,'alloy');ribs(m,s*.78,.06,.26,6,.67)
            nozzle(m,s*.52,1.40,.32,.22)
        m.box(0,-1.37,.20,1.45,.64,.78,'alloy',.035,'dark')
        m.box(0,-1.43,.07,1.32,.78,.81,'reactor',.01,'alloy')
    else: raise ValueError(kind)
    plate(m,main,.10,.58,'dark','alloy')
    # The upper main panel is inset from its own original outline.
    inset=[(x*.83,y*.84) for x,y in main]
    plate(m,inset,.58,.73 if kind=='tank' else .65)
    cockpit(m,[(-.23,-.91),(0,-1.21),(.23,-.91),(.19,-.48),(-.19,-.48)],.66,.79)
    for s in (-1,1):
        fastener(m,s*.26,.71,.67)
    x,y,z=HARDPOINTS[kind];hardpoint(m,x,y,z)
    m.box(0,1.02,.29,.12,.65,.70,'reactor',.025,'alloy')
    return m

# Each role has a recognizable physical silhouette and subsystem, based on
# the corresponding web actor's purpose and plate language.
ENEMIES=('mite','dart','ram','mortar','sniper','repair','interceptor','splitter','engineer','turret','chameleon')
def enemy(kind):
    m=Model()
    hostile='hostile';rim='hostilerim'
    if kind=='chameleon':hostile='hull';rim='hullrim'
    if kind=='mite':
        plate(m,[(0,-1.25),(.90,-.43),(.79,.65),(0,1.06),(-.79,.65),(-.90,-.43)],.10,.57,hostile,rim)
        for s in (-1,1):
            plate(m,mirror([(.48,-.64),(1.20,-1.07),(1.31,-.38),(.77,.37)],s),.08,.40,'dark','alloy')
            m.box(s*.90,-.37,.24,.63,.40,.48,hostile,.03,rim)
    elif kind in ('dart','interceptor','chameleon'):
        plate(m,[(0,-1.75),(.49,-.57),(.46,.88),(0,1.28),(-.46,.88),(-.49,-.57)],.10,.63,hostile,rim)
        for s in (-1,1):
            outer=1.53 if kind!='dart' else 1.03
            plate(m,mirror([(.33,-.77),(.75,-.48),(outer,.76),(outer*.82,1.25),(.52,.96)],s),.09,.49,'dark','alloy')
            plate(m,mirror([(.45,-.66),(.75,-.36),(outer*.89,.74),(.70,.91)],s),.49,.62,hostile,rim)
            nozzle(m,s*.67,.98,.30,.17,True)
    elif kind=='ram':
        plate(m,[(-.72,-1.05),(-.40,-1.65),(.40,-1.65),(.72,-1.05),(.86,.95),(-.86,.95)],.12,.75,hostile,rim)
        for s in (-1,1):
            plate(m,mirror([(.48,-1.58),(1.05,-1.88),(1.23,-.52),(.75,.49)],s),.1,.89,'alloy','hostilerim')
            m.box(s*.88,.45,.40,1.03,.12,.62,'dark',.05,'alloy');nozzle(m,s*.88,1.0,.35,.25,True)
    elif kind in ('mortar','sniper','turret'):
        sides=6 if kind!='turret' else 8
        plate(m,[(math.cos(i*math.tau/sides)*1.13,math.sin(i*math.tau/sides)*1.13) for i in range(sides)],.06,.55,hostile,rim)
        m.ring(0,0,.55,.69,.15,'dark',segments=20);m.ring(0,0,.70,.58,.20,'alloy',segments=20)
        if kind=='mortar':
            m.ring(0,-.07,.90,.41,.42,'alloy',segments=16);m.ring(0,-.07,1.32,.29,.045,'dark',segments=16)
            m.ring(0,-.07,1.365,.18,.025,'redcore',segments=12)
        else:
            for x in ((0,) if kind=='sniper' else (-.25,.25)):
                m.box(x,-.86,.25,1.65,.78,1.03,'alloy',.045,'dark')
                m.box(x,-1.30,.15,.68,1.03,1.08,'redcore',.025,'alloy')
        if kind=='turret':
            for i in range(3):plate(m,rotated([(-.22,-.75),(-.43,-1.65),(.43,-1.65),(.22,-.75)],i*math.tau/3),.02,.22,'dark','alloy')
    elif kind in ('repair','engineer','splitter'):
        plate(m,[(-.65,-1.32),(.65,-1.32),(.82,-.49),(.66,1.24),(-.66,1.24),(-.82,-.49)],.10,.65,hostile,rim)
        for s in (-1,1):
            x=s*(.87 if kind=='repair' else 1.07)
            m.box(x,.12,.80,2.14,.11,.68,'dark',.12,'alloy')
            m.box(x,.12,.64,1.88,.68,.79,hostile,.09,rim)
            ribs(m,x,-.36,.49,6,.79)
            if kind=='repair':
                m.box(x,.56,.43,.72,.79,.87,'glass',.04,'alloy')
                m.box(x,.56,.12,.52,.87,.90,'light',.02,'alloy')
            elif kind=='engineer':
                m.box(x,-.38,.40,.85,.79,.90,'rubber',.035,'alloy')
                m.box(x,.65,.45,.33,.79,.87,'warning',.03,'alloy')
            else:
                m.ring(x,-.44,.79,.25,.12,'alloy',segments=12)
                m.ring(x,-.44,.91,.17,.025,'redcore',segments=12)
            nozzle(m,x,1.08,.34,.19,True)
    else:raise ValueError(kind)
    m.ring(0,.15,.65,.23,.14,'dark',segments=12)
    m.ring(0,.15,.79,.145,.045,'redcore' if kind!='repair' else 'light',segments=12)
    for s in (-1,1):fastener(m,s*.29,.45,.66)
    return m

def radial_boss(arms,kind):
    m=Model()
    radius={0:1.04,3:.88,4:.94,5:1.18,6:.86,9:1.05,11:.78}[kind]
    m.ring(0,0,.10,radius,.48,'dark',segments=24)
    m.ring(0,0,.58,radius*.84,.35,'alloy',segments=24)
    m.ring(0,0,.93,radius*.60,.12,'rubber',segments=24)
    m.ring(0,0,1.05,radius*.40,.12,'redcore' if kind in (0,9) else 'reactor',segments=24)
    for i in range(arms):
        a=i*math.tau/arms
        shape={
            0:[(-.38,-.60),(-.78,-1.16),(-.65,-1.68),(.65,-1.68),(.78,-1.16),(.38,-.60)],
            3:[(-.27,-.54),(-.52,-1.19),(-.34,-1.88),(0,-2.16),(.34,-1.88),(.52,-1.19),(.27,-.54)],
            4:[(-.30,-.60),(-.65,-1.16),(-.48,-1.80),(.48,-1.80),(.65,-1.16),(.30,-.60)],
            5:[(-.40,-.64),(-.80,-1.05),(-.74,-1.64),(-.38,-1.96),(.38,-1.96),(.74,-1.64),(.80,-1.05),(.40,-.64)],
            6:[(-.24,-.58),(-.38,-.91),(-.38,-2.11),(.38,-2.11),(.38,-.91),(.24,-.58)],
            9:[(-.27,-.55),(-.59,-1.16),(-.35,-1.74),(0,-2.0),(.35,-1.74),(.59,-1.16),(.27,-.55)],
            11:[(-.25,-.44),(-.64,-1.09),(-.58,-1.83),(-.30,-2.12),(.30,-2.12),(.58,-1.83),(.64,-1.09),(.25,-.44)]
        }[kind]
        plate(m,rotated(shape,a),.17,.70,'hostile','hostilerim')
        plate(m,rotated([(x*.78,y*.94) for x,y in shape],a),.70,.83,'armour','alloy')
        x,y=rotated([(0,-1.39)],a)[0]
        if kind in (5,11):
            rr=.36 if kind==5 else .41
            m.ring(x,y,.83,rr,.15,'alloy',segments=18)
            m.ring(x,y,.98,rr*.76,.05,'rubber',segments=18)
            for k in range(7):
                plate(m,rotated([(-.04,-.09),(-.15,-rr*.64),(.02,-rr*.72),(.10,-.13)],k*math.tau/7+a,x,y),1.03,1.08,'alloy','edge')
            m.ring(x,y,1.08,.105,.05,'reactor',segments=12)
        elif kind==4:
            m.ring(x,y,.83,.31,.16,'alloy',segments=12);m.ring(x,y,.99,.23,.09,'glass',segments=8);m.ring(x,y,1.08,.11,.03,'reactor',segments=8)
        elif kind==6:
            for s in (-1,1):
                plate(m,rotated([(s*.11-.04,-2.04),(s*.11+.04,-2.04),(s*.11+.04,-.96),(s*.11-.04,-.96)],a),.83,.91,'alloy','edge')
            xx,yy=rotated([(0,-1.82)],a)[0];m.ring(xx,yy,.91,.12,.04,'reactor',segments=12)
        elif kind==3:
            plate(m,rotated([(-.16,-1.88),(0,-2.09),(.16,-1.88),(.12,-1.35),(-.12,-1.35)],a),.83,1.04,'ceramic','alloy')
        else:
            m.ring(x,y,.83,.26,.12,'dark',segments=12)
            m.ring(x,y,.95,.16,.045,'redcore' if kind==9 else 'reactor',segments=12)
    return m

def boss(index):
    if index in (0,3,4,5,6,9,11):
        return radial_boss({0:4,3:5,4:3,5:4,6:4,9:6,11:3}[index],index)
    m=Model()
    if index==8:
        # Segmented Leviathan: three connected sections with paired armor pods.
        for j,y in enumerate((-1.15,0,1.15)):
            m.box(0,y,.76,1.29,.12,.54,'dark',.10,'alloy')
            m.box(0,y,.57,.97,.54,.73,'alloy',.08,'edge')
            for side in (-1,1):
                m.box(side*.86,y,.98,.99,.14,.67,'hostile',.13,'hostilerim')
                m.box(side*.86,y,.71,.73,.67,.80,'armour',.08,'alloy')
                m.ring(side*.86,y,.80,.15,.04,'redcore',segments=12)
    else:
        # Distinct forward gun platforms: long lens, broad Titan, twin rotor,
        # tracked mini-boss. Physical geometry differs, no recolored shared cube.
        width={1:1.04,2:1.65,7:1.42,10:1.56}[index]
        plate(m,[(-width*.55,-1.39),(width*.55,-1.39),(width*.78,-.77),(width*.70,1.25),(-width*.70,1.25),(-width*.78,-.77)],.12,.80,'hostile','hostilerim')
        for s in (-1,1):
            x=s*width*.83
            m.box(x,.08,.72,2.7,.06,.76,'dark',.15,'alloy')
            m.box(x,.05,.59,2.36,.76,.93,'hostile',.10,'hostilerim')
            if index==7:
                m.ring(x,0,.93,.49,.15,'alloy',segments=20)
                m.ring(x,0,1.08,.39,.07,'rubber',segments=20)
                for k in range(7):
                    a=k*math.tau/7
                    plate(m,rotated([(-.04,-.11),(-.20,-.35),(.02,-.39),(.12,-.18)],a,x,0),1.15,1.20,'alloy','edge')
                m.ring(x,0,1.20,.12,.07,'reactor',segments=12)
            else:
                ribs(m,x,-.71,.42,10,.93)
                nozzle(m,x,1.42,.39,.27,True)
        if index in (1,10):
            m.box(0,-1.08,.52,1.95,.80,1.13,'alloy',.06,'dark')
            m.box(0,-1.18,.22,1.52,1.13,1.20,'redcore',.03,'alloy')
        else:
            for x in (-.43,.43):
                m.box(x,-1.01,.31,1.62,.80,1.14,'alloy',.05,'dark')
                m.box(x,-1.10,.13,1.34,1.14,1.18,'reactor',.02,'alloy')
    m.ring(0,.45,.80,.34,.14,'dark',segments=16)
    m.ring(0,.45,.94,.22,.06,'redcore',segments=16)
    return m
