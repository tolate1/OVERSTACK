using System;
using System.Collections.Generic;
using System.Linq;

namespace Overstack {
    public sealed class ArtifactDef {
        public readonly string id,name,description; public readonly double weight;
        public ArtifactDef(string id,string name,string description,double weight=1){this.id=id;this.name=name;this.description=description;this.weight=weight;}
    }
    public sealed class EnemyDef {
        public readonly float hp,damage,speed,radius; public readonly int shards;
        public EnemyDef(float hp,float damage,float speed,float radius,int shards){this.hp=hp;this.damage=damage;this.speed=speed;this.radius=radius;this.shards=shards;}
    }
    public sealed class EncounterDef {
        public string id,name;public string[] first,reserve;public float at;public int bossIndex=-1;
    }
    // Port of 5.08 catalog, weighted reward selection, primary encounter roster,
    // and core combat. Advanced animation-linked boss patterns remain U1 work.
    public static class CombatRules {
        public static readonly ArtifactDef[] Catalog={
            new ArtifactDef("edge","Заточка","+15% урона за стак"),
            new ArtifactDef("spring","Пружина","+12% скорости стрельбы"),
            new ArtifactDef("core","Ядро","+15 HP и лечение"),
            new ArtifactDef("spark","Искра","18% шанс молнии · до 2 соседей"),
            new ArtifactDef("blast","Разлом","Взрыв при уничтожении врага",.65),
            new ArtifactDef("patch","Ремкомплект","Лечение при убийстве"),
            new ArtifactDef("frost","Иней","20% шанс замедлить на 40% · 2 с",.65),
            new ArtifactDef("pulse","Пульсар","Рывок наносит 80% урона за стак",.65),
            new ArtifactDef("bounce","Рикошет","25% шанс рикошета",.65),
            new ArtifactDef("stride","Скачок","+8% скорости движения"),
            new ArtifactDef("shell","Оболочка","8 брони за стак"),
            new ArtifactDef("lens","Линза","+7 п.п. шанса крита"),
            new ArtifactDef("cooler","Охладитель","−8% перезарядки рывка"),
            new ArtifactDef("orbit","Спутник","Удар каждые 1,5 с",.65),
            new ArtifactDef("surge","Разгон","После убийства +12% скорости атаки на 3 с",.65),
            new ArtifactDef("needle","Игла","20% шанс дополнительного пробития"),
            new ArtifactDef("storm","Грозовой узел","8% шанс ударить до 5 целей",.20),
            new ArtifactDef("hunger","Голод","+25% урона; −12% максимального HP",.12),
            new ArtifactDef("mine","Капкан","Рывок оставляет мину · взрыв 120% урона за стак",.65),
            new ArtifactDef("reflect","Отражатель","Перехват снаряда, базовый интервал 8 с",.20),
            new ArtifactDef("focus","Резонатор","Третий выстрел в цель: +60% урона",.65),
            new ArtifactDef("damper","Амортизатор","Точное уклонение: заряд снижения урона",.65),
            new ArtifactDef("outpost","Форпост","Рывок развёртывает турель на 5 с · 8 с перезарядка",.20),
            new ArtifactDef("escort","Эскорт","Боевой дрон: 75% урона каждые 1,8 с",.20),
            new ArtifactDef("medic","Медик","3% максимального HP каждые 8 с",.20),
            new ArtifactDef("lance","Копьё","Пробивающий импульс каждые 4,5 с",.20),
            new ArtifactDef("rocket","Залп","Ракета каждые 5 с · урон по площади",.20),
            new ArtifactDef("relay","Детонатор","Прямое убийство: цепь до 3 переходов",.20),
            new ArtifactDef("fracture","Излом","Добивание обычных целей при низком HP",.12),
            new ArtifactDef("inverter","Инвертор","Ответный разряд при HP ≤40% · 12 с",.12)
        };
        public static readonly Dictionary<string,EnemyDef> Enemies=new Dictionary<string,EnemyDef>{
            {"mite",new EnemyDef(24,8,57,9,2)},{"dart",new EnemyDef(32,10,48,11,3)},
            {"ram",new EnemyDef(62,15,42,14,5)},{"mortar",new EnemyDef(42,13,39,13,4)},
            {"sniper",new EnemyDef(30,14,41,11,4)},{"repair",new EnemyDef(34,7,45,11,4)},
            {"interceptor",new EnemyDef(38,14,70,12,4)},{"engineer",new EnemyDef(50,8,40,14,5)},
            {"turret",new EnemyDef(19,9,0,9,1)},{"chameleon",new EnemyDef(39,15,65,12,5)},
            {"splitter",new EnemyDef(48,8,45,15,4)},{"boss",new EnemyDef(315,22,32,24,12)}
        };
        public static string BossName(int index)=>BossNames[Math.Clamp(index,0,BossNames.Length-1)];
        static readonly string[] BossNames={"Смотритель","Линзовик","Титан","Коронованный","Призма","Гравитон","Архитектор","Вихрь","Левиафан","Паразит","Бастион-страж","Импульсный дозор"};
        static readonly string[][] Pairs={new[]{"blast","surge"},new[]{"spark","frost"},new[]{"pulse","cooler"},new[]{"lens","needle"},new[]{"shell","patch"},new[]{"orbit","stride"},new[]{"mine","frost"},new[]{"reflect","shell"},new[]{"focus","spark"},new[]{"damper","shell"},new[]{"outpost","spring"},new[]{"escort","orbit"},
            new[]{"escort","outpost"},new[]{"medic","reflect"},new[]{"lance","needle"},new[]{"rocket","blast"},new[]{"lance","rocket"},new[]{"relay","spark"},new[]{"fracture","frost"},new[]{"inverter","medic"}};
        public static int N(Expedition r,string id)=>r.Stacks(id);
        public static bool Pair(Expedition r,string a,string b)=>N(r,a)>0&&N(r,b)>0;
        public static float MaxHp(Expedition r)=>Math.Max(1,(float)Math.Floor((Rules.Hull(r.hull).hp+15*N(r,"core"))*Math.Max(.4f,1-.12f*N(r,"hunger"))+.5f));
        public static float Damage(Expedition r)=>Rules.Hull(r.hull).damage*(1+.15f*N(r,"edge"))*(1+.25f*N(r,"hunger"));
        public static float Rate(Expedition r)=>Math.Min(12,Rules.Hull(r.hull).rate*(1+.12f*N(r,"spring")+(r.surge>0?.12f*N(r,"surge"):0)));
        public static float Speed(Expedition r)=>Rules.Hull(r.hull).speed*(1+.08f*N(r,"stride"))/50;
        public static float Difficulty(Expedition r)=>(1+.20f*r.elapsed/60)*(float)Math.Pow(1.20,(r.room-1)/4);
        public static float SpawnDifficulty(Expedition r,EnemyState e){
            if(e.spawnDifficulty<=0)e.spawnDifficulty=Difficulty(r);
            return e.spawnDifficulty;
        }
        public static float EnemyDamage(Expedition r,EnemyState e)=>Enemies[e.kind].damage*(float)Math.Pow(SpawnDifficulty(r,e),.65)*e.damageScale*(e.kind=="boss"&&e.bossIndex>=10?.69f:1);
        public static float EnemyMoveSpeed(Expedition r,EnemyState e)=>Enemies[e.kind].speed/50f*
            (e.kind=="ram"?1.18f:e.kind=="dart"?1.12f:e.kind=="mite"?1.55f:e.kind=="boss"&&e.bossIndex>=10?1.22f:1)*
            Math.Min(1.35f,(float)Math.Pow(SpawnDifficulty(r,e),.15))*(e.slow>0?.6f:1)*e.speedScale;
        public static float DashCooldown(Expedition r)=>3.8f*Math.Max(.35f,1-.08f*N(r,"cooler"));
        public static int Price(Expedition r,int basePrice)=>(int)Math.Ceiling(basePrice*Math.Pow(Difficulty(r),.55));
        static double Next(ref uint state){state=unchecked(state*1664525u+1013904223u);return state/4294967296.0;}
        public static void Initialize(Expedition r){
            if(r.combatInitialized)return;
            r.spawnRng=(uint)r.seed;r.combatRng=(uint)r.seed^0x85ebca6bu;r.lootRng=(uint)r.seed^0x9e3779b9u;r.combatInitialized=true;
            r.orbitClock=1.5f;r.medicClock=8;r.lanceClock=4.5f;r.rocketClock=5;
            foreach(var e in r.enemies){if(e.id<=0)e.id=r.nextEnemyId++;if(e.maxHp<=0)e.maxHp=e.hp;}
        }
        public static double RandomCombat(Expedition r)=>Next(ref r.combatRng);
        public static ArtifactDef Artifact(string id)=>Catalog.FirstOrDefault(a=>a.id==id);
        public static List<string> Choose(Expedition r,int count,bool synergy=true){
            Initialize(r);var a=Catalog.ToList();var result=new List<string>();
            while(result.Count<count&&a.Count>0){
                double pick=Next(ref r.lootRng)*a.Sum(x=>x.weight);int j=0;
                while(j<a.Count-1&&pick>=a[j].weight){pick-=a[j].weight;j++;}
                result.Add(a[j].id);a.RemoveAt(j);
            }
            if(synergy&&result.Count>=2){
                var missing=Pairs.SelectMany(p=>N(r,p[0])>0&&N(r,p[1])==0?new[]{p[1]}:N(r,p[1])>0&&N(r,p[0])==0?new[]{p[0]}:Array.Empty<string>()).ToList();
                if(missing.Count>0&&!result.Any(missing.Contains))result[result.Count-1]=missing[(int)(Next(ref r.lootRng)*missing.Count)];
            }
            return result;
        }
        // Original miniReward442: local hash, never advance lootRng.
        static uint MixMiniReward(uint x){
            x=unchecked((x^(x>>16))*0x7feb352du);
            x=unchecked((x^(x>>15))*0x846ca68bu);
            return x^(x>>16);
        }
        public static List<string> ChooseSectorReward(Expedition r){
            int count=(r.room==1||r.room%4==0)&&!r.bonusActive?3:2;
            var list=Choose(r,count);
            if(!r.bonusActive&&(Rules.CycleSlot(r.room)==6||Rules.CycleSlot(r.room)==14)){
                var pool=Catalog.Where(a=>!list.Contains(a.id)).ToArray();
                if(pool.Length>0){
                    uint hash=MixMiniReward(unchecked((uint)r.seed^(uint)r.room*0x9e3779b9u^r.lootRng^0x442f3b1u));
                    double pick=hash/4294967296.0*pool.Sum(a=>a.weight);
                    int j=0;while(j<pool.Length-1&&pick>=pool[j].weight)pick-=pool[j++].weight;
                    list.Add(pool[j].id);
                }
            }
            // Original anomalyReward456 only on room 12, never bonus or later cycles.
            if(r.room==12&&!r.bonusActive&&list.Count==3&&!list.Any(id=>Artifact(id).weight==.12)){
                var all=Catalog.Where(a=>a.weight==.12).ToArray();
                var fresh=all.Where(a=>N(r,a.id)==0).ToArray();
                var pool=fresh.Length>0?fresh:all;
                if(pool.Length>0){
                    uint hash=unchecked(((uint)r.seed^0x456f19u)*0x9e3779b1u);
                    list[2]=pool[(int)((hash>>16)%(uint)pool.Length)].id;
                }
            }
            return list;
        }
        public static bool Grant(Expedition r,string id){
            if(Artifact(id)==null)return false;
            float old=MaxHp(r);var stack=r.artifacts.Find(a=>a.id==id);if(stack==null){r.artifacts.Add(new ArtifactStack{id=id,count=1});if(id=="medic")r.medicClock=8;if(id=="lance")r.lanceClock=4.5f;if(id=="rocket")r.rocketClock=5;if(id=="escort")r.escortClock=.6f;}else stack.count++;
            float max=MaxHp(r);r.hp=Math.Min(max,Math.Max(1,r.hp+(id=="core"?max-old:0)));return true;
        }
        public static bool TakeReward(Expedition r,string id){
            if(r.phase!="reward"||!r.offered.Contains(id)||!Grant(r,id))return false;
            r.offered.Clear();r.bonusActive=false;r.phase="exit";return true;
        }
        // Original dropCell/collectCells: bounded per-sector pickup list.
        public static void DropCell(Expedition r,EnemyState e){
            if(r.phase!="combat"||(e.kind!="ram"&&e.kind!="dart"&&e.kind!="mortar"))return;
            if(r.dashClock<=.15f&&!(e.role=="elite"&&r.hp<MaxHp(r)))return;
            if(r.cells.Count>=10)r.cells.RemoveAt(0);
            r.cells.Add(new EnergyCellState{x=e.x,z=e.z,heal=e.role=="elite"?8:0});
        }
        public static void ApplyCell(Expedition r,EnergyCellState c){
            r.dashClock=Math.Max(0,r.dashClock-1.25f);
            if(c.heal>0)r.hp=Math.Min(MaxHp(r),r.hp+MaxHp(r)*c.heal/100);
        }
        public static void Clear(Expedition r){
            foreach(var cell in r.cells)ApplyCell(r,cell);
            r.cells.Clear();r.arrivals.Clear();
            r.shards+=r.bonusActive?6:4;r.projectiles.Clear();r.mines.Clear();r.outpost=null;r.rocket=null;r.fireLinkId=0;r.fireLinkRoom=0;r.fireLinkUntil=0;
            if(r.room%4==0&&!r.bonusActive)r.hp=Math.Min(MaxHp(r),r.hp+MaxHp(r)*.12f);
            r.offered=ChooseSectorReward(r);r.phase="reward";
        }
        public static void PrepareSupply(Expedition r){
            if(r.supplyVisited)return;r.supplyVisited=true;
            r.supply=Choose(r,2,false).Select(id=>new SupplyOffer{id=id,price=Price(r,12)}).ToList();
        }
        public static bool BuySupply(Expedition r,string id){
            var o=r.supply.Find(s=>s.id==id&&!s.bought);
            if(o==null||r.shards<o.price||!Grant(r,id))return false;
            o.bought=true;r.shards-=o.price;return true;
        }
        public static bool Repair(Expedition r){
            int cost=Price(r,8);if(r.repaired||r.shards<cost||r.hp>=MaxHp(r))return false;
            r.repaired=true;r.shards-=cost;r.hp=Math.Min(MaxHp(r),r.hp+MaxHp(r)*.25f);return true;
        }
        public static int Variant(int seed,int room){
            int i=Array.IndexOf(new[]{1,2,5,6,9,10,13,14},room);
            return i==0?0:i==1?1:i>=2?(new[]{2,3,4,0,1,2}[i-2]+(i>=5?(int)((uint)seed%3):0))%5:(int)(unchecked((uint)(seed^room)*2654435761u)%5);
        }
        public static bool CanReroute(Expedition r)=>r.phase=="exit"&&!r.rerolled&&r.room!=16&&Rules.FightRoom(r.room+1)&&(r.trade==null||r.trade.done);
        public static bool Reroute(Expedition r){
            if(!CanReroute(r))return false;
            Initialize(r);r.routeRoom=r.room+1;r.routeVariant=(Variant(r.seed,r.routeRoom)+1+(int)(Next(ref r.lootRng)*4))%5;r.rerolled=true;r.elapsed+=4;return true;
        }
        public static bool CanTrial(Expedition r)=>r.phase=="exit"&&!r.bonusUsed&&Rules.FightRoom(r.room)&&(r.trade==null||r.trade.done);
        public static bool TrialElite(int seed,int room)=>unchecked((uint)(seed^(int)((uint)room*0x9e3779b9u))*0x85ebca6bu)%100<35;
        public static float EnemyRadius(EnemyState e)=>e.radiusOverride>0?e.radiusOverride:Enemies[e.kind].radius;
        public static bool StartTrial(Expedition r){
            if(!CanTrial(r))return false;
            r.bonusUsed=true;r.elapsed+=12;Begin(r,true);
            if(TrialElite(r.seed,r.room)){
                var e=r.enemies.FirstOrDefault(e=>e.kind=="ram");
                if(e!=null){e.role="elite";e.hp*=1.45f;e.maxHp=e.hp;e.radiusOverride=17;e.damageScale*=1.08f;}
            }
            return true;
        }
        public static EncounterDef Plan(int seed,int room,bool bonus=false,int routeVariant=-1){
            if(bonus)return new EncounterDef{id="bonus",name="Подкрепление",first=new[]{"ram","mortar"}.Concat(Enumerable.Repeat("mite",Math.Min(5,2+room/5))).ToArray(),reserve=Array.Empty<string>(),at=3.1f};
            int boss=-1;
            int cycleSlot=Rules.CycleSlot(room),cycle=(room-1)/16;
            if(cycleSlot==6)boss=10;else if(cycleSlot==14)boss=11;
            else if(room%4==0){int slot=(room-1)/4%4;uint s=(uint)seed,c=(uint)cycle;
                boss=slot==2&&unchecked(s+c)%5==0?8:slot==3&&unchecked(s+c)%5==2?9:slot==1&&(unchecked(s+c)&1)!=0?4:slot==3&&(unchecked((s>>1)+c)&1)!=0?5:slot==0&&(unchecked((s>>2)+c)&1)!=0&&room>4?6:slot==2?new[]{2,6,7}[(int)(unchecked((s>>2)+c)%3)]:slot;}
            if(boss>=0)return new EncounterDef{id=boss>=10?"mini424":"boss",name=BossNames[boss],bossIndex=boss,first=new[]{"boss"},reserve=Array.Empty<string>(),at=3.1f};
            int v=routeVariant>=0?routeVariant%5:Variant(seed,room);
            var plans=new[]{
                new EncounterDef{id="intercept",name="Перехват",first=new[]{"dart","mite","mite"},reserve=new[]{"ram","mite","mite"},at=3.7f},
                new EncounterDef{id="crossfire",name="Перекрёстный огонь",first=new[]{"dart","mortar","mite"},reserve=new[]{"ram","dart","mite"},at=4},
                new EncounterDef{id="swarm",name="Рой",first=Enumerable.Repeat("mite",6).ToArray(),reserve=Enumerable.Repeat("mite",4).ToArray(),at=3.8f},
                new EncounterDef{id="hunt",name="Охота",first=new[]{"ram","mite","mite"},reserve=new[]{"mortar","mite"},at=4.2f},
                new EncounterDef{id="ambush",name="Засада",first=new[]{"mortar","mite","ram"},reserve=new[]{"ram","dart","mite","mite"},at=3.5f}
            };
            var p=plans[v];var first=p.first.Concat(Enumerable.Repeat("mite",Math.Min(2,(room-1)/8))).ToList();var reserve=p.reserve.Concat(Enumerable.Repeat("mite",Math.Min(1,room/12))).ToList();
            Action<List<string>,string> replace=(a,k)=>{int j=a.LastIndexOf("mite");a[j<0?a.Count-1:j]=k;};
            if(room>=5){int slot=(room-1)%4;replace(first,slot==0?"sniper":"repair");if(room>=9){replace(reserve,slot==0?"repair":"sniper");replace(room>=13?first:reserve,slot==0?"interceptor":"splitter");}}
            if(room>=9){var pool=room%4==1?first:reserve;int j=pool.LastIndexOf("mite");if(j<0){pool=pool==first?reserve:first;j=pool.LastIndexOf("mite");}if(j>=0)pool[j]=room%4==1?"engineer":"chameleon";}
            if(Rules.Biome(room)==4){int j=first.IndexOf("mite");first[j<0?0:j]="mortar";}
            p.first=first.ToArray();p.reserve=reserve.ToArray();return p;
        }
        // Source screen coordinates use the actual overhead camera convention.
        static ArrivalPoint FromPixel(float x,float y)=>SourceArena.Point(x,y);
        // spawnOne consumes placement RNG even when a forced point overrides it.
        static ArrivalPoint RandomSpawn(Expedition r){
            ArrivalPoint p=null;
            for(int i=0;i<30;i++){
                p=FromPixel(24+(float)Next(ref r.spawnRng)*312,30+(float)Next(ref r.spawnRng)*450);
                if(Distance(r.x,r.z,p.x,p.z)>2.1f)return p;
            }
            return FromPixel(r.x>0?336:24,r.z>0?490:30);
        }
        public static EnemyState Spawn(Expedition r,string kind,float x,float z,int bossIndex=-1,bool mini=false,bool randomPosition=false,bool encounterModifiers=true){
            var random=RandomSpawn(r);if(randomPosition){x=random.x;z=random.z;}
            var d=Enemies[kind];float difficulty=Difficulty(r),hp=d.hp*(float)Math.Pow(difficulty,.95)*(mini?.48f:1);
            if(encounterModifiers&&r.encounter=="swarm"&&kind=="mite")hp*=.52f;
            if(encounterModifiers&&r.encounter=="crossfire"&&kind=="dart")hp*=.86f;
            var e=new EnemyState{id=r.nextEnemyId++,kind=kind,x=x,z=z,hp=hp,maxHp=hp,bossIndex=bossIndex,spawnDifficulty=difficulty,attack=kind=="boss"?1.5f:.65f+(float)Next(ref r.spawnRng)*.7f};
            e.cryo=encounterModifiers&&kind=="mortar"&&Rules.Biome(r.room)==4;
            if(encounterModifiers&&r.encounter=="swarm"&&kind=="mite"){e.damageScale=.75f;e.speedScale=1.13f;e.radiusOverride=8;}
            if(encounterModifiers&&r.encounter=="crossfire"&&kind=="dart"){e.role="strafe";e.damageScale=.85f;}
            if(mini){e.radiusOverride=19;e.attack=2.1f;}
            r.enemies.Add(e);return e;
        }
        // Old saves have no denominator; recover the original planned total before adding reinforcements.
        public static int PlannedEncounterTotal(Expedition r){
            var p=Plan(r.seed,r.room,r.bonusActive,r.routeRoom==r.room?r.routeVariant:-1);
            return p.first.Length+p.reserve.Length;
        }
        public static void AddEncounterUnits(Expedition r,int count){
            if(r.encounterTotal<=0)r.encounterTotal=PlannedEncounterTotal(r);
            r.encounterTotal+=count;
        }
        public static void Begin(Expedition r,bool bonus){
            Initialize(r);r.bonusActive=bonus;r.roomTime=0;r.enemies.Clear();r.projectiles.Clear();r.mines.Clear();r.cells.Clear();r.outpost=null;r.rocket=null;r.fireLinkId=0;r.fireLinkRoom=0;r.fireLinkUntil=0;r.counterClock=0;r.invulnerability=.6f;r.focusId=0;r.focusHits=0;
            var p=Plan(r.seed,r.room,bonus,r.routeRoom==r.room?r.routeVariant:-1);r.encounter=p.id;r.reserve=p.reserve.ToList();r.encounterTotal=p.first.Length+p.reserve.Length;r.reserveAt=p.at;r.phase="combat";
            r.arrivals.Clear();
            if(p.id=="boss"||p.id=="mini424"){Spawn(r,"boss",0,2.68f,p.bossIndex,p.id=="mini424");return;}
            (float x,float y)[] positions=p.id=="crossfire"?new (float,float)[]{(48,220),(312,220),(180,70),(180,480),(45,100),(315,100),(180,140)}:
                p.id=="swarm"?new (float,float)[]{(46,125),(100,98),(160,80),(220,84),(282,105),(322,149),(60,260),(300,260)}:
                p.id=="hunt"?new (float,float)[]{(180,105),(55,250),(305,245),(50,110),(310,110)}:
                new (float,float)[]{(180,188),(77,237),(283,236),(60,440),(180,105),(45,132),(316,135),(180,45)};
            for(int i=0;i<p.first.Length;i++){
                string kind=p.first[i];var point=positions[i%positions.Length];var pos=FromPixel(point.x,point.y);
                var e=Spawn(r,kind,pos.x,pos.z,randomPosition:bonus||Distance(r.x,r.z,pos.x,pos.z)<1.9f);
                if(p.id=="hunt"&&i==0){e.role="elite";e.hp*=2;e.maxHp=e.hp;e.radiusOverride=18;e.damageScale*=1.1f;e.speedScale*=1.12f;}
                if(!bonus&&r.room==1&&kind=="dart")e.attack=.85f;else e.attack+=i*.22f;
            }
        }
        public static float Distance(float x,float z,float a,float b){float dx=x-a,dz=z-b;return (float)Math.Sqrt(dx*dx+dz*dz);}
        public static bool Cloaked(Expedition r,EnemyState e)=>e.kind=="chameleon"&&e.cloaked&&e.wind<=0&&Distance(r.x,r.z,e.x,e.z)>1.1f;
        // Source targetFrom includes cloaked enemies. Directed aiming opts
        // out; area/proc selection opts in explicitly at each call site.
        public static IEnumerable<EnemyState> Targets(Expedition r,float x,float z,float radius,int limit,EnemyState exclude=null,bool includeCloaked=false)=>
            r.enemies.Where(e=>e!=exclude&&e.hp>0&&Distance(x,z,e.x,e.z)<radius&&(includeCloaked||!Cloaked(r,e))).OrderBy(e=>Distance(x,z,e.x,e.z)).ThenBy(e=>e.id).Take(limit).ToArray();
        public static bool Arrivals(Expedition r,Effect fx=null){
            if(r.phase!="combat"||r.hp<=0||r.reserve.Count==0)return false;
            if(r.arrivals.Count==0&&(r.roomTime>=r.reserveAt-.8f||r.enemies.All(e=>e.hp<=0))){
                var points=new[]{FromPixel(28,85),FromPixel(332,85),FromPixel(28,470),FromPixel(332,470),
                    FromPixel(180,34),FromPixel(180,490),FromPixel(28,260),FromPixel(332,260)};
                r.arrivals=points.OrderByDescending(p=>Distance(r.x,r.z,p.x,p.z)).Take(r.reserve.Count).ToList();
                r.reserveAt=r.enemies.All(e=>e.hp<=0)?r.roomTime+.65f:Math.Max(r.reserveAt,r.roomTime+.65f);
            }
            if(r.arrivals.Count==0||r.roomTime<r.reserveAt)return false;
            for(int i=0;i<r.reserve.Count;i++){
                var p=r.arrivals[i%r.arrivals.Count];var e=Spawn(r,r.reserve[i],p.x,p.z);
                e.attack=Math.Max(e.attack,.85f+i*.28f);
                fx?.Invoke(e.x,e.z,e.x,e.z,"reinforcement-arrival");
            }
            r.reserve.Clear();r.arrivals.Clear();return true;
        }
        public delegate void Effect(float x,float z,float tx,float tz,string kind);
        // Bounded proc traversal: no unbounded self-recursive explosions.
        // One proc context for a root hit and its recursive children.
        public sealed class DamageContext { public int count; public bool relay,critical; }
        public const int DamageTickLimit=256,DamageRootLimit=64;
        static bool CanSecondary(Expedition r,DamageContext root,int depth)=>depth<=4&&root.count<DamageRootLimit&&r.damageEvents<DamageTickLimit;
        public static void Hit(Expedition r,EnemyState e,float amount,string source,Effect fx=null,int depth=0,int mask=0,int chain=0,DamageContext root=null,float coefficient=-1){
            if(e==null||e.hp<=0||amount<=0||!float.IsFinite(amount)||depth>4)return;
            root??=new DamageContext();
            if(depth>0&&!CanSecondary(r,root,depth))return;
            root.count++;r.damageEvents++;
            float coef=coefficient>=0?coefficient:depth==0?1:0;
            float baseDamage=Damage(r);
            if(source=="shot"&&depth==0&&N(r,"fracture")>0&&e.kind!="boss"&&amount<e.hp){
                float ratio=Math.Min(.20f,.08f+.04f*(N(r,"fracture")-1))+(Pair(r,"fracture","frost")&&e.slow>0?.05f:0);
                if(e.hp-amount<=e.maxHp*ratio+.000001f){amount=e.hp;fx?.Invoke(e.x,e.z,EnemyRadius(e)/50,0,"fracture");}
            }
            float oldHp=e.hp,dealt=Math.Min(e.hp,amount);
            e.hp-=amount;
            // Source damage(): count actual damage, not overkill, once per
            // successful damage call, including secondary proc events.
            string ledgerKey=string.IsNullOrEmpty(source)||source.Length>80?"unknown":source;
            if(!r.damageBySource.ContainsKey(ledgerKey)&&r.damageBySource.Count>=127)ledgerKey="unknown";
            r.damageBySource.TryGetValue(ledgerKey,out double previousDamage);
            r.damageBySource[ledgerKey]=previousDamage+dealt;
            if(e.kind=="boss"&&e.hp>0)fx?.Invoke(e.x,e.z,e.id,oldHp,"boss-armor-hit");
            bool visualCritical=source=="shot"&&amount>baseDamage*1.5f;
            fx?.Invoke(e.x,e.z,dealt,0,visualCritical?"critical-number":"hit-number");
            // Presentation only; identify the surviving unit, not a nearby target.
            if(source=="shot"&&e.hp>0)fx?.Invoke(e.x,e.z,e.id,visualCritical?1:0,"enemy-body-impact");
            if(source=="needle"||source=="storm"||source=="spark"||source=="bounce"||source=="orbit"||source=="pulse"||source=="blast")
                fx?.Invoke(e.x,e.z,EnemyRadius(e)/50,0,"feel-proc-"+source);
            if(e.hp<=0){
                float delay=source=="blast"&&Pair(r,"blast","surge")?chain*.055f:0;
                fx?.Invoke(e.x,e.z,e.id,delay,"feel-break");
                r.kills++;r.surge=3;DropCell(r,e);var d=Enemies[e.kind];
                float factor=e.bossIndex>=10?.72f:r.encounter=="swarm"&&e.kind=="mite"?.65f:e.role=="elite"?1.5f:1;
                r.shards+=(int)Math.Floor(d.shards*Math.Pow(Difficulty(r),.55)*factor);
                float playerHp=r.hp;
                r.hp=Math.Min(MaxHp(r),r.hp+Math.Min(1.5f*N(r,"patch"),.04f*MaxHp(r))*(Pair(r,"shell","patch")&&r.hp<MaxHp(r)*.5f?1.5f:1));
                if(r.hp>playerHp)fx?.Invoke(r.x,r.z,0,0,"feel-repair");
                fx?.Invoke(e.x,e.z,e.x,e.z,"kill");
                if(e.kind=="splitter"){
                    foreach(int side in new[]{-1,1}){
                        // spawnOne rather than encounterUnit: no swarm-role modifiers.
                        var child=Spawn(r,"mite",Math.Clamp(e.x-side*.44f,-3.28f,3.28f),Math.Clamp(e.z-side*.18f,-4.88f,4.88f),encounterModifiers:false);
                        float hp=Enemies["mite"].hp*(float)Math.Pow(Difficulty(r),.95)*.48f;
                        child.hp=child.maxHp=hp;child.radiusOverride=7;child.damageScale=.65f;child.speedScale=1.12f;child.role=null;
                    }
                    AddEncounterUnits(r,2);
                    fx?.Invoke(e.x,e.z,.5f,0,"split-release");
                }
                // Original relay453: eligible direct kills and selected depth-1
                // weapons, once per root; no recursive proc from relay hits.
                if(r.phase=="combat"&&N(r,"relay")>0&&!root.relay&&depth<4&&
                    (depth==0||depth==1&&(source=="lance"||source=="rocket"||source=="escort"||source=="outpost"||source=="orbit"||source=="mine"||source=="pulse"))){
                    root.relay=true;
                    bool paired=Pair(r,"relay","spark");float range=paired?1.7f:1.36f;var from=e;
                    for(int i=0;i<(paired?4:3)&&CanSecondary(r,root,depth+1);i++){
                        var o=Targets(r,from.x,from.z,range,1,from).FirstOrDefault();if(o==null)break;
                        fx?.Invoke(from.x,from.z,o.x,o.z,"relay-"+i);
                        Hit(r,o,.9f*baseDamage*N(r,"relay")*(float)Math.Pow(.75,i),"relay",fx,depth+1,31,0,root);
                        if(o.hp>0)break;from=o;
                    }
                }
                if(N(r,"blast")>0&&((mask&2)==0||Pair(r,"blast","surge")&&source=="blast"&&chain<3)){
                    int level=(mask&2)==0?0:chain;
                    fx?.Invoke(e.x,e.z,1.56f,level*.055f,"feel-blast-wave");
                    foreach(var o in Targets(r,e.x,e.z,1.56f,12,e,includeCloaked:true)){
                        if(!CanSecondary(r,root,depth+1))break;
                        fx?.Invoke(e.x,e.z,o.x,o.z,"blast");
                        Hit(r,o,.65f*baseDamage*N(r,"blast")*(float)Math.Pow(.65,level),"blast",fx,depth+1,mask|2,level+1,root,.20f);
                    }
                }
            }
            // Reference ordering: needle, storm, frost, spark, bounce.
            // Roll even when coefficient is zero, matching source combat RNG.
            if(N(r,"needle")>0&&e.hp>0&&(mask&8)==0){
                bool forced=depth==0&&source=="shot"&&root.critical&&Pair(r,"lens","needle");
                bool rolled=RandomCombat(r)<(1-Math.Pow(.8,N(r,"needle")))*coef;
                if((forced||rolled)&&CanSecondary(r,root,depth+1))
                    Hit(r,e,.35f*baseDamage*N(r,"needle"),"needle",fx,depth+1,mask|8,chain,root,0);
            }
            if(N(r,"storm")>0&&(mask&16)==0&&RandomCombat(r)<(1-Math.Pow(.92,N(r,"storm")))*coef)
                foreach(var o in Targets(r,e.x,e.z,3.2f,5,e,includeCloaked:true)){
                    if(!CanSecondary(r,root,depth+1))break;
                    fx?.Invoke(e.x,e.z,o.x,o.z,"storm");
                    Hit(r,o,.6f*baseDamage*N(r,"storm"),"storm",fx,depth+1,mask|16,chain,root,.25f);
                }
            if(N(r,"frost")>0&&e.hp>0&&RandomCombat(r)<(1-Math.Pow(.8,N(r,"frost")))*coef){
                if(e.slow<=0)fx?.Invoke(e.x,e.z,EnemyRadius(e)/50,0,"feel-proc-frost");
                e.slow=2;
            }
            if(N(r,"spark")>0&&(mask&1)==0&&RandomCombat(r)<(1-Math.Pow(.82,N(r,"spark")))*coef){
                bool conductive=Pair(r,"spark","frost");
                var candidates=Targets(r,e.x,e.z,2.2f,conductive?int.MaxValue:2,e,includeCloaked:true);
                var targets=conductive?candidates.OrderByDescending(o=>o.slow>0).ThenBy(o=>Distance(e.x,e.z,o.x,o.z)).ThenBy(o=>o.id).Take(2):candidates;
                foreach(var o in targets){
                    if(!CanSecondary(r,root,depth+1))break;
                    if(conductive&&o.slow>0)fx?.Invoke(o.x,o.z,EnemyRadius(o)/50,0,"feel-proc-frost");
                    fx?.Invoke(e.x,e.z,o.x,o.z,"spark");
                    Hit(r,o,.45f*baseDamage*(conductive&&o.slow>0?1.8f:1),"spark",fx,depth+1,mask|1,chain,root,.35f);
                }
            }
            if(N(r,"bounce")>0&&(mask&4)==0&&RandomCombat(r)<(1-Math.Pow(.75,N(r,"bounce")))*coef)
                foreach(var o in Targets(r,e.x,e.z,2.9f,1,e,includeCloaked:true)){
                    if(!CanSecondary(r,root,depth+1))break;
                    fx?.Invoke(e.x,e.z,o.x,o.z,"bounce");
                    Hit(r,o,.75f*baseDamage,"bounce",fx,depth+1,mask|4,chain,root,.45f);
                }
        }
        public static void Hurt(Expedition r,float amount,Effect fx=null,string source="unknown",int bossIndex=-1){
            if(r.invulnerability>0||r.hp<=0||amount<=0||!float.IsFinite(amount))return;
            amount*=100f/(100+8*N(r,"shell"));
            if(r.damperArmed&&N(r,"damper")>0){r.damperArmed=false;amount*=1-Math.Min(.70f,Math.Min(.60f,.35f+.10f*(N(r,"damper")-1))+(Pair(r,"damper","shell")?.10f:0));fx?.Invoke(r.x,r.z,r.x,r.z,"damper-absorb");}
            r.hp=Math.Max(0,r.hp-amount);
            // Source hurt(): post-armor damage is recorded before inverter
            // healing, with the original 1-decimal hit readout.
            r.hitTaken+=amount;
            r.lastHit=new RecordedHit{source=string.IsNullOrEmpty(source)||source.Length>80?"unknown":source,
                amount=(float)Math.Round(amount,1,MidpointRounding.AwayFromZero),room=r.room,
                time=(float)Math.Round(r.elapsed,2,MidpointRounding.AwayFromZero),bossIndex=source=="boss"&&bossIndex>=0&&bossIndex<12?bossIndex:-1};
            r.invulnerability=.38f;fx?.Invoke(r.x,r.z,r.x,r.z,"player-hit");
            if(r.phase=="combat"&&r.hp>0&&r.hp<=MaxHp(r)*.4f&&N(r,"inverter")>0&&r.inverterClock<=0){
                var targets=Targets(r,r.x,r.z,1.4f,5,includeCloaked:true).ToArray();
                if(targets.Length>0){
                    r.inverterClock=12;var root=new DamageContext{relay=true};
                    foreach(var e in targets){fx?.Invoke(r.x,r.z,e.x,e.z,"inverter");Hit(r,e,Damage(r)*N(r,"inverter"),"inverter",fx,1,2,0,root);}
                    if(Pair(r,"inverter","medic")){
                        float before=r.hp;r.hp=Math.Min(MaxHp(r),r.hp+MaxHp(r)*.03f);
                        if(r.hp>before)fx?.Invoke(r.x,r.z,0,0,"feel-repair");
                    }
                }
            }
        }
    }
}
