"""Build an isolated comparison of the sealed 4.99 settlement screen and art study 503."""
from argparse import ArgumentParser
from pathlib import Path
from hashlib import sha256
from html import escape
from base64 import b64encode
import json
from io import BytesIO

SEALED = '81f372b9b0c31cf5e4b08f21fbfa2c27cdc92282670db4c5475ab1dde5b3e22c'
PATCH = r'''<style id="artLab507-style">
/* The generic #panel>section flex:1 was retaining full height in 503. */
#modal[data-screen="cargo465"] #panel>.meta-sale[data-artlab507="new"]{flex:0 1 auto;height:auto;min-height:0;max-height:calc(100dvh - 20px);margin:auto;gap:10px;overflow:auto;align-self:center}
.meta-sale[data-artlab507="new"]>.saleStage{border-radius:4px}
/* Reserve a 44px action strip above the art; the skip target never moves
   while the scene is playing, including the verify-to-release transition. */
.meta-sale[data-artlab507="new"] .saleSkip496{position:absolute;top:4px;right:4px;height:44px;min-height:44px;min-width:88px;font-size:12px;box-sizing:border-box}
.meta-sale[data-artlab507="new"] .salePhase496{top:4px;left:4px;max-width:calc(100% - 104px);max-height:44px;white-space:normal;line-height:1.25;box-sizing:border-box}
.meta-sale[data-artlab507="new"] .saleSkip496[hidden]{display:block!important;visibility:hidden!important;pointer-events:none!important}
.meta-sale[data-artlab507="new"] .saleReceipt471 summary{min-height:44px;align-items:center}
.meta-sale[data-artlab507="new"] #saleContinue:focus-visible,.meta-sale[data-artlab507="new"] .saleReceipt471 summary:focus-visible,.meta-sale[data-artlab507="new"] .saleSkip496:focus-visible{outline:2px solid #e6d3a6;outline-offset:-3px}
.meta-sale[data-artlab507="new"] .settlementMachine467{width:min(100%,330px);aspect-ratio:1/1;flex:none;max-height:none}
/* One persistent surface; decorative SVGs/images must never intercept input. */
.meta-sale[data-artlab507="new"] .settlementMachine467,.meta-sale[data-artlab507="new"] .settlementMachine467 *{pointer-events:none!important}
.meta-sale[data-artlab507="new"] .settlementMachine467>svg,.meta-sale[data-artlab507="new"] .machineRender471{display:none!important}
.artCanvas507{display:none}
.meta-sale[data-artlab507="new"] .artCanvas507{display:block;position:absolute;inset:0;width:100%;height:100%;object-fit:contain;pointer-events:none}
.meta-sale[data-artlab507="new"] .saleSkip496{z-index:20;pointer-events:auto!important}
.meta-sale[data-artlab507="new"] .salePhase496{z-index:19;pointer-events:none}
.meta-sale[data-artlab507="new"] .saleConfirm{display:none}
.meta-sale[data-artlab507="new"] #saleContinue{margin-top:0;flex:none}
.meta-sale[data-artlab507="new"] .saleReceipt471,.meta-sale[data-artlab507="new"] .saleLedger{flex:none}
.meta-sale[data-artlab507="new"] .saleToken466,.meta-sale[data-artlab507="new"] .settlementFx468{visibility:hidden!important}
.meta-sale[data-artlab507="new"] .saleStage{display:flex;flex:0 0 auto;flex-direction:column;justify-content:center;align-items:center;gap:0;min-height:0;overflow:hidden;padding:54px 4px 12px}
.meta-sale[data-artlab507="new"] .saleAmount{margin:-12px 0 0;position:relative;z-index:4;line-height:1.04}
@media(max-height:650px){.meta-sale[data-artlab507="new"] .settlementMachine467{width:min(100%,218px)}.meta-sale[data-artlab507="new"] .saleAmount{margin:-4px 0 0}}
</style><script id="artLab507-script">
(()=>{'use strict';
const descriptor=__FRAMES507__,atlas=new Image(),frameWidth=descriptor.width,frameHeight=descriptor.height,columns=5,frameCount=25;
atlas.src=descriptor.src;
if(!(Number.isInteger(frameWidth)&&Number.isInteger(frameHeight)&&frameWidth>=384&&frameHeight>=384))throw Error('Invalid atlas frame size');
// A synthetic, in-memory completed receipt. No cash, save, or production storage calls.
__test.reset(507);debugMeta466={credits:3000,owned:[],equipped:'pulse',receipts:{'lab507':3000}};
// A static presentation fixture, not a live exit-phase expedition. The sealed
// game registers window blur -> pause(); exit-phase would replace the mock
// settlement with the pause menu whenever focus goes back to outer lab controls.
// Keep the original pause handler and storage sandbox intact.
S.phase='pause';S.resume='exit';S.cargo465={items:[],pending:null,opened:[]};S.sale466={id:'lab507',amount:3000,active:false,done:true,manifest471:[{name:'Энергомодуль',kind:'rod',w:1,h:4,value:3000}]};
saleResult466();saleResult466(); // settle existing receipt presentation; replay only the prototype poses
const panel=document.querySelector('.meta-sale'),machine=panel.querySelector('.machineRender471'),amount=panel.querySelector('.saleAmount'),label=panel.querySelector('.salePhase496'),next=panel.querySelector('#saleContinue');
const original=machine.src,heading=panel.querySelector(':scope > small'),oldHeading=heading?.textContent,skip=panel.querySelector('.saleSkip496');
const surface=document.createElement('canvas');surface.className='artCanvas507';surface.setAttribute('aria-hidden','true');
machine.parentElement.append(surface);
const context=surface.getContext('2d',{alpha:true});if(!context)throw Error('Art lab requires Canvas2D');
let animation=0,mode='old',pose=24,trace=null,playId=0,blurCount=0,painted=-1,draws=0;
function paint(index){
 if(index===painted)return;
 if(!Number.isInteger(index)||index<0||index>=frameCount||!atlas.complete||atlas.naturalWidth!==frameWidth*columns||atlas.naturalHeight!==frameHeight*columns)throw Error('Invalid atlas pose '+index);
 if(surface.width!==frameWidth||surface.height!==frameHeight){surface.width=frameWidth;surface.height=frameHeight}
 // Copy the exact cell; no inter-cell sampling and no repeated data URI assignment.
 context.clearRect(0,0,surface.width,surface.height);
 context.drawImage(atlas,index%columns*frameWidth,Math.floor(index/columns)*frameHeight,frameWidth,frameHeight,0,0,frameWidth,frameHeight);
 painted=index;draws++;
 surface.dataset.pose=String(index)
}
window.addEventListener('blur',()=>{blurCount++});
const reduced=()=>matchMedia('(prefers-reduced-motion: reduce)').matches;
const finish=(reason='complete')=>{
 cancelAnimationFrame(animation);animation=0;show(24);label.textContent='КРЕДИТЫ СОХРАНЕНЫ';amount.textContent='+3000';skip.hidden=true;publish();
 if(trace&&trace.reason===null){trace.reason=reason;trace.end=performance.now()}
};
window.artLab507Metrics=()=>({trace:trace?structuredClone(trace):null,blurCount,fixturePhase:S.phase,attached:panel.isConnected,frames:frameCount,painted,draws,canvasRGBA:surface.width*surface.height*4,decodedRGBA:atlas.naturalWidth*atlas.naturalHeight*4,dimensions:Array.from({length:frameCount},()=>[frameWidth,frameHeight]),atlas:[atlas.naturalWidth,atlas.naturalHeight]});
next.textContent='Вернуться к сравнению';next.onclick=()=>select('old');
function cancel(reason='interrupted'){if(trace&&trace.reason===null)finish(reason);else{cancelAnimationFrame(animation);animation=0;skip.hidden=true}}
function publish(){parent.postMessage({lab507:true,mode,pose},'*')}
function show(i,notify=true){const index=Math.max(0,Math.min(24,Math.round(Number(i)||0))),changed=index!==pose;if(mode==='new')paint(index);pose=index;if(changed||panel.dataset.pose507!==String(pose))panel.dataset.pose507=String(pose);if(changed&&notify)publish()}
function select(m){cancel('switch');mode=m==='new'?'new':'old';panel.dataset.artlab507=mode;if(mode==='new')paint(pose);else if(machine.src!==original)machine.src=original;label.textContent='КРЕДИТЫ СОХРАНЕНЫ';amount.textContent='+3000';skip.hidden=true;if(heading)heading.textContent=mode==='new'?'ТОРГОВЫЙ ТРАНСПОРТ / РАСЧЁТ':oldHeading;publish()}
skip.onclick=e=>{if(trace&&trace.reason===null){trace.skipTrusted=e.isTrusted;trace.skipAt=performance.now()-trace.start;finish('skip')}};
function play(){
 select('new');
 trace={id:++playId,start:performance.now(),end:null,reason:null,samples:[]};
 if(reduced()){finish('reduced');return}
 skip.hidden=false;
 const start=trace.start;let lastPhase='',lastDisplay=-1;
 function tick(t){
  if(trace.reason!==null)return;
  if(reduced()){finish('reduced');return}
  const elapsed=Math.max(0,Math.min(1050,t-start));
  const phase=elapsed<250?'verify':elapsed<550?'release':'credit';
  const index=phase==='verify'?0:phase==='release'?10*(elapsed-250)/300:10+14*(elapsed-550)/500;
  const u=Math.max(0,(elapsed-550)/500);
  const display=Math.round(3000*(1-(1-u)**3));
  show(index,false);
  if(display!==lastDisplay){amount.textContent='+'+display;lastDisplay=display}
  if(phase!==lastPhase){label.textContent=phase==='verify'?'СДЕЛКА ПОДТВЕРЖДЕНА':phase==='release'?'ВЫДАЧА КРЕДИТОВ':'КРЕДИТЫ СОХРАНЕНЫ';lastPhase=phase}
  trace.samples.push({t:elapsed,pose,phase,display});
  if(elapsed>=1050)finish('complete');else animation=requestAnimationFrame(tick)
 }
 tick(start)
}
addEventListener('message',e=>{if(e.source!==parent||e.data?.lab507!==true)return;const d=e.data;if(d.action==='select')select(d.mode);else if(d.action==='pose'){cancel();select('new');show(d.pose)}else if(d.action==='play')play()});
addEventListener('pagehide',()=>cancel('pagehide'));document.addEventListener('visibilitychange',()=>{if(document.hidden)cancel('hidden')});
atlas.decode().then(()=>{
 if(atlas.naturalWidth!==frameWidth*columns||atlas.naturalHeight!==frameHeight*columns)throw Error('Atlas size mismatch');
 paint(24);select('old');document.documentElement.dataset.lab507='ready';parent.postMessage({lab507:true,ready:true},'*')
}).catch(error=>{document.documentElement.dataset.lab507='error';console.error(error)});
})();</script>'''

OUTER = r'''<!doctype html><html lang="ru"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>OVERSTACK — Art Lab 507</title><style>
*{box-sizing:border-box}body{margin:0;background:#101716;color:#e3e7dd;font:14px system-ui}header{position:sticky;top:0;background:#1a2522;z-index:1;padding:12px;display:flex;flex-wrap:wrap;gap:8px;align-items:center;border-bottom:1px solid #637267}header strong{margin-right:10px}button,select{font:inherit;background:#25342e;color:#e3e7dd;border:1px solid #637267;border-radius:4px;padding:8px 12px;cursor:pointer}button:disabled,input:disabled{opacity:.5}button[aria-pressed=true]{border-color:#d6c6a0;background:#495445}main{display:grid;place-items:start center;padding:16px;overflow:auto}iframe{display:block;border:0;background:#0d1413;max-width:none}small{color:#b4c0b6}input{width:125px;accent-color:#c5b88e}label{display:flex;align-items:center;gap:6px}#state{min-width:120px}
</style></head><body><header><strong>OVERSTACK / ART LAB 507</strong><button id="old" disabled aria-pressed="true">4.99</button><button id="new" disabled aria-pressed="false">Прототип 507</button><button id="play" disabled>Воспроизвести</button><label>Кадр <input id="pose" type="range" min="0" max="24" value="24" disabled></label><label>Экран <select id="size"><option value="390x844">390 × 844</option><option value="320x568">320 × 568</option><option value="430x932">430 × 932</option><option value="1100x820">1100 × 820</option></select></label><small id="state">Загрузка…</small></header><main><iframe id="preview" sandbox="allow-scripts" width="390" height="844" title="Изолированный игровой экран" srcdoc="__CHILD507__"></iframe></main><script>
const frame=document.getElementById('preview'),old=document.getElementById('old'),modern=document.getElementById('new'),play=document.getElementById('play'),pose=document.getElementById('pose'),state=document.getElementById('state');
function send(action,extra={}){frame.contentWindow.postMessage({lab507:true,action,...extra},'*')}
function select(mode){old.setAttribute('aria-pressed',String(mode==='old'));modern.setAttribute('aria-pressed',String(mode==='new'));send('select',{mode})}
old.onclick=()=>select('old');modern.onclick=()=>select('new');play.onclick=()=>{select('new');send('play')};pose.oninput=()=>{select('new');send('pose',{pose:Number(pose.value)})};document.getElementById('size').onchange=e=>{const [w,h]=e.target.value.split('x');frame.width=w;frame.height=h};
addEventListener('message',e=>{if(e.source!==frame.contentWindow||!e.data?.lab507)return;const d=e.data;
 if(d.mode==='old'||d.mode==='new'){old.setAttribute('aria-pressed',String(d.mode==='old'));modern.setAttribute('aria-pressed',String(d.mode==='new'))}
 if(Number.isInteger(d.pose)&&d.pose>=0&&d.pose<=24)pose.value=String(d.pose);
 if(d.ready){for(const b of [old,modern,play,pose])b.disabled=false;state.textContent='Тестовые 3000 кредитов';document.body.dataset.ready='true'}
});
</script></body></html>'''

def build(source, poses, output):
    raw=source.read_bytes()
    if sha256(raw).hexdigest()!=SEALED:
        raise ValueError('Not the exact sealed 4.99 game HTML')
    frames=[poses/f'pose-{i:02}.png' for i in range(25)]
    if any(not p.is_file() for p in frames): raise ValueError('Missing prototype frames')
    from PIL import Image
    sizes=[]
    for p in frames:
        with Image.open(p) as im: im.verify()
        with Image.open(p) as im: sizes.append(im.size)
    if len(set(sizes))!=1: raise ValueError('Frame dimensions differ')
    if min(sizes[0])<384: raise ValueError('Prototype frames must be at least 384px')
    rgba=sum(w*h*4 for w,h in sizes)
    surface_rgba=sizes[0][0]*sizes[0][1]*4
    if rgba+surface_rgba>16*1024*1024: raise ValueError(f'Prototype exceeds nominal 16 MiB frame and surface budget: {rgba+surface_rgba}')
    print(f'Frame budget: {rgba} nominal decoded RGBA bytes + {surface_rgba} surface bytes, {sum(p.stat().st_size for p in frames)} PNG bytes (not measured process memory)')
    width,height=sizes[0]
    atlas=Image.new('RGBA',(width*5,height*5))
    for i,frame in enumerate(frames):
        with Image.open(frame) as im:
            cell=im.convert('RGBA')
            atlas.paste(cell,((i%5)*width,(i//5)*height))
    # Verify a lossless tile-by-tile reconstruction before embedding.
    buffer=BytesIO()
    atlas.save(buffer,format='PNG',compress_level=6)
    packed=buffer.getvalue()
    with Image.open(BytesIO(packed)) as packed_image:
        for i,frame in enumerate(frames):
            x,y=i%5*width,i//5*height
            with Image.open(frame) as im:
                if packed_image.crop((x,y,x+width,y+height)).tobytes()!=im.convert('RGBA').tobytes():
                    raise ValueError(f'Atlas pixel mismatch at {i}')
    data={'src':'data:image/png;base64,'+b64encode(packed).decode('ascii'),'width':width,'height':height}
    print(f'Atlas {width*5}x{height*5}: {len(packed)} PNG bytes, verified all 25 cells')
    child=raw.decode('utf-8')
    if child.count('</body>')!=1: raise ValueError('Unexpected source structure')
    child=child.replace('</body>',PATCH.replace('__FRAMES507__',json.dumps(data,separators=(',',':')))+'\n</body>')
    output.parent.mkdir(parents=True,exist_ok=True)
    output.write_text(OUTER.replace('__CHILD507__',escape(child,quote=True)),encoding='utf-8')
    print(f'{output}: {len(frames)} frames at {sizes[0]}, {output.stat().st_size} bytes, sealed {SEALED}')

if __name__=='__main__':
    p=ArgumentParser();p.add_argument('--source',type=Path,required=True);p.add_argument('--poses',type=Path,required=True);p.add_argument('--out',type=Path,required=True);a=p.parse_args();build(a.source,a.poses,a.out)
