using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        // Launch-only muzzle flash; projectile movement remains simulation-owned.
        void OriginalDartLaunch(Vector3 a,Vector3 b){
            a=FloorPoint(a);b=FloorPoint(b);var d=b-a;if(d.LengthSquared()<.000001f)return;
            var root=FXRoot("DartLaunch");root.Position=a;
            var glow=FXLight(root,"DartMuzzle","warm",.28f,Vector3.Zero);
            float angle=Mathf.Atan2(d.Z,d.X);
            var rays=Enumerable.Range(0,3).Select(i=>ArtifactStroke(root,"MuzzleRay"+i,5,1.2f,new Color("#ffd2a2"))).ToArray();
            AddNativeFX(root,"dart-launch",.18f,2,(k,fade)=>{
                SetFXAlpha(glow,fade*.55f);
                for(int i=0;i<3;i++)SetRadialStroke(rays[i],angle+(i-1)*.35f,(10+9*k)/ArtPixelsPerUnit,.29f,1,fade);
            });
        }
        void OriginalSplitRelease(Vector3 a,float radius){
            var root=FXRoot("SplitterRelease");root.Position=FloorPoint(a);
            var glow=ArtifactRadial(root,"SplitGlow",new[]{new Color("#efad8360"),new Color("#efad8300")},new[]{0f,1f},2);
            var ring=GradientMesh(root,"ReleaseRing",t=>Ring(t,1,.045f,new Color("#f9c29d")),.27f,3);
            var rays=Enumerable.Range(0,6).Select(i=>ArtifactStroke(root,"ReleaseRay"+i,5,1.4f,new Color("#f9c29d"))).ToArray();
            AddNativeFX(root,"split-release",.58f,3,(k,fade)=>{
                float r=radius*(.3f+.7f*k);glow.Scale=ring.Scale=new Vector3(r,1,r);
                SetFXAlpha(glow,fade);SetFXAlpha(ring,fade);
                for(int i=0;i<6;i++)SetRadialStroke(rays[i],i*Mathf.Tau/6,(.5f+k)*radius,.29f,1,fade);
            });
        }
        async Task VerifyBasicEnemyBehavior(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                AdvanceNativeFX(2);R.phase="combat";R.enemies.Clear();R.projectiles.Clear();R.artifacts.Clear();
                R.x=R.z=0;R.hp=CombatRules.MaxHp(R);R.invulnerability=0;
                var e=CombatRules.Spawn(R,"dart",0,3);e.attack=0;
                CombatSimulation.TickDart(R,e,0,FX);SyncArt(0);
                if(e.wind!=.65f||!warnings.ContainsKey(e.id))throw new Exception("Dart warning");
                await Capture("original_dart_warning");
                R.x=1;CombatSimulation.TickDart(R,e,.66f,FX);SyncArt(0);
                var p=R.projectiles.Single();
                if(Math.Abs(p.vz+4.6f)>.001f||p.vx!=0||p.life!=3||e.attack!=1.65f)throw new Exception("Dart locked projectile");
                await Capture("original_dart_launch");
                R.enemies.Clear();R.x=R.z=0;var splitter=CombatRules.Spawn(R,"splitter",0,.5f);splitter.attack=0;
                float hp=R.hp;CombatSimulation.TickContactEnemy(R,splitter,0,FX);
                if(R.hp>=hp||splitter.attack!=1.05f||splitter.wind!=0)throw new Exception("Splitter contact");
                SyncArt(0);CombatRules.Hit(R,splitter,splitter.hp,"shot",FX);
                var children=R.enemies.Where(o=>o.kind=="mite").ToArray();
                if(children.Length!=2||children.Any(o=>o.radiusOverride!=7||o.damageScale!=.65f||o.speedScale!=1.12f)||!nativeFX.Any(n=>n.group=="split-release"))throw new Exception("Splitter children");
                SyncArt(0);await Capture("original_splitter_release");
                AdvanceNativeFX(2);
                if(nativeFX.Count!=0)throw new Exception("Enemy FX cleanup");
                GD.Print("G1_R_BASIC_ENEMIES_OK dart lock contact split release");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
