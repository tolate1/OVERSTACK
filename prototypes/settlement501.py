"""Experimental settlement geometry; not wired into the live game.
Run from repo root: python -m prototypes.settlement501 --out /tmp/settlement501
"""
from pathlib import Path
from math import pi, cos, sin
from argparse import ArgumentParser
from concurrent.futures import ProcessPoolExecutor
from art.hauler470 import Model, render
from art.salvage471 import annulus, screw

def smooth(x):
    x=max(0,min(1,x))
    return x*x*(3-2*x)

def token(m,z):
    # Broad eight-sided coin silhouette, dark inset and three raised ingots.
    def poly(r): return [(r*cos(pi/8+i*pi/4),r*sin(pi/8+i*pi/4)) for i in range(8)]
    m.shell(poly(.70),z,z+.17,'copper',.04,'ceramic')
    m.shell(poly(.61),z+.17,z+.215,'ceramic',.012,'ceramic')
    m.shell(poly(.51),z+.215,z+.244,'dark',.008,'alloy')
    for y,w in ((-.23,.48),(0,.64),(.23,.48)):
        m.box(0,y,w,.125,z+.244,z+.288,'ceramic',.035,'ceramic')
    return m

def terminal(pose):
    if not 0 <= pose <= 1:
        raise ValueError('pose must be in [0,1]')
    opening=smooth(pose/.40); lift=.82*smooth((pose-.40)/.52)
    m=Model()
    m.box(0,0,4.35,2.65,.03,.24,'dark',.27,'alloy')
    m.box(0,0,4.12,2.43,.24,.49,'armour',.22,'edge')
    m.box(0,0,2.72,1.97,.49,.59,'rubber',.15,'alloy')
    for side in (-1,1):
        x=side*1.72
        m.box(x,0,.74,2.05,.49,.95,'armour',.11,'alloy')
        m.box(x,.12,.58,1.61,.95,1.06,'dark',.08,'edge')
        m.box(x,.04,.32,.56,1.06,1.105,'ceramic',.05,'alloy')
        for y in (-.62,.76): screw(m,x,y,1.06)
        for y in (-.45,.0,.45):
            m.box(x+side*.37,y,.08,.23,.61,.88,'dark',.02,'alloy')
        for y in (-.49,.49):
            m.ring(-1.41 if side<0 else .60,y,.77,.075,.81,'alloy','x',16)
        m.ring(-1.51 if side<0 else .99,0,.79,.18,.52,'dark','x',20)
        c=side*(.91+.43*opening)
        m.box(c,0,.34,1.20,.65,.94,'alloy',.055,'edge')
        m.box(c,0,.37,.63,.94,1.06,'armour',.055,'edge')
        tip=side*(.755+.43*opening)
        m.box(tip,0,.14,.48,.80,1.01,'rubber',.028,'dark')
        m.box(c,0,.08,.30,1.06,1.085,'light',.01,'alloy')
    # Telescoping sleeve and piston remain in contact with the lifting head.
    annulus(m,0,0,.59,.87,.72,.14,'alloy',32)
    m.ring(0,0,.59,.60,.16,'dark',segments=32)
    sleeve=.40*lift/.82
    m.ring(0,0,.61,.37,.16+sleeve,'armour',segments=32)
    m.ring(0,0,.73+sleeve,.395,.06,'alloy',segments=32)
    m.ring(0,0,.70+sleeve,.22,.11+lift-sleeve,'alloy',segments=32)
    m.ring(0,0,.78+lift,.61,.10,'dark',segments=32)
    annulus(m,0,0,.85+lift,.68,.56,.03,'alloy',32)
    token(m,.88+lift)
    assert .70+sleeve<.79+sleeve and .70+.11+lift>=.78+lift
    for i in range(8):
        a=i*pi/4
        m.ring(.80*cos(a),.80*sin(a),.73,.035,.025,'light',segments=8)
    # Nominal x-clearance envelope, not a full mesh collision test.
    assert lift==0 or .755+.43*opening-.07>.70
    assert .61<.72 and .68<.72
    m.box(0,-1.23,1.89,.12,.28,.45,'dark',.04,'alloy')
    for x in (-.66,-.33,0,.33,.66):
        m.box(x,-1.30,.19,.055,.34,.40,'light' if pose>=.40 else 'warning',.01,'dark')
    return m

def bake(job):
    i,p,size,framing=job
    mesh=terminal(p)
    return i,render('isometric',size=size,model=mesh,framing=framing),len(mesh.tris)

def main():
    p=ArgumentParser();p.add_argument('--out',type=Path,required=True);p.add_argument('--size',type=int,default=192);p.add_argument('--workers',type=int,default=2);args=p.parse_args()
    args.out.mkdir(parents=True,exist_ok=True)
    poses=[i/24 for i in range(25)]
    framing=[v for p in (0,.40,.92,1) for tri in terminal(p).tris for v in tri[:3]]
    with ProcessPoolExecutor(max_workers=args.workers) as pool:
        for i,png,count in pool.map(bake,[(i,p,args.size,framing) for i,p in enumerate(poses)]):
            (args.out/f'pose-{i:02}.png').write_bytes(png)
            print(i,count,flush=True)
    (args.out/'token.png').write_bytes(render('catalog',size=192,model=token(Model(),0)))

if __name__=='__main__':main()
