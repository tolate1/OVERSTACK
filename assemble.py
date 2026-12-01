from pathlib import Path
import hashlib, json, base64, time, os, sys
from art.hauler470 import render
from prototypes.bench510 import bake as bake_bench509, anchors as bench_anchors510, layers as bench_layers510
from patches.physical505 import apply_505, bind_contacts_505
from patches.expeditions506 import apply_506
from gameplay.salvage507_art import bake507
from art.salvage471 import bake, alpha_bounds
from art.bake_cache488 import cached_bake
root = Path(__file__).resolve().parent
build_started = time.monotonic()
manifest = json.loads((root / 'source-parts/manifest.json').read_text(encoding='utf-8'))
for name, spec in manifest.items():
    data = b''.join((root / part).read_bytes() for part in spec['parts'])
    digest = hashlib.sha256(data).hexdigest()
    if digest != spec['sha256']:
        raise SystemExit(f'{name}: SHA-256 mismatch: {digest}')
    (root / name).write_bytes(data)
    print(f'{name}: {len(data)} bytes; SHA-256 {digest} verified')
# Candidate is a deterministic composition of two independently verified sources.
game = (root / 'OVERSTACK.html').read_bytes()
patch = (root / 'cargo467.patch.html').read_bytes() + (root / 'extraction467.scene.html').read_bytes() + (root / 'extraction468.polish.html').read_bytes() + (root / 'extraction469.redesign.html').read_bytes() + (root / 'trade470.html').read_bytes() + (root / 'salvage471.html').read_bytes() + (root / 'combat472.html').read_bytes() + (root / 'stability473.html').read_bytes() + (root / 'loot474.html').read_bytes()

# 5.04 candidate-only gameplay changes, preserving sealed source inputs.
def patch_hook504(original, replacement):
    global patch
    original=original.encode('utf-8'); replacement=replacement.encode('utf-8')
    if patch.count(original)!=1:
        raise SystemExit('5.04 patch hook mismatch: '+original[:100].decode('utf-8'))
    patch=patch.replace(original,replacement,1)
patch_hook504(" const sale=S?.sale466,items=S?.cargo465?.items||[],lines=items.map(p=>({name:String(p.name),kind:__test.cargoKind467(p),w:p.w,h:p.h,value:p.value}));\n const valid=lines.length>0&&lines.every(p=>Number.isSafeInteger(p.value)&&p.value>0)&&lines.reduce((n,p)=>n+p.value,0)===sale?.amount;\n const result=cash0.apply(this,a);if(result&&valid)sale.manifest471=lines;return result\n};", " const sale=S?.sale466;if(!sale?.active||sale.done||typeof sale.id!=='string'||!sale.id||!Number.isSafeInteger(sale.amount)||sale.amount<=0)return false;\n const cargo=cargoState(),items=cargo.items,receipt=meta466().receipts[sale.id];\n // Bind exact cargo to sale ID before the idempotent wallet write.\n const lines=items.map(p=>({id:p.id,name:String(p.name),kind:__test.cargoKind467(p),w:p.w,h:p.h,value:p.value}));\n const valid=lines.length>0&&lines.every(p=>Number.isSafeInteger(p.value)&&p.value>0)&&lines.reduce((n,p)=>n+p.value,0)===sale.amount;\n if(!valid||cargo.pending||(receipt!==undefined&&receipt!==sale.amount))return false;\n const previousManifest=sale.manifest471,previousPrepared=sale.prepared504,previousDone=sale.done,phase=S.phase,resume=S.resume,pending=cargo.pending;\n sale.manifest471=lines;sale.prepared504=sale.id;\n if(!save()){if(previousManifest===undefined)delete sale.manifest471;else sale.manifest471=previousManifest;if(previousPrepared===undefined)delete sale.prepared504;else sale.prepared504=previousPrepared;return false}\n if(!cash0.apply(this,a))return false;\n // No success screen until the final run state is durable. A failed\n // final write leaves a recoverable, already-paid checkpoint.\n S.phase='exit';\n if(!save()){S.phase=phase;S.resume=resume;cargo.items=items;cargo.pending=pending;sale.active=true;if(previousDone===undefined)delete sale.done;else sale.done=previousDone;return false}\n mirrorRun473();return true\n};\n// Only reconcile a prepared sale whose exact receipt already exists.\nconst restore504=restore;restore=function(...a){\n const result=restore504.apply(this,a),sale=S?.sale466;\n if(!debug&&sale?.active&&!sale.done&&sale.prepared504===sale.id&&meta466().receipts[sale.id]===sale.amount){\n  const z=transfer();if((!z||z.complete)&&!S.enemies.some(e=>e.hp>0)&&cash466()){saleResult466();hud()}\n }\n return result\n};")
patch_hook504(" button.before(info);const tag=panel.querySelector('.encounterTag');", " button.before(info);\n const items=cargoState().items,units=items.length,cells=items.reduce((n,p)=>n+p.w*p.h,0);\n const caption=panel.querySelector('.tradeSummary small');\n if(caption){caption.textContent='СТОИМОСТЬ ГРУЗА';const line=document.createElement('span');line.className='tradeManifest504';line.textContent=units+' шт. · '+cells+' / 30 ячеек';caption.append(line)}\n const tag=panel.querySelector('.encounterTag');")
patch_hook504("const label=b.querySelector('.weaponState467');label.textContent=state==='equipped'?'✓ Установлено':state==='owned'?'Установить':state==='locked'?'Недоступно · '+w[2]:'Купить · '+w[2];if(state==='buy'||state==='locked')label.insertAdjacentHTML('beforeend',credit466())", "const label=b.querySelector('.weaponState467');label.textContent=state==='equipped'?'✓ Установлено':state==='owned'?'Установить':state==='locked'?m.credits+' / '+w[2]:'Купить · '+w[2];if(state==='buy'||state==='locked')label.insertAdjacentHTML('beforeend',credit466());\n   if(state==='locked'){b.style.setProperty('--fund504',Math.max(0,Math.min(100,m.credits/w[2]*100))+'%');b.setAttribute('aria-label',w[1]+', цена '+w[2]+' кредитов, не хватает '+(w[2]-m.credits));b.title='Не хватает '+(w[2]-m.credits)+' кредитов'}else{b.style.removeProperty('--fund504');b.removeAttribute('aria-label');b.removeAttribute('title')}")
patch_hook504("  const r=canvas.getBoundingClientRect(),w=r.width,h=r.height,dpr=Math.min(2,devicePixelRatio||1),t=(now-start)/1000;\n  if(!(w>0&&h>0)){stopWeaponDemo509(bench);return}", "  const r=canvas.getBoundingClientRect(),w=r.width,h=r.height,dpr=Math.min(2,devicePixelRatio||1),t=(now-start)/1000;\n  // A missed firing window is cancellation, not an invisible shot.\n  const lifetime=kind==='tesla'?.68:.28;\n  if(!(w>0&&h>0)||t>=duration||(!played&&t-fire>=lifetime)){stopWeaponDemo509(bench);return}")
patch_hook504("  if(!played&&age>=0){played=true;bench.dataset.shot510=JSON.stringify({kind,points,w,h});play468(kind==='tesla'?'tesla-arc':kind==='pulse'?'pulse-shot':'rail-shot','combat')}\n  setWeaponPhase509", "  setWeaponPhase509")
patch_hook504("   }finally{g.restore()}\n  }\n  window.__osMotion468.frames++;if(t<duration)token.raf=requestAnimationFrame(step);else stopWeaponDemo509(bench)", "   }finally{g.restore()}\n   // Record and sound are emitted only after drawing the actual discharge.\n   if(!played&&age>=0){played=true;bench.dataset.shot510=JSON.stringify({kind,points,w,h});play468(kind==='tesla'?'tesla-arc':kind==='pulse'?'pulse-shot':'rail-shot','combat')}\n  }\n  window.__osMotion468.frames++;token.raf=requestAnimationFrame(step)")
patch_hook504(" stage.append(label,skip);stage.dataset.settlement496='done';amount.textContent='+'+total;amount.dataset.settled='true';", " stage.append(label,skip);stage.dataset.settlement496='done';amount.textContent='+'+total;amount.dataset.settled='true';\n amount.setAttribute('aria-label','Начислено '+total+' кредитов');")
patch_hook504("label.textContent=phase==='verify'?'СДЕЛКА ПОДТВЕРЖДЕНА':phase==='release'?'ВЫДАЧА КРЕДИТОВ':'КРЕДИТЫ СОХРАНЕНЫ';", "label.textContent=phase==='verify'?'СДЕЛКА ПОДТВЕРЖДЕНА':phase==='release'?'ВЫДАЧА КРЕДИТОВ':'АНИМАЦИЯ НАЧИСЛЕНИЯ';")
patch += "<style id=\"extraction504-continuity\">\n.meta467 .tradeManifest504{display:block;color:#b8c7bd;font-size:11px;font-variant-numeric:tabular-nums;letter-spacing:0;margin-top:3px}\n.meta467 .arsenal466 [data-status=\"locked\"] .weaponState467{position:relative;padding-bottom:5px;font-variant-numeric:tabular-nums}\n.meta467 .arsenal466 [data-status=\"locked\"] .weaponState467:after{content:\"\";position:absolute;left:0;right:0;bottom:0;height:2px;background:linear-gradient(to right,#a9b79a var(--fund504,0%),#3c443c var(--fund504,0%));pointer-events:none}\n.meta467 .saleStage[data-settlement496=\"credit\"] .salePhase496{color:#d9c99f}\n</style>".encode('utf-8')+b'\n'

# 5.05 physical interactions are applied after the checked 5.04 hooks.
patch=apply_505(patch)
# Candidate-only controller and persistence hooks; original source and baseline stay intact.
cargo_start=game.index(b'function openCargo(')
cargo_end=game.index(b'\n\n\nconst META466=',cargo_start)
game=game[:cargo_start]+(root/'cargo473.controller.js').read_bytes()+game[cargo_end:]
def hook473(original,replacement):
    global game
    original=original.encode('utf-8');replacement=replacement.encode('utf-8')
    if game.count(original)!=1: raise SystemExit('4.73 hook mismatch: '+original[:80].decode('utf-8'))
    game=game.replace(original,replacement,1)
hook473("function save(){if(debug||!S||S.phase==='dead')return;let state=JSON.parse(JSON.stringify(S));if(state.phase==='pause')state.phase=state.resume;if(state.phase==='transition')return;write(STORE,{v:1,seed,spawnState,combatState,lootState,state});lastSave=performance.now()}", "function save(){if(window.__runtimeFault473)return false;if(debug)return true;if(!S||S.phase==='dead')return false;let state=JSON.parse(JSON.stringify(S));if(state.phase==='pause')state.phase=state.resume;if(state.phase==='transition')return false;const next={v:1,seed,spawnState,combatState,lootState,state};lastSave=performance.now();if(!validSave(next)){saveOK=false;return false}const previous=read(STORE),ok=write(STORE,next);if(ok){saveOK=true;if(validSave(previous))try{localStorage.setItem(STORE+'.previous473',JSON.stringify(previous))}catch{}}return ok}")
hook473("function read(k){try{return JSON.parse(localStorage.getItem(k)||'null')}catch{return null}}", "function read(k){try{const raw=localStorage.getItem(k);if(raw===null)return null;let data=null;try{data=JSON.parse(raw)}catch{}if(k===STORE&&!validSave(data)){try{const previous=JSON.parse(localStorage.getItem(STORE+'.previous473')||'null');if(validSave(previous))return previous}catch{}}if(k==='overstack.meta466'&&!validMeta473(data)){try{const previous=JSON.parse(localStorage.getItem(k+'.previous473')||'null');if(validMeta473(previous))return previous}catch{}return null}return data}catch{return null}}")
hook473("function drop(k){try{localStorage.removeItem(k)}catch{saveOK=false}}","function drop(k){try{localStorage.removeItem(k);if(k===STORE)localStorage.removeItem(STORE+'.previous473')}catch{saveOK=false}}")
hook473("if(!validSave(o)){drop(STORE);title();return}","if(!validSave(o)){title();return}")
# Bind the live restore function on actual Continue, including wrappers installed after title().
hook473("if(saved)$('#continue').onclick=restore;", "if(saved)$('#continue').onclick=()=>restore();")
hook473("if(!e.isPrimary||e.button!==0||feedGesture||!S)return;let phase=S.phase;","if(!e.isPrimary||e.button!==0||feedGesture||!S||e.target.closest('.cargo465'))return;let phase=S.phase;")
hook473("&&Array.isArray(o.state.shopBought)}","&&Array.isArray(o.state.shopBought)&&(o.state.cargo465==null||validCargo473(o.state.cargo465.items,o.state.cargo465.pending,o.state.cargo465.opened))&&validLoot475(o.state)}")
hook473("function storeMeta466(m){if(debug){debugMeta466=structuredClone(m);return true}return write(META466,m)}","function storeMeta466(m){if(debug){debugMeta466=structuredClone(m);return true}try{if(localStorage.getItem(META466)!==null&&!validMeta473(read(META466)))return false}catch{return false}if(!validMeta473(m)||!write(META466,m))return false;try{localStorage.setItem(META466+'.previous473',JSON.stringify(m))}catch{}return true}")
hook473("function frame(now){feelPrune(now);","let cargoDraw473=0;function frame(now){if(window.__runtimeFault473)return;try{feelPrune(now);")
hook473("draw();if(++frameCount%4===0)hud();requestAnimationFrame(frame)}","const cargoStatic=S?.phase!=='active'&&!$('#modal').hidden&&$('#modal').dataset.screen==='cargo465'&&!!$('#cargoGrid');if(!cargoStatic||now-cargoDraw473>=250){draw();cargoDraw473=now;if(++frameCount%4===0||cargoStatic)hud()}requestAnimationFrame(frame)}catch(error){window.__runtimeFault473=true;console.error(error);window.overstackFault473?.(error)}}")
hook473("if(!debug&&!cargoState().opened.includes(S.room))openCargo(()=>{modal(false);hud()})","if(!debug&&!cargoState().opened.includes(S.room))window.startLoot474?.()")
hook473("acquired=feedChoice;take(feedChoice)}if(S?.phase==='shop')","acquired=feedChoice;take(feedChoice);if(S?.loot474?.room===S.room&&!debug)return}if(S?.phase==='shop')")
hook473("e.target.closest('.cargo465'))return;let phase","e.target.closest('.cargo465,[data-loot474]')||window.manualLoot475?.(e.target))return;let phase")
# 5.06 optional contract and crate gameplay, after all existing persistence hooks.
game,patch=apply_506(game,patch)
# 5.07: canonical salvage workspace; legacy saves keep their original path.
hook473("S={...window.expedition506?.startFields(),weapon466:meta466().equipped,phase:'active',room:1", "S={...window.expedition506?.startFields(),...window.salvage507?.startFields(),weapon466:meta466().equipped,phase:'active',room:1")
hook473("function enter(){if(S.rocket450)", "function enter(){window.salvage507?.enter(S,seed);if(S.rocket450)")
hook473("&&validLoot475(o.state)&&(window.expedition506?.validRun(o.state)??true)}", "&&validLoot475(o.state)&&(window.expedition506?.validRun(o.state)??true)&&(window.salvage507?.validRun(o.state)??true)}")
hook473("if(S.phase==='exit'){ctx.fillStyle='#10191628';ctx.fillRect(0,0,W,H)}", "if(S.phase==='exit'&&!window.salvage507?.mode(S)){ctx.fillStyle='#10191628';ctx.fillRect(0,0,W,H)}")
hook473("artLights();reactor430Floor();paint418Lights();", "artLights();reactor430Floor();paint418Lights();window.salvage507?.paint(ctx,S);")
hook473("if(S?.loot474?.room===S.room&&!debug)return", "if((S?.loot474?.room===S.room||window.salvage507?.mode(S))&&!debug)return")
hook473("e.target.closest('.cargo465,[data-loot474]')||window.manualLoot475?.(e.target)", "e.target.closest('.cargo465,[data-loot474]')||window.manualLoot475?.(e.target)")
patch_hook504("const p=progress(run,items,sale.amount);if(!p?.ready||!sale.active||sale.done)return null;", "const p=progress(run,items,sale.amount);if(!p?.ready||!sale.active||sale.done||window.salvage507?.hasContractBonus(run))return null;")
patch_hook504("const paid=receipt(run),sold=run.sale466?.done;\n if(sold)return", "const paid=receipt(run)+(window.salvage507?.previousBonus(run)||0),sold=run.sale466?.done;\n if(paid&&window.salvage507?.mode(run))return '<strong>Контракт выполнен · +'+paid+' кр.</strong>';\n if(sold&&!window.salvage507?.mode(run))return")
patch_hook504("Премия выплачивается вместе с первой успешной сделкой, если условия выполнены.", "Премия выплачивается один раз за экспедицию при первой сделке, удовлетворяющей условиям.")
patch_hook504("Три типа контейнеров · обычная торговля", "Физические контейнеры · обычная торговля")
patch_hook504("const run=S,d=definition(run),paid=receipt(run),lost=cargoValue(run.cargo465?.items||[]),sold=run.sale466?.done?run.sale466.amount:0;", "const run=S,d=definition(run),paid=receipt(run)+(window.salvage507?.previousBonus(run)||0),lost=cargoValue(run.cargo465?.items||[]),sold=(run.sale466?.done?run.sale466.amount:0)+(run.salvage507?.tradeHistory||[]).reduce((n,s)=>n+s.amount,0);")
patch_hook504("window.expedition506={startFields,validRun,crateProfile,chooseCrate,enrich,drawCrateMark,saleBonus,extraTime:", "window.expedition506={startFields,validRun,crateProfile,chooseCrate,enrich,drawCrateMark,saleBonus,contractRows,extraTime:")
patch += b'<style id="salvage507-style">\n' + (root/'gameplay/salvage507.css').read_bytes() + b'\n</style>\n<script id="salvage507-script">\n' + (root/'gameplay/salvage507.js').read_bytes() + b'\n</script>\n'

# 5.08: partial trade and independent delivery objectives.
hook473("&&(window.salvage507?.validRun(o.state)??true)}", "&&(window.salvage507?.validRun(o.state)??true)&&(window.trade508?.validRun(o.state)??true)}")
patch_hook504("function advanceTransfer470(dt){\n const z=transfer();", "function advanceTransfer470(dt){\n if(window.trade508?.saleOf(S))return;\n const z=transfer();")
patch_hook504("const pose=cargoPose505(z,S.cargo465?.items||[],mx,my,reduce);", "const pose=cargoPose505(z,window.trade508?.selected(S)||S.cargo465?.items||[],mx,my,reduce);")
patch_hook504("const label=z.complete?'ПЕРЕДАЧА ЗАВЕРШЕНА':near?", "const label=window.trade508?.blocked(S)?'КАНАЛ ЗАБЛОКИРОВАН':z.complete?'ПЕРЕДАЧА ЗАВЕРШЕНА':near?")
patch_hook504("sold=(run.sale466?.done?run.sale466.amount:0)", "sold=(run.sale466?.done&&!run.sale466.aborted508?run.sale466.amount:0)")
patch += b'<style id="trade508-style">\n' + (root/'gameplay/trade508.css').read_bytes() + b'\n</style>\n<script id="trade508-script">\n' + (root/'gameplay/trade508.js').read_bytes() + b'\n</script>\n'

# Bake authored meshes offline; mobile devices only draw the cached raster assets.
for token, view, weapon in [('HAULER_TOP','top',None),('HAULER_ISO','isometric',None),('WEAPON_PULSE','isometric','pulse'),('WEAPON_RAIL','isometric','rail'),('WEAPON_TESLA','isometric','tesla')]:
    key = ('__'+token+'470__').encode()
    if patch.count(key)!=1: raise SystemExit('Missing art token '+token)
    patch=patch.replace(key,base64.b64encode(render(view,weapon=weapon)))
# Four separate same-camera layers; original catalog art remains untouched.
bench509=bake_bench509()
if list(bench509)!=['stand','pulse','rail','tesla']:
    raise SystemExit('Incomplete stand asset bake')
for name,data in bench509.items():
    key=('__BENCH509_'+name.upper()+'__').encode()
    if patch.count(key)!=1: raise SystemExit('Missing bench art token '+name)
    patch=patch.replace(key,base64.b64encode(data))
framing510=bench_layers510()[1]
anchors510=bench_anchors510(framing510)
patch=bind_contacts_505(patch,framing510)
if patch.count(b'__BENCH510_ANCHORS__')!=1:
    raise SystemExit('Missing bench anchor token')
patch=patch.replace(b'__BENCH510_ANCHORS__',json.dumps(anchors510,separators=(',',':')).encode())
print('Bench layer bytes:',sum(map(len,bench509.values())), 'muzzle anchors:', anchors510,flush=True)
salvage_started=time.monotonic()
(salvage, crate_frames, settlement, crate_loads, crate_openings), salvage_cache_hit = cached_bake(bake,os.environ.get('OVERSTACK_BAKE_CACHE'))
salvage_elapsed=time.monotonic()-salvage_started
assert len(crate_loads)==24 and len(crate_openings)==8 and all(len(s)==13 for s in crate_openings.values()), 'Incomplete crate sprite bake'
assets471 = {k:base64.b64encode(v).decode('ascii') for k,v in salvage.items()}
assets471['bounds'] = {k:alpha_bounds(v) for k,v in salvage.items()}
assets471['crate'] = [base64.b64encode(v).decode('ascii') for v in crate_frames]
assets471['crateLoads482'] = {k:base64.b64encode(v).decode('ascii') for k,v in crate_loads.items()}
assets471['crateOpenings483'] = {k:[base64.b64encode(v).decode('ascii') for v in seq] for k,seq in crate_openings.items()}
assets471['settlement'] = base64.b64encode(settlement).decode('ascii')
if patch.count(b'__SALVAGE_ASSETS471__') != 1:
    raise SystemExit('Missing salvage asset token')
patch=patch.replace(b'__SALVAGE_ASSETS471__',json.dumps(assets471,separators=(',',':')).encode())
# Separate world crate body/lid and new component art; shared projection.
art507=bake507()
assert len(art507['crates'])==4 and len(art507['items'])==4
if patch.count(b'__SALVAGE507_ART__')!=1: raise SystemExit('Missing 5.07 art token')
patch=patch.replace(b'__SALVAGE507_ART__',json.dumps(art507,separators=(',',':')).encode('utf-8'))
# Route the original synth effects through the same mixer as recorded samples.
for original,replacement in [(b'g.connect(audio.destination);o.start(t);',b'g.connect(window.audioBusEnsure468?.()?.ui||audio.destination);o.start(t);'),(b'master.connect(audio.destination);let o=',b'master.connect(window.audioBusEnsure468?.()?.combat||audio.destination);let o=')]:
    if game.count(original)!=1: raise SystemExit('Legacy audio output hook mismatch')
    game=game.replace(original,replacement,1)
weapon_audio_before = b"damage(t,baseDamage()*2,'weapon466')}}combatSfx('crit')}"
weapon_audio_after = b"damage(t,baseDamage()*2,'weapon466')}}combatSfx(id==='tesla'?'teslaWeapon470':'railWeapon470')}"
if game.count(weapon_audio_before)!=1: raise SystemExit('Weapon audio hook mismatch')
game=game.replace(weapon_audio_before,weapon_audio_after,1)
marker = b'</body></html>'
if not game.rstrip().endswith(marker):
    raise SystemExit('Missing expected closing document marker')
game = game.rstrip()[:-len(marker)] + patch + marker + b'\n'
(root / 'OVERSTACK.html').write_bytes(game)
print('5.08 candidate SHA-256:', hashlib.sha256(game).hexdigest())
# Dedicated standalone cargo component lab. Uses exactly the candidate game bytes.
lab = '''<!doctype html><html lang="ru"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>OVERSTACK 5.08 Cargo Lab</title><style>body{margin:0;background:#171b1b;color:#e0e3db;font:14px system-ui}header{padding:12px;display:flex;flex-wrap:wrap;gap:8px;align-items:center}button,select{background:#303a34;color:inherit;border:1px solid #69766b;border-radius:6px;padding:8px}iframe{display:block;margin:auto;border:1px solid #555;max-width:100%;width:390px;height:844px}</style><header><strong>OVERSTACK / Cargo Lab 5.08</strong><button id="empty">Пустой отсек</button><button id="rarity">4 редкости</button><button id="trade">Торговля</button><button id="sale">Продажа</button><button id="garage">Арсенал</button><button id="evac">Эвакуация</button><select id="size"><option value="390,844">390 × 844</option><option value="320,568">320 × 568</option><option value="430,932">430 × 932</option></select></header><iframe id="frame" title="Cargo component" sandbox="allow-scripts allow-same-origin"></iframe><script>const game=__GAME__;const frame=document.getElementById("frame");frame.srcdoc=game;function scene(name){frame.contentWindow.postMessage({kind:"cargo467lab",name},"*")}document.getElementById("empty").onclick=()=>scene("empty");document.getElementById("rarity").onclick=()=>scene("rarity");for(const name of ["trade","sale","garage","evac"])document.getElementById(name).onclick=()=>scene(name);document.getElementById("size").onchange=e=>{const [w,h]=e.target.value.split(",");frame.style.width=w+"px";frame.style.height=h+"px"};frame.onload=()=>scene("empty");</script></html>'''
hook = """<script>window.addEventListener('message',e=>{if(e.source!==parent||e.data?.kind!=='cargo467lab')return;__test.reset(461);S.phase='exit';window.cargoLab465={items:[],pending:null,opened:[]};if(e.data.name==='evac'){S.room=16;S.phase='evac';renderEvac();return}if(e.data.name==='garage'){debugMeta466={credits:3000,owned:[],receipts:{},equipped:'pulse'};garage466();return}if(e.data.name==='trade'){S.cargo465={items:[{...Cargo465.roll(465,1),id:'lab-trade',value:3000,x:0,y:0}],pending:null,opened:[]};trade466();return}if(e.data.name==='sale'){debugMeta466={credits:3000,owned:[],receipts:{},equipped:'pulse'};S.sale466={id:'lab-sale',amount:3000,done:true,active:false,manifest471:[{name:'Энергостержень',kind:'rod',w:1,h:4,value:1600},{name:'Оптический блок',kind:'optic',w:2,h:2,value:1400}]};saleResult466();return}if(e.data.name==='rarity'){const kinds=['chip','servo','optic','rod'],positions=[[0,0],[2,0],[0,2],[5,0]];for(let i=0;i<4;i++){for(let room=1;room<=4096;room++){const p=Cargo465.roll(465,room);if(p.rarity===i&&p.art===kinds[i]){window.cargoLab465.items.push({...p,id:'lab-'+i,x:positions[i][0],y:positions[i][1]});break}}}}openCargo(()=>{},true)});</script>""".encode("utf-8")
lab_game=game.replace(marker,hook+marker)
(root / 'Component_Lab_4.67.html').write_text(lab.replace('__GAME__',json.dumps(lab_game.decode('utf-8'),ensure_ascii=False).replace('<','\\u003c')),encoding='utf-8')

# Exact offline build evidence; time is deliberately excluded from game bytes.
opening_pngs=[png for sequence in crate_openings.values() for png in sequence]
crate_pngs=[*crate_frames,*crate_loads.values(),*opening_pngs]
metrics484={
    'candidate':'5.08',
    'candidate_sha256':hashlib.sha256(game).hexdigest(),
    'candidate_html_bytes':len(game),
    'lab_html_bytes':(root/'Component_Lab_4.67.html').stat().st_size,
    'salvage_bake_seconds':round(salvage_elapsed,3),
    'salvage_cache_hit':salvage_cache_hit,
    'build_seconds':round(time.monotonic()-build_started,3),
    'opening_workers_requested':os.environ.get('OVERSTACK_BAKE_WORKERS','1'),
    'opening_workers_effective':max(1,min(2,int(os.environ.get('OVERSTACK_BAKE_WORKERS','1')))) if sys.platform.startswith('linux') else 1,
    'crate_png_count':len(crate_pngs),
    'crate_png_bytes':sum(map(len,crate_pngs)),
    'opening_png_count':len(opening_pngs),
    'opening_png_bytes':sum(map(len,opening_pngs)),
    'active_sequence_nominal_rgba_bytes':18*176*176*4,
    'note':'RGBA estimate covers one 18-frame sequence only; excludes decoded-cache overhead, browser memory, base64 and other assets.',
    'opening_png_sha256':{key:[hashlib.sha256(v).hexdigest() for v in seq] for key,seq in crate_openings.items()}
}
(root/'build-metrics.json').write_text(json.dumps(metrics484,indent=2)+'\n',encoding='utf-8')
print('Build metrics:',json.dumps({k:v for k,v in metrics484.items() if k!='opening_png_sha256'}),flush=True)
