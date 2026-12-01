"""U1.2 native sector decks. New interpretations of the existing five biomes.
Playable floor stays flat and clear; bulky infrastructure stays outside the
movement bounds. Geometry is static, baked in the exporter, not rebuilt per frame.
"""
from art.hauler470 import Model
import math

BIOMES=('transit','thermal','bio','signal','cryo')
DECK={'transit':'deck','thermal':'deckwarm','bio':'deckbio','signal':'decksignal','cryo':'deckice'}
def box(m,x,y,w,l,z0,z1,mat,bevel=.035,rim=None):
    m.box(x,y,w,l,z0,z1,mat,bevel,rim or mat)

def deck(kind):
    m=Model();color=DECK[kind]
    box(m,0,0,7.66,10.96,-.27,-.10,'dark',.10)
    # Continuous low-contrast surface under the panel joints.
    box(m,0,0,7.52,10.82,-.10,-.035,color,.045)
    for row in range(9):
        y=-4.80+row*1.20
        # Central play surface; raised seams are intentionally shallow.
        for col in range(4):
            x=-2.64+col*1.76
            box(m,x,y,1.744,1.184,-.035,-.009,color,.025)
            for s in (-1,1):
                box(m,x+s*.78,y+.48,.09,.028,-.008,-.004,'armour',.005)
        # Recessed cable troughs along both edges.
        for side in (-1,1):
            x=side*3.59
            box(m,x,y,.21,1.16,-.034,-.006,'rubber',.015)
            box(m,x,y,.033,1.10,-.005,.008,'alloy',.006)
    for side in (-1,1):
        x=side*3.77
        box(m,x,0,.19,10.86,-.10,.28,'dark',.045,'alloy')
        for i in range(6):
            y=-4.42+i*1.75
            box(m,x,y,.24,.31,.05,.35,'alloy',.03,'dark')
            box(m,x-side*.05,y,.07,.17,.35,.37,'warning' if kind=='thermal' else 'light',.01)
    if kind=='transit':
        for y in (-3.60,0,3.60):
            for side in (-1,1):
                x=side*2.83
                box(m,x,y,.58,.77,-.009,.013,'dark',.06,'alloy')
                for i in range(6):box(m,x,y-.30+i*.12,.42,.045,.013,.024,'alloy',.008)
                for j in range(4):box(m,side*3.32,y-.28+j*.17,.14,.065,-.008,.005,'caution',.01)
    elif kind=='thermal':
        for side in (-1,1):
            x=side*3.12
            for y in (-3.6,-1.2,1.2,3.6):
                box(m,x,y,.47,1.01,-.015,.012,'dark',.05,'caution')
                for j in range(7):
                    box(m,x,y-.39+j*.13,.35,.042,.012,.033,'alloy',.007)
                    if j%2==0:box(m,x,y-.39+j*.13,.17,.018,.034,.039,'warning',.003)
            # Guarded outside-edge heat transfer conduit.
            m.ring(side*3.91,-4.95,.31,.12,9.90,'copper','y',12)
            for y in (-4.2,-1.4,1.4,4.2):
                m.ring(side*3.91,y,.31,.17,.20,'alloy','y',12)
    elif kind=='bio':
        for side in (-1,1):
            for y in (-3.6,0,3.6):
                x=side*3.04
                box(m,x,y,.63,.95,-.009,.020,'rubber',.10,'alloy')
                box(m,x,y,.49,.79,.020,.034,'glass',.08,'armour')
                for j in range(4):box(m,x,y-.27+j*.18,.39,.027,.035,.045,'alloy',.006)
                box(m,side*3.84,y,.18,.84,.04,.45,'dark',.05,'alloy')
    elif kind=='signal':
        for side in (-1,1):
            x=side*3.05
            for y in (-4.2,-2.1,0,2.1,4.2):
                box(m,x,y,.56,.67,-.009,.019,'dark',.06,'alloy')
                box(m,x,y,.10,.53,.019,.027,'reactor',.01)
                for j in range(4):box(m,x-.15+j*.10,y,.022,.35,.027,.034,'alloy',.004)
            for y in (-2.7,2.7):
                box(m,side*3.90,y,.33,.72,.01,.46,'armour',.05,'alloy')
                m.ring(side*3.90,y,.46,.12,.17,'reactor',segments=12)
    elif kind=='cryo':
        for side in (-1,1):
            for y in (-3.6,-1.2,1.2,3.6):
                x=side*3.1
                box(m,x,y,.58,1.15,-.009,.018,'dark',.06,'alloy')
                for j in range(8):box(m,x,y-.47+j*.13,.43,.048,.018,.032,'deckice',.008,'alloy')
            m.ring(side*3.91,-4.95,.30,.10,9.90,'alloy','y',12)
    return m

def hangar():
    m=Model()
    box(m,0,0,7.66,10.96,-.27,-.10,'dark',.12)
    box(m,0,0,7.52,10.82,-.10,-.035,'deck',.05)
    for x in (-2.8,2.8):
        box(m,x,0,.25,10.2,-.034,.01,'rubber',.04)
        box(m,x,0,.065,10.0,.01,.02,'alloy',.008)
    for y in (-4,-2,0,2,4):box(m,0,y,5.3,.025,-.03,-.02,'armour',.004)
    # Centre turntable at source y=-1.3, same elevation as the native hull base.
    m.ring(0,-1.3,-.03,1.65,.18,'dark',segments=40)
    m.ring(0,-1.3,.15,1.54,.06,'alloy',segments=40)
    m.ring(0,-1.3,.21,1.43,.04,'deck',segments=40)
    for i in range(16):
        a=i*math.tau/16;x=math.cos(a)*1.48;y=-1.3+math.sin(a)*1.48
        m.ring(x,y,.23,.036,.022,'light' if i%4==0 else 'dark',segments=8)
    for side in (-1,1):
        box(m,side*3.51,-1.3,.42,3.9,.02,.56,'armour',.10,'alloy')
        for i in range(9):box(m,side*3.51,-2.95+i*.40,.30,.12,.56,.63,'dark',.025,'alloy')
        box(m,side*3.19,-1.3,.10,3.65,.03,.10,'caution',.01)
    return m
