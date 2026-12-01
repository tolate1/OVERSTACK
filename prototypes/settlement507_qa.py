"""Capture the isolated art lab in browser; never run it against live save data."""
import argparse, json, traceback
from pathlib import Path
from functools import partial
from http.server import ThreadingHTTPServer,SimpleHTTPRequestHandler
from threading import Thread
from PIL import Image
from playwright.sync_api import sync_playwright

p=argparse.ArgumentParser()
p.add_argument('--browser',choices=['firefox','webkit'],required=True)
p.add_argument('--html',type=Path,required=True)
p.add_argument('--out',type=Path,required=True)
a=p.parse_args();a.out.mkdir(parents=True,exist_ok=True)
server=ThreadingHTTPServer(('127.0.0.1',0),partial(SimpleHTTPRequestHandler,directory=str(a.html.resolve().parent)))
Thread(target=server.serve_forever,daemon=True).start()
report={'browser':a.browser,'scope':'isolated art comparison','cases':[],'motion':[],'status':'failed'}
def capture(page,size,path):
    # Fixed viewport clip avoids the element-stability wait that timed out on
    # WebKit 503. Still check actual iframe bounds and dimensions.
    frame=page.locator('#preview')
    rect=frame.bounding_box()
    w,h=map(int,size.split('x'))
    assert rect and abs(rect['width']-w)<1 and abs(rect['height']-h)<1,rect
    clip={'x':round(rect['x']),'y':round(rect['y']),'width':w,'height':h}
    viewport=page.viewport_size
    assert clip['x']>=0 and clip['y']>=0 and clip['x']+w<=viewport['width'] and clip['y']+h<=viewport['height'],(clip,viewport)
    page.screenshot(path=str(path),clip=clip,timeout=60000)
    with Image.open(path) as im: assert im.size==(w,h),im.size
def hit(child,selector,min_height):
    r=child.locator(selector).evaluate("""e=>{const r=e.getBoundingClientRect(),at=document.elementFromPoint(r.x+r.width/2,r.y+r.height/2);return {h:r.height,w:r.width,x:r.x,y:r.y,hit:!!at&&(at===e||e.contains(at)),disabled:!!e.disabled}}""")
    assert r['h']>=min_height and r['w']>=44 and r['hit'] and not r['disabled'],(selector,r)
    return r
def begin_play(page,child):
    previous=child.evaluate('window.artLab507Metrics().trace?.id||0')
    page.click('#play')
    child.wait_for_function(f"(window.artLab507Metrics().trace?.id||0)>{previous}",timeout=5000)
    return previous
def play_and_wait(page,child):
    previous=begin_play(page,child)
    child.wait_for_function(f"window.artLab507Metrics().trace.id>{previous}&&window.artLab507Metrics().trace.reason==='complete'",timeout=5000)
    t=child.evaluate('window.artLab507Metrics().trace')
    samples=t['samples']
    assert samples and samples[0]['pose']==0 and samples[-1]['pose']==24 and samples[-1]['display']==3000,t
    assert all(x['pose']<=y['pose'] and x['display']<=y['display'] for x,y in zip(samples,samples[1:])),t
    assert samples[0]['phase']=='verify' and samples[-1]['phase']=='credit',t
    assert child.locator('.saleSkip496').is_hidden()
    assert child.locator('.saleAmount').inner_text()=='+3000'
    page.wait_for_function("document.querySelector('#pose').value==='24'")
    distinct=len({s['pose'] for s in samples})
    max_gap=max((b['t']-a['t'] for a,b in zip(samples,samples[1:])),default=0)
    assert distinct>=20 and max_gap<=100, (distinct,max_gap)
    return {'samples':samples,'elapsed_ms':t['end']-t['start'],'distinct_poses':distinct,'max_callback_gap_ms':max_gap,'note':'Synthetic CI RAF callback gate, not display FPS or device performance'}
try:
    with sync_playwright() as pw:
        browser=getattr(pw,a.browser).launch()
        try:
            context=browser.new_context(viewport={'width':1320,'height':1150},reduced_motion='no-preference',record_video_dir=str(a.out/'video'),record_video_size={'width':1320,'height':1150})
            page=context.new_page()
            errors=[]
            page.on('pageerror',lambda e: errors.append(str(e)))
            page.goto(f'http://127.0.0.1:{server.server_port}/{a.html.name}',wait_until='load',timeout=60000)
            page.wait_for_function("document.body.dataset.ready==='true'",timeout=60000)
            f=page.frame_locator('#preview')
            child=page.locator('#preview').element_handle().content_frame()
            child.wait_for_function("document.documentElement.dataset.lab507==='ready'")
            assert child.evaluate("()=>{try{localStorage.getItem('overstack.web.v1');return false}catch{return true}}"),'Storage sandbox absent'
            original=child.locator('.machineRender471').get_attribute('src')
            initial=child.evaluate('JSON.stringify({sale:S.sale466,cargo:S.cargo465,meta:meta466(),phase:S.phase,resume:S.resume})')
            assert child.evaluate("S.phase==='pause'&&S.resume==='exit'&&window.artLab507Metrics().attached")
            metrics=child.evaluate('window.artLab507Metrics()')
            assert metrics['frames']==25 and metrics['decodedRGBA']+384*384*4<=16*1024*1024,metrics
            assert all(w>=384 and h>=384 for w,h in metrics['dimensions'])
            assert metrics['atlas']==[1920,1920],metrics
            assert metrics['decodedRGBA']+metrics['canvasRGBA']==15335424,metrics
            report['frame_budget']=metrics
            for size in ['320x568','390x844','430x932','1100x820']:
                page.select_option('#size',size)
                w,h=map(int,size.split('x'))
                child.wait_for_function(f'innerWidth==={w}&&innerHeight==={h}')
                page.click('#old')
                child.wait_for_function("document.querySelector('.meta-sale')?.dataset.artlab507==='old'")
                assert child.locator('.machineRender471').get_attribute('src')==original
                assert child.locator('.saleConfirm').is_visible()
                assert child.locator('.machineRender471').is_visible()
                assert child.locator('.artCanvas507').is_hidden()
                capture(page,size,a.out/f'{size}-original.png')
                pixel_hashes=set()
                for pose in [0,12,24]:
                    page.locator('#pose').evaluate("(e,v)=>{e.value=String(v);e.dispatchEvent(new Event('input',{bubbles:true}))}",pose)
                    child.wait_for_function(f"document.querySelector('.meta-sale')?.dataset.artlab507==='new'&&document.querySelector('.meta-sale').dataset.pose507==='{pose}'")
                    canvas=child.locator('.artCanvas507')
                    assert canvas.evaluate(f"e=>e.dataset.pose==='{pose}'&&e.width>=384&&e.height>=384")
                    assert child.locator('.machineRender471').is_hidden()
                    assert child.locator('.settlementMachine467 > svg').first.is_hidden()
                    rect=child.evaluate("""()=>{const image=document.querySelector('.artCanvas507').getBoundingClientRect(),stage=document.querySelector('.saleStage').getBoundingClientRect(),amount=document.querySelector('.saleAmount').getBoundingClientRect();return {width:image.width,height:image.height,stage:stage.height,imageTop:image.top,imageBottom:image.bottom,amountTop:amount.top,amountBottom:amount.bottom,stageTop:stage.top,stageBottom:stage.bottom}}""")
                    assert rect['width']>0 and rect['height']>0
                    assert canvas.evaluate('e=>{const d=e.getContext("2d").getImageData(0,0,e.width,e.height).data;for(let i=3;i<d.length;i+=4)if(d[i]>128)return true;return false}'),'Empty rendered frame'
                    assert child.locator('.machineRender471').get_attribute('src')==original
                    assert child.locator('.saleConfirm').is_hidden()
                    assert child.locator('.meta-sale > small').inner_text()=='ТОРГОВЫЙ ТРАНСПОРТ / РАСЧЁТ'
                    panel=child.locator('.meta-sale')
                    layout=panel.evaluate("""e=>{const b=e.getBoundingClientRect(),c=e.querySelector('#saleContinue').getBoundingClientRect(),m=document.querySelector('#modal').getBoundingClientRect(),style=getComputedStyle(e);return {height:e.clientHeight,scroll:e.scrollHeight,viewport:innerHeight,bottom:b.bottom,top:b.top,modalTop:m.top,modalBottom:m.bottom,excessBottom:b.bottom-c.bottom-parseFloat(style.paddingBottom)-parseFloat(style.borderBottomWidth),buttonHeight:c.height,flexGrow:style.flexGrow}}""")
                    assert layout['scroll']<=layout['height']+2 and layout['bottom']<=layout['viewport']+1 and layout['top']>=-1, layout
                    # Not merely "visible": verify the action's hit target, flex
                    # behaviour and final content-to-panel padding.
                    assert abs(layout['excessBottom'])<=3 and layout['flexGrow']=='0',layout
                    assert abs((layout['top']-layout['modalTop'])-(layout['modalBottom']-layout['bottom']))<=4,layout
                    hit(child,'#saleContinue',44)
                    assert child.locator('.saleLedger').is_visible()
                    assert rect['imageTop']>=rect['stageTop']-1 and rect['amountBottom']<=rect['stageBottom']+1,rect
                    assert child.locator('.saleAmount').inner_text()=='+3000'
                    capture(page,size,a.out/f'{size}-pose-{pose:02}.png')
                    from hashlib import sha256
                    pixel_hashes.add(sha256(canvas.evaluate('e=>e.toDataURL()').encode('ascii')).hexdigest())
                    assert child.evaluate('window.artLab507Metrics().decodedRGBA+window.artLab507Metrics().canvasRGBA<=16*1024*1024')
                    report['cases'].append({'size':size,'pose':pose,'geometry':rect,'panel':layout})
                assert len(pixel_hashes)==3,'Canvas images do not change between poses'
                motion=play_and_wait(page,child)
                report['motion'].append({'size':size,**motion})
                # Receipt disclosure and action reachability at each width.
                summary=child.locator('.saleReceipt471 summary')
                hit(child,'.saleReceipt471 summary',44)
                summary.click()
                assert child.locator('.saleReceipt471').evaluate('e=>e.open')
                assert 'Энергомодуль' in child.locator('.receiptLines471').inner_text()
                child.locator('#saleContinue').scroll_into_view_if_needed()
                hit(child,'#saleContinue',44)
                summary.click()
                assert not child.locator('.saleReceipt471').evaluate('e=>e.open')
                # The actual failure of 504 happened on returning from the
                # receipt interaction to the outer controls. Assert the fixture
                # survives a genuine focus transfer, and also a real CTA click.
                page.click('#old')
                child.wait_for_function("document.querySelector('.meta-sale')?.dataset.artlab507==='old'")
                assert child.evaluate("S.phase==='pause'&&window.artLab507Metrics().attached")
                page.click('#new')
                child.wait_for_function("document.querySelector('.meta-sale')?.dataset.artlab507==='new'")
                child.locator('#saleContinue').click()
                child.wait_for_function("document.querySelector('.meta-sale')?.dataset.artlab507==='old'")
                page.wait_for_function("document.querySelector('#old').getAttribute('aria-pressed')==='true'")
                assert child.evaluate('JSON.stringify({sale:S.sale466,cargo:S.cargo465,meta:meta466(),phase:S.phase,resume:S.resume})')==initial
                assert not child.evaluate('window.__runtimeFault473===true')
            # Interrupt while genuinely active. No screenshot between probe and click.
            page.select_option('#size','390x844')
            child.wait_for_function('innerWidth===390&&innerHeight===844')
            # Reserve geometry before starting the short timeline. Exercise a
            # trusted mouse click, not a forced click or DOM .click(). The
            # old locator stability round trip could consume the entire 1.05s.
            page.click('#new')
            child.wait_for_function("document.querySelector('.meta-sale')?.dataset.artlab507==='new'")
            target=child.locator('.saleSkip496').evaluate("""e=>{const r=e.getBoundingClientRect();return {x:r.x+r.width/2,y:r.y+r.height/2,w:r.width,h:r.height}}""")
            assert target['w']>=44 and target['h']>=44,target
            iframe=page.locator('#preview').bounding_box()
            assert iframe,iframe
            previous=child.evaluate('window.artLab507Metrics().trace?.id||0')
            page.locator('#play').focus()
            page.mouse.move(iframe['x']+target['x'],iframe['y']+target['y'])
            page.keyboard.press('Enter')
            child.wait_for_function(f"window.artLab507Metrics().trace?.id>{previous}&&window.artLab507Metrics().trace.reason===null&&!document.querySelector('.saleSkip496').hidden",timeout=3000)
            # One live DOM probe: actual hit, separation, stable target.
            probe=child.evaluate("""()=>{const e=document.querySelector('.saleSkip496'),a=document.querySelector('.salePhase496').getBoundingClientRect(),b=e.getBoundingClientRect(),x=b.x+b.width/2,y=b.y+b.height/2,at=document.elementFromPoint(x,y);return {x,y,w:b.width,h:b.height,hit:at===e||e.contains(at),separate:a.right<=b.left||b.right<=a.left||a.bottom<=b.top||b.bottom<=a.top}}""")
            assert probe['hit'] and probe['separate'] and probe['w']>=44 and probe['h']>=44,probe
            assert abs(probe['x']-target['x'])<=1 and abs(probe['y']-target['y'])<=1,(target,probe)
            page.mouse.click(iframe['x']+probe['x'],iframe['y']+probe['y'])
            t=child.evaluate('window.artLab507Metrics().trace')
            assert t['reason']=='skip' and t['skipTrusted'] and 0<=t['skipAt']<1050,t
            report['trusted_skip_ms']=t['skipAt']
            assert child.evaluate("window.artLab507Metrics().trace.reason==='skip'")
            assert child.locator('.saleAmount').inner_text()=='+3000'
            assert child.locator('.saleSkip496').is_hidden()
            previous=begin_play(page,child)
            page.click('#old')
            child.wait_for_function(f"window.artLab507Metrics().trace.id>{previous}&&window.artLab507Metrics().trace.reason==='switch'")
            assert child.locator('.machineRender471').get_attribute('src')==original
            page.emulate_media(reduced_motion='reduce')
            previous=begin_play(page,child)
            child.wait_for_function(f"window.artLab507Metrics().trace.id>{previous}&&window.artLab507Metrics().trace.reason==='reduced'")
            assert child.locator('.saleAmount').inner_text()=='+3000'
            assert child.locator('.saleSkip496').is_hidden()
            assert child.evaluate('JSON.stringify({sale:S.sale466,cargo:S.cargo465,meta:meta466(),phase:S.phase,resume:S.resume})')==initial
            report['interruptions']=['skip','switch','reduced-motion']
            report['focus_fixture']=child.evaluate('window.artLab507Metrics()')
            assert report['focus_fixture']['blurCount']>0 and report['focus_fixture']['attached'] and report['focus_fixture']['fixturePhase']=='pause',report['focus_fixture']
            assert not errors,errors
            report['status']='passed'
        finally:
            # Capture cause and state before closing; do not silently retry.
            try:
                report['last_state']=child.evaluate("""()=>({phase:typeof S==='undefined'?null:S?.phase,screen:document.querySelector('#modal')?.dataset.screen,settlement:!!document.querySelector('.meta-sale'),metrics:window.artLab507Metrics?.(),runtime:window.__test?.stability473?.()})""")
                report['page_errors']=errors
                page.screenshot(path=str(a.out/'last-state.png'),timeout=10000)
            except Exception as diagnostic_error:
                report['diagnostics_error']=str(diagnostic_error)
            context.close()
            browser.close()
except Exception:
    report['trace']=traceback.format_exc()
finally:
    server.shutdown()
    (a.out/'report.json').write_text(json.dumps(report,indent=2,ensure_ascii=False),encoding='utf-8')
    print(json.dumps(report,indent=2,ensure_ascii=False))
raise SystemExit(0 if report['status']=='passed' else 1)
