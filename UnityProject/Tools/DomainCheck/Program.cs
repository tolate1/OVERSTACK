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
