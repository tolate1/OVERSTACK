"""Experimental settlement geometry; not wired into the live game.
Run from repo root: python -m prototypes.settlement499 --out /tmp/settlement499
"""
from pathlib import Path
from math import pi, cos, sin
from argparse import ArgumentParser
from art.hauler470 import Model, render
from art.salvage471 import annulus, screw

def terminal(pose):
    if not 0 <= pose <= 1:
        raise ValueError('pose must be in [0,1]')
    m=Model()
    m.box(0,0,4.35,2.65,.03,.24,'dark',.27,'alloy')
    m.box(0,0,4.12,2.43,.24,.49,'armour',.22,'edge')
    m.box(0,0,2.72,1.97,.49,.59,'rubber',.15,'alloy')
    for side in (-1,1):
        x=side*1.72
        m.box(x,0,.74,2.05,.49,.95,'armour',.11,'alloy')
        m.box(x,.12,.58,1.61,.95,1.06,'ceramic',.08,'edge')
        for y in (-.62,.76): screw(m,x,y,1.06)
        for y in (-.45,.0,.45):
            m.box(x+side*.37,y,.08,.23,.61,.88,'dark',.02,'alloy')
        for y in (-.49,.49):
            m.ring(-1.41 if side<0 else .60,y,.77,.075,.81,'alloy','x',16)
        m.ring(-1.51 if side<0 else .99,0,.79,.18,.52,'dark','x',20)
        c=side*(.91+.43*pose)
        m.box(c,0,.34,1.20,.65,.94,'alloy',.055,'edge')
        m.box(c,0,.37,.63,.94,1.06,'armour',.055,'edge')
        tip=side*(.72+.43*pose)
        m.box(tip,0,.14,.48,.80,1.01,'rubber',.028,'dark')
        m.box(c,0,.08,.30,1.06,1.085,'light',.01,'alloy')
    annulus(m,0,0,.59,.79,.60,.13,'alloy',32)
    annulus(m,0,0,.72,.69,.60,.035,'dark',32)
    m.ring(0,0,.59,.58,.055,'dark',segments=32)
    for i in range(8):
        a=i*pi/4
        m.ring(.72*cos(a),.72*sin(a),.755,.036,.025,'light',segments=8)
    # Solid metal disk with relief centre, lifted only after retraction.
    z=.76+.40*max(0,(pose-.55)/.45)
    m.ring(0,0,z,.56,.14,'copper',segments=40)
    m.ring(0,0,z+.14,.51,.035,'ceramic',segments=40)
    annulus(m,0,0,z+.175,.49,.40,.04,'alloy',40)
    m.ring(0,0,z+.175,.39,.021,'dark',segments=32)
    m.shell([(-.25,-.11),(-.11,-.25),(.11,-.25),(.25,-.11),(.25,.11),(.11,.25),(-.11,.25),(-.25,.11)],z+.196,z+.25,'copper',.012,'alloy')
    m.box(0,0,.30,.095,z+.25,z+.273,'ceramic',.012,'edge')
    for i in range(12):
        a=i*pi/6
        m.ring(.445*cos(a),.445*sin(a),z+.215,.022,.015,'dark',segments=8)
    m.box(0,-1.23,1.89,.12,.28,.45,'dark',.04,'alloy')
    for x in (-.66,-.33,0,.33,.66):
        m.box(x,-1.30,.19,.055,.34,.40,'light' if pose>=.55 else 'warning',.01,'dark')
    return m

def main():
    p=ArgumentParser();p.add_argument('--out',type=Path,required=True);p.add_argument('--size',type=int,default=256);args=p.parse_args()
    args.out.mkdir(parents=True,exist_ok=True)
    poses=[terminal(v) for v in (0,.55,1)]
    framing=[v for mesh in poses for tri in mesh.tris for v in tri[:3]]
    for i,mesh in enumerate(poses):
        (args.out/f'pose-{i}.png').write_bytes(render('isometric',size=args.size,model=mesh,framing=framing))
        print(i,len(mesh.tris),flush=True)

if __name__=='__main__':main()
