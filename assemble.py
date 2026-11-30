from pathlib import Path
import hashlib, json, base64
from art.hauler470 import render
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
patch = (root / 'cargo467.patch.html').read_bytes() + (root / 'extraction467.scene.html').read_bytes() + (root / 'extraction468.polish.html').read_bytes() + (root / 'extraction469.redesign.html').read_bytes() + (root / 'trade470.html').read_bytes()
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
marker = b'</body></html>'
if not game.rstrip().endswith(marker):
    raise SystemExit('Missing expected closing document marker')
game = game.rstrip()[:-len(marker)] + patch + marker + b'\n'
(root / 'OVERSTACK.html').write_bytes(game)
print('4.67 candidate SHA-256:', hashlib.sha256(game).hexdigest())
# Dedicated standalone cargo component lab. Uses exactly the candidate game bytes.
lab = '''<!doctype html><html lang="ru"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>OVERSTACK 4.70 Cargo Lab</title><style>body{margin:0;background:#171b1b;color:#e0e3db;font:14px system-ui}header{padding:12px;display:flex;flex-wrap:wrap;gap:8px;align-items:center}button,select{background:#303a34;color:inherit;border:1px solid #69766b;border-radius:6px;padding:8px}iframe{display:block;margin:auto;border:1px solid #555;max-width:100%;width:390px;height:844px}</style><header><strong>OVERSTACK / Cargo Lab 4.70</strong><button id="empty">Пустой отсек</button><button id="rarity">4 редкости</button><button id="trade">Торговля</button><button id="sale">Продажа</button><button id="garage">Арсенал</button><select id="size"><option value="390,844">390 × 844</option><option value="320,568">320 × 568</option><option value="430,932">430 × 932</option></select></header><iframe id="frame" title="Cargo component" sandbox="allow-scripts allow-same-origin"></iframe><script>const game=__GAME__;const frame=document.getElementById("frame");frame.srcdoc=game;function scene(name){frame.contentWindow.postMessage({kind:"cargo467lab",name},"*")}document.getElementById("empty").onclick=()=>scene("empty");document.getElementById("rarity").onclick=()=>scene("rarity");for(const name of ["trade","sale","garage"])document.getElementById(name).onclick=()=>scene(name);document.getElementById("size").onchange=e=>{const [w,h]=e.target.value.split(",");frame.style.width=w+"px";frame.style.height=h+"px"};frame.onload=()=>scene("empty");</script></html>'''
hook = b"""<script>window.addEventListener('message',e=>{if(e.source!==parent||e.data?.kind!=='cargo467lab')return;__test.reset(461);S.phase='exit';window.cargoLab465={items:[],pending:null,opened:[]};if(e.data.name==='garage'){debugMeta466={credits:3000,owned:[],receipts:{},equipped:'pulse'};garage466();return}if(e.data.name==='trade'){S.cargo465={items:[{...Cargo465.roll(465,1),id:'lab-trade',value:3000,x:0,y:0}],pending:null,opened:[]};trade466();return}if(e.data.name==='sale'){debugMeta466={credits:3000,owned:[],receipts:{},equipped:'pulse'};S.sale466={id:'lab-sale',amount:3000,done:true,active:false};saleResult466();return}if(e.data.name==='rarity'){const kinds=['chip','servo','optic','rod'],positions=[[0,0],[2,0],[0,2],[5,0]];for(let i=0;i<4;i++){for(let room=1;room<=4096;room++){const p=Cargo465.roll(465,room);if(p.rarity===i&&p.art===kinds[i]){window.cargoLab465.items.push({...p,id:'lab-'+i,x:positions[i][0],y:positions[i][1]});break}}}}openCargo(()=>{},true)});</script>"""
lab_game=game.replace(marker,hook+marker)
(root / 'Component_Lab_4.67.html').write_text(lab.replace('__GAME__',json.dumps(lab_game.decode('utf-8'),ensure_ascii=False).replace('<','\\u003c')),encoding='utf-8')
