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
    # cryoChassis463 paints directly on the arena context rather than sprite().
    # Execute the original function at 192/46 scale (46 source px including stroke padding).
    # All 13 native tiles use the source's linear charge fraction; no recoil.
    page.add_script_tag(content='let ctx;const feelReduced={matches:false};'+section('function cryoChassis463(','function actor('))
    cryo=page.evaluate("""()=>{
      const atlas=document.createElement('canvas');atlas.width=1358;atlas.height=388;
      const g=atlas.getContext('2d');
      for(let pose=-6;pose<=6;pose++){
        const c=document.createElement('canvas');c.width=c.height=192;ctx=c.getContext('2d');
        ctx.translate(96,96);ctx.scale(192/46,192/46);
        cryoChassis463(20,{state:pose>0?'wind':'move',timer:1.35*(1-Math.max(0,pose)/6)},false);
        const d=ctx.getImageData(0,0,192,192).data;
        let count=0;for(let i=3;i<d.length;i+=4)if(d[i]>8)count++;
        if(count<100)throw Error('Empty cryo pose');
        const n=pose+6;g.drawImage(c,n%7*194+1,Math.floor(n/7)*194+1);
      }
      return atlas.toDataURL('image/png').split(',')[1];
    }""")
    data=base64.b64decode(cryo,validate=True)
    assert data.startswith(b'\x89PNG\r\n\x1a\n') and struct.unpack('>II',data[16:24])==(1358,388)
    (out/'enemy_cryo.png').write_bytes(data)
    report['atlases']['enemy_cryo']=hashlib.sha256(data).hexdigest()
    for index in range(12):
        for stage in range(4):bake(f'boss_{index}_armor_{stage}','boss',index,stage)
    # The original smokeArt454() is isolated from source, not re-painted.
    smoke_js=section('function smokeArt454()','function paintSmoke454(')
    page.add_script_tag(content='let smoke454=null;'+smoke_js)
    fx_out=out.parent
    def save_fx(name,encoded):
        data=base64.b64decode(encoded,validate=True)
        assert data.startswith(b'\x89PNG\r\n\x1a\n')
        (fx_out/(name+'.png')).write_bytes(data)
        report.setdefault('fx',{})[name]=hashlib.sha256(data).hexdigest()
    save_fx('fx_smoke',page.evaluate("smokeArt454().toDataURL('image/png').split(',')[1]"))
    # Same radial gradient stops and RGB as artLight() in 019.part.
    for name,rgb in [('blue','69,164,255'),('warm','255,137,64'),('gold','255,203,127')]:
        encoded=page.evaluate("""rgb=>{
          const c=document.createElement('canvas');c.width=c.height=128;
          const g=c.getContext('2d'),v=g.createRadialGradient(64,64,0,64,64,64);
          for(const [p,a] of [[0,.68],[.24,.27],[.64,.07],[1,0]])v.addColorStop(p,'rgba('+rgb+','+a+')');
          g.fillStyle=v;g.fillRect(0,0,128,128);return c.toDataURL('image/png').split(',')[1];
        }""",rgb)
        save_fx('fx_light_'+name,encoded)
    browser.close()
assert len(report['atlases'])==60 and len(report['fx'])==4
(out/'provenance.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
print('G1_R_ORIGINAL_COMBAT_BAKE_OK: 60 atlases, 780 source pose frames')
