from pathlib import Path
import hashlib, json, base64
from art.hauler470 import render
from art.salvage471 import bake, alpha_bounds
root = Path(__file__).resolve().parent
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
patch = (root / 'cargo467.patch.html').read_bytes() + (root / 'extraction467.scene.html').read_bytes() + (root / 'extraction468.polish.html').read_bytes() + (root / 'extraction469.redesign.html').read_bytes() + (root / 'trade470.html').read_bytes() + (root / 'salvage471.html').read_bytes() + (root / 'combat472.html').read_bytes()
# Verified original bytes remain intact; apply the narrowly scoped pickup hook
# only to the assembled candidate (never to the baseline or source parts).
pickup_before = "let p=c.pending,t=Cargo465.slot(c.items,p.w,p.h);if(!t){status.textContent='Нет места. Освободи ячейки.';return}c.items.push({...p,...t});c.pending=null;".encode('utf-8')
pickup_after = "let p=c.pending,packed=Cargo465.pickup467(c.items,p);if(!packed){status.textContent='Нет места. Освободи ячейки.';return}c.items=packed;status.textContent='';c.pending=null;".encode('utf-8')
if game.count(pickup_before) != 1:
    raise SystemExit('Expected exactly one cargo pickup hook')
game = game.replace(pickup_before, pickup_after, 1)
# Bake authored meshes offline; mobile devices only draw the cached raster assets.
for token, view, weapon in [('HAULER_TOP','top',None),('HAULER_ISO','isometric',None),('WEAPON_PULSE','isometric','pulse'),('WEAPON_RAIL','isometric','rail'),('WEAPON_TESLA','isometric','tesla')]:
    key = ('__'+token+'470__').encode()
    if patch.count(key)!=1: raise SystemExit('Missing art token '+token)
    patch=patch.replace(key,base64.b64encode(render(view,weapon=weapon)))
salvage, crate_frames, settlement = bake()
assets471 = {k:base64.b64encode(v).decode('ascii') for k,v in salvage.items()}
assets471['bounds'] = {k:alpha_bounds(v) for k,v in salvage.items()}
assets471['crate'] = [base64.b64encode(v).decode('ascii') for v in crate_frames]
assets471['settlement'] = base64.b64encode(settlement).decode('ascii')
if patch.count(b'__SALVAGE_ASSETS471__') != 1:
    raise SystemExit('Missing salvage asset token')
patch=patch.replace(b'__SALVAGE_ASSETS471__',json.dumps(assets471,separators=(',',':')).encode())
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
print('4.72 candidate SHA-256:', hashlib.sha256(game).hexdigest())
# Dedicated standalone cargo component lab. Uses exactly the candidate game bytes.
lab = '''<!doctype html><html lang="ru"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>OVERSTACK 4.72 Cargo Lab</title><style>body{margin:0;background:#171b1b;color:#e0e3db;font:14px system-ui}header{padding:12px;display:flex;flex-wrap:wrap;gap:8px;align-items:center}button,select{background:#303a34;color:inherit;border:1px solid #69766b;border-radius:6px;padding:8px}iframe{display:block;margin:auto;border:1px solid #555;max-width:100%;width:390px;height:844px}</style><header><strong>OVERSTACK / Cargo Lab 4.72</strong><button id="empty">Пустой отсек</button><button id="rarity">4 редкости</button><button id="trade">Торговля</button><button id="sale">Продажа</button><button id="garage">Арсенал</button><button id="evac">Эвакуация</button><select id="size"><option value="390,844">390 × 844</option><option value="320,568">320 × 568</option><option value="430,932">430 × 932</option></select></header><iframe id="frame" title="Cargo component" sandbox="allow-scripts allow-same-origin"></iframe><script>const game=__GAME__;const frame=document.getElementById("frame");frame.srcdoc=game;function scene(name){frame.contentWindow.postMessage({kind:"cargo467lab",name},"*")}document.getElementById("empty").onclick=()=>scene("empty");document.getElementById("rarity").onclick=()=>scene("rarity");for(const name of ["trade","sale","garage","evac"])document.getElementById(name).onclick=()=>scene(name);document.getElementById("size").onchange=e=>{const [w,h]=e.target.value.split(",");frame.style.width=w+"px";frame.style.height=h+"px"};frame.onload=()=>scene("empty");</script></html>'''
hook = """<script>window.addEventListener('message',e=>{if(e.source!==parent||e.data?.kind!=='cargo467lab')return;__test.reset(461);S.phase='exit';window.cargoLab465={items:[],pending:null,opened:[]};if(e.data.name==='evac'){S.room=16;S.phase='evac';renderEvac();return}if(e.data.name==='garage'){debugMeta466={credits:3000,owned:[],receipts:{},equipped:'pulse'};garage466();return}if(e.data.name==='trade'){S.cargo465={items:[{...Cargo465.roll(465,1),id:'lab-trade',value:3000,x:0,y:0}],pending:null,opened:[]};trade466();return}if(e.data.name==='sale'){debugMeta466={credits:3000,owned:[],receipts:{},equipped:'pulse'};S.sale466={id:'lab-sale',amount:3000,done:true,active:false,manifest471:[{name:'Энергостержень',kind:'rod',w:1,h:4,value:1600},{name:'Оптический блок',kind:'optic',w:2,h:2,value:1400}]};saleResult466();return}if(e.data.name==='rarity'){const kinds=['chip','servo','optic','rod'],positions=[[0,0],[2,0],[0,2],[5,0]];for(let i=0;i<4;i++){for(let room=1;room<=4096;room++){const p=Cargo465.roll(465,room);if(p.rarity===i&&p.art===kinds[i]){window.cargoLab465.items.push({...p,id:'lab-'+i,x:positions[i][0],y:positions[i][1]});break}}}}openCargo(()=>{},true)});</script>""".encode("utf-8")
lab_game=game.replace(marker,hook+marker)
(root / 'Component_Lab_4.67.html').write_text(lab.replace('__GAME__',json.dumps(lab_game.decode('utf-8'),ensure_ascii=False).replace('<','\\u003c')),encoding='utf-8')
