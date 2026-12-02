using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        // Original 000.part feelVaried. Payload radius is in source pixels;
        // direction is the committed native-world aim, not the current player.
        void OriginalFeelEnemyFire(Vector3 point,float r,float angle){
            if(r<=0)return;
            var root=FXRoot("FeelEnemyFire");root.Position=FloorPoint(point);
            root.Rotation=new Vector3(0,-angle,0);
            MeshInstance3D Half(string name,float sign)=>GradientMesh(root,name,t=>{
                var c=new Color("#ffc18b");
                FXVert(t,FP(sign,0),c);FXVert(t,FP(0,-1),c);FXVert(t,FP(0,1),c);
            },.34f,7);
            var back=Half("MuzzleBack",-1);var front=Half("MuzzleFront",1);
            AddNativeFX(root,"feel",.13f,2,(p,k)=>{
                var at=FP(r+9*k,0);
                FeelPoint(back,at);FeelPoint(front,at);
                back.Scale=new Vector3(.4f*r+9*k,1,3*k);
                front.Scale=new Vector3(5*k,1,3*k);
                SetFXAlpha(back,k);SetFXAlpha(front,k);
            });
        }
        void OriginalFeelRamFire(Vector3 point,float r,float angle){
            if(r<=0)return;
            var root=FXRoot("FeelRamFire");root.Position=FloorPoint(point);
            root.Rotation=new Vector3(0,-angle,0);
            var strokes=Enumerable.Range(0,2).Select(i=>FeelStroke(root,"RamWake_"+i,1,new Color("#f5b48d"),-1)).ToArray();
            AddNativeFX(root,"feel",.32f,2,(p,k)=>{
                for(int i=0;i<2;i++){
                    float y=(i==0?-1:1)*r*.45f;
                    SetFeelSegment(strokes[i],FP(-r-FeelEase(p)*12,y),FP(-r+4,y),2*k+.4f,k*.55f,.19f);
                }
            });
        }
        void OriginalFeelPhaseShift(Vector3 point,float r){
            if(r<=0)return;
            var root=FXRoot("FeelPhaseShift");root.Position=FloorPoint(point);
            var rings=Enumerable.Range(0,2).Select(i=>FeelArc(root,"PhaseRing_"+i,r,2.6f,0,Mathf.Tau,new Color("#ffc397"),-1)).ToArray();
            AddNativeFX(root,"feel",.7f,3,(p,k)=>{
                for(int i=0;i<2;i++){
                    float q=Math.Max(1,r*(1+FeelEase(p)*(1.8f-i*.7f)))/r;
                    rings[i].Position=new Vector3(0,.19f,0);rings[i].Scale=new Vector3(q,1,q);
                    // Fixed mesh stroke scales with radius; Canvas uses 2*k+.6px.
                    SetFXAlpha(rings[i],k*.7f);
                }
            });
        }
        async Task VerifyFeelEnemyEvents(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                R.phase="combat";R.x=R.z=0;R.enemies.Clear();R.projectiles.Clear();Rebuild();
                var dart=CombatRules.Spawn(R,"dart",0,3);
                dart.wind=.05f;dart.aimX=0;dart.aimZ=0;
                uint rng=R.combatRng;
                CombatSimulation.TickDart(R,dart,.06f,FX);
                var shot=nativeFX.Single(f=>f.kind=="FeelEnemyFire");
                if(Math.Abs(shot.life-.13f)>.0001f||R.projectiles.Count!=1||R.combatRng!=rng)throw new Exception("Enemy feel dart route");
                var front=shot.root.GetNode<MeshInstance3D>("MuzzleFront");var scale=front.Scale.X;
                AdvanceNativeFX(.05f);
                if(front.Scale.X>=scale||Math.Abs(shot.root.Rotation.Y-Mathf.Pi/2)>.001f)throw new Exception("Enemy feel muzzle motion/aim");
                SyncArt(0);await Capture("feel_enemy_muzzle");
                AdvanceNativeFX(.14f);if(nativeFX.Contains(shot))throw new Exception("Enemy feel expiry");
                var ram=CombatRules.Spawn(R,"ram",0,2);
                ram.wind=.05f;ram.aimX=0;ram.aimZ=0;
                CombatSimulation.TickRam(R,ram,.06f,FX);
                var wake=nativeFX.Single(f=>f.kind=="FeelRamFire");
                if(Math.Abs(wake.life-.32f)>.0001f||ram.chargeTime<=0)throw new Exception("Enemy feel ram route");
                var trail=wake.root.GetNode<MeshInstance3D>("RamWake_0");float len=trail.Scale.X;
                AdvanceNativeFX(.12f);if(trail.Scale.X<=len)throw new Exception("Enemy feel wake growth");
                SyncArt(0);await Capture("feel_ram_wake");AdvanceNativeFX(.33f);
                var mortar=CombatRules.Spawn(R,"mortar",2,3);
                mortar.cryo=false;mortar.wind=.05f;mortar.aimX=2;mortar.aimZ=2;
                float hp=R.hp;
                CombatSimulation.TickMortar(R,mortar,.06f,FX);
                var impact=nativeFX.Single(f=>f.kind=="FeelRamFire");
                if(impact.root.Position.DistanceTo(P(2,2))>.001f||R.hp!=hp)throw new Exception("Enemy feel mortar committed location");
                AdvanceNativeFX(.10f);SyncArt(0);await Capture("feel_mortar_wake");AdvanceNativeFX(.33f);
                R.roomTime=2;
                var boss=CombatRules.Spawn(R,"boss",0,2);
                boss.bossIndex=0;boss.phase2=true;boss.wind=.05f;boss.attackPattern="volley";boss.aimX=0;boss.aimZ=0;
                BossTactics.Tick(R,boss,.06f,FX);
                if(nativeFX.Count(f=>f.kind=="FeelEnemyFire")!=1)throw new Exception("Enemy feel boss volley route");
                AdvanceNativeFX(.14f);
                boss.bossIndex=10;boss.phase2=false;boss.hp=boss.maxHp*.49f;boss.wind=0;boss.attack=10;
                BossTactics.Tick(R,boss,0,FX);
                var phase=nativeFX.Single(f=>f.kind=="FeelPhaseShift");
                if(!boss.phase2||Math.Abs(phase.life-.7f)>.0001f)throw new Exception("Enemy feel boss phase route");
                var ring=phase.root.GetNode<MeshInstance3D>("PhaseRing_0");
                AdvanceNativeFX(.2f);if(ring.Scale.X<=1)throw new Exception("Enemy feel phase expansion");
                BossTactics.Tick(R,boss,0,FX);
                if(nativeFX.Count(f=>f.kind=="FeelPhaseShift")!=1)throw new Exception("Enemy feel phase repeats");
                SyncArt(0);await Capture("feel_boss_phase_shift");AdvanceNativeFX(.71f);
                if(nativeFX.Any(f=>f.kind=="FeelPhaseShift"||f.kind=="FeelEnemyFire"||f.kind=="FeelRamFire"))throw new Exception("Enemy feel cleanup");
                GD.Print("G1_R_FEEL_ENEMY_EVENTS_OK routes=5 captures=4");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
