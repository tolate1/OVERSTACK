"""Bake the original 5.08 projected crate and salvage art, using its own renderer.
The native world uses separate body, item and lid textures with the original
projection parameters. No replacement model, generated art or changed palette.
"""
from pathlib import Path
import base64, hashlib, json, struct, zlib, sys
ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT))
from gameplay.salvage507_art import bake507
from art.salvage471 import KINDS, salvage, alpha_bounds
from art.hauler470 import render, png

OUT=ROOT/'GodotProject/Assets/OriginalArt'
OUT.mkdir(parents=True,exist_ok=True)
report={'reference_commit':'838342490bbaffc9f954369a7e127081cc0262d9','assets':{},'crates':{}}
def save(name,data):
    assert data.startswith(b'\x89PNG\r\n\x1a\n'),name
    (OUT/name).write_bytes(data)
    report['assets'][name]=hashlib.sha256(data).hexdigest()

def crop(data,bounds):
    x,y,w,h=bounds
    iw,ih=struct.unpack('>II',data[16:24])
    assert w>0 and h>0 and x>=0 and y>=0 and x+w<=iw and y+h<=ih
    chunks=[]; i=8
    while i<len(data):
        n=struct.unpack('>I',data[i:i+4])[0]
        if data[i+4:i+8]==b'IDAT':chunks.append(data[i+8:i+8+n])
        i+=n+12
    raw=zlib.decompress(b''.join(chunks)); stride=iw*4+1
    assert len(raw)==stride*ih and all(raw[j*stride]==0 for j in range(ih))
    return png(w,h,b''.join(raw[(y+j)*stride+1+x*4:(y+j)*stride+1+(x+w)*4] for j in range(h)))

def ellipse_shadow(color=(4,8,6,133)):
    # Original paintCrate fill #04080685. Oversampled edge, no added blur.
    n=128; raw=bytearray()
    for y in range(n):
        for x in range(n):
            covered=sum(((2*(x+(i+.5)/4)/n-1)**2+(2*(y+(j+.5)/4)/n-1)**2)<=1 for i in range(4) for j in range(4))
            raw.extend((*color[:3],round(color[3]*covered/16)))
    return png(n,n,bytes(raw))

def hull_shadow():
    # actor() friendly shadow: four nested ellipses, r=19, offset (3,r*.25+3).
    # All share one center; local world plane provides the exact source dimensions.
    n=128; raw=bytearray()
    for y in range(n):
        for x in range(n):
            coverage=0
            for i in range(2):
                for j in range(2):
                    px=(2*(x+(i+.5)/2)/n-1)*19*1.32
                    py=(2*(y+(j+.5)/2)/n-1)*19*1.11
                    a=0
                    for k in range(3,-1,-1):
                        if (px/(19*(.93+k*.13)))**2+(py/(19*(.78+k*.11)))**2<=1:
                            a=1-(1-a)*(1-(.10+k*.01))
                    coverage+=a/4
            raw.extend((2,7,10,round(coverage*255)))
    return png(n,n,bytes(raw))

data=bake507()
assert set(data['crates'])=={'supply','industrial','sealed','boss'}
assert len(data['items'])==4
for family,c in data['crates'].items():
    for layer in ('body','lid'):
        save(f'crate_{family}_{layer}.png',base64.b64decode(c[layer],validate=True))
    report['crates'][family]={k:c[k] for k in ('origin','offset','size','footprint')}
# Same render calls as art/salvage471.py::bake; crop using the same transparent
# bounds as worldSalvage495, not the lower-resolution migrated inventory icons.
for kind in KINDS:
    data_png=render('catalog' if kind in ('rod','drive') else 'isometric',size=256,model=salvage(kind))
    save('world_item_'+kind+'.png',crop(data_png,alpha_bounds(data_png)))
for kind,c in data['items'].items():
    data_png=base64.b64decode(c['png'],validate=True)
    save('world_item_'+kind+'.png',crop(data_png,c['bounds']))
save('crate_shadow.png',ellipse_shadow())
save('hull_shadow.png',hull_shadow())
# Original merchantArt470.top comes from render('top') at default size.
save('merchant_top.png',render('top'))
save('merchant_iso.png',render('isometric'))
save('merchant_shadow.png',ellipse_shadow((5,9,8,128)))
assert len(report['assets'])==23
(OUT/'crate_projection.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
print('Restored original projected crate layers and salvage icons:',len(report['assets']))
