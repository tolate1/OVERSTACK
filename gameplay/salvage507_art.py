"""5.07 authored world crates and small salvage components.
The original renderer supplies actual depth, surface normals and lighting.
Body and sliding lid share an exact orthographic framing; runtime translates
the lid using its projected model-space travel, not a rescaled billboard.
"""
import base64
from art.hauler470 import Model, render, unit, cross, dot
from art.salvage471 import annulus, screw, alpha_bounds

FAMILIES = {
    'supply': (3.0,2.28,1.05,2,'armour'),
    'industrial': (3.55,2.48,1.18,3,'alloy'),
    'sealed': (3.6,2.96,1.36,3,'ceramic'),
    'boss': (4.12,3.12,1.50,4,'armour'),
}
def points(m):
    return [v for tri in m.tris for v in tri[:3]]

def world_crate(family):
    w,l,h,ribs,panel = FAMILIES[family]
    body,lid=Model(),Model()
    body.box(0,0,w+.12,l+.10,.02,.20,'rubber',.15,'dark')
    body.box(0,0,w,l,.20,.33,'dark',.15,'alloy')
    body.box(0,0,w-.38,l-.38,.33,.39,'rubber',.10,'dark')
    for s in (-1,1):
        body.box(s*(w/2-.13),0,.26,l-.12,.30,h,'armour',.07,'alloy')
        body.box(0,s*(l/2-.13),w-.30,.26,.30,h,'armour',.06,'alloy')
        body.box(s*(w/2-.16),0,.12,l-.20,h,h+.08,'alloy',.02,'dark')
        for y in (-l*.31,l*.31):
            body.box(s*(w/2-.01),y,.25,.35,.17,h+.05,'alloy',.05,'edge')
        # Side grips set off the hull rather than printed rectangles.
        for y in (-.35,.35):
            body.box(s*(w/2+.11),y,.24,.14,.55,.72,'dark',.03,'alloy')
        body.box(s*(w/2+.21),0,.13,.82,.57,.70,'alloy',.025,'dark')
        body.box(s*(w/2+.22),0,.14,.38,.57,.72,'rubber',.02,'dark')
    for i in range(1,ribs):
        x=-w/2+.27+(w-.54)*i/ribs
        body.box(x,0,.045,l-.60,.39,.45,'alloy',.009,'dark')
    for x in (-w*.32,w*.32):
        for y in (-l*.32,l*.32):screw(body,x,y,.39)
    # A recessed seal circuit and two guide rails, with depth and fasteners.
    for s in (-1,1):
        body.box(s*(w/2-.18),0,.10,l+.06,h+.07,h+.12,'alloy',.018,'edge')
        body.box(s*(w/2-.18),-l*.45,.18,.18,h+.08,h+.17,'dark',.025,'alloy')
    body.box(0,-l*.5,.53,.19,h-.23,h-.04,'dark',.025,'alloy')
    body.box(0,-l*.5-.025,.22,.07,h-.12,h-.03,'light',.012,'alloy')
    lid.box(0,0,w-.10,l-.10,h+.09,h+.25,'dark',.13,'alloy')
    lid.box(0,0,w-.31,l-.31,h+.25,h+.34,panel,.11,'edge')
    lid.box(0,0,w-.58,l-.57,h+.34,h+.40,'armour',.08,'alloy')
    for i in range(ribs):
        x=-w*.33+i*(w*.66/max(1,ribs-1))
        lid.box(x,0,.16,l-.38,h+.38,h+.47,'alloy',.025,'edge')
        for y in (-l*.31,l*.31):screw(lid,x,y,h+.47)
    lid.box(0,0,.64,.40,h+.41,h+.49,'dark',.06,'alloy')
    for i in range(ribs):
        lid.box((i-(ribs-1)/2)*.12,0,.065,.16,h+.49,h+.52,'warning' if family in ('sealed','boss') else 'light',.008,'dark')
    if family=='boss':
        for s in (-1,1):
            lid.box(s*w*.42,0,.24,l-.2,h+.25,h+.52,'ceramic',.05,'alloy')
    travel=(0,l*.84,0)
    framing=points(body)+points(lid)+[tuple(v[i]+travel[i] for i in range(3)) for v in points(lid)]
    return body,lid,framing,travel,(w,l)

def projection(framing,travel):
    camera=unit((.08,-.23,1))
    right=unit(cross((0,1,0),camera));up=unit(cross(camera,right))
    right,up=tuple(-v for v in right),tuple(-v for v in up)
    xs=[dot(v,right) for v in framing];ys=[-dot(v,up) for v in framing]
    scale=min(.91/(max(xs)-min(xs)),.91/(max(ys)-min(ys)))
    origin=[.5-(max(xs)+min(xs))*.5*scale,.5-(max(ys)+min(ys))*.5*scale]
    offset=[dot(travel,right)*scale,-dot(travel,up)*scale]
    # Scale 14 world units per model unit. Both layers share this exact frame.
    return origin,offset,14/scale

def component(kind):
    m=Model()
    if kind=='fastener507':
        for x,y in [(-.56,-.30),(.50,-.24),(-.10,.55)]:
            m.ring(x,y,.06,.24,.22,'alloy',segments=6)
            m.ring(x,y,.28,.11,.44,'dark',segments=12)
            for k in range(4):m.ring(x,y,.32+k*.08,.14,.035,'alloy',segments=12)
    elif kind=='fuse507':
        m.box(0,0,1.62,.76,.06,.22,'dark',.08,'alloy')
        m.box(0,0,1.12,.54,.22,.74,'ceramic',.10,'edge')
        for s in (-1,1):
            m.box(s*.68,0,.32,.72,.20,.77,'copper',.06,'alloy')
            m.box(s*.87,0,.16,.32,.14,.26,'alloy',.025,'dark')
        m.box(0,0,.54,.28,.74,.80,'dark',.045,'alloy')
        m.box(0,0,.23,.16,.80,.83,'warning',.02,'dark')
    elif kind=='connector507':
        m.box(0,0,1.50,1.10,.04,.22,'alloy',.10,'edge')
        m.box(0,0,1.24,.90,.22,.62,'dark',.08,'alloy')
        m.box(0,-.17,1.02,.37,.62,.75,'rubber',.04,'edge')
        for x in (-.36,-.12,.12,.36):m.box(x,.22,.11,.36,.61,.72,'copper',.018,'alloy')
        for x in (-.60,.60):screw(m,x,0,.22)
    elif kind=='cable507':
        for i in range(3):annulus(m,0,0,.08+i*.13,.60,.34,.12,'rubber',28)
        m.box(0,0,.25,1.20,.50,.61,'ceramic',.04,'alloy')
        m.box(0,-.78,.24,.43,.09,.28,'dark',.045,'alloy')
        m.box(0,-1.02,.18,.12,.12,.24,'copper',.025,'alloy')
        m.box(.46,.61,.28,.31,.12,.38,'alloy',.04,'dark')
    else: raise ValueError(kind)
    return m

def encode(png):return base64.b64encode(png).decode('ascii')

def bake507():
    crates={};items={}
    for family in FAMILIES:
        body,lid,frame,travel,foot=world_crate(family)
        origin,offset,size=projection(frame,travel)
        crates[family]={'body':encode(render('top',144,model=body,framing=frame)),
                        'lid':encode(render('top',144,model=lid,framing=frame)),
                        'origin':origin,'offset':offset,'size':size,'footprint':foot}
    for kind in ('fastener507','fuse507','connector507','cable507'):
        png=render('catalog',160,model=component(kind))
        items[kind]={'png':encode(png),'bounds':alpha_bounds(png)}
    return {'crates':crates,'items':items}
