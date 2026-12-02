"""Bake existing authored assets into self-contained Godot GLB scenes."""
from pathlib import Path
import runpy, shutil, struct, json, math, sys
ROOT=Path(__file__).resolve().parents[2]
PROJECT=ROOT/'GodotProject'
sys.path.insert(0,str(ROOT/'UnityProject/Tools'))
legacy=runpy.run_path(str(ROOT/'UnityProject/Tools/export_models.py'),run_name='__main__')
from gadget_models import GADGETS
for name,build in GADGETS.items():legacy['export'](name,build())
source=ROOT/'UnityProject/Assets/Resources'
dest=PROJECT/'Assets'
for name in ('Audio','Icons'):
    shutil.copytree(source/name,dest/name,dirs_exist_ok=True)
models=dest/'Models';models.mkdir(parents=True,exist_ok=True)
def convert(path):
    vertices=[]; normals=[]; groups={}; current='default'; materials={}
    for line in path.with_suffix('.mtl').read_text().splitlines():
        bits=line.split()
        if not bits:continue
        if bits[0]=='newmtl':current=bits[1];materials[current]=[.5,.5,.5]
        if bits[0]=='Kd':materials[current]=list(map(float,bits[1:4]))
    current='default'
    for line in path.read_text().splitlines():
        bits=line.split()
        if not bits:continue
        if bits[0]=='v':vertices.append(tuple(map(float,bits[1:])))
        elif bits[0]=='vn':normals.append(tuple(map(float,bits[1:])))
        elif bits[0]=='usemtl':current=bits[1]
        elif bits[0]=='f':
            assert len(bits)==4
            group=groups.setdefault(current,[])
            for corner in bits[1:]:
                v,_,n=corner.split('/')
                group.append((vertices[int(v)-1],normals[int(n)-1]))
    data=bytearray();views=[];access=[];mats=[];prims=[]
    def accessor(values,position=False):
        start=len(data)
        for v in values:data.extend(struct.pack('<fff',*v))
        i=len(views);views.append(dict(buffer=0,byteOffset=start,byteLength=len(data)-start,target=34962))
        a=dict(bufferView=i,componentType=5126,count=len(values),type='VEC3')
        if position:a.update(min=[min(v[k] for v in values) for k in range(3)],max=[max(v[k] for v in values) for k in range(3)])
        access.append(a);return len(access)-1
    for name,pairs in groups.items():
        p=accessor([v for v,n in pairs],True);n=accessor([n for v,n in pairs])
        rgb=materials[name]
        # MTL colours originate in sRGB; glTF base factors are linear.
        linear=[v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4 for v in rgb]
        mats.append(dict(name=name,pbrMetallicRoughness=dict(baseColorFactor=linear+[1],metallicFactor=.15 if name not in ('glass','reactor','light') else .05,roughnessFactor=.58),doubleSided=True))
        prims.append(dict(attributes=dict(POSITION=p,NORMAL=n),material=len(mats)-1,mode=4))
    doc=dict(asset=dict(version='2.0',generator='OVERSTACK authored mesh converter'),scene=0,scenes=[dict(nodes=[0])],nodes=[dict(mesh=0,name=path.stem)],meshes=[dict(primitives=prims)],materials=mats,accessors=access,bufferViews=views,buffers=[dict(byteLength=len(data))])
    j=json.dumps(doc,separators=(',',':')).encode();j+=b' '*((-len(j))%4);data.extend(b'\0'*((-len(data))%4))
    out=struct.pack('<4sII',b'glTF',2,12+8+len(j)+8+len(data))+struct.pack('<I4s',len(j),b'JSON')+j+struct.pack('<I4s',len(data),b'BIN\0')+data
    (models/(path.stem+'.glb')).write_bytes(out)
    return sum(len(x)//3 for x in groups.values())
counts={p.stem:convert(p) for p in sorted((source/'Models').glob('*.obj'))}
assert len(counts)==62 and all(counts.values())
assert len(list((dest/'Icons').glob('*.png')))==11
assert len(list((dest/'Audio').glob('*.wav')))==14
report=json.loads((source/'Models/export-report.json').read_text());report['godotMeshes']=counts
(models/'export-report.json').write_text(json.dumps(report,indent=2))
print('Godot GLB:',len(counts),'meshes,',sum(counts.values()),'triangles')
runpy.run_path(str(PROJECT/'Tools/recover_original_art.py'),run_name='__main__')
runpy.run_path(str(PROJECT/'Tools/recover_original_salvage.py'),run_name='__main__')
runpy.run_path(str(PROJECT/'Tools/bake_cargo_audio.py'),run_name='__main__')
