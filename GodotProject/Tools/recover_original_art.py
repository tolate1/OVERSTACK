"""Recover exact artwork from the sealed pre-migration browser source.
No re-rendering, recoloring, resampling, or generative reconstruction.
"""
from pathlib import Path
import base64, hashlib, json, re
ROOT=Path(__file__).resolve().parents[2]
manifest=json.loads((ROOT/'source-parts/manifest.json').read_text())
spec=manifest['OVERSTACK.html']
raw=b''.join((ROOT/p).read_bytes() for p in spec['parts'])
assert hashlib.sha256(raw).hexdigest()==spec['sha256']
assert spec['sha256']=='b3f94607528b40a1a07adb0a7dd21e1faa45d63086638f659e21945a44d4ef68', 'Reference changed; review before updating'
out=ROOT/'GodotProject/Assets/OriginalArt'
out.mkdir(parents=True,exist_ok=True)
terrain=raw.split(b'const dnaGrounds=[',1)[1].split(b'].map(',1)[0]
images=re.findall(rb'data:image/jpeg;base64,([A-Za-z0-9+/=]+)',terrain)
assert len(images)==5
report={'source_sha256':spec['sha256'],'assets':{}}
def save(name,data,signature):
    data=base64.b64decode(data,validate=True)
    assert data.startswith(signature)
    (out/name).write_bytes(data)
    report['assets'][name]=hashlib.sha256(data).hexdigest()
for i,data in enumerate(images):save('ground_'+str(i)+'.jpg',data,b'\xff\xd8')
actor=raw.split(b'const renderedActors=Object.fromEntries(Object.entries({',1)[1].split(b'}).map(',1)[0]
pairs=re.findall(rb'"([a-zA-Z0-9]+)":"data:image/png;base64,([A-Za-z0-9+/=]+)"',actor)
assert len(pairs)==12
assert {'scout','tank','striker','vector','frontier'} <= {k.decode() for k,_ in pairs}, 'Missing original player artwork'
for key,data in pairs:save('actor_'+key.decode()+'.png',data,b'\x89PNG\r\n\x1a\n')
# Exact source landscape and all original home/hangar thumbnails.
sky=re.search(rb'const os29Landscape="data:image/jpeg;base64,([A-Za-z0-9+/=]+)"',raw)
assert sky, 'Missing sealed home landscape'
save('home_landscape.jpg',sky.group(1),b'\xff\xd8')
bay,_=json.JSONDecoder().raw_decode(raw.split(b'const bayArt=',1)[1].decode('utf-8'))
for hull in ('scout','tank','striker','vector','frontier'):
    for pose in ('hangar','thumb'):
        prefix,payload=bay[hull][pose].split(',',1)
        ext,sig={'data:image/webp;base64':('webp',b'RIFF'),'data:image/png;base64':('png',b'\x89PNG\r\n\x1a\n'),'data:image/jpeg;base64':('jpg',b'\xff\xd8')}[prefix]
        save('bay_'+hull+'_'+pose+'.'+ext,payload,sig)
(out/'provenance.json').write_text(json.dumps(report,indent=2)+'\n')
print('Restored',len(report['assets']),'byte-identical original visual assets')
