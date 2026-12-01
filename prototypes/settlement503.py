"""Art lab only: restore the existing octagonal diamond currency identity.
Only this prototype calls the 501 mechanism with a replacement token builder,
restored in a finally block. No shared material-library or runtime changes.
"""
from argparse import ArgumentParser
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
from math import cos, sin, pi
from art.hauler470 import Model, render
from . import settlement501 as base

def token(m,z):
    def octagon(r):
        return [(r*cos(pi/8+i*pi/4),r*sin(pi/8+i*pi/4)) for i in range(8)]
    def diamond(r):
        return [(0,-r),(r,0),(0,r),(-r,0)]
    m.shell(octagon(.70),z,z+.17,'copper',.04,'ceramic')
    m.shell(octagon(.61),z+.17,z+.215,'ceramic',.012,'alloy')
    m.shell(octagon(.51),z+.215,z+.244,'dark',.008,'alloy')
    # The existing credit466 icon has two nested diamonds, not a menu glyph.
    m.shell(diamond(.41),z+.244,z+.275,'ceramic',.009,'ceramic')
    m.shell(diamond(.34),z+.275,z+.29,'dark',.005,'dark')
    m.shell(diamond(.23),z+.29,z+.331,'ceramic',.008,'alloy')
    return m

def terminal(pose):
    old=base.token
    base.token=token
    try:
        return base.terminal(pose)
    finally:
        base.token=old

def bake(job):
    i,p,size,framing=job
    mesh=terminal(p)
    return i,render('isometric',size=size,model=mesh,framing=framing),len(mesh.tris)

def main():
    p=ArgumentParser();p.add_argument('--out',type=Path,required=True);p.add_argument('--size',type=int,default=384);p.add_argument('--workers',type=int,default=2);p.add_argument('--sample',action='store_true');args=p.parse_args()
    if args.size<384:
        p.error('Minimum 384px: no upscaling the 192px art candidate')
    args.out.mkdir(parents=True,exist_ok=True)
    indices=(0,12,24) if args.sample else range(25)
    framing=[v for p in (0,.40,.92,1) for tri in terminal(p).tris for v in tri[:3]]
    with ProcessPoolExecutor(max_workers=args.workers) as pool:
        for i,png,count in pool.map(bake,[(i,i/24,args.size,framing) for i in indices]):
            (args.out/f'pose-{i:02}.png').write_bytes(png)
            print(i,count,len(png),flush=True)
    (args.out/'token.png').write_bytes(render('catalog',size=192,model=token(Model(),0)))

if __name__=='__main__':main()
