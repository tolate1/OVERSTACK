using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Overstack {
    public partial class ExpeditionGame {
        // Source: 5.08 draw() in 019.part, artLight(), smokeArt454()/paintSmoke454().
        // All dimensions in original screen pixels / 50; no combat RNG changes.
        sealed class NativeFX {
            public Node3D root;
            public float age,life;
            public int priority;
            public string group;
            public Action<float,float> update;
        }
        readonly List<NativeFX> nativeFX=new();
        readonly Dictionary<int,MeshInstance3D> actorLights=new();
        MeshInstance3D playerLight,incomingTrace;
        readonly Dictionary<ProjectileState,MeshInstance3D> projectileLights=new();
        const int ProjectileLightCapacity=28;
        const int FXCapacity=100;
        static Vector3 FloorPoint(Vector3 v)=>new(v.X,0,v.Z);
        static Color Fade(Color c,float a)=>new(c.R,c.G,c.B,c.A*Mathf.Clamp(a,0,1));
        static void SetFXAlpha(MeshInstance3D mesh,float a){
            var m=(StandardMaterial3D)mesh.MaterialOverride;m.AlbedoColor=new Color(1,1,1,Mathf.Clamp(a,0,1));
        }
        Node3D FXRoot(string name){var n=new Node3D{Name=name};world.AddChild(n);return n;}
        void AddNativeFX(Node3D root,string group,float life,int priority,Action<float,float> update){
            int limit=group=="smoke"?6:group=="wreck"?12:group=="hit"?24:group=="beam"?28:100;
            var matching=nativeFX.Where(e=>e.group==group).ToArray();
            NativeFX victim=null;
            if(matching.Length>=limit){victim=matching.FirstOrDefault(e=>e.priority<=priority);if(victim==null){Remove(root);return;}}
            else if(nativeFX.Count>=FXCapacity){victim=nativeFX.FirstOrDefault(e=>e.priority<priority);if(victim==null){Remove(root);return;}}
            if(victim!=null){Remove(victim.root);nativeFX.Remove(victim);}
            update(0,1);
            nativeFX.Add(new NativeFX{root=root,group=group,life=life,priority=priority,update=update});
        }
        void AdvanceNativeFX(float dt){
            for(int i=nativeFX.Count-1;i>=0;i--){
                var e=nativeFX[i];
                if(!GodotObject.IsInstanceValid(e.root)){nativeFX.RemoveAt(i);continue;}
                e.age=Math.Min(e.life,e.age+Math.Max(0,dt));
                float p=e.age/e.life;
                if(p>=1){Remove(e.root);nativeFX.RemoveAt(i);continue;}
                e.update(p,1-p);
            }
        }
        void ResetNativeFX(){nativeFX.Clear();actorLights.Clear();projectileLights.Clear();playerLight=incomingTrace=null;}
        static void FXVert(SurfaceTool t,Vector3 p,Color c){t.SetColor(c);t.AddVertex(p);}
        static void Strip(SurfaceTool t,Vector3 a,Vector3 b,float width,Color ca,Color cb){
            a=FloorPoint(a);b=FloorPoint(b);
            var d=b-a;if(d.LengthSquared()<.0000001f)return;
            var n=new Vector3(-d.Z,0,d.X).Normalized()*width*.5f;
            FXVert(t,a+n,ca);FXVert(t,a-n,ca);FXVert(t,b-n,cb);
            FXVert(t,a+n,ca);FXVert(t,b-n,cb);FXVert(t,b+n,cb);
        }
        static void Disc(SurfaceTool t,Vector3 center,float r,Color color,int steps=32){
            center=FloorPoint(center);
            for(int i=0;i<steps;i++){
                float a=i*Mathf.Tau/steps,b=(i+1)*Mathf.Tau/steps;
                FXVert(t,center,color);FXVert(t,center+new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r),color);
                FXVert(t,center+new Vector3(Mathf.Cos(b)*r,0,Mathf.Sin(b)*r),color);
            }
        }
        static void Ring(SurfaceTool t,float r,float width,Color color){
            float outer=r+width*.5f,inner=Math.Max(0,r-width*.5f);
            for(int i=0;i<64;i++){
                float a=i*Mathf.Tau/64,b=(i+1)*Mathf.Tau/64;
                Vector3 A(float radius,float angle)=>new(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
                var ai=A(inner,a);var ao=A(outer,a);var bi=A(inner,b);var bo=A(outer,b);
                FXVert(t,ai,color);FXVert(t,ao,color);FXVert(t,bo,color);FXVert(t,ai,color);FXVert(t,bo,color);FXVert(t,bi,color);
            }
        }
        MeshInstance3D FXLight(Node3D parent,string name,string color,float radius,Vector3 pos,int layer=-6){
            var n=OriginalPlane(parent,name,"fx_light_"+color,2*radius,2*radius,new Vector2(.5f,.5f),.005f,layer);
            n.Position=FloorPoint(pos)+Vector3.Up*.005f;
            // Additive GPU blend approximates original Canvas screen blend.
            ((StandardMaterial3D)n.MaterialOverride).BlendMode=BaseMaterial3D.BlendModeEnum.Add;
            return n;
        }
        void SyncActorLights(){
            bool active=R.phase=="combat"||R.phase=="reward"||Pending;
            if(!GodotObject.IsInstanceValid(playerLight))playerLight=FXLight(world,"PlayerLight","blue",.8f,Vector3.Zero);
            playerLight.Visible=active;
            playerLight.Position=P(R.x-R.facingX*.26f,R.z-R.facingZ*.26f,.005f);
            SetFXAlpha(playerLight,.35f);
            var list=R.enemies.Take(16).ToArray();
            foreach(int id in actorLights.Keys.Where(id=>!list.Any(e=>e.id==id)).ToArray()){Remove(actorLights[id]);actorLights.Remove(id);}
            foreach(var e in list){
                if(!actorLights.TryGetValue(e.id,out var n)){n=FXLight(world,"ActorLight","warm",(e.kind=="boss"?52:19)/ArtPixelsPerUnit,Vector3.Zero);actorLights[e.id]=n;}
                n.Position=P(e.x,e.z,.005f);n.Visible=active;SetFXAlpha(n,e.wind>0?.58f:.19f);
            }
            SyncProjectileLights(active);
            SyncIncomingTrace();
        }
        // 019.part artLights: at most 28 projectile floor lights, radius 12px, alpha .46.
        void SyncProjectileLights(bool active){
            var list=active?R.projectiles.Take(ProjectileLightCapacity).ToArray():Array.Empty<ProjectileState>();
            foreach(var p in projectileLights.Keys.Where(p=>!list.Contains(p)).ToArray()){
                Remove(projectileLights[p]);projectileLights.Remove(p);
            }
            foreach(var p in list){
                if(!projectileLights.TryGetValue(p,out var light)){
                    light=FXLight(world,"ProjectileLight","warm",12/ArtPixelsPerUnit,Vector3.Zero);
                    projectileLights[p]=light;SetFXAlpha(light,.46f);
                }
                light.Position=P(p.x,p.z,.005f);
            }
        }
        // Reference draw(): first threatening projectile, look ahead .38 seconds,
        // 14px closest approach; no trace while the player is invulnerable.
        static bool IncomingSegment(Expedition r,out Vector3 start,out Vector3 end){
            start=end=Vector3.Zero;
            if(r.phase!="combat"||r.invulnerability>0)return false;
            foreach(var p in r.projectiles){
                if(p.life<=0)continue;
                float vv=p.vx*p.vx+p.vz*p.vz;
                float t=Math.Clamp(((r.x-p.x)*p.vx+(r.z-p.z)*p.vz)/Math.Max(1f/(ArtPixelsPerUnit*ArtPixelsPerUnit),vv),0,Math.Min(.38f,p.life));
                var a=P(p.x,p.z);var b=P(p.x+p.vx*t,p.z+p.vz*t);
                if(CombatRules.Distance(r.x,r.z,b.X,b.Z)>=14/ArtPixelsPerUnit)continue;
                if(a.DistanceTo(b)<.001f)return false;
                start=a;end=b;return true;
            }
            return false;
        }
        void SyncIncomingTrace(){
            if(!IncomingSegment(R,out var a,out var b)){
                if(GodotObject.IsInstanceValid(incomingTrace))incomingTrace.Visible=false;
                return;
            }
            if(!GodotObject.IsInstanceValid(incomingTrace)){
                incomingTrace=GradientMesh(world,"IncomingProjectileTrace",t=>Strip(t,Vector3.Zero,Vector3.Back,2.4f/ArtPixelsPerUnit,new Color("#ffb18ccc"),new Color("#ff846000")),.29f,3);
            }
            var d=b-a;incomingTrace.Visible=true;
            incomingTrace.Position=a+Vector3.Up*.29f;
            incomingTrace.Rotation=new Vector3(0,Mathf.Atan2(d.X,d.Z),0);
            incomingTrace.Scale=new Vector3(1,1,d.Length());
        }
        MeshInstance3D BuildOriginalProjectile(ProjectileState p){
            // Exact source tail times .085/.025s, original 5/2.2px widths,
            // 2.8px head, 0/.7/1 gradient stops. No rectangular GLB bullets.
            var velocity=new Vector3(p.vx,0,p.vz);
            float speed=velocity.Length();
            var mesh=GradientMesh(world,"OriginalProjectile",t=>{
                var tail=new Vector3(0,0,-speed*.085f);var middle=tail*.3f;
                var c0=new Color("#ff553300");var c1=new Color("#ff673b88");var c2=new Color("#ffad78");
                Strip(t,tail,middle,5/ArtPixelsPerUnit,c0,c1);
                Strip(t,middle,Vector3.Zero,5/ArtPixelsPerUnit,c1,c2);
                Strip(t,new Vector3(0,0,-speed*.025f),Vector3.Zero,2.2f/ArtPixelsPerUnit,new Color("#fff0cc"),new Color("#fff0cc"));
                Disc(t,Vector3.Zero,2.8f/ArtPixelsPerUnit,new Color("#fff0cf"));
            },.28f,2);
            return mesh;
        }
        void OriginalBeam(Vector3 a,Vector3 b,string kind){
            a=FloorPoint(a);b=FloorPoint(b);var d=b-a;float len=d.Length();if(len<.001f)return;
            var u=d/len;var n=new Vector3(-u.Z,0,u.X);
            var root=FXRoot("OriginalBeam_"+kind);
            bool rail=kind=="rail",bolt=kind=="tesla"||kind=="spark"||kind=="storm"||kind=="reflect",shot=kind=="shot"||kind=="crit";
            bool heavy=R.hull=="tank",fast=R.hull=="striker";
            float life=rail?.22f:bolt?.23f:shot?.15f:.19f;
            var mesh=GradientMesh(root,"Trace",t=>{
                if(rail){
                    Strip(t,a,b,12/ArtPixelsPerUnit,new Color("#ffb77948"),new Color("#ffb77948"));
                    Strip(t,a,b,4/ArtPixelsPerUnit,new Color("#ffdbab"),new Color("#ffdbab"));
                    Strip(t,a,b,1.5f/ArtPixelsPerUnit,new Color("#fff6df"),new Color("#fff6df"));
                }else if(bolt){
                    var color=new Color(kind=="storm"?"#c4b8ff":"#8ff3f1");var prev=a;
                    for(int i=1;i<=5;i++){
                        var p=a+d*(i/5f);if(i<5)p+=n*((i%2==1?1:-1)*Math.Min(.14f,len*.07f));
                        Strip(t,prev,p,.10f,Fade(color,.27f),Fade(color,.27f));
                        Strip(t,prev,p,.036f,color,color);prev=p;
                    }
                    Disc(t,b,.06f,new Color("#e6fff4"));
                }else if(shot){
                    float start=Math.Min(.26f,len*.35f),end=Math.Max(start,len-.06f);var p=a+u*start;var q=a+u*end;
                    var glow=new Color(fast?"#b7e9e935":"#e3d99e35");var core=new Color(fast?"#daf5ef":"#f3e7ad");
                    Strip(t,p,q,(heavy?8:fast?3:5)/ArtPixelsPerUnit,glow,glow);
                    Strip(t,p,q,(heavy?2.8f:fast?1.1f:1.6f)/ArtPixelsPerUnit,core,core);
                    Disc(t,p,3.8f/ArtPixelsPerUnit,new Color("#fff2b7"));Disc(t,b,.07f,new Color("#fff1c7"));
                }else{
                    var color=new Color(kind=="enemy"||kind=="ram"?"#ee875d":kind=="heal"?"#c3f5e2":"#d4f5c2");
                    Strip(t,a,b,.048f,color,color);
                }
            },.30f,3);
            var startLight=shot?FXLight(root,"MuzzleLight","gold",.46f,a):null;
            var endLight=shot?FXLight(root,"ImpactLight","gold",.50f,b):null;
            AddNativeFX(root,"beam",life,rail?3:2,(p,left)=>{
                SetFXAlpha(mesh,Math.Min(1,left*life*5));
                if(startLight!=null){SetFXAlpha(startLight,Math.Min(.6f,left*life*4));SetFXAlpha(endLight,Math.Min(.7f,left*life*5));}
            });
        }
        void OriginalSmoke(Vector3 center,float radius,float life,float angle){
            var root=FXRoot("OriginalSmoke");
            var n=OriginalPlane(root,"Smoke","fx_smoke",2,2,new Vector2(.5f,.5f),.12f,1);
            AddNativeFX(root,"smoke",life,1,(p,left)=>{
                float d=radius*(.18f+p*.35f),sz=radius*(.9f+p*.65f);
                n.Position=FloorPoint(center)+new Vector3(Mathf.Cos(angle)*d,.12f,Mathf.Sin(angle)*d+p*.14f);
                n.Scale=new Vector3(sz,1,sz);SetFXAlpha(n,Mathf.Sin(Mathf.Pi*p)*.52f);
            });
        }
        void OriginalKill(Vector3 center,float radius,bool boss){
            var root=FXRoot("OriginalKill");root.Position=FloorPoint(center);
            float full=radius+.34f;
            var ring=GradientMesh(root,"ExpandingRing",t=>{
                Ring(t,full,1.7f/ArtPixelsPerUnit,new Color("#ffbb7f"));
                Disc(t,Vector3.Zero,full*.66f,new Color("#ffb07122"));
            },.20f,2);
            var sparks=GradientMesh(root,"RadialSparks",t=>{
                int count=boss?10:5;
                for(int i=0;i<count;i++){
                    float a=i*Mathf.Tau/count+(-center.X*50+180)*.07f;
                    var u=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    Strip(t,u*full*.5f,u*(full*.5f+.10f),.034f,new Color("#ffdfaf"),new Color("#ffdfaf"));
                }
            },.22f,3);
            var light=FXLight(root,"KillLight","warm",(boss?80:47)/ArtPixelsPerUnit,Vector3.Zero);
            AddNativeFX(root,"hit",.34f,boss?5:3,(p,left)=>{
                float size=.38f+.62f*p;
                ring.Scale=new Vector3(size,1,size);
                float s=size*(1+1.3f*p);sparks.Scale=new Vector3(s,1,s);
                SetFXAlpha(ring,Math.Min(1,left*.34f*5));SetFXAlpha(sparks,Math.Min(1,left*.34f*5));SetFXAlpha(light,Math.Min(.8f,left*.34f*2.7f));
            });
            if(boss)OriginalSmoke(center,radius,1.1f,0);
        }
        void OriginalWreck(EnemyState e){
            if(!originalEnemyVisuals.TryGetValue(e.id,out var visual))return;
            var root=FXRoot("OriginalWreck");root.Position=P(e.x,e.z,.02f);
            var size=visual.body.GetAabb().Size;
            var wreck=OriginalPlane(root,"Wreck",EnemyAtlas(e,Math.Max(0,visual.armor)),size.X,size.Z,new Vector2(.5f,.5f),.015f,-3);
            SetPoseMaterial(wreck,OriginalTexture(EnemyAtlas(e,Math.Max(0,visual.armor))),visual.pose);
            root.Rotation=visual.pivot.Rotation;
            var mat=(StandardMaterial3D)wreck.MaterialOverride;
            float life=e.kind=="boss"?1.1f:.72f;
            // Original wreck duration and pose, approximate darkening/dispersal
            // until the original layered fragment renderer is ported.
            AddNativeFX(root,"wreck",life,3,(p,left)=>{
                mat.AlbedoColor=new Color(.40f,.35f,.31f,left*.88f);
                wreck.Scale=new Vector3(1+.15f*p,1,1+.15f*p);
            });
        }
        void OriginalDash(Vector3 a,Vector3 b){
            var root=FXRoot("OriginalDash");
            var trace=GradientMesh(root,"DashTrace",t=>{
                Strip(t,a,b,.24f,new Color("#9eebd34d"),new Color("#9eebd34d"));
                Strip(t,a,b,.04f,new Color("#e1fff1a0"),new Color("#e1fff1a0"));
            },.16f,1);
            var ring=GradientMesh(root,"DashRing",t=>Ring(t,.70f,.03f,new Color("#d7f4df")),.17f,2);
            ring.Position=FloorPoint(b)+Vector3.Up*.17f;
            AddNativeFX(root,"hit",.3f,3,(p,left)=>{
                SetFXAlpha(trace,Math.Min(1,left*1.5f));SetFXAlpha(ring,left);
                ring.Scale=new Vector3(.70f+.30f*p,1,.70f+.30f*p);
            });
        }
        void OriginalHitNumber(Vector3 pos,float damage,bool critical){
            if(damage<=0)return;
            var root=FXRoot("DamageNumber");root.Position=FloorPoint(pos);
            var label=new Label3D{
                Text=Mathf.RoundToInt(damage)+(critical?"!":""),FontSize=critical?34:28,PixelSize=.01f,
                Modulate=new Color(critical?"#ffe09c":"#f0efd4"),OutlineModulate=new Color("#101416"),OutlineSize=6,
                Billboard=BaseMaterial3D.BillboardModeEnum.Enabled,NoDepthTest=true
            };
            root.AddChild(label);
            // 019.part: four 3px hit strokes for the first .14 seconds.
            var rays=new MeshInstance3D[4];
            for(int i=0;i<4;i++){
                rays[i]=GradientMesh(root,"HitRay"+i,t=>Strip(t,Vector3.Zero,new Vector3(3/ArtPixelsPerUnit,0,0),1.5f/ArtPixelsPerUnit,new Color("#fff2c5"),new Color("#fff2c5")),.31f,4);
                rays[i].Rotation=new Vector3(0,-i*Mathf.Pi*.5f,0);
            }
            AddNativeFX(root,"hit",.36f,critical?4:1,(p,left)=>{
                label.Position=new Vector3(0,.35f,.30f+.36f*p*27/ArtPixelsPerUnit);
                label.Modulate=Fade(new Color(critical?"#ffe09c":"#f0efd4"),Math.Min(1,left*.36f*5));
                label.OutlineModulate=Fade(new Color("#101416"),Math.Min(1,left*.36f*5));
                float k=Mathf.Clamp((left*.36f-.22f)/.14f,0,1);
                float radius=(4+(1-k)*7)/ArtPixelsPerUnit;
                for(int i=0;i<4;i++){
                    var ray=rays[i];float angle=i*Mathf.Pi*.5f;
                    ray.Visible=k>0;ray.Position=new Vector3(Mathf.Cos(angle)*radius,.31f,Mathf.Sin(angle)*radius);
                    SetFXAlpha(ray,k*.8f);
                }
            });
        }
        void VerifyOriginalFX(){
            if(!ResourceLoader.Exists("res://Assets/OriginalArt/fx_smoke.png"))throw new InvalidOperationException("Original smoke missing");
            var origin=P(0,0);var target=P(1,1);
            int before=nativeFX.Count;
            OriginalBeam(origin,target,"shot");OriginalBeam(origin,target,"rail");OriginalBeam(origin,target,"spark");
            OriginalDash(origin,target);OriginalKill(target,.28f,true);OriginalHitNumber(target,12,true);
            if(nativeFX.Count<before+7)throw new InvalidOperationException("Original FX creation");
            AdvanceNativeFX(.17f);
            if(!nativeFX.Any(e=>e.group=="smoke")||!nativeFX.Any(e=>e.group=="beam"))throw new InvalidOperationException("Original FX lifetime");
            GD.Print("G1_R_ORIGINAL_FX_OK");
        }
    }
}
