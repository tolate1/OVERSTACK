using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        float feelThrustTimer;
        sealed class FeelParticle {
            public MeshInstance3D node;
            public Vector3 pos,velocity;
            public float left;
            public Color color;
        }
        readonly List<FeelParticle> feelParticles=new();
        readonly Stack<MeshInstance3D> feelParticlePool=new();
        readonly System.Random feelRandom=new(40508);
        ArrayMesh feelParticleMesh;
        void ResetFeelMovement(){feelThrustTimer=0;feelParticles.Clear();feelParticlePool.Clear();}
        // 000.part dash wake: quadratic outline, source linear gradient
        // stops at 0/.65/1. Parameterize by x and shrink only transverse
        // width; the root remains fixed at the actual dash destination.
        void OriginalFeelDash(Vector3 from,Vector3 to){
            var delta=FloorPoint(to)-FloorPoint(from);float len=delta.Length();
            if(len<.001f)return;
            var root=FXRoot("FeelDashWake");root.Position=FloorPoint(to);root.Rotation=new Vector3(0,-FeelAngle(from,to),0);
            var col0=new Color("#a4e7df00");var col1=new Color(102/255f,199/255f,191/255f,.22f);var col2=new Color(211/255f,250/255f,231/255f,.65f);
            float X(float t)=>-len*((1-t)*(1-t)+.66f*(1-t)*t);
            float Y(float t)=>(26*(1-t)*t+8*t*t)/ArtPixelsPerUnit;
            Color C(float x){float q=Mathf.Clamp(1+x/len,0,1);return q<.65f?col0.Lerp(col1,q/.65f):col1.Lerp(col2,(q-.65f)/.35f);}
            var wake=GradientMesh(root,"QuadraticWake",t=>{
                for(int i=0;i<40;i++){
                    float a=i/40f,b=(i+1)/40f,xa=X(a),xb=X(b),ya=Y(a),yb=Y(b);
                    var p0=new Vector3(xa,0,-ya);var p1=new Vector3(xa,0,ya);
                    var q0=new Vector3(xb,0,-yb);var q1=new Vector3(xb,0,yb);
                    FXVert(t,p0,C(xa));FXVert(t,p1,C(xa));FXVert(t,q1,C(xb));
                    FXVert(t,p0,C(xa));FXVert(t,q1,C(xb));FXVert(t,q0,C(xb));
                }
            },.19f,-1);
            var trace=GradientMesh(root,"WakeCore",t=>Strip(t,Vector3.Left*len*.8f,Vector3.Zero,1.8f/ArtPixelsPerUnit,new Color("#e6fff1"),new Color("#e6fff1")),.195f,0);
            AddNativeFX(root,"feel",.30f,3,(p,k)=>{wake.Scale=new Vector3(1,1,k);SetFXAlpha(wake,k);SetFXAlpha(trace,k*.55f);});
        }
        void SyncFeelThrust(float dt,Vector3 previous){
            feelThrustTimer=Math.Max(0,feelThrustTimer-dt);
            var pos=P(R.x,R.z);
            if(feelThrustTimer>0||pos.DistanceTo(previous)<.25f/ArtPixelsPerUnit)return;
            feelThrustTimer=.045f;
            var dir=new Vector3(R.facingX,0,R.facingZ).Normalized();
            OriginalFeelThrust(pos-dir*15/ArtPixelsPerUnit,Mathf.Atan2(dir.Z,dir.X),R.hull);
        }
        void OriginalFeelThrust(Vector3 origin,float angle,string hull){
            var root=FXRoot("FeelThrust_"+hull);root.Position=FloorPoint(origin);root.Rotation=new Vector3(0,-angle,0);
            float v=hull=="tank"?15:hull=="striker"?23:19,spread=hull=="tank"?8:5;
            var lines=new MeshInstance3D[2];var dots=new MeshInstance3D[2];
            for(int i=0;i<2;i++){
                lines[i]=FeelStroke(root,"ThrustLine_"+i,1,new Color("#a8e8d9"),-1);
                dots[i]=FeelDisc(root,"ThrustDot_"+i,new Color("#afc9c4"),-1);
            }
            AddNativeFX(root,"feel",.20f,1,(p,k)=>{
                float ease=FeelEase(p);
                for(int i=0;i<2;i++){
                    float side=i==0?-1:1,y=side*spread;
                    // local transverse sign is mirrored on the two identical exhausts
                    var a=new Vector3(-v*ease/ArtPixelsPerUnit,0,y/ArtPixelsPerUnit);
                    var b=new Vector3((-v*ease-7*k)/ArtPixelsPerUnit,0,(y+side*2*ease)/ArtPixelsPerUnit);
                    SetFeelSegment(lines[i],a,b,2*k+.4f,k*k*.45f,.18f);
                    FeelPoint(dots[i],new Vector3((-v*ease-6)/ArtPixelsPerUnit,0,y/ArtPixelsPerUnit),.18f);
                    dots[i].Scale=new Vector3(2.1f*k,1,2.1f*k);SetFXAlpha(dots[i],k*k*.45f);
                }
            });
        }
        // Burst RNG is presentation-owned; source Math.random has no
        // connection to spawn/combat/loot streams. Reuse 180 nodes maximum.
        MeshInstance3D RentFeelParticle(){
            if(feelParticlePool.Count>0)return feelParticlePool.Pop();
            if(feelParticleMesh==null){
                var t=new SurfaceTool();t.Begin(Mesh.PrimitiveType.Triangles);
                Disc(t,Vector3.Zero,2/ArtPixelsPerUnit,Colors.White,20);
                feelParticleMesh=t.Commit();
            }
            var n=new MeshInstance3D{Name="FeelBurstParticle",Mesh=feelParticleMesh,
                MaterialOverride=new StandardMaterial3D{AlbedoColor=Colors.White,ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                    Transparency=BaseMaterial3D.TransparencyEnum.Alpha,CullMode=BaseMaterial3D.CullModeEnum.Disabled,
                    DepthDrawMode=BaseMaterial3D.DepthDrawModeEnum.Disabled,RenderPriority=5},
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            world.AddChild(n);return n;
        }
        void OriginalFeelBurst(Vector3 center,Color color,int count){
            for(int i=0;i<count&&feelParticles.Count<180;i++){
                float a=(float)feelRandom.NextDouble()*Mathf.Tau,v=(25+90*(float)feelRandom.NextDouble())/ArtPixelsPerUnit;
                float life=.24f+.25f*(float)feelRandom.NextDouble();
                var n=RentFeelParticle();n.Visible=true;
                var particle=new FeelParticle{node=n,pos=FloorPoint(center),velocity=FeelDir(a)*v,left=life,color=color};
                FeelPoint(n,particle.pos,.31f);((StandardMaterial3D)n.MaterialOverride).AlbedoColor=new Color(color,Math.Min(1,life*4));
                feelParticles.Add(particle);
            }
        }
        void AdvanceFeelParticles(float dt){
            for(int i=feelParticles.Count-1;i>=0;i--){
                var p=feelParticles[i];p.left-=Math.Max(0,dt);
                if(p.left<=0){p.node.Visible=false;feelParticlePool.Push(p.node);feelParticles.RemoveAt(i);continue;}
                p.pos+=p.velocity*dt;FeelPoint(p.node,p.pos,.31f);
                ((StandardMaterial3D)p.node.MaterialOverride).AlbedoColor=new Color(p.color,Math.Min(1,p.left*4));
            }
        }
        async Task VerifyFeelMovementAndParticles(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                R.phase="combat";R.x=R.z=0;R.enemies.Clear();Rebuild();
                uint combat=R.combatRng,spawn=R.spawnRng,loot=R.lootRng;
                OriginalFeelDash(P(-1,0),P(1,0));
                var dash=nativeFX.Last();var wake=dash.root.GetNode<MeshInstance3D>("QuadraticWake");
                if(Math.Abs(wake.GetAabb().Size.X-2)>.001f)throw new Exception("Dash wake endpoints");
                AdvanceNativeFX(.15f);
                if(Math.Abs(wake.Scale.Z-.5f)>.001f)throw new Exception("Dash wake width");
                await Capture("feel_dash_wake");
                AdvanceNativeFX(.16f);
                if(nativeFX.Contains(dash))throw new Exception("Dash wake expiry");
                foreach(string hull in new[]{"scout","tank","striker"}){
                    R.hull=hull;R.facingX=1;R.facingZ=0;R.x=0;feelThrustTimer=0;
                    SyncFeelThrust(.016f,P(0,0));if(nativeFX.Any(f=>f.group=="feel"))throw new Exception("Stationary thrust");
                    R.x=.04f;SyncFeelThrust(.016f,P(0,0));var thrust=nativeFX.Last();
                    if(thrust.root.GetChildren().Count!=4||Math.Abs(thrust.life-.20f)>.001f)throw new Exception("Thrust shape");
                    R.x=.08f;SyncFeelThrust(.016f,P(.04f,0));if(nativeFX.Count(f=>f.group=="feel")!=1)throw new Exception("Thrust cadence");
                    AdvanceNativeFX(.08f);
                    if(hull=="striker")await Capture("feel_engine_thrust");
                    AdvanceNativeFX(.13f);
                }
                OriginalFeelBurst(P(0,1),new Color("#efad83"),24);
                if(feelParticles.Count!=24)throw new Exception("Boss burst count");
                var first=feelParticles[0];var prev=first.pos;AdvanceNativeFX(.1f);
                if(first.pos.DistanceTo(prev)<.01f)throw new Exception("Burst trajectory");
                await Capture("feel_burst_particles");
                OriginalFeelBurst(P(0,1),new Color("#efad83"),200);
                if(feelParticles.Count!=180)throw new Exception("Burst cap");
                AdvanceNativeFX(.5f);if(feelParticles.Count!=0||feelParticlePool.Count!=180)throw new Exception("Burst cleanup/pool");
                OriginalFeelBurst(P(0,1),new Color("#efad83"),7);
                if(feelParticles.Count!=7||feelParticlePool.Count!=173)throw new Exception("Burst reuse");
                if(R.combatRng!=combat||R.spawnRng!=spawn||R.lootRng!=loot)throw new Exception("Movement FX touched RNG");
                GD.Print("G1_R_FEEL_MOVEMENT_OK dash=true thrust=3 burst_cap=180");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
