import argparse, base64, json, threading, traceback, time, wave
from PIL import Image, ImageChops
from pathlib import Path
from functools import partial
from http.server import ThreadingHTTPServer, SimpleHTTPRequestHandler
from playwright.sync_api import sync_playwright

root = Path(__file__).resolve().parent
parser = argparse.ArgumentParser()
parser.add_argument('--browser', choices=['firefox', 'webkit'], required=True)
parser.add_argument('--case', action='append', default=[], help='Exact case name, e.g. world_trader_494-390; repeat for multiple cases. Omit for full suite.')
args = parser.parse_args()
folder = root / 'qa-results' / args.browser
if args.case:
    folder = folder / 'focused'
folder.mkdir(parents=True, exist_ok=True)
class QAHandler(SimpleHTTPRequestHandler):
    def end_headers(self):
        self.send_header('Access-Control-Allow-Origin', '*')
        self.send_header('Cross-Origin-Resource-Policy', 'cross-origin')
        super().end_headers()

server = ThreadingHTTPServer(('127.0.0.1', 0), partial(QAHandler, directory=str(root)))
threading.Thread(target=server.serve_forever, daemon=True).start()
url = f'http://127.0.0.1:{server.server_port}'

def ready(page, name='OVERSTACK.html'):
    page.goto(url + '/' + name, wait_until='load', timeout=45000)
    page.wait_for_function('window.__test && dnaGrounds.every(i=>i.complete&&i.naturalWidth)&&Object.values(renderedActors).every(i=>i.complete&&i.naturalWidth)', timeout=30000)
    page.evaluate('document.fonts.ready')
    if name == 'OVERSTACK.html':
        page.wait_for_function("typeof __test.tradeThreat468==='function'&&typeof __test.startPerf468==='function'&&typeof __test.tradeApproach469==='function'&&typeof __test.transfer470==='function'&&typeof __test.evac471==='function'&&typeof __test.stability473==='function'&&typeof __test.worldLoot474==='function'", timeout=5000)

def shot(page, name):
    page.screenshot(path=str(folder / (name + '.png')), timeout=15000)

def motion_hold(page, size, label, ms=1000):
    if size != (390,844):
        return
    marks = page.evaluate("""label => {window.__qaMarks ??= [];window.__qaMarks.push({label,ms:performance.now()});return window.__qaMarks}""",label)
    (folder/'motion').mkdir(exist_ok=True)
    (folder/'motion'/f'{label}.json').write_text(json.dumps(marks,indent=2),encoding='utf-8')
    page.wait_for_timeout(ms)

def home(page, ctx, size):
    assert page.get_by_role('heading', name='OVERSTACK', exact=True).is_visible()
    page.wait_for_timeout(750)
    shot(page, f'home-{size[0]}')
    page.wait_for_timeout(1750)
    shot(page, f'home-settled-{size[0]}')
    assert_home_bounds(page, size)

def assert_home_bounds(page, size):
    stage=page.locator('.front-stage')
    assert stage.count()==1
    game=page.locator('#game').bounding_box()
    st=stage.bounding_box()
    for selector in ('.launch-diorama','.launch-deck','.launch-diorama img'):
        box=stage.locator(selector).bounding_box()
        assert box and st and game
        assert box['x']>=max(0,game['x'],st['x'])-1 and box['x']+box['width']<=min(size[0],game['x']+game['width'],st['x']+st['width'])+1, ('home stage bounds',selector,box,st,game,size)

def home_hulls(page, ctx, size):
    for hull in page.evaluate('Object.keys(HERO)'):
        page.evaluate("hull=>{const p=profile();p.selectedHero=hull;write(PROFILE,p);title()}",hull)
        page.locator('.launch-diorama img').evaluate("img=>img.decode()")
        assert_home_bounds(page,size)
        page.wait_for_timeout(250)
        assert_home_bounds(page,size)
        shot(page,f'home-hull-{hull}-{size[0]}')

def deterministic_combat(page):
    # Freeze only the render clock inside this synchronous capture. Native browser
    # timing and game source are unchanged outside the evaluation.
    return page.evaluate("""() => {
        const original=Object.getOwnPropertyDescriptor(performance,'now');
        let t=1000;
        Object.defineProperty(performance,'now',{configurable:true,value:()=>t});
        try {
            __test.reset(461);
            for(let i=0;i<12;i++){t+=1000/60;__test.tick(1);}
            draw();draw();hud();
            const captured=cv.toDataURL();
            // Hold the exact rendered frame until the screenshot completes.
            // No pixels/effects are masked; the original draw and HUD ran above.
            const render=draw,update=hud;
            draw=()=>{};hud=()=>{};
            window.__qaReleaseFrame=()=>{draw=render;hud=update;delete window.__qaReleaseFrame};
            return captured;
        } finally {
            if(original)Object.defineProperty(performance,'now',original);
            else delete performance.now;
        }
    }""")

def combat(page, ctx, size):
    base = ctx.new_page()
    errors = []
    base.on('pageerror', lambda e: errors.append(str(e)))
    try:
        ready(base, 'baseline.html')
        actual = deterministic_combat(page)
        expected = deterministic_combat(base)
        for label, data in [('canvas-candidate',actual),('canvas-baseline',expected)]:
            (folder/f'{label}-{size[0]}.png').write_bytes(base64.b64decode(data.split(',',1)[1]))
        shot(page, f'combat-{size[0]}')
        shot(base, f'combat-baseline-{size[0]}')
        # Independently compare full viewport pixels, not PNG file encoding.
        with Image.open(folder/f'combat-{size[0]}.png') as current, Image.open(folder/f'combat-baseline-{size[0]}.png') as previous:
            diff = ImageChops.difference(current.convert('RGB'), previous.convert('RGB'))
            bbox = diff.getbbox()
            pixels = sum(1 for p in diff.getdata() if p != (0,0,0))
            diff.save(folder/f'combat-diff-{size[0]}.png')
            (folder/f'combat-diff-{size[0]}.json').write_text(json.dumps({'pixels':pixels,'bbox':bbox,'canvas_identical':actual==expected},indent=2),encoding='utf-8')
        assert actual == expected, 'Deterministic combat canvas differs from 4.65'
        assert pixels == 0, f'Full combat frame differs: {pixels} pixels, bbox {bbox}'
        assert not errors, errors
    finally:
        for p in (page,base):
            if not p.is_closed():
                p.evaluate('window.__qaReleaseFrame?.()')
        base.close()

def cargo(page, ctx, size):
    page.evaluate('__test.reset(461);__test.clear();__test.pick();__test.pause()')
    page.click('#cargoAccess')
    assert page.locator('.crate467-art').count()==1
    assert page.locator('.crateRender471').count()==1
    assert page.locator('.crate465').get_attribute('data-frame471')=='0'
    assert page.locator('#cargoValue .credit466').count()==1
    assert page.locator('.crate465').get_attribute('data-motion') == 'closed'
    closed_pose = page.locator('.crate-lid-real').get_attribute('transform')
    shot(page, f'crate-closed-{size[0]}')
    motion_hold(page,size,'crate-before')
    page.click('#cargoOpen')
    assert page.locator('.crate465.opened').count()==1
    shot(page, f'crate-open-early-{size[0]}')
    page.wait_for_function("document.querySelector('.crate465')?.dataset.motion==='open'", timeout=3000)
    assert page.locator('.crate-lid-real').get_attribute('transform') != closed_pose
    assert page.locator('.crate465').get_attribute('data-frame471')=='17'
    assert page.locator('.cargoReveal .revealRarity').is_visible()
    assert page.locator('#cargoAccept').is_visible()
    assert not page.locator('#cargoTrade466').is_visible()
    for control in ('#cargoAccept','#cargoReject','#cargoRotate','#cargoDrop'):
        box = page.locator(control).bounding_box()
        assert box and box['y'] >= 0 and box['y'] + box['height'] <= size[1] + 1, (control, box, size)
    shot(page, f'crate-open-{size[0]}')
    motion_hold(page,size,'crate-opened')
    page.click('#cargoAccept')
    motion_hold(page,size,'cargo-accepted')
    assert page.evaluate('S.cargo465.items.length') == 1
    assert page.locator('#cargoOpen').is_disabled()
    assert page.locator('.cargo467.cargo-spent').count()==1
    page.evaluate("S.cargo465.items=[{...Array.from({length:4096},(_,i)=>Cargo465.roll(465,i+1)).find(p=>p.kind467==='power'),id:'a',x:0,y:0},{...Array.from({length:4096},(_,i)=>Cargo465.roll(465,i+1)).find(p=>p.kind467==='optic'),id:'b',x:2,y:0}];openCargo()")
    motion_hold(page,size,'repack-before')
    r = page.locator('#cargoGrid').bounding_box()
    page.mouse.move(r['x']+15,r['y']+15)
    page.mouse.down()
    page.mouse.move(r['x']+r['width']/3+15,r['y']+15,steps=8)
    assert page.locator('#cargoGrid').get_attribute('data-preview') == 'valid'
    assert page.locator('[data-id="b"]').get_attribute('data-repack') == 'true'
    shot(page, f'cargo-preview-{size[0]}')
    page.mouse.up()
    assert page.locator('#cargoGrid').get_attribute('data-preview') is None
    assert page.evaluate("S.cargo465.items.find(p=>p.id==='a').x") == 2
    assert page.evaluate("S.cargo465.items.find(p=>p.id==='b').x") == 0
    shot(page, f'cargo-repack-early-{size[0]}')
    page.wait_for_function("[...document.querySelectorAll('#cargoGrid .cargoItem')].every(e=>e.getAnimations().every(a=>a.playState!=='running'&&a.playState!=='pending'))",timeout=1500)
    a = page.locator('[data-id="a"]').bounding_box()
    b = page.locator('[data-id="b"]').bounding_box()
    assert a and b and (a['x'] >= b['x'] + b['width'] - 1 or b['x'] >= a['x'] + a['width'] - 1 or a['y'] >= b['y'] + b['height'] - 1 or b['y'] >= a['y'] + a['height'] - 1), 'Loot overlaps after animation'
    shot(page, f'cargo-{size[0]}')
    motion_hold(page,size,'repack-after')
    assert page.locator('.cargoInspect .inspectCopy strong').inner_text() != 'Выбери предмет'
    assert page.locator('.cargoInspect').is_visible()
    assert page.locator('#cargoRotate').is_enabled()
    page.click('#cargoRotate')
    page.click('#cargoDrop')
    assert page.evaluate('S.cargo465.items.length') == 1
    assert page.evaluate('Cargo465.move([{id:"a",x:0,y:0,w:2,h:2}],"a",5,4)===null')

def cargo_rarity(page, ctx, size):
    page.evaluate("""() => {
        __test.reset(461);
        S.phase='exit';
        const wanted=['chip','servo','optic','rod'], items=[];
        const positions=[[0,0],[2,0],[0,2],[5,0]];
        for(let i=0;i<4;i++){
            let p;
            for(let room=1;room<=4096;room++){
                const v=Cargo465.roll(465,room);
                if(v.rarity===i && v.art===wanted[i]) {p=v;break;}
            }
            if(!p)throw new Error('Missing rarity '+i);
            items.push({...p,id:'rarity-'+i,x:positions[i][0],y:positions[i][1]});
        }
        S.cargo465={items,pending:null,opened:[S.room]};
        openCargo();
    }""")
    assert page.evaluate('new Set(S.cargo465.items.map(p=>p.rarity)).size===4')
    assert page.locator('#cargoGrid .cargoItem').count()==4
    page.wait_for_timeout(500)
    assert page.locator('#cargoGrid .loot467-art').count()==4
    assert sorted(page.locator('#cargoGrid .cargoItem').evaluate_all('(nodes)=>nodes.map(n=>n.dataset.rarity)')) == ['0','1','2','3']
    assert sorted(page.locator('#cargoGrid .cargoTier').all_text_contents()) == ['I','II','III','IV']
    assert page.locator('#cargoValue .credit466').count()==1
    assert page.locator('#cargoRotate').is_disabled()
    assert page.locator('#cargoDrop').is_disabled()
    assert page.locator('.crate465.opened').count() == 1
    assert page.evaluate("document.querySelector('.cargo467').scrollWidth <= document.querySelector('.cargo467').clientWidth + 1")
    shot(page,f'cargo-four-rarities-{size[0]}')

def finish_trade_fixture(page):
    # Controlled mechanics fixture: not evidence of a natural expedition.
    page.evaluate('__test.damageAll()')
    assert page.evaluate('S.sale466.active&&!S.sale466.done&&meta466().credits===0&&S.cargo465.items.length===1')
    # A real RAF can advance transfer between clicking Trade and entering this
    # fixture. Preserve the existing clock, assert NO additional progress outside
    # the zone, in one synchronous evaluation rather than assuming a zero clock.
    hold=page.evaluate("""()=>{S.x=12;S.y=12;keys.clear();
      const z=S.sale466.transfer470,before=z.held,wave=z.wave,credits=meta466().credits;
      const outside=!__test.transfer470().inside;
      __test.tick(60);
      return {before,after:z.held,outside,stillOutside:!__test.transfer470().inside,
        waveUnchanged:z.wave===wave,creditsUnchanged:meta466().credits===credits}
    }""")
    assert hold['outside'] and hold['stillOutside'] and hold['before']==hold['after'] and hold['waveUnchanged'] and hold['creditsUnchanged'], hold
    page.evaluate("const z=S.sale466.transfer470;S.x=z.x;S.y=z.y;S.inv=99;__test.tick(Math.ceil(z.required*30)+2)")
    assert page.evaluate('S.sale466.active&&S.sale466.transfer470.wave&&S.enemies.length>0&&meta466().credits===0')
    page.evaluate('__test.damageAll()')
    assert page.evaluate('S.sale466.active&&meta466().credits===0')
    page.evaluate("const z=S.sale466.transfer470;__test.tick(Math.ceil((z.required-z.held)*60)+3)")
    assert page.evaluate('S.sale466.done&&!S.sale466.active&&meta466().credits===3000')

def trade(page, ctx, size):
    page.evaluate("__test.reset(461);debugMeta466={credits:0,owned:[],receipts:{},equipped:'pulse'};S.phase='exit';S.cargo465={items:[{...Cargo465.roll(465,1),id:'sale-item',value:3000,x:0,y:0}],pending:null,opened:[]};trade466()")
    page.locator('#tradeGo').wait_for()
    assert page.locator('.meta-trade .encounterTag').count()==1
    assert page.locator('.meta-trade .tradeSummary').count()==1
    page.locator('.tradeArt466[data-ready="true"][data-motion468="ready"]').wait_for()
    shot(page, f'trade-{size[0]}')
    motion_hold(page,size,'trade-before')
    # Exercise the actual horizontal swipe gesture, not only the click fallback.
    box = page.locator('#tradeGo').bounding_box()
    page.mouse.move(box['x']+16,box['y']+box['height']/2)
    page.mouse.down()
    page.mouse.move(box['x']+min(100,box['width']-8),box['y']+box['height']/2,steps=12)
    page.mouse.up()
    page.locator('.tradeApproach469').wait_for(timeout=3000)
    page.wait_for_timeout(440)
    shot(page, f'trade-approach-{size[0]}')
    page.wait_for_function('S.sale466?.active && S.enemies.length===2', timeout=5000)
    shot(page, f'trade-fight-{size[0]}')
    assert page.evaluate('!cash466()&&S.sale466.active')
    page.evaluate('S.x=S.sale466.transfer470.x;S.y=S.sale466.transfer470.y;S.inv=99;__test.tick(90)')
    shot(page, f'trade-hold-{size[0]}')
    page.evaluate('S.sale466.transfer470.held=0;S.x=12;S.y=12')
    motion_hold(page,size,'trade-started')
    finish_trade_fixture(page)
    page.locator('#saleContinue').wait_for()
    assert page.evaluate('meta466().credits===3000 && S.cargo465.items.length===0 && S.sale466.done')
    assert page.evaluate('cash466()') is False
    assert page.locator('.settlementFx468').count()==1
    assert page.locator('.machineRender471').count()==1
    assert page.evaluate('S.sale466.manifest471.length===1&&S.sale466.manifest471[0].value===3000')
    assert '3000' in page.locator('.saleReceipt471 summary').inner_text()
    page.locator('.saleReceipt471 summary').click()
    assert '3000' in page.locator('.receiptLines471').inner_text()
    page.locator('.saleReceipt471 summary').click()
    shot(page, f'sale-early-{size[0]}')
    page.wait_for_function("document.querySelector('.saleAmount')?.dataset.settled==='true' && document.querySelector('.saleAmount').textContent==='+3000'", timeout=4000)
    assert page.locator('.saleAmount').inner_text()=='+3000'
    assert page.locator('.saleLedger strong').inner_text().strip()=='3000'
    shot(page, f'sale-{size[0]}')
    motion_hold(page,size,'sale-settled')
    page.click('#saleContinue')
    page.evaluate('trade466()')
    assert page.locator('#tradeGo').count() == 0

def garage(page, ctx, size):
    page.evaluate("__test.reset(461);debugMeta466={credits:3000,owned:[],receipts:{},equipped:'pulse'};garage466()")
    assert page.locator('.meta-garage [data-status="equipped"]').count()==1
    assert page.locator('.weaponModel466 svg').count()==3
    assert page.locator('.weaponModel466 .weaponRender470').count()==3
    page.wait_for_function("Array.from(document.querySelectorAll('.weaponRender470')).every(i=>i.complete&&i.naturalWidth===384)")
    assert page.locator('[data-weapon466="tesla"]').get_attribute('data-status')=='locked'
    shot(page, f'garage-before-{size[0]}')
    motion_hold(page,size,'garage-before')
    assert page.locator('[data-weapon466="tesla"]').is_disabled()
    page.evaluate("window.__garagePanel471=document.querySelector('.meta-garage')")
    page.click('[data-weapon466="rail"]')
    assert page.evaluate("meta466().credits===500 && meta466().equipped==='rail'")
    assert page.evaluate("window.__garagePanel471===document.querySelector('.meta-garage')")
    assert page.locator('.weaponFacts471').is_visible()
    motion_hold(page,size,'garage-purchased')
    page.locator('[data-weapon466="pulse"]').click()
    assert page.evaluate("meta466().equipped==='pulse'&&window.__garagePanel471===document.querySelector('.meta-garage')")
    page.locator('[data-weapon466="rail"]').click()
    assert page.evaluate('meta466().credits===500')
    assert page.locator('[data-weapon466="rail"]').get_attribute('data-status')=='equipped'
    shot(page, f'garage-{size[0]}')
    motion_hold(page,size,'garage-equipped')
    page.locator('.weaponBench467 button').click()
    # Video captures motion at 390; other sizes capture the settled state.
    page.wait_for_timeout(520 if size==(390,844) else 1300)
    shot(page,f'garage-weapon-demo-{size[0]}')
    page.locator('.weaponBench467 button').click()
    motion_hold(page,size,'garage-preview',ms=800)
    shot(page,f'garage-preview-{size[0]}')

def lab_cargo(page, ctx, size):
    page.goto(url + '/Component_Lab_4.67.html', wait_until='load', timeout=45000)
    frame = page.frame_locator('#frame')
    frame.locator('.cargo467').wait_for(timeout=30000)
    page.click('#rarity')
    frame.locator('#cargoGrid .cargoItem').nth(3).wait_for(timeout=15000)
    assert frame.locator('.loot467-art').count()==4
    page.click('#empty')
    frame.locator('#cargoOpen').wait_for()
    frame.locator('#cargoOpen').click()
    frame.locator('#cargoAccept').wait_for()
    shot(page,'cargo-lab')

def reduced_cargo(page, ctx, size):
    page.emulate_media(reduced_motion='reduce')
    page.evaluate('__test.reset(461);__test.clear();__test.pick();__test.pause()')
    page.click('#cargoAccess')
    page.click('#cargoOpen')
    assert page.locator('.crate465').get_attribute('data-motion') == 'open'
    assert page.locator('.crate465').get_attribute('data-frame471')=='17'
    assert page.locator('.cargoReveal .revealRarity').is_visible()
    assert page.evaluate("getComputedStyle(document.querySelector('.cargoReveal>svg')).animationName==='none'")
    page.click('#cargoAccept')
    assert page.evaluate('S.cargo465.items.length') == 1
    shot(page,'cargo-reduced')

def packing_stress(page, ctx, size):
    stats = page.evaluate("""() => {
        const assert=(ok,msg)=>{if(!ok)throw new Error(msg)};
        let random=467;const next=n=>{random=(Math.imul(random,1664525)+1013904223)>>>0;return random%n};
        const near=[{id:'a',x:0,y:0,w:1,h:1,value:20},{id:'b',x:4,y:3,w:1,h:1,value:90}];
        const moved=Cargo465.move(near,'a',4,3);
        assert(moved&&Math.abs(moved.find(p=>p.id==='b').x-4)+Math.abs(moved.find(p=>p.id==='b').y-3)===1,'Neighbour not moved to nearest cell');
        let success=0,rejected=0,cases=0,maxMs=0;
        const sizes=[[1,1],[2,1],[1,2],[2,2],[1,4],[4,1]];
        for(let trial=0;trial<80;trial++){
            let items=[];
            for(let i=0;i<18;i++){
                const [w,h]=sizes[next(sizes.length)],slot=Cargo465.slot(items,w,h);
                if(slot)items.push({id:'i'+i,...slot,w,h,value:i+1,rarity:i%4});
            }
            if(!items.length)continue;
            for(let attempt=0;attempt<8;attempt++){
                const p=items[next(items.length)],x=next(6),y=next(5),rotate=next(2)===1;
                const original=JSON.stringify(items),start=performance.now(),out=Cargo465.move(items,p.id,x,y,rotate);
                maxMs=Math.max(maxMs,performance.now()-start);cases++;
                assert(JSON.stringify(items)===original,'Input mutation');
                if(!out){rejected++;continue}
                success++;
                assert(out.length===items.length,'Lost item');
                assert(new Set(out.map(i=>i.id)).size===items.length,'Duplicate item');
                for(const item of out){
                    const before=items.find(i=>i.id===item.id);
                    assert(before&&before.value===item.value&&before.rarity===item.rarity,'Changed value or rarity');
                    assert(Cargo465.fits(out.filter(i=>i.id!==item.id),item.x,item.y,item.w,item.h),'Overlap or bounds');
                    assert(item.id===p.id?item.w===(rotate?p.h:p.w)&&item.h===(rotate?p.w:p.h):item.w===before.w&&item.h===before.h,'Unexpected dimensions');
                }
                const fixed=out.find(i=>i.id===p.id);
                assert(fixed.x===x&&fixed.y===y,'Dragged item not at target');
                assert(JSON.stringify(Cargo465.move(items,p.id,x,y,rotate))===JSON.stringify(out),'Non-deterministic packing');
                items=out;
            }
        }
        assert(cases===640&&success>0&&rejected>0,'Incomplete test coverage');
        return {cases,success,rejected,maxMs};
    }""")
    (folder/'packing-stress.json').write_text(json.dumps(stats,indent=2),encoding='utf-8')

def cargo_cancel(page, ctx, size):
    page.evaluate("""() => {
        __test.reset(461);S.phase='exit';
        S.cargo465={items:[{...Array.from({length:4096},(_,i)=>Cargo465.roll(465,i+1)).find(p=>p.kind467==='power'),id:'a',x:0,y:0},{...Array.from({length:4096},(_,i)=>Cargo465.roll(465,i+1)).find(p=>p.kind467==='optic'),id:'b',x:2,y:0}],pending:null,opened:[S.room]};
        openCargo();
    }""")
    before=page.evaluate('JSON.stringify(S.cargo465.items)')
    page.locator('#cargoGrid').evaluate("el=>el.addEventListener('pointerdown',e=>{window.qaPointer473=e.pointerId},{capture:true,once:true})")
    r=page.locator('#cargoGrid').bounding_box()
    page.mouse.move(r['x']+15,r['y']+15)
    page.mouse.down()
    page.mouse.move(r['x']+r['width']/3+15,r['y']+15,steps=6)
    assert page.locator('#cargoGrid').get_attribute('data-preview')=='valid'
    pointer_id=page.evaluate('window.qaPointer473')
    assert isinstance(pointer_id,int)
    page.locator('#cargoGrid').dispatch_event('pointercancel',{'pointerId':pointer_id,'isPrimary':True})
    page.mouse.up()
    assert page.evaluate('JSON.stringify(S.cargo465.items)')==before
    assert page.locator('#cargoGrid').get_attribute('data-preview') is None
    assert page.locator('#cargoGrid .held').count()==0
    assert page.locator('#cargoGrid [data-repack]').count()==0
    shot(page,'cargo-cancel')

def cargo_audio(page, ctx, size):
    stats = page.evaluate('window.__test.cargoAudio467()')
    assert len(stats)==17
    (folder/'audio').mkdir(exist_ok=True)
    for name, value in stats.items():
        pcm=base64.b64decode(value.pop('pcm16'))
        with wave.open(str(folder/'audio'/f'{name}.wav'),'wb') as out:
            out.setnchannels(1)
            out.setsampwidth(2)
            out.setframerate(value['sampleRate'])
            out.writeframes(pcm)
        assert 0.001 < value['peak'] < 0.25, (name,value)
        assert value['rms'] > 0.0001, (name,value)
        assert value['tail'] < 0.0001, (name,value)
        assert 0 < value['duration'] < 0.8, (name,value)
    assert stats['accept-0']['weighted'] != stats['accept-3']['weighted']
    assert len(set(round(v['weighted'],5) for v in stats.values()))==17
    assert all(stats[k+'-0']['duration']<.3 for k in ('latch486','hinge486','seat486'))
    assert len({round(stats[f'reveal-{t}']['duration'],3) for t in range(4)})==4
    (folder/'cargo-audio.json').write_text(json.dumps(stats,indent=2),encoding='utf-8')

def trade_gestures(page, ctx, size):
    setup="__test.reset(461);S.phase='exit';S.cargo465={items:[{...Cargo465.roll(465,1),id:'sale-item',value:3000,x:0,y:0}],pending:null,opened:[]};trade466()"
    page.evaluate(setup)
    box=page.locator('#tradeGo').bounding_box()
    x,y=box['x']+16,box['y']+box['height']/2
    page.mouse.move(x,y);page.mouse.down();page.mouse.move(x+24,y,steps=4);page.mouse.up()
    assert page.evaluate('!S.sale466')
    page.mouse.move(x,y);page.mouse.down();page.mouse.move(x+60,y,steps=6)
    page.locator('#tradeGo').dispatch_event('pointercancel',{'pointerId':1})
    page.mouse.up()
    assert page.evaluate('!S.sale466')
    page.click('#tradeGo')
    page.wait_for_function('S.sale466?.active', timeout=5000)
    assert page.evaluate('S.sale466.active')

def trade_touch_tap(page, ctx, size):
    page.evaluate("__test.reset(461);S.phase='exit';S.cargo465={items:[{...Cargo465.roll(465,1),id:'sale-item',value:3000,x:0,y:0}],pending:null,opened:[]};trade466();window.__touchSeen=false;document.querySelector('#tradeGo').addEventListener('pointerdown',e=>{window.__touchSeen=e.pointerType==='touch'})")
    box=page.locator('#tradeGo').bounding_box()
    page.touchscreen.tap(box['x']+box['width']/2,box['y']+box['height']/2)
    page.wait_for_function('S.sale466?.active',timeout=5000)
    assert page.evaluate('window.__touchSeen&&S.sale466.active')

def catalog_identity(page, ctx, size):
    result=page.evaluate("""() => {
        const types=new Map();
        for(let i=1;i<=4096;i++){const p=Cargo465.roll(465,i);types.set(p.kind467,p)}
        const expected=['microchip','power','drive','bearing','optic','rod'];
        if(expected.some(k=>!types.has(k)))throw Error('Missing catalog type');
        for(const [kind,p] of types){
            const legacy={...p};delete legacy.kind467;
            if(__test.cargoKind467(legacy)!==kind)throw Error('Legacy identity');
            const repricedLegacy={...legacy,value:legacy.value+987};
            if(__test.cargoKind467(repricedLegacy)!==kind)throw Error('Legacy repricing changed identity');
            const changed={...p,name:'Translated',value:p.value+987,w:p.h,h:p.w};
            if(__test.cargoKind467(changed)!==kind)throw Error('Rotation/locale changed identity');
        }
        __test.reset(461);S.phase='exit';
        const items=[];for(const k of ['rod','optic','power','drive','bearing','microchip']){const p=types.get(k),slot=Cargo465.slot(items,p.w,p.h);if(!slot)throw Error('Missing space in catalog presentation');items.push({...p,...slot,id:p.kind467})}
        S.cargo465={items,pending:null,opened:[S.room]};openCargo();
        return Array.from(types.keys());
    }""")
    assert len(result)==6
    assert page.locator('#cargoGrid [data-kind]').count()==6
    assert page.locator('#cargoGrid [data-render471]').count()==6
    assert len(set(page.locator('#cargoGrid [data-render471]').evaluate_all('(nodes)=>nodes.map(n=>n.dataset.render471)')))==6
    shot(page,'cargo-catalog-all')
    page.locator('[data-kind="power"]').click()
    assert page.locator('.cargoInspect').is_visible()


def pickup_fragmentation(page, ctx, size):
    page.evaluate("""() => {
        const types=new Map();
        for(let i=1;i<=4096;i++){const p=Cargo465.roll(465,i);types.set(p.kind467,p)}
        const items=[];
        for(const k of ['microchip','bearing','optic','power','drive']){
            const p=types.get(k),slot=Cargo465.slot(items,p.w,p.h);
            if(!slot)throw Error('Invalid fragmentation fixture');
            items.push({...p,...slot,id:k});
        }
        const rod={...types.get('rod'),id:'rod'};
        if(Cargo465.slot(items,rod.w,rod.h))throw Error('Expected vertical fragmentation');
        const original=JSON.stringify(items),packed=Cargo465.pickup467(items,rod);
        if(!packed||packed.length!==6||JSON.stringify(items)!==original)throw Error('Pickup mutation or lost item');
        const placed=packed.find(p=>p.id==='rod');
        if(placed.w!==4||placed.h!==1||placed.x!==0||placed.y!==2)throw Error('Expected horizontal free slot');
        for(const q of packed)if(!Cargo465.fits(packed.filter(p=>p.id!==q.id),q.x,q.y,q.w,q.h))throw Error('Invalid packing');
        __test.reset(461);S.phase='exit';S.cargo465={items,pending:rod,opened:[S.room]};openCargo();
    }""")
    motion_hold(page,size,'pickup-rotation-before')
    page.click('#cargoAccept')
    motion_hold(page,size,'pickup-rotation-after')
    assert page.evaluate("S.cargo465.pending===null && S.cargo465.items.length===6 && S.cargo465.items.find(p=>p.id==='rod').w===4")
    rod=page.locator('[data-id="rod"] .loot467-art')
    assert rod.get_attribute('data-turn472')=='1'
    _,_,rw,rh=map(float,rod.get_attribute('viewBox').split())
    assert rw>rh*2
    shot(page,'cargo-rotated-pickup')
    page.evaluate("""() => {
        const items=Array.from({length:30},(_,i)=>({id:'full-'+i,x:i%6,y:Math.floor(i/6),w:1,h:1,art:'chip',kind467:'microchip',name:'Микросхема',rarity:0,value:45}));
        const pending={...Cargo465.roll(465,1),id:'overflow'};
        S.cargo465={items,pending,opened:[S.room]};openCargo();
    }""")
    page.click('#cargoAccept')
    assert page.evaluate("S.cargo465.pending.id==='overflow' && S.cargo465.items.length===30 && new Set(S.cargo465.items.map(p=>p.id)).size===30")
    assert 'Нет места' in page.locator('#cargoStatus').inner_text()
    shot(page,'cargo-overflow-preserved')

def sale_navigation(page, ctx, size):
    setup="__test.reset(461);debugMeta466={credits:0,owned:[],receipts:{},equipped:'pulse'};S.phase='exit';S.cargo465={items:[{...Cargo465.roll(465,1),id:'sale-item',value:3000,x:0,y:0}],pending:null,opened:[]};trade466()"
    for reduced in (True,False):
        page.emulate_media(reduced_motion='reduce' if reduced else 'no-preference')
        page.evaluate(setup)
        page.click('#tradeGo')
        page.wait_for_function('S.sale466?.active', timeout=5000)
        finish_trade_fixture(page)
        page.locator('#saleContinue').wait_for()
        assert page.evaluate('meta466().credits===3000 && S.sale466.done && !cash466()')
        if reduced:
            assert page.locator('.saleAmount').inner_text()=='+3000'
            assert page.locator('.saleAmount').get_attribute('data-settled')=='true'
        page.click('#saleContinue')
        assert page.evaluate('meta466().credits===3000 && !cash466()')
        page.evaluate('garage466()')
        assert '3000' in page.locator('.meta-garage header strong').inner_text()


def pickup_rearrange(page, ctx, size):
    page.evaluate("""() => {
        const assert=(ok,msg)=>{if(!ok)throw Error(msg)};
        const items=Array.from({length:6},(_,i)=>({id:'i'+i,x:1+2*(i%3),y:i<3?1:3,w:1,h:1,art:'chip',kind467:'microchip',name:'Микросхема',rarity:0,value:45+i}));
        const pending={...Cargo465.roll(465,1),id:'large',w:2,h:2,art:'optic',kind467:'optic',name:'Оптический блок',rarity:2,value:620};
        assert(!Cargo465.slot(items,2,2),'Fixture not fragmented');
        let oracle=false;for(const q of items)for(const [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]]){
            const rest=items.filter(i=>i.id!==q.id),x=q.x+dx,y=q.y+dy;
            if(Cargo465.fits(rest,x,y,q.w,q.h)&&Cargo465.slot([...rest,{...q,x,y}],2,2))oracle=true;
        }
        assert(oracle,'No one-step oracle solution');
        const before=JSON.stringify(items),plan=Cargo465.pickup467(items,pending);
        assert(plan&&plan.length===7&&Cargo465.pickupStats467.mode==='repacked','No rearrangement');
        const cost=plan.filter(q=>q.id!==pending.id).reduce((n,q)=>{const prev=items.find(i=>i.id===q.id);return n+Math.abs(q.x-prev.x)+Math.abs(q.y-prev.y)},0);
        assert(cost===1&&JSON.stringify(items)===before,'Nonminimal or mutated');
        assert(plan.every(q=>Cargo465.fits(plan.filter(i=>i.id!==q.id),q.x,q.y,q.w,q.h)),'Overlap');
        assert(Cargo465.pickup467(plan,pending)===null,'Duplicate accepted');
        __test.reset(461);S.phase='exit';S.cargo465={items,pending,opened:[S.room]};openCargo();
    }""")
    assert 'Сдвиг предметов: 1' in page.locator('.pickupHint467').inner_text()
    assert page.locator('.pickupMoveGhost468').count() >= 1
    shot(page,f'pickup-plan-{size[0]}')
    motion_hold(page,size,'pickup-rearrange-before')
    page.click('#cargoAccept')
    assert page.evaluate('S.cargo465.items.length===7 && S.cargo465.pending===null && S.cargo465.items.reduce((a,b)=>a+b.value,0)===905')
    page.wait_for_function('window.__osMotion468.lastMoves>=1',timeout=2000)
    shot(page,f'pickup-rearrange-early-{size[0]}')
    motion_hold(page,size,'pickup-rearrange-after')
    shot(page,f'pickup-rearrange-{size[0]}')

def pickup_budget(page, ctx, size):
    stats=page.evaluate("""() => {
        let seed=217;const rnd=n=>{seed=(Math.imul(seed,1664525)+1013904223)>>>0;return (seed>>>8)%n};
        const sizes=[[1,1],[2,1],[1,2],[2,2],[1,4],[4,1]],times=[],probes=[],modes={};
        for(let t=0;t<100;t++){
            let items=[];for(let i=0;i<22;i++){let [w,h]=sizes[rnd(sizes.length)],spots=[];for(let y=0;y<5;y++)for(let x=0;x<6;x++)if(Cargo465.fits(items,x,y,w,h))spots.push({x,y});if(spots.length)items.push({id:'i'+i,w,h,...spots[rnd(spots.length)],value:i+1,rarity:i%4});}
            if(t%2===0)items=items.filter((q,i)=>i%4!==0);
            let [w,h]=sizes[rnd(sizes.length)],p={id:'new'+t,w,h,value:100,rarity:2},before=JSON.stringify(items),out=Cargo465.pickup467(items,p),s=Cargo465.pickupStats467;
            times.push(s.ms);probes.push(s.probes);modes[s.mode]=(modes[s.mode]||0)+1;
            if(s.probes>__test.pickupBudget467||JSON.stringify(items)!==before)throw Error('Budget or mutation');
            if(out){if(out.length!==items.length+1||new Set(out.map(q=>q.id)).size!==out.length||out.some(q=>!Cargo465.fits(out.filter(i=>i.id!==q.id),q.x,q.y,q.w,q.h)))throw Error('Invalid packing');for(const q of items){const v=out.find(i=>i.id===q.id);if(!v||v.value!==q.value||v.rarity!==q.rarity||v.w!==q.w||v.h!==q.h)throw Error('Changed item');}}
        }
        times.sort((a,b)=>a-b);return {cases:100,p50:times[49],p95:times[94],max:times[99],maxProbes:Math.max(...probes),modes};
    }""")
    (folder/'pickup-budget.json').write_text(json.dumps(stats,indent=2),encoding='utf-8')
    assert stats['cases']==100

def pickup_overflow_retry(page, ctx, size):
    page.evaluate("""() => {
        __test.reset(461);S.phase='exit';
        const items=Array.from({length:30},(_,i)=>({id:'full-'+i,x:i%6,y:Math.floor(i/6),w:1,h:1,art:'chip',kind467:'microchip',name:'Микросхема',rarity:0,value:45}));
        S.cargo465={items,pending:{...Cargo465.roll(465,1),id:'retry',w:1,h:1},opened:[S.room]};__test.debugOff();save();openCargo();
    }""")
    for selector in ('#cargoAccept','#cargoReject','#cargoRotate','#cargoDrop'):
        box=page.locator(selector).bounding_box()
        assert box and box['y']>=0 and box['y']+box['height']<=size[1]+1, (selector,box,size)
    page.click('#cargoAccept')
    assert page.evaluate('S.cargo465.pending.id==="retry" && S.cargo465.items.length===30')
    shot(page,f'overflow-full-{size[0]}')
    page.reload(wait_until='load')
    # Match the ordinary ready() asset preconditions after a hard reload.
    page.wait_for_function('window.__test && dnaGrounds.every(i=>i.complete&&i.naturalWidth)&&Object.values(renderedActors).every(i=>i.complete&&i.naturalWidth)',timeout=30000)
    page.evaluate('document.fonts.ready')
    page.evaluate('restore();openCargo()')
    assert page.evaluate('!debug && S.cargo465.pending.id==="retry" && S.cargo465.items.length===30')
    item=page.locator('[data-id="full-0"]')
    item.wait_for()
    geometry=item.evaluate("""e=>{const r=e.getBoundingClientRect(),h=document.elementFromPoint(r.x+r.width/2,r.y+r.height/2);
      return {box:[r.x,r.y,r.width,r.height],hit:h?.tagName,hitOwn:!!h&&(h===e||e.contains(h)),items:document.querySelectorAll('#cargoGrid .cargoItem').length,
      ready:document.readyState,visible:document.visibilityState,phase:S.phase,pending:S.cargo465.pending.id}}""")
    (folder/f'overflow-reload-{size[0]}.json').write_text(json.dumps(geometry,indent=2),encoding='utf-8')
    assert geometry['items']==30 and geometry['hitOwn'], geometry
    item.click()
    assert item.evaluate("e=>e.classList.contains('chosen')"), 'Real input did not select the restored item'
    page.click('#cargoDrop')
    page.click('#cargoAccept')
    assert page.evaluate('S.cargo465.items.length===30 && S.cargo465.pending===null')
    shot(page,f'overflow-retry-{size[0]}')

def sale_persistence(page, ctx, size):
    # Normal reload: the sale is already committed and must stay done/inactive.
    page.evaluate("""() => {
        __test.reset(46801);S.phase='exit';S.cargo465={items:[{...Cargo465.roll(465,1),id:'qa-normal-sale',value:3000,x:0,y:0}],pending:null,opened:[]};
        S.sale466={id:'qa-normal-sale',amount:3000,active:true,done:false};__test.debugOff();
        localStorage.setItem('overstack.meta466',JSON.stringify({credits:0,owned:[],receipts:{},equipped:'pulse'}));save();
        if(!cash466()||meta466().credits!==3000||S.cargo465.items.length!==0||!S.sale466.done||S.sale466.active)throw Error('Normal sale commit failed');
        save(); // Persist the completed in-memory sale state before ordinary reload.
    }""")
    page.reload(wait_until='load');page.wait_for_function('window.__test')
    assert page.evaluate("""() => {const run=read(STORE),meta=read('overstack.meta466');return meta.credits===3000&&meta.receipts['qa-normal-sale']===3000&&run.state.sale466.done===true&&run.state.sale466.active===false&&run.state.cargo465.items.length===0&&run.state.sale466.manifest471[0].value===3000}""")
    page.evaluate('restore()')
    assert page.evaluate('meta466().credits===3000&&S.sale466.done&&!S.sale466.active&&S.cargo465.items.length===0&&!cash466()')

    # Interrupted commit: metadata receipt exists but persisted expedition still has active sale + cargo.
    page.evaluate("""() => {
        __test.reset(46802);S.phase='exit';S.cargo465={items:[{...Cargo465.roll(465,1),id:'qa-crash-sale',value:3000,x:0,y:0}],pending:null,opened:[]};
        S.sale466={id:'qa-crash-sale',amount:3000,active:true,done:false};__test.debugOff();save();
        localStorage.setItem('overstack.meta466',JSON.stringify({credits:3000,owned:[],receipts:{'qa-crash-sale':3000},equipped:'pulse'}));
        const stale=read(STORE).state;if(!stale.sale466.active||stale.sale466.done||stale.cargo465.items.length!==1)throw Error('Crash-window fixture not stale');
    }""")
    page.reload(wait_until='load');page.wait_for_function('window.__test');page.evaluate('restore()')
    assert page.evaluate('cash466()===true&&cash466()===false&&meta466().credits===3000&&S.sale466.done&&!S.sale466.active&&S.cargo465.items.length===0')
    assert page.evaluate('S.sale466.manifest471.length===1&&S.sale466.manifest471[0].value===3000')
    page.evaluate('save()');page.reload(wait_until='load');page.wait_for_function('window.__test');page.evaluate('restore()')
    assert page.evaluate('meta466().credits===3000&&S.sale466.done&&!S.sale466.active&&!cash466()')

    # A failed metadata write or a mismatched receipt cannot consume the cargo.
    page.evaluate("""() => {
        __test.reset(46803);S.phase='exit';S.cargo465={items:[{...Cargo465.roll(465,1),id:'qa-write-failure',value:3000,x:0,y:0}],pending:null,opened:[]};
        S.sale466={id:'qa-write-failure',amount:3000,active:true,done:false};__test.debugOff();localStorage.setItem('overstack.meta466',JSON.stringify({credits:0,owned:[],receipts:{},equipped:'pulse'}));save();
        const original=Storage.prototype.setItem;Storage.prototype.setItem=function(k,v){if(k==='overstack.meta466')throw new DOMException('Quota test','QuotaExceededError');return original.call(this,k,v)};
        const result=cash466();Storage.prototype.setItem=original;
        if(result||S.cargo465.items.length!==1||!S.sale466.active||S.sale466.done||meta466().credits!==0)throw Error('Write failure consumed sale');
        S.sale466.id='qa-invalid-receipt';localStorage.setItem('overstack.meta466',JSON.stringify({credits:0,owned:[],receipts:{'qa-invalid-receipt':2500},equipped:'pulse'}));
        if(cash466()||S.cargo465.items.length!==1||!S.sale466.active)throw Error('Mismatched receipt consumed sale');
        localStorage.setItem('overstack.meta466',JSON.stringify({credits:0,owned:[],receipts:{},equipped:'pulse'}));
    }""")
    assert page.evaluate('cash466()===true&&meta466().credits===3000&&S.cargo465.items.length===0&&S.sale466.done')
    page.evaluate('save()')
    page.evaluate('garage466()');page.click('[data-weapon466="rail"]');page.reload(wait_until='load');page.wait_for_function('window.__test')
    assert page.evaluate('meta466().credits===500&&meta466().equipped==="rail"')
    page.evaluate('restore();S.cargo465={items:[{...Cargo465.roll(465,1),id:"unsold",x:0,y:0}],pending:null,opened:[]};end(false)')
    assert page.evaluate('read(STORE)===null&&meta466().credits===500')
    shot(page,'persistence-defeat')

def trade_scaling(page, ctx, size):
    result=page.evaluate("""() => {__test.reset(46810);S.phase='exit';S.room=1;S.bag={};const early=__test.tradeThreat468();S.room=16;const late=__test.tradeThreat468();S.bag={focus:20,surge:20,lance:20,rocket:20,storm:20,needle:20,shell:20,damper:20,reflect:20,medic:20,patch:20};const powered=__test.tradeThreat468();S.cargo465={items:[{...Cargo465.roll(465,1),id:'low-value',value:1,x:0,y:0}],pending:null,opened:[]};const lowCargo=__test.tradeThreat468();S.cargo465.items[0].value=999999;const highCargo=__test.tradeThreat468();return {early,late,powered,lowCargo,highCargo}}""")
    assert result['late']['count']>result['early']['count'] and result['late']['hpScale']>result['early']['hpScale']
    assert result['powered']['power']>result['late']['power'] and result['lowCargo']['power']==result['highCargo']['power']
    page.evaluate("""() => {S.phase='exit';S.room=16;S.cargo465={items:[{...Cargo465.roll(465,1),id:'trade-scale',value:3000,x:0,y:0}],pending:null,opened:[]};trade466()}""")
    page.click('#tradeGo');page.wait_for_function('S.sale466?.active',timeout=5000)
    assert page.evaluate("S.encounter.id==='trade466'&&S.enemies.length===S.encounter.total&&S.encounter.total===5")
    shot(page,'trade-scaled-late-sector')

def trade_vfx_capture(page, ctx, size):
    page.evaluate("""() => {__test.reset(46811);__test.debugOff();S.phase='exit';S.room=12;S.cargo465={items:[{...Cargo465.roll(465,1),id:'vfx-trade',value:3000,x:0,y:0}],pending:null,opened:[]};trade466()}""")
    page.locator('.tradeMotion468').wait_for();shot(page,'trade-preview-animation');page.click('#tradeGo')
    page.wait_for_function('S.sale466?.active',timeout=5000)
    assert page.evaluate("S.encounter.id==='trade466'&&S.enemies.length>=4")
    page.keyboard.down('d');page.wait_for_timeout(700);page.keyboard.up('d');page.keyboard.down('s');page.wait_for_timeout(650);page.keyboard.up('s');page.keyboard.press('Space');page.wait_for_timeout(2800)
    shot(page,'trade-combat-lighting');assert page.evaluate("S.time>0&&S.encounter.id==='trade466'")

def natural_combat_capture(page, ctx, size):
    page.evaluate('__test.reset(46812);__test.debugOff()')
    page.keyboard.down('d');page.wait_for_timeout(850);page.keyboard.up('d');page.keyboard.down('s');page.wait_for_timeout(700);page.keyboard.up('s');page.keyboard.down('a');page.wait_for_timeout(650);page.keyboard.up('a');page.keyboard.press('Space');page.wait_for_timeout(5200)
    state=page.evaluate('__test.state()');assert state['time']>=4.5 or state['phase']=='dead'
    shot(page,'natural-combat-seeded')

def audio_live(page, ctx, size):
    page.click('#settings');page.locator('#frontSound').wait_for();
    if not page.evaluate('sound'): page.click('#frontSound')
    assert page.evaluate('sound===true');page.locator('.sound-mix468').wait_for()
    page.locator('[data-mix468="combat"]').fill('76');page.locator('[data-mix468="music"]').fill('18');page.locator('[data-mix468="ambience"]').fill('14');page.locator('[data-mix468="combat"]').dispatch_event('change')
    assert page.evaluate("profile().audioMix468.combat===76&&profile().audioMix468.music===18")
    support=page.evaluate('__test.startAudioCapture468()')
    before=page.evaluate('__test.audioState468().played')
    page.locator('#audioDemo470').click()
    samples=[]
    for _ in range(55):
        page.wait_for_timeout(100)
        samples.append(page.evaluate('__test.audioSample470()'))
    data=page.evaluate('__test.stopAudioCapture468()') if support.get('supported') else {'supported':False}
    (folder/'audio').mkdir(exist_ok=True)
    if data.get('supported'):
        ext='webm' if 'webm' in data['mime'] else 'ogg' if 'ogg' in data['mime'] else 'm4a'
        (folder/'audio'/('live-browser-demo.'+ext)).write_bytes(base64.b64decode(data['base64']))
    state=page.evaluate('__test.audioState468()')
    peak=max(v['peak'] for v in samples);rms=max(v['rms'] for v in samples)
    report={'mime':data.get('mime'),'bytes':data.get('bytes',0),'mix':state,'supported':data.get('supported',False),'peak':peak,'rms':rms,'played_delta':state['played']-before}
    (folder/'audio'/'live-browser-demo.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
    assert state['context']=='running',report
    assert state['played']-before>=6,report
    assert peak>.02 and rms>.002,report


def performance_probe(page, ctx, size):
    page.evaluate('__test.reset(46813);__test.debugOff();__test.startPerf468()');page.keyboard.down('d');page.wait_for_timeout(1100);page.keyboard.up('d')
    stress=page.evaluate("""() => {const shapes=[[1,1],[2,1],[1,2],[2,2],[1,4],[4,1]],times=[];let seed=46813;const rnd=n=>{seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed%n};for(let trial=0;trial<80;trial++){const items=[];for(let i=0;i<22;i++){const [w,h]=shapes[rnd(shapes.length)],slots=[];for(let y=0;y<5;y++)for(let x=0;x<6;x++)if(Cargo465.fits(items,x,y,w,h))slots.push({x,y});if(slots.length)items.push({id:'p'+trial+'-'+i,w,h,...slots[rnd(slots.length)],value:i+1})}const p={id:'stress-'+trial,w:2,h:2,value:900},start=performance.now(),out=Cargo465.pickup467(items,p);times.push(performance.now()-start);if(out&&out.some(q=>!Cargo465.fits(out.filter(v=>v.id!==q.id),q.x,q.y,q.w,q.h)))throw Error('packing overlap')}times.sort((a,b)=>a-b);return {cases:times.length,p95:+times[Math.floor(times.length*.95)].toFixed(2),max:+Math.max(...times).toFixed(2)}}""")
    page.wait_for_timeout(1800);perf=page.evaluate('__test.stopPerf468()');(folder/'performance').mkdir(exist_ok=True)
    (folder/'performance'/'ci-desktop-probe.json').write_text(json.dumps({'environment':'GitHub Actions desktop browser; not physical phone','frames':perf,'packing':stress},indent=2),encoding='utf-8')
    assert perf['frames']>30 and stress['cases']==80

def trade_transfer_restore(page, ctx, size):
    page.emulate_media(reduced_motion='reduce')
    page.evaluate("""() => {__test.reset(47001);__test.debugOff();S.phase='exit';S.cargo465={items:[{...Cargo465.roll(465,1),id:'recovery-cargo',value:3000,x:0,y:0}],pending:null,opened:[]};trade466()}""")
    page.click('#tradeGo')
    page.wait_for_function('S.sale466?.active',timeout=5000)
    page.evaluate("S.x=S.sale466.transfer470.x;S.y=S.sale466.transfer470.y;__test.tick(90);save();pause()")
    before=page.evaluate('S.sale466.transfer470.held')
    assert 0<before<6
    page.reload(wait_until='load');page.wait_for_function('window.__test');page.evaluate('restore()')
    assert page.evaluate('S.sale466.active&&!S.sale466.done&&S.cargo465.items.length===1&&meta466().credits===0')
    assert abs(page.evaluate('S.sale466.transfer470.held')-before)<0.15
    shot(page,'trade-transfer-restored')

def evacuation_471(page, ctx, size):
    for reduced in (True,False):
        page.emulate_media(reduced_motion='reduce' if reduced else 'no-preference')
        page.evaluate("__test.reset(471);debugMeta466={credits:700,owned:[],receipts:{},equipped:'pulse'};S.cargo465={items:[{...Cargo465.roll(465,1),id:'evac-salvage',x:0,y:0,value:3000}],pending:null,opened:[]};__test.evac471()")
        assert page.locator('.evacVisual471 img').is_visible()
        assert '3000' in page.locator('.evacLoss471').inner_text()
        shot(page,f'evac-ready-{size[0]}-{reduced}')
        page.click('#evac')
        if not reduced:
            page.wait_for_timeout(400)
            assert page.evaluate("S.phase==='evac'")
            shot(page,f'evac-launch-{size[0]}')
        page.locator('.debrief-scene.success-run').wait_for(timeout=5000)
        assert page.evaluate("S.phase==='dead'&&meta466().credits===700")
        shot(page,f'evac-result-{size[0]}-{reduced}')

def weapon_vfx_472(page, ctx, size):
    for weapon in ('rail','tesla'):
        page.evaluate("""weapon=>{__test.reset(472);S.weapon466=weapon;S.enemies=[];if(S.encounter)S.encounter.reserve=[];__test.spawn('ram',S.x+95,S.y-20);__test.spawn('mortar',S.x+80,S.y+30);S.weaponNext466=0;__test.tick(3);draw()}""",weapon)
        stats=page.evaluate('__test.vfx472()')
        assert stats['emitted']>=1 and 0<stats['live']<=stats['limit']
        shot(page,'weapon-vfx-'+weapon)
        page.evaluate('__test.tick(90);draw()')
        assert page.evaluate('__test.vfx472().live<=48')

def expedition_policy_472(page, ctx, size):
    # Accelerated AI pilot, not a natural human session. No health grants, forced kills or teleports.
    page.emulate_media(reduced_motion='reduce')
    results=[]
    for seed_value in (47201,47202,47203):
        page.evaluate("seed=>{debugMeta466={credits:0,owned:[],receipts:{},equipped:'pulse'};__test.reset(seed)}",seed_value)
        history=[];last_room=0;cargo_opened=0
        for _ in range(220):
            state=page.evaluate("()=>({phase:S.phase,room:S.room,hp:S.hp,max:S.max,time:S.time,kills:S.kills,coins:S.coins,offered:S.offered,trade:!!S.sale466,credits:meta466().credits})")
            if state['room']!=last_room:
                history.append(state);last_room=state['room']
            if state['phase']=='dead':break
            if state['phase']=='active':
                page.evaluate("""()=>{for(let i=0;i<120&&S.phase==='active';i++){
                 if(i%12===0){let nearest=S.enemies.filter(e=>e.hp>0).sort((a,b)=>dist(a,S)-dist(b,S))[0];let dx=0,dy=0;
                 if(S.encounter?.id==='trade466'&&S.sale466?.transfer470&&!S.sale466.transfer470.complete){const z=S.sale466.transfer470;dx=z.x-S.x;dy=z.y-S.y;if(Math.hypot(dx,dy)<15)dx=dy=0}
                 else if(nearest){let x=nearest.x-S.x,y=nearest.y-S.y,l=Math.hypot(x,y)||1;let radial=l<90?-1:l>145?1:0;dx=x/l*radial-y/l*.7;dy=y/l*radial+x/l*.7;if(S.x<45)dx+=1;if(S.x>W-45)dx-=1;if(S.y<45)dy+=1;if(S.y>H-45)dy-=1}
                 keys.clear();if(dx>.18)keys.add('d');if(dx<-.18)keys.add('a');if(dy>.18)keys.add('s');if(dy<-.18)keys.add('w');
                 if(S.dash<=0&&S.bullets.some(b=>Math.hypot(b.x-S.x,b.y-S.y)<25))dash()}
                 tick(1/60)}keys.clear();hud();draw()}""")
            elif state['phase']=='reward':
                page.evaluate("""()=>{const priorities=['patch','shell','medic','core','edge','spring','orbit','blast'];const id=[...S.offered].sort((a,b)=>(priorities.indexOf(a)<0?99:priorities.indexOf(a))-(priorities.indexOf(b)<0?99:priorities.indexOf(b)))[0];take(id);openCargo(()=>{modal(false);hud()})}""")
                if page.locator('#cargoOpen').is_enabled():
                    page.click('#cargoOpen');cargo_opened+=1
                if page.locator('#cargoAccept').count():
                    page.click('#cargoAccept')
                    if page.locator('#cargoReject').count():page.click('#cargoReject')
                if state['room']>=5 and not state['trade'] and page.locator('#cargoTrade466').count() and page.locator('#cargoTrade466').is_enabled():
                    page.click('#cargoTrade466');page.click('#tradeGo');page.wait_for_function('S.phase==="active"',timeout=5000)
                else:page.click('#cargoBack');page.evaluate('next()')
            elif state['phase']=='exit':
                if page.locator('#saleContinue').count():page.click('#saleContinue')
                page.evaluate('next()')
            elif state['phase']=='shop':
                page.evaluate("heal();for(const o of S.shopItems)buy(o.id);__test.exitShop()")
            elif state['phase']=='evac':
                page.click('#evac');break
            else:break
        state=page.evaluate("__test.state()")
        outcome='evacuated' if page.locator('.debrief-scene.success-run').count() else 'defeated' if state['phase']=='dead' else 'budget_or_unhandled'
        results.append({'seed':seed_value,'outcome':outcome,'room':state['room'],'time':state['time'],'hp':state['hp'],'kills':state['kills'],'cargo_opened':cargo_opened,'credits':page.evaluate('meta466().credits'),'route':history})
        shot(page,'expedition-policy-'+str(seed_value))
    (folder/'expedition-policy.json').write_text(json.dumps({'method':'accelerated actual rules; synthetic policy; not human/device evidence','attempts':results},indent=2),encoding='utf-8')
    assert all(v['time']>0 and v['room']>=1 for v in results)

def cargo_stability_473(page, ctx, size):
    page.emulate_media(reduced_motion='reduce')
    page.evaluate("""()=>{__test.reset(47301);S.phase='exit';S.cargo465={items:[{...Cargo465.roll(465,1),id:'stable-a',w:1,h:1,x:0,y:0,value:45},{...Cargo465.roll(465,1),id:'stable-b',w:1,h:1,x:2,y:0,value:80}],pending:{...Cargo465.roll(465,1),id:'new-item',w:1,h:1,value:90},opened:[S.room]};__test.debugOff();save();openCargo();window.stableNode473=document.querySelector('[data-id="stable-a"]')}""")
    before=page.evaluate('JSON.stringify(S.cargo465)')
    grid=page.locator('#cargoGrid').bounding_box()
    x,y=grid['x']+grid['width']/12,grid['y']+grid['height']/10
    page.locator('#cargoGrid').evaluate("el=>el.addEventListener('pointerdown',e=>{window.qaPointer473=e.pointerId},{capture:true,once:true})")
    page.mouse.move(x,y);page.mouse.down()
    pointer_id=page.evaluate('window.qaPointer473')
    assert isinstance(pointer_id,int)
    assert page.evaluate('window.stableNode473===document.querySelector("[data-id=stable-a]")')
    page.locator('#cargoGrid').dispatch_event('pointerup',{'pointerId':pointer_id+100,'pointerType':'touch','isPrimary':False})
    assert page.locator('.cargoItem.held').count()==1
    page.mouse.move(x+grid['width']/3,y,steps=12)
    page.locator('#cargoGrid').dispatch_event('pointercancel',{'pointerId':pointer_id,'isPrimary':True})
    page.mouse.up()
    assert page.evaluate('JSON.stringify(S.cargo465)')==before
    assert page.locator('.held').count()==0
    page.evaluate("""()=>{window.originalSet473=Storage.prototype.setItem;Storage.prototype.setItem=function(k,v){if(k===STORE)throw new DOMException('QA quota','QuotaExceededError');return originalSet473.call(this,k,v)}}""")
    page.click('#cargoAccept')
    assert page.evaluate('JSON.stringify(S.cargo465)')==before
    assert 'Не удалось сохранить' in page.locator('#cargoStatus').inner_text()
    page.evaluate('()=>{Storage.prototype.setItem=window.originalSet473}')
    page.click('#cargoAccept')
    assert page.evaluate('S.cargo465.items.length===3&&!S.cargo465.pending')
    assert page.evaluate('window.stableNode473===document.querySelector("[data-id=stable-a]")')
    saved=page.evaluate('JSON.stringify(S.cargo465)')
    page.reload(wait_until='load');page.wait_for_function('window.__test');page.evaluate('restore();openCargo()')
    assert page.evaluate('JSON.stringify(S.cargo465)')==saved
    page.evaluate("const broken=read(STORE);broken.state.cargo465.items[1].x=broken.state.cargo465.items[0].x;broken.state.cargo465.items[1].y=broken.state.cargo465.items[0].y;localStorage.setItem(STORE,JSON.stringify(broken));window.__runtimeFault473=true")
    page.reload(wait_until='load');page.wait_for_function('window.__test')
    assert page.evaluate('!validSave(JSON.parse(localStorage.getItem(STORE)))')
    page.evaluate('restore();openCargo()')
    assert page.evaluate('JSON.stringify(S.cargo465)')==saved
    shot(page,'cargo-stability-'+str(size[0]))

def cargo_repeat_473(page, ctx, size):
    page.emulate_media(reduced_motion='reduce')
    page.evaluate("""()=>{__test.reset(47302);S.phase='exit';S.cargo465={items:Array.from({length:24},(_,i)=>({...Cargo465.roll(465,1),id:'repeat-'+i,w:1,h:1,x:i%6,y:Math.floor(i/6),value:45+i})),pending:null,opened:[S.room]};openCargo();window.node473=document.querySelector('[data-id="repeat-0"]')}""")
    before=page.evaluate('S.cargo465.items.reduce((n,p)=>n+p.value,0)')
    box=page.locator('#cargoGrid').bounding_box()
    x,y=box['x']+box['width']/12,box['y']+box['height']/10
    for _ in range(15):
        page.mouse.move(x,y);page.mouse.down();page.mouse.move(x+box['width']/6,y,steps=4);page.mouse.up()
        page.mouse.move(x+box['width']/6,y);page.mouse.down();page.mouse.move(x,y,steps=4);page.mouse.up()
    assert page.evaluate('S.cargo465.items.length===24&&S.cargo465.items.reduce((n,p)=>n+p.value,0)')==before
    assert page.evaluate('window.node473===document.querySelector("[data-id=repeat-0]")')
    assert page.evaluate("S.cargo465.items.every(p=>Cargo465.fits(S.cargo465.items.filter(q=>q.id!==p.id),p.x,p.y,p.w,p.h))")
    assert page.locator('.held').count()==0
    shot(page,'cargo-repeat-'+str(size[0]))

def trade_write_failure_473(page, ctx, size):
    page.emulate_media(reduced_motion='reduce')
    page.evaluate("""()=>{__test.reset(47305);S.phase='exit';S.cargo465={items:[{...Cargo465.roll(465,1),id:'retry-sale',x:0,y:0,value:3000}],pending:null,opened:[]};__test.debugOff();save();trade466();window.originalSet473=Storage.prototype.setItem;Storage.prototype.setItem=function(k,v){if(k===STORE)throw new DOMException('QA quota','QuotaExceededError');return originalSet473.call(this,k,v)}}""")
    page.click('#tradeGo')
    assert page.locator('#tradeSaveError473').is_visible()
    assert page.evaluate("S.phase==='exit'&&!S.sale466&&S.cargo465.items.length===1&&meta466().credits===0")
    page.evaluate('()=>{Storage.prototype.setItem=window.originalSet473}')
    page.click('#tradeGo')
    page.wait_for_function('S.sale466?.active')
    assert page.evaluate("JSON.parse(localStorage.getItem(STORE+'.previous473')).state.sale466.id===S.sale466.id")
    page.evaluate("""()=>{S.sale466.transfer470.complete=true;S.sale466.transfer470.held=S.sale466.transfer470.required;S.enemies=[];window.originalSet473=Storage.prototype.setItem;Storage.prototype.setItem=function(k,v){if(k===META466)throw new DOMException('QA quota','QuotaExceededError');return originalSet473.call(this,k,v)};clear()}""")
    assert page.locator('#retrySale473').is_visible()
    assert page.evaluate("S.phase==='pause'&&S.sale466.active&&S.cargo465.items.length===1&&meta466().credits===0")
    page.evaluate('()=>{Storage.prototype.setItem=window.originalSet473}')
    page.click('#retrySale473')
    assert page.evaluate("S.sale466.done&&S.cargo465.items.length===0&&meta466().credits===3000")
    shot(page,'trade-write-retry-473')
    page.evaluate("localStorage.setItem(META466,'{bad');")
    assert page.evaluate('meta466().credits===3000')

def world_loot_474(page, ctx, size):
    # Controlled post-combat fixture; genuine normal reward handler creates the crate.
    page.evaluate("__test.reset(47401);__test.clear();__test.debugOff();take(S.offered[0])")
    page.wait_for_function("__test.worldLoot474().state!==null")
    assert page.locator('.worldLoot474').is_visible()
    assert not page.locator('#cargoGrid').count()
    start=page.evaluate("({x:S.x,y:S.y,loot:__test.worldLoot474().state,rng:lootState})")
    prompt=page.locator('.worldLoot474').bounding_box()
    assert prompt['x']>=0 and prompt['x']+prompt['width']<=size[0]
    shot(page,'world-crate-discovery-'+str(size[0]))
    page.locator('.worldLoot474').click()
    page.wait_for_function('__test.worldLoot474().near&&!__test.worldLoot474().flight',timeout=5000)
    assert page.evaluate("Math.hypot(S.x-"+str(start['x'])+",S.y-"+str(start['y'])+")>10")
    assert page.evaluate('Math.hypot(S.x-S.loot474.x,S.y-S.loot474.y)>=48')
    shot(page,'world-crate-arrival-'+str(size[0]))
    page.locator('.worldLoot474').click()
    page.wait_for_function('S.cargo465.pending!==null&&S.cargo465.opened.includes(S.room)')
    assert page.evaluate('lootState')==start['rng']
    page.locator('#cargoAccept').wait_for(timeout=5000)
    shot(page,'world-crate-reveal-'+str(size[0]))
    page.locator('#cargoAccept').click()
    assert page.evaluate('S.cargo465.items.length===1&&!S.cargo465.pending')
    value=page.evaluate('JSON.stringify(S.cargo465)')
    page.click('#cargoBack')
    assert not page.locator('.worldLoot474').is_visible()
    page.reload(wait_until='load');page.wait_for_function('window.__test')
    page.evaluate('restore();openCargo()')
    assert page.evaluate('JSON.stringify(S.cargo465)')==value
    assert page.locator('#cargoOpen').is_disabled()

def multi_loot_475(page, ctx, size):
    page.emulate_media(reduced_motion='reduce')
    page.evaluate("__test.reset(47533);__test.clear();__test.debugOff();take(S.offered[0])")
    assert page.locator('.worldLoot474').is_visible()
    before=page.evaluate("({x:S.x,y:S.y,time:S.time,rng:[spawnState,combatState,lootState]})")
    page.keyboard.down('d');page.wait_for_timeout(300);page.keyboard.up('d')
    assert page.evaluate('Math.abs(S.x-'+str(before['x'])+')>5')
    assert page.evaluate('S.time')==before['time']
    if not page.evaluate('__test.worldLoot474().near'):
        page.locator('.worldLoot474').click()
        page.wait_for_function('__test.worldLoot474().near&&!__test.worldLoot474().flight')
    page.locator('.worldLoot474').click()
    page.locator('#cargoAccept').wait_for()
    assert page.locator('.lootSlot475').count()==3
    assert page.evaluate('S.loot474.contents.reduce((n,p)=>n+p.value,0)===Cargo465.roll(seed,S.room).value')
    assert page.evaluate('[spawnState,combatState,lootState]')==before['rng']
    shot(page,'multi-loot-contents')
    ids=page.evaluate('S.loot474.contents.map(p=>p.id)')
    page.click('#cargoAccept')
    assert page.evaluate('S.loot474.cursor===1&&S.cargo465.items[0].id===S.loot474.contents[0].id')
    page.click('#cargoBack')
    room=page.evaluate('S.room')
    page.evaluate('next()')
    assert page.evaluate('S.room')==room
    assert page.locator('#cargoReject').is_visible()
    page.evaluate("()=>{window.oldSet475=Storage.prototype.setItem;Storage.prototype.setItem=function(k,v){if(k===STORE)throw new DOMException('QA','QuotaExceededError');return oldSet475.call(this,k,v)}}")
    page.click('#cargoReject')
    assert page.evaluate('S.loot474.cursor===1&&S.cargo465.pending.id===S.loot474.contents[1].id')
    page.evaluate("()=>{Storage.prototype.setItem=window.oldSet475}")
    page.click('#cargoReject')
    assert page.evaluate("S.loot474.cursor===2&&S.loot474.outcomes.join(',')==='taken,left'")
    page.reload(wait_until='load');page.wait_for_function('window.__test')
    page.evaluate('restore();openCargo()')
    assert page.evaluate('S.loot474.contents.map(p=>p.id)')==ids
    assert page.evaluate('S.loot474.cursor===2&&S.cargo465.pending.id===S.loot474.contents[2].id')
    page.click('#cargoAccept')
    assert page.evaluate("S.loot474.cursor===3&&!S.cargo465.pending&&S.cargo465.items.length===2&&S.loot474.outcomes.join(',')==='taken,left,taken'")
    assert page.evaluate('validSave(read(STORE))')
    shot(page,'multi-loot-collected')

def loot_motion_475(page, ctx, size):
    page.evaluate("__test.reset(47533);__test.clear();__test.debugOff();take(S.offered[0])")
    p=page.locator('.worldLoot474')
    assert p.is_visible()
    # Canvas drag in cleared sector, not a swipe into another sector.
    box=page.locator('canvas#cv').bounding_box() if page.locator('canvas#cv').count() else page.evaluate("()=>{let r=cv.getBoundingClientRect();return {x:r.left,y:r.top,width:r.width,height:r.height}}")
    x,y=box['x']+box['width']*.5,box['y']+box['height']*.47
    start=page.evaluate('({x:S.x,y:S.y,room:S.room})')
    page.mouse.move(x,y);page.mouse.down();page.mouse.move(x-45,y,steps=6);page.wait_for_timeout(250);page.mouse.up()
    assert page.evaluate('S.room')==start['room']
    assert page.evaluate('Math.hypot(S.x-'+str(start['x'])+',S.y-'+str(start['y'])+')>5')
    assert not page.evaluate('__test.worldLoot474().manual')
    if not page.evaluate('__test.worldLoot474().near'):
        p.click();page.wait_for_function('__test.worldLoot474().near&&!__test.worldLoot474().flight')
    p.click()
    page.locator('.lootTray475').wait_for()
    page.wait_for_function("document.querySelectorAll('.lootSlot475[data-state=hidden]').length===0")
    assert page.locator('.lootSlot475').count()==3
    assert page.locator('#cargoAccept').is_enabled()
    shot(page,'multi-loot-revealed')

def world_loot_press_476(page, ctx, size):
    # Regression: the shared :active button transform must not move this
    # absolutely positioned, centre-anchored button away from a live pointer.
    page.emulate_media(reduced_motion='reduce')
    page.evaluate("__test.reset(47533);__test.clear();__test.debugOff();take(S.offered[0])")
    p=page.locator('.worldLoot474')
    p.wait_for()
    before=p.bounding_box()
    x,y=before['x']+before['width']/2,before['y']+before['height']/2
    assert before['x']>=0 and before['y']>=0
    assert before['x']+before['width']<=size[0] and before['y']+before['height']<=size[1]
    page.mouse.move(x,y)
    page.mouse.down()
    try:
        page.wait_for_timeout(160)
        during=p.bounding_box()
        assert abs(before['x']-during['x'])<1 and abs(before['y']-during['y'])<1
        assert page.evaluate("([x,y])=>!!document.elementFromPoint(x,y)?.closest('.worldLoot474')",[x,y])
    finally:
        page.mouse.up()
    page.wait_for_function("__test.worldLoot474().near||!!S.cargo465.pending")
    if not page.evaluate('!!S.cargo465.pending'):
        p.click()
    page.locator('#cargoAccept').wait_for()
    assert page.evaluate('S.loot474.contents.length===3&&S.loot474.cursor===0&&validSave(read(STORE))')
    shot(page,'world-crate-press-'+str(size[0]))

def world_loot_touch_476(page, ctx, size):
    page.emulate_media(reduced_motion='reduce')
    page.evaluate("__test.reset(47533);__test.clear();__test.debugOff();take(S.offered[0])")
    p=page.locator('.worldLoot474')
    if not page.evaluate('__test.worldLoot474().near'):
        p.tap()
        page.wait_for_function('__test.worldLoot474().near')
    p.tap()
    page.locator('#cargoAccept').wait_for()
    assert page.evaluate('S.loot474.cursor===0&&S.loot474.contents.length===3')
    page.locator('#cargoAccept').tap()
    assert page.evaluate('S.loot474.cursor===1&&S.cargo465.items.length===1&&validSave(read(STORE))')

def loot_skip_476(page, ctx, size):
    page.evaluate("__test.reset(47533);__test.clear();__test.debugOff();take(S.offered[0])")
    p=page.locator('.worldLoot474')
    if not page.evaluate('__test.worldLoot474().near'):
        p.click()
        page.wait_for_function('__test.worldLoot474().near&&!__test.worldLoot474().flight')
    # Synchronous repeated activation exercises the opening token rather than
    # relying on a wall-clock race in a loaded CI browser.
    page.evaluate("""()=>{const b=document.querySelector('.worldLoot474');b.click();
      if(!__test.worldLoot474().opening)throw Error('opening did not start');
      b.click();b.click()}""")
    page.locator('.lootTray475').wait_for()
    page.evaluate("""()=>{const b=document.querySelector('.lootSkip476');if(b&&!b.hidden)b.click()}""")
    page.wait_for_function("document.querySelectorAll('.lootSlot475[data-state=hidden]').length===0")
    assert page.locator('#cargoAccept').is_enabled()
    assert page.evaluate('S.loot474.cursor===0&&S.cargo465.opened.filter(r=>r===S.room).length===1&&validSave(read(STORE))')
    page.click('#cargoAccept')
    assert page.evaluate('S.loot474.cursor===1&&S.cargo465.items.length===1')
    shot(page,'world-crate-skip')

def manifest_layout_477(page, ctx, size):
    page.emulate_media(reduced_motion='reduce')
    page.evaluate("__test.reset(47533);__test.clear();__test.debugOff();take(S.offered[0])")
    p=page.locator('.worldLoot474')
    if not page.evaluate('__test.worldLoot474().near'):
        p.click()
        page.wait_for_function('__test.worldLoot474().near')
    p.click()
    page.locator('.lootManifest477 .lootTray475').wait_for()
    manifest=page.evaluate('S.loot474.contents')
    assert len(manifest)==3
    assert page.locator('.lootSlot475 small').all_text_contents()==[p['name'] for p in manifest]
    assert page.locator('.lootSlot475 .lootTier477').all_text_contents()==['I','II','IV']
    assert page.locator('.lootSlot475 .lootMeta477').all_text_contents()==[f"{p['w']}×{p['h']} · {p['value']} кр." for p in manifest]
    assert page.locator('.lootSlot475[data-state=current]').count()==1
    assert page.locator('.lootSlot475[data-state=waiting]').count()==2
    assert page.locator('.lootSkip476').is_hidden()
    assert page.locator('.lootOccupancy485').inner_text()=='Внутри: 3 из 3'
    model=page.locator('.lootTrayLabel475 > img')
    model.evaluate("img=>img.decode()")
    model_box=model.bounding_box()
    expected=120 if size[1]>=780 and size[0]>=365 else 80 if size[1]>=740 else 38 if size[1]<=650 else 48
    geometry=model.evaluate("""e=>({offsetWidth:e.offsetWidth,computedWidth:getComputedStyle(e).width,
      minWidth:getComputedStyle(e).minWidth,rectWidth:e.getBoundingClientRect().width,
      viewport:[innerWidth,innerHeight],devicePixelRatio,ancestors:[e.parentElement,e.closest('.cargo467'),document.querySelector('#panel')].map(p=>({width:p.getBoundingClientRect().width,transform:getComputedStyle(p).transform,zoom:getComputedStyle(p).zoom||'normal',overflow:getComputedStyle(p).overflow}))})""")
    (folder/('crate-geometry-'+str(size[0])+'.json')).write_text(json.dumps(geometry,indent=2),encoding='utf-8')
    # Exact layout width remains mandatory. Allow at most one CSS pixel of
    # subpixel/viewport rounding in the actual screen bounding box.
    assert geometry['offsetWidth']>=expected and float(geometry['computedWidth'].removesuffix('px'))>=expected, geometry
    assert model_box and model_box['width']>=expected-1, geometry
    assert page.evaluate("""()=>[...document.querySelectorAll('.lootSlot475 small,.lootMeta477,.lootSlot475')].every(e=>e.scrollWidth<=e.clientWidth+1)""")
    for selector in ['#cargoAccept','#cargoReject','.lootTray475','#cargoGrid']:
        box=page.locator(selector).bounding_box()
        assert box and box['x']>=0 and box['x']+box['width']<=size[0]+1
    shot(page,'manifest-ready-477-'+str(size[0]))
    page.click('#cargoAccept')
    assert page.locator('.lootSlot475[data-state=taken] .lootMeta477').inner_text()=='В грузе'
    assert page.locator('.lootOccupancy485').inner_text()=='Внутри: 2 из 3'
    assert page.locator('.lootSlot475[data-state=current] small').inner_text()==manifest[1]['name']
    page.click('#cargoReject')
    assert page.locator('.lootSlot475[data-state=left] .lootMeta477').inner_text()=='Оставлен'
    assert page.locator('.lootOccupancy485').inner_text()=='Внутри: 2 из 3'
    assert page.locator('.lootSlot475[data-state=current] small').inner_text()==manifest[2]['name']
    shot(page,'manifest-last-477-'+str(size[0]))
    page.click('#cargoAccept')
    assert page.evaluate('S.loot474.cursor===3&&validSave(read(STORE))')
    assert page.locator('.lootHeader477 strong').inner_text()=='Контейнер разобран'
    assert page.locator('.lootOccupancy485').inner_text()=='Внутри: 1 из 3'
    shot(page,'manifest-complete-477-'+str(size[0]))
    # Short screens can scroll, but both cargo actions must actually be reachable.
    for selector in ('#cargoRotate','#cargoDrop'):
        control=page.locator(selector)
        control.scroll_into_view_if_needed()
        box=control.bounding_box()
        assert box and box['y']>=-1 and box['y']+box['height']<=size[1]+1 and box['height']>=43, (selector,box,size)
        assert control.evaluate("""b=>{const r=b.getBoundingClientRect(),hit=document.elementFromPoint(r.x+r.width/2,r.y+r.height/2);return hit===b||b.contains(hit)}"""), selector

def manifest_transfer_478(page, ctx, size):
    # Actual normal encounter. Transfer only after the synchronous save commits.
    page.evaluate("__test.reset(47533);__test.clear();__test.debugOff();take(S.offered[0])")
    p=page.locator('.worldLoot474')
    if not page.evaluate('__test.worldLoot474().near'):
        p.click()
        page.wait_for_function('__test.worldLoot474().near&&!__test.worldLoot474().flight')
    p.click()
    page.locator('.lootTray475').wait_for()
    page.wait_for_function("document.querySelectorAll('.lootSlot475[data-state=hidden]').length===0&&!document.querySelector('#cargoAccept').disabled")
    # Force a write failure: no phantom object or progression.
    page.evaluate("""()=>{window.oldSet478=Storage.prototype.setItem;
      Storage.prototype.setItem=function(k,v){if(k===STORE)throw new DOMException('QA','QuotaExceededError');return oldSet478.call(this,k,v)};
      document.querySelector('#cargoAccept').click()}""")
    assert page.evaluate("S.loot474.cursor===0&&S.cargo465.items.length===0&&!document.querySelector('.lootTransfer478')")
    page.evaluate("()=>{Storage.prototype.setItem=window.oldSet478}")
    # Synchronous inspection avoids relying on screenshot/IPC timing.
    first=page.evaluate("""()=>{const id=S.cargo465.pending.id;document.querySelector('#cargoAccept').click();
      const ghost=document.querySelector('.lootTransfer478'),target=document.querySelector('#cargoGrid [data-transfer478]');
      return {id,ghost:ghost?.dataset.item,target:target?.dataset.id,stored:read(STORE).state.cargo465.items.some(p=>p.id===id),
       cursor:S.loot474.cursor,blocked:ghost&&getComputedStyle(ghost).pointerEvents!=='none'}}""")
    assert first['ghost']==first['target']==first['id'] and first['stored'] and first['cursor']==1 and not first['blocked']
    shot(page,'loot-transfer-478-'+str(size[0]))
    page.wait_for_function("!document.querySelector('.lootTransfer478,[data-transfer478]')")
    assert page.evaluate("S.loot474.cursor===1&&validSave(read(STORE))")
    # Interrupt after a second successful commit. Cleanup is visual only.
    second=page.evaluate("""()=>{const id=S.cargo465.pending.id;document.querySelector('#cargoAccept').click();
      const started=!!document.querySelector('.lootTransfer478');window.dispatchEvent(new Event('blur'));
      return {started,clean:!document.querySelector('.lootTransfer478,[data-transfer478]'),cursor:S.loot474.cursor,
       persisted:read(STORE).state.cargo465.items.some(p=>p.id===id)}}""")
    assert second['started'] and second['clean'] and second['cursor']==2 and second['persisted']
    # The production window blur handler intentionally opens Pause.
    # Re-enter cargo through the real pause navigation, not a test-only override.
    page.locator('#cargoAccess').wait_for()
    page.click('#cargoAccess')
    assert page.evaluate("S.loot474.cursor===2&&S.cargo465.pending.id===S.loot474.contents[2].id")
    # Reduced-motion fallback must keep transaction and UI immediate.
    page.emulate_media(reduced_motion='reduce')
    page.click('#cargoAccept')
    assert page.evaluate("S.loot474.cursor===3&&S.cargo465.items.length===3&&validSave(read(STORE))")
    assert page.locator('.lootTransfer478,[data-transfer478]').count()==0
    shot(page,'loot-transfer-complete-478-'+str(size[0]))
    page.reload(wait_until='load');page.wait_for_function('window.__test')
    page.evaluate('restore();openCargo()')
    assert page.evaluate("S.loot474.cursor===3&&S.cargo465.items.length===3&&validSave(read(STORE))")
    assert page.locator('.lootTransfer478,[data-transfer478]').count()==0

def direct_pickup_479(page, ctx, size):
    # Normal encounter and real pointer input, with preview/commit parity.
    page.emulate_media(reduced_motion='reduce')
    page.evaluate("__test.reset(47533);__test.clear();__test.debugOff();take(S.offered[0])")
    p=page.locator('.worldLoot474')
    if not page.evaluate('__test.worldLoot474().near'):
        p.click()
        page.wait_for_function('__test.worldLoot474().near')
    p.click()
    page.locator('#cargoAccept').wait_for()
    def begin():
        src=page.locator('.cargoReveal > svg').bounding_box()
        grid=page.locator('#cargoGrid').bounding_box()
        assert src and grid
        page.mouse.move(src['x']+src['width']/2,src['y']+src['height']/2)
        page.mouse.down()
        assert page.locator('.lootDrag479').count()==1
        return grid
    def move(grid,x,y):
        page.mouse.move(grid['x']+(x+.5)*grid['width']/6,grid['y']+(y+.5)*grid['height']/5,steps=5)
    # Outside-grid drop and cancellation are non-destructive.
    grid=begin()
    page.mouse.move(grid['x']+grid['width']/2,grid['y']-15,steps=5)
    assert page.locator('.cargoPreviewFeedback491').inner_text()=='За пределами отсека'
    page.mouse.up()
    assert page.locator('.cargoPreviewFeedback491,.repackRoutes491').count()==0
    assert page.evaluate("S.loot474.cursor===0&&S.cargo465.items.length===0")
    assert page.locator('.lootDrag479').count()==0
    grid=begin()
    move(grid,4,2)
    assert page.locator('#cargoGrid').get_attribute('data-preview')=='valid'
    page.evaluate("window.dispatchEvent(new Event('blur'))")
    page.mouse.up()
    assert page.evaluate("S.loot474.cursor===0&&S.cargo465.items.length===0")
    assert page.locator('.lootDrag479,[data-dragging479],[data-repack]').count()==0
    # Production blur opens Pause; re-enter through the normal control.
    page.locator('#cargoAccess').wait_for()
    page.click('#cargoAccess')
    assert page.evaluate("S.loot474.cursor===0&&S.cargo465.pending.id===S.loot474.contents[0].id")
    # Storage error must roll back both cargo and manifest.
    grid=begin()
    move(grid,4,2)
    page.evaluate("""()=>{window.oldSet479=Storage.prototype.setItem;
      Storage.prototype.setItem=function(k,v){if(k===STORE)throw new DOMException('QA','QuotaExceededError');return oldSet479.call(this,k,v)}}""")
    page.mouse.up()
    assert page.evaluate("S.loot474.cursor===0&&S.cargo465.items.length===0")
    page.evaluate("()=>{Storage.prototype.setItem=window.oldSet479}")
    grid=begin()
    move(grid,4,2)
    assert page.locator('#cargoGrid').get_attribute('data-preview')=='valid'
    shot(page,'direct-pickup-preview-479')
    page.mouse.up()
    assert page.evaluate("S.loot474.cursor===1&&S.cargo465.items.length===1&&S.cargo465.items[0].x===4&&S.cargo465.items[0].y===2&&validSave(read(STORE))")
    # Drop second item on first; preview must displace the original and commit that exact plan.
    expected=page.evaluate("planPickup479(S.cargo465.items,S.cargo465.pending,4,2)")
    assert expected
    grid=begin()
    move(grid,4,2)
    assert page.locator('#cargoGrid').get_attribute('data-preview')=='valid'
    assert page.locator('#cargoGrid [data-repack]').count()==1
    assert page.locator('.cargoPreviewFeedback491').inner_text()=='Автоупаковка · сдвиг: 1'
    route=page.locator('.repackRoutes491 path')
    assert route.count()==1
    dest=page.locator('.repackDestination481')
    assert dest.count()==1
    displaced=next(p for p in expected if p['id']!=page.evaluate('S.cargo465.pending.id'))
    assert dest.get_attribute('data-item')==displaced['id']
    assert int(dest.get_attribute('data-x'))==displaced['x']
    assert int(dest.get_attribute('data-y'))==displaced['y']
    old=next(p for p in page.evaluate("S.cargo465.items") if p['id']==displaced['id'])
    assert route.get_attribute('data-item')==displaced['id']
    assert route.get_attribute('data-from')==f"{old['x']},{old['y']}"
    assert route.get_attribute('data-to')==f"{displaced['x']},{displaced['y']}"
    assert page.locator('.repackRoutes491').evaluate("e=>getComputedStyle(e).pointerEvents==='none'")
    shot(page,'direct-pickup-repack-479')
    page.mouse.up()
    assert page.evaluate("S.cargo465.items")==expected
    assert page.evaluate("S.loot474.cursor===2&&validSave(read(STORE))")
    assert page.locator('.lootDrag479,[data-dragging479],[data-repack],.cargoPreviewFeedback491,.repackRoutes491').count()==0
    shot(page,'direct-pickup-complete-479')
    page.reload(wait_until='load');page.wait_for_function('window.__test')
    page.evaluate('restore();openCargo()')
    assert page.evaluate("S.loot474.cursor===2&&validSave(read(STORE))")
    assert page.evaluate("S.cargo465.items")==expected
    assert page.locator('.lootDrag479,[data-dragging479]').count()==0

def rotate_pending_480(page, ctx, size):
    page.emulate_media(reduced_motion='reduce')
    page.evaluate("__test.reset(47533);__test.clear();__test.debugOff();take(S.offered[0])")
    p=page.locator('.worldLoot474')
    if not page.evaluate('__test.worldLoot474().near'):
        p.click()
        page.wait_for_function('__test.worldLoot474().near')
    p.click()
    page.locator('#cargoAccept').wait_for()
    page.click('#cargoAccept')
    page.click('#cargoAccept')
    item=page.evaluate('S.cargo465.pending')
    assert item['w']!=item['h']
    before=page.evaluate('JSON.stringify(S.cargo465)')
    rotate=page.locator('#lootRotate480')
    rotate.click()
    assert rotate.get_attribute('aria-pressed')=='true'
    assert page.evaluate('JSON.stringify(S.cargo465)')==before
    assert page.locator('.cargoReveal > span > small').inner_text().startswith(f"{item['h']} × {item['w']}")
    shot(page,'pending-rotated-480')
    src=page.locator('.cargoReveal > svg').bounding_box()
    grid=page.locator('#cargoGrid').bounding_box()
    page.mouse.move(src['x']+src['width']/2,src['y']+src['height']/2)
    page.mouse.down()
    assert page.locator('.lootDrag479').get_attribute('data-turn480')=='true'
    page.keyboard.press('r')
    assert page.locator('.lootDrag479').get_attribute('data-turn480')=='false'
    page.keyboard.press('r')
    assert page.locator('.lootDrag479').get_attribute('data-turn480')=='true'
    w,h=item['h'],item['w']
    x,y=0,0
    page.mouse.move(grid['x']+(x+w/2)*grid['width']/6,grid['y']+(y+h/2)*grid['height']/5,steps=6)
    expected=page.evaluate("planPickup479(S.cargo465.items,S.cargo465.pending,0,0,true)")
    assert expected
    assert page.locator('#cargoGrid').get_attribute('data-preview')=='valid'
    assert page.evaluate("document.querySelector('#cargoGrid').style.getPropertyValue('--pw')")==str(w)
    assert page.evaluate('JSON.stringify(S.cargo465)')==before
    shot(page,'pending-rotated-preview-480')
    page.keyboard.press('Escape')
    page.mouse.up()
    assert page.locator('.lootDrag479,[data-dragging479],[data-repack]').count()==0
    assert page.evaluate('JSON.stringify(S.cargo465)')==before
    src=page.locator('.cargoReveal > svg').bounding_box()
    page.mouse.move(src['x']+src['width']/2,src['y']+src['height']/2)
    page.mouse.down()
    page.mouse.move(grid['x']+(x+w/2)*grid['width']/6,grid['y']+(y+h/2)*grid['height']/5,steps=6)
    assert page.locator('#cargoGrid').get_attribute('data-preview')=='valid'
    page.mouse.up()
    assert page.evaluate('S.cargo465.items')==expected
    assert page.evaluate('S.loot474.cursor===3&&validSave(read(STORE))')
    shot(page,'pending-rotated-committed-480')
    page.reload(wait_until='load');page.wait_for_function('window.__test')
    page.evaluate('restore();openCargo()')
    assert page.evaluate('S.cargo465.items')==expected

def valuable_discard_481(page, ctx, size):
    # Real saved full cargo with one rare and 26 common one-cell items.
    page.emulate_media(reduced_motion='reduce')
    page.evaluate("""()=>{__test.reset(461);S.phase='exit';
      const rare={...Array.from({length:4096},(_,i)=>Cargo465.roll(465,i+1)).find(p=>p.kind467==='optic'),id:'protected481',x:0,y:0};
      const items=[rare];for(let y=0;y<5;y++)for(let x=0;x<6;x++){
        if(x<rare.w&&y<rare.h)continue;
        items.push({id:'common-'+x+'-'+y,x,y,w:1,h:1,value:45,rarity:0,art:'chip',kind467:'microchip',name:'Микросхема'})
      }
      S.cargo465={items,pending:{...Cargo465.roll(465,1),id:'retry481',w:1,h:1},opened:[S.room]};__test.debugOff();if(!save())throw Error('fixture save failed');openCargo()}""")
    before=page.evaluate('JSON.stringify(S.cargo465)')
    page.locator('[data-id="protected481"]').click()
    page.click('#cargoDrop')
    assert page.locator('.discardConfirm481').is_visible()
    assert page.evaluate('JSON.stringify(S.cargo465)')==before
    shot(page,'valuable-discard-confirm-481-'+str(size[0]))
    page.click('#discardCancel481')
    assert page.locator('.discardConfirm481').is_hidden()
    assert page.evaluate('JSON.stringify(S.cargo465)')==before
    page.click('#cargoDrop')
    page.keyboard.press('Escape')
    assert page.locator('.discardConfirm481').is_hidden()
    assert page.evaluate('JSON.stringify(S.cargo465)')==before
    page.click('#cargoDrop')
    page.evaluate("""()=>{window.oldSet481=Storage.prototype.setItem;
      Storage.prototype.setItem=function(k,v){if(k===STORE)throw new DOMException('QA','QuotaExceededError');return oldSet481.call(this,k,v)}}""")
    page.click('#discardConfirm481')
    assert page.locator('.discardConfirm481').is_visible()
    assert page.evaluate('JSON.stringify(S.cargo465)')==before
    page.evaluate("()=>{Storage.prototype.setItem=window.oldSet481}")
    page.click('#discardConfirm481')
    assert page.locator('.discardConfirm481').is_hidden()
    assert page.evaluate("!S.cargo465.items.some(p=>p.id==='protected481')&&S.cargo465.pending.id==='retry481'&&validSave(read(STORE))")
    page.click('#cargoAccept')
    assert page.evaluate("S.cargo465.pending===null&&S.cargo465.items.some(p=>p.id==='retry481')&&validSave(read(STORE))")
    shot(page,'valuable-discard-retry-481-'+str(size[0]))
    page.reload(wait_until='load');page.wait_for_function('window.__test')
    page.evaluate('restore();openCargo()')
    assert page.evaluate("!S.cargo465.items.some(p=>p.id==='protected481')&&S.cargo465.items.some(p=>p.id==='retry481')&&validSave(read(STORE))")

def physical_crate_contents_482(page, ctx, size):
    page.emulate_media(reduced_motion='reduce')
    page.evaluate("__test.reset(47533);__test.clear();__test.debugOff();take(S.offered[0])")
    p=page.locator('.worldLoot474')
    if not page.evaluate('__test.worldLoot474().near'):
        p.click()
        page.wait_for_function('__test.worldLoot474().near')
    p.click()
    model=page.locator('.lootTrayLabel475 > img')
    model.wait_for()
    prefix='microchip+bearing+rod/'
    def check_load(mask):
        key=prefix+str(mask)
        assert model.get_attribute('data-load482')==key
        model.evaluate("img=>img.decode()")
        assert page.evaluate("window.crateLoad482(S.loot474).mask")==mask
        assert page.evaluate("window.crateLoad482(S.loot474)===window.crateLoad482(S.loot474)")
        return model.get_attribute('src')
    initial=check_load(7)
    shot(page,'physical-crate-full-482')
    page.click('#cargoAccept')
    second=check_load(6)
    assert second!=initial
    page.click('#cargoReject')
    assert check_load(6)==second # explicitly left remains in original recess
    page.click('#cargoAccept')
    remaining=check_load(2)
    assert remaining not in (initial,second)
    assert page.evaluate("S.loot474.outcomes.join(',')==='taken,left,taken'&&validSave(read(STORE))")
    shot(page,'physical-crate-leftover-482')
    page.reload(wait_until='load');page.wait_for_function('window.__test')
    page.evaluate('restore();openCargo()')
    assert check_load(2)==remaining
    # All valid supported variants decode, including sparse bitmasks and empty.
    assert page.evaluate("""async()=>{
      const lists=[['microchip'],['power'],['drive'],['bearing'],['optic'],['rod'],['microchip','optic'],['microchip','bearing','rod']];
      const all=[];
      for(const kinds of lists)for(let mask=0;mask<(1<<kinds.length);mask++){
        const z={contents:kinds.map(kind467=>({kind467})),outcomes:kinds.map((k,i)=>mask&(1<<i)?'left':'taken')};
        const item=window.crateLoad482(z);if(!item||item.mask!==mask)return false;
        await item.image.decode();if(item.image.naturalWidth!==176)return false;
        all.push(item.key)
      }
      return all.length===24&&new Set(all).size===24
    }""")

def loaded_hinge_483(page, ctx, size):
    # Real opening, not a mock. Inspect exact decoded sequence and runtime pose.
    page.evaluate("__test.reset(47533);__test.clear();__test.debugOff();take(S.offered[0])")
    page.evaluate("""()=>{window.qaCues486=[];const original=window.cargoCue473;
      window.cargoCue473=(kind,tier)=>{if(kind.endsWith('486')){const t=__test.worldLoot474();
        qaCues486.push({kind,frame:t.openingFrame,loaded:t.openingLoaded})}return original(kind,tier)}}""")
    p=page.locator('.worldLoot474')
    if not page.evaluate('__test.worldLoot474().near'):
        p.click()
        page.wait_for_function('__test.worldLoot474().near&&!__test.worldLoot474().flight')
    p.click()
    page.wait_for_function("""()=>{const t=__test.worldLoot474();return t.opening&&t.openingLoaded&&t.openingFrame>=4&&t.openingFrame<=14}""",timeout=3000)
    assert page.evaluate("S.loot474.cursor===0&&validSave(read(STORE))")
    shot(page,'loaded-hinge-mid-483')
    page.locator('.lootTray475').wait_for()
    page.wait_for_function("document.querySelectorAll('.lootSlot475[data-state=hidden]').length===0&&!document.querySelector('#cargoAccept').disabled")
    assert page.locator('.lootTrayLabel475 > img').get_attribute('data-load482')=='microchip+bearing+rod/7'
    page.locator('.lootTrayLabel475 > img').evaluate("img=>img.decode()")
    page.wait_for_function("""()=>[...document.querySelectorAll('.lootSlot475 svg,.cargoReveal > svg')].every(e=>e.getAnimations().every(a=>a.playState!=='running'&&a.playState!=='pending'))""")
    shot(page,'loaded-hinge-final-483')
    cues=page.evaluate('qaCues486')
    assert [c['kind'] for c in cues]==['latch486','hinge486','seat486'], cues
    assert cues[0]['frame']==0 and 4<=cues[1]['frame']<15 and 15<=cues[2]['frame']<=17, cues
    assert all(c['loaded'] for c in cues)
    # Every supported opening reuses its final occupancy sprite and contains
    # thirteen distinct authored intermediate frames. Only decode this sequence.
    assert page.evaluate("""async()=>{
      const z=S.loot474,q=window.crateOpening483(z);if(!q||!await q.ready||q.sequence.length!==18)return false;
      return q.sequence.slice(0,4).every((v,i)=>v===window.crateFrames474[i])&&
       new Set(q.sequence.slice(4,17).map(v=>v.src)).size===13&&
       q.sequence[17]===window.crateLoad482(z).image&&q.sequence[4].src!==window.crateFrames474[4].src
    }""")
    assert page.evaluate("S.loot474.cursor===0&&S.cargo465.opened.filter(r=>r===S.room).length===1")
    # Explicit skip remains valid even while decoded assets are being prepared.
    page.evaluate("qaCues486.length=0;__test.reset(47533);__test.clear();__test.debugOff();take(S.offered[0])")
    p=page.locator('.worldLoot474')
    if not page.evaluate('__test.worldLoot474().near'):
        p.click()
        page.wait_for_function('__test.worldLoot474().near&&!__test.worldLoot474().flight')
    page.evaluate("()=>{const b=document.querySelector('.worldLoot474');b.click();b.click()}")
    page.locator('.lootTray475').wait_for()
    page.wait_for_function("document.querySelectorAll('.lootSlot475[data-state=hidden]').length===0")
    assert page.evaluate("!__test.worldLoot474().opening&&S.loot474.cursor===0&&validSave(read(STORE))")
    page.wait_for_timeout(1100)
    assert page.evaluate("qaCues486.length===0"), page.evaluate('qaCues486')

def crate_scene_485(page, ctx, size):
    # Physical occupancy must be present even before slot identification.
    page.evaluate("__test.reset(47533);__test.clear();__test.debugOff();take(S.offered[0])")
    p=page.locator('.worldLoot474')
    if not page.evaluate('__test.worldLoot474().near'):
        p.click()
        page.wait_for_function('__test.worldLoot474().near&&!__test.worldLoot474().flight')
    page.evaluate("""()=>{const b=document.querySelector('.worldLoot474');b.click();b.click();
      const model=document.querySelector('.lootTrayLabel475 > img');
      if(!model||model.dataset.load482!=='microchip+bearing+rod/7')throw Error('Physical contents not continuous');
      if(!document.querySelector('#cargoAccept').disabled)throw Error('Early pickup unlocked');
      if(!document.querySelector('.lootSlot475[data-state=hidden]'))throw Error('Missing staged identification')}""")
    page.locator('.lootTrayLabel475 > img').evaluate("img=>img.decode()")
    page.locator('.lootSkip476').click()
    page.wait_for_function("!document.querySelector('#cargoAccept').disabled")
    page.wait_for_function("""()=>[...document.querySelectorAll('.lootSlot475 svg,.cargoReveal > svg')].every(e=>e.getAnimations().every(a=>a.playState!=='running'&&a.playState!=='pending'))""")
    assert page.locator('.lootOccupancy485').inner_text()=='Внутри: 3 из 3'
    shot(page,'crate-scene-settled-485')
    assert page.evaluate("S.loot474.cursor===0&&S.cargo465.items.length===0&&validSave(read(STORE))")

def loot_identification_508(page, ctx, size):
    # Test the actual encounter and sealed contents, not a mock rarity card.
    page.emulate_media(reduced_motion='no-preference')
    page.evaluate("__test.reset(47533);__test.clear();__test.debugOff();take(S.offered[0])")
    p=page.locator('.worldLoot474')
    if not page.evaluate('__test.worldLoot474().near'):
        p.click()
        page.wait_for_function('__test.worldLoot474().near&&!__test.worldLoot474().flight')
    # Opening and skip-opening in the same browser task avoids a timing
    # assumption about the world hinge, but identification remains live.
    hidden=page.evaluate("""()=>{const b=document.querySelector('.worldLoot474');b.click();b.click();
      const slots=[...document.querySelectorAll('.lootSlot475')];
      const tray=document.querySelector('.lootTray475');
      return {count:slots.length,neutral:slots.every(e=>e.dataset.state==='hidden'&&!e.dataset.tier489&&e.style.getPropertyValue('--slot-rare')==='#95a19a'&&e.getAttribute('aria-label')==='Неизвестный предмет'),
      marks:[...tray.querySelectorAll('.lootScan508 i')].map(e=>e.dataset.state),
      locked:document.querySelector('#cargoAccept').disabled,
      state:JSON.stringify(S.loot474.contents),cursor:S.loot474.cursor,
      credits:meta466().credits,rng:JSON.stringify([spawnState,combatState,lootState])}
    }""")
    assert hidden['count']==3 and hidden['neutral'] and hidden['locked'] and hidden['marks']==['scanning','unknown','unknown'],hidden
    assert hidden['cursor']==0
    # Enabling reduced motion mid-identification must complete immediately
    # without additional reveal timers or changing the saved contents.
    page.emulate_media(reduced_motion='reduce')
    page.wait_for_function("document.querySelector('.lootTray475')?.dataset.identifying508==='false'")
    assert page.locator('#cargoAccept').is_enabled()
    assert page.locator('.lootSkip476').is_hidden()
    assert page.locator('.lootSlot475 .lootTier477').all_text_contents()==['I','II','IV']
    assert page.locator('.lootScan508 i[data-state=identified]').count()==3
    assert page.locator('.cargoReveal .lootGrade508').inner_text()=='Обычный · I'
    assert page.evaluate("JSON.stringify(S.loot474.contents)")==hidden['state']
    assert page.evaluate("JSON.stringify([spawnState,combatState,lootState])")==hidden['rng']
    assert page.evaluate('meta466().credits')==hidden['credits']
    assert page.evaluate("S.loot474.cursor===0&&validSave(read(STORE))")
    # Quiet reopening, no reroll and no second identification sequence.
    page.emulate_media(reduced_motion='no-preference')
    page.evaluate('openCargo()')
    assert page.locator('.lootTray475').get_attribute('data-identifying508')=='false'
    assert page.locator('.lootSlot475[data-fresh477]').count()==0
    assert page.locator('#cargoAccept').is_enabled()
    page.click('#cargoReject')
    assert page.locator('.cargoReveal .lootGrade508').inner_text()=='Необычный · II'
    page.click('#cargoReject')
    assert page.locator('.cargoReveal .lootGrade508').inner_text()=='Легендарный · IV'
    assert page.locator('.cargoReveal .revealRarity').is_hidden()
    assert page.locator('.cargoReveal .lootGrade508').count()==1
    assert page.locator('.lootSlot475[data-tier489="3"] .lootTier477').evaluate("e=>getComputedStyle(e,':after').width")=='22px'
    for selector in ('#cargoAccept','#cargoReject','#lootRotate480'):
        control=page.locator(selector)
        control.scroll_into_view_if_needed()
        assert control.evaluate("""e=>{const r=e.getBoundingClientRect(),at=document.elementFromPoint(r.x+r.width/2,r.y+r.height/2);return r.height>=44&&r.left>=0&&r.right<=innerWidth+1&&!!at&&(at===e||e.contains(at))}"""),selector
    assert page.evaluate("""()=>[...document.querySelectorAll('.lootSlot475 small,.lootMeta477,.lootSlot475,.cargoReveal > span')].every(e=>e.scrollWidth<=e.clientWidth+1)""")
    shot(page,f'loot-legendary-class-508-{size[0]}')
    assert page.evaluate("JSON.stringify(S.loot474.contents)")==hidden['state']
    assert page.evaluate('S.loot474.cursor===2&&S.cargo465.items.length===0&&validSave(read(STORE))')
    page.click('#cargoAccept')
    assert page.evaluate('S.loot474.cursor===3&&S.cargo465.items.length===1&&validSave(read(STORE))')
    shot(page,f'loot-legendary-stowed-508-{size[0]}')


def rarity_reveal_489(page, ctx, size):
    # Four rarity signatures via actual deterministic encounters. CSS lighting
    # never changes item geometry, timing of storage commits, or control locks.
    page.emulate_media(reduced_motion='no-preference')
    def encounter(seed):
        page.evaluate(f"__test.reset({seed});__test.clear();__test.debugOff();take(S.offered[0])")
        p=page.locator('.worldLoot474')
        if not page.evaluate('__test.worldLoot474().near'):
            p.click()
            page.wait_for_function('__test.worldLoot474().near&&!__test.worldLoot474().flight')
        p.click()
        page.locator('.lootTray475').wait_for()
        page.wait_for_function("!document.querySelector('#cargoAccept').disabled")
        return page.evaluate("""()=>[...document.querySelectorAll('.lootSlot475')].map(e=>({
          tier:Number(e.dataset.tier489),name:getComputedStyle(e,':before').animationName,
          duration:parseFloat(getComputedStyle(e,':before').animationDuration)
        }))""")
    rows=encounter(47533)
    assert [r['tier'] for r in rows]==[0,1,3], rows
    assert [r['name'] for r in rows]==['identifyI489','identifyII489','identifyIV489'], rows
    page.click('#cargoAccept')
    assert page.locator('.cargoReveal').get_attribute('data-focus489')=='true'
    page.click('#cargoReject')
    assert page.locator('.cargoReveal').get_attribute('data-tier489')=='3'
    assert page.locator('.cargoReveal').get_attribute('data-focus489')=='true'
    shot(page,'rarity-legendary-focus-489')
    page.click('#lootRotate480')
    assert page.locator('.cargoReveal').get_attribute('data-focus489') is None
    assert page.evaluate('S.loot474.cursor===2&&validSave(read(STORE))')
    rare_seed=page.evaluate("""()=>{for(let i=1;i<=10000;i++)if(Cargo465.roll(i,1).rarity===2)return i;throw Error('No rare seed')}""")
    rare=encounter(rare_seed)
    assert any(r['tier']==2 and r['name']=='identifyIII489' for r in rare), rare
    durations={r['tier']:r['duration'] for r in rows+rare}
    assert all(abs(durations[k]-v)<.001 for k,v in enumerate([.18,.25,.34,.44])), durations
    page.emulate_media(reduced_motion='reduce')
    assert page.evaluate("""()=>[...document.querySelectorAll('.lootSlot475')].every(e=>getComputedStyle(e,':before').animationName==='none')""")
    page.emulate_media(reduced_motion='no-preference')
    page.evaluate("__test.reset(47533);__test.clear();__test.debugOff();take(S.offered[0])")
    p=page.locator('.worldLoot474')
    if not page.evaluate('__test.worldLoot474().near'):
        p.click()
        page.wait_for_function('__test.worldLoot474().near&&!__test.worldLoot474().flight')
    page.evaluate("()=>{const b=document.querySelector('.worldLoot474');b.click();b.click();document.querySelector('.lootSkip476').click()}")
    assert page.locator('.lootSlot475[data-fresh477]').count()==0
    assert page.locator('.cargoReveal[data-focus489]').count()==0
    assert page.evaluate("S.loot474.cursor===0&&validSave(read(STORE))")

def cargo_weight_490(page, ctx, size):
    page.emulate_media(reduced_motion='no-preference')
    page.evaluate("__test.reset(47533);__test.clear();__test.debugOff();take(S.offered[0])")
    p=page.locator('.worldLoot474')
    if not page.evaluate('__test.worldLoot474().near'):
        p.click()
        page.wait_for_function('__test.worldLoot474().near&&!__test.worldLoot474().flight')
    p.click()
    page.locator('#cargoAccept').wait_for()
    page.wait_for_function("!document.querySelector('#cargoAccept').disabled")
    src=page.locator('.cargoReveal > svg').bounding_box()
    grid=page.locator('#cargoGrid').bounding_box()
    page.mouse.move(src['x']+src['width']/2,src['y']+src['height']/2)
    page.mouse.down()
    ghost=page.locator('.lootDrag479')
    assert ghost.count()==1
    assert ghost.evaluate("e=>getComputedStyle(e).pointerEvents==='none'&&getComputedStyle(e.querySelector('svg')).transform!=='none'")
    page.mouse.move(grid['x']+4.5*grid['width']/6,grid['y']+2.5*grid['height']/5,steps=5)
    assert page.locator('#cargoGrid').get_attribute('data-preview')=='valid'
    shot(page,'cargo-weight-held-490')
    # Capture the landing synchronously on the actual pointerup.
    page.evaluate("""()=>{window.weight490=null;
      document.querySelector('#cargoGrid').addEventListener('pointerup',()=>{
       const p=S.cargo465.items[0],node=document.querySelector('#cargoGrid .cargoItem[data-id]');
       const a=node?.querySelector('svg')?.getAnimations().find(a=>a.id==='cargo-land-490');
       window.weight490={stored:!!p&&read(STORE).state.cargo465.items.some(i=>i.id===p.id),
        pos:p&&[p.x,p.y],duration:a?.effect.getTiming().duration,ghost:!!document.querySelector('.lootDrag479')}
      },{once:true})}""")
    page.mouse.up()
    result=page.evaluate('weight490')
    assert result=={'stored':True,'pos':[4,2],'duration':132,'ghost':False}, result
    page.wait_for_function("""()=>!document.querySelector('#cargoGrid .cargoItem svg').getAnimations().some(a=>a.id==='cargo-land-490'&&a.playState==='running')""")
    assert page.evaluate('S.loot474.cursor===1&&validSave(read(STORE))')
    page.emulate_media(reduced_motion='reduce')
    page.click('#cargoAccept')
    assert page.evaluate("""()=>S.loot474.cursor===2&&validSave(read(STORE))&&
      [...document.querySelectorAll('#cargoGrid .cargoItem svg')].every(e=>e.getAnimations().every(a=>a.id!=='cargo-land-490'))""")
    shot(page,'cargo-weight-settled-490')

def cargo_return_492(page, ctx, size):
    page.emulate_media(reduced_motion='no-preference')
    page.evaluate("__test.reset(47533);__test.clear();__test.debugOff();take(S.offered[0])")
    p=page.locator('.worldLoot474')
    if not page.evaluate('__test.worldLoot474().near'):
        p.click()
        page.wait_for_function('__test.worldLoot474().near&&!__test.worldLoot474().flight')
    page.evaluate("()=>{const b=document.querySelector('.worldLoot474');b.click();b.click();document.querySelector('.lootSkip476')?.click()}")
    page.wait_for_function("!document.querySelector('#cargoAccept').disabled")
    def snapshot():
        return page.evaluate("""()=>({cursor:S.loot474.cursor,items:S.cargo465.items,pending:S.cargo465.pending,stored:read(STORE).state.cargo465})""")
    def begin(selector):
        src=page.locator(selector).bounding_box()
        assert src
        page.mouse.move(src['x']+src['width']/2,src['y']+src['height']/2)
        page.mouse.down()
        return page.locator('#cargoGrid').bounding_box()
    def inspect_on_up():
        page.evaluate("""()=>{window.return492Probe=null;document.querySelector('#cargoGrid').addEventListener('pointerup',()=>{
          const g=document.querySelector('.lootReturn492'),art=document.querySelector('svg[data-return492]'),a=g?.getAnimations().find(a=>a.id==='cargo-return-492');
          window.return492Probe={ghost:g?.dataset.item,hidden:!!art,duration:a?.effect.getTiming().duration,
            pointer:g?getComputedStyle(g).pointerEvents:null,valid:validSave(read(STORE))}
        },{once:true})}""")
    def outside(grid):
        page.mouse.move(grid['x']+grid['width']/2,grid['y']-20,steps=5)
    before=snapshot()
    grid=begin('.cargoReveal > svg');outside(grid);inspect_on_up();page.mouse.up()
    probe=page.evaluate('return492Probe')
    assert probe['ghost']==before['pending']['id'] and probe['hidden'] and 140<=probe['duration']<=280 and probe['pointer']=='none' and probe['valid'], probe
    assert snapshot()==before
    shot(page,'cargo-return-pending-492')
    # New input is never held hostage by the optical return.
    grid=begin('.cargoReveal > svg')
    assert page.locator('.lootReturn492,svg[data-return492]').count()==0
    page.mouse.move(grid['x']+4.5*grid['width']/6,grid['y']+2.5*grid['height']/5,steps=5)
    assert page.locator('#cargoGrid').get_attribute('data-preview')=='valid'
    page.evaluate("""()=>{window.oldSet492=Storage.prototype.setItem;
      Storage.prototype.setItem=function(k,v){if(k===STORE)throw new DOMException('QA','QuotaExceededError');return oldSet492.call(this,k,v)}}""")
    inspect_on_up();page.mouse.up()
    assert page.evaluate('return492Probe.ghost')==before['pending']['id']
    page.evaluate("()=>{Storage.prototype.setItem=window.oldSet492}")
    assert snapshot()==before
    page.wait_for_function("!document.querySelector('.lootReturn492,svg[data-return492]')")
    # Successful retry must not create a return overlay.
    grid=begin('.cargoReveal > svg')
    page.mouse.move(grid['x']+4.5*grid['width']/6,grid['y']+2.5*grid['height']/5,steps=5)
    page.mouse.up()
    assert page.evaluate("S.loot474.cursor===1&&S.cargo465.items[0].x===4&&S.cargo465.items[0].y===2&&validSave(read(STORE))")
    assert page.locator('.lootReturn492').count()==0
    before=snapshot()
    grid=begin('#cargoGrid .cargoItem > svg');outside(grid);inspect_on_up();page.mouse.up()
    probe=page.evaluate('return492Probe')
    assert probe['ghost']==before['items'][0]['id'] and probe['hidden'] and probe['valid'], probe
    assert snapshot()==before
    page.evaluate("window.dispatchEvent(new Event('resize'))")
    assert page.locator('.lootReturn492,svg[data-return492]').count()==0
    page.emulate_media(reduced_motion='reduce')
    grid=begin('.cargoReveal > svg');outside(grid);page.mouse.up()
    assert page.locator('.lootReturn492,svg[data-return492]').count()==0
    assert snapshot()==before
    shot(page,'cargo-return-settled-492')

def physical_full_cargo_493(page, ctx, size):
    page.emulate_media(reduced_motion='reduce')
    # Deterministic stress fixture: ordinary world encounter with a full
    # already-owned cargo grid. Does not represent a natural run economy.
    page.evaluate("""()=>{__test.reset(47533);__test.clear();__test.debugOff();
      take(S.offered[0]);S.cargo465={items:Array.from({length:30},(_,i)=>({id:'stress493-'+i,
      x:i%6,y:Math.floor(i/6),w:1,h:1,art:'chip',kind467:'microchip',name:'Микросхема',rarity:0,value:45})),pending:null,opened:[]};
      if(!save())throw Error('Full cargo fixture save failed')}""")
    p=page.locator('.worldLoot474')
    if not page.evaluate('__test.worldLoot474().near'):
        p.click()
        page.wait_for_function('__test.worldLoot474().near&&!__test.worldLoot474().flight')
    p.click()
    page.locator('#cargoAccept').wait_for()
    assert page.evaluate("S.loot474.cursor===0&&S.cargo465.items.length===30&&validSave(read(STORE))")
    initial=page.evaluate("JSON.stringify(read(STORE).state.cargo465)")
    page.click('#cargoAccept')
    assert page.evaluate("S.loot474.cursor===0&&S.cargo465.items.length===30")
    assert page.evaluate("JSON.stringify(read(STORE).state.cargo465)")==initial
    shot(page,'physical-full-cargo-493')
    page.reload(wait_until='load')
    page.wait_for_function('window.__test && dnaGrounds.every(i=>i.complete&&i.naturalWidth)&&Object.values(renderedActors).every(i=>i.complete&&i.naturalWidth)',timeout=30000)
    page.evaluate('document.fonts.ready')
    page.evaluate('restore();openCargo()')
    assert page.evaluate("S.loot474.cursor===0&&S.cargo465.items.length===30&&validSave(read(STORE))")
    item=page.locator('[data-id="stress493-0"]')
    item.scroll_into_view_if_needed()
    box=item.bounding_box()
    grid=page.locator('#cargoGrid').bounding_box()
    assert box and grid
    page.mouse.move(box['x']+box['width']/2,box['y']+box['height']/2)
    page.mouse.down()
    assert item.evaluate("e=>e.classList.contains('held')")
    page.mouse.move(grid['x']+2.5*grid['width']/6,grid['y']+1.5*grid['height']/5,steps=4)
    page.evaluate("window.dispatchEvent(new Event('scroll'))")
    page.mouse.up()
    assert page.locator('.held,[data-drag-active481],.repackRoutes491,.cargoPreviewFeedback491,[data-preview]').count()==0
    assert page.evaluate("JSON.stringify(read(STORE).state.cargo465)")==initial
    assert page.evaluate("S.loot474.cursor===0&&S.cargo465.items.length===30")
    item.click()
    assert item.evaluate("e=>e.classList.contains('chosen')")
    page.click('#cargoDrop')
    assert page.evaluate("S.cargo465.items.length===29&&S.loot474.cursor===0")
    page.click('#cargoAccept')
    assert page.evaluate("S.loot474.cursor===1&&S.cargo465.items.length===30&&S.cargo465.items.some(p=>p.id===S.loot474.contents[0].id)&&validSave(read(STORE))")
    shot(page,'physical-full-retry-493')

def world_trader_494(page, ctx, size):
    page.emulate_media(reduced_motion='reduce')
    page.evaluate("__test.reset(47533);__test.clear();__test.debugOff();take(S.offered[0])")
    p=page.locator('.worldLoot474')
    if not page.evaluate('__test.worldLoot474().near'):
        p.click()
        page.wait_for_function('__test.worldLoot474().near&&!__test.worldLoot474().flight')
    p.click()
    page.locator('#cargoAccept').wait_for()
    assert page.evaluate('__test.trader494()===null')
    page.click('#cargoAccept')
    page.click('#cargoReject')
    page.click('#cargoReject')
    assert page.locator('#cargoBack').is_visible()
    page.evaluate('draw()')
    assert page.locator('#cargoBack').is_visible()
    before=page.evaluate("""()=>({items:JSON.stringify(S.cargo465.items),credits:meta466().credits,
      rng:[spawnState,combatState,lootState],x:S.x,y:S.y,room:S.room})""")
    page.click('#cargoTrade466')
    marker=page.locator('.worldTrader494')
    marker.wait_for()
    page.wait_for_function("__test.trader494()?.rendered===true && !__test.trader494().fault")
    assert page.evaluate("!S.sale466&&S.phase==='exit'&&S.loot474.cursor===3")
    assert page.evaluate('[S.x,S.y]')==[before['x'],before['y']]
    loc=page.evaluate('__test.trader494()')
    assert not loc['near']
    shot(page,'trader-world-signal-494')
    marker.click()
    page.wait_for_function('__test.trader494().near&&!__test.trader494().flight')
    assert page.evaluate("!S.sale466&&document.querySelector('#modal').hidden")
    assert page.evaluate('[spawnState,combatState,lootState]')==before['rng']
    assert page.evaluate('JSON.stringify(S.cargo465.items)')==before['items']
    assert page.evaluate('meta466().credits')==before['credits']
    assert page.evaluate('S.room')==before['room']
    shot(page,'trader-world-arrival-494')
    # Deterministic location survives reload without adding a save field.
    page.reload(wait_until='load')
    page.wait_for_function('window.__test')
    page.evaluate('restore();S.phase="exit";modal(false);hud();draw()')
    assert page.evaluate('[__test.trader494().x,__test.trader494().y]')==[loc['x'],loc['y']]
    assert page.evaluate('__test.trader494().near&&!S.sale466&&validSave(read(STORE))')
    marker.click()
    page.locator('#tradeGo').wait_for()
    assert page.evaluate("!S.sale466&&JSON.stringify(S.cargo465.items)===JSON.stringify(read(STORE).state.cargo465.items)")
    page.wait_for_function("document.querySelector('.tradeArt466')?.dataset.previewMode507==='reduced'")
    assert page.locator('.tradeMotion468').is_visible()
    assert page.locator('.tradeArt466').get_attribute('data-preview-actors507')=='3'
    shot(page,'trader-world-contract-494')
    page.click('#tradeGo')
    page.wait_for_function('S.sale466?.active')
    assert page.evaluate("S.encounter.id==='trade466'&&S.sale466.amount===45&&validSave(read(STORE))")
    assert page.evaluate('meta466().credits')==before['credits']

def trade_cargo_projection_495(page, ctx, size):
    page.emulate_media(reduced_motion='reduce')
    page.evaluate("""()=>{__test.reset(49501);__test.debugOff();S.phase='exit';
      S.cargo465={items:[
       {id:'trade495-a',x:0,y:0,w:1,h:1,art:'chip',kind467:'microchip',name:'Микросхема',rarity:0,value:45},
       {id:'trade495-b',x:1,y:0,w:1,h:1,art:'servo',kind467:'bearing',name:'Подшипник',rarity:1,value:80},
       {id:'trade495-c',x:2,y:0,w:1,h:4,art:'rod',kind467:'rod',name:'Энергостержень',rarity:3,value:1200}
      ],pending:null,opened:[]};save();trade466()}""")
    page.click('#tradeGo')
    page.wait_for_function('S.sale466?.active')
    # Test the pure visual projection independently of frame scheduling.
    rows=page.evaluate("""()=>[0,.05,.15,.32,.34,.50,.70,.90,1].map(f=>
      __test.cargoProjection495({required:10,held:f*10,complete:f===1},S.cargo465.items))""")
    assert [r['id'] for r in rows]==['trade495-a']*4+['trade495-b']*2+['trade495-c']*2+[None], rows
    assert [r['phase'] for r in rows]==['scan','scan','carry','seat','scan','carry','scan','carry','ready'], rows
    assert rows[-1]['complete'] and rows[-1]['index']==3
    page.evaluate("""()=>{const z=S.sale466.transfer470;S.x=z.x;S.y=z.y;
      __test.tick(90);save();pause()}""")
    assert page.evaluate("S.sale466.active&&!S.sale466.done&&S.cargo465.items.length===3&&meta466().credits===0&&validSave(read(STORE))")
    projection=page.evaluate('__test.cargoProjection495()')
    assert projection['id']=='trade495-a' and projection['fraction']>0
    page.reload(wait_until='load')
    page.wait_for_function('window.__test')
    page.evaluate('restore()')
    assert page.evaluate('__test.cargoProjection495()')==projection
    assert page.evaluate("S.cargo465.items.length===3&&meta466().credits===0&&validSave(read(STORE))")
    # Freeze a representative actual trade frame, without changing transfer logic.
    page.evaluate("""()=>{const z=S.sale466.transfer470;S.phase='active';S.x=z.x;S.y=z.y;
      z.held=z.required*.5;modal(false);draw();const original=draw;draw=()=>{};window.restoreDraw495=()=>{draw=original}}""")
    try:
        shot(page,'trade-cargo-guide-495')
    finally:
        page.evaluate('window.restoreDraw495();pause()')
    assert page.evaluate('S.cargo465.items.length===3&&meta466().credits===0')

def trade_preview_507(page, ctx, size):
    # Reduced motion is a complete static scene, not a missing preview.
    page.emulate_media(reduced_motion='reduce')
    page.evaluate("""()=>{__test.reset(50701);__test.debugOff();S.phase='exit';
      S.cargo465={items:[{...Cargo465.roll(465,1),id:'contract507',value:3000,x:0,y:0}],pending:null,opened:[]};
      save();trade466()}""")
    scene=page.locator('.tradeArt466')
    canvas=scene.locator('.tradeMotion468')
    page.wait_for_function("document.querySelector('.tradeArt466')?.dataset.previewMode507==='reduced'")
    assert canvas.is_visible()
    assert scene.get_attribute('data-preview-actors507')=='3'
    route=json.loads(scene.get_attribute('data-route510'))
    assert 0<route['top']<route['bottom']<route['h'] and 0<route['x']-route['half']<route['x']+route['half']<route['w'],route
    assert scene.locator('canvas:not(.tradeMotion468)').first.is_hidden()
    assert canvas.evaluate("""e=>{const d=e.getContext('2d').getImageData(0,0,e.width,e.height).data;
      const colors=new Set();for(let i=0;i<d.length;i+=64)if(d[i+3])colors.add(d[i]+','+d[i+1]+','+d[i+2]);return colors.size>50}""")
    count=scene.get_attribute('data-preview-frames507')
    before=page.evaluate("JSON.stringify({cargo:S.cargo465,sale:S.sale466,credits:meta466().credits,rng:[spawnState,combatState,lootState]})")
    page.wait_for_timeout(300)
    assert scene.get_attribute('data-preview-frames507')==count
    shot(page,f'trade-static-507-{size[0]}')
    page.emulate_media(reduced_motion='no-preference')
    page.wait_for_function("document.querySelector('.tradeArt466')?.dataset.previewMode507==='settled'")
    page.evaluate("window.__oldTrade507=document.querySelector('.tradeArt466');trade466()")
    page.wait_for_function("document.querySelector('.tradeArt466')?.dataset.motion468==='ready'")
    assert page.evaluate("!__oldTrade507.isConnected")
    old_count=page.evaluate("__oldTrade507.dataset.previewFrames507")
    page.wait_for_function("document.querySelector('.tradeArt466')?.dataset.previewMode507==='settled'",timeout=5000)
    count=scene.get_attribute('data-preview-frames507')
    page.wait_for_timeout(300)
    assert scene.get_attribute('data-preview-frames507')==count
    assert page.evaluate("__oldTrade507.dataset.previewFrames507")==old_count
    assert page.evaluate("JSON.stringify({cargo:S.cargo465,sale:S.sale466,credits:meta466().credits,rng:[spawnState,combatState,lootState]})")==before
    shot(page,f'trade-settled-507-{size[0]}')
    # Resizing the still must repaint once rather than restart the timeline.
    # A capped desktop card may keep the same CSS size after a 16px
    # viewport change. Deliberately cross the cap and assert actual dimensions.
    old_rect=scene.evaluate("e=>[e.clientWidth,e.clientHeight]")
    resized_width=390 if size[0]>=1000 else size[0]+16
    page.set_viewport_size({'width':resized_width,'height':size[1]})
    page.wait_for_function("(old)=>{const e=document.querySelector('.tradeArt466');return e.clientWidth!==old[0]||e.clientHeight!==old[1]}",arg=old_rect)
    page.wait_for_function(f"Number(document.querySelector('.tradeArt466').dataset.previewFrames507)>{count}")
    assert scene.get_attribute('data-preview-mode507')=='settled'
    page.emulate_media(reduced_motion='reduce')
    page.wait_for_function("document.querySelector('.tradeArt466')?.dataset.previewMode507==='reduced'")
    assert canvas.is_visible()
    assert page.locator('#tradeGo').is_enabled()
    assert page.evaluate("!S.sale466&&meta466().credits===0")


def mounted_arsenal_509(page, ctx, size):
    page.evaluate("__test.reset(509);debugMeta466={credits:weapons466.reduce((n,w)=>n+w[2],500),owned:[],receipts:{},equipped:'pulse'};garage466()")
    bench=page.locator('.weaponBench467')
    mount=bench.locator('.weaponMount509')
    weapon=bench.locator('.weaponRender470')
    phase=bench.locator('.weaponBenchPhase509')
    page.wait_for_function("Array.from(document.querySelectorAll('.weaponRender470,.weaponMount509')).every(i=>i.complete&&i.naturalWidth===384)")
    assert mount.count()==1 and weapon.count()==1
    assert phase.inner_text()=='СТЕНД · ГОТОВ'
    mount_src=mount.get_attribute('src')
    initial=page.evaluate("JSON.stringify(meta466())")
    assert bench.locator('button').bounding_box()['height']>=44
    assert mount.evaluate("e=>{const b=e.getBoundingClientRect(),a=e.parentElement.querySelector('.weaponRender470').getBoundingClientRect();return b.width>0&&Math.abs(a.width-b.width)<1&&Math.abs(a.height-b.height)<1&&Math.abs(a.x-b.x)<1&&Math.abs(a.y-b.y)<1}")
    shot(page,f'mounted-pulse-509-{size[0]}')
    bench.locator('button').click()
    page.wait_for_function("document.querySelector('.weaponBench467').dataset.demo509!=='ready'")
    # Cancel an active demo via the same actual equip control used by players.
    page.click('[data-weapon466="rail"]')
    assert bench.get_attribute('data-kind')=='rail'
    assert bench.get_attribute('data-demo509')=='ready'
    assert mount.get_attribute('src')==mount_src
    assert page.evaluate("meta466().credits===weapons466.find(w=>w[0]==='tesla')[2]+500&&meta466().equipped==='rail'")
    page.wait_for_function("document.querySelector('.weaponBench467 .weaponRender470').complete")
    rail=weapon.get_attribute('src')
    shot(page,f'mounted-rail-509-{size[0]}')
    bench.locator('button').click()
    page.wait_for_function("document.querySelector('.weaponBench467').dataset.demo509==='ready'",timeout=3500)
    shot_info=json.loads(bench.get_attribute('data-shot510'))
    assert shot_info['kind']=='rail' and len(shot_info['points'])==1,shot_info
    assert 0<shot_info['points'][0]['x']<shot_info['w'] and 0<shot_info['points'][0]['y']<shot_info['h'],shot_info
    assert weapon.evaluate("e=>e.getAnimations().length===0")
    assert bench.locator('canvas').evaluate("e=>{const d=e.getContext('2d').getImageData(0,0,e.width,e.height).data;return !d.some((v,i)=>i%4===3&&v>0)}")
    page.click('[data-weapon466="tesla"]')
    assert bench.get_attribute('data-kind')=='tesla'
    assert weapon.get_attribute('src')!=rail and mount.get_attribute('src')==mount_src
    assert page.evaluate("meta466().equipped==='tesla'&&meta466().credits===500")
    page.wait_for_function("document.querySelector('.weaponBench467 .weaponRender470').complete&&document.querySelector('.weaponBench467 .weaponRender470').naturalWidth===384")
    shot(page,f'mounted-tesla-509-{size[0]}')
    # Both emitter coordinates must track the actual contained, moving image.
    points=bench.evaluate("""e=>window.weaponEmitters510(e,e.querySelector('.weaponRender470'),'tesla')""")
    assert len(points)==2 and points[0]!=points[1],points
    bench.locator('button').click()
    page.wait_for_function("document.querySelector('.weaponBench467').dataset.shot510",timeout=3500)
    shot_info=json.loads(bench.get_attribute('data-shot510'))
    assert shot_info['kind']=='tesla' and len(shot_info['points'])==2,shot_info
    page.wait_for_function("document.querySelector('.weaponBench467').dataset.demo509==='ready'",timeout=3500)
    before=page.evaluate("JSON.stringify(meta466())")
    page.emulate_media(reduced_motion='reduce')
    bench.locator('button').click()
    assert bench.get_attribute('data-demo509')=='ready'
    assert weapon.evaluate("e=>e.getAnimations().length===0")
    assert page.evaluate("JSON.stringify(meta466())")==before
    page.click('[data-weapon466="rail"]')
    assert page.evaluate("meta466().equipped==='rail'&&meta466().credits===JSON.parse("+json.dumps(before)+").credits")

def cargo_selection_509(page, ctx, size):
    page.emulate_media(reduced_motion='reduce')
    page.evaluate("__test.reset(47533);__test.clear();__test.debugOff();take(S.offered[0])")
    p=page.locator('.worldLoot474')
    if not page.evaluate('__test.worldLoot474().near'):
        p.click()
        page.wait_for_function('__test.worldLoot474().near&&!__test.worldLoot474().flight')
    p.click()
    page.locator('#cargoAccept').wait_for()
    page.click('#cargoAccept')
    item=page.locator('#cargoGrid .cargoItem').first
    grid=page.locator('#cargoGrid')
    item.scroll_into_view_if_needed()
    before=grid.bounding_box()
    saved=page.evaluate("JSON.stringify(read(STORE).state.cargo465)")
    item.click()
    assert item.get_attribute('aria-pressed')=='true'
    selected=page.evaluate("S.cargo465.items.find(p=>p.id===document.querySelector('#cargoGrid .cargoItem.chosen').dataset.id)")
    label=item.get_attribute('aria-label')
    assert selected['name'] in label and f"{selected['w']} на {selected['h']}" in label and f"{selected['value']} кредитов" in label,label
    assert page.locator('#cargoStatus').get_attribute('data-selection509')
    assert page.locator('.cargoInspect').is_hidden()
    after=grid.bounding_box()
    assert abs(before['width']-after['width'])<=1 and abs(before['height']-after['height'])<=1,(before,after)
    assert page.evaluate("JSON.stringify(read(STORE).state.cargo465)")==saved
    shot(page,f'cargo-selection-509-{size[0]}')
    page.click('#cargoDrop')
    assert page.locator('#cargoGrid .cargoItem').count()==0
    assert page.locator('#cargoStatus').get_attribute('data-selection509') is None
    assert page.evaluate("S.cargo465.items.length===0&&validSave(read(STORE))")

def settlement_presentation_496(page, ctx, size):
    page.emulate_media(reduced_motion='no-preference')
    page.evaluate("""()=>{__test.reset(49601);__test.debugOff();S.phase='exit';
      S.cargo465={items:[{...Cargo465.roll(465,1),id:'pay496',value:3000,x:0,y:0}],pending:null,opened:[]};
      save();trade466()}""")
    page.click('#tradeGo')
    page.wait_for_function('S.sale466?.active')
    finish_trade_fixture(page)
    page.locator('#saleContinue').wait_for()
    assert page.evaluate("S.sale466.done&&!S.sale466.active&&S.cargo465.items.length===0&&meta466().receipts[S.sale466.id]===3000&&meta466().credits===3000&&!cash466()")
    assert page.locator('.saleLedger strong').inner_text().strip()=='3000'
    page.locator('.salePhase496').wait_for()
    # Record and skip in the same browser task, without waiting on screenshot
    # I/O. If a slow renderer has already finished, fail rather than crediting
    # a hidden button click as a successful interruption.
    interrupted=page.evaluate("""()=>{const skip=document.querySelector('.saleSkip496'),
      amount=document.querySelector('.saleAmount'),stage=document.querySelector('.saleStage');
      const before={visible:!!skip&&!skip.hidden,settled:amount.dataset.settled,
        phase:stage.dataset.settlement496,display:amount.textContent};
      if(before.visible)skip.click();
      return before}""")
    assert interrupted['visible'] and interrupted['settled']=='false' and interrupted['phase'] in ('verify','release','credit'), interrupted
    shot(page,'settlement-confirmed-496')
    assert page.locator('.saleAmount').inner_text()=='+3000'
    assert page.locator('.saleStage').get_attribute('data-settlement496')=='done'
    assert page.locator('.saleSkip496').is_hidden()
    assert page.evaluate("meta466().credits===3000&&!cash466()")
    page.evaluate('saleResult466()')
    assert page.locator('.saleAmount').get_attribute('data-settled')=='true'
    assert page.locator('.saleSkip496').is_hidden()
    assert page.locator('.saleAmount').inner_text()=='+3000'
    shot(page,'settlement-complete-496')
    page.click('#saleContinue')
    page.reload(wait_until='load')
    page.wait_for_function('window.__test')
    page.evaluate('restore()')
    assert page.evaluate("meta466().credits===3000&&S.sale466.done&&S.cargo465.items.length===0&&!cash466()")


# Independent 5.04 QA extension. These are regression gates, not changes to
# runtime or gameplay. A red result is evidence, never automatic approval.
# Reference points are fixed from the 5.03 reviewed model-space projection,
# rather than obtained from the production emitter function being tested.
REF_MUZZLES_504 = {
    'pulse': [(0.781129,0.360476),(0.781129,0.254346)],
    'rail': [(0.912739,0.244994)],
    'tesla': [(0.856647,0.329999),(0.856647,0.201356)],
}

def weapon_complete_504(page, ctx, size):
    page.emulate_media(reduced_motion='no-preference')
    page.evaluate("__test.reset(509);debugMeta466={credits:weapons466.reduce((n,w)=>n+w[2],500),owned:[],receipts:{},equipped:'pulse'};garage466()")
    bench=page.locator('.weaponBench467')
    evidence=[]
    # Two consecutive Pulse shots detect stale records or reused effect state.
    for index,kind in enumerate(('pulse','pulse','rail','tesla')):
        if bench.get_attribute('data-kind')!=kind:
            page.locator('[data-weapon466="'+kind+'"]').click()
        page.wait_for_function("document.querySelector('.weaponBench467 .weaponRender470')?.complete && document.querySelector('.weaponBench467 .weaponRender470').naturalWidth===384")
        assert bench.get_attribute('data-demo509')=='ready'
        before=page.evaluate("JSON.stringify(meta466())")
        # Observe the actual firing record in the same rendering task. Read
        # real Canvas pixels before a later RAF clears the short Pulse effect.
        page.evaluate("""()=>{
          const bench=document.querySelector('.weaponBench467');
          window.qaWeapon504=null;
          const observer=new MutationObserver(()=>{
            const raw=bench.dataset.shot510;if(!raw)return;
            observer.disconnect();
            const info=JSON.parse(raw),canvas=bench.querySelector('.weaponFx468'),
              image=bench.querySelector('.weaponRender470'),r=canvas.getBoundingClientRect(),ir=image.getBoundingClientRect();
            const g=canvas.getContext('2d'),sx=canvas.width/r.width,sy=canvas.height/r.height;
            const visible=info.points.map(p=>{
              const x=Math.max(0,Math.min(canvas.width-1,Math.round(p.x*sx)));
              const y=Math.max(0,Math.min(canvas.height-1,Math.round(p.y*sy)));
              const x0=Math.max(0,x-3),y0=Math.max(0,y-3);
              const w=Math.min(canvas.width-x0,7),h=Math.min(canvas.height-y0,7);
              return g.getImageData(x0,y0,w,h).data.some((v,i)=>i%4===3&&v>0);
            });
            window.qaWeapon504={info,visible,
              canvas:{x:r.x,y:r.y,w:r.width,h:r.height},
              image:{x:ir.x,y:ir.y,w:ir.width,h:ir.height},
              png:canvas.toDataURL('image/png')};
          });
          observer.observe(bench,{attributes:true,attributeFilter:['data-shot510']});
          window.qaWeaponObserver504=observer;
        }""")
        try:
            bench.locator('button').click()
            page.wait_for_function("window.qaWeapon504!==null",timeout=3500)
            frame=page.evaluate("window.qaWeapon504")
        finally:
            page.evaluate("window.qaWeaponObserver504?.disconnect()")
        png=frame.pop('png')
        stem=f'weapon-actual-{kind}-{index}-{size[0]}'
        (folder/(stem+'.png')).write_bytes(base64.b64decode(png.split(',',1)[1]))
        (folder/(stem+'.json')).write_text(json.dumps(frame,indent=2),encoding='utf-8')
        info=frame['info']
        assert info['kind']==kind and len(info['points'])==len(REF_MUZZLES_504[kind]),frame
        assert all(frame['visible']),('missing rendered discharge at muzzle',frame)
        c,im=frame['canvas'],frame['image']
        width=min(im['w'],im['h'])
        for p,(u,v) in zip(info['points'],REF_MUZZLES_504[kind]):
            x=im['x']-c['x']+(im['w']-width)/2+u*width
            y=im['y']-c['y']+(im['h']-width)/2+v*width
            assert 0<=p['x']<=info['w'] and 0<=p['y']<=info['h'],frame
            assert abs(p['x']-x)<=2 and abs(p['y']-y)<=2,('projected muzzle mismatch',frame,x,y)
        page.wait_for_function("document.querySelector('.weaponBench467').dataset.demo509==='ready'",timeout=3500)
        assert bench.locator('canvas').evaluate("e=>!e.getContext('2d').getImageData(0,0,e.width,e.height).data.some((v,i)=>i%4===3&&v>0)")
        assert bench.locator('.weaponRender470').evaluate("e=>e.getAnimations().length===0")
        assert page.evaluate("JSON.stringify(meta466())")==before
        evidence.append({'kind':kind,'file':stem+'.png','muzzles':len(info['points'])})
    (folder/f'weapon-complete-504-{size[0]}.json').write_text(json.dumps(evidence,indent=2),encoding='utf-8')

def weapon_stale_frame_504(page, ctx, size):
    # Deterministic isolated scheduler fault, not a measured phone stall.
    # Hold the first demo RAF, then deliver it after the entire animation.
    page.emulate_media(reduced_motion='no-preference')
    page.evaluate("__test.reset(509);debugMeta466={credits:0,owned:[],receipts:{},equipped:'pulse'};garage466()")
    page.wait_for_function("document.querySelector('.weaponBench467 .weaponRender470')?.complete && document.querySelector('.weaponBench467 .weaponRender470').naturalWidth===384")
    result=page.evaluate("""()=>{
      const bench=document.querySelector('.weaponBench467'),button=bench.querySelector('.weaponBenchLabel467 button');
      const original=window.requestAnimationFrame,callbacks=[],before=JSON.stringify(meta466());
      try{
        window.requestAnimationFrame=fn=>{callbacks.push(fn);return 2147483000+callbacks.length};
        button.click();
      }finally{window.requestAnimationFrame=original}
      if(callbacks.length!==1)return {scheduled:callbacks.length};
      callbacks[0](performance.now()+2000);
      const canvas=bench.querySelector('.weaponFx468'),data=canvas.getContext('2d').getImageData(0,0,canvas.width,canvas.height).data;
      return {scheduled:callbacks.length,phase:bench.dataset.demo509,shot:bench.dataset.shot510||null,
        rendered:data.some((v,i)=>i%4===3&&v>0),animations:bench.querySelector('.weaponRender470').getAnimations().length,
        unchanged:before===JSON.stringify(meta466())};
    }""")
    (folder/f'weapon-stale-frame-504-{size[0]}.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
    assert result['scheduled']==1,result
    assert result['phase']=='ready' and not result['rendered'] and result['animations']==0 and result['unchanged'],result
    # A recorded shot without any corresponding rendered shot is not success.
    assert result['shot'] is None,('stale discharge recorded after animation expired',result)

def extraction_receipt_504(page, ctx, size):
    # Controlled real reward and transfer-boundary fixture. NOT a natural
    # combat completion, natural economy benchmark or physical-device test.
    page.emulate_media(reduced_motion='reduce')
    page.evaluate("__test.reset(47533);__test.clear();__test.debugOff();take(S.offered[0])")
    p=page.locator('.worldLoot474')
    if not page.evaluate('__test.worldLoot474().near'):
        p.click()
        page.wait_for_function('__test.worldLoot474().near&&!__test.worldLoot474().flight')
    p.click()
    page.locator('#cargoAccept').wait_for()
    manifest=page.evaluate("S.loot474.contents.map(p=>({id:p.id,name:p.name,value:p.value}))")
    assert len(manifest)==3 and len({p['id'] for p in manifest})==3
    credits=page.evaluate('meta466().credits')
    page.click('#cargoAccept')
    page.click('#cargoAccept')
    page.click('#cargoReject')
    taken=manifest[:2]
    amount=sum(p['value'] for p in taken)
    assert page.evaluate("S.loot474.outcomes.join(',')")=='taken,taken,left'
    assert page.evaluate("S.cargo465.items.map(p=>p.id)")==[p['id'] for p in taken]
    assert page.evaluate("validSave(read(STORE))&&JSON.stringify(S.cargo465)===JSON.stringify(read(STORE).state.cargo465)")
    shot(page,f'extraction-cargo-504-{size[0]}')
    page.click('#cargoTrade466')
    marker=page.locator('.worldTrader494')
    marker.wait_for()
    if not page.evaluate('__test.trader494().near'):
        marker.click()
        page.wait_for_function('__test.trader494().near&&!__test.trader494().flight')
    marker.click()
    page.locator('#tradeGo').wait_for()
    page.click('#tradeGo')
    page.wait_for_function('S.sale466?.active')
    sale_id=page.evaluate('S.sale466.id')
    assert page.evaluate('S.sale466.amount')==amount
    assert page.evaluate('meta466().credits')==credits
    assert page.evaluate('cash466()') is False
    # Isolate the exact settlement boundary without granting money or changing
    # the price. This bypasses combat by design; report separately from play.
    page.evaluate("()=>{const z=S.sale466.transfer470;z.held=z.required;z.complete=true;S.enemies=[];clear()}")
    page.locator('#saleContinue').wait_for()
    assert page.evaluate('meta466().credits')==credits+amount
    assert page.evaluate('meta466().receipts[S.sale466.id]')==amount
    assert page.evaluate("S.sale466.done&&!S.sale466.active&&S.cargo465.items.length===0&&!cash466()")
    assert int(page.locator('.saleLedger strong').inner_text().strip())==amount
    def receipt_snapshot():
        return page.evaluate("""()=>({valid:validSave(read(STORE)),id:S.sale466.id,done:S.sale466.done,
          live:(S.sale466.manifest471||[]).map(p=>({name:p.name,value:p.value})),
          stored:(read(STORE).state.sale466?.manifest471||[]).map(p=>({name:p.name,value:p.value})),
          balance:meta466().credits,receipt:meta466().receipts[S.sale466.id],cargo:S.cargo465.items.length})""")
    before=receipt_snapshot()
    expected=[{'name':p['name'],'value':p['value']} for p in taken]
    (folder/f'extraction-receipt-before-504-{size[0]}.json').write_text(json.dumps(before,indent=2,ensure_ascii=False),encoding='utf-8')
    shot(page,f'extraction-sale-504-{size[0]}')
    # Reload without clicking Continue: the receipt must already be durable.
    page.reload(wait_until='load')
    page.wait_for_function('window.__test')
    page.evaluate('restore()')
    after=receipt_snapshot()
    (folder/f'extraction-receipt-after-504-{size[0]}.json').write_text(json.dumps(after,indent=2,ensure_ascii=False),encoding='utf-8')
    assert before['valid'] and before['id']==sale_id and before['done'] and before['live']==expected and before['stored']==expected,before
    assert after==before,('receipt or manifest changed on reload',before,after)
    assert page.evaluate('!cash466()') and page.evaluate('meta466().credits')==credits+amount



def paid_checkpoint_recovery_504(page, ctx, size):
    # This is an actual storage-fault recovery at the settlement boundary.
    # Combat completion remains controlled, not human play evidence.
    page.emulate_media(reduced_motion='reduce')
    page.evaluate("""()=>{
      __test.reset(50401);__test.debugOff();S.phase='exit';
      S.cargo465={items:[
        {id:'recover-504-a',x:0,y:0,w:1,h:1,art:'chip',kind467:'microchip',name:'Микросхема',rarity:0,value:45},
        {id:'recover-504-b',x:1,y:0,w:1,h:1,art:'servo',kind467:'bearing',name:'Подшипник',rarity:1,value:80}
      ],pending:null,opened:[]};save();trade466()
    }""")
    assert page.locator('.tradeManifest504').inner_text()=='2 шт. · 2 / 30 ячеек'
    credits=page.evaluate('meta466().credits')
    page.click('#tradeGo')
    page.wait_for_function('S.sale466?.active')
    sale_id=page.evaluate('S.sale466.id')
    # First fail the prepared checkpoint: no wallet write is allowed.
    page.evaluate("""()=>{
      const z=S.sale466.transfer470;z.held=z.required;z.complete=true;S.enemies=[];
      const original=Storage.prototype.setItem;
      try{
        Storage.prototype.setItem=function(k,v){
          if(k===STORE&&JSON.parse(v).state.sale466?.prepared504)throw new DOMException('QA prepared checkpoint','QuotaExceededError');
          return original.call(this,k,v)
        };
        clear()
      }finally{Storage.prototype.setItem=original}
    }""")
    assert page.locator('#retrySale473').is_visible()
    assert page.evaluate('meta466().credits')==credits
    assert page.evaluate("S.sale466.active&&S.cargo465.items.length===2&&!S.sale466.prepared504")
    # Next allow preparation and wallet credit, but fail only final run commit.
    page.evaluate("""()=>{
      const original=Storage.prototype.setItem;
      try{
        Storage.prototype.setItem=function(k,v){
          if(k===STORE&&JSON.parse(v).state.sale466?.done===true)throw new DOMException('QA final checkpoint','QuotaExceededError');
          return original.call(this,k,v)
        };
        document.querySelector('#retrySale473').click()
      }finally{Storage.prototype.setItem=original}
    }""")
    assert page.locator('#retrySale473').is_visible()
    assert page.locator('#saleContinue').count()==0
    assert page.evaluate("S.sale466.active&&!S.sale466.done&&S.cargo465.items.length===2")
    checkpoint=page.evaluate("""()=>({sale:read(STORE).state.sale466,
      cargo:read(STORE).state.cargo465.items.map(p=>p.id),meta:meta466()})""")
    assert checkpoint['sale']['prepared504']==sale_id and checkpoint['sale']['id']==sale_id
    assert checkpoint['cargo']==['recover-504-a','recover-504-b']
    assert [p['id'] for p in checkpoint['sale']['manifest471']]==checkpoint['cargo']
    assert checkpoint['meta']['credits']==credits+125 and checkpoint['meta']['receipts'][sale_id]==125
    (folder/f'paid-checkpoint-504-{size[0]}.json').write_text(json.dumps(checkpoint,indent=2,ensure_ascii=False),encoding='utf-8')
    # Use the real Continue control, not a direct restore() test shortcut.
    page.reload(wait_until='load')
    page.wait_for_function('window.__test')
    page.locator('#continue').click()
    page.locator('#saleContinue').wait_for()
    assert page.evaluate("S.sale466.done&&!S.sale466.active&&S.cargo465.items.length===0&&!cash466()")
    assert page.evaluate("read(STORE).state.sale466.done&&read(STORE).state.sale466.manifest471.length===2")
    assert page.evaluate('meta466().credits')==credits+125
    assert page.locator('.saleAmount').inner_text()=='+125'
    shot(page,f'paid-checkpoint-recovered-504-{size[0]}')
    page.reload(wait_until='load')
    page.wait_for_function('window.__test')
    page.locator('#continue').click()
    assert page.evaluate('meta466().credits')==credits+125
    assert page.evaluate("S.sale466.done&&!cash466()")
    # Verify new funding display against the actual wallet and price table.
    page.evaluate('garage466()')
    locked=page.locator('[data-weapon466="tesla"]')
    if credits+125<12000:
        assert locked.get_attribute('data-status')=='locked'
        assert locked.is_disabled()
        assert locked.get_attribute('aria-label')=='Тесла, цена 12000 кредитов, не хватает '+str(12000-credits-125)
        assert locked.locator('.weaponState467').inner_text().strip()==f'{credits+125} / 12000'
        percent=float(locked.evaluate("e=>e.style.getPropertyValue('--fund504')").rstrip('%'))
        assert abs(percent-(credits+125)/12000*100)<0.001
        shot(page,f'weapon-funding-504-{size[0]}')



def mount_sequence_505(page, ctx, size):
    page.emulate_media(reduced_motion='no-preference')
    page.evaluate("__test.reset(50501);debugMeta466={credits:15000,owned:[],receipts:{},equipped:'pulse'};garage466()")
    bench=page.locator('.weaponBench467')
    page.wait_for_function("document.querySelector('.weaponMount509')?.complete&&document.querySelector('.weaponBench467 .weaponRender470')?.complete")
    assert bench.get_attribute('data-install505')=='ready'
    assert bench.locator('.mountContacts505 path').count()==4
    contacts=page.evaluate('__test.mountContacts505()')
    assert len(contacts)==4 and len({tuple(p) for p in contacts})==4
    assert all(0<u<1 and 0<v<1 for u,v in contacts),contacts
    # Observe real moving image vs fixed stand; capture the minimum displacement
    # on actual frames rather than asserting only that a CSS class exists.
    page.evaluate("""()=>{
      const b=document.querySelector('.weaponBench467'),img=b.querySelector('.weaponRender470'),mount=b.querySelector('.weaponMount509');
      const log=window.qaMount505={phases:[],frames:[],done:false};
      let started=false,raf=0;const start=performance.now();
      const observer=new MutationObserver(()=>{
        const state=b.dataset.install505;
        if(log.phases.at(-1)!==state)log.phases.push(state);
        if(state!=='ready')started=true
      });
      observer.observe(b,{attributes:true,attributeFilter:['data-install505']});
      function frame(now){
        const state=b.dataset.install505;
        if(state!=='ready')started=true;
        if(started){
          const a=img.getBoundingClientRect(),m=mount.getBoundingClientRect();
          log.frames.push({state,dy:a.y-m.y,dx:a.x-m.x,contacts:Number(getComputedStyle(b.querySelector('.mountContacts505')).opacity)});
          if(state==='ready'){log.done=true;observer.disconnect();return}
        }
        if(now-start<4500)raf=requestAnimationFrame(frame);else{log.done=true;observer.disconnect()}
      }
      raf=requestAnimationFrame(frame)
    }""")
    page.locator('[data-weapon466="rail"]').click()
    assert page.evaluate("meta466().equipped==='rail'&&meta466().credits===12500")
    page.wait_for_function('window.qaMount505.done',timeout=5500)
    capture=page.evaluate('window.qaMount505')
    (folder/f'mount-sequence-505-{size[0]}.json').write_text(json.dumps(capture,indent=2),encoding='utf-8')
    assert 'lowering' in capture['phases'] and 'ready' in capture['phases'],capture
    assert any(f['dy']<-2 for f in capture['frames']),capture
    assert any(f['state']=='locking' and f['contacts']>.5 for f in capture['frames']),capture
    assert abs(capture['frames'][-1]['dy'])<1 and abs(capture['frames'][-1]['dx'])<1,capture
    rail_src=bench.locator('.weaponRender470').get_attribute('src')
    shot(page,f'mount-rail-settled-505-{size[0]}')
    # Rapid replacement in one event turn: older animation may not win.
    page.evaluate("""()=>{
      document.querySelector('[data-weapon466="tesla"]').click();
      document.querySelector('[data-weapon466="rail"]').click()
    }""")
    assert page.evaluate("meta466().equipped==='rail'&&meta466().credits===500")
    page.wait_for_function("document.querySelector('.weaponBench467').dataset.install505==='ready'",timeout=3500)
    assert bench.get_attribute('data-install-kind505')=='rail'
    assert bench.locator('.weaponRender470').get_attribute('src')==rail_src
    assert bench.locator('.weaponRender470').evaluate('e=>e.getAnimations().length===0')
    assert bench.locator('.mountContacts505').evaluate('e=>Number(getComputedStyle(e).opacity)===0')
    page.emulate_media(reduced_motion='reduce')
    page.locator('[data-weapon466="tesla"]').click()
    assert bench.get_attribute('data-install505')=='ready'
    assert page.evaluate("meta466().equipped==='tesla'&&meta466().credits===500")
    assert bench.locator('.weaponRender470').evaluate('e=>e.getAnimations().length===0')
    assert bench.locator('.mountContacts505').evaluate('e=>Number(getComputedStyle(e).opacity)===0')
    shot(page,f'mount-tesla-reduced-505-{size[0]}')

def carriage_continuity_505(page, ctx, size):
    page.emulate_media(reduced_motion='reduce')
    page.evaluate("""()=>{
      __test.reset(50502);__test.debugOff();S.phase='exit';
      S.cargo465={items:[
        {id:'pose505-a',x:0,y:0,w:1,h:1,art:'chip',kind467:'microchip',name:'Микросхема',rarity:0,value:45},
        {id:'pose505-b',x:1,y:0,w:1,h:1,art:'servo',kind467:'bearing',name:'Подшипник',rarity:1,value:80},
        {id:'pose505-c',x:2,y:0,w:1,h:4,art:'rod',kind467:'rod',name:'Энергостержень',rarity:3,value:1200}
      ],pending:null,opened:[]};save();trade466()
    }""")
    page.locator('#tradeGo').click()
    page.wait_for_function('S.sale466?.active')
    rows=page.evaluate("""()=>{
      const z=S.sale466.transfer470,items=S.cargo465.items;
      const at=(f,reduce)=>__test.cargoPose505({...z,held:z.required*f,complete:f===1},items,reduce);
      return {normal:[0,.15/3,.55/3,.92/3,.999/3,.35,1].map(f=>at(f,false)),
              reduced:[.15/3,.55/3,.92/3,1].map(f=>at(f,true))}
    }""")
    a,b,c,d,e,f,g=rows['normal']
    assert [p['phase'] for p in rows['normal']]==['scan','scan','carry','seat','seat','scan','ready'],rows
    assert a['sy']>a['ey'] and a['y']==a['sy'] and c['ey']<c['y']<c['sy']
    assert a['gap']>b['gap']>=c['gap'] and e['gap']>d['gap']>c['gap'],rows
    assert d['y']==d['ey'] and e['cargoY']<d['cargoY']<d['ey']
    assert f['loaded']==1 and f['id']=='pose505-b'
    assert g['complete'] and g['loaded']==3 and g['id'] is None
    ra,rb,rc,rd=rows['reduced']
    assert ra['y']==ra['sy'] and abs(rb['y']-(rb['sy']+rb['ey'])/2)<.01 and rc['y']==rc['ey'] and rd['loaded']==3
    # Controlled drawing evidence, captured in the same synchronous task,
    # including the finished socket. Restore the authoritative clock before
    # returning control to the actual game loop.
    frames=page.evaluate("""()=>{
      const z=S.sale466.transfer470,held=z.held,complete=z.complete;
      const before=JSON.stringify({cargo:S.cargo465,credits:meta466().credits,rng:[spawnState,combatState,lootState]});
      const captures=[];
      try{
        for(const [name,f] of [['scan',.05],['carry',.20],['seat',.31],['ready',1]]){
          z.held=z.required*f;z.complete=f===1;draw();
          captures.push({name,png:cv.toDataURL('image/png'),pose:__test.cargoPose505(z,S.cargo465.items,true)})
        }
      }finally{z.held=held;z.complete=complete;draw()}
      const unchanged=before===JSON.stringify({cargo:S.cargo465,credits:meta466().credits,rng:[spawnState,combatState,lootState]});
      return {captures,unchanged}
    }""")
    assert frames['unchanged']
    for frame in frames['captures']:
        png=frame.pop('png')
        (folder/f"carriage-{frame['name']}-505-{size[0]}.png").write_bytes(base64.b64decode(png.split(',',1)[1]))
    rows['frames']=frames['captures']
    hold=page.evaluate("""()=>{
      S.x=12;S.y=12;keys.clear();const z=S.sale466.transfer470;
      const before=__test.cargoPose505(z,S.cargo465.items,false),outside=!__test.transfer470().inside;
      __test.tick(60);
      return {outside,stillOutside:!__test.transfer470().inside,before,after:__test.cargoPose505(z,S.cargo465.items,false)}
    }""")
    assert hold['outside'] and hold['stillOutside'] and hold['before']==hold['after'],hold
    rows['paused']=hold
    (folder/f'carriage-continuity-505-{size[0]}.json').write_text(json.dumps(rows,indent=2),encoding='utf-8')
    assert page.evaluate("S.cargo465.items.length===3&&meta466().credits===0&&!S.sale466.done")

def loot_object_motion_505(page, ctx, size):
    page.emulate_media(reduced_motion='no-preference')
    def encounter(seed_value):
        page.evaluate("seed=>{__test.reset(seed);__test.clear();__test.debugOff();take(S.offered[0])}",seed_value)
        p=page.locator('.worldLoot474')
        if not page.evaluate('__test.worldLoot474().near'):
            p.click()
            page.wait_for_function('__test.worldLoot474().near&&!__test.worldLoot474().flight')
        p.click()
        page.locator('.lootTray475').wait_for()
        page.wait_for_function("!document.querySelector('#cargoAccept').disabled")
        return page.evaluate("""()=>[...document.querySelectorAll('.lootSlot475')].map(e=>{
          const svg=e.querySelector(':scope > svg'),s=getComputedStyle(svg);
          return {tier:Number(e.dataset.tier489),name:s.animationName,duration:parseFloat(s.animationDuration),
            geometry:{w:svg.clientWidth,h:svg.clientHeight},id:S.loot474.contents[Number(e.dataset.index)].id}
        })""")
    first=encounter(47533)
    assert [p['tier'] for p in first]==[0,1,3],first
    expected=['identifyObjectI505','identifyObjectII505','identifyObjectIII505','identifyObjectIV505']
    assert all(p['name']==expected[p['tier']] for p in first),first
    shot(page,f'loot-object-legendary-505-{size[0]}')
    before=page.evaluate("JSON.stringify({contents:S.loot474.contents,cursor:S.loot474.cursor,cargo:S.cargo465,rng:[spawnState,combatState,lootState],credits:meta466().credits})")
    page.emulate_media(reduced_motion='reduce')
    assert page.evaluate("""()=>[...document.querySelectorAll('.lootSlot475>svg')].every(e=>getComputedStyle(e).animationName==='none'&&getComputedStyle(e).transform==='none')""")
    assert page.evaluate("JSON.stringify({contents:S.loot474.contents,cursor:S.loot474.cursor,cargo:S.cargo465,rng:[spawnState,combatState,lootState],credits:meta466().credits})")==before
    assert page.locator('#cargoAccept').is_enabled()
    page.emulate_media(reduced_motion='no-preference')
    rare_seed=page.evaluate("()=>{for(let i=1;i<=10000;i++)if(Cargo465.roll(i,1).rarity===2)return i;throw Error('No rare seed')}")
    rare=encounter(rare_seed)
    assert any(p['tier']==2 and p['name']==expected[2] for p in rare),rare
    assert all(p['geometry']['w']>0 and p['geometry']['h']>0 for p in first+rare)
    assert all(abs(p['duration']-[.18,.25,.34,.44][p['tier']])<.001 for p in first+rare)
    (folder/f'loot-object-motion-505-{size[0]}.json').write_text(json.dumps(first+rare,indent=2),encoding='utf-8')
    shot(page,f'loot-object-rare-505-{size[0]}')


def salvage_workspace_507(page, ctx, size):
    # Real launch, real pointer transfers and reload. Combat clearance is
    # controlled so the new gameplay loop is isolated, not a human run.
    page.emulate_media(reduced_motion='reduce')
    page.locator('#start').click()
    page.wait_for_function("S?.salvage507?.crate && S.phase==='active'")
    original=page.evaluate("structuredClone(S.salvage507.crate)")
    assert 3<=len(original['items'])<=6
    assert page.evaluate('validSave(read(STORE))')
    shot(page,f'salvage-world-active-507-{size[0]}')
    page.evaluate("S.enemies=[];clear()")
    page.wait_for_function("S.phase==='reward'")
    page.evaluate("take(S.offered[0])")
    page.wait_for_function("S.phase==='exit'")
    assert page.evaluate('S.salvage507.crate.id')==original['id']
    page.evaluate("S.x=S.salvage507.crate.x-42;S.y=S.salvage507.crate.y")
    page.locator('.world507[data-loot474="crate"]').click()
    page.locator('.salvage507').wait_for()
    page.wait_for_function("S.salvage507.crate.revealed.length===S.salvage507.crate.items.length")
    assert page.locator('[data-grid507="crate"] .item507').count()==len(original['items'])
    assert page.locator('[data-grid507="cargo"] .item507').count()==0
    shot(page,f'salvage-open-507-{size[0]}')
    page.locator('[data-grid507="crate"] .item507').first.click()
    page.locator('#move507').click()
    assert page.evaluate('S.cargo465.items.length')==1
    page.locator('#move507').click()
    assert page.evaluate('S.cargo465.items.length')==0
    assert page.evaluate('S.salvage507.crate.items.length')==len(original['items'])
    item=page.locator('[data-grid507="crate"] .item507').first
    grid=page.locator('[data-grid507="cargo"]')
    item.scroll_into_view_if_needed()
    a=item.bounding_box();g=grid.bounding_box()
    # Target the interior at an actual current cell coordinate.
    page.mouse.move(a['x']+a['width']/2,a['y']+a['height']/2)
    page.mouse.down()
    page.mouse.move(g['x']+g['width']*.45,g['y']+g['height']*.40,steps=12)
    page.mouse.up()
    assert page.evaluate('S.cargo465.items.length')==1
    page.locator('#all507').click()
    assert page.evaluate('S.cargo465.items.length')==len(original['items'])
    assert page.evaluate('S.salvage507.crate.items.length')==0
    assert page.evaluate('validSave(read(STORE))')
    assert set(page.evaluate('S.cargo465.items.map(p=>p.id)'))==set(p['id'] for p in original['items'])
    shot(page,f'salvage-packed-507-{size[0]}')
    page.locator('#back507').click()
    page.wait_for_function("document.querySelector('#modal').hidden")
    page.reload(wait_until='load')
    page.locator('#continue').click()
    page.locator('#resume').click()
    page.wait_for_function("S.phase==='exit'")
    assert page.evaluate('S.cargo465.items.length')==len(original['items'])
    page.locator('#next').click()
    page.wait_for_function("S.room===2&&S.phase==='active'")
    assert page.evaluate('S.salvage507.crate.room')==2
    page.evaluate("S.enemies=[];clear()")
    page.wait_for_function("S.phase==='reward'")
    page.evaluate("take(S.offered[0])")
    page.wait_for_function("S.phase==='exit'")
    assert page.evaluate('!!window.salvage507.trader(S)&&!S.salvage507.crate.opened')
    shot(page,f'salvage-trader-independent-507-{size[0]}')


def lab_meta(page, ctx, size):
    page.goto(url+'/Component_Lab_4.67.html',wait_until='load',timeout=45000)
    frame=page.frame_locator('#frame')
    frame.locator('.cargo467').wait_for(timeout=30000)
    for name,selector in [('trade','.meta-trade .tradeArt466[data-ready="true"]'),('sale','.meta-sale .settlementMachine467'),('garage','.meta-garage .weaponBench467'),('evac','.evacVisual471')]:
        page.click('#'+name)
        frame.locator(selector).wait_for(timeout=15000)
        shot(page,'lab-'+name)

def check(browser, fn, size):
    name = f'{fn.__name__}-{size[0]}'
    errors = []
    options = {'viewport':{'width':size[0],'height':size[1]},'device_scale_factor':1}
    if fn.__name__ in ('trade_touch_tap','world_loot_touch_476'):
        options['has_touch']=True
    recording = size == (390,844) and fn.__name__ in ('home','cargo','trade','garage','pickup_rearrange','pickup_fragmentation','trade_vfx_capture','natural_combat_capture','evacuation_471','world_loot_474','loot_motion_475','manifest_transfer_478','direct_pickup_479','rotate_pending_480','loaded_hinge_483','rarity_reveal_489','loot_identification_508','mounted_arsenal_509','cargo_selection_509','weapon_complete_504','extraction_receipt_504','paid_checkpoint_recovery_504','mount_sequence_505','carriage_continuity_505','loot_object_motion_505','salvage_workspace_507','cargo_weight_490','cargo_return_492','physical_full_cargo_493','world_trader_494','trade_cargo_projection_495','settlement_presentation_496')
    if recording:
        options.update(record_video_dir=str(folder/'motion'),record_video_size={'width':390,'height':844})
    context = browser.new_context(**options)
    page = context.new_page()
    page.set_default_timeout(10000)
    page.on('pageerror', lambda e: errors.append(str(e)))
    console_errors=[]
    page.on('console', lambda message: console_errors.append(message.text[:2000]) if message.type=='error' else None)
    page.on('crash', lambda _: errors.append('Browser renderer crashed'))
    result = {'case':name, 'size':size, 'status':'failed', 'errors':errors}
    start = time.monotonic()
    try:
        ready(page)
        fn(page, context, size)
        assert not errors, errors
        assert not page.evaluate('window.__runtimeFault473===true'), 'game loop stopped on runtime error'
        diagnostics=page.evaluate("window.__test?.stability473?.() || null")
        assert not any(e['kind'].startswith('visual:') or e['kind']=='frame' for e in (diagnostics or {}).get('errors',[])), diagnostics
        result['status'] = 'passed'
    except Exception:
        result['trace'] = traceback.format_exc()
        result['console_errors']=console_errors
        try:
            result['runtime_diagnostics']=page.evaluate("window.__test?.stability473?.() || null")
        except Exception as diagnostic_error:
            result['diagnostics_error']=str(diagnostic_error)
        try:
            shot(page, name + '-failure')
        except Exception:
            pass
    finally:
        result['seconds'] = round(time.monotonic()-start, 2)
        video = page.video if recording else None
        context.close()
        if video:
            video.save_as(str(folder/'motion'/f'{name}.webm'))
            video.delete()
    print(name, result['status'], flush=True)
    return result

# Build the same complete suite once; prioritize the current R3 regression
# cases, but do not drop any existing cases or count focused runs as full QA.
suite=[(salvage_workspace_507,(390,844))]
for size in [(320,568),(390,844),(430,932),(1100,820)]:
    suite.extend((fn,size) for fn in (home,combat,home_hulls))
for size in [(320,568),(390,844),(430,932)]:
    suite.extend((fn,size) for fn in (cargo,cargo_rarity,trade,garage,pickup_overflow_retry,cargo_stability_473,cargo_repeat_473,world_loot_474,world_loot_press_476,manifest_layout_477,valuable_discard_481))
suite.extend((fn,size) for size in [(320,568),(390,844),(430,932),(1100,820)] for fn in (trade_preview_507,loot_identification_508,mounted_arsenal_509,cargo_selection_509))
suite.extend((fn,(390,844)) for fn in (lab_cargo,reduced_cargo,packing_stress,cargo_cancel,cargo_audio,trade_gestures,trade_touch_tap,catalog_identity,pickup_fragmentation,sale_navigation,pickup_rearrange,pickup_budget,sale_persistence,trade_scaling,trade_vfx_capture,natural_combat_capture,audio_live,performance_probe,trade_transfer_restore,lab_meta,evacuation_471,weapon_vfx_472,expedition_policy_472,trade_write_failure_473,multi_loot_475,loot_motion_475,world_loot_touch_476,loot_skip_476,manifest_transfer_478,direct_pickup_479,rotate_pending_480,physical_crate_contents_482,loaded_hinge_483,crate_scene_485,rarity_reveal_489,cargo_weight_490,cargo_return_492,physical_full_cargo_493,world_trader_494,trade_cargo_projection_495,settlement_presentation_496))
# Add 16 independent viewport cases; preserve all existing 102 cases.
suite.extend((fn,size) for size in [(320,568),(390,844),(430,932),(1100,820)] for fn in (weapon_complete_504,weapon_stale_frame_504,extraction_receipt_504,paid_checkpoint_recovery_504))
# 12 additional 5.05 physical interactions; no prior cases removed.
suite.extend((fn,size) for size in [(320,568),(390,844),(430,932),(1100,820)] for fn in (mount_sequence_505,carriage_continuity_505,loot_object_motion_505))
priority={'salvage_workspace_507':-10,'trade_preview_507':-3,'loot_identification_508':-2,'mounted_arsenal_509':-1,'cargo_selection_509':-1,'world_trader_494':0,'trade_cargo_projection_495':1,'settlement_presentation_496':2,'manifest_layout_477':3,'world_loot_474':4,'trade':5}
suite.sort(key=lambda pair:priority.get(pair[0].__name__,6))
known={f'{fn.__name__}-{size[0]}' for fn,size in suite}
assert len(known)==len(suite), 'Duplicate QA case identity'
unknown=set(args.case)-known
report = {'browser':args.browser,'scope':'focused' if args.case else 'full','requested_cases':args.case,'full_case_count':len(suite),'status':'blocked','cases':[], 'aaa_visual_score':None}
try:
    if unknown:
        raise ValueError(f'Unknown focused QA cases: {sorted(unknown)}')
    selected=[(fn,size) for fn,size in suite if not args.case or f'{fn.__name__}-{size[0]}' in args.case]
    assert selected, 'Empty QA selection'
    with sync_playwright() as pw:
        browser = getattr(pw,args.browser).launch(timeout=20000)
        try:
            for fn,size in selected:
                report['cases'].append(check(browser,fn,size))
        finally:
            browser.close()
        report['status'] = 'passed' if all(c['status']=='passed' for c in report['cases']) else 'failed'
except Exception:
    report['trace'] = traceback.format_exc()
finally:
    server.shutdown()
    (folder/'report.json').write_text(json.dumps(report,indent=2,ensure_ascii=False),encoding='utf-8')
    print(json.dumps(report,indent=2,ensure_ascii=False),flush=True)
raise SystemExit(0 if report['status']=='passed' else 1)
