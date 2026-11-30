"""OVERSTACK cargo hauler: authored chamfered mesh, offline orthographic renderer.
No textures copied from other games. Detail is modeled as panels, gaskets, clamps,
fasteners and heat shields; PNG output uses only the Python standard library.
"""
import math, struct, zlib

MATERIALS = {
    'armour': ((91,105,95), .24, 22), 'edge': ((146,151,127), .34, 26),
    'dark': ((32,43,44), .12, 12), 'rubber': ((23,30,30), .025, 6),
    'alloy': ((139,145,139), .56, 42), 'ceramic': ((175,158,116), .18, 20),
    'copper': ((141,103,65), .43, 28), 'glass': ((45,91,101), .78, 56),
    'light': ((180,212,188), .12, 12), 'warning': ((181,124,65), .18, 18),
}

def vsub(a,b): return tuple(x-y for x,y in zip(a,b))
def dot(a,b): return sum(x*y for x,y in zip(a,b))
def cross(a,b): return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def unit(a):
    n=math.sqrt(dot(a,a)) or 1
    return tuple(x/n for x in a)

class Model:
    def __init__(self): self.tris=[]
    def face(self, vertices, material, outward):
        n=unit(cross(vsub(vertices[1],vertices[0]),vsub(vertices[2],vertices[0])))
        if dot(n,outward)<0: vertices=list(reversed(vertices)); n=tuple(-x for x in n)
        for i in range(1,len(vertices)-1): self.tris.append((vertices[0],vertices[i],vertices[i+1],n,material))
    def shell(self, points, z0,z1,material, bevel=.12, edge='edge'):
        cx=sum(x for x,y in points)/len(points);cy=sum(y for x,y in points)/len(points)
        f=.92; b=min(bevel,(z1-z0)*.32)
        rings=[[(cx+(x-cx)*f,cy+(y-cy)*f,z0) for x,y in points],[(x,y,z0+b) for x,y in points],[(x,y,z1-b) for x,y in points],[(cx+(x-cx)*f,cy+(y-cy)*f,z1) for x,y in points]]
        self.face(rings[0],material,(0,0,-1));self.face(rings[-1],material,(0,0,1))
        for j in range(3):
            for i in range(len(points)):
                k=(i+1)%len(points);a,bp=points[i],points[k];out=((a[0]+bp[0])/2-cx,(a[1]+bp[1])/2-cy,0)
                self.face([rings[j][i],rings[j][k],rings[j+1][k],rings[j+1][i]],material if j==1 else edge,out)
    def box(self,x,y,w,l,z0,z1,mat,corner=.1,edge='edge'):
        a=w/2;b=l/2;c=min(corner,a*.45,b*.45)
        self.shell([(x-a+c,y-b),(x+a-c,y-b),(x+a,y-b+c),(x+a,y+b-c),(x+a-c,y+b),(x-a+c,y+b),(x-a,y+b-c),(x-a,y-b+c)],z0,z1,mat,.08,edge)
    def ring(self,x,y,z,r,h,mat,axis='z',segments=16):
        def pos(t,a):
            p=r*math.cos(a);q=r*math.sin(a)
            return (x+p,y+q,z+t) if axis=='z' else (x+t,y+p,z+q) if axis=='x' else (x+p,y+t,z+q)
        a=[pos(0,i*2*math.pi/segments) for i in range(segments)];b=[pos(h,i*2*math.pi/segments) for i in range(segments)]
        direction=(0,0,1) if axis=='z' else (1,0,0) if axis=='x' else (0,1,0);self.face(a,mat,tuple(-v for v in direction));self.face(b,mat,direction)
        for i in range(segments):
            j=(i+1)%segments;ang=(i+.5)*2*math.pi/segments;out=(math.cos(ang),math.sin(ang),0) if axis=='z' else (0,math.cos(ang),math.sin(ang)) if axis=='x' else (math.cos(ang),0,math.sin(ang));self.face([a[i],a[j],b[j],b[i]],mat,out)

def build():
    m=Model()
    m.shell([(-1.1,-2.8),(.95,-2.8),(1.48,-1.7),(1.48,2.18),(.85,2.78),(-.85,2.78),(-1.48,2.18),(-1.48,-1.7)],.20,.63,'dark',.13,'alloy')
    m.shell([(-.96,-2.58),(.82,-2.58),(1.26,-1.65),(1.22,2.03),(.68,2.50),(-.68,2.50),(-1.22,2.03),(-1.26,-1.65)],.63,.98,'armour',.12,'edge')
    for side in (-1,1):
        x=side*2.0
        for y in (-1.55,1.55): m.box(side*1.47,y,1.30,.35,.33,.67,'alloy',.08,'dark')
        m.shell([(x-.53,-2.08),(x+.40,-2.08),(x+.62,-1.72),(x+.62,1.83),(x+.46,2.48),(x-.46,2.48),(x-.62,1.83),(x-.62,-1.72)],.10,.94,'armour',.12,'edge')
        m.box(x,-1.48,.88,.84,.94,1.14,'ceramic',.16,'alloy')
        m.box(x,.44,.82,2.38,.94,1.07,'dark',.12,'alloy')
        for k in range(7): m.box(x,-.54+k*.33,.73,.18,1.07,1.17,'alloy',.045,'edge')
        for i in range(3):m.box(x+side*.29,-1.60+i*.17,.14,.06,1.14,1.16,'warning',.012,'warning')
        m.ring(x,2.28,.52,.45,.40,'alloy','y');m.ring(x,2.68,.52,.34,.08,'rubber','y');m.ring(x,2.76,.52,.22,.04,'copper','y');m.ring(x,2.80,.52,.12,.025,'light','y')
        for y in (-1.82,1.86):m.box(x+side*.46,y,.15,.28,.67,.99,'warning',.025,'ceramic')
        m.box(side*1.18,.65,.22,2.05,.99,1.23,'alloy',.04,'dark')
        for y in (-.15,1.35):
            m.box(side*1.30,y,.43,.35,1.20,1.36,'ceramic',.07,'alloy')
            m.ring(side*1.34,y,1.36,.085,.055,'dark');m.ring(side*1.34,y,1.415,.044,.018,'alloy')
    m.shell([(-.86,-2.36),(.73,-2.36),(.99,-1.62),(.76,-1.03),(-.75,-1.03),(-1.04,-1.62)],.99,1.44,'ceramic',.14,'alloy')
    m.shell([(-.62,-2.20),(.53,-2.20),(.71,-1.62),(.53,-1.29),(-.60,-1.29),(-.74,-1.62)],1.44,1.60,'glass',.08,'dark')
    m.box(-.025,-1.75,.075,.82,1.60,1.64,'alloy',.02,'alloy')
    for side in (-1,1): m.box(side*.65,-2.28,.17,.24,1.40,1.47,'light',.03,'alloy')
    m.box(0,.72,2.03,2.92,.98,1.14,'rubber',.14,'dark')
    for j in range(3):
        y=-.26+j*.94;m.box(0,y,1.88,.85,1.14,1.49,'armour',.11,'alloy')
        m.box(0,y,1.51,.53,1.49,1.55,'ceramic',.085,'edge')
        for x in (-.65,.65): m.ring(x,y,1.55,.045,.03,'dark',segments=8)
        for i in range(4):m.box(-.35+i*.10,y-.12,.052,.19,1.55,1.565,'edge',.008,'edge')
        m.box(.40,y+.12,.24,.035,1.55,1.566,'warning',.006,'warning')
        for x in (-.92,.92): m.box(x,y,.14,.69,1.49,1.60,'dark',.03,'alloy')
    m.box(0,2.26,1.88,.54,.93,1.23,'dark',.10,'alloy');m.box(0,2.30,.80,.38,1.23,1.33,'alloy',.05,'edge');m.ring(0,2.32,1.33,.19,.09,'copper');m.ring(0,2.32,1.42,.11,.025,'light')
    for x in (-.68,.68):
        m.box(x,2.23,.20,.48,1.25,1.42,'warning',.04,'alloy')
        m.box(x,-.90,.24,.19,1.02,1.17,'light',.03,'dark')
    return m

def build_weapon(kind):
    m=Model()
    m.box(-.7,0,2.35,1.18,.05,.29,'dark',.15,'alloy')
    m.box(-.8,0,1.76,.73,.29,.43,'alloy',.10,'edge')
    for y in (-.43,.43):
        m.box(-.8,y,1.78,.13,.27,.38,'ceramic',.03,'alloy')
        for x in (-1.49,-.1):m.ring(x,y,.39,.09,.045,'dark',segments=12)
    if kind=='pulse':
        m.shell([(-1.95,-.48),(-1.65,-.73),(.20,-.73),(.69,-.42),(.69,.42),(.20,.73),(-1.65,.73),(-1.95,.48)],.43,1.17,'armour',.14,'alloy')
        m.box(-.88,0,1.62,1.09,1.17,1.34,'ceramic',.13,'edge')
        for y in (-.33,.33):
            m.ring(.34,y,.77,.26,1.41,'dark','x');m.ring(.55,y,.77,.30,.42,'alloy','x');m.ring(1.51,y,.77,.31,.26,'alloy','x');m.ring(1.78,y,.77,.21,.025,'rubber','x');m.ring(1.80,y,.77,.11,.02,'light','x')
        for x in (-1.44,-1.15,-.86):m.box(x,0,.13,.82,1.34,1.42,'dark',.02,'alloy')
    elif kind=='rail':
        m.shell([(-2.25,-.51),(-1.78,-.78),(-.31,-.72),(.26,-.47),(.26,.47),(-.31,.72),(-1.78,.78),(-2.25,.51)],.43,1.11,'armour',.12,'alloy')
        m.box(-1.27,0,1.47,1.10,1.11,1.33,'ceramic',.12,'alloy')
        m.box(.99,0,2.42,.52,.48,.70,'rubber',.09,'dark')
        for y in (-.38,.38):
            m.shell([(-.39,y-.19),(2.31,y-.16),(2.65,y-.08),(2.65,y+.08),(2.31,y+.16),(-.39,y+.19)],.62,1.13,'alloy',.07,'edge')
            m.box(.97,y,2.18,.19,1.13,1.21,'ceramic',.025,'alloy')
            m.box(.96,y,1.64,.07,.76,.85,'copper',.012,'copper')
        for x in (.10,1.03,2.05):m.box(x,0,.18,.93,.48,.66,'dark',.035,'alloy')
        for y in (-.38,.38):m.box(2.21,y,.24,.24,1.21,1.29,'warning',.035,'alloy')
    else:
        m.shell([(-2.03,-.49),(-1.63,-.76),(-.53,-.71),(.25,-.40),(.25,.40),(-.53,.71),(-1.63,.76),(-2.03,.49)],.43,1.12,'armour',.13,'alloy')
        m.box(-1.30,0,1.31,1.10,1.12,1.33,'ceramic',.12,'alloy')
        m.ring(-.49,0,.89,.42,2.20,'dark','x')
        for i in range(7):m.ring(-.31+i*.25,0,.89,.50,.115,'copper','x',20);m.ring(-.17+i*.25,0,.89,.43,.09,'ceramic','x',20)
        for y in (-.40,.40):m.box(1.73,y,.98,.20,.65,1.15,'alloy',.07,'edge');m.ring(2.18,y,.9,.18,.14,'light','x',16)
        m.box(.47,0,2.06,.91,.32,.47,'dark',.1,'alloy')
    for j in range(4):m.box(-1.42+j*.10,-.38,.055,.13,1.34,1.36,'edge',.01,'edge')
    return m

def png(width,height,data):
    def chunk(kind,d): return struct.pack('>I',len(d))+kind+d+struct.pack('>I',zlib.crc32(kind+d)&0xffffffff)
    raw=b''.join(b'\0'+data[y*width*4:(y+1)*width*4] for y in range(height))
    return b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',width,height,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(raw,9))+chunk(b'IEND',b'')

def surface_detail(mat, world, normal):
    """Deterministic object-space finish: not screen-space noise or PBR."""
    x,y,z=world; nx,ny,nz=normal
    u,v=(y,z) if abs(nx)>.8 else (x,z) if abs(ny)>.8 else (x,y)
    if mat=='light': return (1.0,0.0)
    if mat in ('alloy','edge','copper'):
        grain=.026*math.sin(v*142+math.sin(u*17)*.35)
        band=.045*math.sin(v*11+u*1.1)+.027*math.cos(u*6.3)
        return (1+grain+band, .045*max(0,math.cos(v*13+u*.9))**5)
    if mat=='armour':
        return (1+.025*math.sin(u*13+v*9)+.018*math.sin(u*31-v*19),0)
    if mat=='ceramic':
        return (1+.018*math.cos(u*31)*math.sin(v*29),0)
    if mat=='rubber':
        return (.97+.035*math.cos(u*38)*math.cos(v*38),0)
    if mat=='glass':
        return (1+.11*math.sin(u*4+v*1.6),.14*max(0,math.cos(u*4-v*2))**8)
    return (1+.015*math.sin(u*17+v*13),0)

def render(view='top',size=384,weapon=None,model=None,framing=None):
    model=model if model is not None else (build_weapon(weapon) if weapon else build());camera=unit((.08,-.23,1) if view=='top' else (0,-.16,1) if view=='catalog' else (1.0,-1.55,1.85));right=unit(cross((0,1,0),camera));up=unit(cross(camera,right));right,up=(tuple(-x for x in right),tuple(-x for x in up)) if view=='top' else (right,up);light=unit((-.65,-.75,1.5));half=unit(tuple(a+b for a,b in zip(light,camera)))
    w=h=size*2;points=[v for tri in model.tris for v in tri[:3]];xx=[dot(v,right) for v in (framing or points)];yy=[-dot(v,up) for v in (framing or points)];scale=min(w*.91/(max(xx)-min(xx)),h*.91/(max(yy)-min(yy)));ox=w/2-(max(xx)+min(xx))/2*scale;oy=h/2-(max(yy)+min(yy))/2*scale
    depth=[-1e9]*(w*h);pix=bytearray(w*h*4);surface=[-1]*(w*h);finishes=[]
    lr=unit(cross((0,1,0),light));lu=unit(cross(light,lr));sw=sh=512;lx=[dot(v,lr) for v in points];ly=[-dot(v,lu) for v in points];ls=min(sw*.91/(max(lx)-min(lx)),sh*.91/(max(ly)-min(ly)));lo=sw/2-(max(lx)+min(lx))/2*ls;lp=sh/2-(max(ly)+min(ly))/2*ls;shadow=[-1e9]*(sw*sh)
    def lproject(v):return (dot(v,lr)*ls+lo,-dot(v,lu)*ls+lp,dot(v,light))
    for a,b,c,n,mat in model.tris:
        if dot(n,light)<=0:continue
        pa,pb,pc=map(lproject,(a,b,c));den=(pb[1]-pc[1])*(pa[0]-pc[0])+(pc[0]-pb[0])*(pa[1]-pc[1])
        if abs(den)<1e-8:continue
        for y in range(max(0,int(min(pa[1],pb[1],pc[1]))),min(sh,math.ceil(max(pa[1],pb[1],pc[1]))+1)):
            for x in range(max(0,int(min(pa[0],pb[0],pc[0]))),min(sw,math.ceil(max(pa[0],pb[0],pc[0]))+1)):
                xx=x+.5;yy=y+.5;u=((pb[1]-pc[1])*(xx-pc[0])+(pc[0]-pb[0])*(yy-pc[1]))/den;v=((pc[1]-pa[1])*(xx-pc[0])+(pa[0]-pc[0])*(yy-pc[1]))/den;t=1-u-v
                if min(u,v,t)>=-1e-7:
                    z=u*pa[2]+v*pb[2]+t*pc[2];i=y*sw+x
                    if z>shadow[i]:shadow[i]=z
    def shadow_factor(x,y,z):
        vx=(x-ox)/scale;vy=(oy-y)/scale;world=tuple(right[i]*vx+up[i]*vy+camera[i]*z for i in range(3));a,b,d=lproject(world);a=int(a);b=int(b);hits=0;total=0
        for dy in (-2,0,2):
            for dx in (-2,0,2):
                if 0<=a+dx<sw and 0<=b+dy<sh:total+=1;hits+=shadow[(b+dy)*sw+a+dx]>d+.04
        return 1-.34*hits/max(1,total)
    def project(v):return (dot(v,right)*scale+ox,-dot(v,up)*scale+oy,dot(v,camera))
    for a,b,c,n,mat in model.tris:
        if dot(n,camera)<=0:continue
        pa,pb,pc=map(project,(a,b,c));x0=max(0,int(min(pa[0],pb[0],pc[0])));x1=min(w-1,math.ceil(max(pa[0],pb[0],pc[0])));y0=max(0,int(min(pa[1],pb[1],pc[1])));y1=min(h-1,math.ceil(max(pa[1],pb[1],pc[1])))
        den=(pb[1]-pc[1])*(pa[0]-pc[0])+(pc[0]-pb[0])*(pa[1]-pc[1]);
        if abs(den)<1e-8:continue
        base,spec,rough=MATERIALS[mat];diff=.39+.70*max(0,dot(n,light));glint=spec*max(0,dot(n,half))**rough*105;rim=max(0,dot(n,unit((.75,.25,.1))))*9;rgb=tuple(max(0,min(255,round(v*diff+glint+rim))) for v in base)
        if mat=='light':rgb=(196,227,199)
        sid=len(finishes);finishes.append((mat,n))
        for y in range(y0,y1+1):
            yy=y+.5;idx=y*w+x0
            for x in range(x0,x1+1):
                xx=x+.5;u=((pb[1]-pc[1])*(xx-pc[0])+(pc[0]-pb[0])*(yy-pc[1]))/den;v=((pc[1]-pa[1])*(xx-pc[0])+(pa[0]-pc[0])*(yy-pc[1]))/den;t=1-u-v
                if u>=-1e-7 and v>=-1e-7 and t>=-1e-7:
                    z=u*pa[2]+v*pb[2]+t*pc[2]
                    if z>depth[idx]:depth[idx]=z;surface[idx]=sid;pix[idx*4:idx*4+4]=bytes((*rgb,255))
                idx+=1
    out=bytearray(size*size*4)
    for y in range(size):
        for x in range(size):
            ids=[((2*y+j)*w+2*x+i)*4 for j in (0,1) for i in (0,1)];alpha=sum(pix[k+3] for k in ids);i=(y*size+x)*4
            if alpha:
                depths=[depth[k//4] for k in ids if pix[k+3]];z=sum(depths)/len(depths);f=shadow_factor(2*x+1,2*y+1,z)
                front=max((k//4 for k in ids if pix[k+3]),key=lambda k:depth[k])
                mat,normal=finishes[surface[front]]
                vx=(2*x+1-ox)/scale;vy=(oy-2*y-1)/scale
                world=tuple(right[j]*vx+up[j]*vy+camera[j]*z for j in range(3))
                tint,reflect=surface_detail(mat,world,normal)
                channels=[max(0,min(255,round(sum(pix[k+c]*pix[k+3] for k in ids)/alpha*f*tint+reflect*255))) for c in range(3)]
                out[i:i+4]=bytes(channels+[round(alpha/4)])
    return png(size,size,out)

if __name__=='__main__':
    from pathlib import Path
    for view in ('top','isometric'):Path('hauler-'+view+'.png').write_bytes(render(view))
    for kind in ('pulse','rail','tesla'):Path('weapon-'+kind+'.png').write_bytes(render('isometric',weapon=kind))
