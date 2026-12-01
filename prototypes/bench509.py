"""Offline layered weapon stand for the runtime arsenal (no shared art changes)."""
from pathlib import Path
from argparse import ArgumentParser
from concurrent.futures import ProcessPoolExecutor
from art.hauler470 import Model, build_weapon, render

KINDS=('pulse','rail','tesla')

def stand():
    m=Model()
    m.box(-.25,0,4.7,2.1,-.60,-.42,'dark',.18,'alloy')
    m.box(-.25,0,4.44,1.88,-.42,-.30,'armour',.14,'edge')
    for y in (-.60,.60):
        m.box(-.45,y,3.54,.18,-.30,-.18,'alloy',.04,'edge')
        m.box(-.45,y,2.88,.085,-.18,-.12,'dark',.015,'alloy')
        for x in (-1.50,-.04):
            m.box(x,y,.44,.38,-.20,-.035,'armour',.065,'alloy')
            m.box(x,y*.73,.36,.25,-.035,.05,'rubber',.035,'dark')
            m.ring(x,y*1.35,-.18,.065,.035,'alloy',segments=12)
    for x in (-2.05,1.52):
        m.box(x,0,.22,1.48,-.30,-.20,'ceramic',.04,'alloy')
    for x in (-1.76,-1.48,-1.20):
        m.box(x,-.97,.16,.045,-.49,-.43,'warning',.012,'dark')
    for x in (.90,1.17):
        m.box(x,-.97,.12,.045,-.49,-.43,'light',.012,'dark')
    return m

def layers():
    meshes={'stand':stand(),**{k:build_weapon(k) for k in KINDS}}
    framing=[v for mesh in meshes.values() for tri in mesh.tris for v in tri[:3]]
    return meshes,framing

def bake_layer(job):
    name,mesh,framing,size=job
    return name,render('isometric',size=size,model=mesh,framing=framing)

def bake(size=384,workers=2):
    meshes,framing=layers()
    with ProcessPoolExecutor(max_workers=workers) as pool:
        return dict(pool.map(bake_layer,[(k,m,framing,size) for k,m in meshes.items()]))

if __name__=='__main__':
    p=ArgumentParser();p.add_argument('--out',type=Path,required=True);p.add_argument('--size',type=int,default=384);p.add_argument('--workers',type=int,default=2);a=p.parse_args()
    a.out.mkdir(parents=True,exist_ok=True)
    for k,data in bake(a.size,a.workers).items():
        (a.out/(k+'.png')).write_bytes(data)
        print(k,len(data),flush=True)
