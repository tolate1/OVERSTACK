"""Content-addressed cache for offline salvage renders, never runtime game state."""
import base64
import hashlib
import json
import os
from pathlib import Path
import platform
import struct
import sys
import tempfile
import zlib

from .salvage471 import KINDS

COMBINATIONS=[(k,) for k in KINDS]+[('microchip','optic'),('microchip','bearing','rod')]
LOAD_KEYS=['+'.join(kinds)+'/'+str(mask) for kinds in COMBINATIONS for mask in range(1<<len(kinds))]
OPEN_KEYS=['+'.join(kinds) for kinds in COMBINATIONS]

def digest(data):
    return hashlib.sha256(data).hexdigest()

def fingerprint():
    here=Path(__file__).resolve().parent
    inputs={'sources':{p.name:digest(p.read_bytes()) for p in sorted(here.glob('*.py'))},
            'python':sys.version,'platform':sys.platform,'machine':platform.machine(),
            'libc':platform.libc_ver(),'zlib':zlib.ZLIB_RUNTIME_VERSION}
    return digest(json.dumps(inputs,sort_keys=True,separators=(',',':')).encode())

def encode_png(png):
    return [digest(png),base64.b64encode(png).decode('ascii')]

def decode_png(entry,size):
    if not isinstance(entry,list) or len(entry)!=2:
        raise ValueError('Invalid image record')
    data=base64.b64decode(entry[1],validate=True)
    if digest(data)!=entry[0] or len(data)<33 or data[:8]!=b'\x89PNG\r\n\x1a\n' or data[12:16]!=b'IHDR':
        raise ValueError('Image integrity mismatch')
    if struct.unpack('>II',data[16:24])!=(size,size):
        raise ValueError('Image dimensions mismatch')
    return data

def encode_bundle(bundle,key):
    models,frames,settlement,loads,openings=bundle
    return {'key':key,'models':{k:encode_png(v) for k,v in models.items()},
            'frames':[encode_png(v) for v in frames],
            'settlement':encode_png(settlement),'loads':{k:encode_png(v) for k,v in loads.items()},
            'openings':{k:[encode_png(v) for v in seq] for k,seq in openings.items()}}

def decode_bundle(obj,key):
    if obj['key']!=key or list(obj['models'])!=list(KINDS) or list(obj['loads'])!=LOAD_KEYS or list(obj['openings'])!=OPEN_KEYS:
        raise ValueError('Unexpected cache key or asset identity/order')
    if len(obj['frames'])!=18 or any(len(seq)!=13 for seq in obj['openings'].values()):
        raise ValueError('Unexpected animation length')
    return ({k:decode_png(v,256) for k,v in obj['models'].items()},
            [decode_png(v,176) for v in obj['frames']],decode_png(obj['settlement'],320),
            {k:decode_png(v,176) for k,v in obj['loads'].items()},
            {k:[decode_png(v,176) for v in seq] for k,seq in obj['openings'].items()})

def cached_bake(factory,cache_dir=None):
    if not cache_dir:
        return factory(),False
    key=fingerprint()
    folder=Path(cache_dir);folder.mkdir(parents=True,exist_ok=True)
    path=folder/('salvage-'+key+'.json')
    if path.is_file():
        try:
            if path.stat().st_size>16*1024*1024:
                raise ValueError('Unexpected cache size')
            bundle=decode_bundle(json.loads(path.read_text(encoding='utf-8')),key)
            print('Salvage cache hit:',key,flush=True)
            return bundle,True
        except (OSError,ValueError,TypeError,KeyError,AttributeError,IndexError) as exc:
            print('Salvage cache rejected:',type(exc).__name__,flush=True)
    print('Salvage cache miss:',key,flush=True)
    bundle=factory()
    obj=encode_bundle(bundle,key)
    if decode_bundle(obj,key)!=bundle:
        raise ValueError('Cache round-trip mismatch')
    temp=None
    try:
        with tempfile.NamedTemporaryFile(mode='w',encoding='utf-8',dir=folder,delete=False) as f:
            temp=Path(f.name)
            json.dump(obj,f,separators=(',',':'))
        os.replace(temp,path)
    finally:
        if temp and temp.exists():temp.unlink()
    return bundle,False

def self_test():
    # Fast, deterministic synthetic image fixture; never a game asset.
    from .hauler470 import png
    imgs={n:png(n,n,bytearray(n*n*4)) for n in (176,256,320)}
    bundle=({k:imgs[256] for k in KINDS},[imgs[176]]*18,imgs[320],
            {k:imgs[176] for k in LOAD_KEYS},{k:[imgs[176]]*13 for k in OPEN_KEYS})
    calls=[]
    def make():
        calls.append(1)
        return bundle
    with tempfile.TemporaryDirectory() as folder:
        first,hit=cached_bake(make,folder)
        assert first==bundle and not hit and len(calls)==1
        second,hit=cached_bake(make,folder)
        assert second==bundle and hit and len(calls)==1
        p=next(Path(folder).glob('*.json'))
        obj=json.loads(p.read_text())
        obj['frames'][0][0]='0'*64
        p.write_text(json.dumps(obj))
        third,hit=cached_bake(make,folder)
        assert third==bundle and not hit and len(calls)==2
    print('Cache miss/hit/corrupt rebuild self-test passed',flush=True)

if __name__=='__main__':
    self_test()
