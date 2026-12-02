using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        Node3D rocketVisual,rocketBody;
        MeshInstance3D rocketShadow;
        MeshInstance3D[] rocketTrail;
        void ResetOriginalRocket(){rocketVisual=null;rocketBody=null;rocketShadow=null;rocketTrail=null;}
        void SyncOriginalRocket(){
            var u=R.rocket;
            if(u==null||R.phase!="combat"){Remove(rocketVisual);ResetOriginalRocket();return;}
            if(!GodotObject.IsInstanceValid(rocketVisual)){
                rocketVisual=new Node3D{Name="RocketFlight450"};world.AddChild(rocketVisual);
                rocketBody=new Node3D{Name="Missile"};rocketVisual.AddChild(rocketBody);
                GradientMesh(rocketBody,"OriginalRocketBody",t=>{
                    Vector3 V(float x,float y)=>new Vector3(x/ArtPixelsPerUnit,0,y/ArtPixelsPerUnit);
                    Vector3[] p={V(-5,-2.5f),V(3,-2.5f),V(7,0),V(3,2.5f),V(-5,2.5f)};
                    for(int i=1;i<p.Length-1;i++){FXVert(t,p[0],new Color("#bfc8bf"));FXVert(t,p[i],new Color("#bfc8bf"));FXVert(t,p[i+1],new Color("#bfc8bf"));}
                    for(int i=0;i<p.Length;i++)Strip(t,p[i],p[(i+1)%p.Length],.65f/ArtPixelsPerUnit,new Color("#344950"),new Color("#344950"));
                    Strip(t,V(-3,-2),V(2,-2),.8f/ArtPixelsPerUnit,new Color("#f1e7ce"),new Color("#f1e7ce"));
                    Strip(t,V(-5,0),V(-12,0),3/ArtPixelsPerUnit,new Color("#eeb069"),new Color("#eeb069"));
                    Strip(t,V(-5,0),V(-9,0),1.4f/ArtPixelsPerUnit,new Color("#fff0c1"),new Color("#fff0c1"));
                },.28f,3);
                rocketShadow=GradientMesh(rocketVisual,"MissileShadow",t=>Disc(t,Vector3.Zero,1,new Color("#06131675"),24),.005f,-5);
                rocketShadow.Scale=new Vector3(7/ArtPixelsPerUnit,1,3/ArtPixelsPerUnit);
                rocketTrail=Enumerable.Range(1,8).Select(i=>GradientMesh(rocketVisual,"Trail"+i,t=>Disc(t,Vector3.Zero,(1.4f+i*.45f)/ArtPixelsPerUnit,new Color("#c7b9a2"),16),.26f,1)).ToArray();
            }
            var p=CombatSimulation.RocketPosition(u,u.age,true);var ahead=CombatSimulation.RocketPosition(u,u.age+.012f,true);
            float dx=ahead.x-p.x,dz=ahead.z-p.z,angle=dx*dx+dz*dz>.000001f?Mathf.Atan2(dz,dx):u.angle;
            rocketBody.Position=P(p.x,p.z);rocketBody.Rotation=new Vector3(0,-angle,0);
            rocketShadow.Position=P(p.x-2/ArtPixelsPerUnit,p.z-4/ArtPixelsPerUnit,.005f);
            for(int i=1;i<=8;i++){
                var n=rocketTrail[i-1];float age=u.age-i*.033f;n.Visible=age>0;
                if(n.Visible){var t=CombatSimulation.RocketPosition(u,age,true);n.Position=P(t.x,t.z,.26f);SetFXAlpha(n,(1-i/9f)*.45f);}
            }
        }
        void OriginalThermalImpact(Vector3 p){
            var root=FXRoot("Thermal451");root.Position=FloorPoint(p);
            var glow=FXLight(root,"ThermalLight","warm",25/ArtPixelsPerUnit,Vector3.Zero);
            var rays=Enumerable.Range(0,5).Select(i=>ArtifactStroke(root,"ThermalRay"+i,5,1.5f,new Color("#fff0c7"))).ToArray();
            AddNativeFX(root,"thermal",.48f,3,(k,a)=>{
                SetFXAlpha(glow,a*.7f);
                for(int i=0;i<5;i++)SetRadialStroke(rays[i],i*Mathf.Tau/5+.65f,(5+16*k)/ArtPixelsPerUnit,.29f,1,a);
            });
        }
        async Task VerifyRocketFlight(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            string file=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"overstack-rocket-"+Guid.NewGuid()+".json");
            try{
                R.phase="combat";R.rocket=null;R.rocketClock=0;R.enemies.Clear();
                if(R.Stacks("rocket")==0)CombatRules.Grant(R,"rocket");
                if(R.Stacks("blast")==0)CombatRules.Grant(R,"blast");
                if(R.Stacks("lance")==0)CombatRules.Grant(R,"lance");
                R.rocketClock=0;R.x=0;R.z=0;
                var e=CombatRules.Spawn(R,"ram",0,2);e.hp=e.maxHp=10000;e.heatUntil=R.activeTime+3;
                float hp=e.hp;uint rng=R.combatRng;
                CombatSimulation.TickRocket(R,0,FX);
                if(R.rocket==null||e.hp!=hp||R.rocket.radius!=1.04f||R.combatRng!=rng)throw new Exception("Rocket launch/paired radius");
                var u=R.rocket;
                CombatSimulation.TickRocket(R,.30f,FX);SyncArt(0);
                if(e.hp!=hp||rocketVisual==null||!GodotObject.IsInstanceValid(rocketVisual))throw new Exception("Rocket early damage or missing missile");
                await Capture("original_rocket_flight");
                if(!ProfileStoreGodot.WriteAt(profile,file))throw new Exception("Rocket mid-flight save");
                profile=ProfileStoreGodot.LoadAt(file);
                if(R.rocket==null||Math.Abs(R.rocket.age-.30f)>.001f)throw new Exception("Rocket restore");
                e=R.enemies.Single();
                CombatSimulation.TickRocket(R,.34f,FX);
                if(e.hp!=hp)throw new Exception("Rocket damage before arrival");
                CombatSimulation.TickRocket(R,.011f,FX);SyncArt(0);
                float expected=hp-u.damage*1.35f;
                if(R.rocket!=null||Math.Abs(e.hp-expected)>.01f||e.heatUntil!=0||rocketVisual!=null)throw new Exception("Rocket thermal impact");
                CombatSimulation.TickRocket(R,.02f,FX);
                if(Math.Abs(e.hp-expected)>.01f)throw new Exception("Duplicate rocket impact");
                await Capture("original_rocket_impact");
                GD.Print("G1_R_ROCKET_FLIGHT_OK delayed=.65 paired=1.04 thermal=1.35 disk restore single impact");
            }finally{
                profile=snapshot;Rebuild();
                foreach(var suffix in new[]{"",".bak",".tmp"})if(System.IO.File.Exists(file+suffix))System.IO.File.Delete(file+suffix);
            }
        }
    }
}
