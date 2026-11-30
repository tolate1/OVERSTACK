import argparse, json, threading, traceback, time
from pathlib import Path
from functools import partial
from http.server import ThreadingHTTPServer, SimpleHTTPRequestHandler
from playwright.sync_api import sync_playwright

root = Path(__file__).resolve().parent
parser = argparse.ArgumentParser()
parser.add_argument('--browser', choices=['firefox', 'webkit'], required=True)
args = parser.parse_args()
folder = root / 'qa-results' / args.browser
folder.mkdir(parents=True, exist_ok=True)
server = ThreadingHTTPServer(('127.0.0.1', 0), partial(SimpleHTTPRequestHandler, directory=str(root)))
threading.Thread(target=server.serve_forever, daemon=True).start()
url = f'http://127.0.0.1:{server.server_port}'

def ready(page, name='OVERSTACK.html'):
    page.goto(url + '/' + name, wait_until='load', timeout=45000)
    page.wait_for_function('window.__test && dnaGrounds.every(i=>i.complete&&i.naturalWidth)&&Object.values(renderedActors).every(i=>i.complete&&i.naturalWidth)', timeout=30000)
    page.evaluate('document.fonts.ready')

def shot(page, name):
    page.screenshot(path=str(folder / (name + '.png')), timeout=15000)

def home(page, ctx, size):
    assert page.get_by_role('heading', name='OVERSTACK', exact=True).is_visible()
    shot(page, f'home-{size[0]}')

def combat(page, ctx, size):
    base = ctx.new_page()
    errors = []
    base.on('pageerror', lambda e: errors.append(str(e)))
    try:
        ready(base, 'baseline.html')
        for p in (page, base):
            p.evaluate('__test.reset(461);__test.tick(12);draw()')
        shot(page, f'combat-{size[0]}')
        shot(base, f'combat-baseline-{size[0]}')
        assert page.evaluate('draw();cv.toDataURL()') == base.evaluate('draw();cv.toDataURL()'), 'Combat canvas differs from 4.65'
        assert not errors, errors
    finally:
        base.close()

def cargo(page, ctx, size):
    page.evaluate('__test.reset(461);__test.clear();__test.pick();__test.pause()')
    page.click('#cargoAccess')
    shot(page, 'crate-closed')
    page.click('#cargoOpen')
    shot(page, 'crate-open')
    page.click('#cargoAccept')
    assert page.evaluate('S.cargo465.items.length') == 1
    assert page.locator('#cargoOpen').is_disabled()
    page.evaluate("S.cargo465.items=[{...Cargo465.roll(465,1),id:'a',x:0,y:0,w:2,h:2},{...Cargo465.roll(465,2),id:'b',x:2,y:0,w:2,h:2}];openCargo()")
    r = page.locator('#cargoGrid').bounding_box()
    page.mouse.move(r['x']+15,r['y']+15)
    page.mouse.down()
    page.mouse.move(r['x']+r['width']/3+15,r['y']+15,steps=8)
    page.mouse.up()
    assert page.evaluate("S.cargo465.items.find(p=>p.id==='a').x") == 2
    assert page.evaluate("S.cargo465.items.find(p=>p.id==='b').x") == 0
    shot(page, 'cargo')
    page.click('#cargoRotate')
    page.click('#cargoDrop')
    assert page.evaluate('S.cargo465.items.length') == 1
    assert page.evaluate('Cargo465.move([{id:"a",x:0,y:0,w:2,h:2}],"a",5,4)===null')

def trade(page, ctx, size):
    page.evaluate("__test.reset(461);debugMeta466={credits:0,owned:[],receipts:{},equipped:'pulse'};S.phase='exit';S.cargo465={items:[{...Cargo465.roll(465,1),id:'sale-item',value:3000,x:0,y:0}],pending:null,opened:[]};trade466()")
    page.locator('#tradeGo').wait_for()
    shot(page, 'trade')
    page.click('#tradeGo')
    assert page.evaluate('S.sale466.active && S.enemies.length===2')
    shot(page, 'trade-fight')
    page.evaluate('__test.damageAll()')
    page.locator('#saleContinue').wait_for()
    assert page.evaluate('meta466().credits===3000 && S.cargo465.items.length===0 && S.sale466.done')
    assert page.evaluate('cash466()') is False
    shot(page, 'sale')
    page.click('#saleContinue')
    page.evaluate('trade466()')
    assert page.locator('#tradeGo').count() == 0

def garage(page, ctx, size):
    page.evaluate("__test.reset(461);debugMeta466={credits:3000,owned:[],receipts:{},equipped:'pulse'};garage466()")
    shot(page, 'garage-before')
    assert page.locator('[data-weapon466="tesla"]').is_disabled()
    page.click('[data-weapon466="rail"]')
    assert page.evaluate("meta466().credits===500 && meta466().equipped==='rail'")
    page.click('[data-weapon466="pulse"]')
    page.click('[data-weapon466="rail"]')
    assert page.evaluate('meta466().credits===500')
    shot(page, 'garage')

def check(browser, fn, size):
    name = f'{fn.__name__}-{size[0]}'
    errors = []
    context = browser.new_context(viewport={'width':size[0],'height':size[1]}, device_scale_factor=1)
    page = context.new_page()
    page.set_default_timeout(10000)
    page.on('pageerror', lambda e: errors.append(str(e)))
    result = {'case':name, 'size':size, 'status':'failed', 'errors':errors}
    start = time.monotonic()
    try:
        ready(page)
        fn(page, context, size)
        assert not errors, errors
        result['status'] = 'passed'
    except Exception:
        result['trace'] = traceback.format_exc()
        try:
            shot(page, name + '-failure')
        except Exception:
            pass
    finally:
        result['seconds'] = round(time.monotonic()-start, 2)
        context.close()
    print(name, result['status'], flush=True)
    return result

report = {'browser':args.browser,'status':'blocked','cases':[], 'aaa_visual_score':None}
try:
    with sync_playwright() as pw:
        browser = getattr(pw,args.browser).launch(timeout=20000)
        try:
            for size in [(320,568),(390,844),(430,932),(1100,820)]:
                for fn in (home,combat):
                    report['cases'].append(check(browser,fn,size))
            for fn in (cargo,trade,garage):
                report['cases'].append(check(browser,fn,(390,844)))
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
