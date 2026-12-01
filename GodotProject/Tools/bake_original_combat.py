"""Bake exact old Canvas chassis artwork into native texture atlases.

Browser is an OFFLINE authoring tool only; Godot never embeds a browser or
executes legacy JS at runtime. Isolate the original pure render functions
from the sealed 5.08 base. No screenshot of the whole battlefield.
"""
from pathlib import Path
import base64, hashlib, json, os, struct
from playwright.sync_api import sync_playwright
ROOT=Path(__file__).resolve().parents[2]
manifest=json.loads((ROOT/'source-parts/manifest.json').read_text())
spec=manifest['OVERSTACK.html']
raw=b''.join((ROOT/p).read_bytes() for p in spec['parts'])
assert hashlib.sha256(raw).hexdigest()==spec['sha256']=='b3f94607528b40a1a07adb0a7dd21e1faa45d63086638f659e21945a44d4ef68'
source=raw.decode('utf-8')
def section(start,end):
    a=source.index(start)
    b=source.index(end,a)
    return source[a:b]
# These sections are the original renderer, including original articulation,
# plates, metal finish and source rotor geometry. No visual modifications.
js='\n'.join([
    'const TAU=Math.PI*2;const renderedActors={};const bossIndexAt=()=>0;',
    'const clamp=(x,a,b)=>Math.max(a,Math.min(b,x));',
    section('const artCache=new Map();','// Build Evolution:'),
    section('const bossScale426=','function bossImage427('),
    section('function kinetic431Rotor(','const kinetic431Motion='),
])
out=ROOT/'GodotProject/Assets/OriginalArt/combat_atlas'
out.mkdir(parents=True,exist_ok=True)
kinds=('mite','dart','ram','mortar','sniper','repair','interceptor','engineer','turret','chameleon','splitter')
report={'source_sha256':spec['sha256'],'reference':'838342490bbaffc9f954369a7e127081cc0262d9','tile':192,'pitch':194,'columns':7,'rows':2,'atlases':{}}
with sync_playwright() as pw:
    options={'headless':True}
    if os.environ.get('OVERSTACK_BAKE_CHROMIUM'):
        options['executable_path']=os.environ['OVERSTACK_BAKE_CHROMIUM']
    browser=pw.chromium.launch(**options)
    page=browser.new_page()
    page.set_content('<!doctype html><meta charset="utf-8"><title>Original combat art bake</title>')
    page.add_script_tag(content=js)
    assert page.evaluate('typeof sprite==="function"&&typeof bossDesign427==="function"&&typeof kinetic431Rotor==="function"')
    def bake(name,kind,index,stage):
        result=page.evaluate("""({kind,index,stage})=>{
          const tile=192,pitch=194,cols=7;
          let atlas=document.createElement('canvas');atlas.width=cols*pitch;atlas.height=2*pitch;
          let g=atlas.getContext('2d'),hashes=[];
          for(let pose=-6;pose<=6;pose++){
            let c=kind==='boss'?bossDesign427(index,pose,stage):sprite(kind,0,pose);
            if(c.width!==tile||c.height!==tile)throw Error('Unexpected sprite dimensions '+kind);
            let d=c.getContext('2d').getImageData(0,0,tile,tile).data;
            let visible=0;for(let i=3;i<d.length;i+=4)if(d[i]>8)visible++;
            if(visible<100)throw Error('Empty sprite '+kind+' '+index+' '+stage+' '+pose);
            const n=pose+6,x=n%cols*pitch+1,y=Math.floor(n/cols)*pitch+1;
            g.drawImage(c,x,y);
          }
          return atlas.toDataURL('image/png').split(',')[1];
        }""",{'kind':kind,'index':index,'stage':stage})
        data=base64.b64decode(result,validate=True)
        assert data.startswith(b'\x89PNG\r\n\x1a\n')
        assert struct.unpack('>II',data[16:24])==(1358,388)
        (out/(name+'.png')).write_bytes(data)
        report['atlases'][name]=hashlib.sha256(data).hexdigest()
    for kind in kinds:bake('enemy_'+kind,kind,0,0)
    for index in range(12):
        for stage in range(4):bake(f'boss_{index}_armor_{stage}','boss',index,stage)
    browser.close()
assert len(report['atlases'])==59
(out/'provenance.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
print('G1_R_ORIGINAL_COMBAT_BAKE_OK: 59 atlases, 767 source pose frames')
