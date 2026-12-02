using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        // Source 000.part component contract and compact HUD CSS;
        // source 024.part dnaFit()/hud(). UI reads simulation state only.
        FontVariation sourceHudBold;
        FontVariation HudBoldFont()=>sourceHudBold??=new FontVariation{BaseFont=ThemeDB.FallbackFont,VariationEmbolden=.55f};
        Label BoldHud(Label l){l.AddThemeFontOverride("font",HudBoldFont());return l;}
        readonly Color hudInk=new("#f4f4f4"),hudDanger=new("#ed8e7c");
        HudMeter[] battleRoute;
        const float RouteWidth=106*BattleUiScale,RouteGap=3*BattleUiScale,RouteSegment=(RouteWidth-15*RouteGap)/16;
        HudMeter battleDashReady;
        Panel battleDashCounter;
        static readonly Color HudTrackColor=new("#ffffff22");
        Label battleEnemyCount,battleBossName;
        HudMeter battleEnemyTrack,battleBossTrack,battlePressure;
        TextureRect battleGlyph;
        TextureRect[] battleBag;
        string battleGlyphKey,battleBagKey;
        int battleRouteRoom=-1;
        void SyncBattleBackdrop(){
            if(battleBackdrop==null||R==null)return;
            var texture=GD.Load<Texture2D>("res://Assets/OriginalArt/ground_"+Rules.Biome(R.room)+".jpg");
            if(texture==null)throw new Exception("Source battle backdrop missing");
            float fit=ArenaHeight/520;
            battleBackdrop.Texture=texture;
            battleBackdrop.Position=new Vector2(ArenaLeft-80*fit,ArenaTop-180*fit);
            battleBackdrop.Size=new Vector2(520*fit,880*fit);
        }
        void BattleHudShade(){
            // The original terrain covers the whole canvas; the HUD uses a
            // fade, not two hard-edged green rectangles.
            float bottom=854-ArenaTop-ArenaHeight;
            float topSolid=ArenaTop-Math.Min(32*BattleUiScale,ArenaTop*.25f);
            float bottomSolid=bottom-Math.Min(35*BattleUiScale,bottom*.22f);
            var gradient=new Gradient{
                Offsets=new[]{0f,topSolid/854,ArenaTop/854,(ArenaTop+ArenaHeight)/854,(854-bottomSolid)/854,1f},
                Colors=new[]{new Color("#1c1c1c"),new Color("#1c1c1c"),new Color("#1c1c1c00"),new Color("#1c1c1c00"),new Color("#1c1c1c"),new Color("#1c1c1c")}
            };
            var tex=new GradientTexture2D{Gradient=gradient,Width=1,Height=854,FillFrom=Vector2.Zero,FillTo=new Vector2(0,1)};
            var shade=new TextureRect{Name="SourceHudFade",Texture=tex,Position=Vector2.Zero,Size=new Vector2(480,854),
                ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,StretchMode=TextureRect.StretchModeEnum.Scale,MouseFilter=Control.MouseFilterEnum.Ignore};
            page.AddChild(shade);
        }
        void BattlePanel(float x,float y,float w,float h){
            var n=new Panel{Position=new Vector2(x,y),Size=new Vector2(w,h),MouseFilter=Control.MouseFilterEnum.Ignore};
            var s=new StyleBoxFlat{BgColor=new Color("#242424")};s.SetCornerRadiusAll(30);n.AddThemeStyleboxOverride("panel",s);page.AddChild(n);
        }
        Button BattleHudButton(string label,float x,float y,float w,float h,Action action,bool enabled,bool dash=false){
            var b=Btn(page,label,x,y,w,h,action,false,enabled);b.AddThemeFontSizeOverride("font_size",dash?25:30);b.AddThemeFontOverride("font",HudBoldFont());
            foreach(string state in new[]{"normal","hover","pressed","disabled"}){
                string hex=state=="disabled"?(dash?"#363636":"#303030"):state=="pressed"?"#363636":dash?"#444444":"#242424";
                var style=new StyleBoxFlat{BgColor=new Color(hex)};style.SetCornerRadiusAll(dash?24:18);
                b.AddThemeStyleboxOverride(state,style);
            }
            foreach(string name in new[]{"font_color","font_hover_color","font_pressed_color","font_disabled_color"})b.AddThemeColorOverride(name,hudInk);
            return b;
        }
        void BuildBattleHud(){
            BattleHudShade();battleRouteRoom=-1;battleGlyphKey=battleBagKey=null;
            sectorHud=BoldHud(Text(page,"",24,7,170,39,27,hudInk));
            battleRoute=new HudMeter[16];
            for(int i=0;i<16;i++){
                var n=HudBar(24+i*(RouteSegment+RouteGap),57,RouteSegment,6);
                n.TrackColor=Colors.Transparent;n.FillColor=HudTrackColor;n.Value=1;battleRoute[i]=n;
            }
            clockHud=BoldHud(Text(page,"",237,4,141,48,39,hudInk));clockHud.HorizontalAlignment=HorizontalAlignment.Right;
            difficultyHud=BoldHud(Text(page,"",300,48,78,30,24,new Color("#c8d8d5")));difficultyHud.HorizontalAlignment=HorizontalAlignment.Right;
            battlePressure=HudBar(251,63,42,6);battlePressure.FillColor=new Color("#a0a0a0");battlePressure.TrackColor=HudTrackColor;
            var pause=BattleHudButton("",390,9,66,66,()=>{Save();Switch("pause");},screen=="world");
            pause.TooltipText="Пауза";
            // Original 20x20 SVG, 18 CSS px: two rounded rectangles.
            for(int i=0;i<2;i++){
                var bar=new Panel{Position=new Vector2(19.5f+(4+8*i)*1.35f,19.5f+3*1.35f),Size=new Vector2(4*1.35f,14*1.35f),MouseFilter=Control.MouseFilterEnum.Ignore};
                var style=new StyleBoxFlat{BgColor=hudInk};style.SetCornerRadiusAll(1);bar.AddThemeStyleboxOverride("panel",style);pause.AddChild(bar);
            }
            battleGlyph=new TextureRect{Position=new Vector2(24,66),Size=new Vector2(36,36),MouseFilter=Control.MouseFilterEnum.Ignore,
                ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered};page.AddChild(battleGlyph);
            battleEnemyCount=BoldHud(Text(page,"",67.5f,67.5f,24,34.5f,25,hudInk));
            battleEnemyCount.AutowrapMode=TextServer.AutowrapMode.Off;
            battleEnemyTrack=HudBar(97,81.75f,86,6);battleEnemyTrack.FillColor=new Color("#c9c9c9");battleEnemyTrack.TrackColor=HudTrackColor;
            battleBossName=BoldHud(Text(page,"",24,68,337,29,24,hudDanger));
            battleBossTrack=HudBar(24,100.5f,432,7.5f);battleBossTrack.FillColor=hudDanger;battleBossTrack.TrackColor=HudTrackColor;
            BattlePanel(12,719,456,129);
            hp=BoldHud(Text(page,"",24,722,273,40.5f,33,hudInk));
            health=HudBar(24,770,273,10.5f);health.TrackColor=HudTrackColor;
            buildHud=Text(page,"",24,794,180,44,24,hudInk);
            battleBag=new TextureRect[2];
            for(int i=0;i<2;i++){
                var n=new TextureRect{Position=new Vector2(207+i*43,793),Size=new Vector2(40,40),MouseFilter=Control.MouseFilterEnum.Ignore,
                    ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,Visible=false};
                page.AddChild(n);battleBag[i]=n;
            }
            dashAction=BattleHudButton("Рывок",315,741.5f,141,96,Dash,screen=="world"&&(R.phase=="combat"||Pending),true);
            battleDashReady=HudBar(327,819.5f,117,6);battleDashReady.TrackColor=HudTrackColor;
            battleDashReady.FillColor=new Color("#acd8b7");battleDashReady.Visible=false;
            battleDashCounter=new Panel{Position=dashAction.Position,Size=dashAction.Size,MouseFilter=Control.MouseFilterEnum.Ignore,Visible=false};
            var counterStyle=new StyleBoxFlat{BgColor=Colors.Transparent,BorderColor=new Color("#acd8b7")};counterStyle.SetBorderWidthAll(2);counterStyle.SetCornerRadiusAll(24);
            battleDashCounter.AddThemeStyleboxOverride("panel",counterStyle);page.AddChild(battleDashCounter);
            status=Text(page,"",16,120,448,33,24,hudInk);status.HorizontalAlignment=HorizontalAlignment.Center;
            progress=HudBar(24,560,432,6);
        }
        int BattleEncounterTotal(int remaining){
            if(R.encounterTotal>0)return Math.Max(remaining,R.encounterTotal);
            var plan=CombatRules.Plan(R.seed,R.room,R.bonusActive,R.routeRoom==R.room?R.routeVariant:-1);
            return Math.Max(remaining,plan.first.Length+plan.reserve.Length);
        }
        void UpdateBattleHud(){
            float max=CombatRules.MaxHp(R),q=Mathf.Clamp(R.hp/max,0,1);
            hp.Text=Mathf.CeilToInt(R.hp)+" / "+Mathf.CeilToInt(max);health.Value=q;health.FillColor=q<=.25f?hudDanger:new Color("#acd8b7");
            int step=(R.room-1)%16+1;sectorHud.Text=step.ToString("00")+" / 16";
            if(battleRouteRoom!=R.room){
                battleRouteRoom=R.room;
                for(int i=0;i<16;i++){
                    int slot=i+1;float h=slot==step||slot%4==0?12:6;
                    battleRoute[i].Position=new Vector2(24+i*(RouteSegment+RouteGap),63-h);
                    battleRoute[i].Size=new Vector2(RouteSegment,h);
                    battleRoute[i].FillColor=slot==step?hudInk:slot<step?new Color("#858585"):HudTrackColor;
                    battleRoute[i].QueueRedraw();
                }
            }
            int seconds=Math.Max(0,Mathf.FloorToInt(R.elapsed));clockHud.Text=(seconds/60).ToString("00")+":"+(seconds%60).ToString("00");
            float difficulty=CombatRules.Difficulty(R);
            difficultyHud.Text="×"+difficulty.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture);
            difficultyHud.Modulate=Colors.White;
            var pressureColor=new Color(difficulty>=2?"#e98a72":difficulty>=1.35f?"#e8c08a":"#c8d8d5");
            difficultyHud.AddThemeColorOverride("font_color",pressureColor);battlePressure.FillColor=pressureColor;battlePressure.Value=(difficulty-1)/2;
            var boss=R.enemies.FirstOrDefault(e=>e.hp>0&&e.kind=="boss");
            bool bossVisible=boss!=null&&(R.phase=="combat"||Pending);
            battleBossName.Visible=battleBossTrack.Visible=bossVisible;
            battleGlyph.Visible=battleEnemyCount.Visible=battleEnemyTrack.Visible=!bossVisible;
            if(bossVisible){
                battleBossName.Text=CombatRules.BossName(boss.bossIndex)+(boss.phase2?" · II":"");
                battleBossName.TooltipText=Mathf.CeilToInt(boss.hp)+" / "+Mathf.CeilToInt(boss.maxHp);
                battleBossTrack.Value=boss.hp/Math.Max(.001f,boss.maxHp);
            }else{
                int remaining=R.enemies.Count(e=>e.hp>0)+R.reserve.Count,total=Pending?Math.Max(remaining,R.encounterTotal):BattleEncounterTotal(remaining);
                battleEnemyCount.Text=remaining.ToString();battleEnemyTrack.Value=total>0?remaining/(float)total:0;
                float countWidth=SalvageMeasure(HudBoldFont(),battleEnemyCount.Text,25)+1;
                battleEnemyCount.Size=new Vector2(countWidth,34.5f);
                float left=67.5f+countWidth+12;
                battleEnemyTrack.Position=new Vector2(left,81.75f);
                battleEnemyTrack.Size=new Vector2(Math.Max(0,183-left),6);
                var focus=R.enemies.FirstOrDefault(e=>e.hp>0&&e.wind>0)??R.enemies.FirstOrDefault(e=>e.hp>0&&e.kind=="mortar")??R.enemies.FirstOrDefault(e=>e.hp>0);
                string key=focus==null?"combat_atlas/enemy_mite":EnemyAtlas(focus,0);
                if(key!=battleGlyphKey){
                    battleGlyphKey=key;battleGlyph.Texture=new AtlasTexture{Atlas=OriginalTexture(key),Region=new Rect2(6*194+1,1,192,192),FilterClip=true};
                }
            }
            int count=R.artifacts.Sum(a=>a.count);
            buildHud.Text=count==0?"Сборка":"Сборка "+count;
            var ids=R.artifacts.Where(a=>a.count>0).Take(2).Select(a=>a.id).ToArray();string bag=string.Join(":",ids);
            if(bag!=battleBagKey){battleBagKey=bag;for(int i=0;i<2;i++){battleBag[i].Visible=i<ids.Length;if(i<ids.Length)battleBag[i].Texture=ArtifactImage(ids[i]);}}
            battleDashReady.Visible=screen!="world"||R.phase!="combat"&&!Pending||R.dashClock>0;
            battleDashReady.Value=1-R.dashClock/Math.Max(.001f,CombatRules.DashCooldown(R));
            battleDashCounter.Visible=(R.phase=="combat"||Pending)&&R.counterClock>0;
            bool teach=R.phase=="combat"&&R.room==1&&R.elapsed<2.8f&&R.hp>=max-.001f&&!PilotActive&&Math.Abs(R.x)<.02f&&Math.Abs(R.z-SourceArena.Z(350))<.02f&&!R.enemies.Any(e=>e.wind>0);
            status.Visible=Pending||R.phase=="exit"||teach;
            status.Text=Pending?(R.trade.Blocked?(Near(RelayPos(R.trade.relayDone),.7f)?"Восстановление связи ":"Сигнал потерян · к реле ")+(R.trade.relayDone+1)+"/"+R.trade.relays:R.trade.held>=R.trade.required?"Груз передан · устрани перехватчиков":!Near(DockPos(),1.12f)?"Вернись в зону погрузки · "+Mathf.RoundToInt(R.trade.held/R.trade.required*100)+"%":"Погрузка "+Mathf.RoundToInt(R.trade.held/R.trade.required*100)+"%"):R.phase=="exit"?"Контейнер "+(Near(CratePos(),1.18f)?"рядом":"на поле"):"Веди пальцем";
            progress.Visible=Pending;if(Pending)progress.Value=R.trade.Blocked?R.trade.relayHeld/1.2f:R.trade.held/R.trade.required;
        }
        async Task VerifySourceBattleHud(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                R.room=1;R.phase="combat";R.enemies.Clear();R.reserve.Clear();R.reserve.AddRange(new[]{"ram","mite","mite"});
                R.encounterTotal=6;R.x=0;R.z=SourceArena.Z(350);R.hp=CombatRules.MaxHp(R);R.elapsed=0;
                CombatRules.Spawn(R,"dart",-1,2);CombatRules.Spawn(R,"mite",0,2);CombatRules.Spawn(R,"mite",1,2);
                Rebuild();Switch("world");dirty=false;BuildPage();
                if(Math.Abs(ArenaWidth/ArenaHeight-360f/520)>.00001f||battleBackdrop.Texture==null)throw new Exception("Source arena fit/backdrop");
                int remaining=R.enemies.Count(e=>e.hp>0)+R.reserve.Count;
                if(remaining!=6||battleEnemyCount.Text!="6"||battleRoute.Length!=16||!battleEnemyTrack.Visible||Math.Abs(battleEnemyTrack.Value-1)>0.001f)throw new Exception("Source encounter HUD");
                R.enemies[0].hp=0;UpdateHUD();
                if(battleEnemyCount.Text!="5"||Math.Abs(battleEnemyTrack.Value-5f/6)>0.001f)throw new Exception("Source encounter progress");
                R.enemies[0].hp=R.enemies[0].maxHp;UpdateHUD();
                R.encounterTotal=0;int planned=CombatRules.PlannedEncounterTotal(R);CombatRules.AddEncounterUnits(R,2);
                if(R.encounterTotal!=planned+2)throw new Exception("Legacy encounter denominator");
                R.encounterTotal=6;UpdateHUD();
                R.hp=CombatRules.MaxHp(R)*.2f;UpdateHUD();
                if(health.FillColor!=hudDanger||Math.Abs(health.Value-.2f)>.001f)throw new Exception("Critical HUD health");
                R.hp=CombatRules.MaxHp(R);UpdateHUD();
                if(Math.Abs(battleRoute[15].GetRect().End.X-183)>.01f||Math.Abs(battleRoute[0].GetRect().End.Y-battleRoute[1].GetRect().End.Y)>.01f||
                    Math.Abs(health.Size.X-273)>.01f||Math.Abs(battleEnemyTrack.GetRect().End.X-183)>.01f)
                    throw new Exception("Source compact HUD measured geometry");
                await Capture("battle_hud_reference");
                R.dashClock=CombatRules.DashCooldown(R)*.5f;R.counterClock=.8f;UpdateHUD();WorldFeedback();
                if(!battleDashReady.Visible||Math.Abs(battleDashReady.Value-.5f)>.001f||!battleDashCounter.Visible||!dashAction.Disabled)
                    throw new Exception("Source dash cooldown indicator");
                await Capture("battle_hud_dash_cooldown");
                R.dashClock=0;R.counterClock=0;UpdateHUD();WorldFeedback();
                if(battleDashReady.Visible||battleDashCounter.Visible||dashAction.Disabled)throw new Exception("Source dash ready state");
                int room=R.room;R.room=17;UpdateHUD();
                if(sectorHud.Text!="01 / 16")throw new Exception("Cycle route");
                R.room=4;R.crate=Rules.Generate(R.seed,4);R.enemies.Clear();R.reserve.Clear();var boss=CombatRules.Spawn(R,"boss",0,2,2);
                boss.hp=boss.maxHp*.5f;boss.phase2=true;Rebuild();dirty=false;BuildPage();
                if(!battleBossTrack.Visible||battleEnemyTrack.Visible||Math.Abs(battleBossTrack.Value-.5f)>.001f||!battleBossName.Text.EndsWith(" · II"))throw new Exception("Boss HUD");
                await Capture("battle_hud_boss_reference");
                GD.Print("G1_R_SOURCE_BATTLE_HUD_OK route=16 boss=true compact=true neutral=true dash_progress=true");
            }finally{profile=snapshot;Rebuild();Switch("world");dirty=false;BuildPage();}
        }
    }
}
