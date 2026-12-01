using Overstack;
static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
long old=0,gross=0;int n=0;var counts=new Dictionary<int,int>();
for(int seed=1;seed<=500;seed++)for(int room=1;room<=16;room++){
    if(room%4==3)continue;
    var c=Rules.Generate(seed,room);Require(c.hold.Valid(),"Invalid container");
    n++;old+=Rules.Roll(seed,room).value;gross+=c.hold.Value;
    int count=c.hold.items.Count;counts[count]=counts.GetValueOrDefault(count)+1;
}
Require(n==6000&&old==1108215&&gross==1397555,"JS to C# loot parity mismatch");
Require(counts[3]==1581&&counts[4]==1354&&counts[5]==1065&&counts[6]==2000,"Count distribution differs");
var p=new Profile{credits=100,run=new Expedition{id="fixture",room=6,contract="free"}};
p.run.cargo.items.Add(new Item{id="a",kind="microchip",name="chip",w=1,h=1,value=100});
p.run.cargo.items.Add(new Item{id="b",kind="optic",name="optic",w=2,h=2,x=1,value=400,rarity=2});
var q=Rules.Quote(p.run,new[]{"a"});Require(q.amount==120,"Buyer premium");
p.run.trade=q;Require(!Rules.Settle(p),"Premature settlement");q.held=q.required;q.relayDone=q.relays;
Require(Rules.Settle(p)&&p.credits==220&&p.run.cargo.items.Count==1&&p.run.cargo.items[0].id=="b","Partial sale");
Require(!Rules.Settle(p)&&p.credits==220,"Duplicate settlement");
var a=new Hold();var b=new Hold{width=3,height=3};a.items.Add(new Item{id="x",w=2,h=1,value=20});
Require(Hold.Transfer(a,b,"x",1,1,true)&&a.items.Count==0&&b.items[0].h==2&&b.Valid(),"Spatial transfer");
Require(!Hold.Transfer(b,a,"x",6,4)&&b.items.Count==1,"Invalid transfer preserved");
Console.WriteLine($"6000 containers, JS parity: {old} -> {gross}; partial sale, duplicate guard and placement passed.");

Require(CombatRules.Catalog.Length==30&&CombatRules.Catalog.Select(artifact=>artifact.id).Distinct().Count()==30,"Complete artifact catalog");
Require(CombatRules.Enemies.Count==12,"Complete enemy definitions");
var run=new Expedition{id="combat-fixture",seed=12345,room=1,hp=100};
CombatRules.Begin(run,false);Require(run.enemies.Select(e=>e.kind).SequenceEqual(new[]{"dart","mite","mite"}),"First original wave");
Require(run.reserve.SequenceEqual(new[]{"ram","mite","mite"}),"First reserve");
Require(CombatRules.Plan(12345,6).bossIndex==10&&CombatRules.Plan(12345,14).bossIndex==11,"Miniboss identities");
CombatRules.Grant(run,"edge");CombatRules.Grant(run,"core");Require(Math.Abs(CombatRules.Damage(run)-13.8f)<.001f&&run.hp==115,"Damage and hull upgrade");
CombatRules.Grant(run,"mine");CombatRules.Grant(run,"outpost");CombatRules.Grant(run,"escort");
run.x=0;run.z=0;run.facingX=1;run.facingZ=0;run.dashClock=0;
CombatSimulation.Dash(run,null);Require(run.mines.Count==1&&run.outpost!=null&&run.invulnerability>.39f,"Deployables on dash");
run.enemies.Clear();run.reserve.Clear();run.projectiles.Clear();run.invulnerability=0;run.hp=100;
run.projectiles.Add(new ProjectileState{x=run.x-.5f,z=run.z,vx=10,damage=8,life=1});
CombatSimulation.Tick(run,.05f,null);Require(run.hp<100&&run.projectiles.Count==0,"Swept projectile collision");
run.enemies.Clear();run.reserve.Clear();CombatRules.Clear(run);Require(run.phase=="reward"&&run.offered.Count==3,"Reward state");
string reward=run.offered[0];Require(CombatRules.TakeReward(run,reward)&&run.phase=="exit"&&!CombatRules.TakeReward(run,reward),"Single reward choice");
CombatRules.PrepareSupply(run);Require(run.supply.Count==2,"Supply offers");
run.shards=100;var supply=run.supply[0];int before=run.shards;Require(CombatRules.BuySupply(run,supply.id)&&run.shards==before-supply.price&&!CombatRules.BuySupply(run,supply.id),"Supply payment once");
Console.WriteLine("Combat: 30 artifact entries, 12 enemy definitions, original first encounter, deployables, projectile collision, rewards and supply passed.");
