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
    # The source exhaust routine renders directly into the actor context.
    # Isolate it with synthetic render-only wind/recoil state and preserve
    # every original path, gradient, and hinge transform.
    page.add_script_tag(content="const feelExhaustState={};let S={phase:'active',activeTime:1};const recoil420=new WeakMap();"+section('function interceptorExhaust438(','function artifactModule441('))
    exhaust=page.evaluate("""()=>{
      const atlas=document.createElement('canvas');atlas.width=1666;atlas.height=1764;
      const g=atlas.getContext('2d');
      for(let pose=-6;pose<=6;pose++)for(let len=5;len<=27;len++){
        const c=document.createElement('canvas');c.width=c.height=96;
        ctx=c.getContext('2d');ctx.translate(48,24);
        const p=Math.min(1,(len-5)/9),boost=Math.max(0,(len-5-9*p)/13);
        const e={state:p>0?'wind':'move',timer:1-p,windDuration:1};
        if(boost>0)recoil420.set(e,1-.32*(1-boost));
        interceptorExhaust438(e,96,pose);
        const d=ctx.getImageData(0,0,96,96).data;
        let count=0;for(let i=3;i<d.length;i+=4)if(d[i]>8)count++;
        if(count<10)throw Error('Empty interceptor exhaust '+pose+'/'+len);
        for(let x=0;x<96;x++)if(d[x*4+3]||d[((95*96+x)*4)+3])throw Error('Exhaust vertical clipping');
        for(let y=0;y<96;y++)if(d[(y*96)*4+3]||d[(y*96+95)*4+3])throw Error('Exhaust horizontal clipping');
        const n=(pose+6)*23+len-5;
        g.drawImage(c,n%17*98+1,Math.floor(n/17)*98+1);
      }
      return atlas.toDataURL('image/png').split(',')[1];
    }""")
    data=base64.b64decode(exhaust,validate=True)
    assert data.startswith(b'\x89PNG\r\n\x1a\n') and struct.unpack('>II',data[16:24])==(1666,1764)
    (out/'interceptor_exhaust.png').write_bytes(data)
    report['interceptor_exhaust']={'sha256':hashlib.sha256(data).hexdigest(),
        'poses':13,'length_samples':23,'tile':96,'pitch':98,'columns':17,'origin':[48,24]}
    # Source hardware overlays: no procedural replacement at runtime.
    # Rotor images contain the original clipped blades, hub and load LED.
    rotor=page.evaluate("""()=>{
      const atlas=document.createElement('canvas');atlas.width=392;atlas.height=196;
      const g=atlas.getContext('2d');
      for(let radiusIndex=0;radiusIndex<2;radiusIndex++)
        for(let mirrored=0;mirrored<2;mirrored++)for(let hot=0;hot<2;hot++){
          const c=document.createElement('canvas');c.width=c.height=96;
          const q=c.getContext('2d');q.translate(48,48);q.scale(2,2);
          kinetic431Rotor(q,0,0,radiusIndex===0?22:16,0,mirrored?-1:1,hot?1:0);
          const d=q.getImageData(0,0,96,96).data;
          if(d[(48*96+48)*4+3]!==255||d[3]!==0)throw Error('Rotor source geometry');
          const n=radiusIndex*4+mirrored*2+hot;
          g.drawImage(c,n%4*98+1,Math.floor(n/4)*98+1);
        }
      return atlas.toDataURL('image/png').split(',')[1];
    }""")
    data=base64.b64decode(rotor,validate=True)
    assert data.startswith(b'\x89PNG\r\n\x1a\n') and struct.unpack('>II',data[16:24])==(392,196)
    (out/'kinetic_rotor.png').write_bytes(data)
    report['kinetic_rotor']={'sha256':hashlib.sha256(data).hexdigest(),'tile':96,'pitch':98,'frames':8,'source_scale':2}
    # Use the sealed renderer unchanged. Charge samples preserve the source
    # smoothstep pose, energy curve and traveling current phase. Recoil has
    # six separate discrete states and no traveling current.
    page.add_script_tag(content="const feedPreviewDrawing=false;const enemyPose420=e=>e.pose;"+section('function reactor430State(','function reactor430Floor('))
    report['reactors']={}
    for index in (4,5):
        result=page.evaluate("""index=>{
          const tile=192,pitch=194,cols=13,rows=13;
          const atlas=document.createElement('canvas');atlas.width=cols*pitch;atlas.height=rows*pitch;
          const g=atlas.getContext('2d');
          let signatures=new Set();
          const draw=(n,progress,pose,phase,charging)=>{
            const c=document.createElement('canvas');c.width=c.height=tile;ctx=c.getContext('2d');
            ctx.translate(96,96);S.activeTime=phase/(12*2.7);
            const e={kind:'boss',bossIndex:index,hp:1,state:charging?'wind':'move',timer:1-progress,windDuration:1,pose};
            reactor430Local(e,192);
            const d=ctx.getImageData(0,0,tile,tile).data;
            let visible=0;for(let i=3;i<d.length;i+=4)if(d[i]>8)visible++;
            if(visible<50)throw Error('Empty reactor '+index+'/'+n);
            for(let x=0;x<tile;x++)if(d[x*4+3]||d[((tile-1)*tile+x)*4+3])throw Error('Reactor vertical clipping');
            for(let y=0;y<tile;y++)if(d[(y*tile)*4+3]||d[(y*tile+tile-1)*4+3])throw Error('Reactor horizontal clipping');
            signatures.add(c.toDataURL());g.drawImage(c,n%cols*pitch+1,Math.floor(n/cols)*pitch+1);
          };
          for(let j=0;j<=12;j++){let p=j/12,pose=Math.round(6*p*p*(3-2*p));
            for(let phase=0;phase<12;phase++)draw(j*12+phase,p,pose,phase,true);
          }
          for(let pose=-1;pose>=-6;pose--)draw(156-pose-1,0,pose,0,false);
          if(signatures.size<100)throw Error('Insufficient reactor motion '+index);
          return atlas.toDataURL('image/png').split(',')[1];
        }""",index)
        data=base64.b64decode(result,validate=True)
        assert data.startswith(b'\x89PNG\r\n\x1a\n') and struct.unpack('>II',data[16:24])==(2522,2522)
        name='reactor_'+str(index)
        (out/(name+'.png')).write_bytes(data)
        report['reactors'][name]={'sha256':hashlib.sha256(data).hexdigest(),'tile':192,'pitch':194,
            'columns':13,'charge_samples':13,'phase_samples':12,'recoil_samples':6,'frames':162}
    report['armor_parts']={}
    for index in range(12):
        for stage in range(4):bake(f'boss_{index}_armor_{stage}','boss',index,stage)
        # Exact source part-only renders, not clipped approximations.
        encoded=page.evaluate("""index=>{
          const atlas=document.createElement('canvas');atlas.width=2522;atlas.height=582;
          const g=atlas.getContext('2d');
          for(let part=0;part<3;part++)for(let pose=-6;pose<=6;pose++){
            const c=bossDesign427(index,pose,0,part),d=c.getContext('2d').getImageData(0,0,192,192).data;
            let count=0;for(let i=3;i<d.length;i+=4)if(d[i]>8)count++;
            if(count<50)throw Error('Missing source armor part '+index+'/'+part+'/'+pose);
            g.drawImage(c,(pose+6)*194+1,part*194+1);
          }
          return atlas.toDataURL('image/png').split(',')[1];
        }""",index)
        data=base64.b64decode(encoded,validate=True)
        assert data.startswith(b'\x89PNG\r\n\x1a\n') and struct.unpack('>II',data[16:24])==(2522,582)
        name='boss_'+str(index)+'_parts'
        (out/(name+'.png')).write_bytes(data)
        report['armor_parts'][name]={'sha256':hashlib.sha256(data).hexdigest(),'tile':192,'pitch':194,'columns':13,'parts':3,'frames':39}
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
    # Exact four source ellipse layers from actor() in 023.part,
    # normalized to r=64. Runtime places the center at (3,r*.25+3).
    contact=page.evaluate("""()=>{
      const c=document.createElement('canvas');c.width=c.height=192;
      const ctx=c.getContext('2d'),r=64,TAU=Math.PI*2;
      for(let j=3;j>=0;j--){
        ctx.fillStyle=`rgba(2,7,10,${.10+j*.01})`;ctx.beginPath();
        ctx.ellipse(96,96,r*(.93+j*.13),r*(.78+j*.11),0,0,TAU);ctx.fill();
      }
      const d=ctx.getImageData(0,0,192,192).data;
      const alpha=d[(96*192+96)*4+3];
      if(alpha<96||alpha>103||d[3]!==0)throw Error('Contact shadow alpha '+alpha);
      return c.toDataURL('image/png').split(',')[1];
    }""")
    save_fx('fx_enemy_contact_shadow',contact)
    for name in ('armor_shadow','armor_spark','boss_arrival'):
        encoded=page.evaluate("""name=>{
          const c=document.createElement('canvas');c.width=c.height=128;
          const g=c.getContext('2d');
          if(name==='armor_shadow'){
            g.fillStyle='#071014';g.beginPath();g.ellipse(64,64,62,62,0,0,Math.PI*2);g.fill();
          }else if(name==='armor_spark'){
            c.width=36;c.height=16;g.scale(4,4);g.strokeStyle='#ffd6a1';g.lineWidth=1.4;
            g.beginPath();g.moveTo(2,2);g.lineTo(7,2);g.stroke();
          }else{
            const v=g.createRadialGradient(64,64,0,64,64,64);
            v.addColorStop(0,'rgba(198,180,145,1)');v.addColorStop(1,'rgba(198,180,145,0)');
            g.fillStyle=v;g.fillRect(0,0,128,128);
          }
          return c.toDataURL('image/png').split(',')[1];
        }""",name)
        save_fx('fx_'+name,encoded)
    # Original bossDamage423 and reactor430Floor use these exact radial
    # colors, with per-instance radius and alpha evaluated in native code.
    for name,rgb in [('boss_smoke','35,32,29'),('reactor_prism','103,212,191'),('reactor_coil','157,137,231')]:
        encoded=page.evaluate("""rgb=>{
          const c=document.createElement('canvas');c.width=c.height=128;
          const g=c.getContext('2d'),v=g.createRadialGradient(64,64,0,64,64,64);
          v.addColorStop(0,'rgba('+rgb+',1)');v.addColorStop(1,'rgba('+rgb+',0)');
          g.fillStyle=v;g.fillRect(0,0,128,128);
          return c.toDataURL('image/png').split(',')[1];
        }""",rgb)
        save_fx('fx_'+name,encoded)
    for name,color in [('boss_spark_warm','#ffbf78'),('boss_spark_pale','#fff1c8')]:
        encoded=page.evaluate("""color=>{
          const c=document.createElement('canvas');c.width=32;c.height=16;
          const g=c.getContext('2d');g.scale(4,4);
          g.strokeStyle=color;g.lineWidth=1.5;g.beginPath();g.moveTo(6,2);g.lineTo(2,2);g.stroke();
          return c.toDataURL('image/png').split(',')[1];
        }""",color)
        save_fx('fx_'+name,encoded)
    # Same radial gradient stops and RGB as artLight() in 019.part.
    for name,rgb in [('blue','69,164,255'),('warm','255,137,64'),('gold','255,203,127')]:
        encoded=page.evaluate("""rgb=>{
          const c=document.createElement('canvas');c.width=c.height=128;
          const g=c.getContext('2d'),v=g.createRadialGradient(64,64,0,64,64,64);
          for(const [p,a] of [[0,.68],[.24,.27],[.64,.07],[1,0]])v.addColorStop(p,'rgba('+rgb+','+a+')');
          g.fillStyle=v;g.fillRect(0,0,128,128);return c.toDataURL('image/png').split(',')[1];
        }""",rgb)
        save_fx('fx_light_'+name,encoded)
    # actor(): friendly hull glow remains visible even during feedPreviewDrawing.
    # Rasterize its exact radial stops; radius/rotation are native transforms.
    encoded=page.evaluate("""()=>{
      const c=document.createElement('canvas');c.width=c.height=128;
      const g=c.getContext('2d'),v=g.createRadialGradient(64,64,0,64,64,64);
      v.addColorStop(0,'#79caff99');v.addColorStop(1,'#4ba8ff00');
      g.fillStyle=v;g.fillRect(0,0,128,128);
      const d=g.getImageData(0,0,128,128).data;
      if(d[3]!==0||d[(64*128+64)*4+3]<145)throw Error('Missing source hull glow');
      return c.toDataURL('image/png').split(',')[1];
    }""")
    save_fx('fx_hull_engine_glow',encoded)
    # Render the original evolution function on a transparent Image to obtain
    # individual source-over layers, and on the real recovered chassis for
    # independent golden compositions. Never alter its drawing instructions.
    page.add_script_tag(content=section('const evolutionMounts=','function titanAngle433('))
    # Execute the unchanged source turret on 121 charge states at 4x
    # authoring resolution. Recoil and aiming remain continuous native transforms.
    lance=page.evaluate("""()=>{
      const atlas=document.createElement('canvas');atlas.width=1430;atlas.height=550;
      const g=atlas.getContext('2d');let signatures=new Set();
      for(let n=0;n<=120;n++){
        const c=document.createElement('canvas');c.width=128;c.height=48;
        const q=c.getContext('2d');q.translate(64,24);q.scale(4,4);
        lanceTurret452(q,n/120,0);
        const d=q.getImageData(0,0,128,48).data;
        let visible=0;for(let i=3;i<d.length;i+=4)if(d[i]>8)visible++;
        if(visible<500)throw Error('Missing lance pose '+n);
        for(let x=0;x<128;x++)if(d[x*4+3]||d[((47*128+x)*4)+3])throw Error('Lance vertical clipping');
        for(let y=0;y<48;y++)if(d[(y*128)*4+3]||d[(y*128+127)*4+3])throw Error('Lance horizontal clipping');
        signatures.add(c.toDataURL());g.drawImage(c,n%11*130+1,Math.floor(n/11)*50+1);
      }
      if(signatures.size!==121)throw Error('Duplicate lance charge poses '+signatures.size);
      return atlas.toDataURL('image/png').split(',')[1];
    }""")
    data=base64.b64decode(lance,validate=True)
    assert data.startswith(b'\x89PNG\r\n\x1a\n') and struct.unpack('>II',data[16:24])==(1430,550)
    (out/'lance_charge.png').write_bytes(data)
    report['lance_charge']={'sha256':hashlib.sha256(data).hexdigest(),'poses':121,
        'tile':[128,48],'pitch':[130,50],'columns':11,'source_scale':4}
    report['hull_evolution']={}
    for hull in ('scout','tank','striker','vector','frontier'):
        base64_png=base64.b64encode((fx_out/('actor_'+hull+'.png')).read_bytes()).decode('ascii')
        result=page.evaluate("""async ({hull,base64_png})=>{
          const tile=272,pitch=274,cols=7,rows=4;
          const canvas=()=>{let c=document.createElement('canvas');c.width=c.height=tile;return c};
          const load=async uri=>{let i=new Image();i.src=uri;await i.decode();return i};
          const base=await load('data:image/png;base64,'+base64_png);
          const transparent=await load(canvas().toDataURL());
          const atlas=document.createElement('canvas');atlas.width=cols*pitch;atlas.height=rows*pitch;
          const g=atlas.getContext('2d'),layers=[];
          const put=(i,c)=>g.drawImage(c,i%cols*pitch+1,Math.floor(i/cols)*pitch+1,tile,tile);
          const baseTile=canvas();baseTile.getContext('2d').drawImage(base,0,0,tile,tile);put(0,baseTile);
          let i=1;
          evolutionCache.clear();
          for(const id of evolutionIds)for(const count of [1,3,6]){
            const c=evolvedHull(hull,transparent,{[id]:count});
            const data=c.getContext('2d').getImageData(0,0,tile,tile).data;
            let visible=0;for(let p=3;p<data.length;p+=4)if(data[p]>8)visible++;
            if(visible<50)throw Error('Missing evolution layer '+hull+' '+id+' '+count);
            layers.push(c);put(i++,c);
          }
          for(const id of ['rocket','lance']){
            const c=evolvedHull(hull,transparent,{[id]:1});
            layers.push(c);put(i++,c);
          }
          if(i!==27)throw Error('Evolution atlas layout');
          // Source order: three side-mounted modules (both disjoint sides),
          // five central/outer modules, rocket, lance. Verify representative
          // mixtures and all-tier cases against the unchanged source renderer.
          const cases=[[1,1,1,1,1,1,1,1,1,1],[3,3,3,3,3,3,3,3,1,1],
            [6,6,6,6,6,6,6,6,1,1],[0,6,1,3,0,6,3,1,1,0],
            [6,1,0,6,3,1,0,6,0,1],[3,0,6,1,6,0,1,3,1,1]];
          let peak=0,mean=0;
          for(const counts of cases){
            const bag=Object.fromEntries([...evolutionIds,'rocket','lance'].map((id,j)=>[id,counts[j]]));
            evolutionCache.clear();
            const direct=evolvedHull(hull,base,bag);
            const c=canvas(),q=c.getContext('2d');q.drawImage(baseTile,0,0);
            for(let j=0;j<10;j++)if(counts[j]){
              const idx=j<8?j*3+[1,3,6].indexOf(counts[j]):24+j-8;
              q.drawImage(layers[idx],0,0);
            }
            const a=q.getImageData(0,0,tile,tile).data,b=direct.getContext('2d').getImageData(0,0,tile,tile).data;
            let sum=0,max=0;
            for(let p=0;p<a.length;p+=4){
              for(let k=0;k<4;k++){
                const v=k===3?Math.abs(a[p+3]-b[p+3]):Math.abs(a[p+k]*a[p+3]/255-b[p+k]*b[p+3]/255);
                max=Math.max(max,v);sum+=v;
              }
            }
            peak=Math.max(peak,max);mean=Math.max(mean,sum/a.length);
            if(counts.slice(0,8).every(n=>n===6)&&counts[8]&&counts[9])put(27,direct);
          }
          // Small premultiplied rounding differences are expected when an
          // intermediate transparent canvas is quantized to 8 bits.
          if(peak>12||mean>.20)throw Error('Evolution compositing mismatch '+hull+' '+peak+' '+mean);
          return {png:atlas.toDataURL('image/png').split(',')[1],peak,mean,cases:cases.length};
        }""",{'hull':hull,'base64_png':base64_png})
        data=base64.b64decode(result['png'],validate=True)
        assert data.startswith(b'\x89PNG\r\n\x1a\n') and struct.unpack('>II',data[16:24])==(1918,1096)
        name='evolution_'+hull
        (out/(name+'.png')).write_bytes(data)
        report['hull_evolution'][name]={'sha256':hashlib.sha256(data).hexdigest(),
            'tile':272,'pitch':274,'columns':7,'layers':26,'golden_tile':27,
            'comparison_cases':result['cases'],'max_premultiplied_error':result['peak'],'mean_error':result['mean']}
    browser.close()
assert len(report['atlases'])==60 and len(report['fx'])==14 and len(report['armor_parts'])==12 and len(report['hull_evolution'])==5
(out/'provenance.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
print('G1_R_ORIGINAL_COMBAT_BAKE_OK: 60 atlases, 780 source pose frames; 5 evolution atlases, 30 source comparisons; 121 lance poses; 299 interceptor exhaust frames; 8 rotor tiles; 324 reactor frames; 468 source armor parts')
