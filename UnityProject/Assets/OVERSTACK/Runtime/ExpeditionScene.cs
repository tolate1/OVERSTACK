using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Overstack {
    // Migration vertical slice. Native GameObjects and C# simulation, not a WebView.
    // IMGUI is a temporary functional shell; final mobile UI belongs to A/C roadmap.
    public sealed class ExpeditionScene : MonoBehaviour {
        Profile profile;
        Expedition R=>profile?.run;
        Camera cam;
        Transform world,ship,crateBody,crateLid,merchant,dock,previewRoot,previewShip,relayMarker;
        readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
        AudioSource audioSource;
        readonly Dictionary<EnemyState,Transform> enemyViews=new Dictionary<EnemyState,Transform>();
        readonly Dictionary<string,Transform> crateObjects=new Dictionary<string,Transform>();
        Material metal,trim,glass,red,floor;
        string screen="home",message="",selectedId,selectedHold;
        readonly HashSet<string> saleSelection=new HashSet<string>();
        Vector2 scroll,moveTouch;
        int touchId=-1,viewHull,viewWeapon,contractIndex;
        float revealClock, lidPose, saveClock, previewAngle;
        string[] contracts={"free","courier","collector","frontier"};
        string[] contractNames={"Свободная","Курьер","Сборщик","Дальний рейд"};
        bool tradePending=>R?.trade!=null&&!R.trade.done&&!R.trade.aborted;
        HullDef Hull=>Rules.Hull(R?.hull??profile?.hull);
        static readonly Vector2[] Spots={new Vector2(-1.872f,2.08f),new Vector2(1.872f,2.08f),new Vector2(-1.872f,-.624f),new Vector2(1.872f,-.624f),new Vector2(0,2.808f)};
        static Vector3 Pos(float x,float z,float y=0)=>new Vector3(x,y,z);
        void Start(){
            Application.targetFrameRate=60;
            profile=ProfileStore.Load();if(profile==null){message=ProfileStore.Error;screen="error";}
            var cameraObject=new GameObject("Expedition Camera");cam=cameraObject.AddComponent<Camera>();cam.orthographic=true;cam.orthographicSize=5.75f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.055f,.07f,.065f);cam.transform.SetPositionAndRotation(new Vector3(0,16,0),Quaternion.Euler(90,0,0));
            var l=new GameObject("Key light").AddComponent<Light>();l.type=LightType.Directional;l.intensity=1.35f;l.transform.rotation=Quaternion.Euler(50,-28,0);
            RenderSettings.ambientLight=new Color(.43f,.47f,.44f);
            metal=Mat(new Color(.35f,.43f,.40f));trim=Mat(new Color(.67f,.66f,.49f));glass=Mat(new Color(.18f,.42f,.47f));red=Mat(new Color(.65f,.29f,.19f));floor=Mat(new Color(.16f,.20f,.19f));
            audioSource=gameObject.AddComponent<AudioSource>();audioSource.playOnAwake=false;
            BuildArena();if(profile!=null){viewHull=Math.Max(0,Array.FindIndex(Rules.Hulls,h=>h.id==profile.hull));viewWeapon=Math.Max(0,Array.IndexOf(Rules.Weapons,profile.weapon));}
        }
        Material Mat(Color c){var shader=Shader.Find("Standard");if(shader==null)shader=Shader.Find("Unlit/Color");var m=new Material(shader);m.color=c;return m;}
        Transform Box(string name,Transform parent,Vector3 position,Vector3 scale,Material material){
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;var col=go.GetComponent<Collider>();if(col)Destroy(col);return go.transform;
        }
        Transform Group(string name,Transform parent,Vector3 position){var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=position;return t;}
        Transform MeshAsset(string key,Transform parent,Vector3 position,float scale,Vector3 fallback){
            var prefab=Resources.Load<GameObject>("Models/"+key);
            if(prefab!=null){var go=Instantiate(prefab,parent,false);go.name=key;go.transform.localPosition=position;go.transform.localScale=Vector3.one*scale;return go.transform;}
            return Box("TEMP "+key,parent,position,fallback,metal);
        }
        void BuildArena(){
            world=Group("Sector",transform,Vector3.zero);
            Box("Deck",world,Pos(0,0,-.17f),new Vector3(7.5f,.3f,10.8f),floor);
            for(int i=0;i<11;i++)Box("Deck seam",world,Pos(0,i-5,-.008f),new Vector3(7.38f,.018f,.024f),metal);
            for(int side=-1;side<=1;side+=2){Box("Bulkhead",world,Pos(side*3.68f,0,.18f),new Vector3(.20f,.4f,10.6f),metal);for(int i=0;i<6;i++)Box("Wall light",world,Pos(side*3.52f,i*1.8f-4.5f,.06f),new Vector3(.07f,.07f,.27f),trim);}
            world.gameObject.SetActive(false);
        }
        Transform CreateShip(Transform parent,string hull,string weapon){
            // Player hull mesh is explicitly a temporary native blockout until
            // the original hull silhouettes are rebuilt as real 3D hardpoints.
            var t=Group("Player "+hull,parent,Vector3.zero);
            float width=hull=="tank"?.66f:hull=="striker"?.42f:.53f;
            Box("Hull",t,Pos(0,0,.20f),new Vector3(width,.29f,.78f),metal);
            Box("Cockpit",t,Pos(0,.15f,.39f),new Vector3(.25f,.13f,.29f),glass);
            for(int side=-1;side<=1;side+=2){
                Box("Thruster",t,Pos(side*width*.66f,-.13f,.17f),new Vector3(.19f,.22f,.53f),trim);
                Box("Engine",t,Pos(side*width*.66f,-.42f,.17f),new Vector3(.13f,.16f,.10f),glass);
            }
            var gun=MeshAsset("weapon_"+weapon,t,Pos(0,-.04f,.46f),.14f,new Vector3(.16f,.12f,.42f));gun.localRotation=Quaternion.Euler(0,-90,0);
            return t;
        }
        Vector3 CratePosition()=>R?.crate==null?Vector3.zero:Pos(Spots[R.crate.spot].x,Spots[R.crate.spot].y);
        Vector3 TraderPosition()=>Pos(CratePosition().x<0?1.8f:-1.8f,2.08f);
        Vector3 DockPosition()=>TraderPosition()+Vector3.back*2.22f;
        Vector3 RelayPosition(int i)=>i==0?Pos(TraderPosition().x<0?2.45f:-2.45f,1.35f):Pos(TraderPosition().x,3.55f);
        bool Near(Vector3 p,float radius)=>Vector2.Distance(new Vector2(R.x,R.z),new Vector2(p.x,p.z))<=radius;
        void Cue(string key,float volume=.65f){
            if(!clips.TryGetValue(key,out var clip)){clip=Resources.Load<AudioClip>("Audio/overstack-"+key);clips[key]=clip;}
            if(clip!=null)audioSource.PlayOneShot(clip,volume);
        }
        void Rebuild(){
            if(previewRoot)previewRoot.gameObject.SetActive(false);
            foreach(var v in crateObjects.Values)if(v)Destroy(v.gameObject);crateObjects.Clear();
            if(relayMarker)Destroy(relayMarker.gameObject);
            foreach(var v in enemyViews.Values)if(v)Destroy(v.gameObject);enemyViews.Clear();
            if(ship)Destroy(ship.gameObject);if(crateBody)Destroy(crateBody.gameObject);if(crateLid)Destroy(crateLid.gameObject);if(merchant)Destroy(merchant.gameObject);if(dock)Destroy(dock.gameObject);
            if(R==null){world.gameObject.SetActive(false);return;}
            world.gameObject.SetActive(true);
            ship=CreateShip(world,R.hull,R.weapon);ship.position=Pos(R.x,R.z);
            var p=CratePosition();
            crateBody=MeshAsset("crate_"+R.crate.family+"_body",world,p,.28f,new Vector3(.9f,.3f,.7f));
            crateLid=MeshAsset("crate_"+R.crate.family+"_lid",world,p,.28f,new Vector3(.9f,.12f,.7f));if(crateLid.name.StartsWith("TEMP"))crateLid.position+=Vector3.up*.27f;
            lidPose=R.crate.opened?1:0;
            if(Rules.Buyer(R.room)!=null){
                merchant=MeshAsset("hauler",world,TraderPosition(),.25f,new Vector3(1.25f,.45f,1.5f));
                dock=Group("Dock guide",world,DockPosition());for(int side=-1;side<=1;side+=2)Box("Guide",dock,Pos(side*.65f,0,.015f),new Vector3(.045f,.03f,1.6f),trim);
            }
            SyncViews();
        }
        void SyncViews(){
            if(R==null)return;
            foreach(var old in enemyViews.Keys.Where(k=>!R.enemies.Contains(k)).ToArray()){if(enemyViews[old])Destroy(enemyViews[old].gameObject);enemyViews.Remove(old);}
            foreach(var e in R.enemies){
                if(!enemyViews.TryGetValue(e,out var t)||!t){
                    t=Group("Enemy "+e.kind,world,Pos(e.x,e.z));float s=e.kind=="boss"?1.05f:.36f;
                    Box("Body",t,Pos(0,0,.2f),new Vector3(s,.30f,s),red);Box("Core",t,Pos(0,0,.4f),new Vector3(s*.43f,.10f,s*.43f),trim);enemyViews[e]=t;
                }
                t.position=Pos(e.x,e.z);
            }
            if(ship)ship.position=Pos(R.x,R.z);
            if(crateLid){
                lidPose=Mathf.MoveTowards(lidPose,R.crate.opened?1:0,Time.deltaTime*2.8f);
                float travel=R.crate.family=="supply"?2.28f:R.crate.family=="industrial"?2.48f:R.crate.family=="sealed"?2.96f:3.12f;
                crateLid.position=CratePosition()+Vector3.back*(travel*.84f*.28f*lidPose)+(crateLid.name.StartsWith("TEMP")?Vector3.up*.27f:Vector3.zero);
            }
            if(merchant)merchant.gameObject.SetActive(R.phase=="exit"&&R.trade==null||tradePending);
            if(dock)dock.gameObject.SetActive(tradePending);
            SyncCargoArt();SyncRelay();
        }
        void SyncCargoArt(){
            if(R?.crate==null||!crateBody)return;
            var h=R.crate.hold;
            foreach(var id in crateObjects.Keys.Where(id=>!h.items.Exists(p=>p.id==id)).ToArray()){if(crateObjects[id])Destroy(crateObjects[id].gameObject);crateObjects.Remove(id);}
            float w=R.crate.family=="supply"?3: R.crate.family=="industrial"?3.55f:R.crate.family=="sealed"?3.6f:4.12f;
            float l=R.crate.family=="supply"?2.28f:R.crate.family=="industrial"?2.48f:R.crate.family=="sealed"?2.96f:3.12f;
            foreach(var p in h.items){
                if(!crateObjects.TryGetValue(p.id,out var t)||!t){t=MeshAsset("item_"+p.kind,world,Vector3.zero,.10f,new Vector3(.10f,.06f,.10f));crateObjects[p.id]=t;}
                float x=((p.x+p.w*.5f)/h.width-.5f)*(w-.55f)*.28f,z=(.5f-(p.y+p.h*.5f)/h.height)*(l-.55f)*.28f;
                t.position=CratePosition()+Pos(x,z,.13f);t.gameObject.SetActive(R.crate.opened&&lidPose>.66f&&R.crate.revealed.Contains(p.id));
            }
        }
        void SyncRelay(){
            bool visible=tradePending&&R.trade.Blocked;
            if(!visible){if(relayMarker)relayMarker.gameObject.SetActive(false);return;}
            if(!relayMarker){relayMarker=Group("Signal relay",world,Vector3.zero);Box("Relay base",relayMarker,Pos(0,0,.12f),new Vector3(.38f,.24f,.38f),metal);Box("Antenna",relayMarker,Pos(0,0,.38f),new Vector3(.07f,.45f,.07f),trim);Box("Signal",relayMarker,Pos(0,0,.64f),new Vector3(.20f,.09f,.20f),glass);}
            relayMarker.position=RelayPosition(R.trade.relayDone);relayMarker.gameObject.SetActive(true);
        }
        bool Commit(Action change,bool rebuildOnFailure=true){
            var old=ProfileStore.Copy(profile);change();
            if(ProfileStore.Write(profile)){message="";return true;}
            profile=old;message=ProfileStore.Error??"Не удалось сохранить.";
            if(rebuildOnFailure&&R!=null)Rebuild();return false;
        }
        void StartRun(){
            if(profile==null||profile.run!=null){message="Сначала заверши или сбрось текущую экспедицию.";return;}
            if(Commit(()=>{profile.run=new Expedition{id=Guid.NewGuid().ToString("N"),seed=Environment.TickCount,hull=profile.hull,weapon=profile.weapon,contract=contracts[contractIndex],hp=Rules.Hull(profile.hull).hp};Enter(1);},false)){screen="world";Rebuild();}
        }
        void Enter(int room){
            R.room=room;R.phase="combat";R.trade=null;R.x=0;R.z=-3.4f;R.crate=Rules.Generate(R.seed,room);R.enemies.Clear();
            // The original enemy roster/boss patterns are NOT yet ported.
            if(room%4==0||room==6||room==14)Spawn("boss",0,2.8f,65+room*8);
            else for(int i=0;i<2+Math.Min(4,room/3);i++)Spawn(i%2==0?"dart":"ram",(i%3-1)*1.8f,2.8f-(i/3)*1.8f,20+room*3);
        }
        void Spawn(string kind,float x,float z,float hp){R.enemies.Add(new EnemyState{kind=kind,x=x,z=z,hp=hp,attack=1});}
        void Next(){
            if(R.phase!="exit"||tradePending)return;
            if(Commit(()=>{int n=Rules.NextRoom(R.room);if(n==0){R.phase="complete";R.enemies.Clear();}else Enter(n); })){screen=R.phase=="complete"?"debrief":"world";Rebuild();}
        }
        Vector2 Movement(){
            float x=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
            float z=(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0);
            if(Input.touchCount>0){
                foreach(var t in Input.touches){
                    if(t.phase==TouchPhase.Began&&t.position.y>Screen.height*.17f&&t.position.y<Screen.height*.83f&&touchId<0){touchId=t.fingerId;moveTouch=t.position;}
                    if(t.fingerId!=touchId)continue;
                    if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled){touchId=-1;break;}
                    var d=Vector2.ClampMagnitude((t.position-moveTouch)/Mathf.Max(28,Screen.height*.07f),1);x=d.x;z=d.y;
                }
            }else touchId=-1;
            return Vector2.ClampMagnitude(new Vector2(x,z),1);
        }
        void Beam(Vector3 a,Vector3 b,Color color){
            var g=new GameObject("Shot");var line=g.AddComponent<LineRenderer>();line.positionCount=2;line.SetPositions(new[]{a+Vector3.up*.35f,b+Vector3.up*.35f});line.startWidth=.045f;line.endWidth=.025f;line.material=new Material(Shader.Find("Sprites/Default"));line.startColor=line.endColor=color;Destroy(line.material,.15f);Destroy(g,.15f);
        }
        void Fight(float dt){
            if(R.phase!="combat"&&!tradePending)return;
            R.shotClock-=dt;R.weaponClock-=dt;
            var target=R.enemies.OrderBy(e=>Vector2.Distance(new Vector2(R.x,R.z),new Vector2(e.x,e.z))).FirstOrDefault();
            if(target!=null&&Near(Pos(target.x,target.z),3.44f)&&R.shotClock<=0){target.hp-=Hull.damage;Cue("pulse-shot",.45f);Beam(ship.position,Pos(target.x,target.z),new Color(.82f,.91f,.64f));R.shotClock=1/Hull.rate;}
            if(target!=null&&R.weapon!="pulse"&&R.weaponClock<=0&&Near(Pos(target.x,target.z),4.6f)){
                var targets=R.enemies.Where(e=>Near(Pos(e.x,e.z),4.6f)).OrderBy(e=>Vector2.Distance(new Vector2(R.x,R.z),new Vector2(e.x,e.z))).Take(R.weapon=="tesla"?3:1).ToArray();
                var prev=ship.position;foreach(var e in targets){e.hp-=Hull.damage*(R.weapon=="tesla"?1.5f:4);Beam(prev,Pos(e.x,e.z),new Color(.52f,.8f,.94f));prev=Pos(e.x,e.z);}
                if(R.weapon=="rail"){var d=(new Vector2(target.x-R.x,target.z-R.z)).normalized;foreach(var e in R.enemies)if(e!=target){var v=new Vector2(e.x-R.x,e.z-R.z);if(Vector2.Dot(v,d)>0&&Mathf.Abs(v.x*d.y-v.y*d.x)<.36f)e.hp-=Hull.damage*2;}}
                R.weaponClock=R.weapon=="tesla"?6:5;Cue(R.weapon=="tesla"?"tesla-arc":"rail-shot",.65f);
            }
            foreach(var e in R.enemies.Where(e=>e.hp>0)){
                var d=new Vector2(R.x-e.x,R.z-e.z);float range=e.kind=="ram"?.45f:e.kind=="boss"?1.8f:1.55f;
                if(d.magnitude>range){var step=d.normalized*dt*(e.kind=="ram"?1.65f:1.1f);e.x+=step.x;e.z+=step.y;}
                e.attack-=dt;if(d.magnitude<range+.15f&&e.attack<=0){R.hp-=e.kind=="boss"?9:4;e.attack=e.kind=="boss"?1.6f:1.15f;Beam(Pos(e.x,e.z),ship.position,new Color(.95f,.42f,.28f));}
            }
            R.enemies.RemoveAll(e=>e.hp<=0);
            if(R.hp<=0){R.hp=0;R.phase="dead";screen="debrief";ProfileStore.Write(profile);return;}
            if(R.phase=="combat"&&R.enemies.Count==0){R.phase="exit";R.shards+=4;ProfileStore.Write(profile);}
        }
        void AdvanceTrade(float dt){
            if(!tradePending)return;var t=R.trade;
            if(t.Blocked){
                if(Near(RelayPosition(t.relayDone),.7f)){t.relayHeld=Math.Min(1.2f,t.relayHeld+dt);if(t.relayHeld>=1.2f){t.relayDone++;t.relayHeld=0;ProfileStore.Write(profile);}}
                return;
            }
            if(t.held<t.required&&Near(DockPosition(),1.12f)){
                t.held=Math.Min(t.required,t.held+dt);
                if(t.relays>0&&!t.wave&&t.held>=t.required*.4f){
                    t.held=t.required*.4f;t.wave=true;Spawn("dart",2.5f,3.5f,22+R.room*2);if(t.relays==2)Spawn("ram",-2.5f,3.5f,28+R.room*2);ProfileStore.Write(profile);return;
                }
            }
            if(t.held>=t.required&&t.relayDone>=t.relays&&R.enemies.Count==0){
                var old=ProfileStore.Copy(profile);
                if(Rules.Settle(profile)&&ProfileStore.Write(profile)){screen="receipt";message="";Cue("sale-transfer");}else{profile=old;screen="settleError";message=ProfileStore.Error??"Расчёт отклонён.";Rebuild();}
            }
        }
        void OpenCrate(){
            if(R.phase!="exit"||tradePending||!Near(CratePosition(),1.18f))return;
            if(!R.crate.opened){if(!Commit(()=>R.crate.opened=true))return;Cue("crate-open");}
            selectedId=null;selectedHold=null;screen="cargo";scroll=Vector2.zero;revealClock=.18f;
        }
        void Reveal(bool all){
            if(R==null||!R.crate.opened||tradePending)return;
            var unknown=R.crate.hold.items.Where(p=>!R.crate.revealed.Contains(p.id)).ToList();if(unknown.Count==0)return;
            if(Commit(()=>R.crate.revealed.AddRange((all?unknown:unknown.Take(1)).Select(p=>p.id)))){revealClock=all?0:new[]{.21f,.28f,.39f,.54f}[unknown[0].rarity];Cue("loot-reveal",.5f);}else revealClock=2;
        }
        void Update(){
            if(cam==null)return;float target=360f/520f,aspect=Screen.width/(float)Math.Max(1,Screen.height),w=Mathf.Min(1,target/aspect);cam.rect=new Rect((1-w)/2,0,w,1);
            if(screen=="cargo"&&R!=null){revealClock-=Time.unscaledDeltaTime;if(revealClock<=0){revealClock=.25f;Reveal(false);}SyncViews();return;}
            if(screen=="hangar"&&previewShip){previewAngle+=Time.deltaTime*20;previewShip.rotation=Quaternion.Euler(0,previewAngle,0);return;}
            if(screen!="world"||R==null)return;
            float dt=Math.Min(Time.deltaTime,.05f);R.dashClock=Math.Max(0,R.dashClock-dt);
            var m=Movement();float speed=Hull.speed/50f;
            if(Input.GetKeyDown(KeyCode.Space)&&R.dashClock<=0){R.dashClock=2;R.x=Mathf.Clamp(R.x+m.x*1.35f,-3.35f,3.35f);R.z=Mathf.Clamp(R.z+m.y*1.35f,-4.85f,4.85f);}
            R.x=Mathf.Clamp(R.x+m.x*speed*dt,-3.35f,3.35f);R.z=Mathf.Clamp(R.z+m.y*speed*dt,-4.85f,4.85f);if(m.sqrMagnitude>.01f)ship.rotation=Quaternion.LookRotation(Pos(m.x,m.y));
            Fight(dt);if(R.phase!="dead")AdvanceTrade(dt);SyncViews();
            if(Input.GetKeyDown(KeyCode.E)&&R.phase=="exit"&&!tradePending){if(Rules.Buyer(R.room)!=null&&R.trade==null&&Near(TraderPosition(),1.5f))OpenTrade();else OpenCrate();}
            if(Input.GetKeyDown(KeyCode.Escape)){screen="pause";ProfileStore.Write(profile);}
            saveClock+=dt;if(saveClock>=3){saveClock=0;ProfileStore.Write(profile);}
        }
        void OpenTrade(){saleSelection.Clear();screen="trade";scroll=Vector2.zero;}
        void StartTrade(){
            var t=Rules.Quote(R,saleSelection);if(t==null)return;
            if(Commit(()=>{R.trade=t;R.enemies.Clear();if(t.relays>0){Spawn("dart",0,3.6f,20+R.room*3);if(t.relays==2)Spawn("ram",-2,3.3f,25+R.room*3);}})){screen="world";SyncViews();}
        }
        void AbortTrade(){if(!tradePending)return;if(Commit(()=>{R.trade.aborted=true;R.trade.done=true;R.enemies.Clear();R.phase="exit";})){screen="world";SyncViews();}}
        void Hangar(){
            screen="hangar";world.gameObject.SetActive(false);
            if(!previewRoot){previewRoot=Group("Hangar",transform,Vector3.zero);Box("Showroom floor",previewRoot,Pos(0,0,-.17f),new Vector3(7.5f,.3f,10.8f),floor);Box("Mount platform",previewRoot,Pos(0,1.3f,.03f),new Vector3(4,.10f,4),metal);}
            previewRoot.gameObject.SetActive(true);if(previewShip)Destroy(previewShip.gameObject);previewShip=CreateShip(previewRoot,Rules.Hulls[viewHull].id,Rules.Weapons[viewWeapon]);previewShip.position=Pos(0,1.3f,.12f);previewShip.localScale=Vector3.one*3;
        }
        void OnGUI(){
            if(cam==null)return;
            float scale=Math.Min(Screen.width/360f,Screen.height/640f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-360*scale)/2,(Screen.height-640*scale)/2,0),Quaternion.identity,Vector3.one*scale);
            GUI.skin.label.fontSize=14;GUI.skin.button.fontSize=14;GUI.skin.box.fontSize=14;
            if(screen=="error"){GUI.Box(new Rect(8,16,344,100),message);return;}
            if(screen=="world"){WorldGUI();return;}
            if(screen=="hangar"){HangarGUI();return;}
            GUI.Box(new Rect(7,8,346,624),"");
            GUILayout.BeginArea(new Rect(18,20,324,600));
            if(screen=="home"){
                GUILayout.Label("OVERSTACK / UNITY");GUILayout.Label("Кредиты: "+profile.credits);
                if(R!=null&&R.phase!="dead"&&R.phase!="complete"&&GUILayout.Button("Продолжить экспедицию",GUILayout.Height(44))){screen="world";Rebuild();}
                if(R==null){GUILayout.Label("Контракт");contractIndex=GUILayout.SelectionGrid(contractIndex,contractNames,2);if(GUILayout.Button("Начать экспедицию",GUILayout.Height(44)))StartRun();}
                if(GUILayout.Button("Ангар",GUILayout.Height(44)))Hangar();
                if(R!=null&&(R.phase=="dead"||R.phase=="complete")&&GUILayout.Button("Завершить отчёт"))screen="debrief";
                GUILayout.Label("Миграционная сборка • нативный C# / временный интерфейс");
            }else if(screen=="cargo")CargoGUI();
            else if(screen=="trade")TradeGUI();
            else if(screen=="receipt"){GUILayout.Label("Груз принят");GUILayout.Label("+"+(R.trade.amount+R.trade.bonus)+" кр.");foreach(var l in R.trade.lines)GUILayout.Label(l.name+"  "+l.value);GUILayout.Label("Осталось: "+R.cargo.Value+" кр. · Баланс: "+profile.credits);if(GUILayout.Button("Продолжить",GUILayout.Height(44)))screen="world";}
            else if(screen=="pause"){GUILayout.Label("Пауза");if(GUILayout.Button("Продолжить",GUILayout.Height(44)))screen="world";if(!tradePending&&GUILayout.Button("Грузовой отсек")){selectedId=null;selectedHold=null;screen="cargoOnly";}if(tradePending&&GUILayout.Button("Отменить передачу (груз останется)"))AbortTrade();if(GUILayout.Button("Главное меню")){screen="home";world.gameObject.SetActive(false);}}
            else if(screen=="cargoOnly")CargoGUI(false);
            else if(screen=="settleError"){GUILayout.Label("Расчёт приостановлен");if(GUILayout.Button("Повторить"))screen="world";}
            else if(screen=="debrief"){GUILayout.Label(R.phase=="dead"?"Экспедиция потеряна":"Экспедиция завершена");GUILayout.Label("Продано: "+R.sales.Sum(s=>s.amount)+" кр. · Премии: "+R.sales.Sum(s=>s.bonus));GUILayout.Label("Несданный груз: "+R.cargo.Value+" кр.");if(GUILayout.Button("В ангар",GUILayout.Height(44))&&Commit(()=>profile.run=null,false)){screen="home";world.gameObject.SetActive(false);}}
            if(!string.IsNullOrEmpty(message))GUILayout.Label(message);GUILayout.EndArea();
        }
        void WorldGUI(){
            GUI.Box(new Rect(8,8,344,50),"");GUI.Label(new Rect(16,14,220,24),"Сектор "+R.room+"/16 · HP "+Mathf.CeilToInt(R.hp)+"/"+Hull.hp);GUI.Label(new Rect(16,34,220,22),"Груз "+R.cargo.Value+" кр. · Осколки "+R.shards);
            if(GUI.Button(new Rect(300,14,44,36),"II"))screen="pause";
            if(tradePending){
                var t=R.trade;string label=t.Blocked?"Реле "+(t.relayDone+1)+"/"+t.relays+" · "+Mathf.RoundToInt(t.relayHeld/1.2f*100)+"%":"Передача "+Mathf.RoundToInt(t.held/t.required*100)+"%";
                Vector3 p=t.Blocked?RelayPosition(t.relayDone):DockPosition();var pos=cam.WorldToScreenPoint(p);float sx=(pos.x-(Screen.width-360*GUI.matrix.m00)/2)/GUI.matrix.m00,sy=(Screen.height-pos.y-(Screen.height-640*GUI.matrix.m11)/2)/GUI.matrix.m11;
                GUI.Box(new Rect(Mathf.Clamp(sx-65,8,222),Mathf.Clamp(sy-22,60,520),130,24),t.Blocked?"ВОССТАНОВИТЬ СВЯЗЬ":"ЗОНА ПОГРУЗКИ");GUI.Box(new Rect(8,580,344,48),label);
            }else if(R.phase=="exit"){
                bool near=Near(CratePosition(),1.18f);
                if(near&&GUI.Button(new Rect(8,535,166,44),"Открыть контейнер"))OpenCrate();
                if(Rules.Buyer(R.room)!=null&&R.trade==null&&Near(TraderPosition(),1.5f)&&GUI.Button(new Rect(180,535,172,44),"Торговля"))OpenTrade();
                if(GUI.Button(new Rect(8,583,344,44),R.room==16?"Завершить":"Следующий сектор"))Next();
            }
        }
        void Grid(Hold hold,string location,bool hide){
            GUILayout.Label(location=="crate"?"Контейнер":"Грузовой отсек");GUILayout.Label(hold.Cells+" / "+hold.width*hold.height);
            float cell=Math.Min(46,318f/hold.width);
            Rect r=GUILayoutUtility.GetRect(cell*hold.width,cell*hold.height,GUILayout.ExpandWidth(false));
            for(int y=0;y<hold.height;y++)for(int x=0;x<hold.width;x++){
                var a=new Rect(r.x+x*cell,r.y+y*cell,cell,cell);GUI.Box(a,"");
                if(selectedId!=null&&location!=selectedHold&&GUI.Button(a,""))Move(location,x,y,false);
            }
            foreach(var p in hold.items.ToArray()){
                bool known=!hide||R.crate.revealed.Contains(p.id);
                Rect a=new Rect(r.x+p.x*cell,r.y+p.y*cell,p.w*cell,p.h*cell);
                GUI.color=selectedId==p.id?new Color(.72f,.91f,.62f):known?new[]{Color.white,new Color(.67f,.9f,.7f),new Color(.78f,.68f,.95f),new Color(.94f,.79f,.46f)}[p.rarity]:Color.gray;
                if(GUI.Button(a,known?p.name+"\n"+p.value:"?")&&known){selectedId=p.id;selectedHold=location;}GUI.color=Color.white;
            }
        }
        void Move(string destination,int x=-1,int y=-1,bool rotate=false){
            var from=selectedHold=="crate"?R.crate.hold:R.cargo;var to=destination=="crate"?R.crate.hold:R.cargo;
            var id=selectedId;if(id==null)return;
            if(selectedHold=="crate"&&!R.crate.revealed.Contains(id))return;
            var old=ProfileStore.Copy(profile);
            if(!Hold.Transfer(from,to,id,x,y,rotate)){message="Нет свободного места.";return;}
            if(destination=="crate"&&!R.crate.revealed.Contains(id))R.crate.revealed.Add(id);
            if(!ProfileStore.Write(profile)){profile=old;message=ProfileStore.Error;Rebuild();return;}
            selectedHold=destination;message="";Cue("loot-place",.5f);
        }
        void CargoGUI(bool crate=true){
            if(GUILayout.Button("‹ Назад",GUILayout.Height(40))){screen=crate?"world":"pause";return;}
            scroll=GUILayout.BeginScrollView(scroll);
            if(crate){if(GUILayout.Button("Раскрыть всё"))Reveal(true);Grid(R.crate.hold,"crate",true);}
            Grid(R.cargo,"cargo",false);GUILayout.EndScrollView();
            if(selectedId!=null){var h=selectedHold=="crate"?R.crate.hold:R.cargo;var p=h.items.Find(i=>i.id==selectedId);if(p!=null){GUILayout.Label(p.name+" · "+p.w+"×"+p.h+" · "+p.value+" кр.");GUILayout.BeginHorizontal();if(GUILayout.Button("Повернуть"))Move(selectedHold,p.x,p.y,true);if(crate&&GUILayout.Button("Перенести"))Move(selectedHold=="crate"?"cargo":"crate");GUILayout.EndHorizontal();}}
            if(crate&&GUILayout.Button("Взять всё доступное",GUILayout.Height(40)))Commit(()=>{foreach(var p in R.crate.hold.items.Where(i=>R.crate.revealed.Contains(i.id)).OrderByDescending(i=>i.value/(float)(i.w*i.h)).ToArray())Hold.Transfer(R.crate.hold,R.cargo,p.id);});
        }
        void TradeGUI(){
            var buyer=Rules.Buyer(R.room);GUILayout.Label(buyer.name);
            if(GUILayout.Button("‹ Назад")){screen="world";return;}
            scroll=GUILayout.BeginScrollView(scroll);foreach(var p in R.cargo.items){bool chosen=GUILayout.Toggle(saleSelection.Contains(p.id),p.name+" · "+Rules.Offer(p,buyer)+" кр.");if(chosen)saleSelection.Add(p.id);else saleSelection.Remove(p.id);}GUILayout.EndScrollView();
            if(GUILayout.Button("Выбрать всё"))foreach(var p in R.cargo.items)saleSelection.Add(p.id);
            var q=Rules.Quote(R,saleSelection);GUILayout.Label(q==null?"Выбери предметы":"К получению "+(q.amount+q.bonus)+" кр. · Реле: "+q.relays+"\nПогрузка: "+q.required.ToString("0.0")+" с");
            GUI.enabled=q!=null;if(GUILayout.Button("Начать передачу",GUILayout.Height(44)))StartTrade();GUI.enabled=true;
        }
        void HangarGUI(){
            GUI.Box(new Rect(8,8,344,46),"АНГАР · "+profile.credits+" кр.");if(GUI.Button(new Rect(14,14,42,32),"‹")){screen="home";previewRoot.gameObject.SetActive(false);return;}
            GUILayout.BeginArea(new Rect(15,370,330,260));
            var hull=Rules.Hulls[viewHull];GUILayout.Label(hull.name+" · "+hull.hp+" HP · "+hull.speed+" скорость");
            GUILayout.BeginHorizontal();if(GUILayout.Button("‹ Корпус")){viewHull=(viewHull+Rules.Hulls.Length-1)%Rules.Hulls.Length;Hangar();}if(GUILayout.Button("Корпус ›")){viewHull=(viewHull+1)%Rules.Hulls.Length;Hangar();}GUILayout.EndHorizontal();
            var labels=new[]{"Pulse","Rail","Tesla"};int selected=GUILayout.SelectionGrid(viewWeapon,labels,3);
            if(selected!=viewWeapon){viewWeapon=selected;Hangar();}
            string key=Rules.Weapons[viewWeapon];int cost=Rules.Prices[viewWeapon];bool owned=profile.owned.Contains(key);
            GUILayout.Label((owned?"В собственности":"Цена "+cost+" кр.")+" · "+(key=="rail"?"Пробой / 5 с":key=="tesla"?"Цепь / 6 с":"Штатное оружие"));
            if(GUILayout.Button("Испытать")){Beam(previewShip.position,previewShip.position+previewShip.forward*3,key=="tesla"?Color.cyan:new Color(.85f,.91f,.65f));Cue(key=="tesla"?"tesla-arc":key=="rail"?"rail-shot":"pulse-shot");}
            GUI.enabled=owned||profile.credits>=cost;
            if(GUILayout.Button(owned?"Установить сборку":"Купить и установить",GUILayout.Height(40)))Commit(()=>{if(!owned){profile.credits-=cost;profile.owned.Add(key);}profile.hull=hull.id;profile.weapon=key;},false);
            GUI.enabled=true;GUILayout.EndArea();
        }
        void OnApplicationPause(bool paused){if(paused&&profile!=null)ProfileStore.Write(profile);}
        void OnApplicationQuit(){if(profile!=null)ProfileStore.Write(profile);}
    }
}
