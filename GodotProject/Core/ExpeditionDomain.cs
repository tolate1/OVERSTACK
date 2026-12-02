using System;
using System.Collections.Generic;
using System.Linq;

namespace Overstack {
    [Serializable] public sealed class Item {
        public string id, kind, name;
        public int x, y, w, h, value, rarity;
        public Item Copy() => (Item)MemberwiseClone();
    }
    [Serializable] public sealed class Hold {
        public int width=6, height=5;
        public List<Item> items=new List<Item>();
        public int Value => items.Sum(p=>p.value);
        public int Cells => items.Sum(p=>p.w*p.h);
        public bool Fits(Item p) => p!=null && p.w>0 && p.h>0 && p.x>=0 && p.y>=0 &&
            p.x+p.w<=width && p.y+p.h<=height &&
            !items.Any(q=>q.id!=p.id && p.x<q.x+q.w && p.x+p.w>q.x && p.y<q.y+q.h && p.y+p.h>q.y);
        public bool Valid() => width>0 && height>0 && items!=null &&
            items.All(p=>p!=null && !string.IsNullOrEmpty(p.id) && p.value>0 && p.rarity>=0 && p.rarity<=3 && Fits(p)) &&
            items.Select(p=>p.id).Distinct().Count()==items.Count;
        public Item Place(Item source,bool autoRotate=true) {
            for(int turn=0;turn<(autoRotate&&source.w!=source.h?2:1);turn++) {
                var p=source.Copy(); if(turn==1){p.w=source.h;p.h=source.w;}
                for(int y=0;y<height;y++)for(int x=0;x<width;x++){p.x=x;p.y=y;if(Fits(p))return p;}
            }
            return null;
        }
        public static bool Transfer(Hold from,Hold to,string id,int x=-1,int y=-1,bool rotate=false) {
            var old=from.items.Find(p=>p.id==id); if(old==null)return false;
            if(from!=to&&to.items.Any(p=>p.id==id))return false;
            var p=old.Copy();if(rotate){p.w=old.h;p.h=old.w;}
            if(x<0||y<0)p=to.Place(p,true);else{p.x=x;p.y=y;if(!to.Fits(p))return false;}
            if(p==null)return false;
            from.items.Remove(old);to.items.Add(p);return true;
        }
    }
    [Serializable] public sealed class Crate {
        public string id,family; public int room,spot;
        // Missing/zero preserves the location of already committed native crates.
        public int projectionVersion;
        public bool opened; public Hold hold=new Hold();
        public List<string> revealed=new List<string>();
    }
    [Serializable] public sealed class QuoteLine { public string id,name,kind; public int baseValue,value,rarity,w,h; }
    [Serializable] public sealed class Receipt { public string id; public int amount,bonus; }
    [Serializable] public sealed class Trade {
        public string id,buyer;
        public List<QuoteLine> lines=new List<QuoteLine>();
        public int amount,bonus,relays,relayDone,quoteSchema;
        public float hpScale=1,damageScale=1;
        public float required,held,relayHeld;
        public bool wave,done,aborted;
        public bool Blocked => wave&&relayDone<relays;
    }
    [Serializable] public sealed class EnemyState {
        public string kind,attackPattern,role; public int id,bossIndex,charges=3,sequence,repairTargetId,deployed;
        // Initial true preserves cloak on older saves without this field.
        public bool cloaked=true;
        public bool phase2,attackPhase2;
        public float windTotal,damageScale=1,speedScale=1,radiusOverride;
        // Zero means legacy save: derive once on its next simulation step.
        public float spawnDifficulty;
        public bool ValidSpawnDifficulty()=>float.IsFinite(spawnDifficulty)&&spawnDifficulty>=0;
        public bool cryo;
        // Zero chargeTime is the backwards-compatible idle state.
        public float chargeTime,chargeVX,chargeVZ;
        public bool chargeHit;
        public bool ValidCharge()=>float.IsFinite(chargeTime)&&float.IsFinite(chargeVX)&&float.IsFinite(chargeVZ)&&
            chargeTime>=0&&chargeTime<=.54001f&&(chargeTime==0||kind=="ram"&&wind<=0&&chargeVX*chargeVX+chargeVZ*chargeVZ<=27.041f);
        public float x,z,hp,maxHp,attack,slow,wind,aimX,aimZ,heatUntil;
    }
    [Serializable] public sealed class RocketState {
        public float x,z,tx,tz,visualX,visualZ,age,radius,damage,angle;
        public bool paired;
        public bool Valid()=>new[]{x,z,tx,tz,visualX,visualZ,age,radius,damage,angle}.All(float.IsFinite)&&
            age>=0&&age<CombatSimulation.RocketFlight&&damage>0&&Math.Abs(radius-(paired?1.04f:.76f))<.0001f;
    }
    [Serializable] public sealed class ProjectileState { public float x,z,vx,vz,damage,life,radius=.13f; public string source; public int bossIndex=-1; }
    [Serializable] public sealed class ArtifactStack { public string id; public int count; }
    [Serializable] public sealed class ArrivalPoint {
        public float x,z;
        public bool Valid()=>float.IsFinite(x)&&float.IsFinite(z)&&Math.Abs(x)<=3.6f&&Math.Abs(z)<=5.2f;
    }
    [Serializable] public sealed class EnergyCellState {
        public float x,z,life=6;
        public int heal;
        public bool Valid()=>float.IsFinite(x)&&float.IsFinite(z)&&float.IsFinite(life)&&Math.Abs(x)<=3.6f&&Math.Abs(z)<=5.2f&&life>0&&life<=6&&(heal==0||heal==8);
    }
    [Serializable] public sealed class MineState { public float x,z,arm=.45f,life=6; }
    [Serializable] public sealed class OutpostState { public float x,z,life=5,shot=.55f,last=-100,angle; }
    [Serializable] public sealed class SupplyOffer { public string id; public int price; public bool bought; }
    [Serializable] public sealed class RecordedHit {
        public string source;
        public float amount,time;
        public int room,bossIndex=-1;
        public bool Valid(int currentRoom)=>!string.IsNullOrEmpty(source)&&source.Length<=80&&float.IsFinite(amount)&&amount>=0&&float.IsFinite(time)&&time>=0&&room>=1&&room<=currentRoom&&bossIndex>=-1&&bossIndex<12;
    }
    [Serializable] public sealed class Expedition {
        public string id,hull="scout",weapon="pulse",contract="free",phase="combat";
        public int seed,room=1,shards;
        // Presentation denominator; optional for legacy saves, rebuilt from plan when absent.
        public int encounterTotal;
        // Zero in older saves: damage before the update is unknown, not zero.
        public int damageTrackingVersion;
        public Dictionary<string,double> damageBySource=new();
        public double hitTaken;
        public RecordedHit lastHit;
        public bool ValidDamageLedger()=>damageTrackingVersion>=0&&damageTrackingVersion<=1&&double.IsFinite(hitTaken)&&hitTaken>=0&&
            damageBySource!=null&&damageBySource.Count<=128&&damageBySource.All(k=>!string.IsNullOrEmpty(k.Key)&&k.Key.Length<=80&&double.IsFinite(k.Value)&&k.Value>=0)&&
            (lastHit==null||lastHit.Valid(room));
        public float hp=100,x=0,z=-3,shotClock,weaponClock,dashClock;
        public float activeTime;
        // Transient simulation budget; reset each combat tick, not saved.
        [System.Text.Json.Serialization.JsonIgnore] public int damageEvents;
        public float elapsed,roomTime,reserveAt,invulnerability,surge,orbitClock,medicClock,lanceClock,rocketClock,reflectClock,escortClock,inverterClock;
        public float facingX,facingZ=1,counterClock,outpostClock;
        public bool damperArmed;
        public List<MineState> mines=new List<MineState>();
        public List<EnergyCellState> cells=new List<EnergyCellState>();
        public OutpostState outpost;
        public RocketState rocket;
        public float lanceLast=-100,lanceAngle,escortLast=-100,escortAngle,medicLast=-100;
        // A designation is an optional, room-scoped target reference. Zero is none.
        public int fireLinkId,fireLinkRoom;
        public float fireLinkUntil;
        public uint combatRng,lootRng,spawnRng; public bool combatInitialized,bonusActive,bonusUsed,supplyVisited,repaired;
        public int nextEnemyId=1,focusId,focusHits,kills;
        public string encounter;
        public int routeRoom,routeVariant;
        public bool rerolled,recordsCommitted;
        public List<string> reserve=new List<string>(), offered=new List<string>();
        // Nonempty list is a committed reinforcement warning. Optional in old saves.
        public List<ArrivalPoint> arrivals=new List<ArrivalPoint>();
        public List<ProjectileState> projectiles=new List<ProjectileState>();
        public List<ArtifactStack> artifacts=new List<ArtifactStack>();
        public List<SupplyOffer> supply=new List<SupplyOffer>();
        public int Stacks(string id)=>artifacts.FirstOrDefault(a=>a.id==id)?.count??0;
        public Hold cargo=new Hold(); public Crate crate;
        public Trade trade; public bool contractPaid;
        public List<EnemyState> enemies=new List<EnemyState>();
        public List<Receipt> sales=new List<Receipt>();
    }
    [Serializable] public sealed class Profile {
        public int version=1,credits;
        public bool sound=true;
        public int master=82,ui=84,combat=88,music=18,ambience=14;
        public int runs,wins,best,kills;
        public string hull="scout",weapon="pulse";
        public List<string> owned=new List<string>{"pulse"};
        public List<Receipt> receipts=new List<Receipt>();
        public Expedition run;
    }
    public sealed class HullDef {
        public readonly string id,name; public readonly float hp,speed,damage,rate;
        public HullDef(string id,string name,float hp,float speed,float damage,float rate){this.id=id;this.name=name;this.hp=hp;this.speed=speed;this.damage=damage;this.rate=rate;}
    }
    public sealed class BuyerDef {
        public readonly string id,name;public readonly int room,relays;public readonly float time;
        public BuyerDef(string id,string name,int room,int relays,float time){this.id=id;this.name=name;this.room=room;this.relays=relays;this.time=time;}
    }
    public static class Rules {
        public static readonly HullDef[] Hulls={
            new HullDef("scout","Следопыт",100,152,12,2),
            new HullDef("tank","Бастион",145,126,15,1.6f),
            new HullDef("striker","Импульс",78,176,9,2.7f),
            new HullDef("vector","Вектор",90,160,10,2),
            new HullDef("frontier","Рубеж",105,138,14,1.4f)};
        public static readonly string[] Weapons={"pulse","rail","tesla"};
        public static readonly int[] Prices={0,2500,12000};
        public static readonly BuyerDef[] Buyers={
            new BuyerDef("broker","Доковый скупщик",2,0,4),
            new BuyerDef("industry","Промышленник",6,1,7),
            new BuyerDef("collector","Коллекционер",10,1,8),
            new BuyerDef("runner","Контрабандист",14,2,9)};
        static Item Def(string kind,string name,int w,int h,int v,int r) => new Item{kind=kind,name=name,w=w,h=h,value=v,rarity=r};
        static readonly Item[] Primary={Def("microchip","Микросхема",1,1,45,0),Def("drive","Сервопривод",2,1,140,1),Def("optic","Оптический блок",2,2,620,2),Def("rod","Энергостержень",1,4,1600,3),Def("bearing","Подшипник",1,1,80,1),Def("power","Блок питания",2,2,95,0)};
        static readonly Item[] Extras={Def("fastener507","Крепёж",1,1,8,0),Def("fuse507","Предохранитель",1,1,12,0),Def("connector507","Разъём",1,1,16,0),Def("cable507","Кабельный жгут",1,2,18,0)};
        static readonly HashSet<string> Technical=new HashSet<string>{"microchip","power","drive","bearing","fastener507","fuse507","connector507","cable507"};
        public static HullDef Hull(string id)=>Hulls.FirstOrDefault(h=>h.id==id)??Hulls[0];
        public static int Biome(int room)=>((Math.Max(1,room)-1)/4)%5;
        public static int CycleSlot(int room)=>(Math.Max(1,room)-1)%16+1;
        public static bool FightRoom(int room)=>room%4==1||room%4==2;
        public static bool ShopRoom(int room)=>room%4==3;
        // Exact 5.08 salvage507.trader repeats every 16 sectors; trade508.buyer
        // selects the broker fallback for later cycles, not the first-cycle premiums.
        public static BuyerDef Buyer(int room)=>room>0&&new[]{2,6,10,14}.Contains(CycleSlot(room))?(Buyers.FirstOrDefault(b=>b.room==room)??Buyers[0]):null;
        public static int NextRoom(int r)=>r==16?0:checked(r+(ShopRoom(r+1)?2:1));
        public static Item Roll(int seed,int room) {
            uint r=unchecked((uint)(seed^room)*1664525u+1013904223u);r^=r>>16;
            uint n=r%100;int k=n<55?0:n<85?1:n<97?2:3;
            if(k==0&&r%2!=0)k=5;else if(k==1&&r%2!=0)k=4;
            return Primary[k].Copy();
        }
        public static Crate Generate(int seed,int room) {
            uint x=unchecked((uint)(seed^0x6ab4d137)*0x9e3779b1u^(uint)room*0x85ebca6bu);
            Func<double> rng=()=>{x=unchecked(x*1664525u+1013904223u);return x/4294967296.0;};
            var p=Roll(seed,room);
            string f=room%4==0?"boss":room==1?"supply":rng()<.28?"sealed":rng()<.55?"industrial":"supply";
            int w=f=="supply"?3:f=="boss"?5:4,h=f=="sealed"||f=="boss"?4:3;
            if(p.w>w||p.h>h){f="sealed";w=h=4;}
            int count=f=="supply"?3:f=="industrial"?4:f=="sealed"?5:6;
            var c=new Crate{id="sector-"+room+"-cache",family=f,room=room,projectionVersion=1,hold=new Hold{width=w,height=h}};
            Func<Item,bool> add=src=>{var i=src.Copy();i.id=c.id+"-"+c.hold.items.Count;var q=c.hold.Place(i);if(q==null)return false;c.hold.items.Add(q);return true;};
            add(p);for(int i=1;i<count;i++)if(!add(Extras[(int)(rng()*Extras.Length)])&&!add(Extras[0]))break;
            c.spot=(int)(rng()*5);return c;
        }
        public static int Offer(Item p,BuyerDef b){
            int mult=b.id=="industry"&&Technical.Contains(p.kind)?120:b.id=="collector"&&p.rarity>=2?125:b.id=="runner"?135:100;
            return checked((int)(((long)p.value*mult+50)/100));
        }
        public static Trade Quote(Expedition run,IEnumerable<string> ids) {
            var b=Buyer(run.room);if(b==null||run.trade!=null)return null;
            var chosen=new HashSet<string>(ids);var selected=run.cargo.items.Where(p=>chosen.Contains(p.id)).ToList();
            if(selected.Count==0||selected.Count!=chosen.Count)return null;
            var t=new Trade{id=run.id+"-"+run.room,buyer=b.id,relays=b.relays,quoteSchema=1,required=b.time+Math.Min(3,selected.Count*.25f)};
            foreach(var p in selected)t.lines.Add(new QuoteLine{id=p.id,name=p.name,kind=p.kind,baseValue=p.value,value=Offer(p,b),rarity=p.rarity,w=p.w,h=p.h});
            t.amount=t.lines.Sum(p=>p.value);
            if(run.contract=="collector")t.required+=2;if(run.contract=="frontier")t.required+=4;
            t.bonus=Bonus(run,t.amount,selected.Count);
            return t;
        }
        static int Bonus(Expedition run,int amount,int count) {
            if(run.contractPaid)return 0;
            if(run.contract=="courier"&&run.room>=3&&amount>=450)return 180;
            if(run.contract=="collector"&&run.room>=4&&amount>=700&&count>=5)return 350;
            if(run.contract=="frontier"&&run.room>=9&&amount>=1200)return 700;
            return 0;
        }
        // Validate persistent reservations before loading a scene. Done trades
        // remain valid after new cargo is collected, but selected IDs may not
        // reappear after successful settlement. Old schema-0 quotes retain compatibility.
        public static bool ValidSavedTrade(Expedition r,List<Receipt> receipts){
            var t=r.trade;if(t==null)return true;
            if(t.lines==null||t.lines.Count<1||t.lines.Count>30||string.IsNullOrEmpty(t.id)||!float.IsFinite(t.required)||t.required<=0||!float.IsFinite(t.held)||t.held<0||t.held>t.required+.001f||!float.IsFinite(t.relayHeld)||t.relayHeld<0||t.relayHeld>1.2001f||t.relayDone<0||t.relayDone>t.relays||t.aborted&&!t.done||t.amount<=0||t.bonus<0||t.quoteSchema<0||t.quoteSchema>1)return false;
            var b=Buyer(r.room);if(b==null||b.id!=t.buyer||b.relays!=t.relays||r.cargo?.items==null)return false;
            if(t.lines.Any(l=>l==null||string.IsNullOrEmpty(l.id)||l.baseValue<=0||l.value<=0)||t.lines.Select(l=>l.id).Distinct().Count()!=t.lines.Count||t.lines.Sum(l=>(long)l.value)!=t.amount)return false;
            var receipt=receipts.FirstOrDefault(x=>x.id==t.id);
            if(t.done){
                if(t.aborted)return receipt==null;
                return receipt!=null&&receipt.amount==t.amount&&receipt.bonus==t.bonus&&!r.cargo.items.Any(p=>t.lines.Any(l=>l.id==p.id));
            }
            if(receipt!=null||r.phase!="exit"&&r.phase!="dead")return false;
            foreach(var l in t.lines){
                var p=r.cargo.items.FirstOrDefault(i=>i.id==l.id);
                if(p==null||p.value!=l.baseValue||Offer(p,b)!=l.value)return false;
                if(t.quoteSchema>=1&&(p.kind!=l.kind||p.name!=l.name||p.rarity!=l.rarity||p.w!=l.w||p.h!=l.h))return false;
            }
            return t.bonus==Bonus(r,t.amount,t.lines.Count);
        }
        public static bool Settle(Profile profile) {
            var r=profile.run;var t=r?.trade;
            if(t==null||t.done||t.aborted||t.held<t.required||t.relayDone<t.relays||r.enemies.Count!=0)return false;
            if(profile.receipts.Any(p=>p.id==t.id))return false;
            var b=Buyer(r.room);if(b==null||b.id!=t.buyer||t.lines.Count==0||t.amount!=t.lines.Sum(p=>p.value)||t.lines.Select(p=>p.id).Distinct().Count()!=t.lines.Count)return false;
            foreach(var l in t.lines){var p=r.cargo.items.Find(i=>i.id==l.id);if(p==null||p.value!=l.baseValue||Offer(p,b)!=l.value||t.quoteSchema>=1&&(p.kind!=l.kind||p.name!=l.name||p.rarity!=l.rarity||p.w!=l.w||p.h!=l.h))return false;}
            if(t.bonus!=Bonus(r,t.amount,t.lines.Count))return false;
            int balance;try{balance=checked(profile.credits+t.amount+t.bonus);}catch(OverflowException){return false;}
            var receipt=new Receipt{id=t.id,amount=t.amount,bonus=t.bonus};
            profile.credits=balance;profile.receipts.Add(receipt);r.sales.Add(receipt);
            r.cargo.items.RemoveAll(p=>t.lines.Any(l=>l.id==p.id));r.contractPaid|=t.bonus>0;t.done=true;r.phase="exit";return true;
        }
    }
}
