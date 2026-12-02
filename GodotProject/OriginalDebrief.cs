using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
namespace Overstack {
    public partial class ExpeditionGame {
        Control debriefSheet;
        Button debriefAgain,debriefHome;
        Label debriefDamage,debriefLastHit;
        ScrollContainer debriefArtifacts;
        static string HitName(RecordedHit hit)=>hit.source switch{
            "mite"=>"Рой","dart"=>"Стрелок","ram"=>"Таран","mortar"=>"Гаубица","sniper"=>"Снайпер",
            "repair"=>"Ремонтник","interceptor"=>"Перехватчик","engineer"=>"Инженер","turret"=>"Турель",
            "chameleon"=>"Хамелеон","splitter"=>"Делитель","boss"=>hit.bossIndex>=0?CombatRules.BossName(hit.bossIndex):"Босс",
            "unknown_projectile"=>"Снаряд неизвестного источника","unknown"=>"Неизвестный источник",_=>hit.source};
        static string DamageName(string id)=>id=="shot"?"Выстрел":CombatRules.Artifact(id)?.name??id;
        static string DebriefDamageText(Expedition r){
            string top=string.Join(" · ",r.damageBySource.OrderByDescending(p=>p.Value).Take(3).Select(p=>DamageName(p.Key)+" "+Math.Floor(p.Value+.5).ToString(System.Globalization.CultureInfo.InvariantCulture)));
            return "Нанесённый урон: "+(top==""?"—":top);
        }
        void DebriefSymbol(Control parent,bool win){
            var n=new Node2D{Position=new Vector2(347,27),Scale=new Vector2(.98f,.98f)};parent.AddChild(n);
            var c=new Color(win?"#c0d8a8":"#d98e7b");
            void Stroke(Vector2[] pts,float width){var l=new Line2D{Points=pts,Width=width,DefaultColor=c,Antialiased=true,JointMode=Line2D.LineJointMode.Round,BeginCapMode=Line2D.LineCapMode.Round,EndCapMode=Line2D.LineCapMode.Round};n.AddChild(l);}
            if(win)Stroke(new[]{new Vector2(13,33),new Vector2(25,45),new Vector2(51,17)},4);
            else{Stroke(new[]{new Vector2(32,6),new Vector2(53,24),new Vector2(48,52),new Vector2(16,52),new Vector2(11,24),new Vector2(32,6)},3);
                Stroke(new[]{new Vector2(32,6),new Vector2(26,26),new Vector2(38,32),new Vector2(28,52)},3);}
        }
        void RenderSourceDebrief(){
            bool win=R.phase=="complete";
            Fill(page,0,0,480,854,new Color("#14191c"));
            if(win)MenuArt(HomeLandscape(),0,0,480,854,true);
            Fill(page,0,0,480,854,new Color(win?"#14221dbb":"#101518df"));
            // Original centered neutral result surface, symbol, route,
            // three metrics, source damage and collected artifact thumbnails.
            var owned=CombatRules.Catalog.Where(a=>R.Stacks(a.id)>0).ToArray();
            int rows=owned.Length==0?0:Mathf.CeilToInt(owned.Length/5f);
            float artHeight=Math.Min(2,rows)*72;
            float legacyHeight=R.damageTrackingVersion==0?24:0;
            float detailHeight=145+legacyHeight+(artHeight>0?artHeight+12:0);
            float height=442+detailHeight;
            debriefArtifacts=null;
            debriefSheet=Rect(page,"SourceDebrief",18,(854-height)/2,444,height);
            RunPanel(debriefSheet,0,0,444,height,new Color(win?"#242d28":"#242729"),24);
            RewardLine(debriefSheet,win?"Эвакуация успешна":"Корпус потерян",22,20,309,28,19,new Color(win?"#b6d6ad":"#ffc2ac"));
            RewardLine(debriefSheet,win?"Ты выжил":"Забег окончен",22,53,308,52,37,runText,true,27);
            RewardLine(debriefSheet,win?"Экспедиция завершена.":"Сектор "+R.room+" · "+Rules.Hull(R.hull).name,22,110,400,30,21,runMuted);
            DebriefSymbol(debriefSheet,win);
            int current=Rules.CycleSlot(R.room);
            for(int i=1;i<=16;i++){
                float h=i==current?10:6;
                var m=new HudMeter{Position=new Vector2(22+(i-1)*25.125f,161-h),Size=new Vector2(20.5f,h),
                    TrackColor=Colors.Transparent,FillColor=new Color(i==current?"#f4f4f2":i<current?"#a8b5a0":"#ffffff22"),Value=1,MouseFilter=Control.MouseFilterEnum.Ignore};debriefSheet.AddChild(m);
            }
            RunPanel(debriefSheet,22,177,400,91,runCell,24);
            Fill(debriefSheet,153,187,1,70,runLine);Fill(debriefSheet,286,187,1,70,runLine);
            RunStat(debriefSheet,34,185,113,R.room.ToString(),"СЕКТОР");
            RunStat(debriefSheet,165,185,113,R.kills.ToString(),"ЦЕЛИ");
            RunStat(debriefSheet,298,185,113,R.artifacts.Sum(a=>a.count).ToString(),"АРТЕФАКТЫ");
            RunPanel(debriefSheet,22,283,400,detailHeight,runCell,21);
            RewardLine(debriefSheet,"Активный бой "+Mathf.FloorToInt(R.activeTime)+" с · Угроза "+Mathf.FloorToInt(R.elapsed)+" с",34,294,376,27,19,runText,false,13);
            string hit=win?"Успешная эвакуация":R.lastHit==null?"Причина поражения не записана":"Последнее попадание: "+HitName(R.lastHit)+" · "+Num(R.lastHit.amount)+" урона";
            debriefLastHit=RewardLine(debriefSheet,hit,34,324,376,28,19,runMuted,false,13);
            debriefDamage=RewardLine(debriefSheet,DebriefDamageText(R),34,355,376,28,19,runText,false,13);
            float artY=390;
            if(R.damageTrackingVersion==0){RewardLine(debriefSheet,"Урон учтён только после обновления",34,386,376,23,16,runMuted);artY+=24;}
            // No empty inventory viewport. Show complete rows, then scroll;
            // the panel itself is centered and sized to actual content.
            if(rows>0){
                debriefArtifacts=new ScrollContainer{Position=new Vector2(34,artY),Size=new Vector2(376,artHeight),
                    HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
                debriefSheet.AddChild(debriefArtifacts);
                var content=new Control{CustomMinimumSize=new Vector2(360,rows*72),MouseFilter=Control.MouseFilterEnum.Ignore};
                debriefArtifacts.AddChild(content);
                for(int i=0;i<owned.Length;i++){var a=owned[i];float x=i%5*72,y=i/5*72;RunArt(content,ArtifactImage(a.id),x+6,y,54,49);
                    var count=RewardLine(content,"×"+R.Stacks(a.id),x+2,y+49,68,22,15,runText,true,12);count.HorizontalAlignment=HorizontalAlignment.Center;}
            }
            float bottom=283+detailHeight;
            RewardLine(debriefSheet,"Продано "+R.sales.Sum(s=>s.amount+s.bonus)+" кр. · Несданный груз "+R.cargo.Value+" кр.",34,bottom-36,376,27,16,runMuted,false,12);
            debriefAgain=RunButton(debriefSheet,"Новый забег  →",22,bottom+16,400,66,()=>{if(Commit(()=>{FinishExpedition(win);profile.run=null;}))Switch("contracts");},true);
            debriefHome=RunButton(debriefSheet,"В главное меню",22,bottom+94,400,48,()=>{if(Commit(()=>{FinishExpedition(win);profile.run=null;}))Switch("home");});
        }
        async Task VerifySourceDebrief(){
            var saved=ProfileStoreGodot.Copy(profile);
            try{
                profile=new Profile();Switch("home");StartRun();
                if(R.damageTrackingVersion!=1)throw new Exception("New damage ledger identity");
                var target=R.enemies[0];float targetHp=target.hp;
                CombatRules.Hit(R,target,5,"shot");CombatRules.Hit(R,target,1000,"rocket");
                if(Math.Abs(R.damageBySource["shot"]-5)>.001||Math.Abs(R.damageBySource["rocket"]-(targetHp-5))>.001)
                    throw new Exception("Damage ledger overkill");
                R.invulnerability=0;R.hp=10;
                CombatRules.Hurt(R,7,null,"dart");
                if(R.lastHit.source!="dart"||R.lastHit.amount!=7||Math.Abs(R.hitTaken-7)>.001)throw new Exception("Damage ledger received");
                CombatRules.Hurt(R,99,null,"boss",3);
                if(R.lastHit.source!="dart"||Math.Abs(R.hitTaken-7)>.001)throw new Exception("Invulnerable hit recorded");
                R.invulnerability=0;CombatRules.Hurt(R,9,null,"boss",3);
                if(R.lastHit.bossIndex!=3||R.lastHit.amount!=9||R.hp!=0||Math.Abs(R.hitTaken-16)>.001)throw new Exception("Lethal source tracking");
                var copy=ProfileStoreGodot.Copy(profile);
                if(!copy.run.ValidDamageLedger()||copy.run.lastHit.bossIndex!=3||copy.run.damageBySource.Count!=2)throw new Exception("Damage ledger persistence");
                FinishExpedition(false);Switch("debrief");dirty=false;BuildPage();
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(!debriefDamage.Text.Contains("Выстрел 5")||!debriefLastHit.Text.Contains(CombatRules.BossName(3))||debriefSheet.GetGlobalRect().End.Y>854||profile.runs!=1)
                    throw new Exception("Source failure debrief");
                if(debriefArtifacts!=null||debriefSheet.Size.Y>=650)throw new Exception("Empty debrief reserves loot space");
                await Capture("source_debrief_failure");
                debriefHome.EmitSignal(Button.SignalName.Pressed);
                if(screen!="home"||R!=null||profile.runs!=1)throw new Exception("Debrief record duplication");
                profile=copy;FinishExpedition(true);Switch("debrief");dirty=false;BuildPage();
                await Capture("source_debrief_success");
                if(profile.runs!=1||profile.wins!=1||!debriefAgain.Visible)throw new Exception("Source success debrief");
                foreach(var artifact in CombatRules.Catalog.Take(13))R.artifacts.Add(new ArtifactStack{id=artifact.id,count=1});
                dirty=false;BuildPage();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(debriefArtifacts==null||Math.Abs(debriefArtifacts.Size.Y-144)>.1f||
                    debriefSheet.GetGlobalRect().End.Y>854||debriefHome.GetGlobalRect().End.Y>debriefSheet.GetGlobalRect().End.Y)
                    throw new Exception("Debrief complete rows/scroll");
                await Capture("source_debrief_inventory");
                GD.Print("G1_R_SOURCE_DEBRIEF_OK actual_damage=true last_hit=true ledger_restore=true records_once=true adaptive_content=true");
            }finally{profile=saved;Rebuild();Switch("world");dirty=false;BuildPage();}
        }
    }
}
