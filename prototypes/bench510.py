"""Offline layered weapon stand for the runtime arsenal (no shared art changes)."""
from pathlib import Path
from argparse import ArgumentParser
from concurrent.futures import ProcessPoolExecutor
from art.hauler470 import Model, build_weapon, render, unit, cross, dot
import json

KINDS=('pulse','rail','tesla')

def stand():
    m=Model()
    m.box(-.25,0,4.7,2.1,-.60,-.42,'dark',.18,'dark')
    m.box(-.25,0,4.44,1.88,-.42,-.30,'armour',.14,'dark')
    m.box(-.25,0,4.12,1.57,-.30,-.24,'rubber',.12,'dark')
    for y in (-.60,.60):
        m.box(-.45,y,3.54,.18,-.30,-.18,'alloy',.04,'edge')
        m.box(-.45,y,2.88,.085,-.18,-.12,'dark',.015,'alloy')
        for x in (-1.50,-.04):
            m.box(x,y,.44,.38,-.20,-.035,'armour',.065,'alloy')
            m.box(x,y*.73,.36,.25,-.035,.05,'rubber',.035,'dark')
            m.ring(x,y*1.35,-.18,.065,.035,'alloy',segments=12)
    # Crossbars span both rails and seat the common weapon base at z=.05.
    for x in (-1.50,-.04):
        m.box(x,0,.44,1.10,-.22,.025,'dark',.04,'alloy')
        m.box(x,0,.40,.84,.025,.05,'rubber',.03,'dark')
    for x in (-2.05,1.52):
        m.box(x,0,.22,1.48,-.30,-.20,'alloy',.04,'dark')
    for x in (-1.76,-1.48,-1.20):
        m.box(x,-.97,.16,.045,-.49,-.43,'warning',.012,'dark')
    for x in (.90,1.17):
        m.box(x,-.97,.12,.045,-.49,-.43,'light',.012,'dark')
    return m

def layers():
    meshes={'stand':stand(),**{k:build_weapon(k) for k in KINDS}}
    framing=[v for mesh in meshes.values() for tri in mesh.tris for v in tri[:3]]
    return meshes,framing

# Muzzle centers of the existing authored weapon meshes.
MUZZLES={'pulse':[(1.82,-.33,.77),(1.82,.33,.77)],
         'rail':[(2.65,0,.92)],'tesla':[(2.32,-.40,.90),(2.32,.40,.90)]}

def anchors(framing):
    camera=unit((1.0,-1.55,1.85));right=unit(cross((0,1,0),camera));up=unit(cross(camera,right))
    xs=[dot(v,right) for v in framing];ys=[-dot(v,up) for v in framing]
    scale=min(.91/(max(xs)-min(xs)),.91/(max(ys)-min(ys)))
    ox=.5-(max(xs)+min(xs))*.5*scale;oy=.5-(max(ys)+min(ys))*.5*scale
    def project(p):return [round(dot(p,right)*scale+ox,6),round(-dot(p,up)*scale+oy,6)]
    result={k:[project(p) for p in points] for k,points in MUZZLES.items()}
    assert all(0<u<1 and 0<v<1 for pts in result.values() for u,v in pts)
    assert [len(result[k]) for k in KINDS]==[2,1,2]
    return result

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
    (a.out/'anchors.json').write_text(json.dumps(anchors(layers()[1])),encoding='utf-8')
    for k,data in bake(a.size,a.workers).items():
        (a.out/(k+'.png')).write_bytes(data)
        print(k,len(data),flush=True)
