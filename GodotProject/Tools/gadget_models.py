"""Small native support machines with distinct silhouettes and real hardware.
Source model units; runtime sizes are set independently of combat radii.
"""
import math
from art.hauler470 import Model
from actor_models import plate, rotated, mirror, fastener, nozzle, ribs

def mine():
    m=Model()
    m.ring(0,0,.03,.91,.20,'rubber',segments=12)
    m.ring(0,0,.23,.79,.24,'alloy',segments=12)
    m.ring(0,0,.47,.59,.09,'dark',segments=16)
    m.ring(0,0,.56,.27,.11,'warning',segments=12)
    for i in range(6):
        a=i*math.tau/6
        shape=rotated([(-.18,-.56),(-.28,-.85),(.28,-.85),(.18,-.56)],a)
        plate(m,shape,.35,.47,'armour','alloy')
        x,y=rotated([(0,-.70)],a)[0];fastener(m,x,y,.47)
    return m

def outpost():
    m=Model()
    for i in range(3):
        plate(m,rotated([(-.20,-.44),(-.32,-1.15),(.32,-1.15),(.20,-.44)],i*math.tau/3),.02,.18,'dark','alloy')
    m.ring(0,0,.10,.65,.31,'alloy',segments=16)
    m.ring(0,0,.41,.53,.17,'rubber',segments=16)
    m.box(0,0,.95,.93,.58,.97,'hull',.12,'hullrim')
    for s in (-1,1):
        m.box(s*.25,-.72,.23,1.10,.77,.99,'alloy',.04,'dark')
        m.box(s*.25,-1.20,.29,.26,.73,1.04,'dark',.035,'alloy')
        m.box(s*.25,-.80,.09,.75,.99,1.03,'reactor',.01,'alloy')
        fastener(m,s*.32,.24,.97)
    return m

def escort():
    m=Model()
    plate(m,[(0,-1.02),(.48,-.39),(.41,.70),(0,.93),(-.41,.70),(-.48,-.39)],.07,.42,'hull','hullrim')
    m.box(0,-.26,.37,.45,.42,.56,'glass',.045,'alloy')
    for side in (-1,1):
        plate(m,mirror([(.25,-.39),(1.0,-.20),(1.0,.48),(.34,.52)],side),.08,.24,'dark','alloy')
        m.box(side*.79,.12,.43,.85,.18,.44,'armour',.075,'alloy')
        nozzle(m,side*.79,.57,.23,.16)
        m.box(side*.34,-.53,.14,.56,.23,.39,'alloy',.03,'dark')
    return m

def satellite():
    m=Model()
    m.ring(0,0,.06,.65,.32,'dark',segments=16)
    m.ring(0,0,.38,.55,.16,'alloy',segments=16)
    m.ring(0,0,.54,.31,.16,'glass',segments=16)
    for side in (-1,1):
        m.box(side*.78,0,.49,.95,.19,.30,'alloy',.04,'dark')
        m.box(side*.78,0,.37,.83,.30,.34,'reactor',.03,'alloy')
        for i in range(4):m.box(side*.78,-.31+i*.20,.40,.025,.34,.36,'dark',.004,'alloy')
    return m

def relay():
    m=Model()
    m.box(0,0,1.40,1.35,.04,.22,'rubber',.12,'dark')
    m.box(0,0,1.23,1.17,.22,.46,'alloy',.10,'dark')
    m.box(0,0,.83,.80,.46,1.24,'armour',.10,'alloy')
    m.box(0,-.40,.56,.07,.63,1.12,'dark',.04,'alloy')
    for i in range(3):m.box(-.16+i*.16,-.45,.07,.04,.82,1.03,'reactor',.01,'alloy')
    m.ring(0,0,1.24,.39,.19,'alloy',segments=16)
    m.ring(0,0,1.43,.30,.12,'glass',segments=16)
    for side in (-1,1):
        m.box(side*.48,.18,.15,.21,.53,1.62,'alloy',.02,'dark')
        m.box(side*.48,.18,.16,.22,1.62,1.72,'light',.025,'alloy')
    return m

def beacon():
    m=Model()
    m.ring(0,0,.02,1.0,.12,'dark',segments=24)
    m.ring(0,0,.14,.82,.13,'alloy',segments=24)
    for i in range(6):
        a=i*math.tau/6
        x,y=rotated([(0,-.68)],a)[0]
        m.ring(x,y,.27,.10,.035,'light',segments=8)
    m.ring(0,0,.27,.47,.045,'rubber',segments=20)
    m.ring(0,0,.315,.35,.035,'reactor',segments=20)
    return m

GADGETS={'gadget_mine':mine,'gadget_outpost':outpost,'gadget_escort':escort,'gadget_satellite':satellite,'gadget_relay':relay,'gadget_beacon':beacon}
