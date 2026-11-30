"""4.71: physical salvage kit. Authored geometry; no screen-space random texture noise.
All poses of a crate share a fixed orthographic camera and image framing.
"""
from math import sin, cos, pi
import struct, zlib, os, sys, time
from concurrent.futures import ProcessPoolExecutor
from multiprocessing import get_context
from .hauler470 import Model, render

KINDS=('microchip','power','drive','bearing','optic','rod')
def annulus(m,x,y,z,outer,inner,height,mat,segments=24):
    a=lambda r,k,h:(x+r*cos(k*2*pi/segments),y+r*sin(k*2*pi/segments),z+h)
    for i in range(segments):
        j=(i+1)%segments;ang=(i+.5)*2*pi/segments
        m.face([a(outer,i,height),a(outer,j,height),a(inner,j,height),a(inner,i,height)],mat,(0,0,1))
        m.face([a(outer,i,0),a(inner,i,0),a(inner,j,0),a(outer,j,0)],mat,(0,0,-1))
        m.face([a(outer,i,0),a(outer,j,0),a(outer,j,height),a(outer,i,height)],mat,(cos(ang),sin(ang),0))
        m.face([a(inner,i,0),a(inner,i,height),a(inner,j,height),a(inner,j,0)],'dark',(-cos(ang),-sin(ang),0))

def screw(m,x,y,z):
    m.ring(x,y,z,.075,.035,'alloy',segments=10)
    m.box(x,y,.093,.022,z+.035,z+.044,'dark',.004,'dark')

def salvage(kind):
    m=Model()
    if kind=='microchip':
        m.box(0,0,2.25,1.75,.05,.15,'armour',.15,'alloy')
        m.box(0,0,1.32,1.05,.15,.30,'dark',.09,'ceramic')
        m.box(0,0,1.03,.77,.30,.38,'ceramic',.04,'alloy')
        m.box(.05,.02,.58,.48,.38,.40,'dark',.025,'alloy')
        for side in (-1,1):
            for i in range(9):m.box(-.88+i*.22,side*.77,.10,.36,.12,.18,'copper',.012,'alloy')
            for i in range(6):m.box(side*1.03,-.55+i*.22,.32,.10,.12,.18,'copper',.01,'alloy')
            for i in range(3):m.box(-.6+i*.32,side*.53,.18,.13,.17,.23,'dark',.012,'ceramic')
        for x in (-.84,.84):
            for y in (-.56,.56):screw(m,x,y,.15)
    elif kind=='power':
        m.box(0,0,2.0,1.8,.05,1.2,'dark',.18,'alloy')
        m.box(0,0,1.84,1.65,1.2,1.38,'armour',.12,'alloy')
        m.box(0,0,1.62,1.42,1.38,1.46,'rubber',.12,'dark')
        annulus(m,0,0,1.46,.62,.50,.10,'alloy')
        m.ring(0,0,1.45,.48,.05,'dark')
        for i in range(7):
            a=i*2*pi/7;points=[(.11*cos(a),.11*sin(a)),(.48*cos(a-.12),.48*sin(a-.12)),(.48*cos(a+.34),.48*sin(a+.34)),(.16*cos(a+.70),.16*sin(a+.70))]
            m.shell(points,1.50,1.56,'armour',.012,'alloy')
        m.ring(0,0,1.54,.14,.08,'alloy')
        for side in (-1,1):
            for j in range(5):m.box(side*1.01,-.58+j*.29,.13,.16,.2,1.11,'alloy',.02,'dark')
            for y in (-.65,.65):screw(m,side*.75,y,1.46)
        m.box(0,-.93,.72,.13,.32,.7,'ceramic',.04,'alloy')
        for x in (-.22,0,.22):m.box(x,-1.02,.10,.12,.41,.58,'copper',.015,'dark')
    elif kind=='drive':
        m.box(0,0,2.8,.96,.16,.92,'dark',.14,'alloy')
        for i in range(7):m.box(-1.05+i*.33,0,.18,1.12,.1,1.04,'alloy',.035,'armour')
        m.box(-1.32,0,.35,1.22,.05,1.1,'armour',.09,'alloy')
        m.box(1.32,0,.35,1.22,.05,1.1,'armour',.09,'alloy')
        m.ring(1.47,0,.56,.30,.47,'alloy','x')
        m.ring(1.94,0,.56,.18,.24,'copper','x')
        m.box(-.85,0,.60,.59,1.04,1.16,'ceramic',.05,'dark')
        for x in (-1.36,1.36):
            for y in (-.37,.37):screw(m,x,y,1.1)
    elif kind=='bearing':
        annulus(m,0,0,.03,1.02,.42,.40,'alloy')
        annulus(m,0,0,.43,.95,.79,.10,'dark')
        annulus(m,0,0,.53,.79,.59,.07,'rubber')
        for i in range(9):
            a=i*2*pi/9;m.ring(.69*cos(a),.69*sin(a),.51,.09,.10,'alloy',segments=12)
        annulus(m,0,0,.43,.59,.42,.14,'alloy')
    elif kind=='optic':
        m.box(0,0,1.8,1.66,.06,1.02,'dark',.16,'alloy')
        m.box(0,0,1.84,1.72,1.02,1.19,'armour',.12,'alloy')
        annulus(m,0,0,1.19,.75,.56,.28,'alloy')
        annulus(m,0,0,1.46,.64,.48,.08,'dark')
        m.ring(0,0,1.34,.46,.14,'glass',segments=32)
        m.ring(0,0,1.48,.35,.035,'glass',segments=32)
        for x in (-.67,.67):
            for y in (-.59,.59):screw(m,x,y,1.19)
        for y in (-.44,0,.44):m.box(.96,y,.12,.18,.24,.88,'ceramic',.02,'alloy')
    elif kind=='rod':
        # Horizontal world axis; the UI rotates the rendered portrait to fit its cells.
        m.ring(0,0,.36,.30,3.35,'glass','y',24)
        for y in (0,.23,1.08,2.24,3.11,3.35):
            m.ring(0,y,.36,.39,.15,'alloy','y',20)
        for side in (-1,1):
            m.box(side*.31,1.76,.10,2.68,.30,.42,'armour',.025,'alloy')
        m.ring(0,-.14,.36,.19,.14,'copper','y');m.ring(0,3.50,.36,.19,.17,'ceramic','y')
    else:raise ValueError(kind)
    return m

def crate(angle=0,unlock=0,illuminated=False):
    m=Model()
    m.box(0,0,3.12,2.38,.04,.26,'dark',.19,'alloy')
    m.box(0,0,2.78,2.04,.26,.38,'rubber',.12,'dark')
    # Recessed load bed: a real inner surface, compartment rails and fasteners,
    # visible only once the lid has cleared it. No billboard or screen-space noise.
    m.box(0,0,2.48,1.72,.38,.44,'dark',.09,'alloy')
    for x in (-.76,0,.76):
        m.box(x,0,.055,1.52,.44,.49,'alloy',.012,'dark')
    for y in (-.68,.68):
        m.box(0,y,2.32,.07,.44,.52,'rubber',.012,'alloy')
        for x in (-1.02,1.02):screw(m,x,y,.52)
    for x in (-1.43,1.43):
        m.box(x,0,.27,2.15,.27,1.20,'armour',.08,'alloy')
        for y in (-.82,.82):m.box(x,y,.36,.44,.21,1.30,'alloy',.07,'edge')
        side=1 if x>0 else -1
        # Two mechanically attached carry handles with open negative space.
        for y in (-.38,.38):m.box(side*1.64,y,.28,.19,.61,.83,'dark',.035,'alloy')
        m.box(side*1.79,0,.14,.88,.64,.80,'alloy',.035,'edge')
        m.box(side*1.80,0,.15,.48,.64,.81,'rubber',.025,'dark')
    for y in (-1.02,1.02):
        m.box(0,y,2.74,.27,.27,1.20,'armour',.08,'alloy')
        m.box(0,y+(.15 if y>0 else -.15),2.06,.08,.46,.97,'dark',.035,'alloy')
        for x in (-.82,-.41,0,.41,.82):m.box(x,y+(.19 if y>0 else -.19),.20,.09,.52,.89,'armour',.02,'alloy')
    for x in (-1.26,1.26):m.box(x,0,.12,1.88,1.19,1.27,'rubber',.025,'dark')
    for y in (-.88,.88):m.box(0,y,2.43,.13,1.19,1.27,'rubber',.025,'dark')
    for x in (-1.16,1.16):m.box(x,0,.065,1.52,.44,.50,'light' if illuminated else 'dark',.014,'alloy')
    for x in (-.78,.78):
        m.box(x,-1.20,.35,.20,.80-unlock*.27,1.18-unlock*.27,'alloy',.05,'dark')
        m.box(x,-1.32,.21,.08,.89-unlock*.27,1.09-unlock*.27,'warning',.02,'dark')
    for x in (-1.02,1.02):m.ring(x-.24,1.0,1.25,.13,.48,'alloy','x',16)
    lid=Model()
    lid.box(0,0,3.08,2.34,1.27,1.51,'armour',.16,'alloy')
    lid.box(0,0,2.61,1.87,1.51,1.64,'dark',.11,'edge')
    lid.box(0,0,2.40,1.65,1.64,1.72,'ceramic',.10,'alloy')
    for x in (-.98,.98):
        lid.box(x,0,.22,1.82,1.64,1.80,'alloy',.04,'edge')
        for y in (-.69,.69):screw(lid,x,y,1.80)
    lid.box(0,0,.66,.44,1.72,1.79,'dark',.06,'alloy')
    for x in (-.19,0,.19):lid.box(x,0,.11,.19,1.79,1.81,'warning',.012,'dark')
    lid.box(0,0,2.44,1.68,1.19,1.27,'rubber',.09,'dark')
    for x in (-.85,0,.85):lid.box(x,0,.11,1.45,1.13,1.19,'armour',.02,'alloy')
    c,s=cos(angle),sin(angle)
    def v(p):
        x,y,z=p;y-=1.0;z-=1.27
        return x,1.0+y*c+z*s,1.27-y*s+z*c
    def normal(n):
        x,y,z=n;return x,y*c+z*s,-y*s+z*c
    for a,b,c0,n,mat in lid.tris:m.tris.append((v(a),v(b),v(c0),normal(n),mat))
    return m

def settlement():
    m=Model()
    m.box(0,0,3.6,2.35,.05,.33,'dark',.26,'alloy')
    m.box(0,0,3.25,2.02,.33,.69,'armour',.19,'alloy')
    m.box(0,0,2.38,1.38,.69,.83,'rubber',.18,'alloy')
    annulus(m,0,0,.83,.79,.50,.14,'alloy')
    m.ring(0,0,.83,.49,.06,'dark',segments=32)
    m.ring(0,0,.90,.36,.025,'light',segments=32)
    for x in (-1.32,1.32):
        m.box(x,0,.46,1.52,.70,.99,'ceramic',.08,'alloy')
        for y in (-.48,.48):screw(m,x,y,.99)
        m.box(x,-.88,.25,.17,.72,.84,'warning',.03,'dark')
    m.box(0,-1.06,1.76,.12,.40,.62,'dark',.04,'alloy')
    for i in range(5):m.box(-.6+i*.30,-1.13,.18,.06,.47,.55,'light',.02,'dark')
    return m

def alpha_bounds(png):
    width,height=struct.unpack('>II',png[16:24]);i=8;data=[]
    while i<len(png):
        n=struct.unpack('>I',png[i:i+4])[0];kind=png[i+4:i+8]
        if kind==b'IDAT':data.append(png[i+8:i+8+n])
        i+=n+12
    raw=zlib.decompress(b''.join(data));stride=1+4*width
    x0,y0,x1,y1=width,height,0,0
    for y in range(height):
        if raw[y*stride]!=0:raise ValueError('Unexpected PNG filter')
        for x in range(width):
            if raw[y*stride+1+x*4+3]>8:
                x0=min(x0,x);y0=min(y0,y);x1=max(x1,x+1);y1=max(y1,y+1)
    if x1<=x0 or y1<=y0:raise ValueError('Empty baked asset')
    x0=max(0,x0-4);y0=max(0,y0-4);x1=min(width,x1+4);y1=min(height,y1+4)
    return [x0,y0,x1-x0,y1-y0]

# Stable moulded insert: original models are resized in object space and
# rendered with the crate in the same camera, depth buffer and lighting.
def place_crate_item482(m,kind,x,y,w,l,h,turn=False):
    obj=salvage(kind)
    def rot(v):return (-v[1],v[0],v[2]) if turn else v
    pts=[rot(v) for tri in obj.tris for v in tri[:3]]
    lo=[min(v[i] for v in pts) for i in range(3)];hi=[max(v[i] for v in pts) for i in range(3)]
    scale=min(w/(hi[0]-lo[0]),l/(hi[1]-lo[1]),h/(hi[2]-lo[2]))
    center=((lo[0]+hi[0])/2,(lo[1]+hi[1])/2,lo[2])
    def v(p):
        a,b,c=rot(p);return (x+(a-center[0])*scale,y+(b-center[1])*scale,.61+(c-center[2])*scale)
    for a,b,c,n,mat in obj.tris:m.tris.append((v(a),v(b),v(c),rot(n),mat))

def loaded_crate482(kinds,mask,angle=pi*.56,unlock=1,illuminated=True):
    m=crate(angle,unlock,illuminated)
    # Object top <=1.09, below closed lid's lowest rail at 1.13.
    if len(kinds)==1:positions=[(0,0,2.05,1.40,.48,kinds[0]=='rod')]
    elif len(kinds)==2:positions=[(-.61,0,1.02,1.40,.48,False),(.61,0,1.02,1.40,.48,kinds[1]=='rod')]
    else:positions=[(-.61,-.40,1.02,.66,.43,False),(.61,-.40,1.02,.66,.43,False),(0,.41,2.13,.58,.48,True)]
    m.box(0,0,2.39,1.60,.52,.59,'dark',.045,'alloy')
    for i,(kind,(x,y,w,l,h,turn)) in enumerate(zip(kinds,positions)):
        m.box(x,y,w+.045,l+.045,.59,.61,'rubber',.02,'dark')
        if mask&(1<<i):place_crate_item482(m,kind,x,y,w,l,h,turn)
    return m

def _opening_sequence484(task):
    kinds, parameters, framing = task
    started = time.monotonic()
    sequence = [
        render('isometric',size=176,model=loaded_crate482(kinds,(1<<len(kinds))-1,*parameters[i]),framing=framing)
        for i in range(4,17)]
    return '+'.join(kinds), sequence, time.monotonic()-started

def opening_batches484(combinations,parameters,framing):
    # Offline only. Fork is deliberately confined to Linux, where the build
    # entry point is single-threaded and workers cannot rerun assemble.py.
    # A portable serial path remains the default outside CI.
    requested=max(1,min(2,int(os.environ.get('OVERSTACK_BAKE_WORKERS','1'))))
    workers=requested if sys.platform.startswith('linux') else 1
    jobs=[(kinds,parameters,framing) for kinds in combinations]
    started=time.monotonic();result={}
    def collect(iterator):
        for key,seq,elapsed in iterator:
            result[key]=seq
            print(f'Loaded hinge {key}: {len(seq)} frames, {elapsed:.2f}s render',flush=True)
    if workers==1:
        collect(map(_opening_sequence484,jobs))
    else:
        with ProcessPoolExecutor(max_workers=workers,mp_context=get_context('fork')) as pool:
            # map keeps deterministic manifest insertion order, even if workers finish out of order.
            collect(pool.map(_opening_sequence484,jobs))
    print(f'Loaded hinge batch: {len(result)} manifests, {workers} worker(s), {time.monotonic()-started:.2f}s',flush=True)
    return result

def bake():
    models={k:render('catalog' if k in ('rod','drive') else 'isometric',size=256,model=salvage(k)) for k in KINDS}
    # Uniform temporal frames; first three frames unlock, then damped rotation.
    poses=[];parameters=[]
    for i in range(18):
        t=i/17
        unlock=min(1,t/.18)
        u=max(0,(t-.18)/.82)
        angle=(pi*.56)*(1-(1-u)**3)
        parameters.append((angle,unlock,t>.24))
        poses.append(crate(*parameters[-1]))
    framing=[v for mesh in poses for tri in mesh.tris for v in tri[:3]]
    frames=[render('isometric',size=176,model=mesh,framing=framing) for mesh in poses]
    # Full bitmask coverage includes noncontiguous leftovers after explicit leave.
    combinations=[(k,) for k in KINDS]+[('microchip','optic'),('microchip','bearing','rod')]
    loads={'+'.join(kinds)+'/'+str(mask):render('isometric',size=176,model=loaded_crate482(kinds,mask),framing=framing)
           for kinds in combinations for mask in range(1<<len(kinds))}
    # Until index 3 the lid is still closed; use the original latch sprites.
    # Index 17 reuses the full occupancy final pose. All 13 intermediate
    # frames include actual contents, sharing exactly the same framing.
    openings=opening_batches484(combinations,parameters,framing)
    return models,frames,render('isometric',size=320,model=settlement()),loads,openings
