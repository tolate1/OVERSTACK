"""Capture the isolated art lab in browser; never run it against live save data."""
import argparse, json, traceback
from pathlib import Path
from functools import partial
from http.server import ThreadingHTTPServer,SimpleHTTPRequestHandler
from threading import Thread
from playwright.sync_api import sync_playwright

p=argparse.ArgumentParser()
p.add_argument('--browser',choices=['firefox','webkit'],required=True)
p.add_argument('--html',type=Path,required=True)
p.add_argument('--out',type=Path,required=True)
a=p.parse_args();a.out.mkdir(parents=True,exist_ok=True)
server=ThreadingHTTPServer(('127.0.0.1',0),partial(SimpleHTTPRequestHandler,directory=str(a.html.resolve().parent)))
Thread(target=server.serve_forever,daemon=True).start()
report={'browser':a.browser,'scope':'isolated art comparison','cases':[],'status':'failed'}
try:
    with sync_playwright() as pw:
        browser=getattr(pw,a.browser).launch()
        try:
            page=browser.new_page(viewport={'width':1040,'height':1150},reduced_motion='no-preference')
            errors=[]
            page.on('pageerror',lambda e: errors.append(str(e)))
            page.goto(f'http://127.0.0.1:{server.server_port}/{a.html.name}',wait_until='load',timeout=60000)
            page.wait_for_function("document.body.dataset.ready==='true'",timeout=60000)
            f=page.frame_locator('#preview')
            child=page.locator('#preview').element_handle().content_frame()
            child.wait_for_function("document.documentElement.dataset.lab503==='ready'")
            assert child.evaluate("()=>{try{localStorage.getItem('overstack.web.v1');return false}catch{return true}}"),'Storage sandbox absent'
            original=child.locator('.machineRender471').get_attribute('src')
            initial=child.evaluate('JSON.stringify({sale:S.sale466,cargo:S.cargo465,meta:meta466()})')
            for size in ['320x568','390x844','430x932']:
                page.select_option('#size',size)
                w,h=map(int,size.split('x'))
                child.wait_for_function(f'innerWidth==={w}&&innerHeight==={h}')
                page.click('#old')
                child.wait_for_function("document.querySelector('.meta-sale').dataset.artlab503==='old'")
                assert child.locator('.machineRender471').get_attribute('src')==original
                assert child.locator('.saleConfirm').is_visible()
                page.locator('#preview').screenshot(path=str(a.out/f'{size}-original.png'))
                for pose in [0,12,24]:
                    page.locator('#pose').evaluate("(e,v)=>{e.value=String(v);e.dispatchEvent(new Event('input',{bubbles:true}))}",pose)
                    child.wait_for_function(f"document.querySelector('.meta-sale').dataset.artlab503==='new'&&document.querySelector('.meta-sale').dataset.pose503==='{pose}'")
                    child.locator('.machineRender471').evaluate('e=>e.decode()')
                    rect=child.evaluate("""()=>{const image=document.querySelector('.machineRender471').getBoundingClientRect(),stage=document.querySelector('.saleStage').getBoundingClientRect(),amount=document.querySelector('.saleAmount').getBoundingClientRect();return {width:image.width,height:image.height,stage:stage.height,imageTop:image.top,imageBottom:image.bottom,amountTop:amount.top,amountBottom:amount.bottom,stageTop:stage.top,stageBottom:stage.bottom}}""")
                    assert rect['width']>0 and rect['height']>0
                    assert child.locator('.machineRender471').evaluate('e=>e.naturalWidth>=384&&e.naturalHeight>=384')
                    assert child.locator('.saleConfirm').is_hidden()
                    assert child.locator('.meta-sale > small').inner_text()=='ТОРГОВЫЙ ТРАНСПОРТ / РАСЧЁТ'
                    panel=child.locator('.meta-sale')
                    layout=panel.evaluate("e=>({height:e.clientHeight,scroll:e.scrollHeight,viewport:innerHeight,bottom:e.getBoundingClientRect().bottom,top:e.getBoundingClientRect().top})")
                    assert layout['scroll']<=layout['height']+2 and layout['bottom']<=layout['viewport']+1 and layout['top']>=-1, layout
                    assert child.locator('#saleContinue').is_visible()
                    assert child.locator('.saleLedger').is_visible()
                    assert rect['imageTop']>=rect['stageTop']-1 and rect['amountBottom']<=rect['stageBottom']+1,rect
                    assert child.locator('.saleAmount').inner_text()=='+3000'
                    page.locator('#preview').screenshot(path=str(a.out/f'{size}-pose-{pose:02}.png'))
                    report['cases'].append({'size':size,'pose':pose,'geometry':rect,'panel':layout})
                page.click('#play')
                child.wait_for_function("document.querySelector('.meta-sale').dataset.pose503==='0'")
                child.wait_for_function("document.querySelector('.meta-sale').dataset.pose503==='24'",timeout=4000)
                assert child.evaluate('JSON.stringify({sale:S.sale466,cargo:S.cargo465,meta:meta466()})')==initial
                assert not child.evaluate('window.__runtimeFault473===true')
            assert not errors,errors
            report['status']='passed'
        finally:browser.close()
except Exception:
    report['trace']=traceback.format_exc()
finally:
    server.shutdown()
    (a.out/'report.json').write_text(json.dumps(report,indent=2,ensure_ascii=False),encoding='utf-8')
    print(json.dumps(report,indent=2,ensure_ascii=False))
raise SystemExit(0 if report['status']=='passed' else 1)
