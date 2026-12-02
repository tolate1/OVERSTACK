using Godot;
using System;
using System.Linq;
using System.Globalization;
namespace Overstack {
    public partial class ExpeditionGame {
        string rewardChoice;
        bool rewardDetails;
        static readonly string[] Uncommon={"blast","bounce","frost","pulse","orbit","surge","mine","focus","damper"};
        static readonly string[] Rare={"storm","reflect","outpost","escort","medic","lance","rocket","relay"};
        static readonly string[] Anomaly={"hunger","fracture","inverter"};
        static string RewardRarity(string id)=>Anomaly.Contains(id)?"Аномалия":Rare.Contains(id)?"Редкий":Uncommon.Contains(id)?"Необычный":"Обычный";
        static Color RewardTint(string id)=>new Color(Anomaly.Contains(id)?"#e4b979":Rare.Contains(id)?"#b5a2cf":Uncommon.Contains(id)?"#b3cfa9":"#d6dbd7");
        Texture2D ArtifactImage(string id){
            string root="res://Assets/OriginalArt/artifact_"+id;
            string path=ResourceLoader.Exists(root+".png")?root+".png":root+".svg";
            var tex=GD.Load<Texture2D>(path);
            if(tex==null)throw new InvalidOperationException("Original artifact missing "+id);
            return tex;
        }
        static string Num(double v)=>v.ToString("0.##",CultureInfo.InvariantCulture);
        static string Pct(double v)=>(v*100).ToString("0.#",CultureInfo.InvariantCulture)+"%";
        static string Chance(double b,int k)=>k>0&&1-Math.Pow(b,k)>=.9995?">99.9%":Pct(1-Math.Pow(b,k));
        // Source rewardPreview() formulas; this is a read-only projection.
        static (string label,string before,string after,string extra) RewardMetric(Expedition r,string id){
            int k=r.Stacks(id);var h=Rules.Hull(r.hull);
            double Dps(int edge,int spring,int hunger)=>h.damage*(1+.15*edge)*(1+.25*hunger)*Math.Min(12,h.rate*(1+.12*spring));
            double MaxHp(int core,int hunger)=>Math.Max(1,Math.Floor((h.hp+15*core)*Math.Max(.4,1-.12*hunger)+.5));
            double Reflect(int n)=>Math.Max(3,(8-1.25*(n-1))*(r.Stacks("shell")>0?.75:1));
            double Damper(int n)=>n==0?0:Math.Min(.60,.35+.10*(n-1))+(r.Stacks("shell")>0?.10:0);
            double Fracture(int n)=>n==0?0:Math.Min(.20,.08+.04*(n-1));
            (string,string,string,string) Ratio(string label,double mult,string extra="")=>(label,Pct(k*mult),Pct((k+1)*mult),extra);
            return id switch {
                "edge"=>("Урон/с",Num(Dps(k,r.Stacks("spring"),r.Stacks("hunger"))),Num(Dps(k+1,r.Stacks("spring"),r.Stacks("hunger"))),"Без временных эффектов"),
                "spring"=>("Атак/с",Num(Math.Min(12,h.rate*(1+.12*k))),Num(Math.Min(12,h.rate*(1+.12*(k+1)))),""),
                "core"=>("Макс. HP",Num(MaxHp(k,r.Stacks("hunger"))),Num(MaxHp(k+1,r.Stacks("hunger"))),""),
                "spark"=>("Шанс молнии",Chance(.82,k),Chance(.82,k+1),"До 2 целей"),
                "blast"=>Ratio("Урон взрыва",.65),
                "patch"=>("HP за убийство",Num(Math.Min(1.5*k,.04*CombatRules.MaxHp(r))),Num(Math.Min(1.5*(k+1),.04*CombatRules.MaxHp(r))),""),
                "frost"=>("Шанс замедления",Chance(.8,k),Chance(.8,k+1),""),
                "pulse"=>Ratio("Урон рывка",.8),
                "bounce"=>("Шанс рикошета",Chance(.75,k),Chance(.75,k+1),""),
                "stride"=>("Скорость",Num(h.speed*(1+.08*k)),Num(h.speed*(1+.08*(k+1))),""),
                "shell"=>("Защита",Pct(1-100d/(100+8*k)),Pct(1-100d/(100+8*(k+1))),""),
                "lens"=>("Шанс крита",Pct(Math.Min(1,.05+.07*k)),Pct(Math.Min(1,.05+.07*(k+1))),""),
                "cooler"=>("Перезарядка",Num(3.8*Math.Max(.35,1-.08*k))+" с",Num(3.8*Math.Max(.35,1-.08*(k+1)))+" с",""),
                "orbit"=>Ratio("Урон спутника",.55),
                "surge"=>("Атак/с после убийства",Num(Math.Min(12,h.rate*(1+.12*r.Stacks("spring")+.12*k))),Num(Math.Min(12,h.rate*(1+.12*r.Stacks("spring")+.12*(k+1)))),"3 с"),
                "needle"=>("Шанс пробития",Chance(.8,k),Chance(.8,k+1),"Урон "+Pct(.35*k)+" → "+Pct(.35*(k+1))),
                "storm"=>("Шанс разряда",Chance(.92,k),Chance(.92,k+1),"Урон "+Pct(.6*k)+" → "+Pct(.6*(k+1))),
                "hunger"=>("Урон/с",Num(Dps(r.Stacks("edge"),r.Stacks("spring"),k)),Num(Dps(r.Stacks("edge"),r.Stacks("spring"),k+1)),"Макс. HP: "+Num(MaxHp(r.Stacks("core"),k))+" → "+Num(MaxHp(r.Stacks("core"),k+1))),
                "mine"=>Ratio("Урон мины",1.2),
                "reflect"=>("Перехват",k==0?"—":Num(Reflect(k))+" с",Num(Reflect(k+1))+" с",""),
                "focus"=>("3-й выстрел",Pct(1+.6*k),Pct(1+.6*(k+1)),""),
                "damper"=>("Поглощение",k==0?"—":Pct(Damper(k)),Pct(Damper(k+1)),""),
                "outpost"=>Ratio("Урон турели",.6),
                "escort"=>Ratio("Урон дрона",.75),
                "medic"=>Ratio("Лечение за импульс",.03),
                "lance"=>Ratio("Урон луча",1.4),
                "rocket"=>Ratio("Урон взрыва",1.1),
                "relay"=>Ratio("Первый разряд",.9),
                "fracture"=>("Порог добивания",Pct(Fracture(k)),Pct(Fracture(k+1)),"Не действует на боссов"),
                "inverter"=>Ratio("Урон контрудара",1),
                _=>("Экземпляры",k.ToString(),(k+1).ToString(),"")
            };
        }
        void SelectReward(string id){if(R?.phase!="reward"||!R.offered.Contains(id))return;rewardChoice=id;dirty=true;Cue("ui-confirm");}
        void AcquireReward(bool advance){
            if(R?.phase!="reward"||rewardChoice==null||!R.offered.Contains(rewardChoice))return;
            bool ok=false;
            if(Commit(()=>ok=CombatRules.TakeReward(R,rewardChoice))&&ok){Cue("loot-reveal");Switch("world");if(advance)Next();}
        }
        void RenderReward(){
            Header("Выбери артефакт","Сектор "+R.room.ToString("00"));
            if(rewardChoice==null||!R.offered.Contains(rewardChoice))rewardChoice=R.offered.FirstOrDefault(id=>!Anomaly.Contains(id));
            float y=100,cardHeight=Math.Min(125,450f/Math.Max(1,R.offered.Count));
            foreach(string id in R.offered){
                var a=CombatRules.Artifact(id);var metric=RewardMetric(R,id);bool selected=rewardChoice==id;
                var b=FrontButton("",16,y,448,cardHeight-8,()=>SelectReward(id));
                if(selected){var style=new StyleBoxFlat{BgColor=new Color("#363636"),BorderColor=new Color("#d6e5bb")};style.SetBorderWidthAll(2);style.SetCornerRadiusAll(14);b.AddThemeStyleboxOverride("normal",style);}
                MenuArt(ArtifactImage(id),25,y+8,95,cardHeight-24);
                Text(page,a.name,130,y+9,286,30,22,Ink);
                Text(page,metric.label+"   "+metric.before+" → "+metric.after,130,y+41,306,30,16,RewardTint(id));
                Text(page,RewardRarity(id)+" · ×"+R.Stacks(id)+" → "+(R.Stacks(id)+1),130,y+72,295,23,14,Muted);
                if(selected)Text(page,"✓",422,y+10,32,28,21,Accent);
                if(id=="hunger")Text(page,metric.extra,130,y+95,315,20,12,new Color("#ed8e7c"));
                y+=cardHeight;
            }
            float actionsY=568;
            Btn(page,rewardDetails?"Свернуть":"Подробнее  ⌄",16,actionsY,213,50,()=>rewardDetails=!rewardDetails,false,rewardChoice!=null);
            if(R.room!=16)Btn(page,"Взять и остаться",239,actionsY,225,50,()=>AcquireReward(false),false,rewardChoice!=null);
            if(rewardChoice!=null&&rewardDetails){
                var a=CombatRules.Artifact(rewardChoice);var m=RewardMetric(R,rewardChoice);
                Text(page,RewardRarity(rewardChoice)+" · "+m.label+": "+m.before+" → "+m.after+". "+a.description+" "+m.extra,20,632,440,108,16,Muted);
            }
            Btn(page,R.room==16?"К эвакуации ↑":"Взять и продолжить ↑",16,774,448,60,()=>AcquireReward(true),true,rewardChoice!=null);
        }
        void RenderSupply(){
            Header("Снабжение","Сектор "+R.room+" · Осколки "+R.shards,R.phase=="supply"?null:()=>Switch("world"));
            float y=104;
            foreach(var offer in R.supply){
                var a=CombatRules.Artifact(offer.id);
                bool enabled=!offer.bought&&R.shards>=offer.price;
                Btn(page,"",16,y,448,130,()=>{if(Commit(()=>CombatRules.BuySupply(R,offer.id)))Cue("loot-reveal");},false,enabled);
                MenuArt(ArtifactImage(offer.id),24,y+12,100,106);
                Text(page,a.name,136,y+10,310,32,21);
                Text(page,a.description,136,y+43,310,44,15,Muted);
                Text(page,offer.bought?"Куплено":enabled?"Купить "+offer.price+" ◇ · останется "+(R.shards-offer.price):offer.price+" ◇ · не хватает "+(offer.price-R.shards),136,y+91,310,28,15,enabled?Gold:Muted);
                y+=138;
            }
            int cost=CombatRules.Price(R,8);
            float max=CombatRules.MaxHp(R),target=Math.Min(max,R.hp+max*.25f);
            Text(page,"Корпус",20,426,205,32,17);Text(page,Mathf.CeilToInt(R.hp)+" / "+Mathf.CeilToInt(max)+" HP",245,426,215,32,17);
            Fill(page,20,465,440,8,new Color("#2d3735"));Fill(page,20,465,440*target/max,8,new Color("#50695a"));Fill(page,20,465,440*R.hp/max,8,new Color("#b5d8c1"));
            bool repair=!R.repaired&&R.hp<max&&R.shards>=cost;
            Btn(page,"",16,490,448,108,()=>{if(Commit(()=>CombatRules.Repair(R)))Cue("ui-confirm");},false,repair);
            MenuArt(ArtifactImage("patch"),26,500,83,85);Text(page,"Ремонт корпуса",120,502,330,32,21);
            Text(page,R.repaired?"Уже выполнен":R.hp>=max?"Корпус цел":Mathf.CeilToInt(R.hp)+" → "+Mathf.CeilToInt(target)+" HP · "+cost+" ◇",120,540,330,38,16,Muted);
            Btn(page,"Продолжить экспедицию  →",16,774,448,60,()=>{Next();},true);
        }
        void VerifyRewardAssets(){
            foreach(var a in CombatRules.Catalog)ArtifactImage(a.id);
            var sample=new Expedition{hull="scout",hp=100};
            var m=RewardMetric(sample,"core");if(m.before!="100"||m.after!="115"||sample.artifacts.Count!=0)throw new InvalidOperationException("Reward metric mutates state");
            GD.Print("G1_R_REWARD_ASSETS_OK");
        }
    }
}
