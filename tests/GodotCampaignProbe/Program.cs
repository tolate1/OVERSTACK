using System.Numerics;
using System.Text.Json;
using Overstack;

// This is a deterministic automated player, NOT a proof of human balance or
// visual parity. It uses only bounded movement, dash, normal combat ticks,
// earned rewards and earned supply purchases. No damage/HP/enemy overrides.
// The policy reads exact tactical state and is more informed than a human.
record SectorResult(int Sector,string Encounter,int InitialEnemies,int Kills,float Hp,float MaxHp,float Threat,int Shards,string Reward,bool Cleared);
record Attempt(string Hull,int Seed,bool Evacuated,string Reason,int LastSector,int Kills,float Hp,float Threat,int Repairs,List<SectorResult> Sectors);
static class Probe {
    const float Dt=1f/60;
    static Vector2 Pos(Expedition r)=>new(r.x,r.z);
    static Vector2 Pos(EnemyState e)=>new(e.x,e.z);
    static Vector2 Bounds(Vector2 p)=>new(Math.Clamp(p.X,-3.35f,3.35f),Math.Clamp(p.Y,-4.85f,4.85f));
    static Vector2 Unit(Vector2 v)=>v.LengthSquared()>.00001f?Vector2.Normalize(v):Vector2.Zero;
    static readonly Vector2[] Directions=Enumerable.Range(0,16).Select(i=>new Vector2(MathF.Cos(i*MathF.Tau/16),MathF.Sin(i*MathF.Tau/16))).Append(Vector2.Zero).ToArray();
    static AttackZone[] Zones(Expedition r,EnemyState e){
        if(e.kind=="boss")return e.attackPattern=="volley"?Array.Empty<AttackZone>():BossTactics.Zones(r,e);
        if(e.cryo)return new[]{CombatSimulation.CryoZone(e)};
        var angle=MathF.Atan2(e.aimZ-e.z,e.aimX-e.x);
        return e.kind switch {
            "ram"=>new[]{new AttackZone{kind="lane",x=e.x,z=e.z,angle=angle,length=2.35f,half=.44f}},
            "mortar"=>new[]{new AttackZone{kind="disk",x=e.aimX,z=e.aimZ,outer=.82f}},
            "sniper" or "turret"=>new[]{new AttackZone{kind="lane",x=e.x,z=e.z,angle=angle,length=9,half=.25f}},
            "mite" or "interceptor" or "chameleon"=>new[]{new AttackZone{kind="disk",x=e.x,z=e.z,outer=.72f}},
            _=>Array.Empty<AttackZone>()
        };
    }
    static float ProjectileRisk(Expedition r,Vector2 start,Vector2 end,float seconds){
        float risk=0;
        foreach(var b in r.projectiles){
            if(b.life<=0)continue;
            var p=new Vector2(b.x,b.z);var velocity=new Vector2(b.vx,b.vz);
            var rel=start-p;var relative=(end-start)/seconds-velocity;
            float time=Math.Clamp(-Vector2.Dot(rel,relative)/Math.Max(.00001f,relative.LengthSquared()),0,Math.Min(seconds,b.life));
            float dist=(rel+relative*time).Length();
            float limit=.28f+b.radius+.07f;
            if(dist<limit)risk+=18+(limit-dist)*25;
            else if(dist<limit+.25f)risk+=(limit+.25f-dist)*8;
        }
        return risk;
    }
    static float Threat(Expedition r,Vector2 start,Vector2 end,float seconds){
        float risk=ProjectileRisk(r,start,end,seconds);
        foreach(var e in r.enemies){
            if(e.hp<=0)continue;
            float d=Vector2.Distance(end,Pos(e));
            float safe=e.kind=="boss"?1.5f:e.kind=="ram"?1.2f:e.kind=="mite"?.95f:.85f;
            if(d<safe)risk+=(safe-d)*5;
            if(e.wind>0&&e.wind<=seconds+.15f){
                var at=Vector2.Lerp(start,end,Math.Clamp(e.wind/seconds,0,1));
                if(Zones(r,e).Any(zone=>zone.Hits(at.X,at.Y,.20f)))risk+=20;
            }
        }
        return risk;
    }
    static (Vector2 dir,bool dash) ChooseMotion(Expedition r){
        var start=Pos(r);float speed=CombatRules.Speed(r);
        var target=r.enemies.Where(e=>e.hp>0).OrderBy(e=>Vector2.Distance(start,Pos(e))).FirstOrDefault();
        if(target==null)return (Unit(-start),false);
        Vector2 toward=Unit(Pos(target)-start);
        float ideal=r.hull=="frontier"?2.9f:2.55f;
        Vector2 tangent=new(-toward.Y,toward.X);
        Vector2 desired=Unit(toward*Math.Clamp((Vector2.Distance(start,Pos(target))-ideal)*1.6f,-1,1)+tangent*.65f);
        float best=float.NegativeInfinity;Vector2 choice=Vector2.Zero;
        foreach(var dir in Directions){
            var mid=Bounds(start+dir*speed*.27f);var end=Bounds(start+dir*speed*.54f);
            float distance=Vector2.Distance(end,Pos(target));
            float value=-MathF.Abs(distance-ideal)*2.1f-Math.Max(0,distance-3.3f)*6;
            value+=Vector2.Dot(dir,desired)*.65f;
            value-=Threat(r,start,mid,.27f)+Threat(r,start,end,.54f)*.7f;
            value-=Math.Max(0,Math.Abs(end.X)-2.9f)*1.4f+Math.Max(0,Math.Abs(end.Y)-4.3f)*1.4f;
            if(value>best){best=value;choice=dir;}
        }
        var normal=Bounds(start+choice*speed*.25f);
        if(r.dashClock>0||r.invulnerability>0||Threat(r,start,normal,.25f)<13)return (choice,false);
        // Legal dash: one direction, 1.76 units, production cooldown/damage.
        float dashBest=float.NegativeInfinity;Vector2 dashChoice=choice;
        foreach(var dir in Directions.Where(v=>v.LengthSquared()>.5f)){
            var end=Bounds(start+dir*1.76f);
            float d=Vector2.Distance(end,Pos(target));
            float score=-Threat(r,end,end,.4f)-MathF.Abs(d-ideal)*2-Math.Max(0,d-3.3f)*6;
            if(score>dashBest){dashBest=score;dashChoice=dir;}
        }
        return dashBest>-18?(dashChoice,true):(choice,false);
    }
    static double RewardScore(Expedition r,string id){
        float health=r.hp/CombatRules.MaxHp(r);
        return id switch {
            "core"=>6+(1-health)*10,
            "medic"=>7+(1-health)*11,
            "patch"=>6+(1-health)*12,
            "shell"=>6+(1-health)*6,
            "edge"=>8,
            "spring"=>7.8,
            "lance"=>7.3,
            "rocket"=>7.2,
            "escort"=>6.7,
            "lens"=>5.2,
            "reflect"=>5.4,
            "stride"=>5.3,
            "cooler"=>5,
            "hunger"=>health>.8f?4:-6,
            "orbit"=>4.5,
            "blast"=>4.8,
            "focus"=>5.1,
            "fracture"=>3.1,
            "damper"=>4.6,
            _=>3
        };
    }
    static Attempt Run(string hull,int seed){
        var p=new Profile{hull=hull,run=new Expedition{id="campaign-"+seed+"-"+hull,seed=seed,hull=hull,hp=Rules.Hull(hull).hp}};
        var r=p.run;
        ExpeditionFlow.EnterBattle(r,1);
        var sectors=new List<SectorResult>();int repairs=0;
        for(int count=0;count<12;count++){
            int room=r.room,initial=r.enemies.Count+r.reserve.Count,kills=r.kills;
            string encounter=r.encounter;Vector2 input=Vector2.Zero;int tick=0;
            // Keep simulation bounded. No reset or healing after a failed room.
            for(;tick<10800&&r.hp>0&&(r.enemies.Count+r.reserve.Count>0);tick++){
                r.dashClock=Math.Max(0,r.dashClock-Dt);
                if(tick%4==0){
                    var action=ChooseMotion(r);input=action.dir;
                    if(action.dash&&r.dashClock<=0){r.facingX=input.X;r.facingZ=input.Y;CombatSimulation.Dash(r,null);}
                }
                CombatSimulation.Tick(r,Dt,null,()=>ExpeditionFlow.Move(r,input.X,input.Y,Dt));
            }
            bool cleared=r.hp>0&&r.enemies.Count+r.reserve.Count==0;
            if(!cleared){
                sectors.Add(new(room,encounter,initial,r.kills-kills,r.hp,CombatRules.MaxHp(r),r.elapsed,r.shards,null,false));
                return new(hull,seed,false,r.hp<=0?"destroyed":"encounter timeout",room,r.kills,r.hp,r.elapsed,repairs,sectors);
            }
            CombatRules.Clear(r);
            var reward=r.offered.OrderByDescending(id=>RewardScore(r,id)).First();
            if(!CombatRules.TakeReward(r,reward))throw new InvalidOperationException("Production reward failed");
            sectors.Add(new(room,encounter,initial,r.kills-kills,r.hp,CombatRules.MaxHp(r),r.elapsed,r.shards,reward,true));
            Console.WriteLine($"CAMPAIGN sector={room} hull={hull} seed={seed} kills={r.kills} hp={r.hp:F1}/{CombatRules.MaxHp(r):F1} threat={r.elapsed:F1} reward={reward}");
            // Optional legal supply visit. Spend only actually earned shards.
            if(Rules.ShopRoom(r.room+1)&&r.room!=16){
                if(!ExpeditionFlow.VisitSupply(r))throw new InvalidOperationException("Supply route");
                if(r.hp<CombatRules.MaxHp(r)*.85f&&CombatRules.Repair(r))repairs++;
                foreach(var offer in r.supply.OrderByDescending(o=>RewardScore(r,o.id)).ToArray())
                    if(RewardScore(r,offer.id)>=5&&r.shards>=offer.price)CombatRules.BuySupply(r,offer.id);
            }
            if(!ExpeditionFlow.Advance(r))throw new InvalidOperationException("Advance route");
            if(r.phase=="evac"){
                ExpeditionFlow.Finish(p,true);
                return new(hull,seed,true,"evacuated",room,r.kills,r.hp,r.elapsed,repairs,sectors);
            }
        }
        return new(hull,seed,false,"route did not reach evacuation",r.room,r.kills,r.hp,r.elapsed,repairs,sectors);
    }
    static void CheckRocket(){
        var r=new Expedition{hull="scout",hp=100,phase="combat",x=0,z=0};
        CombatRules.Initialize(r);CombatRules.Grant(r,"rocket");r.rocketClock=0;
        var target=CombatRules.Spawn(r,"ram",0,2);target.hp=target.maxHp=10000;
        var other=CombatRules.Spawn(r,"mite",0,3.1f);other.hp=other.maxHp=10000;
        CombatSimulation.TickRocket(r,0,null);
        if(r.rocket==null||r.rocket.radius!=.76f)throw new Exception("Rocket base radius");
        float amount=r.rocket.damage;
        target.z=4;other.z=2.90f;
        CombatSimulation.TickRocket(r,.64f,null);
        if(target.hp!=10000||other.hp!=10000)throw new Exception("Early damage");
        CombatSimulation.TickRocket(r,.011f,null);
        if(r.rocket!=null||target.hp!=10000||Math.Abs(other.hp-(10000-amount))>.01f)throw new Exception("Fixed-target blast and body radius");
        CombatSimulation.TickRocket(r,.02f,null);
        if(Math.Abs(other.hp-(10000-amount))>.01f)throw new Exception("Repeated damage");
        Console.WriteLine("GODOT_ROCKET_DOMAIN_OK fixed target body radius delayed single impact");
    }
    static void CheckLance(){
        var r=new Expedition{hull="scout",hp=100,phase="combat",x=0,z=0};
        CombatRules.Initialize(r);CombatRules.Grant(r,"lance");CombatRules.Grant(r,"needle");CombatRules.Grant(r,"rocket");
        r.lanceClock=0;
        var list=new List<EnemyState>();
        foreach(float z in new[]{1f,2f,3f,4.9f,5.7f}){
            var e=CombatRules.Spawn(r,"ram",0,z);e.hp=e.maxHp=10000;list.Add(e);
        }
        CombatSimulation.TickLance(r,null);
        if(list.Take(4).Any(e=>e.hp>=10000||e.heatUntil!=3)||list[4].hp!=10000||r.lanceClock!=4.5f)throw new Exception("Lance paired finite segment / heat");
        Console.WriteLine("GODOT_LANCE_DOMAIN_OK paired range=5 limit=4 thermal mark");
    }
    static void CheckAuxiliary(){
        var r=new Expedition{hull="scout",hp=100,phase="combat",x=0,z=0};
        CombatRules.Initialize(r);
        foreach(string id in new[]{"escort","outpost","medic","reflect","orbit","spring"})CombatRules.Grant(r,id);
        var p=CombatSimulation.EscortPosition(r);
        var marked=CombatRules.Spawn(r,"ram",p.x,p.z+.5f);marked.hp=marked.maxHp=10000;
        var near=CombatRules.Spawn(r,"ram",0,2.5f);near.hp=near.maxHp=10000;
        var events=new List<string>();
        CombatRules.Effect fx=(x,z,tx,tz,kind)=>events.Add(kind);
        r.escortClock=0;CombatSimulation.TickAuxiliary(r,0,fx);
        if(r.fireLinkId!=marked.id||Math.Abs(r.fireLinkUntil-2.2f)>.001f||r.escortClock!=1.2f)throw new Exception("Escort designation");
        r.outpost=new OutpostState{x=marked.x,z=marked.z+.6f,shot=0};
        near.x=r.outpost.x;near.z=r.outpost.z+.05f;
        float hp=marked.hp,damage=CombatRules.Damage(r);
        CombatSimulation.TickAuxiliary(r,0,fx);
        if(Math.Abs(marked.hp-(hp-.9f*damage))>.01f||near.hp!=10000||r.fireLinkId!=0||r.outpost.shot!=.8f||events.Count(k=>k=="fire-link")!=1)throw new Exception("Coordinated priority and damage");
        r.outpost.shot=0;CombatSimulation.TickAuxiliary(r,0,fx);
        if(Math.Abs(near.hp-(10000-.6f*damage))>.01f||events.Count(k=>k=="fire-link")!=1)throw new Exception("Designation consumed");
        r.fireLinkId=marked.id;r.fireLinkRoom=r.room;r.fireLinkUntil=2.2f;r.activeTime=2.2f;
        if(CombatSimulation.IsDesignated(r,marked))throw new Exception("Designation expired");
        r.fireLinkUntil=5;r.fireLinkRoom=r.room+1;
        if(CombatSimulation.IsDesignated(r,marked))throw new Exception("Cross-room designation");
        r.medicClock=3; if(!CombatSimulation.ServiceLoop(r,fx)||r.medicClock!=1)throw new Exception("Service reduction");
        if(!CombatSimulation.ServiceLoop(r,fx)||r.medicClock!=0||CombatSimulation.ServiceLoop(r,fx))throw new Exception("Service clamp");
        r.phase="reward";r.medicClock=8;if(CombatSimulation.ServiceLoop(r,fx)||r.medicClock!=8)throw new Exception("Service outside combat");
        Console.WriteLine("GODOT_AUX_DOMAIN_OK priority single consume expiry room scope service clamp");
    }
    static void CheckDefenseRelay(){
        var r=new Expedition{hull="scout",hp=100,phase="combat",x=0,z=0};
        CombatRules.Initialize(r);
        foreach(string id in new[]{"relay","spark","damper","shell","inverter","medic"})CombatRules.Grant(r,id);
        var list=new List<EnemyState>();
        for(int i=0;i<6;i++){var e=CombatRules.Spawn(r,"ram",-3.2f+i*1.5f,0);e.hp=e.maxHp=1;list.Add(e);}
        var events=new List<string>();CombatRules.Effect fx=(x,z,tx,tz,kind)=>events.Add(kind);
        CombatRules.Hit(r,list[0],100,"lance",fx,1);
        if(events.Count(k=>k.StartsWith("relay-"))!=4||list.Take(5).Any(e=>e.hp>0)||list[5].hp<=0)throw new Exception("Relay bound and range");
        r.enemies.Clear();var target=CombatRules.Spawn(r,"ram",.8f,0);target.hp=target.maxHp=10000;
        float max=CombatRules.MaxHp(r);r.hp=max*.4f;r.damperArmed=true;r.invulnerability=0;r.inverterClock=0;
        float expected=r.hp-10*100f/108*.55f+max*.03f;
        CombatRules.Hurt(r,0,fx);if(!r.damperArmed)throw new Exception("Zero damage consumed damper");
        CombatRules.Hurt(r,10,fx);
        if(r.damperArmed||Math.Abs(r.hp-expected)>.01f||r.inverterClock!=12||!events.Contains("damper-absorb")||!events.Contains("inverter"))throw new Exception("Defense and feedback");
        float hp=r.hp;CombatRules.Hurt(r,10,fx);if(r.hp!=hp)throw new Exception("Invulnerability");
        Console.WriteLine("GODOT_DEFENSE_DOMAIN_OK relay four links damper feedback");
    }
    static void CheckProcBudget(){
        var r=new Expedition{hull="scout",hp=100,phase="combat",x=0,z=0};
        CombatRules.Initialize(r);
        var e=CombatRules.Spawn(r,"ram",0,1);e.hp=e.maxHp=10000;
        var root=new CombatRules.DamageContext();
        for(int i=0;i<80;i++)CombatRules.Hit(r,e,1,"needle",depth:1,root:root);
        if(root.count!=64||r.damageEvents!=64||e.hp!=9936)throw new Exception("Root budget");
        for(int i=0;i<250;i++)CombatRules.Hit(r,e,1,"needle",depth:1);
        if(r.damageEvents!=256||e.hp!=9744)throw new Exception("Global budget");
        CombatRules.Hit(r,e,1,"shot");if(e.hp!=9743)throw new Exception("Direct hit at global cap");
        r.damageEvents=0;CombatRules.Grant(r,"lens");CombatRules.Grant(r,"needle");
        float hp=e.hp;CombatRules.Hit(r,e,1,"shot",root:new CombatRules.DamageContext{critical=true});
        if(Math.Abs(e.hp-(hp-1-.35f*CombatRules.Damage(r)))>.01f)throw new Exception("Guaranteed critical piercer");
        r.artifacts.Clear();CombatRules.Grant(r,"fracture");CombatRules.Grant(r,"frost");
        e.maxHp=100;e.hp=22;e.slow=2;CombatRules.Hit(r,e,10,"shot");
        if(e.hp>0)throw new Exception("Cold fracture threshold");
        Console.WriteLine("GODOT_PROC_BUDGET_OK root=64 tick=256 direct hit preserved critical piercer cold fracture");
    }
    static void CheckPilot(){
        var r=new Expedition{hull="vector",hp=90,phase="combat",x=0,z=0,facingX=1,facingZ=0};
        CombatRules.Initialize(r);
        foreach(string id in new[]{"focus","spark","pulse","cooler","damper","orbit","stride"})CombatRules.Grant(r,id);
        r.dashClock=0;r.invulnerability=0;r.orbitClock=1;
        r.projectiles.Add(new ProjectileState{x=0,z=.15f,vx=0,vz=-1,life=1});
        var e=CombatRules.Spawn(r,"ram",1.76f,1);e.hp=e.maxHp=10000;
        float hp=e.hp;var events=new List<string>();
        CombatRules.Effect fx=(x,z,tx,tz,kind)=>events.Add(kind);
        CombatSimulation.Dash(r,fx);
        if(Math.Abs(r.dashClock-CombatRules.DashCooldown(r)*.6f)>.001f||r.counterClock!=1.6f||!r.damperArmed||r.orbitClock!=0||!events.Contains("perfect-dodge")||e.hp>=hp)throw new Exception("Precise vector dodge");
        r.x=3.30f;r.z=0;r.facingX=1;r.dashClock=0;r.invulnerability=0;r.counterClock=0;r.orbitClock=1;r.damperArmed=false;
        CombatSimulation.Dash(r,fx);
        if(r.counterClock!=0||r.damperArmed||r.orbitClock!=1||Math.Abs(r.x-3.32f)>.001f)throw new Exception("Boundary false dodge");
        var other=CombatRules.Spawn(r,"ram",e.x+.5f,e.z);other.hp=other.maxHp=10000;
        r.focusId=0;r.focusHits=0;
        if(CombatSimulation.FocusMultiplier(r,e,fx)!=1||CombatSimulation.FocusMultiplier(r,e,fx)!=1||CombatSimulation.FocusMultiplier(r,other,fx)!=1)throw new Exception("Focus target reset");
        CombatSimulation.FocusMultiplier(r,other,fx);
        if(Math.Abs(CombatSimulation.FocusMultiplier(r,other,fx)-1.6f)>.001f||r.focusHits!=0||!events.Contains("focus"))throw new Exception("Third hit");
        Console.WriteLine("GODOT_PILOT_DOMAIN_OK vector refund boundary focus reset third shot");
    }
    static void CheckEnemyCharge(){
        var r=new Expedition{hull="vector",hp=90,phase="combat",x=0,z=0};
        CombatRules.Initialize(r);
        var e=CombatRules.Spawn(r,"ram",-1.5f,0);e.attack=0;
        CombatSimulation.TickRam(r,e,0,null);
        if(e.wind!=.8f)throw new Exception("Ram wind duration");
        CombatSimulation.TickRam(r,e,.81f,null);
        if(e.chargeTime!=.54f||e.x!=-1.5f)throw new Exception("Ram cannot teleport");
        CombatSimulation.TickRam(r,e,.1f,null);
        if(Math.Abs(e.x+.98f)>.001f||e.chargeHit)throw new Exception("Ram step");
        float hp=r.hp;CombatSimulation.TickRam(r,e,.1f,null);
        if(r.hp>=hp||!e.chargeHit)throw new Exception("Ram damage");
        hp=r.hp;r.invulnerability=0;CombatSimulation.TickRam(r,e,.1f,null);
        if(r.hp!=hp)throw new Exception("Ram repeat");
        CombatSimulation.TickRam(r,e,.25f,null);
        if(e.chargeTime!=0||e.attack!=2.5f)throw new Exception("Ram recovery");
        r.enemies.Clear();e=CombatRules.Spawn(r,"ram",-1,0);e.chargeTime=.54f;e.chargeVX=5.2f;
        r.x=r.z=0;r.facingX=0;r.facingZ=1;r.dashClock=0;r.invulnerability=0;
        CombatSimulation.Dash(r,null);
        if(r.counterClock!=1.6f||Math.Abs(r.dashClock-CombatRules.DashCooldown(r)*.6f)>.001f)throw new Exception("Ram dodge");
        r.enemies.Clear();r.x=r.z=0;r.invulnerability=0;
        var m=CombatRules.Spawn(r,"mortar",0,2);m.cryo=false;m.attack=0;
        CombatSimulation.TickMortar(r,m,0,null);
        if(m.wind!=1.05f)throw new Exception("Mortar warning");
        r.x=1.03f;hp=r.hp;CombatSimulation.TickMortar(r,m,1.06f,null);
        if(r.hp!=hp||m.attack!=2.65f)throw new Exception("Mortar miss");
        m.wind=1.05f;m.aimX=m.aimZ=0;r.x=.95f;
        CombatSimulation.TickMortar(r,m,1.06f,null);
        if(r.hp>=hp)throw new Exception("Mortar padded disk");
        Console.WriteLine("GODOT_ENEMY_CHARGE_OK ram warning travel one hit dodge recovery mortar disk");
    }
    static void CheckBasicEnemies(){
        var r=new Expedition{hull="scout",hp=100,phase="combat",x=0,z=0,encounter="crossfire"};
        CombatRules.Initialize(r);
        var e=CombatRules.Spawn(r,"dart",0,3);e.attack=0;
        CombatSimulation.TickDart(r,e,0,null);
        if(e.wind!=.65f||e.role!="strafe")throw new Exception("Dart warning/role");
        r.x=1;CombatSimulation.TickDart(r,e,.66f,null);
        var p=r.projectiles.Single();
        if(Math.Abs(p.vz+4.6f)>.001f||p.vx!=0||p.life!=3||e.attack!=1.35f||p.source!="dart")throw new Exception("Dart lock");
        r.x=r.z=0;e.x=0;e.z=2;e.attack=10;float x=e.x;
        CombatSimulation.TickDart(r,e,.1f,null);if(e.x==x)throw new Exception("Dart strafe");
        while(r.projectiles.Count<100)r.projectiles.Add(new ProjectileState{life=3});
        e.wind=.01f;CombatSimulation.TickDart(r,e,.02f,null);
        if(r.projectiles.Count!=100)throw new Exception("Dart projectile cap");
        r.enemies.Clear();r.projectiles.Clear();r.invulnerability=0;
        var splitter=CombatRules.Spawn(r,"splitter",0,.5f);splitter.attack=0;
        float hp=r.hp;CombatSimulation.TickContactEnemy(r,splitter,0,null);
        if(r.hp>=hp||splitter.wind!=0||splitter.attack!=1.05f||r.projectiles.Count!=0)throw new Exception("Splitter melee");
        r.encounter="swarm";CombatRules.Hit(r,splitter,splitter.hp,"shot");
        var children=r.enemies.Where(o=>o.kind=="mite").ToArray();
        if(children.Length!=2||children.Any(o=>o.radiusOverride!=7||o.damageScale!=.65f||o.speedScale!=1.12f||
            Math.Abs(o.hp-CombatRules.Enemies["mite"].hp*(float)Math.Pow(CombatRules.Difficulty(r),.95)*.48f)>.001f))throw new Exception("Split children");
        if(Math.Abs(children[0].x-children[1].x)<.87f||Math.Abs(children[0].z-children[1].z)<.35f)throw new Exception("Split offsets");
        Console.WriteLine("GODOT_BASIC_ENEMIES_OK dart projectile cap strafe contact split children");
    }
    static void CheckEnergyCells(){
        var r=new Expedition{hull="scout",hp=100,phase="combat",x=0,z=0};
        CombatRules.Initialize(r);
        var e=CombatRules.Spawn(r,"ram",.8f,0);
        CombatRules.DropCell(r,e);if(r.cells.Count!=0)throw new Exception("No drop with ready dash");
        r.dashClock=3;
        for(int i=0;i<11;i++){e.x=.7f+i*.01f;CombatRules.DropCell(r,e);}
        if(r.cells.Count!=10||Math.Abs(r.cells[0].x-.71f)>.001f)throw new Exception("Cell capacity FIFO");
        r.cells.Clear();e.kind="mite";CombatRules.DropCell(r,e);if(r.cells.Count!=0)throw new Exception("Ineligible enemy");
        e.kind="ram";e.role="elite";e.x=.8f;r.dashClock=0;r.hp=50;
        CombatRules.Hit(r,e,e.hp,"shot");
        if(r.cells.Count!=1||r.cells[0].heal!=8)throw new Exception("Elite drop");
        r.dashClock=3;CombatSimulation.CollectCells(r,.1f,null);
        if(r.cells.Count!=1||r.cells[0].x>=.8f)throw new Exception("Magnet");
        CombatSimulation.CollectCells(r,.3f,null);
        if(r.cells.Count!=0||Math.Abs(r.dashClock-1.75f)>.001f||Math.Abs(r.hp-58)>.001f)throw new Exception("Pickup amount");
        r.cells.Add(new EnergyCellState{x=2,z=2,life=.1f,heal=8});
        CombatSimulation.CollectCells(r,.2f,null);if(r.cells.Count!=0||r.hp!=58)throw new Exception("Expired cell");
        r.cells.Add(new EnergyCellState{x=2,z=2,heal=8});
        r.cells.Add(new EnergyCellState{x=-2,z=2});
        CombatRules.Clear(r);
        if(r.cells.Count!=0||r.dashClock!=0||Math.Abs(r.hp-66)>.001f)throw new Exception("Clear collection");
        Console.WriteLine("GODOT_ENERGY_CELLS_OK eligibility FIFO magnet expiry elite heal clear");
    }
    static void CheckTacticalEnemies(){
        var r=new Expedition{hull="vector",hp=90,phase="combat",x=0,z=0};
        CombatRules.Initialize(r);
        var s=CombatRules.Spawn(r,"sniper",-2,0);s.attack=0;
        CombatSimulation.TickTacticalEnemy(r,s,0,null);
        var lane=CombatSimulation.TacticalEnemyZones(s).Single();
        if(s.wind!=1.15f||!CombatSimulation.TacticalEnemyHit(lane,0,.39f,.16f)||CombatSimulation.TacticalEnemyHit(lane,-2.01f,0,.16f))throw new Exception("Rail lane padding");
        r.z=1;float hp=r.hp;CombatSimulation.TickTacticalEnemy(r,s,1.16f,null);
        if(r.hp!=hp||s.attack!=2.2f)throw new Exception("Rail locked aim");
        s.attack=0;r.z=0;CombatSimulation.TickTacticalEnemy(r,s,0,null);s.wind=.2f;
        r.facingX=0;r.facingZ=1;r.dashClock=0;r.invulnerability=0;CombatSimulation.Dash(r,null);
        if(r.counterClock!=1.6f)throw new Exception("Tactical precise dodge");
        r.enemies.Clear();r.x=r.z=0;
        var repair=CombatRules.Spawn(r,"repair",0,2);repair.attack=0;
        var a=CombatRules.Spawn(r,"ram",.5f,2);a.hp=a.maxHp*.5f;
        var b=CombatRules.Spawn(r,"ram",1,2);b.hp=b.maxHp*.4f;
        CombatSimulation.TickTacticalEnemy(r,repair,0,null);
        if(repair.repairTargetId!=b.id||repair.wind!=.9f)throw new Exception("Repair chooses lowest HP fraction");
        b.hp=0;CombatSimulation.TickTacticalEnemy(r,repair,.91f,null);
        if(repair.charges!=3||a.hp!=a.maxHp*.5f)throw new Exception("Repair no retarget");
        repair.attack=0;CombatSimulation.TickTacticalEnemy(r,repair,0,null);
        float before=a.hp;CombatSimulation.TickTacticalEnemy(r,repair,.91f,null);
        if(Math.Abs(a.hp-before-Math.Min(a.maxHp*.12f,16*CombatRules.Difficulty(r)))>.001f||repair.charges!=2)throw new Exception("Repair amount");
        repair.charges=0;repair.attack=0;CombatSimulation.TickTacticalEnemy(r,repair,0,null);
        CombatSimulation.TickTacticalEnemy(r,repair,.91f,null);
        if(r.projectiles.Count!=1||r.projectiles[0].source!="repair"||r.projectiles[0].life!=3)throw new Exception("Repair fallback");
        r.enemies.Clear();r.x=3;r.z=0;var i=CombatRules.Spawn(r,"interceptor",2.4f,0);i.attack=0;
        CombatSimulation.TickTacticalEnemy(r,i,0,null);var z=CombatSimulation.TacticalEnemyZones(i).Single();
        if(Math.Abs(z.length-.88f)>.001f||i.wind!=.8f)throw new Exception("Intercept clip");
        r.z=1;CombatSimulation.TickTacticalEnemy(r,i,.81f,null);
        if(Math.Abs(i.x-3.28f)>.001f||i.attack!=2)throw new Exception("Intercept finish");
        Console.WriteLine("GODOT_TACTICAL_DOMAIN_OK rail padding dodge repair committed target charge fallback clipped intercept");
    }
    static void CheckDeploymentEnemies(){
        var r=new Expedition{hull="scout",hp=100,phase="combat",x=0,z=0};
        CombatRules.Initialize(r);
        var e=CombatRules.Spawn(r,"engineer",0,2);e.attack=0;
        CombatSimulation.TickDeploymentEnemy(r,e,0,null);
        if(e.attackPattern!="deploy421"||e.wind!=1.1f||r.enemies.Count!=1||Math.Abs(e.aimX-.96f)>.001f)throw new Exception("Deploy lock");
        CombatSimulation.TickDeploymentEnemy(r,e,1.11f,null);
        var t=r.enemies.Single(o=>o.kind=="turret");
        if(t.attack!=1.35f||e.deployed!=1)throw new Exception("Deploy completion");
        e.attack=0;CombatSimulation.TickDeploymentEnemy(r,e,0,null);
        if(Math.Abs(e.aimX+.96f)>.001f)throw new Exception("Deploy alternation");
        for(int i=0;i<3;i++)CombatRules.Spawn(r,"turret",i,2);
        CombatSimulation.TickDeploymentEnemy(r,e,1.11f,null);
        if(r.enemies.Count(o=>o.kind=="turret")!=4||e.deployed!=1)throw new Exception("Deploy cap race");
        e.deployed=2;e.attack=0;CombatSimulation.TickDeploymentEnemy(r,e,0,null);
        if(e.attackPattern!="repairShot"||e.wind!=.75f)throw new Exception("Engineer fallback");
        CombatSimulation.TickDeploymentEnemy(r,e,.76f,null);
        if(r.projectiles.Count!=1||r.projectiles[0].source!="engineer")throw new Exception("Engineer projectile");
        r.enemies.Clear();r.projectiles.Clear();var c=CombatRules.Spawn(r,"chameleon",0,2);c.attack=0;
        if(!CombatRules.Cloaked(r,c)||CombatRules.Targets(r,0,0,4,10).Any())throw new Exception("Cloaked target");
        CombatSimulation.TickDeploymentEnemy(r,c,0,null);
        if(c.wind!=1.05f||CombatRules.Cloaked(r,c)||!CombatRules.Targets(r,0,0,4,10).Any())throw new Exception("Revealed target");
        r.x=1;float hp=r.hp;CombatSimulation.TickDeploymentEnemy(r,c,1.06f,null);
        if(r.hp!=hp||!CombatRules.Cloaked(r,c))throw new Exception("Locked ambush");
        t=CombatRules.Spawn(r,"turret",0,2);r.x=0;t.attack=0;
        CombatSimulation.TickDeploymentEnemy(r,t,0,null);
        var lane=CombatSimulation.TacticalEnemyZones(t).Single();
        if(t.wind!=.95f||lane.length!=3.3f||lane.half!=.16f)throw new Exception("Turret lane");
        CombatSimulation.TickDeploymentEnemy(r,t,.96f,null);
        if(t.attack!=2.45f||r.hp>=hp)throw new Exception("Turret hit");
        Console.WriteLine("GODOT_DEPLOYMENT_DOMAIN_OK cap race alternate fallback cloak turret");
    }
    static void CheckBossRoster(){
        for(int id=0;id<12;id++){
            bool mini=id>=10,classic=id<4;
            var r=new Expedition{hull="scout",hp=100,phase="combat",room=4,x=0,z=0,roomTime=1};
            CombatRules.Initialize(r);
            var e=CombatRules.Spawn(r,"boss",0,2,id,mini);
            if(mini){
                if(e.attack!=2.1f||e.radiusOverride!=19)throw new Exception("Mini spawn");
                r.roomTime=.5f;BossTactics.Tick(r,e,.5f,null);
                if(e.wind!=0||Math.Abs(e.attack-1.6f)>.001f)throw new Exception("Mini intro clock");
                r.roomTime=1;
            }
            e.attack=0;
            BossTactics.Tick(r,e,0,null);
            string expected=classic?"close":new[]{"prism","gravity","lattice","vortex","leviathan","parasite","rail","ambush"}[id-4];
            if(e.attackPattern!=expected||e.wind<=0||BossTactics.Zones(r,e).Length==0)throw new Exception("Boss initial warning "+id);
            e.hp=e.maxHp*.49f;
            BossTactics.Tick(r,e,0,null);
            if(!e.phase2||r.enemies.Count!=(mini?1:3))throw new Exception("Boss phase roster "+id);
            if(!mini){
                var children=r.enemies.Where(o=>o!=e).ToArray();
                if(children.Any(o=>o.kind!=(id==4||id==8?"dart":"mite"))||Math.Abs(children[0].x-children[1].x-(classic?-2.4f:-2.56f))>.001f)throw new Exception("Boss phase reinforcements "+id);
                if(id>=8&&children.Any(o=>o.attack!=1.6f))throw new Exception("Boss phase reinforcement cooldown");
            }
            r.invulnerability=1;BossTactics.Tick(r,e,e.wind+.001f,null);
            if(e.wind!=0||e.attack<=0)throw new Exception("Boss recovery "+id);
            e.attack=0;BossTactics.Tick(r,e,0,null);
            if(e.wind<=0)throw new Exception("Boss next attack "+id);
            if(mini&&e.attackPattern!=(id==10?"prism":"gravity"))throw new Exception("Mini phase alternate "+id);
        }
        var lane=new AttackZone{kind="lane",x=0,z=0,angle=0,length=2,half=.24f};
        if(BossTactics.Hits(lane,-.01f,0,.16f)||BossTactics.Hits(lane,2.01f,0,.16f)||!BossTactics.Hits(lane,1,.39f,.16f))throw new Exception("Boss source lane endpoints");
        var cycle=new Expedition{room=28};var close=new EnemyState{kind="boss",attackPattern="close",phase2=true};
        if(Math.Abs(BossTactics.Zones(cycle,close).Single().outer-2.18f)>.001f)throw new Exception("Repeating stage radius");
        Console.WriteLine("GODOT_BOSS_ROSTER_OK twelve variants phase reinforcements cooldown mini intro lane endpoints");
    }
    static void CheckEncounters(){
        var r=new Expedition{hull="scout",hp=100,phase="combat",room=1,seed=12345,x=0,z=-1.8f};
        CombatRules.Begin(r,false);
        var dart=r.enemies[0];
        if(dart.kind!="dart"||dart.x!=0||Math.Abs(dart.z-1.44f)>.001f||dart.attack!=.85f)throw new Exception("Original intercept formation");
        r.enemies.Clear();r.roomTime=1;r.reserveAt=4;
        if(CombatRules.Arrivals(r)||r.arrivals.Count!=r.reserve.Count||Math.Abs(r.reserveAt-1.65f)>.001f)throw new Exception("Early clear warning");
        var positions=r.arrivals.Select(p=>(p.x,p.z)).ToArray();
        r.x=3;r.z=4;r.roomTime=1.64f;if(CombatRules.Arrivals(r))throw new Exception("Early spawn");
        r.roomTime=r.reserveAt;
        if(!CombatRules.Arrivals(r)||r.reserve.Count!=0||r.arrivals.Count!=0||r.enemies.Where((e,i)=>e.x!=positions[i].x||e.z!=positions[i].z||e.attack<.85f+i*.28f).Any())throw new Exception("Committed reinforcements");
        if(CombatRules.Arrivals(r))throw new Exception("Duplicate wave");
        r.room=9;r.routeRoom=9;r.routeVariant=3;r.x=0;r.z=-1.8f;CombatRules.Begin(r,false);
        var elite=r.enemies[0];if(elite.role!="elite"||elite.radiusOverride!=18||elite.damageScale!=1.1f||elite.speedScale!=1.12f)throw new Exception("Hunt elite");
        var a=new Expedition{seed=777,x=0,z=-1.8f};var b=new Expedition{seed=777,x=0,z=-1.8f};
        CombatRules.Initialize(a);CombatRules.Initialize(b);
        var ea=CombatRules.Spawn(a,"dart",0,2);var eb=CombatRules.Spawn(b,"dart",0,2,randomPosition:true);
        if(a.spawnRng!=b.spawnRng||ea.attack!=eb.attack||CombatRules.Distance(b.x,b.z,eb.x,eb.z)<=2.1f)throw new Exception("Forced placement RNG consumption");
        Console.WriteLine("GODOT_ENCOUNTERS_OK formation elite committed warning single arrival spawn stream");
    }
    static void CheckSpawnStatsAndOrder(){
        var r=new Expedition{hull="scout",hp=100,phase="combat",room=1,seed=19,x=0,z=0};
        CombatRules.Initialize(r);
        var e=CombatRules.Spawn(r,"ram",0,1);
        float speed=CombatRules.EnemyMoveSpeed(r,e),damage=CombatRules.EnemyDamage(r,e);
        r.elapsed=120;
        if(CombatRules.EnemyMoveSpeed(r,e)!=speed||CombatRules.EnemyDamage(r,e)!=damage)throw new Exception("Spawn stats drift");
        var later=CombatRules.Spawn(r,"ram",1,1);
        if(CombatRules.EnemyDamage(r,later)<=damage||CombatRules.EnemyMoveSpeed(r,later)<=speed)throw new Exception("New spawn difficulty");
        r.enemies.Clear();e=CombatRules.Spawn(r,"ram",0,1);e.hp=e.maxHp=10000;e.attack=10;
        CombatRules.Grant(r,"orbit");CombatRules.Grant(r,"medic");
        r.hp=50;r.orbitClock=r.medicClock=r.shotClock=0;
        var order=new List<string>();
        CombatSimulation.Tick(r,0,(x,z,tx,tz,kind)=>order.Add(kind),()=>order.Add("move"));
        int orbit=order.IndexOf("orbit"),medic=order.IndexOf("medic-pulse"),move=order.IndexOf("move");
        int shot=order.FindIndex(k=>k=="shot"||k=="crit");
        if(!(orbit>=0&&orbit<medic&&medic<move&&move<shot))throw new Exception("Combat event order "+string.Join(",",order));
        Console.WriteLine("GODOT_SPAWN_ORDER_OK frozen scaling new spawn progression orbit medic movement shot");
    }
    static void CheckCloakEligibility(){
        var r=new Expedition{hull="scout",hp=100,phase="combat",room=1,seed=51,x=0,z=0};
        CombatRules.Initialize(r);
        var hidden=CombatRules.Spawn(r,"chameleon",0,1.5f);hidden.hp=hidden.maxHp=10000;hidden.attack=20;
        var edge=CombatRules.Spawn(r,"ram",0,2);edge.attack=20;
        if(!CombatRules.Cloaked(r,hidden)||CombatRules.Targets(r,0,0,2,10).Any()||
            CombatRules.Targets(r,0,0,2,10,includeCloaked:true).Single()!=hidden)throw new Exception("Cloak policy and strict range");
        r.enemies.Remove(edge);
        CombatRules.Grant(r,"orbit");r.orbitClock=0;r.shotClock=0;
        var events=new List<string>();float hp=hidden.hp;
        CombatSimulation.Tick(r,0,(x,z,tx,tz,kind)=>events.Add(kind));
        if(hidden.hp>=hp||!events.Contains("orbit")||events.Contains("shot")||events.Contains("crit"))throw new Exception("Orbit ignores cloak, shot does not");
        r.artifacts.Clear();CombatRules.Grant(r,"blast");
        var victim=CombatRules.Spawn(r,"ram",.4f,1.5f);victim.hp=1;hp=hidden.hp;
        CombatRules.Hit(r,victim,2,"shot");
        if(hidden.hp>=hp)throw new Exception("Blast reaches cloak");
        r.artifacts.Clear();CombatRules.Grant(r,"focus");CombatRules.Grant(r,"spark");
        victim=CombatRules.Spawn(r,"ram",.4f,1.5f);victim.hp=victim.maxHp=10000;
        hp=hidden.hp;
        CombatSimulation.FocusMultiplier(r,victim,null);CombatSimulation.FocusMultiplier(r,victim,null);CombatSimulation.FocusMultiplier(r,victim,null);
        if(hidden.hp>=hp)throw new Exception("Focus arc reaches cloak");
        Console.WriteLine("GODOT_CLOAK_POLICY_OK strict radius direct aim orbit blast focus arc");
    }
    // Golden vectors calculated from the sealed 5.08 JS catalog, chooseReward,
    // miniReward442 and anomalyReward456; compare offers AND resulting RNG.
    static void CheckRewardParity(){
        void Verify(int seed,int room,string[] owned,bool bonus,string expected,uint rng){
            var r=new Expedition{hull="scout",hp=100,phase="combat",room=room,seed=seed,bonusActive=bonus};
            CombatRules.Initialize(r);
            foreach(string id in owned)CombatRules.Grant(r,id);
            uint spawn=r.spawnRng,combat=r.combatRng;
            CombatRules.Clear(r);
            if(string.Join(",",r.offered)!=expected||r.lootRng!=rng||r.spawnRng!=spawn||r.combatRng!=combat)
                throw new Exception("Reward vector "+room+" "+string.Join(",",r.offered)+" "+r.lootRng);
            if(r.offered.Distinct().Count()!=r.offered.Count)throw new Exception("Duplicate reward");
        }
        Verify(12345,1,Array.Empty<string>(),false,"stride,core,lens",2254028393u);
        Verify(12345,6,Array.Empty<string>(),false,"stride,core,damper",741977778u);
        Verify(12345,12,Array.Empty<string>(),false,"stride,core,inverter",2254028393u);
        Verify(12345,12,new[]{"hunger"},false,"stride,core,fracture",2254028393u);
        Verify(12345,14,new[]{"rocket","inverter"},false,"stride,lance,shell",2254028393u);
        Verify(12345,14,new[]{"rocket","inverter"},true,"stride,lance",2254028393u);
        Verify(777,5,new[]{"relay"},false,"pulse,spark",1595031385u);
        Verify(20261201,22,new[]{"lance","outpost","medic"},false,"core,spring,cooler",527900145u);
        var supply=new Expedition{hull="scout",hp=100,seed=12345,room=3,phase="supply"};
        CombatRules.Initialize(supply);CombatRules.Grant(supply,"relay");CombatRules.PrepareSupply(supply);
        if(string.Join(",",supply.supply.Select(a=>a.id))!="stride,core"||supply.lootRng!=741977778u)throw new Exception("Supply does not force synergy");
        uint before=supply.lootRng;CombatRules.PrepareSupply(supply);
        if(supply.lootRng!=before)throw new Exception("Supply reroll on reopen");
        Console.WriteLine("GODOT_REWARD_PARITY_OK eight source golden vectors and supply RNG isolation");
    }
    static int Main(string[] args){
        CheckRocket();CheckLance();CheckAuxiliary();CheckDefenseRelay();CheckProcBudget();CheckPilot();CheckEnemyCharge();CheckBasicEnemies();CheckEnergyCells();CheckTacticalEnemies();CheckDeploymentEnemies();CheckBossRoster();CheckEncounters();CheckSpawnStatsAndOrder();CheckCloakEligibility();CheckRewardParity();
        var attempts=new List<Attempt>();
        foreach(int seed in new[]{12345,20261201,777})
            foreach(string hull in new[]{"scout","tank","striker","vector","frontier"}){
                var a=Run(hull,seed);attempts.Add(a);
                Console.WriteLine($"CAMPAIGN RESULT hull={hull} seed={seed} success={a.Evacuated} sector={a.LastSector} hp={a.Hp:F1} reason={a.Reason}");
            }
        int wins=attempts.Count(a=>a.Evacuated);
        var result=new { schema=1, mode="domain-only informed automated pilot; no state shortcuts, no trading", attempts=attempts.Count,wins,results=attempts };
        string path=args.Length>0?args[0]:"campaign-probe.json";
        File.WriteAllText(path,JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine($"GODOT_CAMPAIGN_PROBE wins={wins}/{attempts.Count}");
        // This is a separate workflow. Failure stays visible without masking
        // earlier native compile/smoke or mislabeling a bot loss as a crash.
        return wins>0?0:1;
    }
}
