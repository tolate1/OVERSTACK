"""Convert existing authored OVERSTACK geometry to real Unity mesh assets.
Run from any directory with Python 3. No image-to-mesh reconstruction.
"""
from pathlib import Path
import sys, json, shutil, struct, zlib
PROJECT = Path(__file__).resolve().parents[1]
ROOT = PROJECT.parent
sys.path.insert(0,str(ROOT))
from art.hauler470 import MATERIALS, build, build_weapon, render, png
from art.salvage471 import KINDS, salvage, alpha_bounds
from gameplay.salvage507_art import FAMILIES, world_crate, component
from actor_models import player, enemy, boss, HARDPOINTS, ENEMIES
from sector_models import deck, hangar, BIOMES

OUT = PROJECT / "Assets/Resources/Models"
OUT.mkdir(parents=True,exist_ok=True)
def xyz(v):
    # Source Z is height; source +Y is stern. Unity Y is height, +Z forward.
    return (v[0],v[2],-v[1])
def export(name,model):
    # Flat authored normals and per-face material assignments are retained.
    # Right-handed coordinate conversion has determinant +1.
    mtl=OUT/(name+".mtl")
    mtl.write_text("".join(
        f"newmtl {k}\nKd {' '.join(f'{c/255:.6f}' for c in rgb)}\n"
        f"Ks {spec:.4f} {spec:.4f} {spec:.4f}\nNs {shine}\nillum 2\n\n"
        for k,(rgb,spec,shine) in MATERIALS.items()),encoding="ascii")
    vertices=[]; normals=[]; faces=[]; last=None
    for i,(a,b,c,n,mat) in enumerate(model.tris):
        assert mat in MATERIALS,mat
        for v in (a,b,c):vertices.append("v %.7f %.7f %.7f\n"%xyz(v))
        normals.append("vn %.7f %.7f %.7f\n"%xyz(n))
        if last!=mat:faces.append("usemtl "+mat+"\n");last=mat
        k=3*i+1
        faces.append(f"f {k}//{i+1} {k+1}//{i+1} {k+2}//{i+1}\n")
    assert faces
    (OUT/(name+".obj")).write_text("mtllib "+name+".mtl\n"+"".join(vertices+normals+faces),encoding="ascii")
    return len(model.tris)
counts={"hauler":export("hauler",build())}
for k in ("pulse","rail","tesla"):counts[k]=export("weapon_"+k,build_weapon(k))
travel={}
for k in FAMILIES:
    body,lid,_,offset,_=world_crate(k)
    counts[k+"_body"]=export("crate_"+k+"_body",body)
    counts[k+"_lid"]=export("crate_"+k+"_lid",lid)
    travel[k]=xyz(offset)
for k in KINDS:counts[k]=export("item_"+k,salvage(k))
for k in ("fastener507","fuse507","connector507","cable507"):counts[k]=export("item_"+k,component(k))
for k in HARDPOINTS:counts["hull_"+k]=export("hull_"+k,player(k))
for k in ENEMIES:counts["enemy_"+k]=export("enemy_"+k,enemy(k))
for i in range(12):counts["boss_"+str(i)]=export("boss_"+str(i),boss(i))
for k in BIOMES:counts["deck_"+k]=export("deck_"+k,deck(k))
counts["hangar"]=export("hangar",hangar())
(OUT/"export-report.json").write_text(json.dumps({"triangles":counts,"lidTravel":travel,"hardpoints":{k:xyz(v) for k,v in HARDPOINTS.items()}},indent=2),encoding="utf-8")
print("Exported",len(counts),"native meshes,",sum(counts.values()),"triangles")

# Preserve original WAV samples, not synthesized replacements.
audio=PROJECT/'Assets/Resources/Audio'
audio.mkdir(parents=True,exist_ok=True)
for sample in (ROOT/'assets/audio').glob('*.wav'):
    shutil.copy2(sample,audio/sample.name)
print('Copied',len(list(audio.glob('*.wav'))),'WAV samples')

# Cropped icons are renders of the same authored mesh objects used in the world.
# No image generation, third-party imagery, or square padding wasted in the grid.
icons=PROJECT/'Assets/Resources/Icons'
icons.mkdir(parents=True,exist_ok=True)
def icon(key,model,view='catalog'):
    data=render(view,size=128,model=model)
    x,y,w,h=alpha_bounds(data)
    width,height=struct.unpack('>II',data[16:24])
    chunks=[]; i=8
    while i<len(data):
        n=struct.unpack('>I',data[i:i+4])[0]
        if data[i+4:i+8]==b'IDAT':chunks.append(data[i+8:i+8+n])
        i+=n+12
    raw=zlib.decompress(b''.join(chunks));stride=width*4+1
    assert all(raw[j*stride]==0 for j in range(height))
    cropped=b''.join(raw[(y+j)*stride+1+x*4:(y+j)*stride+1+(x+w)*4] for j in range(h))
    (icons/(key+'.png')).write_bytes(png(w,h,cropped))
for k in KINDS:icon('item_'+k,salvage(k))
for k in ('fastener507','fuse507','connector507','cable507'):icon('item_'+k,component(k))
icon('hauler',build(),'isometric')
print('Baked',len(list(icons.glob('*.png'))),'mesh-derived UI icons')
