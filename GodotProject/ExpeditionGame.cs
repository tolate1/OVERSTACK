using System;
using System.Linq;
using System.Collections.Generic;
using Godot;

namespace Overstack {
    public partial class ExpeditionGame : Node {
        Profile profile;
        Expedition R=>profile?.run;
        bool smoke,dirty=true,captureOpeningPose;
        string screen="home",message="",selectedId,selectedHold;
        readonly HashSet<string> selection=new();
        readonly HashSet<string> newReveal=new();
        readonly Dictionary<string,CargoGrid> cargoGrids=new();
        string discardId="";
        bool cargoTurn;
        readonly Dictionary<(string,string),Rect2> cargoMotions=new();
        internal bool TakeCargoMotion(string location,string id,out Rect2 source)=>cargoMotions.Remove((location,id),out source);
        void QueueCargoMotion(string location,string id,Rect2 source)=>cargoMotions[(location,id)]=source;
        void ClearCargoInteraction(){cargoTurn=false;discardId="";cargoMotions.Clear();CancelCargoDrag();CancelCargoVisuals();}
        void ScheduleReveal(){
            var next=R.crate.hold.items.FirstOrDefault(p=>!Known("crate",p));
            revealClock=next==null?float.PositiveInfinity:CargoGrid.SearchDelay(next.rarity);
        }
        CargoGrid dragGrid;
        internal bool GridDragRotated=>GodotObject.IsInstanceValid(dragGrid)&&dragGrid.DragRotated;
        internal void BeginGridDrag(CargoGrid grid){dragGrid=grid;}
        internal bool CargoDragTurn(string location,string id)=>selectedHold==location&&selectedId==id&&cargoTurn;
        internal bool NewlyRevealed(string id)=>newReveal.Remove(id);
        internal void TapEmpty(string location,int x,int y){if(selectedId!=null&&selectedHold!=null&&CanMove(selectedHold,selectedId,location,x,y,cargoTurn))Move(selectedHold,selectedId,location,x,y,cargoTurn);}
        Node3D world,ship,crateBody,lid,merchant,deck,showroom,preview;
        SubViewport viewport; SubViewportContainer view;
        Camera3D cam; Control root,page;
        const float ArenaWidth=462, ArenaHeight=668,ArenaTop=86,ArenaLeft=9;
        Label sectorHud,clockHud,difficultyHud,buildHud;
        HudMeter HudBar(float x,float y,float width,float height){
            var bar=new HudMeter{Position=new Vector2(x,y),Size=new Vector2(width,height),MouseFilter=Control.MouseFilterEnum.Ignore};
            page.AddChild(bar);return bar;
        }
        Label status,hp,cargo;
        HudMeter health,progress;
        readonly Dictionary<string,PackedScene> models=new();
        readonly Dictionary<int,Node3D> enemies=new();
        readonly Dictionary<ProjectileState,MeshInstance3D> bullets=new();
        readonly Dictionary<string,Node3D> crateItems=new();
        readonly Dictionary<string,AudioStream> sounds=new();
        AudioStreamPlayer audio;
        float opening,revealClock,saveClock,angle,lidPose;
        // 5.08 salvage507.js: 120 ms latch, 390 ms linear slide, workspace at 620 ms.
        const float CrateLatch=.120f,CrateSlide=.390f,CrateWorkspace=.620f;
        static float OriginalLidPose(float age)=>Mathf.Clamp((age-CrateLatch)/CrateSlide,0,1);
        int viewHull,viewGun,contract;
        bool dashWas,eWas,escapeWas;
        Vector2 touchStart,touchNow;int touch=-1;
        string currentDeck="";
        static readonly string[] Biomes={"transit","thermal","bio","signal","cryo"};
        static readonly string[] Contracts={"free","courier","collector","frontier"};
        static readonly Vector2[] Spots={new(-1.872f,2.08f),new(1.872f,2.08f),new(-1.872f,-.624f),new(1.872f,-.624f),new(0,2.808f)};
        static readonly Color Ink=new("#e7ebde"),Muted=new("#a4b8aa"),Accent=new("#c1d7a4"),Gold=new("#e7c581"),PanelColor=new("#18211e"),Card=new("#29392f");
        bool Pending=>R?.trade!=null&&!R.trade.done&&!R.trade.aborted;
        static Vector3 P(float x,float z,float y=0)=>new(x,y,z);
        static void Remove(Node n){if(GodotObject.IsInstanceValid(n)){if(n is Node3D d)d.Visible=false;if(n is CanvasItem c)c.Visible=false;n.QueueFree();}}
        public override void _Ready(){
            smoke=OS.GetCmdlineUserArgs().Contains("--smoke");
            profile=smoke?new Profile():ProfileStoreGodot.Load();
            if(profile==null){screen="error";message=ProfileStoreGodot.Error;}
            // The root is layout-only: arena presses must reach _UnhandledInput.
            root=new Control{Size=new Vector2(480,854),MouseFilter=Control.MouseFilterEnum.Ignore};AddChild(root);
            view=new SubViewportContainer{Position=new Vector2(0,112),Size=new Vector2(480,545),Stretch=true,MouseFilter=Control.MouseFilterEnum.Ignore};root.AddChild(view);
            viewport=new SubViewport{Size=new Vector2I(480,545),OwnWorld3D=true,RenderTargetUpdateMode=SubViewport.UpdateMode.Always};view.AddChild(viewport);
            world=new Node3D{Name="Sector"};viewport.AddChild(world);
            cam=new Camera3D{Projection=Camera3D.ProjectionType.Orthogonal,Size=11.5f,Current=true};viewport.AddChild(cam);
            var env=new Godot.Environment{BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=new Color("#101914"),AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=new Color("#b5c5b8"),AmbientLightEnergy=.68f};
            viewport.AddChild(new WorldEnvironment{Environment=env});
            var light=new DirectionalLight3D{RotationDegrees=new Vector3(-58,-30,0),LightEnergy=1.35f,ShadowEnabled=true};viewport.AddChild(light);
            InitOriginalAudio();audio=voices[0];
            if(profile!=null){viewHull=Math.Max(0,Array.FindIndex(Rules.Hulls,h=>h.id==profile.hull));viewGun=Math.Max(0,Array.IndexOf(Rules.Weapons,profile.weapon));}
            SetCamera();BuildPage();
            if(smoke)CallDeferred(nameof(RunSmoke));
        }
        Node3D Model(string key,Node3D parent,Vector3 position,float scale){
            if(!models.TryGetValue(key,out var scene)){scene=GD.Load<PackedScene>("res://Assets/Models/"+key+".glb");models[key]=scene;}
            if(scene==null)throw new InvalidOperationException("Missing native GLB "+key);
            var n=scene.Instantiate<Node3D>();parent.AddChild(n);n.Position=position;n.Scale=Vector3.One*scale;return n;
        }
        Node3D Ship(Node3D parent,string hull,string weapon){
            var n=new Node3D();parent.AddChild(n);
            bool original=parent==world;
            if(!original)Model("hull_"+hull,n,Vector3.Zero,.23f);
            float y=hull=="tank"?.97f:hull=="striker"?.72f:hull=="vector"?.73f:hull=="frontier"?.84f:.81f;
            float z=hull=="tank"?-.10f:hull=="striker"?-.16f:hull=="vector"?-.20f:hull=="frontier"?-.48f:-.35f;
            var mount=new Node3D{Name="Mount",Position=new Vector3(0,y,z)*.23f};n.AddChild(mount);
            var gun=Model("weapon_"+weapon,mount,Vector3.Zero,.115f);gun.RotationDegrees=new Vector3(0,-90,0);
            var points=weapon=="pulse"?new[]{new Vector3(1.82f,.77f,.33f),new Vector3(1.82f,.77f,-.33f)}:weapon=="tesla"?new[]{new Vector3(2.32f,.9f,.4f),new Vector3(2.32f,.9f,-.4f)}:new[]{new Vector3(2.65f,.875f,0)};
            for(int i=0;i<points.Length;i++)gun.AddChild(new Node3D{Name="Muzzle"+i,Position=points[i]});
            if(original){gun.Visible=false;BuildOriginalHull(n,hull);}
            return n;
        }
        Vector3 CratePos()=>P(Spots[R.crate.spot].X,Spots[R.crate.spot].Y);
        Vector3 TraderPos()=>P(CratePos().X<0?1.8f:-1.8f,2.08f);
        Vector3 DockPos()=>TraderPos()+P(0,-2.22f);
        Vector3 RelayPos(int i)=>i==0?P(TraderPos().X<0?2.232f:-2.232f,1.352f):P(TraderPos().X,3.432f);
        bool Near(Vector3 p,float radius)=>CombatRules.Distance(R.x,R.z,p.X,p.Z)<=radius;
        bool Save()=>smoke||ProfileStoreGodot.Write(profile);
        bool Commit(Action change){
            var old=ProfileStoreGodot.Copy(profile);change();
            if(Save()){message="";dirty=true;return true;}
            profile=old;message=ProfileStoreGodot.Error;dirty=true;if(R!=null)Rebuild();return false;
        }
        string flightTarget="";
        void Switch(string next){if(screen=="hangar"&&next!="hangar")CancelHangarDemo();if(screen!=next){ClearCargoInteraction();tradeAbortConfirm=false;if(next=="reward"){rewardChoice=null;rewardDetails=false;}}screen=next;ReleasePilot();flightTarget="";dirty=true;if(next=="receipt")receiptAt=0;SetCamera();SyncAudioLoops();}
        void Enter(int room)=>ExpeditionFlow.EnterBattle(R,room);
        void StartRun(){
            if(R!=null)return;
            if(Commit(()=>{profile.run=new Expedition{id=Guid.NewGuid().ToString("N"),seed=smoke?12345:System.Environment.TickCount,hull=profile.hull,weapon=profile.weapon,contract=Contracts[contract],hp=Rules.Hull(profile.hull).hp};Enter(1); })){Switch("world");Rebuild();}
        }
        void Resume(){
            if(R==null)return;
            Switch(R.phase=="reward"?"reward":R.phase=="dead"||R.phase=="complete"?"debrief":R.phase=="evac"?"evac":R.phase=="supply"?"supply":"world");
            if(R.phase!="supply")Rebuild();
        }
        void Next(){
            if(R.phase!="exit"&&R.phase!="supply"||Pending)return;
            if(Commit(()=>ExpeditionFlow.Advance(R))){
                Switch(R.phase=="evac"?"evac":"world");if(R.phase!="evac")Rebuild();
            }
        }
        void Rebuild(){
            foreach(var n in world.GetChildren())Remove(n);
            ResetPresentation();ResetArrivalArt();ResetCellArt();ResetOriginalRocket();ResetLanceMount();ResetHullEvolution();ResetNativeFX();ResetBossArmor();ResetTradePresentation();ResetCryoAtmosphere();enemies.Clear();originalEnemyVisuals.Clear();bullets.Clear();crateItems.Clear();merchant=null;currentDeck="";
            if(GodotObject.IsInstanceValid(showroom))showroom.Visible=false;
            if(R==null)return;
            world.Visible=true;currentDeck=Biomes[Rules.Biome(R.room)];
            deck=OriginalGround(Rules.Biome(R.room));
            if(Rules.Biome(R.room)==4)BuildCryoAtmosphere();
            ship=Ship(world,R.hull,R.weapon);ship.Position=P(R.x,R.z);
            BuildOriginalCrate();
            lidPose=R.crate.opened?1:0;
            if(Rules.Buyer(R.room)!=null)merchant=BuildOriginalMerchant();
            SyncArt(0);
        }
        MeshInstance3D Primitive(Node3D parent,Vector3 position,Vector3 scale,Color color){
            var n=new MeshInstance3D{Mesh=new BoxMesh{Size=scale},MaterialOverride=new StandardMaterial3D{AlbedoColor=color,ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded},Position=position};parent.AddChild(n);return n;
        }
        void Line(Vector3 a,Vector3 b,Color color,float width=.035f,float seconds=.15f){
            float len=a.DistanceTo(b);if(len<.001f)return;
            var n=Primitive(world,(a+b)*.5f,new Vector3(width,width,len),color);n.LookAt(b,Vector3.Up);
            var timer=GetTree().CreateTimer(seconds);timer.Timeout+=()=>Remove(n);
        }
        void Circle(float x,float z,float radius,Color color,float seconds=.3f){
            for(int i=0;i<24;i++){float a=i*Mathf.Tau/24,b=(i+1)*Mathf.Tau/24;Line(P(x+Mathf.Cos(a)*radius,z+Mathf.Sin(a)*radius,.06f),P(x+Mathf.Cos(b)*radius,z+Mathf.Sin(b)*radius,.06f),color,.04f,seconds);}
        }
        void FX(float x,float z,float tx,float tz,string kind){
            var a=P(x,z);var b=P(tx,tz);
            if(kind=="boss-armor-hit"){RegisterBossArmorHit((int)tx,tz);return;}
            if(kind=="enemy-body-impact"){RegisterEnemyImpact((int)tx,x,z,tz>0);OriginalFeelImpact(a,P(R.x,R.z),tz>0);return;}
            if(kind=="player-hit"){OriginalFeelBurst(a,new Color("#ff8879"),7);Cue("player-hit");return;}
            if(kind=="feel-break"){
                var target=R.enemies.FirstOrDefault(o=>o.id==(int)tx);
                if(target!=null)OriginalFeelBreak(a,CombatRules.EnemyRadius(target)/ArtPixelsPerUnit,target.kind,tz);
                return;
            }
            if(kind=="feel-blast-wave"){OriginalFeelWave(a,tx,true,tz);return;}
            if(kind=="feel-repair"){OriginalFeelRepair(a);return;}
            if(kind=="feel-enemy-fire"){OriginalFeelEnemyFire(a,tx,tz);return;}
            if(kind=="feel-ram-fire"){OriginalFeelRamFire(a,tx,tz);return;}
            if(kind=="feel-phase-shift"){OriginalFeelPhaseShift(a,tx);return;}
            if(kind=="feel-dash-ready"){OriginalFeelDashReady(a);return;}
            if(kind=="feel-counter-impact"){OriginalFeelImpact(a,P(R.x,R.z),true);return;}
            if(kind.StartsWith("feel-proc-",StringComparison.Ordinal)){OriginalFeelProc(a,tx,kind.Substring(10),P(R.x,R.z));return;}
            if(kind=="hit-number"||kind=="critical-number"){OriginalHitNumber(a,tx,kind=="critical-number");return;}
            if(kind=="kill"){
                var e=R.enemies.FirstOrDefault(o=>o.hp<=0&&CombatRules.Distance(o.x,o.z,x,z)<.001f);
                bool boss=e?.kind=="boss";float r=e==null?.18f:CombatRules.EnemyRadius(e)/ArtPixelsPerUnit;
                if(e!=null)OriginalWreck(e);
                OriginalFeelBurst(a,new Color("#efad83"),boss?24:7);
                OriginalKill(a,r,boss);Cue(boss?"boss-impact":"enemy-break");return;
            }
            if(kind=="dash"){OriginalDash(a,b);OriginalFeelDash(a,b);Cue("dash-burst");return;}
            if(kind=="ram-launch"){OriginalRamLaunch(a,b);return;}
            if(kind=="reinforcement-arrival"){OriginalDeployImpact(a);return;}
            if(kind=="dart-launch"){OriginalDartLaunch(a,b);return;}
            if(kind=="enemy-repair"){OriginalTacticalTrace(a,b,kind);return;}
            if(kind=="turret-impact"){OriginalTacticalTrace(a,b,kind);return;}
            if(kind=="turret-deploy"){OriginalDeployImpact(a);return;}
            if(kind=="ambush-impact"){OriginalMortarImpact(a,tx);return;}
            if(kind=="sniper-impact"||kind=="interceptor-impact"){OriginalTacticalTrace(a,b,kind);Cue("enemy-break");return;}
            if(kind=="cell-pickup"){OriginalCellPickup(a);return;}
            if(kind=="split-release"){OriginalSplitRelease(a,tx);return;}
            if(kind=="mortar-impact"){OriginalMortarImpact(a,tx);Cue("enemy-break");return;}
            if(kind=="perfect-dodge"||kind=="counter-shot"||kind=="frontier-range"){OriginalPilotTrace(a,b,kind);return;}
            if(kind=="focus"||kind=="reflect"){OriginalFocusedTrace(a,b,kind=="reflect");return;}
            if(kind=="mine-wave"||kind=="pulse-wave"){OriginalArtifactWave(a,tx,kind=="mine-wave",tz>0);return;}
            if(kind=="blast")return; // Source blast is radial, not a beam to each victim.
            if(kind=="cryo-ring"){Cue("enemy-break");ImpactRing(x,z,tx,new Color("#b4e2eb"),tz);return;}
            if(kind=="boss-disk"||kind=="boss-ring"){Cue("boss-impact");ImpactRing(x,z,tx,Threat,kind=="boss-ring"?tz:0);return;}
            if(kind=="phase"||kind=="mine"||kind=="mortar"||kind=="heal"){
                ImpactRing(x,z,kind=="phase"?1.3f:kind=="mine"?1.12f:kind=="mortar"?.82f:.32f,new Color("#e0c47c"));
                return;
            }
            if(kind=="rocket-launch"){Cue("rail-shot");return;}
            if(kind=="rocket-impact"){OriginalRocketImpact(a,tx,tz);Cue("enemy-break");return;}
            if(kind=="thermal-impact"){OriginalThermalImpact(a);return;}
            if(kind=="medic-pulse"){OriginalMedicPulse(a,b);return;}
            if(kind=="fire-link"){OriginalFireLink(a,b);return;}
            if(kind=="service-loop"){OriginalServiceLoop(a,b);return;}
            if(kind.StartsWith("relay-",StringComparison.Ordinal)&&int.TryParse(kind.Substring(6),out int link)){OriginalRelay(a,b,link);return;}
            if(kind=="inverter"){OriginalInverter(a,b);return;}
            if(kind=="fracture"){OriginalFracture(a,tx);return;}
            if(kind=="damper-arm"||kind=="damper-absorb"){OriginalDamper(a,kind=="damper-arm");return;}
            if(kind=="lance"){OriginalLance(a,b);Cue("rail-shot");return;}
            if(kind=="lance-impact"){OriginalLanceImpact(a);return;}
            if(kind=="escort"||kind=="outpost"){OriginalAuxiliaryShot(a,b,kind=="escort");return;}
            OriginalBeam(a,b,kind);
            if(kind=="shot"||kind=="crit")OriginalFeelShot(a,b,R.hull);
            if(kind=="shot"||kind=="crit")Cue(R.hull=="tank"||kind=="crit"?"rail-shot":"pulse-shot");else if(kind=="rail")Cue("rail-shot");else if(kind=="tesla")Cue("tesla-arc");
        }
        void SyncArt(float dt){
            if(R==null||R.crate==null||!GodotObject.IsInstanceValid(ship))return;
            SyncCryoAtmosphere(dt);
            ship.Position=P(R.x,R.z);ship.Rotation=new Vector3(0,Mathf.Atan2(R.facingX,R.facingZ),0);SyncOriginalHullShadow();
            foreach(var id in enemies.Keys.Where(id=>!R.enemies.Any(e=>e.id==id)).ToArray()){Remove(enemies[id]);enemies.Remove(id);originalEnemyVisuals.Remove(id);}
            foreach(var e in R.enemies){
                if(!enemies.TryGetValue(e.id,out var n)){n=BuildOriginalEnemy(e);enemies[e.id]=n;}
                SyncOriginalEnemy(e,n);
            }
            foreach(var p in bullets.Keys.Where(p=>!R.projectiles.Contains(p)).ToArray()){Remove(bullets[p]);bullets.Remove(p);}
            foreach(var p in R.projectiles){if(!bullets.TryGetValue(p,out var n)){n=BuildOriginalProjectile(p);bullets[p]=n;}n.Position=P(p.x,p.z,.28f);n.Rotation=new Vector3(0,Mathf.Atan2(p.vx,p.vz),0);}
            SyncBossArmor();SyncWarnings();SyncArrivalArt();SyncDeployArt();SyncGadgets();SyncCellArt();SyncActorLights();SyncOriginalRocket();SyncLanceMount();
            // The same physical crate exists from sector entry, including during combat.
            crateBody.Visible=lid.Visible=R.phase=="combat"||R.phase=="reward"||R.phase=="exit";
            lidPose=R.crate.opened?(screen=="opening"?OriginalLidPose(opening):1f):0f;
            lid.Position=OriginalLidPosition(lidPose);
            foreach(var id in crateItems.Keys.Where(id=>!R.crate.hold.items.Any(p=>p.id==id)).ToArray()){Remove(crateItems[id]);crateItems.Remove(id);itemLayout.Remove(id);}
            foreach(var p in R.crate.hold.items){
                if(!crateItems.TryGetValue(p.id,out var n)){n=OriginalCrateItem(p);crateItems[p.id]=n;}
                PlaceCrateItem(p,n);
                // The physical contents are visible before identification; the inventory still gates ownership.
                n.Visible=crateBody.Visible&&R.crate.opened&&lidPose>.62f;
            }
            if(GodotObject.IsInstanceValid(merchant))merchant.Visible=R.phase=="exit"&&R.trade==null||Pending;
            SyncOriginalTrade();
        }
        void SetCamera(){
            if(cam==null)return;
            bool hangar=screen=="hangar";view.Visible=screen=="world"||screen=="opening"||hangar;
            // 5.08 dnaFit() at the native 480x854 design size: 86 top,
            // 100 bottom, 360:520 source battlefield. No lateral stretching.
            view.Position=hangar?new Vector2(0,78):new Vector2(ArenaLeft,ArenaTop);
            view.Size=hangar?new Vector2(480,410):new Vector2(ArenaWidth,ArenaHeight);
            if(hangar){cam.Size=4.5f;cam.Position=new Vector3(3.6f,4.2f,-4.8f)+P(0,1.3f,.42f);cam.LookAt(P(0,1.3f,.42f),Vector3.Up);}
            else{cam.Size=10.4f;cam.Position=new Vector3(0,16,0);cam.LookAt(Vector3.Zero,Vector3.Back);}
            // No separate close-up camera: the original crate opens in the existing arena.
        }
        void OpenCrate(){
            if(screen!="world"||R.phase!="exit"||Pending)return;
            if(!Near(CratePos(),1.18f)){flightTarget="crate";return;}
            bool first=!R.crate.opened;
            if(first&&!Commit(()=>R.crate.opened=true))return;
            selectedId=selectedHold=null;opening=0;openingHinge=false;ScheduleReveal();if(first)CargoCue("latch486");Switch(first?"opening":"cargo");
        }
        void FinishCrateOpening(){
            if(screen!="opening")return;
            opening=CrateWorkspace;CargoCue("seat486");SyncArt(0);ScheduleReveal();Switch("cargo");
        }
        void Reveal(bool all){
            var unknown=R.crate.hold.items.Where(p=>!R.crate.revealed.Contains(p.id)).ToArray();if(unknown.Length==0)return;
            var next=(all?unknown:unknown.Take(1)).Select(p=>p.id).ToArray();
            if(Commit(()=>R.crate.revealed.AddRange(next))){foreach(var id in next)newReveal.Add(id);if(!all)CargoCue("reveal-"+unknown[0].rarity);ScheduleReveal();}else revealClock=float.PositiveInfinity;
        }
        internal Hold HoldAt(string name)=>name=="crate"?R.crate.hold:R.cargo;
        internal bool Known(string name,Item p)=>name!="crate"||R.crate.revealed.Contains(p.id);
        internal bool IsSelected(string name,Item p)=>screen=="trade"?selection.Contains(p.id):selectedHold==name&&selectedId==p.id;
        internal int Price(Item p)=>screen=="trade"?Rules.Offer(p,Rules.Buyer(R.room)):p.value;
        internal void Select(string location,Item p){
            if(!Known(location,p))return;
            if(screen=="trade"){if(!selection.Add(p.id))selection.Remove(p.id);}else{if(selectedId!=p.id||selectedHold!=location){cargoTurn=false;discardId="";}selectedId=p.id;selectedHold=location;message="";}dirty=true;
        }
        internal bool CanMove(string from,string id,string to,int x,int y,bool rotate){
            if(Pending||(screen!="cargo"&&screen!="cargoOnly")||screen=="cargoOnly"&&(from!="cargo"||to!="cargo"))return false;
            if((from!="crate"&&from!="cargo")||(to!="crate"&&to!="cargo"))return false;
            var p=HoldAt(from).items.Find(i=>i.id==id);if(p==null||!Known(from,p)||from!=to&&HoldAt(to).items.Any(i=>i.id==id))return false;
            var copy=p.Copy();if(rotate)(copy.w,copy.h)=(copy.h,copy.w);copy.x=x;copy.y=y;return HoldAt(to).Fits(copy);
        }
        internal void Move(string from,string id,string to,int x=-1,int y=-1,bool rotate=false,Rect2? visualSource=null){
            if(Pending||(screen!="cargo"&&screen!="cargoOnly")||screen=="cargoOnly"&&(from!="cargo"||to!="cargo"))return;
            if((from!="crate"&&from!="cargo")||(to!="crate"&&to!="cargo"))return;
            var p=HoldAt(from).items.Find(i=>i.id==id);if(p==null||!Known(from,p))return;
            Rect2? source=visualSource??(GodotObject.IsInstanceValid(dragGrid)?dragGrid.DragRect:(Rect2?)null);
            if(!source.HasValue&&cargoGrids.TryGetValue(from,out var grid)&&GodotObject.IsInstanceValid(grid))source=grid.TileRect(id);
            var proposed=p.Copy();if(rotate)(proposed.w,proposed.h)=(proposed.h,proposed.w);
            bool fits=x<0||y<0?HoldAt(to).Place(proposed,true)!=null:CanMove(from,id,to,x,y,rotate);
            if(!fits||from!=to&&HoldAt(to).items.Any(i=>i.id==id)){
                message="Нет свободного места.";CargoCue("blocked");dirty=true;
                if(source.HasValue)QueueCargoMotion(from,id,source.Value);return;
            }
            bool ok=false;
            bool saved=Commit(()=>{ok=Hold.Transfer(HoldAt(from),HoldAt(to),id,x,y,rotate);if(ok&&to=="crate"&&!R.crate.revealed.Contains(id))R.crate.revealed.Add(id);});
            if(saved&&ok){selectedId=id;selectedHold=to;cargoTurn=false;discardId="";
                if(source.HasValue)QueueCargoMotion(to,id,source.Value);
                CargoCue("place");
            }else{
                // Preserve the actual save failure, rather than relabel it as a full hold.
                if(saved)message="Нет свободного места.";
                if(source.HasValue)QueueCargoMotion(from,id,source.Value);
                dirty=true;
            }
        }
        void All(){
            if(screen!="cargo"||Pending)return;
            var moved=new System.Collections.Generic.List<string>();
            var origins=new Dictionary<string,Rect2>();
            if(cargoGrids.TryGetValue("crate",out var grid))foreach(var p in R.crate.hold.items){var rect=grid.TileRect(p.id);if(rect.HasValue)origins[p.id]=rect.Value;}
            if(Commit(()=>{foreach(var p in R.crate.hold.items.Where(p=>Known("crate",p)).OrderByDescending(p=>p.value/(float)(p.w*p.h)).ToArray())if(Hold.Transfer(R.crate.hold,R.cargo,p.id))moved.Add(p.id);})){
                if(moved.Count>0){selectedId=selectedHold=null;ClearCargoInteraction();
                    foreach(var id in moved)if(origins.TryGetValue(id,out var rect))QueueCargoMotion("cargo",id,rect);
                    Cue("loot-place");
                }else message="В грузовом отсеке нет места.";
            }
        }
        void RotateSelected(){
            if(CargoTouchActive){RotateCargoTouch();return;}
            if(GetViewport().GuiIsDragging()&&GodotObject.IsInstanceValid(dragGrid)){dragGrid.RotateGhost();return;}
            if(selectedHold==null||selectedId==null)return;
            var p=HoldAt(selectedHold).items.Find(q=>q.id==selectedId);if(p==null||p.w==p.h)return;
            if(CanMove(selectedHold,p.id,selectedHold,p.x,p.y,true))Move(selectedHold,p.id,selectedHold,p.x,p.y,true);
            else{cargoTurn=!cargoTurn;message=cargoTurn?"Поворот выбран для следующего переноса.":"";dirty=true;}
        }
        void DiscardSelected(){
            if(screen!="cargoOnly"||Pending||selectedHold!="cargo"||selectedId==null)return;
            var p=R.cargo.items.Find(q=>q.id==selectedId);if(p==null)return;
            if(discardId!=p.id){discardId=p.id;message="Выбросить "+p.name+" за "+p.value+" кр.? Нажми ещё раз.";dirty=true;return;}
            if(Commit(()=>R.cargo.items.Remove(p))){selectedId=selectedHold=null;ClearCargoInteraction();CargoCue("discard");}
        }
        void OpenTrade(){
            if(screen!="world"||R.phase!="exit"||Pending||R.trade!=null||Rules.Buyer(R.room)==null)return;
            if(!Near(TraderPos(),1.5f)){flightTarget="merchant";return;}
            selection.Clear();Switch("trade");
        }
        bool tradeAbortConfirm;
        // Exact 4.68 threat coefficients used by the 5.08 buyer route.
        static void FreezeTradeThreat(Expedition r,Trade t){
            int sector=Math.Clamp((r.room-1)/4,0,3);
            int N(string id)=>r.Stacks(id);
            float reference=Math.Max(.1f,Rules.Hull("scout").damage*Rules.Hull("scout").rate);
            float offense=CombatRules.Damage(r)*Rules.Hull(r.hull).rate*(1+.10f*N("focus")+.08f*N("surge")+.06f*N("lance")+.05f*N("rocket")+.05f*N("storm")+.04f*N("needle"));
            float defense=1+.07f*N("shell")+.05f*N("damper")+.04f*N("reflect")+.04f*N("medic")+.035f*N("patch");
            float power=Mathf.Clamp(Mathf.Sqrt(Math.Max(.35f,offense/reference)*defense),.78f,1.55f);
            t.hpScale=Mathf.Clamp(.86f+.10f*sector+.22f*(power-1),.78f,1.38f);
            t.damageScale=Mathf.Clamp(.90f+.08f*sector+.18f*(power-1),.82f,1.30f);
        }
        void SpawnTradeGuard(Trade t,string kind,float x,float z){
            var guard=CombatRules.Spawn(R,kind,x,z);
            guard.hp*=t.hpScale;guard.maxHp=guard.hp;guard.damageScale=t.damageScale;guard.attack=Math.Max(guard.attack,1.2f);
        }
        void StartTrade(){
            var t=Rules.Quote(R,selection);if(t==null)return;
            FreezeTradeThreat(R,t);tradeAbortConfirm=false;
            if(Commit(()=>{R.trade=t;R.enemies.Clear();R.projectiles.Clear();R.mines.Clear();R.cells.Clear();R.outpost=null;R.rocket=null;R.fireLinkId=0;R.fireLinkRoom=0;R.fireLinkUntil=0;R.reserve.Clear();R.arrivals.Clear();R.encounter="trade466";R.roomTime=0;
                if(t.relays>0){
                    SpawnTradeGuard(t,t.buyer=="runner"?"ram":"dart",0,3.744f);
                    if(t.buyer=="runner")SpawnTradeGuard(t,"mortar",2.304f,3.64f);
                }
            })){Switch("world");SyncArt(0);}
        }
        void AdvanceTrade(float dt){
            var t=R.trade;if(!Pending)return;
            if(t.Blocked){
                if(Near(RelayPos(t.relayDone),.7f)){
                    float next=Math.Min(1.2f,t.relayHeld+dt);
                    if(next>=1.2f){if(Commit(()=>{t.relayDone++;t.relayHeld=0;}))Cue("ui-confirm");}
                    else t.relayHeld=next;
                }
                return;
            }
            if(Near(DockPos(),1.12f)&&t.held<t.required){
                float old=t.held,next=Math.Min(t.required,t.held+dt),trigger=t.required*.4f;
                if(t.relays>0&&!t.wave&&next>=trigger){
                    if(Commit(()=>{t.held=trigger;t.wave=true;
                        SpawnTradeGuard(t,"dart",DockPos().X<0?-3f:3f,3.848f);
                        if(t.buyer=="runner")SpawnTradeGuard(t,"sniper",0,4.16f);
                    }))Cue("boss-impact");return;
                }
                if(next>=t.required||Mathf.FloorToInt(old)!=Mathf.FloorToInt(next)){
                    if(!Commit(()=>t.held=next))return;
                    if(next>=t.required)Cue("ui-confirm");
                }else t.held=next;
                var before=HandlingPose(old,t.required,t.lines.Count);var after=HandlingPose(next,t.required,t.lines.Count);
                if(!after.complete&&before.index==after.index&&before.phase!="seat"&&after.phase=="seat")Cue("loot-place");
            }
            if(t.held>=t.required&&t.relayDone>=t.relays&&R.enemies.Count==0){
                bool ok=false;if(Commit(()=>{ok=Rules.Settle(profile);if(ok){R.projectiles.Clear();R.mines.Clear();R.cells.Clear();R.outpost=null;R.rocket=null;R.fireLinkId=0;R.fireLinkRoom=0;R.fireLinkUntil=0;}})&&ok){Cue("sale-transfer");Switch("receipt");}else{message="Расчёт приостановлен.";Switch("settleError");}
            }
        }
        void Abort(){
            if(!Pending||profile.receipts.Any(p=>p.id==R.trade.id))return;
            if(!tradeAbortConfirm){tradeAbortConfirm=true;dirty=true;return;}
            if(Commit(()=>{R.trade.done=R.trade.aborted=true;R.enemies.Clear();R.projectiles.Clear();R.mines.Clear();R.cells.Clear();R.outpost=null;R.rocket=null;R.fireLinkId=0;R.fireLinkRoom=0;R.fireLinkUntil=0;})){tradeAbortConfirm=false;Switch("world");}
        }
        void Hangar(){
            CancelHangarDemo();
            world.Visible=false;if(GodotObject.IsInstanceValid(showroom))Remove(showroom);
            showroom=new Node3D();viewport.AddChild(showroom);Model("hangar",showroom,Vector3.Zero,1);
            preview=Ship(showroom,Rules.Hulls[viewHull].id,Rules.Weapons[viewGun]);preview.Position=P(0,1.3f,.25f);preview.Scale=Vector3.One*2.7f;preview.Rotation=new Vector3(0,angle,0);Switch("hangar");
        }
        public override void _Input(InputEvent e){
            if(HandleCargoTouch(e)){GetViewport().SetInputAsHandled();return;}
            if(screen=="cargo"||screen=="cargoOnly"){
                if(e is InputEventMouseButton cargoMouse&&cargoMouse.ButtonIndex==MouseButton.Left){
                    if(cargoMouse.Pressed)CancelCargoVisuals();
                    else if(GodotObject.IsInstanceValid(dragGrid))dragGrid.RememberRelease(cargoMouse.Position);
                }
                if(e is InputEventKey cargoKey&&cargoKey.Pressed&&!cargoKey.Echo)CancelCargoVisuals();
            }
            if((screen=="cargo"||screen=="cargoOnly")&&e is InputEventKey key&&key.Pressed&&!key.Echo){
                if(key.Keycode==Key.R){RotateSelected();GetViewport().SetInputAsHandled();return;}
                if(key.Keycode==Key.Escape){CancelCargoOrClose();GetViewport().SetInputAsHandled();return;}
            }
            if(e is InputEventMouseButton click&&click.Pressed||e is InputEventScreenTouch finger&&finger.Pressed||e is InputEventKey k&&k.Pressed)UnlockOriginalAudio();
            // Releases are global: dragging outside the arena or over a UI button
            // must not leave the ship flying. Only the owning finger may release it.
            if(e is InputEventMouseButton release&&release.ButtonIndex==MouseButton.Left&&!release.Pressed)mousePilot=false;
            if(e is InputEventScreenTouch t&&!t.Pressed&&t.Index==touch)touch=-1;
            if(screen!="world")return;
            if(e is InputEventScreenDrag d&&d.Index==touch)touchNow=d.Position;
            if(e is InputEventMouseMotion m&&mousePilot)touchNow=m.Position;
        }
        bool mousePilot;
        bool PilotActive=>touch>=0||mousePilot;
        void ReleasePilot(){touch=-1;mousePilot=false;touchStart=touchNow=Vector2.Zero;engineMoving=false;}
        Vector2 PilotMotion()=>PilotActive?(ScreenMove(touchNow.X-touchStart.X,touchStart.Y-touchNow.Y)/(40*ArenaWidth/360)).LimitLength():Vector2.Zero;
        public override void _UnhandledInput(InputEvent e){
            if(screen!="world"||R==null||!GodotObject.IsInstanceValid(view)||!view.Visible)return;
            // Events are in the root viewport coordinate system (including stretch).
            var arena=view.GetGlobalRect();
            if(e is InputEventScreenTouch finger&&finger.Pressed&&touch<0&&arena.HasPoint(finger.Position)){
                touch=finger.Index;mousePilot=false;touchStart=touchNow=finger.Position;
                GetViewport().SetInputAsHandled();
            }else if(e is InputEventMouseButton click&&click.Pressed&&click.ButtonIndex==MouseButton.Left&&!PilotActive&&arena.HasPoint(click.Position)){
                mousePilot=true;touchStart=touchNow=click.Position;
                GetViewport().SetInputAsHandled();
            }
        }
        public override void _Notification(int what){
            if(what==NotificationApplicationFocusOut){ReleasePilot();flightTarget="";CancelHangarDemo();CancelCargoDrag();CancelCargoVisuals();}
        }
        // Native viewport event dispatch, not direct calls to _Input/_UnhandledInput.
        // This verifies desktop and synthetic touch routing, not physical hardware.
        void VerifyPilotInput(){
            var vp=GetViewport();
            var center=view.GetGlobalRect().GetCenter();
            var outside=new Vector2(2,2);
            void Mouse(Vector2 at,bool pressed)=>vp.PushInput(new InputEventMouseButton{Position=at,GlobalPosition=at,ButtonIndex=MouseButton.Left,Pressed=pressed},true);
            void Motion(Vector2 at)=>vp.PushInput(new InputEventMouseMotion{Position=at,GlobalPosition=at,ButtonMask=MouseButtonMask.Left},true);
            void Finger(int index,Vector2 at,bool pressed)=>vp.PushInput(new InputEventScreenTouch{Index=index,Position=at,Pressed=pressed},true);
            void Drag(int index,Vector2 at)=>vp.PushInput(new InputEventScreenDrag{Index=index,Position=at},true);
            void Check(bool ok,string reason){if(!ok)throw new Exception("Native pilot: "+reason);}
            ReleasePilot();
            Mouse(outside,true);Check(!PilotActive,"outside press");Mouse(outside,false);
            Mouse(center,true);Check(mousePilot&&touch<0,"mouse arena press");
            Motion(center+new Vector2(90,0));Check(PilotMotion().X<-.99f,"right motion");
            Mouse(outside,false);Check(!PilotActive&&PilotMotion()==Vector2.Zero,"outside release");
            Finger(0,center,true);Check(touch==0&&!mousePilot,"touch arena press");
            Drag(0,center-new Vector2(0,90));Check(PilotMotion().Y>.99f,"up drag");
            Finger(1,center,true);Drag(1,center+new Vector2(90,0));
            Check(touch==0&&PilotMotion().Y>.99f,"second finger cannot steal");
            Finger(1,center,false);Check(touch==0,"second finger release");
            Finger(0,outside,false);Check(!PilotActive&&PilotMotion()==Vector2.Zero,"owner release outside");
            Mouse(center,true);Check(mousePilot,"second mouse press");
            Switch("pause");Check(!PilotActive&&PilotMotion()==Vector2.Zero,"screen transition release");
            Mouse(outside,false);Switch("world");dirty=false;BuildPage();
            Mouse(center,true);Check(mousePilot,"return to arena");
            _Notification(checked((int)NotificationApplicationFocusOut));
            Check(!PilotActive&&!engineMoving&&flightTarget=="","focus loss reset");
            Mouse(outside,false);
            // Real GUI dispatch: pause button must never acquire flight input.
            var pause=new Vector2(449,31);
            Mouse(pause,true);Check(!PilotActive,"HUD must not capture pilot");
            Mouse(pause,false);Check(screen=="pause","HUD pause button");
            Switch("world");dirty=false;BuildPage();
            GD.Print("G1_R_POINTER_ROUTING_OK mouse touch ownership release focus hud");
        }
        void CancelCargoOrClose(){
            if(CargoTouchActive||GetViewport().GuiIsDragging())CancelCargoDrag();
            else if(discardId!=""){discardId="";message="";dirty=true;}
            else Switch(screen=="cargo"?"world":"pause");
        }
        // Top-down camera projects -X to screen right and +Z to screen up.
        static Vector2 ScreenMove(float right,float up)=>new(-right,up);
        public override void _PhysicsProcess(double delta){
            if(smoke||R==null||screen!="world")return;
            float dt=Math.Min((float)delta,.05f);
            Vector2 move=ScreenMove((Input.IsPhysicalKeyPressed(Key.D)||Input.IsPhysicalKeyPressed(Key.Right)?1:0)-(Input.IsPhysicalKeyPressed(Key.A)||Input.IsPhysicalKeyPressed(Key.Left)?1:0),(Input.IsPhysicalKeyPressed(Key.W)||Input.IsPhysicalKeyPressed(Key.Up)?1:0)-(Input.IsPhysicalKeyPressed(Key.S)||Input.IsPhysicalKeyPressed(Key.Down)?1:0));
            if(PilotActive)move=PilotMotion();
            move=move.LimitLength();
            if(move.LengthSquared()>.0144f)flightTarget="";
            else if(flightTarget!=""&&R.phase=="exit"&&!Pending){
                bool toMerchant=flightTarget=="merchant";
                var target=toMerchant?TraderPos():CratePos();
                if(Near(target,toMerchant?1.4f:1.08f)){flightTarget="";engineMoving=false;Save();return;}
                else move=new Vector2(target.X-R.x,target.Z-R.z).Normalized();
            }
            engineMoving=move.LengthSquared()>.01f;
            if(engineMoving){var facing=move.Normalized();R.facingX=facing.X;R.facingZ=facing.Y;}
            float dashBefore=R.dashClock;
            R.dashClock=Math.Max(0,R.dashClock-dt);
            if(R.phase=="combat"&&dashBefore>0&&R.dashClock<=0)OriginalFeelDashReady(P(R.x,R.z));
            bool dash=Input.IsPhysicalKeyPressed(Key.Space);if(dash&&!dashWas)Dash();dashWas=dash;
            if(R.phase!="combat"&&!Pending)ExpeditionFlow.Move(R,move.X,move.Y,dt);
            if(R.phase=="combat"||Pending){
                CombatSimulation.Tick(R,dt,FX,()=>{
                    var previous=P(R.x,R.z);
                    ExpeditionFlow.Move(R,move.X,move.Y,dt);
                    if(R.phase=="combat")SyncFeelThrust(dt,previous);
                });
                if(R.hp<=0){if(Commit(()=>FinishExpedition(false)))Switch("debrief");}
                else if(R.phase=="combat"&&R.enemies.Count==0&&R.reserve.Count==0){if(Commit(()=>CombatRules.Clear(R)))Switch("reward");}
                else if(Pending)AdvanceTrade(dt);
            }
            bool interact=Input.IsPhysicalKeyPressed(Key.E);if(interact&&!eWas&&R.phase=="exit"&&!Pending){if(Rules.Buyer(R.room)!=null&&R.trade==null&&Near(TraderPos(),1.5f))OpenTrade();else OpenCrate();}eWas=interact;
            bool esc=Input.IsPhysicalKeyPressed(Key.Escape);if(esc&&!escapeWas&&screen=="world")Switch("pause");escapeWas=esc;
            SyncArt(dt);saveClock+=dt;if(saveClock>=3){saveClock=0;Save();}
        }
        void Dash(){if(screen=="world"&&(R.phase=="combat"||Pending))CombatSimulation.Dash(R,FX);}
        public override void _Process(double delta){
            if(screen=="world"||screen=="reward"){AdvanceNativeFX(Math.Min((float)delta,.1f));if(R!=null)SyncBossArmor();}
            if(screen=="opening"&&!captureOpeningPose){opening+=(float)delta;if(!openingHinge&&opening>=CrateLatch){openingHinge=true;CargoCue("hinge486");}SyncArt((float)delta);if(opening>=CrateWorkspace)FinishCrateOpening();}
            if(screen=="cargo"&&!CargoTouchActive&&!GetViewport().GuiIsDragging()&&!smoke){revealClock-=(float)delta;if(revealClock<=0)Reveal(false);SyncArt((float)delta);}
            if(screen=="hangar"&&GodotObject.IsInstanceValid(preview))AdvanceHangar((float)delta);
            if(!GetViewport().GuiIsDragging())dragGrid=null;
            if(dirty&&!CargoTouchActive&&!GetViewport().GuiIsDragging()){dirty=false;BuildPage();}
            if(screen=="world"&&status!=null){UpdateHUD();WorldFeedback();}
            if(screen=="receipt"&&GodotObject.IsInstanceValid(receiptTotal)){receiptAt+=(float)delta;float t=Mathf.Clamp(receiptAt/.65f,0,1);receiptTotal.Text="+"+Mathf.RoundToInt((R.trade.amount+R.trade.bonus)*Mathf.SmoothStep(0,1,t))+" кр.";}
        }
        Control Rect(Control parent,string name,float x,float y,float w,float h){var n=new Control{Name=name,Position=new Vector2(x,y),Size=new Vector2(w,h),MouseFilter=Control.MouseFilterEnum.Ignore};parent.AddChild(n);return n;}
        void Fill(Control p,float x,float y,float w,float h,Color color){p.AddChild(new ColorRect{Position=new Vector2(x,y),Size=new Vector2(w,h),Color=color,MouseFilter=Control.MouseFilterEnum.Ignore});}
        Label Text(Control p,string s,float x,float y,float w,float h,int size=18,Color? color=null){
            var l=new Label{Text=s,Position=new Vector2(x,y),Size=new Vector2(w,h),MouseFilter=Control.MouseFilterEnum.Ignore,VerticalAlignment=VerticalAlignment.Center,AutowrapMode=TextServer.AutowrapMode.WordSmart};l.AddThemeFontSizeOverride("font_size",size);l.AddThemeColorOverride("font_color",color??Ink);p.AddChild(l);return l;
        }
        Button Btn(Control p,string s,float x,float y,float w,float h,Action action,bool primary=false,bool enabled=true){
            var b=new Button{Text=s,Position=new Vector2(x,y),Size=new Vector2(w,h),Disabled=!enabled,FocusMode=Control.FocusModeEnum.None};
            b.AddThemeFontSizeOverride("font_size",18);b.AddThemeColorOverride("font_color",primary?PanelColor:Ink);
            foreach(var key in new[]{"normal","hover","pressed","disabled"}){var style=new StyleBoxFlat{BgColor=key=="disabled"?new Color("#3d4941"):primary?Accent:Card};style.SetCornerRadiusAll(5);b.AddThemeStyleboxOverride(key,style);}
            b.Pressed+=()=>{action();dirty=true;};p.AddChild(b);return b;
        }
        void Header(string title,string sub,Action back=null){
            Fill(page,0,0,480,854,PanelColor);if(back!=null)Btn(page,"‹",16,14,54,54,back);
            float x=back==null?20:84;Text(page,title,x,12,460-x,38,25);Text(page,sub,x,50,460-x,23,14,Muted);Fill(page,18,83,444,1,Card);
        }
        void Grid(string location,float y,float cell,bool trade=false){
            var hold=HoldAt(location);var n=new CargoGrid{Game=this,Location=location,Cell=cell,Trade=trade,Position=new Vector2((480-hold.width*cell)/2,y),Size=new Vector2(hold.width*cell,hold.height*cell)};page.AddChild(n);cargoGrids[location]=n;
        }
        void TradeSummaryRow(string label,string amount,float y,bool total=false){
            Text(page,label,28,y,278,total?34:25,total?19:15,total?Ink:Muted);
            var right=Text(page,amount,300,y,148,total?34:25,total?23:16,total?Gold:Ink);
            right.HorizontalAlignment=HorizontalAlignment.Right;
        }
        void MerchantCard(float x,float y,float width,float height){
            var art=new TextureRect{Position=new Vector2(x,y),Size=new Vector2(width,height),Texture=OriginalTexture("merchant_iso"),ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,MouseFilter=Control.MouseFilterEnum.Ignore};page.AddChild(art);
        }
        void BuildPage(){
            CancelCargoVisuals();
            if(GodotObject.IsInstanceValid(page))Remove(page);
            cargoGrids.Clear();page=Rect(root,"Screen",0,0,480,854);status=hp=cargo=null;crateAction=traderAction=dashAction=null;crateMarker=traderMarker=objectiveMarker=receiptTotal=null;
            switch(screen){
                case "error":Header("Ошибка сохранения",message);break;
                case "home":RenderOriginalHome();break;
                case "contracts":RenderContracts();break;
                case "records":RenderRecords();break;
                case "restart":RenderRestart();break;
                case "settings":RenderOriginalSettings();break;
                case "help":RenderHelp();break;
                case "opening":case "world":{
                    // Source 5.08 HUD hierarchy: sector/time above the arena;
                    // hull status and dash below, world actions near the lower edge.
                    Fill(page,0,0,480,86,new Color("#141a1a"));
                    sectorHud=Text(page,"",20,5,170,32,25,Colors.White);
                    cargo=Text(page,"",20,42,255,24,14,new Color("#c8d8d5"));
                    clockHud=Text(page,"",290,4,126,35,26,Colors.White);
                    clockHud.HorizontalAlignment=HorizontalAlignment.Right;
                    difficultyHud=Text(page,"",290,39,126,22,14,new Color("#c8d8d5"));difficultyHud.HorizontalAlignment=HorizontalAlignment.Right;
                    Btn(page,"Ⅱ",428,8,42,46,()=>{Save();Switch("pause");},false,screen=="world");
                    Fill(page,0,754,480,100,new Color("#141a1a"));
                    hp=Text(page,"",18,759,300,33,25,Colors.White);
                    health=HudBar(18,798,303,5);
                    buildHud=Text(page,"",18,808,303,35,15,new Color("#c5d0c3"));
                    status=Text(page,"",16,65,448,21,13,new Color("#c5d0c3"));status.HorizontalAlignment=HorizontalAlignment.Center;
                    progress=HudBar(24,612,432,5);
                    if(screen=="opening"){
                        Btn(page,"Пропустить",252,663,212,48,FinishCrateOpening,true);
                    }else if(R.phase=="exit"&&!Pending){
                        crateAction=Btn(page,"Контейнер",16,620,218,43,OpenCrate,false);
                        if(Rules.Buyer(R.room)!=null&&R.trade==null)traderAction=Btn(page,"Торговля",246,620,218,43,OpenTrade,false);
                        Btn(page,R.room==16?"К эвакуации":"↑ Следующий бой",16,669,448,48,Next,true);
                        if(CombatRules.CanTrial(R))Btn(page,"Испытание +12 с",16,722,218,29,()=>Switch("trial"));
                        if(Rules.ShopRoom(R.room+1)&&R.room!=16)Btn(page,"Снабжение",246,722,218,29,VisitSupply);
                        else if(CombatRules.CanReroute(R))Btn(page,"Другой маршрут +4 с",246,722,218,29,()=>{if(Commit(()=>CombatRules.Reroute(R)))Cue("ui-confirm");});
                    }
                    dashAction=Btn(page,"Рывок",340,770,124,70,Dash,false,screen=="world"&&(R.phase=="combat"||Pending));
                    crateMarker=WorldMarker("СИГНАЛ ГРУЗА");traderMarker=WorldMarker("ТОРГОВЕЦ");objectiveMarker=WorldMarker("ПОГРУЗКА");
                    UpdateHUD();WorldFeedback();break;
                }
                case "cargo":case "cargoOnly":{
                    bool both=screen=="cargo";Header(both?"Контейнер":"Грузовой отсек","Груз "+R.cargo.Value+" кр.",()=>Switch(both?"world":"pause"));
                    // Actual hold dimensions: never overlap a 4-row crate.
                    float y=92,cell=48;
                    if(both){
                        int hidden=R.crate.hold.items.Count(p=>!Known("crate",p));
                        Fill(page,16,y,448,40,new Color("#202e27"));
                        Text(page,hidden>0?"Поиск · осталось "+hidden:"Поиск завершён · "+R.crate.hold.items.Count+" шт.",26,y,276,40,15,Muted);
                        Btn(page,"Раскрыть всё",316,y+3,144,34,()=>Reveal(true),false,hidden>0);
                        y+=45;Text(page,"КОНТЕЙНЕР",20,y,220,23,14,Muted);
                        Text(page,R.crate.hold.Cells+" / "+(R.crate.hold.width*R.crate.hold.height),360,y,100,23,14,Muted);
                        y+=26;Grid("crate",y,cell);y+=R.crate.hold.height*cell+9;
                    }
                    Text(page,"ГРУЗОВОЙ ОТСЕК",20,y,290,25,14,Muted);
                    Text(page,R.cargo.Cells+" / 30",360,y,100,25,14,Muted);
                    y+=28;Grid("cargo",y,cell);y+=R.cargo.height*cell+10;
                    var item=selectedHold==null?null:HoldAt(selectedHold).items.Find(p=>p.id==selectedId);
                    Fill(page,16,y,448,50,new Color("#202f26"));
                    Text(page,item==null?"Выбери или перетащи предмет":item.name,26,y+1,428,24,17,Ink);
                    Text(page,item==null?"Перенос между ячейками · R — поворот":item.w+"×"+item.h+" · "+item.value+" кр. · "+new[]{"I","II","III","IV"}[item.rarity],26,y+24,428,24,13,Muted);
                    Text(page,message,20,692,440,23,13,new Color("#e1bd9f"));
                    Btn(page,cargoTurn?"Поворот выбран":"Повернуть",16,720,140,52,RotateSelected,false,item!=null&&item.w!=item.h);
                    if(both){
                        Btn(page,"Перенести",170,720,140,52,()=>{if(item!=null)Move(selectedHold,item.id,selectedHold=="crate"?"cargo":"crate",-1,-1,cargoTurn);},false,item!=null);
                        Btn(page,"Взять всё",324,720,140,52,All,true,R.crate.hold.items.Any(p=>Known("crate",p)));
                    }else Btn(page,discardId!=""?"Подтвердить удаление":"Выбросить",170,720,294,52,DiscardSelected,false,item!=null);
                    Btn(page,"Закрыть отсек",16,786,448,52,()=>Switch(both?"world":"pause"));
                    break;}
                case "reward":RenderReward();break;
                case "supply":RenderSupply();break;
                case "trade":{
                    var buyer=Rules.Buyer(R.room);
                    Header(buyer.name,"ТОРГОВАЯ ТОЧКА "+R.room,()=>Switch("world"));
                    Fill(page,16,92,448,110,new Color("#26382e"));MerchantCard(22,95,118,104);
                    string risk=buyer.id=="broker"?"Безопасно":buyer.id=="runner"?"Пиратский рейд":"Перехват";
                    string desc=buyer.id=="broker"?"Защищённая стыковка. Без охраны.":buyer.id=="industry"?"Доплата 20% за технические детали. Восстанови канал связи.":buyer.id=="collector"?"Доплата 25% за редкие предметы. Защити передачу и восстанови связь.":"Доплата 35% за груз. Два реле и атака пиратов.";
                    Text(page,risk,150,99,298,30,19,Gold);Text(page,desc,150,130,298,64,15,Muted);
                    Text(page,"Выбери груз",20,209,196,38,16);
                    Btn(page,"Всё",230,209,84,38,()=>{foreach(var p in R.cargo.items)selection.Add(p.id);});Btn(page,"Снять выбор",320,209,144,38,()=>selection.Clear());
                    Grid("cargo",255,48,true);
                    var quote=Rules.Quote(R,selection);int baseValue=quote?.lines.Sum(l=>l.baseValue)??0,payout=quote?.amount??0,bonus=quote?.bonus??0;
                    Text(page,selection.Count+" шт. к продаже · "+(R.cargo.items.Count-selection.Count)+" шт. останется ("+(R.cargo.Value-baseValue)+" кр.)",20,502,440,30,14,Muted);
                    Fill(page,16,538,448,196,new Color("#202e26"));
                    TradeSummaryRow("Базовая цена",baseValue.ToString(),545);TradeSummaryRow("Доплата покупателя","+"+(payout-baseValue),574);TradeSummaryRow("Премия контракта","+"+bonus,603);
                    Fill(page,28,633,424,1,new Color("#51675a"));TradeSummaryRow("К получению",(payout+bonus)+" кр.",640,true);
                    Text(page,"Погрузка "+(quote?.required??buyer.time).ToString("0.0")+" с"+(buyer.relays>0?" · "+buyer.relays+" реле связи":"")+". Несданный груз при гибели потерян.",28,680,424,48,13,Muted);
                    Btn(page,"Начать передачу",16,786,448,52,StartTrade,true,quote!=null);
                    break;}
                case "receipt":{
                    Header("Груз принят","ПЕРЕДАЧА ЗАВЕРШЕНА");
                    Fill(page,16,94,448,130,new Color("#26382e"));MerchantCard(22,98,136,122);
                    Text(page,"КРЕДИТЫ СОХРАНЕНЫ",170,108,278,27,13,Muted);
                    receiptTotal=Text(page,"+"+(R.trade.amount+R.trade.bonus)+" кр.",170,140,278,66,34,Gold);
                    var scroll=new ScrollContainer{Position=new Vector2(20,236),Size=new Vector2(440,260)};page.AddChild(scroll);
                    var list=new VBoxContainer{CustomMinimumSize=new Vector2(420,0)};scroll.AddChild(list);
                    foreach(var line in R.trade.lines){
                        var row=new HBoxContainer{CustomMinimumSize=new Vector2(420,44)};list.AddChild(row);
                        row.AddChild(new TextureRect{ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,Texture=OriginalTexture("world_item_"+line.kind),CustomMinimumSize=new Vector2(42,40),StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered});
                        var name=new Label{Text=line.name,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};name.AddThemeFontSizeOverride("font_size",15);row.AddChild(name);
                        var linePrice=new Label{Text=line.value+" кр.",HorizontalAlignment=HorizontalAlignment.Right};linePrice.AddThemeColorOverride("font_color",Gold);row.AddChild(linePrice);
                    }
                    Fill(page,16,514,448,198,new Color("#202e26"));
                    TradeSummaryRow("Продажа",R.trade.amount.ToString(),524);TradeSummaryRow("Контракт","+"+R.trade.bonus,558);
                    TradeSummaryRow("Осталось в трюме",R.cargo.items.Count+" шт. · "+R.cargo.Value+" кр.",592);
                    Fill(page,28,632,424,1,new Color("#51675a"));TradeSummaryRow("Баланс гаража",profile.credits+" кр.",650,true);
                    Btn(page,"Продолжить экспедицию",16,786,448,52,()=>Switch("world"),true);break;}
                case "pause":
                    Header("Пауза","Сектор "+R.room.ToString("00")+" · Корпус "+Mathf.CeilToInt(R.hp)+"/"+CombatRules.MaxHp(R));
                    Btn(page,"Продолжить  →",20,110,440,58,()=>Switch("world"),true);
                    if(Pending)Btn(page,tradeAbortConfirm?"Отменить сделку · груз останется":"Отменить передачу",20,180,440,54,Abort);
                    else Btn(page,"Грузовой отсек",20,180,440,54,()=>{selectedHold=selectedId=null;Switch("cargoOnly");});
                    Btn(page,profile.sound?"Звук: вкл":"Звук: выкл",20,246,440,48,ToggleOriginalSound);
                    AudioSettings(314,true);
                    Btn(page,"Настройки  ›",20,455,440,54,()=>{settingsReturn="pause";Switch("settings");});
                    Btn(page,"Сохранить и выйти",20,540,440,54,()=>{if(Save())Switch("home");});
                    Btn(page,"Начать заново  ›",20,606,440,54,()=>{restartReturn="pause";Switch("restart");});
                    break;
                case "hangar":
                    Fill(page,0,0,480,78,PanelColor);Btn(page,"‹",16,12,54,54,()=>Switch("home"));Text(page,"АНГАР · "+profile.credits+" кр.",84,12,380,54,25);
                    Fill(page,0,488,480,366,PanelColor);var h=Rules.Hulls[viewHull];var weapon=Rules.Weapons[viewGun];int price=Rules.Prices[viewGun];bool owned=profile.owned.Contains(weapon);
                    Btn(page,"‹",16,504,54,54,()=>{viewHull=(viewHull+4)%5;Hangar();});Btn(page,"›",410,504,54,54,()=>{viewHull=(viewHull+1)%5;Hangar();});
                    Text(page,h.name+" · "+h.hp+" HP",84,500,310,38,24);Text(page,"Скорость "+h.speed+" · Урон "+h.damage+" · "+h.rate+" выстр./с",84,538,310,26,13,Muted);
                    for(int j=0;j<3;j++){int index=j;Btn(page,Rules.Weapons[j].ToUpperInvariant(),16+j*152,580,144,50,()=>{viewGun=index;Hangar();},j==viewGun);}
                    Text(page,owned?(profile.weapon==weapon&&profile.hull==h.id?"Установлено":"В собственности"):"Цена "+price+" кр.",20,635,440,32,20,Gold);Text(page,weapon=="rail"?"Пробивающий импульс · 5 с":weapon=="tesla"?"Цепной разряд · 6 с":"Парные импульсные стволы",20,669,440,28,15,Muted);
                    Btn(page,"Испытать",16,708,150,56,()=>PreviewFire(weapon));
                    hangarStatus=Text(page,"",20,779,440,40,15,Muted);UpdateHangarStatus();
                    Btn(page,owned?"Установить":"Купить",180,708,284,56,()=>Commit(()=>{if(!owned){profile.credits-=price;profile.owned.Add(weapon);}profile.hull=h.id;profile.weapon=weapon;}),true,owned||profile.credits>=price);break;
                case "evac":RenderEvacuation();break;
                case "trial":RenderTrial();break;
                case "debrief":RenderDebrief();break;
                case "settleError":Header("Расчёт приостановлен",message);Btn(page,"Повторить",20,720,440,60,()=>Switch("world"),true);break;
            }
            if(!string.IsNullOrEmpty(message))Text(page,message,20,790,440,50,14,new Color("#f28c6f"));
        }
        void UpdateHUD(){
            if(R==null||hp==null)return;
            hp.Text=Mathf.CeilToInt(R.hp)+" / "+Mathf.CeilToInt(CombatRules.MaxHp(R));health.Value=R.hp/CombatRules.MaxHp(R);
            sectorHud.Text=R.room.ToString("00")+(R.room>16?" · Цикл":" / 16");
            cargo.Text="◆ "+R.shards;
            int seconds=Math.Max(0,Mathf.FloorToInt(R.elapsed));clockHud.Text=(seconds/60).ToString("00")+":"+(seconds%60).ToString("00");
            difficultyHud.Text="× "+CombatRules.Difficulty(R).ToString("0.00",System.Globalization.CultureInfo.InvariantCulture);
            buildHud.Text="Сборка "+R.artifacts.Sum(a=>a.count)+"  ·  "+R.cargo.Value+" кр.";
            status.Text=Pending?(R.trade.Blocked?(Near(RelayPos(R.trade.relayDone),.7f)?"Восстановление связи ":"Сигнал потерян · к реле ")+(R.trade.relayDone+1)+"/"+R.trade.relays:R.trade.held>=R.trade.required?"Груз передан · устрани перехватчиков":!Near(DockPos(),1.12f)?"Вернись в зону погрузки · "+Mathf.RoundToInt(R.trade.held/R.trade.required*100)+"%":"Погрузка "+Mathf.RoundToInt(R.trade.held/R.trade.required*100)+"%"):R.phase=="exit"?"Контейнер "+(Near(CratePos(),1.18f)?"рядом":"на поле"):"Враги "+R.enemies.Count+" · резерв "+R.reserve.Count;
            status.Text=R.phase=="combat"&&R.room==1&&R.elapsed<3?"Веди пальцем / WASD":status.Text;
            progress.Visible=Pending;if(Pending)progress.Value=R.trade.Blocked?R.trade.relayHeld/1.2f:R.trade.held/R.trade.required;
        }
        async void RunSmoke(){
            try{
                VerifyOriginalMenu();VerifyOriginalAudio();VerifyRewardAssets();
                await Capture("home_original");
                Switch("settings");dirty=false;BuildPage();await Capture("settings_audio");
                Switch("home");dirty=false;BuildPage();
                StartRun();if(R==null||R.enemies.Count!=3||!R.crate.hold.Valid())throw new Exception("native launch");
                if(!crateBody.Visible||!lid.Visible||lidPose!=0)throw new Exception("G1-R crate missing at combat entry");
                foreach(var family in new[]{"supply","industrial","sealed","boss"}){
                    var a=CrateArt(family);if(a.size<=0||a.footprint.X<=0||a.footprint.Y<=0||a.offset.LengthSquared()<=0)throw new Exception("Original crate projection "+family);
                    OriginalTexture("crate_"+family+"_body");OriginalTexture("crate_"+family+"_lid");
                }
                foreach(var h in Rules.Hulls)OriginalTexture("actor_"+h.id);
                if(ship.GetNodeOrNull<MeshInstance3D>("OriginalHull")==null||!GodotObject.IsInstanceValid(originalHullShadow))throw new Exception("G1-R original hull not in world");
                if(crateBody.GetNodeOrNull<MeshInstance3D>("Body")==null||lid.GetNodeOrNull<MeshInstance3D>("Lid")==null)throw new Exception("G1-R original crate art missing");
                GD.Print("G1_R_ORIGINAL_ART_OK");
                VerifyOriginalCombatArt();
                if(originalEnemyVisuals.Count!=R.enemies.Count)throw new Exception("Original enemy scene not wired");
                if(!originalEngineIdle.Visible||originalEngineMoving.Visible)throw new Exception("G1-R idle exhaust");
                var center=cam.UnprojectPosition(Vector3.Zero);
                var right=ScreenMove(1,0);var up=ScreenMove(0,1);
                if(cam.UnprojectPosition(P(right.X,right.Y)).X<=center.X||cam.UnprojectPosition(P(up.X,up.Y)).Y>=center.Y)throw new Exception("G1-R screen input axes");
                if(Math.Abs(cam.Size-10.4f)>.001f||Math.Abs(view.Size.X/view.Size.Y-360f/520)>.003f)throw new Exception("Original arena aspect/scale");
                if(OriginalLidPose(.119f)!=0||Math.Abs(OriginalLidPose(.315f)-.5f)>.001f||Math.Abs(OriginalLidPose(.510f)-1)>.001f)throw new Exception("G1-R original opening timeline");
                // Exercise first wave with ordinary simulation and movement, not a clear-state shortcut.
                dirty=false;BuildPage();
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(!GodotObject.IsInstanceValid(health)||!GodotObject.IsInstanceValid(buildHud)||health.Size.Y>5.01f||health.GetGlobalRect().End.Y>=buildHud.GetGlobalRect().Position.Y)throw new Exception("HUD meter missing or overlaps build label");
                VerifyPilotInput();
                await Capture("arena_original");
                engineMoving=true;SyncOriginalEngine();
                if(originalEngineIdle.Visible||!originalEngineMoving.Visible)throw new Exception("G1-R moving exhaust");
                await Capture("arena_moving_exhaust");engineMoving=false;SyncOriginalEngine();
                var testEnemy=R.enemies.First();float oldWind=testEnemy.wind,oldTotal=testEnemy.windTotal;
                testEnemy.windTotal=1;testEnemy.wind=.5f;SyncArt(0);
                if(originalEnemyVisuals[testEnemy.id].pose!=3)throw new Exception("Original enemy windup frame");
                await Capture("enemy_windup");
                testEnemy.wind=oldWind;testEnemy.windTotal=oldTotal;SyncArt(0);
                float firstHp=R.hp;
                for(int tick=0;tick<3600&&R.enemies.Count+R.reserve.Count>0&&R.hp>0;tick++){
                    const float dt=1f/60;
                    var target=R.enemies.OrderBy(e=>CombatRules.Distance(R.x,R.z,e.x,e.z)).FirstOrDefault();
                    if(target!=null){
                        var d=new Vector2(target.x-R.x,target.z-R.z);float dist=d.Length();
                        var dir=d.Normalized();var tangent=new Vector2(-dir.Y,dir.X);
                        var move=(dir*Mathf.Clamp((dist-2.25f)*1.5f,-1,1)+tangent*.75f).LimitLength();
                        if(Math.Abs(R.x)>2.8f&&Math.Sign(move.X)==Math.Sign(R.x))move.X=-Math.Sign(R.x)*.8f;
                        if(Math.Abs(R.z)>4.3f&&Math.Sign(move.Y)==Math.Sign(R.z))move.Y=-Math.Sign(R.z)*.8f;
                        R.x=Math.Clamp(R.x+move.X*CombatRules.Speed(R)*dt,-3.35f,3.35f);
                        R.z=Math.Clamp(R.z+move.Y*CombatRules.Speed(R)*dt,-4.85f,4.85f);
                        R.facingX=move.X;R.facingZ=move.Y;
                    }
                    R.dashClock=Math.Max(0,R.dashClock-dt);CombatSimulation.Tick(R,dt,null);
                    if(tick%30==0){SyncArt(dt);await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
                }
                if(R.hp<=0||R.enemies.Count+R.reserve.Count!=0||R.kills<6)throw new Exception("first encounter movement policy failed: "+R.hp+" HP, "+R.kills+" kills");
                GD.Print("G1_NATURAL_DOMAIN_COMBAT_OK kills="+R.kills+" hp="+R.hp+" elapsed="+R.elapsed+" initial="+firstHp);
                CombatRules.Clear(R);Switch("reward");dirty=false;BuildPage();await Capture("reward_original");
                int oldStacks=R.artifacts.Sum(p=>p.count);string chosen=R.offered[0];SelectReward(chosen);
                if(R.artifacts.Sum(p=>p.count)!=oldStacks||R.phase!="reward")throw new Exception("Reward selection changed ownership");
                AcquireReward(false);
                if(R.phase!="exit"||R.artifacts.Sum(p=>p.count)!=oldStacks+1||R.offered.Count!=0)throw new Exception("Reward commit");
                GD.Print("G1_R_REWARD_SELECTION_OK");SyncArt(0);
                R.x=CratePos().X;R.z=CratePos().Z;// Capture from the authored automatic-approach standoff, not on top of the crate.
                R.z=Mathf.Clamp(CratePos().Z-1.08f,-4.85f,4.85f);SyncArt(0);
                var originalCamera=cam.Position;float originalSize=cam.Size;OpenCrate();
                if(screen!="opening"||cam.Position!=originalCamera||cam.Size!=originalSize)throw new Exception("G1-R opening replaced world camera");
                captureOpeningPose=true;opening=0;SyncArt(0);
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);await Capture("crate_closed");
                opening=.315f;SyncArt(0);
                if(lid.Position.DistanceTo(OriginalLidPosition(.5f))>.001f||crateItems.Values.Any(n=>n.Visible))throw new Exception("G1-R midpoint art");
                await Capture("crate_open_mid");
                opening=.510f;SyncArt(0);
                if(lid.Position.DistanceTo(OriginalLidPosition(1))>.001f||crateItems.Values.Any(n=>!n.Visible))throw new Exception("G1-R final art");
                await Capture("crate_open_full");captureOpeningPose=false;
                await ToSignal(GetTree().CreateTimer(.9),SceneTreeTimer.SignalName.Timeout);
                if(screen!="cargo"||lidPose<.999f)throw new Exception("opening transition");
                GD.Print("G1_R_CRATE_TIMELINE_OK");
                if(CargoGrid.SearchDelay(0)!=.21f||CargoGrid.SearchDelay(3)!=.54f)throw new Exception("Original scan duration");
                var corner=CargoGrid.PlanCell(new Vector2(287,239),48,new Vector2(.1f,.1f),2,3,6,5);
                if(corner!=new Vector2I(4,2))throw new Exception("Original drag edge clamp");
                Reveal(true);
                await VerifyCargoGestures();
                await VerifyCargoTouch();
                var id=R.crate.hold.items[0].id;var second=R.crate.hold.items[1].id;
                Move("crate",id,"cargo");Move("crate",second,"cargo");
                if(R.cargo.items.Count!=2||!R.cargo.Valid())throw new Exception("transfer");
                var keep=R.cargo.items.Find(p=>p.id==second).Copy();
                if(CanMove("cargo",second,"cargo",-1,0,false))throw new Exception("out of bounds footprint accepted");
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);await ToSignal(GetTree().CreateTimer(.45),SceneTreeTimer.SignalName.Timeout);await Capture("cargo");
                var savedCrate=R.crate;var cargoCount=R.cargo.items.Count;var cargoValue=R.cargo.Value;
                R.crate=Rules.Generate(R.seed,4);R.crate.opened=true;Reveal(true);dirty=true;
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(cargoGrids["crate"].GetGlobalRect().End.Y>=cargoGrids["cargo"].GetGlobalRect().Position.Y)throw new Exception("Large crate overlap");
                await ToSignal(GetTree().CreateTimer(.55),SceneTreeTimer.SignalName.Timeout);await Capture("cargo_large_crate");
                R.crate=savedCrate;dirty=true;
                if(R.cargo.items.Count!=cargoCount||R.cargo.Value!=cargoValue)throw new Exception("Cargo fixture mutated ownership");
                GD.Print("G1_R_CARGO_PARITY_OK");
                Switch("world");Next();
                // Remaining scenes are controlled fixtures; not a natural full expedition.
                R.enemies.Clear();R.reserve.Clear();CombatRules.Clear(R);CombatRules.TakeReward(R,R.offered[0]);
                R.x=TraderPos().X;R.z=TraderPos().Z-1.40f;SyncArt(0);
                if(merchant.GetNodeOrNull<MeshInstance3D>("Transport")==null||!merchant.Visible)throw new Exception("G1-R original merchant");
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);await Capture("merchant_original");
                var heldItems=R.cargo.items.ToArray();R.cargo.items.Clear();OpenTrade();
                if(screen!="trade"||Rules.Quote(R,selection)!=null)throw new Exception("G1-R empty merchant access");
                R.cargo.items.AddRange(heldItems);Switch("world");OpenTrade();selection.Add(id);
                dirty=false;BuildPage();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);await Capture("trade_negotiation");
                StartTrade();VerifyTradePose();
                R.x=DockPos().X;R.z=DockPos().Z;
                R.trade.held=R.trade.required*.15f;SyncArt(0);await Capture("trade_scan");
                R.trade.held=R.trade.required*.55f;SyncArt(0);await Capture("trade_carry");
                R.trade.held=R.trade.required*.92f;SyncArt(0);await Capture("trade_seat");
                R.trade.held=0;SyncArt(0);
                if(R.cargo.items.Count!=2||!GodotObject.IsInstanceValid(tradeScene)||!tradeScene.Visible)throw new Exception("Trade visual removed ownership");
                GD.Print("G1_R_TRADE_POSE_OK");
                GD.Print("G1_R_ENGINE_AND_MERCHANT_OK");
                R.x=DockPos().X;R.z=DockPos().Z;for(int i=0;i<180&&Pending;i++)AdvanceTrade(.05f);
                if(R.trade==null||!R.trade.done||profile.credits<=0||R.cargo.items.Count!=1||R.cargo.items[0].id!=keep.id)throw new Exception("partial settlement");
                int bank=profile.credits;if(Rules.Settle(profile)||profile.credits!=bank)throw new Exception("duplicate payout");
                await ToSignal(GetTree().CreateTimer(.8),SceneTreeTimer.SignalName.Timeout);await Capture("receipt");
                CombatRules.PrepareSupply(R);Switch("supply");dirty=false;BuildPage();await Capture("supply_original");Switch("receipt");
                // Controlled risky route fixtures: interruption, retained relay progress, abort and immutable quote.
                var checkpoint=ProfileStoreGodot.Copy(profile);
                foreach(int room in new[]{6,10,14}){
                    Enter(room);R.enemies.Clear();R.reserve.Clear();CombatRules.Clear(R);CombatRules.TakeReward(R,R.offered[0]);
                    Switch("world");Rebuild();
                    R.x=TraderPos().X;R.z=TraderPos().Z-1.4f;OpenTrade();selection.Add(keep.id);StartTrade();
                    var t=R.trade;int initialGuards=room==14?2:1;
                    if(!Pending||R.enemies.Count!=initialGuards||t.relays!=(room==14?2:1))throw new Exception("Risk buyer initial guards "+room);
                    R.x=DockPos().X;R.z=DockPos().Z;
                    for(int i=0;i<200&&!t.Blocked;i++)AdvanceTrade(.05f);
                    if(!t.Blocked||Math.Abs(t.held-t.required*.4f)>.001f||R.enemies.Count!=initialGuards*2)throw new Exception("Risk buyer interrupt "+room);
                    for(int i=0;i<t.relays;i++){
                        var relay=RelayPos(t.relayDone);R.x=relay.X;R.z=relay.Z;
                        AdvanceTrade(.4f);float held=t.relayHeld;
                        R.x=0;R.z=-4.85f;AdvanceTrade(.5f);
                        if(Math.Abs(t.relayHeld-held)>.001f||t.relayDone!=i)throw new Exception("Relay progress lost "+room);
                        R.x=relay.X;R.z=relay.Z;AdvanceTrade(.81f);
                        if(t.relayDone!=i+1||Math.Abs(t.held-t.required*.4f)>.001f)throw new Exception("Relay completion "+room);
                    }
                    if(t.Blocked||R.cargo.items.Count!=1||profile.credits!=bank)throw new Exception("Trade reservation changed ownership "+room);
                    if(room==14){
                        // Isolate quote validation from combat: complete the gate on a copied profile.
                        var quoteFixture=ProfileStoreGodot.Copy(profile);quoteFixture.run.enemies.Clear();quoteFixture.run.trade.held=quoteFixture.run.trade.required;
                        quoteFixture.run.cargo.items[0].name+=" altered";
                        if(Rules.Settle(quoteFixture)||quoteFixture.credits!=bank)throw new Exception("Altered quote accepted");
                    }
                    Abort();if(!Pending)throw new Exception("Trade aborted without confirmation");
                    Abort();if(Pending||!R.trade.aborted||R.cargo.items.Count!=1||profile.credits!=bank)throw new Exception("Risk abort changed ownership "+room);
                }
                profile=checkpoint;Switch("world");Rebuild();
                GD.Print("G1_R_TRADE_RISK_OK");
                await VerifyHangarDemo();
                // Verify all mounted weapons on an actual imported craft, including locked previews.
                for(int i=0;i<3;i++){
                    viewGun=i;Hangar();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    int n=Discharge(preview,showroom,preview.GlobalPosition+preview.GlobalTransform.Basis.Z.Normalized()*3.2f+Vector3.Up*.55f,Rules.Weapons[i]);
                    if(n!=(i==1?1:2))throw new Exception("muzzle count "+Rules.Weapons[i]);
                    await Capture("hangar_"+Rules.Weapons[i]);await ToSignal(GetTree().CreateTimer(.25),SceneTreeTimer.SignalName.Timeout);
                }
                await Capture("hangar");
                viewGun=0;Switch("world");Enter(8);Rebuild();
                var boss=R.enemies.First(e=>e.kind=="boss");boss.attackPattern="prism";boss.aimX=R.x;boss.aimZ=R.z;boss.wind=boss.windTotal=1.2f;SyncArt(0);
                if(!warnings.ContainsKey(boss.id)||warnings[boss.id].Mesh==null)throw new Exception("boss warning mesh");
                var bossArt=originalEnemyVisuals[boss.id];
                float expectedFacing=EnemyFacing(boss,R.activeTime,R.x,R.z,bossArt.pose);
                if(Math.Abs(bossArt.pivot.Rotation.Y-expectedFacing)>.001f||Math.Abs(bossArt.shadowPivot.Rotation.Y-expectedFacing)>.001f)throw new Exception("Boss body/shadow facing");
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);await Capture("boss_warning");
                boss.hp=boss.maxHp*.19f;SyncArt(0);
                if(originalEnemyVisuals[boss.id].armor!=3)throw new Exception("Original boss armor not updated");
                await Capture("boss_armor_damaged");
                GD.Print("G1_R_ORIGINAL_COMBAT_OK");
                VerifyOriginalFX();
                await Capture("original_combat_fx");
                await VerifyProjectilePresentation();
                await VerifyOriginalWreck();
                await VerifyArtifactFX();
                await VerifyRocketFlight();
                await VerifyLanceMount();
                await VerifyHullEvolution();
                await VerifyAuxiliaryArt();
                await VerifyAuxiliarySynergies();
                await VerifyDefensiveFX();
                await VerifyFractureFX();
                await VerifyPilotEffects();
                await VerifyEnemyCharge();
                await VerifyEnemyMotionArt();
                await VerifyBossHardware();
                await VerifyBossAtmosphere();
                await VerifyBossArmorAndArrival();
                await VerifyHullIndicators();
                await VerifyEnemyStatusArt();
                await VerifyFeelCombatFX();
                await VerifyFeelMovementAndParticles();
                await VerifyFeelProcAndCascade();
                await VerifyFeelEnemyEvents();
                await VerifyBasicEnemyBehavior();
                await VerifyEnergyCells();
                await VerifyTacticalEnemies();
                await VerifyDeploymentEnemies();
                await VerifyReinforcementWarnings();
                AdvanceNativeFX(2);
                if(nativeFX.Count!=0)throw new Exception("Original FX cleanup");
                await VerifyExpeditionRoute();
                GD.Print("OVERSTACK_GODOT_SMOKE_OK");GetTree().Quit();
            }catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        }
        async System.Threading.Tasks.Task Capture(string name){
            if(DisplayServer.GetName()=="headless")return;
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            var dir=OS.GetEnvironment("OVERSTACK_CAPTURE_DIR");if(string.IsNullOrEmpty(dir))return;
            System.IO.Directory.CreateDirectory(dir);
            var error=GetViewport().GetTexture().GetImage().SavePng(System.IO.Path.Combine(dir,name+".png"));if(error!=Error.Ok)throw new Exception("Screenshot "+error);
        }
    }
}
