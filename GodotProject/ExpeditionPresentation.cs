using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

namespace Overstack {
    public partial class ExpeditionGame {
        // Presentation nodes have no authority over damage, item ownership or payouts.
        readonly Dictionary<int,MeshInstance3D> warnings=new();
        readonly Dictionary<int,string> warningKeys=new();
        readonly Dictionary<MineState,Node3D> mineArt=new();
        readonly Dictionary<string,string> itemLayout=new();
        Node3D outpostArt,escortArt,orbitArt;
        MeshInstance3D dockArt;
        readonly List<AudioStreamPlayer> voices=new();
        int voiceCursor;
        Button crateAction,traderAction,dashAction;
        Label crateMarker,traderMarker,objectiveMarker;
        float receiptAt;
        Label receiptTotal;
        float lastHp=-1;
        static readonly Color Threat=new("#f2a05d");
        void ResetPresentation(){
            warnings.Clear();warningKeys.Clear();mineArt.Clear();itemLayout.Clear();
            outpostArt=escortArt=orbitArt=null;dockArt=null;lastHp=-1;
        }
        // Build a single immediate mesh for each warning, rather than one node per segment.
        MeshInstance3D Overlay(Node3D parent,Color color){
            var n=new MeshInstance3D{MaterialOverride=new StandardMaterial3D{
                AlbedoColor=color,ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency=BaseMaterial3D.TransparencyEnum.Alpha,CullMode=BaseMaterial3D.CullModeEnum.Disabled,
                NoDepthTest=false,DepthDrawMode=BaseMaterial3D.DepthDrawModeEnum.Disabled
            },CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};parent.AddChild(n);return n;
        }
        static void Quad(ImmediateMesh mesh,Vector3 a,Vector3 b,Vector3 c,Vector3 d){
            mesh.SurfaceAddVertex(a);mesh.SurfaceAddVertex(b);mesh.SurfaceAddVertex(c);
            mesh.SurfaceAddVertex(a);mesh.SurfaceAddVertex(c);mesh.SurfaceAddVertex(d);
        }
        static void Strip(ImmediateMesh mesh,Vector3 a,Vector3 b,float width){
            var delta=b-a;if(delta.LengthSquared()<.000001f)return;
            var side=new Vector3(-delta.Z,0,delta.X).Normalized()*width*.5f;
            Quad(mesh,a-side,a+side,b+side,b-side);
        }
        static void Ring(ImmediateMesh mesh,float x,float z,float radius,float width){
            for(int i=0;i<48;i++){
                float a=i*Mathf.Tau/48,b=(i+1)*Mathf.Tau/48;
                Vector3 A=P(x+Mathf.Cos(a)*radius,z+Mathf.Sin(a)*radius,.065f),B=P(x+Mathf.Cos(b)*radius,z+Mathf.Sin(b)*radius,.065f);
                Strip(mesh,A,B,width);
            }
        }
        static ImmediateMesh ZoneMesh(AttackZone[] zones,bool border){
            var mesh=new ImmediateMesh();mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
            foreach(var zone in zones){
                if(zone.kind=="lane"){
                    var d=P(Mathf.Cos(zone.angle),Mathf.Sin(zone.angle)),s=P(-Mathf.Sin(zone.angle),Mathf.Cos(zone.angle))*zone.half;
                    var a=P(zone.x,zone.z,.058f);var b=a+d*zone.length;
                    if(border){Strip(mesh,a-s,b-s,.038f);Strip(mesh,a+s,b+s,.038f);Strip(mesh,a-s,a+s,.038f);Strip(mesh,b-s,b+s,.038f);}
                    else Quad(mesh,a-s,a+s,b+s,b-s);
                }else if(border){
                    Ring(mesh,zone.x,zone.z,zone.outer,.038f);if(zone.kind=="annulus")Ring(mesh,zone.x,zone.z,zone.inner,.038f);
                }else{
                    float inner=zone.kind=="annulus"?zone.inner:0;
                    for(int i=0;i<48;i++){
                        float a=i*Mathf.Tau/48,b=(i+1)*Mathf.Tau/48;
                        Vector3 Point(float t,float r)=>P(zone.x+Mathf.Cos(t)*r,zone.z+Mathf.Sin(t)*r,.052f);
                        Quad(mesh,Point(a,inner),Point(a,zone.outer),Point(b,zone.outer),Point(b,inner));
                    }
                }
            }
            mesh.SurfaceEnd();return mesh;
        }
        static AttackZone[] EnemyZones(Expedition r,EnemyState e){
            if(e.kind=="boss")return BossTactics.Zones(r,e);
            float a=Mathf.Atan2(e.aimZ-e.z,e.aimX-e.x);
            if(e.kind=="mortar")return new[]{new AttackZone{kind="disk",x=e.aimX,z=e.aimZ,outer=.82f}};
            if(e.kind=="ram")return new[]{new AttackZone{kind="lane",x=e.x,z=e.z,angle=a,length=2.35f,half=.44f}};
            if(e.kind=="sniper"||e.kind=="turret")return new[]{new AttackZone{kind="lane",x=e.x,z=e.z,angle=a,length=9,half=.25f}};
            if(e.kind=="mite"||e.kind=="interceptor"||e.kind=="chameleon")return new[]{new AttackZone{kind="disk",x=e.x,z=e.z,outer=.72f}};
            return new[]{new AttackZone{kind="lane",x=e.x,z=e.z,angle=a,length=2.8f,half=.08f}};
        }
        void SyncWarnings(){
            var active=R.enemies.Where(e=>e.hp>0&&e.wind>0).ToArray();
            foreach(int id in warnings.Keys.Where(id=>!active.Any(e=>e.id==id)).ToArray()){Remove(warnings[id]);warnings.Remove(id);warningKeys.Remove(id);}
            foreach(var e in active){
                if(!warnings.TryGetValue(e.id,out var n)){
                    n=Overlay(world,new Color(Threat,.16f));var border=Overlay(n,new Color(Threat,.9f));border.Name="Boundary";warnings[e.id]=n;
                }
                string key=e.sequence+":"+e.attackPattern+":"+e.x+":"+e.z+":"+e.aimX+":"+e.aimZ+":"+e.attackPhase2;
                if(!warningKeys.TryGetValue(e.id,out string old)||old!=key){
                    var zones=EnemyZones(R,e);
                    if(zones.Length==0){n.Visible=false;continue;}
                    n.Mesh=ZoneMesh(zones,false);n.GetNode<MeshInstance3D>("Boundary").Mesh=ZoneMesh(zones,true);warningKeys[e.id]=key;
                }
                n.Visible=true;float duration=e.windTotal>0?e.windTotal:e.kind=="mortar"?.78f:e.kind=="ram"?.48f:e.kind=="sniper"?.65f:.28f;
                float t=1-Mathf.Clamp(e.wind/duration,0,1);
                ((StandardMaterial3D)n.MaterialOverride).AlbedoColor=new Color(Threat,.10f+.19f*t);
                ((StandardMaterial3D)n.GetNode<MeshInstance3D>("Boundary").MaterialOverride).AlbedoColor=new Color(Threat,.60f+.38f*t);
            }
        }
        void ImpactRing(float x,float z,float radius,Color color,float inner=0){
            var n=Overlay(world,color);n.Mesh=ZoneMesh(new[]{new AttackZone{kind=inner>0?"annulus":"disk",x=x,z=z,inner=inner,outer=radius}},true);
            var tween=CreateTween();tween.TweenMethod(Callable.From<float>(a=>{if(GodotObject.IsInstanceValid(n))((StandardMaterial3D)n.MaterialOverride).AlbedoColor=new Color(color,a);}),1f,0f,.3);tween.TweenCallback(Callable.From(()=>Remove(n)));
        }
        IEnumerable<Node3D> Muzzles(Node node){
            foreach(var child in node.GetChildren()){
                if(child is Node3D t&&t.Name.ToString().StartsWith("Muzzle"))yield return t;
                foreach(var m in Muzzles(child))yield return m;
            }
        }
        void BeamOn(Node3D parent,Vector3 a,Vector3 b,Color color,float width,float time){
            float len=a.DistanceTo(b);if(len<.001f)return;
            var n=Primitive(parent,(a+b)*.5f,new Vector3(width,width,len),color);n.LookAt(b,Vector3.Up);
            n.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            GetTree().CreateTimer(time).Timeout+=()=>Remove(n);
        }
        int Discharge(Node3D craft,Node3D parent,Vector3 target,string weapon){
            if(!GodotObject.IsInstanceValid(craft))return 0;
            var mount=craft.GetNode<Node3D>("Mount");var d=target-mount.GlobalPosition;d.Y=0;
            if(d.LengthSquared()<.00001f)return 0;
            mount.GlobalRotation=new Vector3(0,Mathf.Atan2(d.X,d.Z),0);
            var points=Muzzles(craft).Select(m=>m.GlobalPosition).ToArray();
            // Beam positions are global; world/showroom roots have identity transform.
            var color=weapon=="tesla"?new Color("#83dfff"):weapon=="rail"?new Color("#f3dfa0"):new Color("#c7f1ac");
            foreach(var a in points){
                if(weapon=="tesla"){
                    Vector3 last=a;for(int j=1;j<=6;j++){
                        var p=a.Lerp(target,j/6f);if(j<6)p+=new Vector3(Mathf.Sin(j*2.7f)*.10f,.06f*Mathf.Sin(j*1.7f),Mathf.Cos(j*2.7f)*.10f);
                        BeamOn(parent,last,p,color,.035f,.19f);last=p;
                    }
                }else BeamOn(parent,a,target,color,weapon=="rail"?.075f:.034f,weapon=="rail"?.22f:.12f);
                var flash=Primitive(parent,a,new Vector3(.10f,.10f,.10f),color);flash.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
                GetTree().CreateTimer(.08).Timeout+=()=>Remove(flash);
            }
            Cue(weapon=="tesla"?"tesla-arc":weapon=="rail"?"rail-shot":"pulse-shot");return points.Length;
        }
        void PreviewFire(string weapon){
            if(!GodotObject.IsInstanceValid(preview))return;
            Discharge(preview,showroom,preview.GlobalPosition+preview.GlobalTransform.Basis.Z.Normalized()*3.2f+Vector3.Up*.55f,weapon);
        }
        Node3D Gadget(string name,Vector3 pos,bool drone=false){
            var n=new Node3D{Name=name,Position=pos};world.AddChild(n);
            Primitive(n,new Vector3(0,.08f,0),new Vector3(.35f,.16f,.32f),new Color("#52695d"));
            Primitive(n,new Vector3(0,.19f,0),new Vector3(.19f,.10f,.18f),Accent);
            if(drone)for(int side=-1;side<=1;side+=2)Primitive(n,new Vector3(side*.22f,.08f,0),new Vector3(.13f,.10f,.27f),new Color("#92c6cc"));
            else Primitive(n,new Vector3(0,.16f,.19f),new Vector3(.09f,.09f,.32f),new Color("#839788"));
            return n;
        }
        void SyncGadgets(){
            foreach(var m in mineArt.Keys.Where(m=>!R.mines.Contains(m)).ToArray()){Remove(mineArt[m]);mineArt.Remove(m);}
            foreach(var m in R.mines){
                if(!mineArt.TryGetValue(m,out var n)){n=Gadget("Mine",P(m.x,m.z));mineArt[m]=n;}
                n.Scale=Vector3.One*(m.arm>0?.65f:.82f);
            }
            if(R.outpost!=null){
                if(!GodotObject.IsInstanceValid(outpostArt))outpostArt=Gadget("Outpost",P(R.outpost.x,R.outpost.z));
                var target=CombatRules.Targets(R,R.outpost.x,R.outpost.z,2.8f,1).FirstOrDefault();
                if(target!=null)outpostArt.Rotation=new Vector3(0,Mathf.Atan2(target.x-R.outpost.x,target.z-R.outpost.z),0);
            }else{Remove(outpostArt);outpostArt=null;}
            if(R.Stacks("escort")>0){
                if(!GodotObject.IsInstanceValid(escortArt))escortArt=Gadget("Escort",Vector3.Zero,true);
                var p=CombatSimulation.EscortPosition(R);escortArt.Position=P(p.x,p.z,.32f);escortArt.Scale=Vector3.One*.72f;
            }else{Remove(escortArt);escortArt=null;}
            if(R.Stacks("orbit")>0){
                if(!GodotObject.IsInstanceValid(orbitArt))orbitArt=Gadget("Satellite",Vector3.Zero,true);
                orbitArt.Position=P(R.x+Mathf.Cos(R.elapsed*2)*.73f,R.z+Mathf.Sin(R.elapsed*2)*.73f,.22f);orbitArt.Scale=Vector3.One*.48f;
            }else{Remove(orbitArt);orbitArt=null;}
        }
        static Aabb BoundsOf(Node3D root){
            var first=true;Aabb box=default;
            void Visit(Node n){
                if(n is MeshInstance3D m&&m.Mesh!=null){
                    var a=m.GlobalTransform*m.GetAabb();box=first?a:box.Merge(a);first=false;
                }
                foreach(var child in n.GetChildren())Visit(child);
            }
            Visit(root);return box;
        }
        void FitItem(Node3D node,Vector3 center,float w,float h,float maxHeight){
            node.Position=center;node.Scale=Vector3.One;node.Rotation=Vector3.Zero;
            var b=BoundsOf(node);
            if((w>h)!=(b.Size.X>b.Size.Z)){node.RotationDegrees=new Vector3(0,90,0);b=BoundsOf(node);}
            float scale=Mathf.Min(w/Mathf.Max(.001f,b.Size.X),Mathf.Min(h/Mathf.Max(.001f,b.Size.Z),maxHeight/Mathf.Max(.001f,b.Size.Y)));
            node.Scale=Vector3.One*scale;b=BoundsOf(node);
            node.Position+=new Vector3(center.X-b.GetCenter().X,center.Y-b.Position.Y,center.Z-b.GetCenter().Z);
        }
        void PlaceCrateItem(Item p,Node3D n){
            var hold=R.crate.hold;
            var key=p.x+":"+p.y+":"+p.w+":"+p.h;
            if(itemLayout.TryGetValue(p.id,out var old)&&old==key)return;
            float w=R.crate.family=="supply"?3:R.crate.family=="industrial"?3.55f:R.crate.family=="sealed"?3.6f:4.12f;
            float h=R.crate.family=="supply"?2.28f:R.crate.family=="industrial"?2.48f:R.crate.family=="sealed"?2.96f:3.12f;
            float cw=(w-.55f)*.28f/hold.width,ch=(h-.55f)*.28f/hold.height;
            FitItem(n,CratePos()+P((p.x+p.w*.5f-hold.width*.5f)*cw,(hold.height*.5f-p.y-p.h*.5f)*ch,.126f),p.w*cw*.86f,p.h*ch*.86f,.16f);
            itemLayout[p.id]=key;
        }
        void MarkerAt(Label marker,Vector3 point,string text){
            if(!GodotObject.IsInstanceValid(marker))return;
            marker.Text=text;var p=cam.UnprojectPosition(point);p+=view.Position;marker.Position=new Vector2(Mathf.Clamp(p.X-72,8,328),Mathf.Clamp(p.Y+18,120,610));
        }
        void WorldFeedback(){
            bool exit=R.phase=="exit"&&!Pending;
            bool available=exit&&Rules.Buyer(R.room)!=null&&R.trade==null;
            bool near=Near(CratePos(),1.18f);
            if(GodotObject.IsInstanceValid(crateAction)){crateAction.Disabled=!near;crateAction.Text=near?"Открыть контейнер":"Подлети к контейнеру";}
            if(GodotObject.IsInstanceValid(traderAction)){traderAction.Disabled=!Near(TraderPos(),1.5f)||R.cargo.items.Count==0;}
            if(GodotObject.IsInstanceValid(dashAction)){dashAction.Disabled=R.dashClock>0;dashAction.Text=R.dashClock>0?R.dashClock.ToString("0.0")+" с":"Рывок";}
            if(GodotObject.IsInstanceValid(crateMarker)){crateMarker.Visible=exit&&R.crate.hold.items.Count>0;MarkerAt(crateMarker,CratePos(),R.crate.opened?"КОНТЕЙНЕР":"СИГНАЛ ГРУЗА");}
            if(GodotObject.IsInstanceValid(traderMarker)){traderMarker.Visible=available;MarkerAt(traderMarker,TraderPos(),"ТОРГОВЕЦ");}
            if(GodotObject.IsInstanceValid(objectiveMarker)){objectiveMarker.Visible=Pending; if(Pending)MarkerAt(objectiveMarker,R.trade.Blocked?RelayPos(R.trade.relayDone):DockPos(),R.trade.Blocked?"РЕЛЕ СВЯЗИ":"ПОГРУЗКА");}
            if(Pending&&!GodotObject.IsInstanceValid(dockArt)){
                dockArt=Overlay(world,new Color(Accent,.9f));dockArt.Mesh=ZoneMesh(new[]{new AttackZone{kind="disk",x=DockPos().X,z=DockPos().Z,outer=1.12f}},true);
            }
            if(GodotObject.IsInstanceValid(dockArt))dockArt.Visible=Pending&&!R.trade.Blocked;
        }
        Label WorldMarker(string text){
            var l=Text(page,text,0,0,144,28,12,Ink);l.HorizontalAlignment=HorizontalAlignment.Center;
            var style=new StyleBoxFlat{BgColor=new Color(PanelColor,.88f)};style.SetCornerRadiusAll(4);l.AddThemeStyleboxOverride("normal",style);return l;
        }
    }
}
