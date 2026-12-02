using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        // Source 000.part menus-410 and source 023.part renderShop,
        // renderPauseMenu and renderEvac. Coordinates in the existing compact
        // 480x854 design canvas (320x568 CSS at 1.5x).
        readonly Color runPlane=new("#202020f5"),runCell=new("#ffffff0e"),runLine=new("#ffffff1b"),runText=new("#f4f4f2"),runMuted=new("#b8b8b6");
        Control supplySheet,supplyOffers,supplyRepair,pauseSheet,evacSheet;
        Button supplyRepairAction,pauseResumeAction,evacAction,loopAction;
        Label supplyWallet;
        Panel RunPanel(Control parent,float x,float y,float w,float h,Color color,int radius=22,bool border=true){
            var n=new Panel{Position=new Vector2(x,y),Size=new Vector2(w,h),MouseFilter=Control.MouseFilterEnum.Ignore};
            var style=new StyleBoxFlat{BgColor=color,BorderColor=runLine};style.SetCornerRadiusAll(radius);style.SetBorderWidthAll(border?1:0);
            n.AddThemeStyleboxOverride("panel",style);parent.AddChild(n);return n;
        }
        Button RunButton(Control parent,string label,float x,float y,float w,float h,Action action,bool primary=false,bool enabled=true,bool danger=false){
            var b=Btn(parent,label,x,y,w,h,action,false,enabled);b.AddThemeFontOverride("font",HudBoldFont());b.AddThemeFontSizeOverride("font_size",22);
            foreach(string k in new[]{"normal","hover","pressed","disabled","focus"}){
                Color color=primary?new Color(k=="pressed"?"#d5d5cf":"#eeeee9"):k=="pressed"?new Color("#ffffff21"):runCell;
                if(k=="disabled")color=new Color("#ffffff08");
                var style=new StyleBoxFlat{BgColor=color,BorderColor=runLine};style.SetCornerRadiusAll(21);style.SetBorderWidthAll(primary?0:1);b.AddThemeStyleboxOverride(k,style);
            }
            Color ink=primary?new Color("#202020"):danger?new Color("#f0b0a0"):runText;
            foreach(string k in new[]{"font_color","font_hover_color","font_pressed_color","font_focus_color"})b.AddThemeColorOverride(k,ink);
            b.AddThemeColorOverride("font_disabled_color",new Color("#777777"));return b;
        }
        void RunArt(Control parent,Texture2D texture,float x,float y,float w,float h,float alpha=1){
            var n=new TextureRect{ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter=Control.MouseFilterEnum.Ignore,Modulate=new Color(1,1,1,alpha)};
            parent.AddChild(n);n.Texture=texture;n.Position=new Vector2(x,y);n.Size=new Vector2(w,h);
        }
        void RunParagraph(Control parent,string text,float x,float y,float w,int fontSize,Color color){
            var lines=WrapRewardDetail(text,ThemeDB.FallbackFont,fontSize,w-2);
            float h=Mathf.Ceil(ThemeDB.FallbackFont.GetHeight(fontSize))+2;
            foreach(var line in lines){RewardLine(parent,line,x,y,w,h,fontSize,color,false,fontSize);y+=h;}
        }
        void DrawSupplyOffers(float y){
            supplyOffers=Rect(supplySheet,"SupplyOffers",18,y,414,240);
            for(int i=0;i<R.supply.Count;i++){
                var offer=R.supply[i];var a=CombatRules.Artifact(offer.id);
                bool enabled=!offer.bought&&R.shards>=offer.price;float top=i*120;
                var b=RunButton(supplyOffers,"",0,top,414,114,()=>{
                    bool bought=false;if(Commit(()=>bought=CombatRules.BuySupply(R,offer.id))&&bought)Cue("loot-reveal");
                },false,enabled);b.Name="SupplyOffer_"+offer.id;
                RunArt(supplyOffers,ArtifactImage(offer.id),9,top+18,78,78,enabled?1:.55f);
                RewardLine(supplyOffers,a.name,99,top+8,302,30,24,runText,true,16);
                RewardLine(supplyOffers,a.description,99,top+38,302,28,18,runMuted,false,13);
                string price=offer.bought?"Куплено":R.shards<offer.price?offer.price+" ◇ · не хватает "+(offer.price-R.shards):"Купить "+offer.price+" ◇ · останется "+(R.shards-offer.price);
                RewardLine(supplyOffers,price,99,top+73,302,30,19,enabled?new Color("#c0d8a8"):runMuted,true,13);
            }
        }
        void DrawSupplyRepair(float y){
            supplyRepair=Rect(supplySheet,"SupplyRepair",18,y,414,156);
            RunPanel(supplyRepair,0,0,414,150,runCell,22);
            float max=CombatRules.MaxHp(R),target=Math.Min(max,R.hp+max*.25f);int cost=CombatRules.Price(R,8);
            int hpInt=Mathf.CeilToInt(R.hp),targetInt=Mathf.CeilToInt(target);
            RewardLine(supplyRepair,"Корпус",12,8,172,26,19,runMuted);
            var hpLabel=RewardLine(supplyRepair,hpInt+" / "+Mathf.CeilToInt(max)+" HP",183,8,219,26,19,runText,true);hpLabel.HorizontalAlignment=HorizontalAlignment.Right;
            var bar=new HudMeter{Position=new Vector2(12,40),Size=new Vector2(390,9),MouseFilter=Control.MouseFilterEnum.Ignore,TrackColor=new Color("#ffffff22"),FillColor=new Color("#ffffff25"),Value=R.repaired?R.hp/max:target/max};
            supplyRepair.AddChild(bar);
            var current=new HudMeter{Position=bar.Position,Size=bar.Size,MouseFilter=Control.MouseFilterEnum.Ignore,TrackColor=Colors.Transparent,FillColor=new Color("#acd8b7"),Value=R.hp/max};supplyRepair.AddChild(current);
            bool enabled=!R.repaired&&R.hp<max&&R.shards>=cost;
            supplyRepairAction=RunButton(supplyRepair,"",8,58,398,80,()=>{
                bool repaired=false;if(Commit(()=>repaired=CombatRules.Repair(R))&&repaired)Cue("ui-confirm");
            },false,enabled);
            RunArt(supplyRepair,ArtifactImage("patch"),15,68,60,60,enabled?1:.55f);
            RewardLine(supplyRepair,"Ремонт корпуса",81,64,244,30,21,runText,true,15);
            string info=R.repaired?"Уже выполнен":R.hp>=max?"Корпус цел":R.shards<cost?"Не хватает "+(cost-R.shards)+" ◇ · "+hpInt+" → "+targetInt+" HP":hpInt+" → "+targetInt+" HP · +"+(targetInt-hpInt);
            RewardLine(supplyRepair,info,81,98,244,28,17,runMuted,false,12);
            var price=RewardLine(supplyRepair,cost+" ◇",328,75,67,40,19,runText,true,13);price.HorizontalAlignment=HorizontalAlignment.Right;
        }
        void RenderSourceSupply(){
            Fill(page,0,0,480,854,new Color("#11191f"));
            // Original dock-view is a stationary sprite above the shop, not a
            // new 3D hangar. Use the existing source hull art and terrain.
            MenuArt(GD.Load<Texture2D>("res://Assets/OriginalArt/ground_"+Rules.Biome(R.room)+".jpg"),0,0,480,854,true);
            Fill(page,0,0,480,854,new Color("#1015189c"));
            const float top=226,height=613;
            RunArt(page,OriginalTexture("actor_"+R.hull),138,13,204,197);
            supplySheet=Rect(page,"SourceSupplySheet",15,top,450,height);RunPanel(supplySheet,0,0,450,height,runPlane,30);
            RewardLine(supplySheet,"Сектор "+R.room,18,12,266,23,17,runMuted);
            RewardLine(supplySheet,"Снабжение",18,35,286,40,33,runText,true,26);
            var walletLabel=RewardLine(supplySheet,"Осколки",308,12,123,23,17,runMuted);walletLabel.HorizontalAlignment=HorizontalAlignment.Right;
            supplyWallet=RewardLine(supplySheet,R.shards.ToString(),297,35,134,40,31,runText,true,20);supplyWallet.HorizontalAlignment=HorizontalAlignment.Right;
            bool critical=R.hp/CombatRules.MaxHp(R)<=.35f;
            DrawSupplyRepair(critical?88:334);DrawSupplyOffers(critical?250:88);
            RunButton(supplySheet,"Продолжить экспедицию  →",18,526,414,69,Next,true);
        }
        void RenderSourcePause(){
            BattleHudShade();Fill(page,0,0,480,854,new Color("#1015189c"));
            // Keep the native extra sound mixer reachable in Settings, instead
            // of crowding the original pause composition with two sliders.
            const float height=590;
            pauseSheet=Rect(page,"SourcePauseSheet",18,(854-height)/2,444,height);
            RunPanel(pauseSheet,0,0,444,height,runPlane,33);
            RewardLine(pauseSheet,"Пауза",26,22,392,53,43,runText,true);
            RunPanel(pauseSheet,24,84,396,65,runCell,18);
            RewardLine(pauseSheet,"Сектор "+R.room.ToString("00"),41,99,159,36,21,runMuted);
            var state=RewardLine(pauseSheet,"Корпус "+Mathf.CeilToInt(R.hp)+"/"+Mathf.CeilToInt(CombatRules.MaxHp(R)),208,99,195,36,21,runText,true,15);state.HorizontalAlignment=HorizontalAlignment.Right;
            pauseResumeAction=RunButton(pauseSheet,"Продолжить  →",24,163,396,72,()=>Switch("world"),true);
            if(Pending)RunButton(pauseSheet,tradeAbortConfirm?"Подтвердить отмену":"Отменить передачу",24,247,396,54,Abort,false,true,true);
            else RunButton(pauseSheet,"Грузовой отсек",24,247,396,54,()=>{selectedHold=selectedId=null;Switch("cargoOnly");});
            RunButton(pauseSheet,profile.sound?"Звук: вкл":"Звук: выкл",24,313,396,54,ToggleOriginalSound);
            RunButton(pauseSheet,"Настройки  ›",24,379,396,54,()=>{settingsReturn="pause";Switch("settings");});
            RunButton(pauseSheet,"Сохранить и выйти  ›",24,445,396,54,()=>{if(Save())Switch("home");});
            RunButton(pauseSheet,"Начать заново  ›",24,511,396,54,()=>{restartReturn="pause";Switch("restart");},false,true,true);
        }
        void RunStat(Control parent,float x,float y,float w,string value,string caption){
            RewardLine(parent,value,x,y,w,45,34,runText,true,20);
            RewardLine(parent,caption,x,y+45,w,25,17,runMuted,false,13);
        }
        void RenderSourceEvacuation(){
            Fill(page,0,0,480,854,new Color("#14191c"));
            MenuArt(HomeLandscape(),0,0,480,854,true);
            var gradient=new Gradient{Offsets=new[]{0f,.10f,.57f,.85f,1f},Colors=new[]{new Color("#14191c00"),new Color("#14191c00"),new Color("#14191ce0"),new Color("#14191c"),new Color("#14191c")}};
            var gt=new GradientTexture2D{Gradient=gradient,Width=1,Height=854,FillFrom=Vector2.Zero,FillTo=new Vector2(0,1)};
            FeedImage(page,gt,Vector2.Zero,new Vector2(480,854));
            const float height=494;
            evacSheet=Rect(page,"SourceEvacuationDecision",18,854-18-height,444,height);RunPanel(evacSheet,0,0,444,height,runPlane,33);
            RewardLine(evacSheet,"Маршрут завершён",24,20,272,26,19,runText,true);
            var route=RewardLine(evacSheet,"16 / 16",303,20,117,26,19,runMuted);route.HorizontalAlignment=HorizontalAlignment.Right;
            RewardLine(evacSheet,"Путь домой",24,58,396,53,39,runText,true);
            RunParagraph(evacSheet,"Твой корпус выдержал четыре стадии. Можно завершить экспедицию или продолжить с этой сборкой.",24,124,396,19,runMuted);
            RunPanel(evacSheet,24,211,396,99,runCell,24);
            Fill(evacSheet,156,223,1,75,runLine);Fill(evacSheet,288,223,1,75,runLine);
            RunStat(evacSheet,36,223,114,Mathf.CeilToInt(R.hp).ToString(),"HP из "+Mathf.CeilToInt(CombatRules.MaxHp(R)));
            RunStat(evacSheet,168,223,114,R.kills.ToString(),"Врагов");
            RunStat(evacSheet,300,223,112,R.artifacts.Sum(a=>a.count).ToString(),"Артефактов");
            evacAction=RunButton(evacSheet,"Эвакуироваться  →",24,324,396,69,Evacuate,true);
            loopAction=RunButton(evacSheet,"Продолжить забег  ›",24,405,396,64,ContinueCycle);
            // The cryo hint is in the decision, not a separate invented card.
            // Reserve room below both actions via a slightly taller panel.
            evacSheet.Size=new Vector2(444,height+48);
            evacSheet.Position=new Vector2(18,854-18-height-48);
            ((Panel)evacSheet.GetChild(0)).Size=evacSheet.Size;
            RunParagraph(evacSheet,"Далее — Криокомплекс. Угроза растёт, сборка сохраняется.",24,480,396,17,runMuted);
        }
        async Task VerifySourceRunMenus(){
            var saved=ProfileStoreGodot.Copy(profile);
            try{
                profile=new Profile();Switch("home");StartRun();
                float time=R.elapsed,hp=R.hp;uint rng=R.combatRng;
                Switch("pause");dirty=false;BuildPage();
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(!view.Visible||!battleBackdrop.Visible||pauseSheet.GetGlobalRect().End.Y>854||pauseResumeAction.Disabled)
                    throw new Exception("Source pause backdrop/layout");
                await Capture("source_pause_menu");
                if(R.elapsed!=time||R.hp!=hp||R.combatRng!=rng)throw new Exception("Pause mutated simulation");
                pauseResumeAction.EmitSignal(Button.SignalName.Pressed);
                if(screen!="world"||R.phase!="combat"||R.elapsed!=time)throw new Exception("Source pause resume");
                Enter(2);R.enemies.Clear();R.reserve.Clear();CombatRules.Clear(R);CombatRules.TakeReward(R,R.offered[0]);VisitSupply();
                if(R.phase!="supply"||R.supply.Count!=2)throw new Exception("Source supply fixture");
                R.hp=CombatRules.MaxHp(R)*.3f;R.shards=100;dirty=false;BuildPage();
                if(supplyRepair.Position.Y>=supplyOffers.Position.Y||supplyRepairAction.Disabled)throw new Exception("Critical repair precedence");
                int cost=CombatRules.Price(R,8),money=R.shards;hp=R.hp;
                await Capture("source_supply_critical");
                supplyRepairAction.EmitSignal(Button.SignalName.Pressed);
                if(!R.repaired||R.shards!=money-cost||Math.Abs(R.hp-(hp+CombatRules.MaxHp(R)*.25f))>.001f)
                    throw new Exception("Source repair transaction");
                dirty=false;BuildPage();
                if(!supplyRepairAction.Disabled||supplyOffers.Position.Y>=supplyRepair.Position.Y)throw new Exception("Source repair normal layout");
                await Capture("source_supply_repaired");
                var offer=R.supply[0];money=R.shards;int stacks=R.Stacks(offer.id);
                supplyOffers.GetNode<Button>("SupplyOffer_"+offer.id).EmitSignal(Button.SignalName.Pressed);
                if(!offer.bought||R.shards!=money-offer.price||R.Stacks(offer.id)!=stacks+1)
                    throw new Exception("Source supply purchase");
                dirty=false;BuildPage();
                if(!supplyOffers.GetNode<Button>("SupplyOffer_"+offer.id).Disabled||supplyWallet.Text!=R.shards.ToString())
                    throw new Exception("Source supply purchased UI");
                Next();if(R.room!=4||R.phase!="combat")throw new Exception("Source supply leave");
                Enter(16);R.enemies.Clear();R.reserve.Clear();CombatRules.Clear(R);CombatRules.TakeReward(R,R.offered[0]);Next();
                dirty=false;BuildPage();
                if(screen!="evac"||evacSheet.GetGlobalRect().End.Y>854||!evacAction.Visible||!loopAction.Visible||profile.runs!=0)
                    throw new Exception("Source evacuation composition");
                await Capture("source_evacuation_decision");
                var fork=ProfileStoreGodot.Copy(profile);
                loopAction.EmitSignal(Button.SignalName.Pressed);
                if(R.room!=17||R.phase!="combat"||profile.runs!=0)throw new Exception("Source evacuation continue");
                profile=fork;Switch("evac");dirty=false;BuildPage();evacAction.EmitSignal(Button.SignalName.Pressed);
                if(R.phase!="complete"||profile.runs!=1||profile.wins!=1)throw new Exception("Source evacuation commit");
                GD.Print("G1_R_SOURCE_RUN_MENUS_OK pause=true supply=true repair_priority=true evacuation=true");
            }finally{profile=saved;Rebuild();Switch("world");dirty=false;BuildPage();}
        }
    }
}
