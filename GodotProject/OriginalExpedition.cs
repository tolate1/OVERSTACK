using Godot;
using System;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        void VisitSupply(){
            if(R.phase!="exit"||Pending||R.room==16||!Rules.ShopRoom(R.room+1))return;
            if(Commit(()=>{
                R.room++;R.phase="supply";R.trade=null;R.crate=null;
                R.enemies.Clear();R.reserve.Clear();R.projectiles.Clear();R.mines.Clear();R.outpost=null;
                R.supplyVisited=false;R.repaired=false;R.supply.Clear();
                CombatRules.PrepareSupply(R);
            }))Switch("supply");
        }
        void FinishExpedition(bool success){
            R.phase=success?"complete":"dead";
            if(R.recordsCommitted)return;
            profile.runs++;if(success)profile.wins++;profile.best=Math.Max(profile.best,R.room);
            profile.kills+=R.kills;R.recordsCommitted=true;
        }
        void Evacuate(){
            if(R.phase!="evac")return;
            if(Commit(()=>FinishExpedition(true))){Cue("ui-confirm");Switch("debrief");}
        }
        void ContinueCycle(){
            if(R.phase!="evac")return;
            if(Commit(()=>Enter(R.room+1))){Switch("world");Rebuild();}
        }
        void StatTile(float x,float y,float width,string value,string label){
            Text(page,value,x,y,width,54,32,Ink);Text(page,label,x,y+54,width,28,13,Muted);
        }
        void RenderEvacuation(){
            Fill(page,0,0,480,854,new Color("#111518"));MenuArt(HomeLandscape(),0,0,480,320,true);
            FrontPanel(16,310,448,528);
            Text(page,"Маршрут завершён",30,326,310,32,17,Muted);Text(page,"16 / 16",350,326,100,32,17);
            Text(page,"Путь домой",30,375,420,58,39);
            Text(page,"Твой корпус выдержал четыре стадии. Можно завершить экспедицию или продолжить с этой сборкой.",30,440,420,84,17,Muted);
            StatTile(30,542,144,Mathf.CeilToInt(R.hp).ToString(),"HP из "+Mathf.CeilToInt(CombatRules.MaxHp(R)));
            StatTile(184,542,128,R.kills.ToString(),"Врагов");
            StatTile(326,542,122,R.artifacts.Sum(a=>a.count).ToString(),"Артефактов");
            FrontButton("Эвакуироваться  →",30,642,420,58,Evacuate,true);
            FrontButton("Продолжить забег  ›",30,712,420,52,ContinueCycle);
            Text(page,"Далее — Криокомплекс. Угроза растёт, сборка сохраняется.",30,777,420,46,14,Muted);
        }
        void RenderTrial(){
            Header("Испытание","Дополнительный бой",()=>Switch("world"));
            MenuArt(OriginalTexture("actor_ram"),92,130,148,148);
            MenuArt(OriginalTexture("actor_dart"),240,130,148,148);
            Text(page,"Ещё один артефакт за победу",20,325,440,52,23);
            StatTile(40,405,190,"+12 с","Угроза");StatTile(252,405,188,"35%","Элитный таран");
            Btn(page,"← Пропустить",16,730,210,60,()=>Switch("world"));
            Btn(page,"Принять  →",238,730,226,60,()=>{
                bool ok=false;if(Commit(()=>ok=CombatRules.StartTrial(R))&&ok){Switch("world");Rebuild();}
            },true,CombatRules.CanTrial(R));
        }
        void RenderDebrief(){
            bool win=R.phase=="complete";
            Header(win?"Ты выжил":"Забег окончен",win?"Эвакуация успешна":"Корпус потерян");
            Text(page,"Сектор "+R.room+" · "+Rules.Hull(R.hull).name,20,110,440,34,19,Muted);
            MenuArt(BayImage(R.hull,"hangar"),92,148,296,235);
            RouteTrack(400,Math.Min(16,R.room));
            StatTile(20,428,140,R.room.ToString(),"СЕКТОР");StatTile(170,428,140,R.kills.ToString(),"ЦЕЛИ");
            StatTile(320,428,140,R.artifacts.Sum(a=>a.count).ToString(),"АРТЕФАКТЫ");
            Text(page,"Активный бой "+Mathf.FloorToInt(R.activeTime)+" с · Угроза "+Mathf.FloorToInt(R.elapsed)+" с",20,525,440,40,16,Muted);
            Text(page,"Продано "+R.sales.Sum(s=>s.amount+s.bonus)+" кр.",20,579,440,40,22,Gold);
            Text(page,"Несданный груз "+R.cargo.Value+" кр.",20,623,440,40,17,Muted);
            Btn(page,"В главное меню",20,774,440,60,()=>{
                if(Commit(()=>{FinishExpedition(win);profile.run=null;}))Switch("home");
            },true);
        }
        // Real isolated disk writes, read-back and backup fallback. Never touch
        // the actual user save in smoke; test the same serialization/file path implementation.
        static Profile RoundTripFixture(Profile value,string path){
            if(!ProfileStoreGodot.WriteAt(value,path))throw new InvalidOperationException("Fixture write: "+ProfileStoreGodot.Error);
            var loaded=ProfileStoreGodot.LoadAt(path);
            if(loaded==null||!ProfileStoreGodot.Valid(loaded))throw new InvalidOperationException("Fixture restore");
            return loaded;
        }
        async Task VerifyExpeditionRoute(){
            var original=ProfileStoreGodot.Copy(profile);
            string dir=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"overstack-route-"+Guid.NewGuid().ToString("N"));
            string path=System.IO.Path.Combine(dir,"fixture.json");
            try{
                // Controlled progression fixture. Clearing enemies is intentional;
                // this verifies route/state transitions, NOT combat victory across all rooms.
                profile=new Profile();Switch("home");StartRun();
                int[] route={1,2,4,5,6,8,9,10,12,13,14,16};
                foreach(int room in route){
                    if(R.room!=room||R.phase!="combat"||R.crate.room!=room)throw new Exception("Route sector "+room);
                    R.enemies.Clear();R.reserve.Clear();CombatRules.Clear(R);CombatRules.TakeReward(R,R.offered[0]);Switch("world");
                    if(room==1){
                        float threat=R.elapsed;
                        if(!CombatRules.Reroute(R)||CombatRules.Reroute(R)||R.elapsed!=threat+4||R.routeRoom!=2)throw new Exception("Reroute cost/idempotency");
                        int variant=R.routeVariant;profile=RoundTripFixture(profile,path);
                        if(R.routeVariant!=variant||!R.rerolled)throw new Exception("Reroute restore");
                        if(!CombatRules.StartTrial(R)||CombatRules.StartTrial(R)||R.elapsed!=threat+16)throw new Exception("Trial cost/idempotency");
                        R.enemies.Clear();R.reserve.Clear();CombatRules.Clear(R);CombatRules.TakeReward(R,R.offered[0]);
                    }
                    if(room==2){
                        int cargo=R.cargo.Value,stacks=R.artifacts.Sum(a=>a.count);
                        VisitSupply();
                        if(R.room!=3||R.phase!="supply"||R.crate!=null||R.supply.Count!=2)throw new Exception("Supply sector");
                        profile=RoundTripFixture(profile,path);Resume();
                        if(screen!="supply"||R.cargo.Value!=cargo||R.artifacts.Sum(a=>a.count)!=stacks)throw new Exception("Supply resume");
                        dirty=false;BuildPage();await Capture("supply_route");
                    }
                    Next();
                }
                if(R.room!=16||R.phase!="evac"||screen!="evac"||profile.runs!=0)throw new Exception("Evac decision");
                profile=RoundTripFixture(profile,path);Resume();dirty=false;BuildPage();await Capture("evacuation");
                var fork=ProfileStoreGodot.Copy(profile);
                int stacksBefore=R.artifacts.Sum(a=>a.count),credits=profile.credits,healthBefore=Mathf.CeilToInt(R.hp);
                ContinueCycle();
                if(R.room!=17||Rules.Biome(R.room)!=4||R.phase!="combat"||!R.enemies.Any(e=>e.cryo)||R.artifacts.Sum(a=>a.count)!=stacksBefore||profile.credits!=credits||Mathf.CeilToInt(R.hp)!=healthBefore)throw new Exception("Cryo continuation");
                dirty=false;BuildPage();await Capture("cryo_sector");
                var cryo=R.enemies.First(e=>e.cryo);
                cryo.aimX=0;cryo.aimZ=0;
                var zone=CombatSimulation.CryoZone(cryo);
                if(zone.Hits(0,0,.16f)||!zone.Hits(.70f,0,.16f)||zone.Hits(1.5f,0,.16f))throw new Exception("Cryo annulus hit geometry");
                cryo.wind=cryo.windTotal=1.35f;SyncArt(0);await Capture("cryo_warning");
                for(int room=17;room<=80;room++){
                    if(Rules.FightRoom(room)||room%4==0){
                        var plan=CombatRules.Plan(R.seed,room);
                        if(plan.bossIndex>11||plan.first.Length==0)throw new Exception("Cycle encounter "+room);
                    }
                }
                if(Rules.Buyer(18)?.id!="broker"||Rules.Buyer(22)?.id!="broker"||Rules.Buyer(19)!=null||Rules.Biome(21)!=0)throw new Exception("Cycle map/buyer");
                profile=fork;Evacuate();
                if(R.phase!="complete"||profile.runs!=1||profile.wins!=1||!R.recordsCommitted)throw new Exception("Evac records");
                profile=RoundTripFixture(profile,path);FinishExpedition(true);
                if(profile.runs!=1||profile.wins!=1)throw new Exception("Duplicate expedition record");
                Resume();dirty=false;BuildPage();await Capture("debrief_success");
                // Last valid backup must survive corruption of the newest primary.
                profile=RoundTripFixture(profile,path);int bank=profile.credits;
                System.IO.File.WriteAllText(path,"{corrupt");
                var recovered=ProfileStoreGodot.LoadAt(path);
                if(recovered==null||recovered.credits!=bank||recovered.runs!=1)throw new Exception("Backup recovery");
                GD.Print("G1_R_EXPEDITION_ROUTE_OK sectors="+route.Length+" extended=80");
                GD.Print("G1_R_DISK_RESTORE_OK");
            }finally{
                profile=original;Switch("world");Rebuild();if(Directory.Exists(dir))Directory.Delete(dir,true);
            }
        }
    }
}
