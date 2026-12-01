/* OVERSTACK 5.07 — canonical two-inventory salvage controller.
 * Only new runs opt in; legacy saves remain on their existing controller.
 * All item ownership mutations are synchronous, validated, and durable before FX.
 */
(()=>{
'use strict';
const FAMILY={
 supply:{name:'Контейнер снабжения',w:3,h:3,n:3,color:'#99a99a'},
 industrial:{name:'Промышленный контейнер',w:4,h:3,n:4,color:'#a0b7bc'},
 sealed:{name:'Герметичный контейнер',w:4,h:4,n:5,color:'#c4ad79'},
 boss:{name:'Груз босса',w:5,h:4,n:6,color:'#c09278'}
};
// Four real low-value industrial components, independently authored as
// meshes. The existing six types remain the primary roll with full prices.
const CATALOG=[
 {name:'Крепёж',w:1,h:1,value:8,rarity:0,art:'chip',kind467:'fastener507'},
 {name:'Предохранитель',w:1,h:1,value:12,rarity:0,art:'chip',kind467:'fuse507'},
 {name:'Разъём',w:1,h:1,value:16,rarity:0,art:'chip',kind467:'connector507'},
 {name:'Кабельный жгут',w:1,h:2,value:18,rarity:0,art:'servo',kind467:'cable507'}
];
const BAKED=__SALVAGE507_ART__;
const crateImages={},itemImages={};
for(const [id,p] of Object.entries(BAKED.crates)){
 const body=new Image(),lid=new Image();body.src='data:image/png;base64,'+p.body;lid.src='data:image/png;base64,'+p.lid;
 crateImages[id]={...p,body,lid}
}
for(const [id,p] of Object.entries(BAKED.items)){
 const uri='data:image/png;base64,'+p.png,image=new Image();image.src=uri;itemImages[id]={image,bounds:p.bounds,uri}
}
const oldWorld=window.worldSalvage495;window.worldSalvage495=kind=>itemImages[kind]||oldWorld?.(kind);
const oldArt=window.lootArt471;window.lootArt471=(p,kind)=>{
 const a=itemImages[kind];if(!a)return oldArt?.(p,kind);
 const b=a.bounds,turn=kind==='cable507'&&p.w>p.h,view=(turn?[160-b[1]-b[3],b[0],b[3],b[2]]:b).join(' ');
 return '<svg class="loot467-art" viewBox="'+view+'" aria-hidden="true"><g transform="'+(turn?'rotate(90 80 80)':'')+'"><image width="160" height="160" href="'+a.uri+'"/></g></svg>'
};
const RARITY=['Обычный','Необычный','Редкий','Легендарный'];
const TINT=['#a4b3ad','#7eae8b','#b5a0d4','#dfbe7c'];
const reduced=()=>matchMedia('(prefers-reduced-motion: reduce)').matches;
const mode=run=>run?.salvage507?.version===1;
const state=run=>mode(run)&&run.salvage507.crate?.room===run.room?run.salvage507.crate:null;
const total=items=>items.reduce((n,p)=>n+p.value,0);
const occupancy=items=>items.reduce((n,p)=>n+p.w*p.h,0);
const own=(o,k)=>Object.hasOwn(o,k);
function generator(s,room){
 let x=(Math.imul((s^0x6ab4d137)>>>0,0x9e3779b1)^Math.imul(room,0x85ebca6b))>>>0;
 return ()=>{x=(Math.imul(x,1664525)+1013904223)>>>0;return x/4294967296}
}
function fits(items,p,w,h){
 return Number.isInteger(p.x)&&Number.isInteger(p.y)&&p.x>=0&&p.y>=0&&p.x+p.w<=w&&p.y+p.h<=h&&
 !items.some(q=>q.id!==p.id&&p.x<q.x+q.w&&p.x+p.w>q.x&&p.y<q.y+q.h&&p.y+p.h>q.y)
}
function slot(items,p,w,h,rotate=true){
 for(const turned of (rotate&&p.w!==p.h?[false,true]:[false])){
  const q={...p,w:turned?p.h:p.w,h:turned?p.w:p.h};
  for(let y=0;y<h;y++)for(let x=0;x<w;x++){const candidate={...q,x,y};if(fits(items,candidate,w,h))return candidate}
 }
 return null
}
function generate(s,room,boss=false){
 const rng=generator(s,room),primary=Cargo465.roll(s,room);
 let family=boss?'boss':room===1?'supply':rng()<.28?'sealed':rng()<.55?'industrial':'supply';
 if(primary.w>FAMILY[family].w||primary.h>FAMILY[family].h)family='sealed';
 // Keep the full original primary value. Small additional items are a new
 // reward distribution and deliberately limited to low-value components.
 // This is a first-pass economy, not a claim of equivalent bankable yield.
 const f=FAMILY[family],id='sector-'+room+'-cache',items=[];
 const add=(p)=>{const q=slot(items,{...p,id:id+'-'+items.length},f.w,f.h);if(q)items.push(q);return !!q};
 add(primary);
 for(let i=1;i<f.n;i++){
  const p=CATALOG[Math.floor(rng()*CATALOG.length)];
  if(!add(p)){
   if(!add(CATALOG[0]))break
  }
 }
 const spots=[[W*.24,H*.30],[W*.76,H*.30],[W*.24,H*.56],[W*.76,H*.56],[W*.50,H*.23]];
 const [x,y]=spots[Math.floor(rng()*spots.length)];
 return {id,room,family,x,y,w:f.w,h:f.h,opened:false,items,revealed:[],identified:0}
}
function validGrid(items,w,h){
 if(!Array.isArray(items)||items.length>w*h)return false;
 const ids=new Set();
 for(const p of items){
  if(!p||!validCargo473([],p,[])||ids.has(p.id)||!fits(items,p,w,h))return false;
  ids.add(p.id)
 }
 return Number.isSafeInteger(total(items))
}
function validRun(run){
 if(run.salvage507===undefined)return true;
 const v=run.salvage507;if(!v||v.version!==1||!Array.isArray(v.tradeHistory)||v.tradeHistory.length>10000||!v.tradeHistory.every(p=>p&&typeof p.id==='string'&&Number.isInteger(p.room)&&p.room>0&&p.room<=run.room&&Number.isSafeInteger(p.amount)&&p.amount>0))return false;
 if(new Set(v.tradeHistory.map(p=>p.id)).size!==v.tradeHistory.length)return false;
 if(run.loot474||run.cargo465?.pending)return false;
 const z=v.crate;if(z===null)return true;
 if(!z||!own(FAMILY,z.family)||z.w!==FAMILY[z.family].w||z.h!==FAMILY[z.family].h||!Number.isInteger(z.room)||z.room<1||z.room>run.room||z.id!=='sector-'+z.room+'-cache'||!Number.isFinite(z.x)||!Number.isFinite(z.y)||z.x<0||z.x>W||z.y<0||z.y>H||typeof z.opened!=='boolean'||!validGrid(z.items,z.w,z.h)||!Array.isArray(z.revealed)||z.revealed.some(x=>typeof x!=='string')||new Set(z.revealed).size!==z.revealed.length||!Number.isInteger(z.identified)||z.identified<0||z.identified>z.revealed.length)return false;
 const c=run.cargo465;if(c?.pending||run.loot474)return false;
 if(c?.items?.some(p=>z.items.some(q=>p.id===q.id)))return false;
 if(!z.opened&&(z.revealed.length||z.identified))return false;
 return true
}
function startFields(){return debug?{}:{salvage507:{version:1,crate:null,tradeHistory:[]}}}
function enter(run,s){
 if(!mode(run))return;
 if(run.sale466?.done&&!run.sale466.active){
  const sale=run.sale466;
  if(!sale.aborted508&&!run.salvage507.tradeHistory.some(p=>p.id===sale.id))run.salvage507.tradeHistory.push({id:sale.id,room:run.salvage507.crate?.room||Math.max(1,run.room-1),amount:sale.amount});
  delete run.sale466
 }
 run.salvage507.crate=type(run.room)==='shop'?null:generate(s,run.room,type(run.room)==='boss');
 delete run.loot474;release();opening=null
}
// The actual battle route skips shops 3/7/11/15, so the guaranteed
// encounter is the preceding cleared fight, not an inaccessible shop.
function trader(run){
 if(!mode(run)||run.phase!=='exit'||run.sale466||![2,6,10,14].includes(run.room%16||16))return null;
 const z=state(run);
 return {x:z?.x<W*.5?W*.75:W*.25,y:H*.30,room:run.room}
}
function hasContractBonus(run){
 return mode(run)&&run.salvage507.tradeHistory.some(s=>Object.hasOwn(meta466().receipts,'contract506:'+run.contract506+':'+s.id))
}
function previousBonus(run){
 if(!mode(run))return 0;
 const receipts=meta466().receipts;
 return run.salvage507.tradeHistory.reduce((n,s)=>n+(receipts['contract506:'+run.contract506+':'+s.id]||0),0)
}
let opening=null,pilot=null,flight=null,workspace=null;
const clearView=()=>mode(S)&&S.phase==='exit'&&!feedPreviewDrawing&&$('#modal').hidden&&!feedSettling;
const closeTo=(z,r=59)=>Math.hypot(S.x-z.x,S.y-z.y)<=r;
const crateButton=document.createElement('button'),merchantButton=document.createElement('button');
for(const [b,kind] of [[crateButton,'crate'],[merchantButton,'merchant']]){
 b.type='button';b.hidden=true;b.className='world507';b.dataset.loot474=kind;b.setAttribute('aria-label',kind==='crate'?'Подлететь к контейнеру':'Подлететь к торговцу');$('#game').append(b)
}
function release(){
 if(pilot){const id=pilot.id;pilot=null;try{if(cv.hasPointerCapture(id))cv.releasePointerCapture(id)}catch{}}
 flight=null
}
function projectButton(b,z,label,near){
 b.hidden=!z;if(!z)return;
 const r=cv.getBoundingClientRect(),g=$('#game').getBoundingClientRect(),fit=dnaFit(r.width,r.height);
 b.style.left=(r.left-g.left+fit.ox+z.x*fit.fit)+'px';
 b.style.top=(r.top-g.top+fit.oy+z.y*fit.fit)+'px';
 b.dataset.near=String(near);b.dataset.label=label;b.setAttribute('aria-label',near?label:'Подлететь: '+label);
 if(b.textContent!=='')b.textContent=''
}
function updateButtons(){
 if(!clearView()){crateButton.hidden=merchantButton.hidden=true;return}
 const z=state(S),t=trader(S);
 projectButton(crateButton,z&&(!z.opened||z.items.length)?z:null,opening?'Пропустить':z?.opened?'Груз':'Открыть',!!z&&closeTo(z));
 projectButton(merchantButton,t,'Торговля',!!t&&closeTo(t,75))
}
function approach(z,kind){
 release();if(!z)return;
 if(closeTo(z,kind==='merchant'?75:59)){interact(kind);return}
 flight={run:S,z,kind}
}
function interact(kind){
 if(!clearView())return;
 if(opening&&kind==='merchant')return;
 if(kind==='merchant'){
  const t=trader(S);if(t&&closeTo(t,75)){release();trade466()}else if(t)approach(t,kind);return
 }
 const z=state(S);if(!z)return;
 if(opening?.run===S){opening=null;openWorkspace(z,()=>{modal(false);hud()});return}
 if(!closeTo(z)){approach(z,'crate');return}
 release();
 if(z.opened){openWorkspace(z,()=>{modal(false);hud()});return}
 z.opened=true;
 if(!save()){z.opened=false;return}
 mirrorRun473();
 if(reduced()){window.cargoCue473?.('seat486');openWorkspace(z,()=>{modal(false);hud()});return}
 opening={run:S,z,start:performance.now(),hinge:false};
 window.cargoCue473?.('latch486')
}
crateButton.onclick=()=>interact('crate');merchantButton.onclick=()=>interact('merchant');
function tickSalvage(dt){
 if(!clearView()){release();opening=null;return}
 if(opening){
  if(opening.run!==S||opening.z!==state(S)){opening=null;return}
  const age=performance.now()-opening.start;
  if(age>=120&&!opening.hinge){opening.hinge=true;if(age<530)window.cargoCue473?.('hinge486')}
  if(age>=620){const z=opening.z;opening=null;if(age<900)window.cargoCue473?.('seat486');openWorkspace(z,()=>{modal(false);hud()})}
  return
 }
 let x=(keys.has('d')||keys.has('ArrowRight')?1:0)-(keys.has('a')||keys.has('ArrowLeft')?1:0),y=(keys.has('s')||keys.has('ArrowDown')?1:0)-(keys.has('w')||keys.has('ArrowUp')?1:0);
 if(pilot?.run===S){x=(pilot.x-pilot.ox)/40;y=(pilot.y-pilot.oy)/40}
 if(Math.hypot(x,y)>.12)flight=null;
 else if(flight?.run===S){
  const {z,kind}=flight,r=kind==='merchant'?70:54;
  if(closeTo(z,r)){flight=null;save();return}
  x=z.x-S.x;y=z.y-S.y
 }
 const len=Math.hypot(x,y);
 if(len>.12){const speed=hero().speed*(1+.08*n('stride'));S.dx=x/len;S.dy=y/len;S.x=clamp(S.x+x/Math.max(1,len)*speed*dt,12,W-12);S.y=clamp(S.y+y/Math.max(1,len)*speed*dt,12,H-12)}
}
const tick0=tick;tick=function(dt){const result=tick0(dt);if(mode(S))tickSalvage(dt);return result};
const manual0=window.manualLoot475;window.manualLoot475=target=>target===cv&&clearView()||manual0?.(target);
const down0=cv.onpointerdown,move0=cv.onpointermove,up0=cv.onpointerup,cancel0=cv.onpointercancel;
cv.onpointerdown=e=>{
 if(!clearView())return down0?.call(cv,e);
 if(opening||pilot||e.button!==0||e.isPrimary===false)return;
 e.preventDefault();e.stopPropagation();release();const p=point(e);
 try{cv.setPointerCapture(e.pointerId)}catch{return}
 pilot={run:S,id:e.pointerId,x:p.x,y:p.y,ox:p.x,oy:p.y}
};
cv.onpointermove=e=>{if(pilot?.id===e.pointerId){e.preventDefault();Object.assign(pilot,point(e));return}return move0?.call(cv,e)};
cv.onpointerup=e=>{if(pilot?.id===e.pointerId){release();save();return}return up0?.call(cv,e)};
cv.onpointercancel=e=>{if(pilot?.id===e.pointerId){release();return}return cancel0?.call(cv,e)};
cv.addEventListener('lostpointercapture',e=>{if(pilot?.id===e.pointerId)release()});
for(const event of ['blur','resize','pagehide'])window.addEventListener(event,release);
document.addEventListener('visibilitychange',()=>{if(document.hidden)release()});
document.addEventListener('keydown',e=>{
 if(e.repeat||!clearView()||e.key.toLowerCase()!=='e')return;
 const z=state(S),t=trader(S);if(!z&&!t)return;
 e.preventDefault();interact(t&&closeTo(t,75)&&(!z||!closeTo(z))?'merchant':'crate')
});
function paintCrate(g,z){
 // Authored world-space top view: grounded foot, body, metal ribs, latch,
 // and a lid sliding back along its rail. No isometric sprite over the floor.
 const f=FAMILY[z.family],w=z.w*7+25,h=z.h*7+12;
 let open=z.opened?1:0;
 if(opening?.z===z)open=Math.max(0,Math.min(1,(performance.now()-opening.start-120)/390));
 g.save();try{
  g.translate(z.x,z.y);
  const a=crateImages[z.family];
  if(a?.body.complete&&a.body.naturalWidth&&a.lid.complete&&a.lid.naturalWidth){
   const size=a.size,ax=-a.origin[0]*size,ay=-a.origin[1]*size,dx=a.offset[0]*size*open,dy=a.offset[1]*size*open;
   // Same world-light direction for all crate families; dense foot and
   // soft ambient shadow stay anchored to the body, not the lid.
   g.fillStyle='#04080685';g.beginPath();g.ellipse(4,5,a.footprint[0]*7.3,a.footprint[1]*6.4,0,0,TAU);g.fill();
   g.drawImage(a.body,ax,ay,size,size);
   if(open>.62){
    const bw=a.footprint[0]*12-6,bh=a.footprint[1]*12-6;
    g.save();try{
     g.beginPath();g.rect(-bw/2,-bh/2,bw,bh);g.clip();
     for(const p of z.items){
      const sprite=window.worldSalvage495?.(__test.cargoKind467(p));if(!sprite?.image.complete||!sprite.image.naturalWidth||!sprite.bounds)continue;
      const [sx,sy,sw,sh]=sprite.bounds,cw=bw/z.w,ch=bh/z.h,scale=Math.min((p.w*cw-1)/sw,(p.h*ch-1)/sh);
      if(!(scale>0))continue;
      const x=-bw/2+(p.x+p.w/2)*cw,y=-bh/2+(p.y+p.h/2)*ch;
      g.drawImage(sprite.image,sx,sy,sw,sh,x-sw*scale/2,y-sh*scale/2,sw*scale,sh*scale)
     }
    }finally{g.restore()}
   }
   g.drawImage(a.lid,ax+dx,ay+dy,size,size);
   return
  }
  g.fillStyle='#05080790';g.beginPath();g.ellipse(4,8,w*.60,h*.59,0,0,TAU);g.fill();
  g.fillStyle='#0f1716';g.fillRect(-w/2-2,-h/2+2,w+4,h+4);
  g.fillStyle='#394943';g.fillRect(-w/2,-h/2,w,h);g.strokeStyle='#8c9a90';g.lineWidth=1;g.strokeRect(-w/2+.5,-h/2+.5,w-1,h-1);
  g.fillStyle='#141e1d';g.fillRect(-w/2+4,-h/2+4,w-8,h-8);
  if(z.opened&&open>.65){g.fillStyle='#91a48344';for(const p of z.items){g.fillRect(-w/2+6+p.x*(w-12)/z.w,-h/2+6+p.y*(h-12)/z.h,Math.max(2,p.w*(w-12)/z.w-2),Math.max(2,p.h*(h-12)/z.h-2))}}
  const shift=-h*.78*open,gradient=g.createLinearGradient(0,-h/2+shift,0,h/2+shift);
  gradient.addColorStop(0,'#818d80');gradient.addColorStop(.14,'#56665b');gradient.addColorStop(.65,'#435249');gradient.addColorStop(1,'#2b3933');
  g.fillStyle=gradient;g.fillRect(-w/2+2,-h/2+shift,w-4,h-3);
  g.strokeStyle='#9eaa98';g.strokeRect(-w/2+2.5,-h/2+shift+.5,w-5,h-4);
  for(const x of [-w*.30,w*.30]){g.fillStyle='#303d36';g.fillRect(x-2,-h/2+3+shift,4,h-9);g.fillStyle='#78867b';g.fillRect(x-2,-h/2+3+shift,1,h-9)}
  g.fillStyle='#24342b';g.fillRect(-10,-5+shift,20,10);g.fillStyle=f.color;g.fillRect(-7,-2+shift,14,3);
  for(const x of [-w/2+4,w/2-5]){g.fillStyle='#c2cbb8';g.fillRect(x,-h/2+4+shift,1.5,1.5);g.fillRect(x,h/2-7+shift,1.5,1.5)}
  g.fillStyle='#151f1b';g.fillRect(-6,h/2-3,12,5);g.fillStyle=open?'#92b693':'#c6ad7c';g.fillRect(-3,h/2-2,6,2)
 }finally{g.restore()}
}
function paint(g,run){
 if(!mode(run)||feedPreviewDrawing||!['active','reward','exit','pause'].includes(run.phase))return;
 const z=state(run);if(z)paintCrate(g,z);
 const t=trader(run),ship=window.merchantArt470?.top;
 if(t&&ship?.complete&&ship.naturalWidth){
  const w=85,h=w*ship.naturalHeight/ship.naturalWidth;
  g.save();try{g.fillStyle='#05090880';g.beginPath();g.ellipse(t.x+4,t.y+8,w*.43,h*.40,0,0,TAU);g.fill();g.drawImage(ship,t.x-w/2,t.y-h/2,w,h);const buyer=window.trade508?.buyer(run.room);if(buyer){g.fillStyle=buyer.mark;g.fillRect(t.x-12,t.y+18,24,3)}}finally{g.restore()}
 }
}
const draw0=draw;draw=function(...a){const result=draw0.apply(this,a);updateButtons();return result};
const oldStart=window.startLoot474;window.startLoot474=()=>{if(!mode(S))return oldStart?.();updateButtons()};
const trade0=trade466;trade466=function(...a){
 const result=trade0.apply(this,a);
 if(mode(S)){const root=document.querySelector('.meta-trade');if(root){for(const node of root.querySelectorAll('small,.encounterTag'))if(/ОДНА ПОПЫТКА|ОДНА СДЕЛКА|1 СДЕЛКА/i.test(node.textContent))node.textContent='ТОРГОВАЯ ТОЧКА · ОДНА СДЕЛКА НА ОСТАНОВКУ'}}
 return result
};
const oldTrader=window.showTrader494;window.showTrader494=()=>{if(!mode(S))return oldTrader?.();if(!trader(S))return false;modal(false);hud();updateButtons();return true};
function transferPlan(from,to,id,w,h,x=null,y=null,turn=false){
 const p=from.find(q=>q.id===id);if(!p)return null;
 const q={...p,w:turn?p.h:p.w,h:turn?p.w:p.h};
 if(x===null){return slot(to,q,w,h,true)}
 const dest={...q,x,y};return fits(to,dest,w,h)?dest:null
}
function openWorkspace(z,back){
 if(!mode(S)||z&&!z.opened)return;
 const run=S,c=cargoState(),crate=z,returnTo=back||renderPauseMenu;
 if(workspace)workspace.stop();
 const controller=new AbortController(),signal=controller.signal;
 let timer=0,selected=null,drag=null,stopped=false,observer=null,notice='',turn=false,discardId=null;
 const names={crate:'Контейнер',cargo:'Грузовой отсек'},colors=TINT;
 const list=key=>key==='crate'?crate.items:c.items;
 const dims=key=>key==='crate'?[crate.w,crate.h]:[6,5];
 const other=key=>key==='crate'?'cargo':'crate';
 const available=key=>key==='cargo'||!!crate;
 const known=(key,p)=>key==='cargo'||crate.revealed.includes(p.id);
 const get=()=>selected&&available(selected.key)?list(selected.key).find(p=>p.id===selected.id):null;
 const fmt=n=>String(n);
 frontScreen('cargo465','<section class="cargo465 salvage507"><header class="salvageHead507"><button id="back507" aria-label="Закрыть и вернуться">‹</button><div><small>СЕКТОР '+run.room+'</small><h1>'+(crate?FAMILY[crate.family].name:'Грузовой отсек')+'</h1></div><strong id="value507"></strong></header>'+
 (crate?'<div class="search507"><span id="searchText507"></span><button id="skip507">Раскрыть всё</button></div>':'')+
 '<div class="inventoryScroll507"><div class="contractStrip506 contractStrip507" hidden></div>'+(crate?'<section class="hold507"><div class="holdTitle507"><b>Контейнер</b><span id="countCrate507"></span></div><div class="grid507" data-grid507="crate"></div></section>':'')+
 '<div id="inspect507" class="inspect507" aria-live="polite"></div><section class="hold507"><div class="holdTitle507"><b>Грузовой отсек</b><span id="countCargo507"></span></div><div class="grid507" data-grid507="cargo"></div></section></div>'+
 '<div class="notice507" id="notice507" role="status"></div><footer class="actions507"><button id="rotate507">↻ Повернуть</button><button id="move507">Перенести</button>'+(crate?'<button id="all507">Взять всё</button>':'<button id="discard507">Выбросить</button>')+'</footer></section>');
 const panel=document.querySelector('.salvage507'),grids={};
 const live=()=>!stopped&&S===run&&panel.isConnected;
 function cancelDrag(){
  if(!drag)return;const d=drag;drag=null;d.ghost?.remove();d.source?.classList.remove('dragging507');
  for(const g of Object.values(grids))g.querySelector('.ghostCell507')?.remove();
  try{if(panel.hasPointerCapture(d.pointer))panel.releasePointerCapture(d.pointer)}catch{}
 }
 function stop(){if(stopped)return;stopped=true;clearTimeout(timer);cancelDrag();observer?.disconnect();controller.abort();if(workspace?.stop===stop)workspace=null}
 function close(){if(!live())return;stop();returnTo();hud()}
 workspace={stop};observer=new MutationObserver(()=>{if(!panel.isConnected||S!==run)stop()});observer.observe($('#panel'),{childList:true});
 $('#back507').onclick=close;
 for(const grid of panel.querySelectorAll('.grid507')){
  const key=grid.dataset.grid507,[w,h]=dims(key);grid.style.setProperty('--cols507',w);grid.style.setProperty('--rows507',h);grid.style.aspectRatio=w+'/'+h;
  grids[key]=grid
 }
 function announce(){
  const p=get(),d=$('#inspect507');
  d.replaceChildren();
  if(p){
   const b=document.createElement('b'),s=document.createElement('small');b.textContent=p.name+' · '+RARITY[p.rarity];b.style.color=colors[p.rarity];s.textContent=(turn?p.h:p.w)+' × '+(turn?p.w:p.h)+' · '+fmt(p.value)+' кр. · '+Math.round(p.value/(p.w*p.h))+' кр./яч.';d.append(b,s)
  }else{const b=document.createElement('b'),s=document.createElement('small');b.textContent='Выбери предмет';s.textContent=crate?'Перетащи между хранилищами или нажми «Перенести».':'Перемести предмет в свободные ячейки.';d.append(b,s)}
  $('#rotate507').disabled=!p||p.w===p.h;$('#move507').disabled=!p||!crate;$('#move507').textContent=selected?.key==='cargo'?'Вернуть в кейс':'Перенести';
  if($('#discard507')){$('#discard507').disabled=!p;$('#discard507').textContent=discardId===p?.id?'Подтвердить':'Выбросить'}
  if($('#all507'))$('#all507').disabled=!crate.items.some(q=>known('crate',q));
  $('#notice507').textContent=notice
 }
 function paintGrid(key){
  const grid=grids[key],items=list(key),byId=new Map([...grid.querySelectorAll('.item507')].map(e=>[e.dataset.id,e]));
  for(const [id,b] of byId)if(!items.some(p=>p.id===id)){b.remove();byId.delete(id)}
  for(const p of items){
   let b=byId.get(p.id);const shown=known(key,p),fresh=b?.dataset.known==='false'&&shown;
   if(!b){b=document.createElement('button');b.type='button';b.className='item507';b.dataset.id=p.id;b.dataset.location=key;grid.append(b)}
   const fingerprint=[shown,p.name,p.value,p.w,p.h,p.rarity,p.art].join('|');
   if(b.dataset.render!==fingerprint){b.dataset.render=fingerprint;b.dataset.known=String(shown);b.replaceChildren();
    if(shown){b.innerHTML=cargoArt(p);const tier=document.createElement('small'),price=document.createElement('strong');tier.textContent=['I','II','III','IV'][p.rarity];price.textContent=fmt(p.value);b.append(tier,price);b.style.setProperty('--rarity507',colors[p.rarity]);b.setAttribute('aria-label',p.name+', '+p.w+' на '+p.h+', '+p.value+' кредитов')}
    else{b.textContent='?';b.style.setProperty('--rarity507','#65776c');b.setAttribute('aria-label','Неисследованный предмет '+p.w+' на '+p.h)}
    if(fresh&&!reduced()){b.animate([{opacity:.55,filter:'brightness(.5)'},{opacity:1,filter:'brightness(1.16)',offset:.65},{opacity:1,filter:'none'}],{duration:[180,250,340,500][p.rarity]})}
   }
   for(const [prop,val] of Object.entries({x:p.x,y:p.y,w:p.w,h:p.h}))b.style.setProperty('--'+prop+'507',val);
   b.setAttribute('aria-pressed',String(selected?.id===p.id&&selected?.key===key));b.tabIndex=shown?0:-1
  }
 }
 function paint(){if(!live())return;for(const key of Object.keys(grids))paintGrid(key);
  $('#value507').textContent=fmt(total(c.items))+' кр.';$('#countCargo507').textContent=occupancy(c.items)+' / 30';
  const contract=window.expedition506?.contractRows?.(run),contractNode=panel.querySelector('.contractStrip507');if(contractNode){contractNode.hidden=!contract;contractNode.innerHTML=contract||''}
  if(crate){$('#countCrate507').textContent=occupancy(crate.items)+' / '+crate.w*crate.h;const unknown=crate.items.filter(p=>!known('crate',p)).length;$('#searchText507').textContent=unknown?'Поиск · осталось '+unknown:'Поиск завершён · '+crate.items.length+' шт.';$('#skip507').disabled=!unknown}
  announce()
 }
 function commit(newCargo,newCrate,newRevealed=crate?.revealed){
  if(!live()||!validCargo473(newCargo,null,c.opened)||crate&&!validGrid(newCrate,crate.w,crate.h))return false;
  if(crate&&newCargo.some(p=>newCrate.some(q=>q.id===p.id)))return false;
  const old=c.items,oldCrate=crate?.items,oldRevealed=crate?.revealed;
  c.items=newCargo;if(crate){crate.items=newCrate;crate.revealed=newRevealed}
  if(!save()){c.items=old;if(crate){crate.items=oldCrate;crate.revealed=oldRevealed}notice='Не удалось сохранить. Предметы не изменены.';paint();return false}
  mirrorRun473();notice='';paint();return true
 }
 function reveal(all=false){
  if(!live()||!crate)return;
  const unknown=crate.items.filter(p=>!known('crate',p));if(!unknown.length)return;
  const next=all?unknown:unknown.slice(0,1),old=crate.revealed,identified=crate.identified;
  crate.revealed=[...old,...next.map(p=>p.id)];crate.identified+=next.length;
  if(!save()){crate.revealed=old;crate.identified=identified;notice='Поиск не сохранён. Нажми «Раскрыть всё» для повтора.';paint();return}
  mirrorRun473();paint();if(!all)window.cargoCue473?.('reveal',next[0].rarity);schedule()
 }
 function schedule(){
  clearTimeout(timer);if(!live()||!crate)return;const p=crate.items.find(p=>!known('crate',p));if(p)timer=setTimeout(()=>reveal(),reduced()?20:[210,280,390,540][p.rarity])
 }
 if(crate)$('#skip507').onclick=()=>{clearTimeout(timer);reveal(true)};
 function moveTo(key,x=null,y=null,rotate=false,sourceRect=null){
  const p=get();if(!p||!available(key))return false;
  discardId=null;
  const from=selected.key,[w,h]=dims(key),q=transferPlan(list(from),list(key),p.id,w,h,x,y,rotate);
  if(!q){notice='Нет подходящих свободных ячеек.';paint();return false}
  const a=c.items.filter(i=>i.id!==p.id),b=crate?crate.items.filter(i=>i.id!==p.id):null;
  (key==='cargo'?a:b).push(q);
  const knownIds=crate&&key==='crate'&&!crate.revealed.includes(p.id)?[...crate.revealed,p.id]:crate?.revealed;
  const old=selected;selected={key,id:p.id};turn=false;
  if(!commit(a,b,knownIds)){selected=old;paint();return false}
  const node=[...grids[key].querySelectorAll('.item507')].find(e=>e.dataset.id===p.id);
  if(sourceRect&&node&&!reduced()){
   const to=node.getBoundingClientRect(),dx=sourceRect.left+sourceRect.width/2-to.left-to.width/2,dy=sourceRect.top+sourceRect.height/2-to.top-to.height/2;
   if(Math.hypot(dx,dy)>3)node.animate([{transform:'translate('+dx+'px,'+dy+'px)',filter:'brightness(1.12)'},{transform:'none',filter:'none'}],{duration:180,easing:'cubic-bezier(.15,.7,.25,1)'})
  }
  window.cargoCue473?.('place');return true
 }
 $('#move507').onclick=()=>{if(selected&&crate){const node=[...grids[selected.key].querySelectorAll('.item507')].find(e=>e.dataset.id===selected.id);moveTo(other(selected.key),null,null,turn,node?.getBoundingClientRect())}};
 $('#rotate507').onclick=()=>{
  const p=get();if(!p||p.w===p.h)return;
  if(drag){turn=!turn;preview(drag.x,drag.y);announce();return}
  if(!moveTo(selected.key,p.x,p.y,true)){turn=!turn;notice='Поворот выбран для следующего переноса.';announce()}
 };
 if(crate)$('#all507').onclick=()=>{
  let a=c.items.slice(),b=crate.items.slice(),moved=0;
  for(const p of crate.items.filter(p=>known('crate',p)).sort((a,b)=>b.value/(b.w*b.h)-a.value/(a.w*a.h))){
   const q=slot(a,p,6,5);if(q){a.push(q);b=b.filter(i=>i.id!==p.id);moved++}
  }
  if(moved){selected=null;turn=false;if(commit(a,b))window.cargoCue473?.('place')}else{notice='В грузовом отсеке нет места.';paint()}
 };
 if($('#discard507'))$('#discard507').onclick=()=>{
  const p=get();if(!p)return;
  if(discardId!==p.id){discardId=p.id;notice='Выбросить '+p.name+' за '+p.value+' кр.? Нажми ещё раз.';announce();return}
  if(commit(c.items.filter(q=>q.id!==p.id),null)){selected=null;discardId=null;paint()}
 };
 function selectNode(node){
  const key=node.dataset.location,p=list(key).find(p=>p.id===node.dataset.id);if(!p||!known(key,p))return false;
  if(selected?.id!==p.id||selected?.key!==key){turn=false;discardId=null}
  selected={key,id:p.id};notice='';paint();return true
 }
 let suppressClick=false;
 panel.addEventListener('click',e=>{const node=e.target.closest('.item507');if(node&&!suppressClick)selectNode(node)},{signal});
 panel.addEventListener('pointerdown',e=>{
  const node=e.target.closest('.item507');if(!node||drag||e.button!==0||e.isPrimary===false||!selectNode(node))return;
  const p=get(),r=node.getBoundingClientRect(),u=(e.clientX-r.left)/r.width,v=(e.clientY-r.top)/r.height;
  drag={pointer:e.pointerId,source:node,startX:e.clientX,startY:e.clientY,x:e.clientX,y:e.clientY,u:Math.max(0,Math.min(.999,u)),v:Math.max(0,Math.min(.999,v)),started:false,rect:r,plan:null};
  try{panel.setPointerCapture(e.pointerId)}catch{drag=null}
 },{signal});
 function preview(x,y){
  if(!drag?.started)return;
  const p=get();if(!p)return;
  for(const g of Object.values(grids))g.querySelector('.ghostCell507')?.remove();drag.plan=null;
  const w=turn?p.h:p.w,h=turn?p.w:p.h;
  const under=Object.entries(grids).find(([key,g])=>{const r=g.getBoundingClientRect();return x>=r.left&&x<r.right&&y>=r.top&&y<r.bottom});
  if(under){
   const [key,g]=under,[gw,gh]=dims(key),r=g.getBoundingClientRect(),cw=r.width/gw,ch=r.height/gh;
   // Anchor in actual displayed cell space; clamp only within the target grid.
   const ax=Math.floor(drag.u*w),ay=Math.floor(drag.v*h),gx=Math.max(0,Math.min(gw-w,Math.floor((x-r.left)/cw)-ax)),gy=Math.max(0,Math.min(gh-h,Math.floor((y-r.top)/ch)-ay));
   const q=transferPlan(list(selected.key),list(key),p.id,gw,gh,gx,gy,turn),mark=document.createElement('div');
   mark.className='ghostCell507';mark.dataset.valid=String(!!q);for(const [k,v] of Object.entries({x:gx,y:gy,w,h}))mark.style.setProperty('--'+k+'507',v);g.append(mark);
   if(q)drag.plan={key,x:gx,y:gy,turn};
  }
  drag.ghost.style.left=(x-drag.u*drag.rect.width)+'px';drag.ghost.style.top=(y-drag.v*drag.rect.height)+'px'
 }
 panel.addEventListener('pointermove',e=>{
  if(drag?.pointer!==e.pointerId)return;drag.x=e.clientX;drag.y=e.clientY;
  if(!drag.started&&Math.hypot(e.clientX-drag.startX,e.clientY-drag.startY)<5)return;
  e.preventDefault();if(!drag.started){
   drag.started=true;drag.source.classList.add('dragging507');drag.ghost=document.createElement('div');drag.ghost.className='dragArt507';drag.ghost.innerHTML=cargoArt(get());Object.assign(drag.ghost.style,{width:drag.rect.width+'px',height:drag.rect.height+'px'});document.body.append(drag.ghost);window.cargoCue473?.('grab')
  }
  preview(e.clientX,e.clientY)
 },{signal});
 panel.addEventListener('pointerup',e=>{
  if(drag?.pointer!==e.pointerId)return;
  const d=drag;preview(e.clientX,e.clientY);const plan=d.plan,rect=d.ghost?.getBoundingClientRect();suppressClick=d.started;cancelDrag();
  if(d.started){if(plan)moveTo(plan.key,plan.x,plan.y,plan.turn,rect);else{notice='Предмет остался в исходных ячейках.';paint()}setTimeout(()=>{suppressClick=false},0)}
 },{signal});
 for(const name of ['pointercancel','lostpointercapture'])panel.addEventListener(name,cancelDrag,{signal});
 for(const name of ['blur','resize','pagehide'])window.addEventListener(name,cancelDrag,{signal});
 panel.querySelector('.inventoryScroll507').addEventListener('scroll',cancelDrag,{signal});
 document.addEventListener('visibilitychange',()=>{if(document.hidden){cancelDrag();clearTimeout(timer)}else schedule()},{signal});
 document.addEventListener('keydown',e=>{
  if(!live())return;
  if(e.key==='Escape'){e.preventDefault();e.stopImmediatePropagation();if(drag)cancelDrag();else if(discardId){discardId=null;notice='';announce()}else close()}
  if(e.key.toLowerCase()==='r'&&!e.repeat&&get()){e.preventDefault();e.stopImmediatePropagation();$('#rotate507').click()}
 },{capture:true,signal});
 paint();schedule()
}
const cargo0=openCargo;openCargo=function(back=renderPauseMenu,lab=false){
 if(lab||!mode(S))return cargo0(back,lab);
 const z=state(S);return openWorkspace(S.phase==='exit'&&z?.opened&&closeTo(z)?z:null,back)
};
window.salvage507={mode,startFields,enter,validRun,paint,trader,hasContractBonus,previousBonus,generate,transferPlan};
})();
