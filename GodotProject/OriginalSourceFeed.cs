using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        // Original 024.part feedPreview/positionFeed/settleFeed.
        // Native preview uses original sprites and a cloned expedition;
        // it cannot write the live domain, profile or simulation RNG.
        Control sourceFeedPage;
        Label sourceFeedPrompt;
        ColorRect sourceFeedProgress;
        Vector2 feedPageOrigin,feedViewOrigin,feedBackdropOrigin,feedDown;
        float sourceFeedOffset,feedFrom,feedTo,feedDuration,feedAge;
        bool feedSettling,feedCommit,feedLocked;
        int feedPointer=-2; // -2 none, -1 mouse, >=0 native finger
        ulong feedLastWheel;
        readonly List<(float y,ulong t)> feedSamples=new();
        Expedition feedPreviewRun;
        bool SourceFeedBusy=>GodotObject.IsInstanceValid(sourceFeedPage)||feedSettling;
        const float FeedHeight=854,FeedScale=BattleUiScale;
        static float FeedThreshold()=>Math.Min(108*FeedScale,Math.Max(78*FeedScale,FeedHeight*.16f));
        bool CanSourceFeed()=>R!=null&&!Pending&&(screen=="world"&&R.phase=="exit"||screen=="reward"&&R.phase=="reward"&&R.offered.Contains(rewardChoice));
        TextureRect FeedImage(Control parent,Texture2D texture,Vector2 position,Vector2 size,float rotation=0,float alpha=1){
            // IgnoreSize must be set BEFORE attaching the texture or assigning
            // Size; otherwise TextureRect clamps to the source texture minimum.
            var n=new TextureRect{ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,StretchMode=TextureRect.StretchModeEnum.Scale,
                MouseFilter=Control.MouseFilterEnum.Ignore,Modulate=new Color(1,1,1,alpha)};
            parent.AddChild(n);n.Texture=texture;n.Position=position;n.Size=size;n.PivotOffset=size*.5f;n.Rotation=rotation;
            n.SetMeta("source_feed_size",size);
            return n;
        }
        Vector2 FeedProject(float x,float z)=>new(ArenaLeft+SourceArena.ScreenX(x)*ArenaWidth/360,ArenaTop+SourceArena.ScreenY(z)*ArenaHeight/520);
        void FeedActor(Control parent,Texture2D tex,float x,float z,float sourceSize,float angle,float opacity=1){
            float d=sourceSize*ArenaHeight/520;
            FeedImage(parent,tex,FeedProject(x,z)-new Vector2(d,d)*.5f,new Vector2(d,d),-angle,opacity);
        }
        void FeedLight(Control parent,string color,float x,float z,float radius,float opacity){
            float d=2*radius*ArenaHeight/520;
            var n=FeedImage(parent,OriginalTexture("fx_light_"+color),FeedProject(x,z)-new Vector2(d,d)*.5f,new Vector2(d,d),0,opacity);
            n.Name="SourceFeedFloorLight_"+color;n.SetMeta("source_feed_light",true);
            // Same native approximation as the world renderer; original Canvas
            // uses screen blend, not strictly additive.
            n.Material=new CanvasItemMaterial{BlendMode=CanvasItemMaterial.BlendModeEnum.Add};
        }
        Expedition PreviewNextRun(){
            if(R==null||Rules.NextRoom(R.room)<=0)return null;
            var copy=ProfileStoreGodot.Copy(profile).run;
            ExpeditionFlow.EnterBattle(copy,Rules.NextRoom(copy.room));
            return copy;
        }
        void RenderFeedScene(Control panel,Expedition copy){
            int next=copy.room;
            Fill(panel,0,0,480,FeedHeight,new Color("#18211f"));
            float fit=ArenaHeight/520;
            var terrain=GD.Load<Texture2D>("res://Assets/OriginalArt/ground_"+Rules.Biome(next)+".jpg");
            FeedImage(panel,terrain,new Vector2(ArenaLeft-80*fit,ArenaTop-180*fit),new Vector2(520*fit,880*fit));
            var tiers=EvolutionIds.Select((id,i)=>i<8?EvolutionTier(copy.Stacks(id)):copy.Stacks(id)>0?1:0).ToArray();
            string key=copy.hull+":"+string.Join("",tiers);
            var hull=tiers.Any(t=>t>0)?(Texture2D)ComposeHull(copy.hull,tiers,key).texture:OriginalTexture("actor_"+copy.hull);
            // Source preview omits salvage/merchant, moving exhaust and
            // transient effects, but artLights() and actor()'s idle glow remain.
            FeedLight(panel,"blue",copy.x-copy.facingX*.26f,copy.z-copy.facingZ*.26f,40,.35f);
            foreach(var e in copy.enemies.Take(16))FeedLight(panel,"warm",e.x,e.z,e.kind=="boss"?52:19,.19f);
            FeedActor(panel,OriginalTexture("fx_enemy_contact_shadow"),copy.x-3/50f,copy.z-(19*.25f+3)/50,57,0,.78f);
            float facing=Mathf.Atan2(copy.facingX,copy.facingZ);
            // Canvas local y=+r*.75 rotates behind the ship, radius .9r.
            var glow=FeedImage(panel,OriginalTexture("fx_hull_engine_glow"),
                FeedProject(copy.x-copy.facingX*19*.75f/50,copy.z-copy.facingZ*19*.75f/50)-new Vector2(1,1)*19*.9f*fit,
                new Vector2(1,1)*2*19*.9f*fit,0,.78f);
            glow.Name="SourceFeedHullGlow";
            FeedActor(panel,hull,copy.x,copy.z,19*2.45f,facing,.78f);
            foreach(var e in copy.enemies){
                float r=CombatRules.EnemyRadius(e);
                float size=r*(e.cryo?2.3f:e.kind=="boss"?(e.bossIndex<4?3.75f:3.45f)*BossArtScale[Math.Clamp(e.bossIndex,0,11)]:e.kind=="mite"?3.35f:e.kind=="dart"||e.kind=="ram"?2.85f:3.40f);
                var atlas=new AtlasTexture{Atlas=OriginalTexture(EnemyAtlas(e,ArmorStage(e.hp,e.maxHp))),Region=new Rect2(6*194+1,1,192,192),FilterClip=true};
                FeedActor(panel,OriginalTexture("fx_enemy_contact_shadow"),e.x-3/50f,e.z-(r*.25f+3)/50,3*r,0);
                FeedActor(panel,atlas,e.x,e.z,size,EnemyFacing(e,copy.activeTime,copy.x,copy.z,0));
            }
        }
        void BuildSourceFeed(){
            if(SourceFeedBusy||!CanSourceFeed()||R.room==16)return;
            var copy=PreviewNextRun();if(copy==null)return;
            int next=copy.room;
            feedPreviewRun=copy;
            feedPageOrigin=page.Position;feedViewOrigin=view.Position;feedBackdropOrigin=battleBackdrop.Position;
            var panel=Rect(root,"SourceIncomingSector",0,FeedHeight,480,FeedHeight);panel.ClipContents=true;panel.ZIndex=20;sourceFeedPage=panel;
            RenderFeedScene(panel,copy);
            // Source top arrival label and 2 CSS px progress track.
            var g=new Gradient{Offsets=new[]{0f,.52f,1f},Colors=new[]{new Color("#101615e8"),new Color("#10161580"),new Color("#10161500")}};
            var gt=new GradientTexture2D{Gradient=g,Width=1,Height=130,FillFrom=Vector2.Zero,FillTo=new Vector2(0,1)};
            FeedImage(panel,gt,Vector2.Zero,new Vector2(480,130));
            BoldHud(Text(panel,"Сектор "+next.ToString("00"),24,16,215,32,21,new Color("#f4f3ea")));
            var plan=CombatRules.Plan(copy.seed,next,false,copy.routeRoom==next?copy.routeVariant:-1);
            var title=Text(panel,plan.name+(plan.reserve.Length>0?" · 2 волны":""),204,16,252,32,18,new Color("#f4f3ea"));
            title.Name="SourceFeedEncounterName";title.HorizontalAlignment=HorizontalAlignment.Right;FitSalvageLine(title,18,12,252,32);
            sourceFeedPrompt=BoldHud(Text(panel,"⌃  Продолжай тянуть",24,55,432,30,22,new Color("#f0f3eb")));
            Fill(panel,24,97,432,3,new Color("#ffffff38"));
            sourceFeedProgress=new ColorRect{Position=new Vector2(24,97),Size=new Vector2(0,3),Color=new Color("#dae7c9"),MouseFilter=Control.MouseFilterEnum.Ignore};panel.AddChild(sourceFeedProgress);
        }
        void PositionSourceFeed(float offset){
            if(!GodotObject.IsInstanceValid(sourceFeedPage))BuildSourceFeed();
            if(!GodotObject.IsInstanceValid(sourceFeedPage))return;
            sourceFeedOffset=Mathf.Clamp(offset,-FeedHeight,0);
            var delta=new Vector2(0,sourceFeedOffset);
            page.Position=feedPageOrigin+delta;view.Position=feedViewOrigin+delta;battleBackdrop.Position=feedBackdropOrigin+delta;
            sourceFeedPage.Position=new Vector2(0,FeedHeight+sourceFeedOffset);
            float q=Mathf.Clamp(-sourceFeedOffset/FeedThreshold(),0,1);
            sourceFeedProgress.Size=new Vector2(432*q,3);
            sourceFeedPrompt.Text=q>=1?"⌃  Отпусти — в бой":"⌃  Продолжай тянуть";
            sourceFeedPrompt.Modulate=q>=1?new Color("#e0efc9"):Colors.White;
        }
        void CancelSourceFeed(){
            if(GodotObject.IsInstanceValid(sourceFeedPage)){
                if(GodotObject.IsInstanceValid(page))page.Position=feedPageOrigin;
                if(GodotObject.IsInstanceValid(view))view.Position=feedViewOrigin;
                if(GodotObject.IsInstanceValid(battleBackdrop))battleBackdrop.Position=feedBackdropOrigin;
                Remove(sourceFeedPage);
            }
            sourceFeedPage=null;sourceFeedPrompt=null;sourceFeedProgress=null;feedPreviewRun=null;
            sourceFeedOffset=0;feedPointer=-2;feedLocked=feedSettling=feedCommit=false;feedSamples.Clear();
        }
        void CommitSourceFeed(){
            if(!CanSourceFeed())return;
            if(screen=="reward")AcquireReward(true);else Next();
        }
        void BeginSourceFeed(){
            if(feedSettling||!CanSourceFeed())return;
            ReleasePilot();flightTarget="";
            if(R.room==16){CancelSourceFeed();CommitSourceFeed();return;}
            SettleSourceFeed(true,0);
        }
        void SettleSourceFeed(bool commit,float velocity){
            if(feedSettling)return;
            if(!CanSourceFeed()||R.room==16){CancelSourceFeed();if(commit)CommitSourceFeed();return;}
            PositionSourceFeed(sourceFeedOffset);
            if(!GodotObject.IsInstanceValid(sourceFeedPage)){CancelSourceFeed();if(commit)CommitSourceFeed();return;}
            feedSettling=true;feedCommit=commit;feedPointer=-2;feedLocked=false;feedSamples.Clear();
            feedAge=0;feedFrom=sourceFeedOffset;feedTo=commit?-FeedHeight:0;
            float cssRemain=Math.Max(0,FeedHeight+sourceFeedOffset)/FeedScale;
            feedDuration=(commit?Mathf.Clamp(cssRemain/Math.Max(2.8f,velocity*2.2f),110,225):Mathf.Clamp(125+Math.Abs(sourceFeedOffset/FeedScale)*.35f,130,230))/1000;
        }
        void AdvanceSourceFeed(float dt){
            if(!feedSettling)return;
            feedAge+=Math.Max(0,dt);
            float p=Mathf.Clamp(feedAge/Math.Max(.001f,feedDuration),0,1),ease=1-Mathf.Pow(1-p,3);
            PositionSourceFeed(Mathf.Lerp(feedFrom,feedTo,ease));
            sourceFeedPrompt.Modulate=new Color(sourceFeedPrompt.Modulate,Mathf.Clamp(1-feedAge/.12f,0,1));
            sourceFeedProgress.Modulate=new Color(1,1,1,Mathf.Clamp(1-feedAge/.12f,0,1));
            if(p>=1){bool commit=feedCommit;CancelSourceFeed();if(commit)CommitSourceFeed();}
        }
        bool FeedUiExcluded(Vector2 pos){
            if(screen=="reward")return !GodotObject.IsInstanceValid(rewardSheet)||!rewardSheet.GetGlobalRect().HasPoint(pos);
            return GodotObject.IsInstanceValid(page)&&page.GetChildren().OfType<Button>().Any(b=>b.Visible&&b.GetGlobalRect().HasPoint(pos));
        }
        bool HandleSourceFeed(InputEvent input){
            if(feedSettling)return input is InputEventMouse||input is InputEventScreenTouch||input is InputEventScreenDrag||input is InputEventKey;
            if(!CanSourceFeed()){if(feedPointer!=-2||SourceFeedBusy)CancelSourceFeed();return false;}
            if(input is InputEventKey key&&key.Pressed&&!key.Echo&&key.Keycode==Key.Up){BeginSourceFeed();return true;}
            if(input is InputEventMouseButton wheel&&wheel.Pressed&&wheel.ButtonIndex==MouseButton.WheelDown&&!wheel.CtrlPressed){
                ulong now=Time.GetTicksMsec();if(feedLastWheel==0||now-feedLastWheel>260){feedLastWheel=now;BeginSourceFeed();}return true;
            }
            int pointer=-2;Vector2 pos=Vector2.Zero;bool down=false,up=false,motion=false,cancel=false;
            if(input is InputEventScreenTouch t){pointer=t.Index;pos=t.Position;down=t.Pressed;up=!t.Pressed;cancel=t.Canceled;}
            else if(input is InputEventScreenDrag d){pointer=d.Index;pos=d.Position;motion=true;}
            else if(input is InputEventMouseButton b&&b.ButtonIndex==MouseButton.Left){if(b.Device==-1&&feedPointer>=0)return feedLocked;pointer=-1;pos=b.Position;down=b.Pressed;up=!b.Pressed;}
            else if(input is InputEventMouseMotion m){if(m.Device==-1&&feedPointer>=0)return feedLocked;pointer=-1;pos=m.Position;motion=true;}
            else return false;
            ulong time=Time.GetTicksMsec();
            if(down){
                if(feedPointer!=-2)return feedLocked;
                if(!new Rect2(Vector2.Zero,new Vector2(480,854)).HasPoint(pos)||FeedUiExcluded(pos))return false;
                feedPointer=pointer;feedDown=pos;feedSamples.Clear();feedSamples.Add((pos.Y,time));return false;
            }
            if(pointer!=feedPointer)return feedLocked;
            if(cancel){bool locked=feedLocked;CancelSourceFeed();ReleasePilot();return locked;}
            if(motion){
                var delta=pos-feedDown;
                feedSamples.Add((pos.Y,time));feedSamples.RemoveAll(s=>time-s.t>110);
                if(!feedLocked&&delta.Y<-7*FeedScale&&Math.Abs(delta.Y)>Math.Abs(delta.X)*1.25f){
                    feedLocked=true;ReleasePilot();flightTarget="";
                }
                if(feedLocked){if(R.room!=16)PositionSourceFeed(delta.Y);return true;}
            }
            if(up){
                var delta=pos-feedDown;bool locked=feedLocked;float velocity=0;
                if(feedSamples.Count>0){var first=feedSamples[0];velocity=(first.y-pos.Y)/Math.Max(16f,time-first.t)/FeedScale;}
                bool commit=locked&&-delta.Y>Math.Abs(delta.X)*1.25f&&velocity>-.28f&&(-delta.Y>=FeedThreshold()||-delta.Y>=42*FeedScale&&velocity>.48f);
                feedPointer=-2;feedLocked=false;feedSamples.Clear();
                if(locked){ReleasePilot();SettleSourceFeed(commit,velocity);return true;}
            }
            return false;
        }
        async Task VerifySourceFeed(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                profile=new Profile();Switch("home");StartRun();
                R.enemies.Clear();R.reserve.Clear();CombatRules.Clear(R);CombatRules.TakeReward(R,R.offered[0]);Switch("world");Rebuild();
                dirty=false;BuildPage();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                uint spawn=R.spawnRng,combat=R.combatRng,loot=R.lootRng;int room=R.room,value=R.cargo.Value,bank=profile.credits;
                PositionSourceFeed(-FeedThreshold()*1.25f);
                if(feedPreviewRun==null||feedPreviewRun.room!=Rules.NextRoom(room)||sourceFeedPrompt.Text!="⌃  Отпусти — в бой")throw new Exception("Feed preview");
                if(R.spawnRng!=spawn||R.combatRng!=combat||R.lootRng!=loot||R.room!=room||R.cargo.Value!=value||profile.credits!=bank)throw new Exception("Feed preview mutation");
                var predicted=feedPreviewRun.enemies.Select(e=>(e.kind,e.x,e.z)).ToArray();
                // The generated preview must use exactly the requested sizes,
                // even after layout/texture minimum-size propagation.
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                var glow=sourceFeedPage.GetNodeOrNull<TextureRect>("SourceFeedHullGlow");
                if(glow==null||glow.Texture==null||Math.Abs(glow.Modulate.A-.78f)>.001f||
                    sourceFeedPage.GetChildren().OfType<TextureRect>().Count(n=>n.HasMeta("source_feed_light"))!=1+Math.Min(16,feedPreviewRun.enemies.Count))
                    throw new Exception("Source feed lighting");
                foreach(var image in sourceFeedPage.GetChildren().OfType<TextureRect>()){
                    var expected=image.GetMeta("source_feed_size").AsVector2();
                    if(image.Size.DistanceTo(expected)>.1f)throw new Exception("Feed image size "+image.Name+": "+image.Size+" vs "+expected);
                }
                var title=sourceFeedPage.GetNode<Label>("SourceFeedEncounterName");
                if(title.AutowrapMode!=TextServer.AutowrapMode.Off||SalvageMeasure(title.GetThemeFont("font"),title.Text,title.GetThemeFontSize("font_size"))>title.Size.X+.1f)
                    throw new Exception("Feed encounter label overflow");
                await Capture("source_feed_armed");
                PositionSourceFeed(-FeedHeight);
                await Capture("source_feed_preview_full");
                if(R.room!=room||R.spawnRng!=spawn)throw new Exception("Full preview committed prematurely");
                SettleSourceFeed(false,0);AdvanceSourceFeed(.5f);
                if(SourceFeedBusy||page.Position!=Vector2.Zero||R.room!=room||R.spawnRng!=spawn)throw new Exception("Feed cancel");
                var vp=GetViewport();var start=new Vector2(240,480);var end=start-new Vector2(0,FeedThreshold()+20);
                vp.PushInput(new InputEventScreenTouch{Index=0,Position=start,Pressed=true},true);
                vp.PushInput(new InputEventScreenDrag{Index=0,Position=end},true);
                if(!SourceFeedBusy||!feedLocked||PilotActive)throw new Exception("Feed actual touch lock");
                vp.PushInput(new InputEventScreenTouch{Index=0,Position=end,Pressed=false},true);
                if(!feedSettling||!feedCommit||R.room!=room)throw new Exception("Feed actual touch release");
                AdvanceSourceFeed(.5f);
                if(SourceFeedBusy||R.room!=Rules.NextRoom(room)||R.phase!="combat"||R.enemies.Count!=predicted.Length)throw new Exception("Feed commit");
                for(int i=0;i<predicted.Length;i++){
                    var e=R.enemies[i];var p=predicted[i];if(e.kind!=p.kind||Math.Abs(e.x-p.x)>.001f||Math.Abs(e.z-p.z)>.001f)throw new Exception("Feed preview spawn mismatch");
                }
                if(profile.credits!=bank||R.cargo.Value!=value)throw new Exception("Feed changed ownership");
                dirty=false;BuildPage();await Capture("source_feed_arrived");
                R.enemies.Clear();R.reserve.Clear();CombatRules.Clear(R);Switch("reward");dirty=false;BuildPage();
                if(rewardChoice==null)SelectReward(R.offered[0]);int before=R.artifacts.Sum(a=>a.count);room=R.room;
                BeginSourceFeed();if(!SourceFeedBusy)throw new Exception("Reward feed preview");
                CancelSourceFeed();if(R.artifacts.Sum(a=>a.count)!=before||R.room!=room||R.phase!="reward")throw new Exception("Reward feed cancellation");
                BeginSourceFeed();AdvanceSourceFeed(.5f);
                if(R.artifacts.Sum(a=>a.count)!=before+1||R.room!=Rules.NextRoom(room))throw new Exception("Reward feed commit");
                GD.Print("G1_R_SOURCE_FEED_OK preview_rng=true cancel=true touch=true reward_once=true image_geometry=true source_lighting=true");
            }finally{CancelSourceFeed();profile=snapshot;Rebuild();Switch("world");dirty=false;BuildPage();}
        }
    }
}
