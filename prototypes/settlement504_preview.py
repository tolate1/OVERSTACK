"""Build an isolated comparison of the sealed 4.99 settlement screen and art study 503."""
from argparse import ArgumentParser
from pathlib import Path
from hashlib import sha256
from html import escape
from base64 import b64encode
import json

SEALED = '81f372b9b0c31cf5e4b08f21fbfa2c27cdc92282670db4c5475ab1dde5b3e22c'
PATCH = r'''<style id="artLab504-style">
/* The generic #panel>section flex:1 was retaining full height in 503. */
#modal[data-screen="cargo465"] #panel>.meta-sale[data-artlab504="new"]{flex:0 1 auto;height:auto;min-height:0;max-height:calc(100dvh - 20px);margin:auto;gap:10px;overflow:auto;align-self:center}
.meta-sale[data-artlab504="new"]>.saleStage{border-radius:4px}
.meta-sale[data-artlab504="new"] .saleSkip496{min-height:36px;font-size:12px}
.meta-sale[data-artlab504="new"] .saleSkip496[hidden]{display:none!important}
.meta-sale[data-artlab504="new"] #saleContinue:focus-visible,.meta-sale[data-artlab504="new"] .saleReceipt471 summary:focus-visible,.meta-sale[data-artlab504="new"] .saleSkip496:focus-visible{outline:2px solid #e6d3a6;outline-offset:-3px}
.meta-sale[data-artlab504="new"] .settlementMachine467{width:min(100%,330px);aspect-ratio:1/1;flex:none;max-height:none}
.meta-sale[data-artlab504="new"] .machineRender471{inset:0;width:100%;height:100%;object-fit:contain;filter:drop-shadow(0 3px 4px #0007)}
.meta-sale[data-artlab504="new"] .saleConfirm{display:none}
.meta-sale[data-artlab504="new"] #saleContinue{margin-top:0;flex:none}
.meta-sale[data-artlab504="new"] .saleReceipt471,.meta-sale[data-artlab504="new"] .saleLedger{flex:none}
.meta-sale[data-artlab504="new"] .saleToken466,.meta-sale[data-artlab504="new"] .settlementFx468{visibility:hidden!important}
.meta-sale[data-artlab504="new"] .saleStage{display:flex;flex:0 0 auto;flex-direction:column;justify-content:center;align-items:center;gap:0;min-height:0;overflow:hidden;padding:28px 4px 12px}
.meta-sale[data-artlab504="new"] .saleAmount{margin:-12px 0 0;position:relative;z-index:4;line-height:1.04}
@media(max-height:650px){.meta-sale[data-artlab504="new"] .settlementMachine467{width:min(100%,218px)}.meta-sale[data-artlab504="new"] .saleAmount{margin:-4px 0 0}}
</style><script id="artLab504-script">
(()=>{'use strict';
const images=__FRAMES504__, frames=images.map(src=>{const img=new Image();img.src=src;return img});
// A synthetic, in-memory completed receipt. No cash, save, or production storage calls.
__test.reset(504);debugMeta466={credits:3000,owned:[],equipped:'pulse',receipts:{'lab504':3000}};
S.phase='exit';S.cargo465={items:[],pending:null,opened:[]};S.sale466={id:'lab504',amount:3000,active:false,done:true,manifest471:[{name:'Энергомодуль',kind:'rod',w:1,h:4,value:3000}]};
saleResult466();saleResult466(); // settle existing receipt presentation; replay only the prototype poses
const panel=document.querySelector('.meta-sale'),machine=panel.querySelector('.machineRender471'),amount=panel.querySelector('.saleAmount'),label=panel.querySelector('.salePhase496'),next=panel.querySelector('#saleContinue');
const original=machine.src,heading=panel.querySelector(':scope > small'),oldHeading=heading?.textContent,skip=panel.querySelector('.saleSkip496');
let animation=0,mode='old',pose=24,trace=null;
const reduced=()=>matchMedia('(prefers-reduced-motion: reduce)').matches;
const finish=(reason='complete')=>{
 cancelAnimationFrame(animation);animation=0;show(24);label.textContent='КРЕДИТЫ СОХРАНЕНЫ';amount.textContent='+3000';skip.hidden=true;
 if(trace&&trace.reason===null){trace.reason=reason;trace.end=performance.now()}
};
window.artLab504Metrics=()=>({trace:trace?structuredClone(trace):null,frames:frames.length,decodedRGBA:frames.reduce((n,i)=>n+i.naturalWidth*i.naturalHeight*4,0),dimensions:frames.map(i=>[i.naturalWidth,i.naturalHeight])});
next.textContent='Вернуться к сравнению';next.onclick=()=>select('old');
function cancel(reason='interrupted'){if(trace&&trace.reason===null)finish(reason);else{cancelAnimationFrame(animation);animation=0;skip.hidden=true}}
function show(i){const index=Math.max(0,Math.min(24,Math.round(Number(i)||0)));if(mode==='new'&&(pose!==index||machine.src!==frames[index].src))machine.src=frames[index].src;pose=index;panel.dataset.pose504=String(pose)}
function select(m){cancel('switch');mode=m==='new'?'new':'old';panel.dataset.artlab504=mode;machine.src=mode==='new'?frames[pose].src:original;label.textContent='КРЕДИТЫ СОХРАНЕНЫ';amount.textContent='+3000';skip.hidden=true;if(heading)heading.textContent=mode==='new'?'ТОРГОВЫЙ ТРАНСПОРТ / РАСЧЁТ':oldHeading}
skip.onclick=()=>finish('skip');
function play(){
 select('new');
 trace={start:performance.now(),end:null,reason:null,samples:[]};
 if(reduced()){finish('reduced');return}
 skip.hidden=false;
 const start=trace.start;
 function tick(t){
  if(trace.reason!==null)return;
  if(reduced()){finish('reduced');return}
  const elapsed=Math.max(0,Math.min(1050,t-start));
  const phase=elapsed<250?'verify':elapsed<550?'release':'credit';
  const index=phase==='verify'?0:phase==='release'?10*(elapsed-250)/300:10+14*(elapsed-550)/500;
  const u=Math.max(0,(elapsed-550)/500);
  const display=Math.round(3000*(1-(1-u)**3));
  show(index);amount.textContent='+'+display;
  label.textContent=phase==='verify'?'СДЕЛКА ПОДТВЕРЖДЕНА':phase==='release'?'ВЫДАЧА КРЕДИТОВ':'КРЕДИТЫ СОХРАНЕНЫ';
  trace.samples.push({t:elapsed,pose,phase,display});
  if(elapsed>=1050)finish('complete');else animation=requestAnimationFrame(tick)
 }
 tick(start)
}
addEventListener('message',e=>{if(e.source!==parent||e.data?.lab504!==true)return;const d=e.data;if(d.action==='select')select(d.mode);else if(d.action==='pose'){cancel();select('new');show(d.pose)}else if(d.action==='play')play()});
addEventListener('pagehide',()=>cancel('pagehide'));document.addEventListener('visibilitychange',()=>{if(document.hidden)cancel('hidden')});
Promise.all(frames.map(i=>i.decode())).then(()=>{select('old');document.documentElement.dataset.lab504='ready';parent.postMessage({lab504:true,ready:true},'*')},error=>{document.documentElement.dataset.lab504='error';console.error(error)});
})();</script>'''

OUTER = r'''<!doctype html><html lang="ru"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>OVERSTACK — Art Lab 504</title><style>
*{box-sizing:border-box}body{margin:0;background:#101716;color:#e3e7dd;font:14px system-ui}header{position:sticky;top:0;background:#1a2522;z-index:1;padding:12px;display:flex;flex-wrap:wrap;gap:8px;align-items:center;border-bottom:1px solid #637267}header strong{margin-right:10px}button,select{font:inherit;background:#25342e;color:#e3e7dd;border:1px solid #637267;border-radius:4px;padding:8px 12px;cursor:pointer}button:disabled,input:disabled{opacity:.5}button[aria-pressed=true]{border-color:#d6c6a0;background:#495445}main{display:grid;place-items:start center;padding:16px;overflow:auto}iframe{display:block;border:0;background:#0d1413;max-width:none}small{color:#b4c0b6}input{width:125px;accent-color:#c5b88e}label{display:flex;align-items:center;gap:6px}#state{min-width:120px}
</style></head><body><header><strong>OVERSTACK / ART LAB 504</strong><button id="old" disabled aria-pressed="true">4.99</button><button id="new" disabled aria-pressed="false">Прототип 504</button><button id="play" disabled>Воспроизвести</button><label>Кадр <input id="pose" type="range" min="0" max="24" value="24" disabled></label><label>Экран <select id="size"><option value="390x844">390 × 844</option><option value="320x568">320 × 568</option><option value="430x932">430 × 932</option><option value="1100x820">1100 × 820</option></select></label><small id="state">Загрузка…</small></header><main><iframe id="preview" sandbox="allow-scripts" width="390" height="844" title="Изолированный игровой экран" srcdoc="__CHILD504__"></iframe></main><script>
const frame=document.getElementById('preview'),old=document.getElementById('old'),modern=document.getElementById('new'),play=document.getElementById('play'),pose=document.getElementById('pose'),state=document.getElementById('state');
function send(action,extra={}){frame.contentWindow.postMessage({lab504:true,action,...extra},'*')}
function select(mode){old.setAttribute('aria-pressed',String(mode==='old'));modern.setAttribute('aria-pressed',String(mode==='new'));send('select',{mode})}
old.onclick=()=>select('old');modern.onclick=()=>select('new');play.onclick=()=>{select('new');send('play')};pose.oninput=()=>{select('new');send('pose',{pose:Number(pose.value)})};document.getElementById('size').onchange=e=>{const [w,h]=e.target.value.split('x');frame.width=w;frame.height=h};
addEventListener('message',e=>{if(e.source!==frame.contentWindow||!e.data?.lab504||!e.data.ready)return;for(const b of [old,modern,play,pose])b.disabled=false;state.textContent='Тестовые 3000 кредитов';document.body.dataset.ready='true'});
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
    if rgba>16*1024*1024: raise ValueError(f'Prototype exceeds nominal 16 MiB frame budget: {rgba}')
    print(f'Frame budget: {rgba} nominal decoded RGBA bytes, {sum(p.stat().st_size for p in frames)} PNG bytes (not measured process memory)')
    data=['data:image/png;base64,'+b64encode(p.read_bytes()).decode('ascii') for p in frames]
    child=raw.decode('utf-8')
    if child.count('</body>')!=1: raise ValueError('Unexpected source structure')
    child=child.replace('</body>',PATCH.replace('__FRAMES504__',json.dumps(data,separators=(',',':')))+'\n</body>')
    output.parent.mkdir(parents=True,exist_ok=True)
    output.write_text(OUTER.replace('__CHILD504__',escape(child,quote=True)),encoding='utf-8')
    print(f'{output}: {len(frames)} frames at {sizes[0]}, {output.stat().st_size} bytes, sealed {SEALED}')

if __name__=='__main__':
    p=ArgumentParser();p.add_argument('--source',type=Path,required=True);p.add_argument('--poses',type=Path,required=True);p.add_argument('--out',type=Path,required=True);a=p.parse_args();build(a.source,a.poses,a.out)
