/* 5.08: recurring buyers, immutable partial-sale quotes, delivery objectives.
 * Old active transactions remain on 5.04–5.07 recovery path.
 */
(()=>{
'use strict';
const BUYERS=[
 {id:'broker',name:'Доковый скупщик',desc:'Защищённая стыковка. Без охраны.',risk:'Безопасно',time:4,relays:0,mark:'#a5c4aa'},
 {id:'industry',name:'Промышленник',desc:'Доплата 20% за технические детали. Восстанови канал связи.',risk:'Перехват',time:7,relays:1,mark:'#a3bfc9'},
 {id:'collector',name:'Коллекционер',desc:'Доплата 25% за редкие предметы. Защити передачу и восстанови связь.',risk:'Перехват',time:8,relays:1,mark:'#b5a2cf'},
 {id:'runner',name:'Контрабандист',desc:'Доплата 35% за груз. Два реле и атака пиратов.',risk:'Пиратский рейд',time:9,relays:2,mark:'#d0b181'}
];
const mode=run=>window.salvage507?.mode(run);
const saleOf=run=>run?.sale466?.quote508?run.sale466:null;
const buyer=room=>BUYERS[[2,6,10,14].indexOf(room)]||BUYERS[0];
const value=items=>items.reduce((a,p)=>a+p.value,0);
const tech=new Set(['microchip','power','drive','bearing','fastener507','fuse507','connector507','cable507']);
const multiplier=(p,b)=>b.id==='industry'&&tech.has(__test.cargoKind467(p))?120:b.id==='collector'&&p.rarity>=2?125:b.id==='runner'?135:100;
function quote(items,b){
 const lines=items.map(p=>({id:p.id,name:p.name,kind:__test.cargoKind467(p),w:p.w,h:p.h,rarity:p.rarity,base:p.value,value:Math.round(p.value*multiplier(p,b)/100)}));
 return {buyer:b.id,lines,base:lines.reduce((n,p)=>n+p.base,0),amount:value(lines)}
}
const cue=(name,channel='ui')=>window.playGameAudio468?.(name,channel);
const closeWorld=()=>{modal(false);hud()};
function contractExtra(run,sale,items){return window.expedition506?.saleBonus(run,sale,items)||null}
function validRun(run){
 const s=saleOf(run);if(!s)return true;
 const q=s.quote508,b=BUYERS.find(b=>b.id===q.buyer),z=s.transfer470,rs=s.relays508;
 if(!mode(run)||!b||typeof s.id!=='string'||!s.id||!Array.isArray(q.lines)||!q.lines.length||q.lines.length>30||!Number.isSafeInteger(q.base)||!Number.isSafeInteger(q.amount)||q.amount!==s.amount||q.amount<=0||!z||!Number.isFinite(z.required)||z.required<=0||!Number.isFinite(z.held)||z.held<0||z.held>z.required||!Array.isArray(rs)||rs.length!==b.relays||typeof s.aborted508!=='boolean'||typeof s.active!=='boolean'||typeof s.done!=='boolean'||s.active===s.done)return false;
 if(new Set(q.lines.map(p=>p.id)).size!==q.lines.length||q.lines.some(p=>typeof p.id!=='string'||!Number.isSafeInteger(p.base)||p.base<=0||!Number.isSafeInteger(p.value)||p.value<=0)||q.lines.reduce((a,p)=>a+p.base,0)!==q.base||value(q.lines)!==q.amount)return false;
 if(rs.some(p=>!Number.isFinite(p.x)||!Number.isFinite(p.y)||!Number.isFinite(p.held)||p.held<0||p.held>1.2||typeof p.done!=='boolean'))return false;
 if(s.bonus508&&(!Number.isSafeInteger(s.bonus508.value)||s.bonus508.value<=0||s.bonus508.key!=='contract506:'+run.contract506+':'+s.id))return false;
 const items=run.cargo465?.items||[];
 if(s.active){const selected=q.lines.map(l=>items.find(p=>p.id===l.id));if(selected.some(p=>!p)||JSON.stringify(quote(selected,b))!==JSON.stringify(q))return false}
 else if(!s.aborted508&&items.some(p=>q.lines.some(l=>l.id===p.id)))return false;
 return true
}
function start(run,b,q,position){
 if(S!==run||S.phase!=='exit'||S.sale466||!q.lines.length)return false;
 const selected=q.lines.map(l=>cargoState().items.find(p=>p.id===l.id));
 if(selected.some(p=>!p)||JSON.stringify(quote(selected,b))!==JSON.stringify(q))return false;
 const before=structuredClone(run),rng=[spawnState,combatState,lootState];
 const id=seed+'-'+run.room+'-'+Date.now(),threat=__test.tradeThreat468();
 const x=position.x,y=Math.min(H-75,position.y+111);
 const relays=Array.from({length:b.relays},(_,i)=>({x:i===0?(x>W/2?W*.19:W*.81):x,y:i===0?H*.37:H*.17,held:0,done:false}));
 const sale={id,amount:q.amount,quote508:q,active:true,done:false,aborted508:false,relays508:relays,transfer470:{x,y,r:56,required:b.time+Math.min(3,selected.length*.25)+(window.expedition506?.extraTime(run)||0),held:0,wave:false,complete:false}};
 sale.bonus508=contractExtra(run,sale,selected);
 S.sale466=sale;S.phase='active';S.roomTime=0;S.bullets=[];S.cells=[];S.enemies=[];
 S.encounter={id:'trade466',name:b.risk,reserve:[],at:0,total:0,tradeScale:threat};
 if(b.relays){spawnGuard(b.id==='runner'?'ram':'dart',W*.5,H*.14);if(b.id==='runner')spawnGuard('mortar',W*.18,H*.15)}
 if(!save()){S=before;[spawnState,combatState,lootState]=rng;trade466();const n=$('#tradeStatus508');if(n)n.textContent='Не удалось сохранить сделку. Груз не изменён.';return false}
 mirrorRun473();closeWorld();return true
}
function spawnGuard(kind,x,y){
 spawnOne(kind,{x,y});const e=S.enemies.at(-1),t=S.encounter.tradeScale;
 if(e){e.hp*=t.hpScale;e.max=e.hp;e.damage*=t.damageScale;e.cd=Math.max(e.cd,1.2);e.tradeTier=t.sector;S.encounter.total++}
}
function negotiate(){
 const run=S,position=window.salvage507.trader(run);if(!position)return;
 const b=buyer(run.room),c=cargoState(),chosen=new Set();
 frontScreen('cargo465','<section class="cargo465 trade466 trade508"><header><button id="back508" aria-label="Назад">‹</button><div><small>ТОРГОВАЯ ТОЧКА '+run.room+'</small><h1>'+b.name+'</h1></div></header><div class="buyer508"><img alt="Транспорт" src="'+window.merchantArt470.iso.src+'"><div><b style="color:'+b.mark+'">'+b.risk+'</b><p>'+b.desc+'</p></div></div><div class="tradeTools508"><b>Выбери груз</b><button id="all508">Всё</button><button id="none508">Снять выбор</button></div><div id="grid508" class="grid508"></div><div id="selected508" class="selected508"></div><div id="summary508" class="summary508"></div><small id="tradeStatus508" role="status"></small><button id="tradeGo508" class="primary" disabled>Начать передачу</button></section>');
 const panel=document.querySelector('.trade508'),grid=$('#grid508');
 $('#back508').onclick=closeWorld;
 const selected=()=>c.items.filter(p=>chosen.has(p.id));
 function render(){
  if(S!==run||!panel.isConnected)return;
  const q=quote(selected(),b),extra=contractExtra(run,{id:'preview',amount:q.amount,active:true,done:false},selected()),remaining=c.items.filter(p=>!chosen.has(p.id));
  for(const node of grid.children)node.setAttribute('aria-pressed',String(chosen.has(node.dataset.id)));
  $('#selected508').textContent=selected().length+' шт. к продаже · '+remaining.length+' шт. останется ('+value(remaining)+' кр.)';
  $('#summary508').innerHTML='<div><span>Базовая цена</span><b>'+q.base+'</b></div><div><span>Доплата покупателя</span><b>+'+(q.amount-q.base)+'</b></div><div><span>Премия контракта</span><b>+'+(extra?.value||0)+'</b></div><div class="total508"><span>К получению</span><strong>'+(q.amount+(extra?.value||0))+' кр.</strong></div><small>Погрузка '+(b.time+Math.min(3,selected().length*.25)+(window.expedition506?.extraTime(run)||0)).toLocaleString('ru-RU')+' с'+(b.relays?' · '+b.relays+' реле связи':'')+'. Несданный груз при гибели потерян.</small>';
  $('#tradeGo508').disabled=!q.lines.length;
 }
 for(const p of c.items){
  const node=document.createElement('button');node.type='button';node.dataset.id=p.id;node.className='offerItem508';node.style.cssText='--x:'+p.x+';--y:'+p.y+';--w:'+p.w+';--h:'+p.h;
  node.setAttribute('aria-label',p.name+', '+p.value+' кредитов, предложение '+Math.round(p.value*multiplier(p,b)/100));node.innerHTML=cargoArt(p);
  const price=document.createElement('strong');price.textContent=Math.round(p.value*multiplier(p,b)/100);node.append(price);
  node.onclick=()=>{if(chosen.has(p.id))chosen.delete(p.id);else chosen.add(p.id);render()};grid.append(node)
 }
 $('#all508').onclick=()=>{for(const p of c.items)chosen.add(p.id);render()};
 $('#none508').onclick=()=>{chosen.clear();render()};
 $('#tradeGo508').onclick=()=>start(run,b,quote(selected(),b),position);render()
}
const trade0=trade466;trade466=function(...a){return mode(S)&&!debug?negotiate():trade0.apply(this,a)};
function advance(dt){
 const s=saleOf(S);if(!s?.active||S.phase!=='active')return;
 const z=s.transfer470,b=buyer(S.room);if(z.complete)return;
 const was=z.held,trigger=z.required*.40;
 const blocked=z.wave&&s.relays508.some(p=>!p.done);
 if(blocked){
  const p=s.relays508.find(p=>!p.done);
  if(Math.hypot(S.x-p.x,S.y-p.y)<=35){
   p.held=Math.min(1.2,p.held+dt);
   if(p.held>=1.2){p.done=true;cue('ui-confirm');save()}
  }
  return
 }
 if(Math.hypot(S.x-z.x,S.y-z.y)>z.r)return;
 z.held=Math.min(z.required,z.held+dt);
 if(b.relays&&!z.wave&&z.held>=trigger){
  z.held=trigger;z.wave=true;
  spawnGuard('dart',z.x>W/2?W-30:30,H*.13);
  if(b.id==='runner')spawnGuard('sniper',W*.5,H*.1);
  cue('boss-impact','combat');save();return
 }
 if(z.held+1e-6>=z.required){z.held=z.required;z.complete=true;cue('ui-confirm');save()}
 else if(Math.floor(was)!==Math.floor(z.held))save()
}
const tick0=tick;tick=function(dt){advance(dt);return tick0(dt)};
const cash0=cash466;cash466=function(...a){
 const s=saleOf(S);if(!s)return cash0.apply(this,a);
 if(!s.active||s.done||!s.transfer470.complete||s.relays508.some(p=>!p.done)||S.enemies.some(e=>e.hp>0)||!validRun(S))return false;
 const c=cargoState(),items=c.items,m=meta466(),q=s.quote508,b=s.bonus508,receipt=m.receipts[s.id];
 // Prepared exact quote was durably reserved at start. The wallet update
 // stores base receipt and contract receipt together; no other item is removed.
 if(receipt!==undefined){
  if(receipt!==q.amount||b&&m.receipts[b.key]!==b.value)return false
 }else{
  if(b&&Object.hasOwn(m.receipts,b.key)||!Number.isSafeInteger(m.credits+q.amount+(b?.value||0)))return false;
  s.prepared504=s.id;s.manifest471=q.lines;
  if(!save())return false;
  m.credits+=q.amount+(b?.value||0);m.receipts[s.id]=q.amount;if(b)m.receipts[b.key]=b.value;
  if(!storeMeta466(m))return false
 }
 const oldPhase=S.phase,oldResume=S.resume;
 c.items=items.filter(p=>!q.lines.some(l=>l.id===p.id));
 s.active=false;s.done=true;S.phase='exit';S.resume='exit';
 if(!save()){c.items=items;s.active=true;s.done=false;S.phase=oldPhase;S.resume=oldResume;return false}
 mirrorRun473();return true
};
function abort(){
 const s=saleOf(S);if(!s?.active||Object.hasOwn(meta466().receipts,s.id))return false;
 const old=structuredClone(S);s.active=false;s.done=true;s.aborted508=true;S.phase='exit';S.resume='exit';S.enemies=[];S.bullets=[];S.cells=[];S.encounter=null;
 if(!save()){S=old;renderPauseMenu();return false}
 mirrorRun473();closeWorld();return true
}
const pause0=renderPauseMenu;renderPauseMenu=function(...a){
 const result=pause0.apply(this,a),s=saleOf(S),p=document.querySelector('.pause-menu');
 if(s?.active&&p){
  const access=p.querySelector('#cargoAccess');if(access)access.disabled=true;
  if(!Object.hasOwn(meta466().receipts,s.id)){
   const button=document.createElement('button');button.textContent='Отменить передачу';button.onclick=()=>{if(button.dataset.confirm){abort();return}button.dataset.confirm='true';button.textContent='Отменить сделку · груз останется';};p.querySelector('#resume')?.after(button)
  }
 }
 return result
};
const result0=saleResult466;saleResult466=function(...a){
 const s=saleOf(S);if(!s||s.aborted508)return result0.apply(this,a);
 const q=s.quote508,b=s.bonus508?.value||0,amount=q.amount+b,m=meta466(),remaining=cargoState().items;
 const rows=q.lines.map(l=>'<div class="receiptRow508"><span>'+l.name+'</span><b>'+l.value+' кр.</b></div>').join('');
 frontScreen('cargo465','<section class="cargo465 trade466 trade508 receipt508"><header><div><small>ПЕРЕДАЧА ЗАВЕРШЕНА</small><h1>Груз принят</h1></div></header><div class="receiptHero508"><img alt="" src="'+window.merchantArt470.iso.src+'"><div><small>КРЕДИТЫ СОХРАНЕНЫ</small><strong>+'+amount+'</strong></div></div><div class="receiptItems508">'+rows+'</div><div class="summary508"><div><span>Продажа</span><b>'+q.amount+'</b></div><div><span>Контракт</span><b>+'+b+'</b></div><div><span>Осталось в трюме</span><b>'+remaining.length+' шт. · '+value(remaining)+' кр.</b></div><div class="total508"><span>Баланс гаража</span><strong>'+m.credits+' кр.</strong></div></div><button id="continue508" class="primary">Продолжить экспедицию</button></section>');
 $('#continue508').onclick=closeWorld;cue('sale-transfer')
};
function paint(g){
 const s=saleOf(S);if(!s?.active||S.phase!=='active'||!s.transfer470.wave||feedPreviewDrawing)return;
 const p=s.relays508.find(p=>!p.done);if(!p)return;
 const z=s.transfer470;
 g.save();try{
  g.setLineDash([5,6]);g.strokeStyle='#e2b47799';g.lineWidth=1.2;g.beginPath();g.moveTo(z.x,z.y);g.lineTo(p.x,p.y);g.stroke();g.setLineDash([]);
  g.fillStyle='#192721';g.strokeStyle='#b4c9ac';g.fillRect(p.x-13,p.y-17,26,34);g.strokeRect(p.x-13,p.y-17,26,34);
  g.fillStyle='#c9a56d';g.fillRect(p.x-6,p.y-11,12,5);g.strokeStyle='#e5c494';g.beginPath();g.arc(p.x,p.y,35,0,TAU);g.stroke();
  g.lineWidth=3;g.strokeStyle='#c0dfb0';g.beginPath();g.arc(p.x,p.y,35,-Math.PI/2,-Math.PI/2+TAU*p.held/1.2);g.stroke();
  g.textAlign='center';g.font='600 11px system-ui';g.fillStyle='#e9dfc5';g.strokeStyle='#101917';g.lineWidth=3;
  const text='РЕЛЕ '+(s.relays508.indexOf(p)+1)+'/'+s.relays508.length+' · '+Math.round(p.held/1.2*100)+'%';g.strokeText(text,p.x,p.y+49);g.fillText(text,p.x,p.y+49)
 }finally{g.restore()}
}
const draw0=draw;draw=function(...a){const result=draw0.apply(this,a);if(saleOf(S)?.active){const fit=dnaFit(cv.width,cv.height);ctx.save();try{ctx.setTransform(fit.fit,0,0,fit.fit,fit.ox,fit.oy);paint(ctx)}finally{ctx.restore()}}return result};
window.trade508={validRun,saleOf,buyer,quote,paint,selected:run=>{const s=saleOf(run),items=run?.cargo465?.items||[];return s?items.filter(p=>s.quote508.lines.some(l=>l.id===p.id)):items},blocked:run=>{const s=saleOf(run);return !!(s?.active&&s.transfer470.wave&&s.relays508.some(p=>!p.done))}};
})();
