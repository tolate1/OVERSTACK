using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Overstack {
    // Migration vertical slice. Native GameObjects and C# simulation, not a WebView.
    // Native UI lives in the partial ExpeditionUI controller.
    public sealed partial class ExpeditionScene : MonoBehaviour {
        Profile profile;
        Expedition R=>profile?.run;
        Camera cam;
        Transform world,ship,crateBody,crateLid,merchant,dock,previewRoot,previewShip,relayMarker,arenaDeck;
        int activeBiome=-1;
        static readonly string[] BiomeKeys={"transit","thermal","bio","signal","cryo"};
        static readonly string[] BiomeNames={"Транзит","Термоблок","Биохранилище","Ретранслятор","Криокомплекс"};
        Light keyLight;
        readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
        AudioSource audioSource;
        readonly Dictionary<EnemyState,Transform> enemyViews=new Dictionary<EnemyState,Transform>();
        readonly Dictionary<ProjectileState,Transform> projectileViews=new Dictionary<ProjectileState,Transform>();
        readonly Dictionary<EnemyState,LineRenderer> warningViews=new Dictionary<EnemyState,LineRenderer>();
        readonly Dictionary<EnemyState,Transform> bossWarnings=new Dictionary<EnemyState,Transform>();
        Material fxMaterial,bulletMaterial;
        readonly Dictionary<MineState,Transform> mineViews=new Dictionary<MineState,Transform>();
        Transform turretView,escortView;
        readonly Dictionary<string,Transform> crateObjects=new Dictionary<string,Transform>();
        readonly Dictionary<string,string> cratePlacement=new Dictionary<string,string>();
        Transform transferItemView;
        Vector3 transferMeshOffset;
        string transferItemId;
        LineRenderer transferRail;
        Material metal,trim,glass,red,floor;
        string screen="home",message="",selectedId,selectedHold;
        readonly HashSet<string> saleSelection=new HashSet<string>();
        Vector2 moveTouch,touchPosition;
        float openingElapsed;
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
            profile=ProfileStore.Load();if(profile==null){message=ProfileStore.Error;screen="error";}else if(R!=null)CombatRules.Initialize(R);
            var cameraObject=new GameObject("Expedition Camera");cam=cameraObject.AddComponent<Camera>();cameraObject.AddComponent<AudioListener>();cam.orthographic=true;cam.orthographicSize=5.75f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.055f,.07f,.065f);cam.transform.SetPositionAndRotation(new Vector3(0,16,0),Quaternion.Euler(90,0,0));
            keyLight=new GameObject("Key light").AddComponent<Light>();keyLight.type=LightType.Directional;keyLight.intensity=1.25f;keyLight.shadows=LightShadows.Soft;keyLight.shadowStrength=.70f;keyLight.transform.rotation=Quaternion.Euler(50,-28,0);
            QualitySettings.shadows=ShadowQuality.All;QualitySettings.shadowDistance=30;
            RenderSettings.ambientLight=new Color(.43f,.47f,.44f);
            metal=Mat(new Color(.35f,.43f,.40f));trim=Mat(new Color(.67f,.66f,.49f));glass=Mat(new Color(.18f,.42f,.47f));red=Mat(new Color(.65f,.29f,.19f));floor=Mat(new Color(.16f,.20f,.19f));
            audioSource=gameObject.AddComponent<AudioSource>();audioSource.playOnAwake=false;
            fxMaterial=RuntimeMaterial("Effects","Sprites/Default",Color.white);bulletMaterial=Mat(new Color(.96f,.45f,.22f));
            BuildArena();if(profile!=null){viewHull=Math.Max(0,Array.FindIndex(Rules.Hulls,h=>h.id==profile.hull));viewWeapon=Math.Max(0,Array.IndexOf(Rules.Weapons,profile.weapon));}
        }
        Material RuntimeMaterial(string key,string shaderName,Color c){
            var template=Resources.Load<Material>("BuildSupport/"+key);
            var shader=template?template.shader:Shader.Find(shaderName);if(!shader)shader=Shader.Find("Unlit/Color");
            if(!shader)throw new InvalidOperationException("Required runtime shader is unavailable: "+shaderName);
            var m=template?new Material(template):new Material(shader);m.color=c;return m;
        }
        Material Mat(Color c)=>RuntimeMaterial("Surface","Standard",c);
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
            world=Group("Sector",transform,Vector3.zero);SetBiome(0);world.gameObject.SetActive(false);
        }
        void SetBiome(int index){
            index=Mathf.Clamp(index,0,BiomeKeys.Length-1);if(activeBiome==index&&arenaDeck)return;
            if(arenaDeck){arenaDeck.gameObject.SetActive(false);Destroy(arenaDeck.gameObject);}
            activeBiome=index;
            arenaDeck=MeshAsset("deck_"+BiomeKeys[index],world,Vector3.zero,1,new Vector3(7.5f,.12f,10.8f));
            if(arenaDeck.name.StartsWith("TEMP"))arenaDeck.position=Vector3.down*.10f;
        }
        static Vector3 Mount(string hull){
            // Exact source-authored mount positions; hull model scale .23.
            float y=hull=="tank"? .97f:hull=="striker"? .72f:hull=="vector"? .73f:hull=="frontier"? .84f:.81f;
            float z=hull=="tank"?-.10f:hull=="striker"?-.16f:hull=="vector"?-.20f:hull=="frontier"?-.48f:-.35f;
            return new Vector3(0,y,z)*.23f;
        }
        Transform CreateShip(Transform parent,string hull,string weapon){
            var t=Group("Player "+hull,parent,Vector3.zero);
            var body=MeshAsset("hull_"+hull,t,Vector3.zero,.23f,new Vector3(.66f,.29f,.78f));
            if(body.name.StartsWith("TEMP"))body.localPosition=Vector3.up*.16f;
            var mount=Group("Weapon mount",t,Mount(hull));
            var gun=MeshAsset("weapon_"+weapon,mount,Vector3.zero,.115f,new Vector3(.16f,.12f,.42f));
            gun.localRotation=Quaternion.Euler(0,-90,0);
            // Weapon-local source coordinates: +X is the barrel direction;
            // original Y maps to -Z in OBJ, then mount rotates -90 around Y.
            var points=weapon=="pulse"?new[]{new Vector3(1.82f,.77f,.33f),new Vector3(1.82f,.77f,-.33f)}:
                weapon=="tesla"?new[]{new Vector3(2.32f,.9f,.40f),new Vector3(2.32f,.9f,-.40f)}:
                new[]{new Vector3(2.65f,.875f,0)};
            for(int i=0;i<points.Length;i++)Group("Muzzle"+i,gun,points[i]);
            return t;
        }
        Transform[] Muzzles(Transform craft)=>craft==null?Array.Empty<Transform>():craft.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Muzzle",StringComparison.Ordinal)).ToArray();
        void SetCamera(){
            var safe=Screen.safeArea;if(safe.width<=0||safe.height<=0)safe=new Rect(0,0,Math.Max(1,Screen.width),Math.Max(1,Screen.height));
            float scale=Mathf.Min(safe.width/360f,safe.height/640f);
            float left=safe.center.x-180*scale,top=safe.center.y+320*scale;
            if(screen=="hangar"){
                cam.rect=new Rect((left+8*scale)/Screen.width,(top-365*scale)/Screen.height,344*scale/Screen.width,305*scale/Screen.height);
                cam.orthographicSize=2.15f;var center=Pos(0,1.3f,.42f);
                cam.transform.position=center+new Vector3(3.6f,4.2f,-4.8f);cam.transform.rotation=Quaternion.LookRotation(center-cam.transform.position);
            }else{
                // Keep the entire playable deck between the HUD and action controls.
                cam.rect=new Rect((left+8*scale)/Screen.width,(top-474*scale)/Screen.height,344*scale/Screen.width,390*scale/Screen.height);
                cam.orthographicSize=5.75f;cam.transform.SetPositionAndRotation(new Vector3(0,16,0),Quaternion.Euler(90,0,0));
                if(screen=="opening"){
                    float p=Mathf.SmoothStep(0,1,Mathf.Clamp01(openingElapsed/.30f));
                    var target=CratePosition();cam.transform.position=Vector3.Lerp(cam.transform.position,new Vector3(target.x,16,target.z-.25f),p);
                    cam.orthographicSize=Mathf.Lerp(5.75f,1.75f,p);
                }
            }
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
            foreach(var v in crateObjects.Values)if(v)Destroy(v.gameObject);crateObjects.Clear();cratePlacement.Clear();ClearTransferArt();
            if(relayMarker)Destroy(relayMarker.gameObject);
            foreach(var v in enemyViews.Values)if(v)Destroy(v.gameObject);enemyViews.Clear();
            foreach(var v in projectileViews.Values)if(v)Destroy(v.gameObject);projectileViews.Clear();
            foreach(var v in warningViews.Values)if(v)Destroy(v.gameObject);warningViews.Clear();
            foreach(var v in bossWarnings.Values)if(v)Destroy(v.gameObject);bossWarnings.Clear();
            foreach(var v in mineViews.Values)if(v)Destroy(v.gameObject);mineViews.Clear();
            if(turretView)Destroy(turretView.gameObject);if(escortView)Destroy(escortView.gameObject);turretView=null;escortView=null;
            if(ship)Destroy(ship.gameObject);if(crateBody)Destroy(crateBody.gameObject);if(crateLid)Destroy(crateLid.gameObject);if(merchant)Destroy(merchant.gameObject);if(dock)Destroy(dock.gameObject);
            if(R==null){world.gameObject.SetActive(false);return;}
            world.gameObject.SetActive(true);SetBiome((R.room-1)/4);
            ship=CreateShip(world,R.hull,R.weapon);ship.position=Pos(R.x,R.z);var facing=Pos(R.facingX,R.facingZ);if(facing.sqrMagnitude>.001f)ship.rotation=Quaternion.LookRotation(facing);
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
                    t=Group("Enemy "+e.kind,world,Pos(e.x,e.z));
                    float s=CombatRules.Enemies[e.kind].radius/25;
                    string key=e.kind=="boss"?"boss_"+Mathf.Clamp(e.bossIndex,0,11):"enemy_"+e.kind;
                    MeshAsset(key,t,Vector3.zero,e.kind=="boss"? .32f:s*.25f,new Vector3(s,.30f,s));
                    enemyViews[e]=t;
                }
                t.position=Pos(e.x,e.z);var direction=Pos(R.x-e.x,R.z-e.z);if(direction.sqrMagnitude>.001f)t.rotation=Quaternion.LookRotation(direction);
            }
            SyncCombatArt();SyncDeployables();
            if(ship)ship.position=Pos(R.x,R.z);
            if(crateBody){
                bool show=R.phase!="combat"||R.crate.opened||R.bonusActive;
                crateBody.gameObject.SetActive(show);if(crateLid)crateLid.gameObject.SetActive(show);
            }
            if(crateLid){
                float goal=R.crate.opened&&(screen!="opening"||openingElapsed>.15f)?1:0;
                lidPose=Mathf.MoveTowards(lidPose,goal,Time.unscaledDeltaTime*2.8f);
                float travel=R.crate.family=="supply"?2.28f:R.crate.family=="industrial"?2.48f:R.crate.family=="sealed"?2.96f:3.12f;
                crateLid.position=CratePosition()+Vector3.back*(travel*.84f*.28f*lidPose)+(crateLid.name.StartsWith("TEMP")?Vector3.up*.27f:Vector3.zero);
            }
            if(merchant)merchant.gameObject.SetActive(R.phase=="exit"&&R.trade==null||tradePending);
            if(dock)dock.gameObject.SetActive(tradePending);
            SyncCargoArt();SyncRelay();SyncTransferArt();
        }
        LineRenderer Line(string name,Transform parent,Color color,float width){
            var obj=new GameObject(name);obj.transform.SetParent(parent,false);var line=obj.AddComponent<LineRenderer>();
            line.useWorldSpace=true;line.sharedMaterial=fxMaterial;line.startColor=line.endColor=color;line.startWidth=line.endWidth=width;return line;
        }
        void CircleLine(Transform parent,string name,float x,float z,float radius,Color color,float width){
            var line=Line(name,parent,color,width);line.positionCount=49;
            for(int i=0;i<49;i++){float a=i*Mathf.PI*2/48;line.SetPosition(i,Pos(x+Mathf.Cos(a)*radius,z+Mathf.Sin(a)*radius,.045f));}
        }
        void DrawZone(Transform parent,AttackZone zone,Color color,float width){
            if(zone.kind=="lane"){
                var line=Line("Danger lane",parent,color,width);var direction=Pos(Mathf.Cos(zone.angle),Mathf.Sin(zone.angle));var side=Pos(-Mathf.Sin(zone.angle),Mathf.Cos(zone.angle))*zone.half;
                var start=Pos(zone.x,zone.z,.045f);var end=start+direction*zone.length;
                line.positionCount=5;line.SetPositions(new[]{start+side,end+side,end-side,start-side,start+side});
            }else{
                CircleLine(parent,"Danger boundary",zone.x,zone.z,zone.outer,color,width);
                if(zone.kind=="annulus")CircleLine(parent,"Safe inner boundary",zone.x,zone.z,zone.inner,color,width);
            }
        }
        void SyncBossWarnings(){
            foreach(var e in bossWarnings.Keys.Where(e=>!R.enemies.Contains(e)||e.wind<=0||e.hp<=0).ToArray()){if(bossWarnings[e])Destroy(bossWarnings[e].gameObject);bossWarnings.Remove(e);}
            foreach(var e in R.enemies.Where(e=>e.kind=="boss"&&e.wind>0&&e.hp>0)){
                if(!bossWarnings.TryGetValue(e,out var t)||!t){
                    t=Group("Boss tactical warning",world,Vector3.zero);bossWarnings[e]=t;
                    foreach(var z in BossTactics.Zones(R,e))DrawZone(t,z,new Color(1,.54f,.25f,.82f),.036f);
                }
                float q=1-Mathf.Clamp01(e.wind/Mathf.Max(.001f,e.windTotal));
                foreach(var line in t.GetComponentsInChildren<LineRenderer>()){
                    line.startColor=line.endColor=new Color(1,.46f+.2f*q,.22f,.55f+.4f*q);line.startWidth=line.endWidth=.027f+.025f*q;
                }
            }
        }
        void SyncCombatArt(){
            foreach(var p in projectileViews.Keys.Where(p=>!R.projectiles.Contains(p)).ToArray()){if(projectileViews[p])Destroy(projectileViews[p].gameObject);projectileViews.Remove(p);}
            foreach(var p in R.projectiles){
                if(!projectileViews.TryGetValue(p,out var t)||!t){t=Box("Hostile projectile",world,Pos(p.x,p.z,.28f),new Vector3(p.radius*1.4f,.12f,p.radius*2.7f),bulletMaterial);projectileViews[p]=t;}
                t.position=Pos(p.x,p.z,.28f);var dir=Pos(p.vx,p.vz);if(dir.sqrMagnitude>.001f)t.rotation=Quaternion.LookRotation(dir);
            }
            foreach(var e in warningViews.Keys.Where(e=>!R.enemies.Contains(e)||e.wind<=0).ToArray()){if(warningViews[e])Destroy(warningViews[e].gameObject);warningViews.Remove(e);}
            SyncBossWarnings();
            foreach(var e in R.enemies.Where(e=>e.kind!="boss"&&e.wind>0&&e.hp>0)){
                if(!warningViews.TryGetValue(e,out var line)||!line){line=Line("Attack telegraph",world,new Color(1,.48f,.23f,.78f),.035f);warningViews[e]=line;}
                if(e.kind=="mortar"||e.kind=="boss"&&e.bossIndex%4==2){
                    float radius=e.kind=="boss"?1.12f:.82f;line.positionCount=33;
                    for(int i=0;i<33;i++){float angle=i*Mathf.PI*2/32;line.SetPosition(i,Pos(e.aimX+Mathf.Cos(angle)*radius,e.aimZ+Mathf.Sin(angle)*radius,.045f));}
                }else{
                    var a=Pos(e.x,e.z,.045f);var aim=Pos(e.aimX,e.aimZ,.045f);var d=(aim-a).normalized;
                    line.positionCount=2;line.SetPosition(0,a);line.SetPosition(1,e.kind=="sniper"||e.kind=="turret"?a+d*9:e.kind=="ram"?a+d*2.35f:aim);
                }
            }
        }
        void SyncDeployables(){
            foreach(var m in mineViews.Keys.Where(m=>!R.mines.Contains(m)).ToArray()){if(mineViews[m])Destroy(mineViews[m].gameObject);mineViews.Remove(m);}
            foreach(var m in R.mines){
                if(!mineViews.TryGetValue(m,out var t)||!t){t=Group("Mine",world,Pos(m.x,m.z));Box("Mine base",t,Pos(0,0,.06f),new Vector3(.28f,.12f,.25f),metal);Box("Arming light",t,Pos(0,0,.14f),new Vector3(.09f,.035f,.09f),trim);mineViews[m]=t;}
                t.localScale=Vector3.one*(m.arm>0? .85f:1);
            }
            if(R.outpost!=null){
                if(!turretView){turretView=Group("Outpost",world,Vector3.zero);Box("Base",turretView,Pos(0,0,.10f),new Vector3(.39f,.20f,.39f),metal);Box("Barrel",turretView,Pos(0,.14f,.26f),new Vector3(.10f,.13f,.40f),trim);}
                turretView.position=Pos(R.outpost.x,R.outpost.z);
                var e=CombatRules.Targets(R,R.outpost.x,R.outpost.z,2.8f,1).FirstOrDefault();if(e!=null){var d=Pos(e.x-R.outpost.x,e.z-R.outpost.z);if(d.sqrMagnitude>.001f)turretView.rotation=Quaternion.LookRotation(d);}
            }else if(turretView){Destroy(turretView.gameObject);turretView=null;}
            if(R.Stacks("escort")>0){
                if(!escortView){escortView=Group("Escort",world,Vector3.zero);Box("Drone core",escortView,Pos(0,0,.4f),new Vector3(.23f,.16f,.31f),metal);for(int side=-1;side<=1;side+=2)Box("Drive",escortView,Pos(side*.15f,-.04f,.4f),new Vector3(.09f,.12f,.19f),glass);}
                var p=CombatSimulation.EscortPosition(R);escortView.position=Pos(p.x,p.z);
            }else if(escortView){Destroy(escortView.gameObject);escortView=null;}
        }
        // Fit the real mesh bounds to the rectangular storage footprint.
        // This keeps long/rotated parts inside the tray and seated on its floor.
        void FitCargoMesh(Transform t,Vector3 center,float width,float depth,float height){
            t.gameObject.SetActive(true);t.position=center;t.rotation=Quaternion.identity;t.localScale=Vector3.one;
            var rr=t.GetComponentsInChildren<Renderer>(true);if(rr.Length==0)return;
            Bounds BoundsOf(){var combined=rr[0].bounds;for(int k=1;k<rr.Length;k++)combined.Encapsulate(rr[k].bounds);return combined;}
            var b=BoundsOf();
            if((width>depth)!=(b.size.x>b.size.z)){t.rotation=Quaternion.Euler(0,90,0);b=BoundsOf();}
            float scale=Mathf.Min(width/Mathf.Max(.001f,b.size.x),depth/Mathf.Max(.001f,b.size.z),height/Mathf.Max(.001f,b.size.y));
            t.localScale=Vector3.one*scale;b=BoundsOf();
            t.position+=new Vector3(center.x-b.center.x,center.y-b.min.y,center.z-b.center.z);
        }
        void SyncCargoArt(){
            if(R?.crate==null||!crateBody)return;
            var h=R.crate.hold;
            foreach(var id in crateObjects.Keys.Where(id=>!h.items.Exists(p=>p.id==id)).ToArray()){
                if(crateObjects[id])Destroy(crateObjects[id].gameObject);crateObjects.Remove(id);cratePlacement.Remove(id);
            }
            float w=R.crate.family=="supply"?3:R.crate.family=="industrial"?3.55f:R.crate.family=="sealed"?3.6f:4.12f;
            float l=R.crate.family=="supply"?2.28f:R.crate.family=="industrial"?2.48f:R.crate.family=="sealed"?2.96f:3.12f;
            float cw=(w-.55f)*.28f/h.width,ch=(l-.55f)*.28f/h.height;
            foreach(var p in h.items){
                if(!crateObjects.TryGetValue(p.id,out var t)||!t){t=MeshAsset("item_"+p.kind,world,Vector3.zero,.10f,new Vector3(.10f,.06f,.10f));crateObjects[p.id]=t;cratePlacement.Remove(p.id);}
                string signature=p.x+":"+p.y+":"+p.w+":"+p.h;
                if(!cratePlacement.TryGetValue(p.id,out var last)||last!=signature){
                    var center=CratePosition()+Pos((p.x+p.w*.5f-h.width*.5f)*cw,(h.height*.5f-p.y-p.h*.5f)*ch,.118f);
                    FitCargoMesh(t,center,p.w*cw*.86f,p.h*ch*.86f,.16f);cratePlacement[p.id]=signature;
                }
                t.gameObject.SetActive(R.crate.opened&&lidPose>.66f&&R.crate.revealed.Contains(p.id));
            }
        }
        void ClearTransferArt(){
            if(transferItemView){transferItemView.gameObject.SetActive(false);Destroy(transferItemView.gameObject);}
            if(transferRail){transferRail.gameObject.SetActive(false);Destroy(transferRail.gameObject);}
            transferItemView=null;transferRail=null;transferItemId=null;
        }
        void SyncTransferArt(){
            if(!tradePending||R.trade.lines.Count==0){if(transferItemView||transferRail)ClearTransferArt();return;}
            var t=R.trade;var a=DockPosition()+Vector3.up*.12f;var b=TraderPosition()+Vector3.back*.08f+Vector3.up*.38f;
            if(!transferRail){transferRail=Line("Physical cargo handoff",world,Fade(Accent,.65f),.027f);transferRail.positionCount=2;transferRail.SetPositions(new[]{a,b});}
            transferRail.startColor=transferRail.endColor=t.Blocked?new Color(.92f,.40f,.25f,.55f):new Color(.70f,.89f,.58f,.72f);
            float progress=Mathf.Clamp01(t.held/t.required)*t.lines.Count;
            int index=Mathf.Min(t.lines.Count-1,Mathf.FloorToInt(progress));
            var item=t.lines[index];
            if(transferItemId!=item.id||!transferItemView){
                if(transferItemView){transferItemView.gameObject.SetActive(false);Destroy(transferItemView.gameObject);}
                transferItemView=MeshAsset("item_"+item.kind,world,a,.12f,new Vector3(.18f,.13f,.18f));
                // Transfer uses the immutable sold IDs, not the entire hold.
                FitCargoMesh(transferItemView,a,.44f,.44f,.23f);transferMeshOffset=transferItemView.position-a;
                transferItemId=item.id;
            }
            float p=Mathf.Clamp01(progress-index);
            var position=Vector3.Lerp(a,b,Mathf.SmoothStep(0,1,p))+Vector3.up*(Mathf.Sin(p*Mathf.PI)*.17f);
            transferItemView.position=position+transferMeshOffset;transferItemView.gameObject.SetActive(progress<t.lines.Count);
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
            R.room=room;R.trade=null;R.x=0;R.z=-3.4f;R.crate=Rules.Generate(R.seed,room);
            R.bonusUsed=false;R.supplyVisited=false;R.repaired=false;R.supply.Clear();R.offered.Clear();
            CombatRules.Begin(R,false);
        }
        void Spawn(string kind,float x,float z,float hp){var e=CombatRules.Spawn(R,kind,x,z);e.hp=e.maxHp=hp;}
        void Next(){
            if(R.phase!="exit"||tradePending)return;
            if(Commit(()=>{int n=Rules.NextRoom(R.room);if(n==0){R.phase="complete";R.enemies.Clear();R.projectiles.Clear();}else Enter(n); })){screen=R.phase=="complete"?"debrief":"world";Rebuild();}
        }
        void Bonus(){
            if(R.phase!="exit"||tradePending||R.bonusUsed||R.room==16)return;
            if(Commit(()=>{R.bonusUsed=true;CombatRules.Begin(R,true);})){screen="world";SyncViews();}
        }
        void OpenSupply(){
            if(R.phase!="exit"||tradePending||R.room%4!=2)return;
            if(!R.supplyVisited&&!Commit(()=>CombatRules.PrepareSupply(R)))return;
            screen="supply";
        }
        void ChooseReward(string id){
            if(R.phase!="reward"||!R.offered.Contains(id))return;
            if(Commit(()=>CombatRules.TakeReward(R,id))){screen="world";Cue("ui-confirm");}
        }
        void ResumeRun(){
            screen=R.phase=="reward"?"reward":R.phase=="dead"||R.phase=="complete"?"debrief":"world";Rebuild();
        }
        Vector2 Movement(){
            float x=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
            float z=(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0);
            if(Input.touchCount>0){
                foreach(var t in Input.touches){
                    if(t.phase==TouchPhase.Began&&cam.pixelRect.Contains(t.position)&&touchId<0&&!(EventSystem.current!=null&&EventSystem.current.IsPointerOverGameObject(t.fingerId))){touchId=t.fingerId;moveTouch=touchPosition=t.position;}
                    if(t.fingerId!=touchId)continue;
                    if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled){touchId=-1;break;}
                    touchPosition=t.position;var d=Vector2.ClampMagnitude((t.position-moveTouch)/Mathf.Max(28,Screen.height*.07f),1);x=d.x;z=d.y;
                }
            }else touchId=-1;
            return Vector2.ClampMagnitude(new Vector2(x,z),1);
        }
        void Beam(Vector3 a,Vector3 b,Color color){
            var line=Line("Shot",transform,color,.045f);line.positionCount=2;line.SetPositions(new[]{a+Vector3.up*.35f,b+Vector3.up*.35f});Destroy(line.gameObject,.15f);
        }
        bool MountedDischarge(float x,float z,float tx,float tz,string kind,Color color){
            if(!ship||R==null||CombatRules.Distance(x,z,R.x,R.z)>.001f)return false;
            bool special=kind=="rail"&&R.weapon=="rail"||kind=="tesla"&&R.weapon=="tesla";
            if(!special&&!(R.weapon=="pulse"&&(kind=="shot"||kind=="crit")))return false;
            var mount=ship.Find("Weapon mount");if(!mount)return false;
            var direction=Pos(tx-x,tz-z);if(direction.sqrMagnitude<.0001f)return false;
            mount.rotation=Quaternion.LookRotation(direction);
            foreach(var muzzle in Muzzles(ship)){
                var line=Line("Mounted discharge",world,color,kind=="rail"? .07f:.035f);
                Vector3 a=muzzle.position,b=Pos(tx,tz,.28f);
                if(kind=="tesla"){line.positionCount=7;for(int i=0;i<7;i++)line.SetPosition(i,Vector3.Lerp(a,b,i/6f)+(i==0||i==6?Vector3.zero:mount.right*(i%2==0? .07f:-.07f)));}
                else{line.positionCount=2;line.SetPositions(new[]{a,b});}
                Destroy(line.gameObject,kind=="tesla"? .25f:.14f);
            }
            return true;
        }
        void CombatFx(float x,float z,float tx,float tz,string kind){
            Color color=kind=="enemy"||kind=="ram"||kind=="mortar"?new Color(.95f,.42f,.28f):kind=="spark"||kind=="tesla"||kind=="reflect"?new Color(.52f,.8f,.94f):kind=="storm"||kind=="bounce"?new Color(.74f,.60f,.96f):new Color(.82f,.91f,.64f);
            if(kind=="boss-disk"||kind=="boss-ring"){
                var t=Group("Boss impact",world,Vector3.zero);
                CircleLine(t,"Shockwave",x,z,tx,new Color(1,.58f,.26f),.095f);
                if(kind=="boss-ring")CircleLine(t,"Inner shockwave",x,z,tz,new Color(1,.64f,.35f),.065f);
                Destroy(t.gameObject,.38f);
            }else if(kind=="boss-lane"){
                var line=Line("Boss lane discharge",world,new Color(1,.68f,.38f),.22f);
                line.positionCount=2;line.SetPositions(new[]{Pos(x,z,.12f),Pos(tx,tz,.12f)});Destroy(line.gameObject,.28f);
            }else if(kind=="phase"){
                var t=Group("Boss phase transition",world,Vector3.zero);CircleLine(t,"Phase ring",x,z,1.3f,new Color(1,.66f,.29f),.10f);Destroy(t.gameObject,.55f);
            }else if(kind=="kill"||kind=="mortar"||kind=="heal"||kind=="mine"){
                var line=Line(kind,transform,color,.045f);line.positionCount=25;
                float radius=kind=="mortar" ? .82f:kind=="mine"?1.12f:kind=="heal" ? .35f:.23f;
                for(int i=0;i<25;i++){float a=i*Mathf.PI*2/24;line.SetPosition(i,Pos(x+Mathf.Cos(a)*radius,z+Mathf.Sin(a)*radius,.25f));}Destroy(line.gameObject,.28f);
            }else if(!MountedDischarge(x,z,tx,tz,kind,color))Beam(Pos(x,z),Pos(tx,tz),color);
            if(kind=="shot"||kind=="crit")Cue("pulse-shot",.45f);
            else if(kind=="rail")Cue("rail-shot",.6f);
            else if(kind=="tesla")Cue("tesla-arc",.45f);
        }
        void Fight(float dt){
            if(R.phase!="combat"&&!tradePending)return;
            CombatSimulation.Tick(R,dt,CombatFx);
            if(R.hp<=0){R.hp=0;R.phase="dead";screen="debrief";ProfileStore.Write(profile);return;}
            if(R.phase=="combat"&&R.enemies.Count==0&&R.reserve.Count==0){
                if(Commit(()=>CombatRules.Clear(R)))screen="reward";
            }
        }
        void Dash(){
            if(R==null||screen!="world"||(R.phase!="combat"&&!tradePending))return;
            CombatSimulation.Dash(R,CombatFx);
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
                bool settled=Rules.Settle(profile);if(settled){R.projectiles.Clear();R.mines.Clear();R.outpost=null;}
                if(settled&&ProfileStore.Write(profile)){screen="receipt";message="";Cue("sale-transfer");}else{profile=old;screen="settleError";message=ProfileStore.Error??"Расчёт отклонён.";Rebuild();}
            }
        }
        void OpenCrate(){
            if(R==null||screen!="world"||R.phase!="exit"||tradePending||!Near(CratePosition(),1.18f))return;
            bool first=!R.crate.opened;
            if(first){if(!Commit(()=>R.crate.opened=true))return;Cue("crate-open");}
            NativeCancelDrag();selectedId=null;selectedHold=null;uiRevealAnimation.Clear();uiDirty=true;
            screen=first?"opening":"cargo";openingElapsed=0;revealClock=.18f;
        }
        void Reveal(bool all){
            if(R==null||screen!="cargo"||!R.crate.opened||tradePending||uiDragItem!=null)return;
            var unknown=R.crate.hold.items.Where(p=>!R.crate.revealed.Contains(p.id)).ToList();if(unknown.Count==0)return;
            var next=(all?unknown:unknown.Take(1)).Select(p=>p.id).ToArray();
            if(Commit(()=>R.crate.revealed.AddRange(next))){
                foreach(string id in next)uiRevealAnimation.Add(id);uiDirty=true;
                revealClock=all?0:new[]{.21f,.28f,.39f,.54f}[unknown[0].rarity];Cue("loot-reveal",.5f);
            }else revealClock=2;
        }
        void Update(){
            if(cam==null)return;SetCamera();
            if(screen=="opening"&&R!=null){openingElapsed+=Time.unscaledDeltaTime;SyncViews();if(openingElapsed>=.72f){screen="cargo";revealClock=.18f;uiDirty=true;}return;}
            if(screen=="cargo"&&R!=null){if(uiDragItem==null){revealClock-=Time.unscaledDeltaTime;if(revealClock<=0){revealClock=.25f;Reveal(false);}}SyncViews();return;}
            if(screen=="hangar"&&previewShip){previewAngle+=Time.deltaTime*15;previewShip.rotation=Quaternion.Euler(0,previewAngle,0);return;}
            if(screen!="world"||R==null)return;
            float dt=Math.Min(Time.deltaTime,.05f);R.dashClock=Math.Max(0,R.dashClock-dt);
            var m=Movement();float speed=CombatRules.Speed(R);
            if(m.sqrMagnitude>.01f){var facing=m.normalized;R.facingX=facing.x;R.facingZ=facing.y;}
            if(Input.GetKeyDown(KeyCode.Space))Dash();
            R.x=Mathf.Clamp(R.x+m.x*speed*dt,-3.35f,3.35f);R.z=Mathf.Clamp(R.z+m.y*speed*dt,-4.85f,4.85f);if(m.sqrMagnitude>.01f)ship.rotation=Quaternion.LookRotation(Pos(m.x,m.y));
            if(ship)ship.position=Pos(R.x,R.z);
            Fight(dt);if(R.phase!="dead")AdvanceTrade(dt);SyncViews();
            if(Input.GetKeyDown(KeyCode.E)&&R.phase=="exit"&&!tradePending){if(Rules.Buyer(R.room)!=null&&R.trade==null&&Near(TraderPosition(),1.5f))OpenTrade();else OpenCrate();}
            if(screen=="world"&&Input.GetKeyDown(KeyCode.Escape)){screen="pause";ProfileStore.Write(profile);}
            saveClock+=dt;if(saveClock>=3){saveClock=0;ProfileStore.Write(profile);}
        }
        void OpenTrade(){if(R==null||screen!="world"||R.phase!="exit"||tradePending||R.trade!=null||Rules.Buyer(R.room)==null||!Near(TraderPosition(),1.5f))return;saleSelection.Clear();screen="trade";uiDirty=true;}
        void StartTrade(){
            if(screen!="trade"||R==null||R.phase!="exit"||tradePending)return;
            var t=Rules.Quote(R,saleSelection);if(t==null)return;
            if(Commit(()=>{R.trade=t;R.enemies.Clear();R.projectiles.Clear();R.mines.Clear();R.outpost=null;R.reserve.Clear();R.encounter="trade466";if(t.relays>0){Spawn("dart",0,3.6f,20+R.room*3);if(t.relays==2)Spawn("ram",-2,3.3f,25+R.room*3);}})){screen="world";SyncViews();}
        }
        void AbortTrade(){if(!tradePending)return;if(Commit(()=>{R.trade.aborted=true;R.trade.done=true;R.enemies.Clear();R.projectiles.Clear();R.mines.Clear();R.outpost=null;R.phase="exit";})){screen="world";SyncViews();}}
        void Hangar(){
            screen="hangar";world.gameObject.SetActive(false);
            if(!previewRoot){previewRoot=Group("Hangar",transform,Vector3.zero);MeshAsset("hangar",previewRoot,Vector3.zero,1,new Vector3(7.5f,.12f,10.8f));}
            previewRoot.gameObject.SetActive(true);if(previewShip)Destroy(previewShip.gameObject);previewShip=CreateShip(previewRoot,Rules.Hulls[viewHull].id,Rules.Weapons[viewWeapon]);previewShip.position=Pos(0,1.3f,.25f);previewShip.localScale=Vector3.one*2.7f;previewShip.rotation=Quaternion.Euler(0,previewAngle,0);SetCamera();
        }
        void Move(string destination,int x=-1,int y=-1,bool rotate=false){
            if(R==null||tradePending||(screen!="cargo"&&screen!="cargoOnly")||selectedHold==null||(destination!="crate"&&destination!="cargo")||(screen=="cargoOnly"&&(selectedHold!="cargo"||destination!="cargo")))return;
            var from=selectedHold=="crate"?R.crate.hold:R.cargo;var to=destination=="crate"?R.crate.hold:R.cargo;
            var id=selectedId;if(id==null)return;
            if(selectedHold=="crate"&&!R.crate.revealed.Contains(id))return;
            var old=ProfileStore.Copy(profile);
            if(!Hold.Transfer(from,to,id,x,y,rotate)){message="Нет свободного места.";return;}
            if(destination=="crate"&&!R.crate.revealed.Contains(id))R.crate.revealed.Add(id);
            if(!ProfileStore.Write(profile)){profile=old;message=ProfileStore.Error;Rebuild();return;}
            selectedHold=destination;message="";uiDirty=true;Cue("loot-place",.5f);
        }
        void PreviewFire(string weapon){
            var muzzles=Muzzles(previewShip);
            foreach(var muzzle in muzzles){
                var a=muzzle.position;var b=a+previewShip.forward*(weapon=="rail"?3.0f:2.1f);
                var color=weapon=="tesla"?new Color(.43f,.85f,1):new Color(.90f,.94f,.66f);
                var line=Line("Preview discharge",previewRoot,color,weapon=="rail"? .10f:.055f);
                if(weapon=="tesla"){line.positionCount=7;for(int i=0;i<7;i++)line.SetPosition(i,Vector3.Lerp(a,b,i/6f)+(i==0||i==6?Vector3.zero:previewShip.right*(i%2==0? .09f:-.09f)));}
                else{line.positionCount=2;line.SetPositions(new[]{a,b});}Destroy(line.gameObject,weapon=="tesla"? .45f:.20f);
            }
            Cue(weapon=="tesla"?"tesla-arc":weapon=="rail"?"rail-shot":"pulse-shot");
        }
        void OnApplicationFocus(bool focused){if(!focused){NativeCancelDrag();touchId=-1;uiDirty=true;}}
        void OnApplicationPause(bool paused){if(paused){NativeCancelDrag();touchId=-1;uiDirty=true;if(profile!=null)ProfileStore.Write(profile);}}
        void OnApplicationQuit(){if(profile!=null)ProfileStore.Write(profile);}
    }
}
