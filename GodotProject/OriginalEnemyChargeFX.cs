using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        // Brief launch flash, not a second damaging or full-length movement trace.
        void OriginalRamLaunch(Vector3 a,Vector3 b){
            a=FloorPoint(a);b=FloorPoint(b);var d=b-a;if(d.LengthSquared()<.000001f)return;
            var root=FXRoot("RamLaunch");root.Position=a;
            var glow=FXLight(root,"RamLight","warm",.4f,Vector3.Zero);
            float angle=Mathf.Atan2(d.Z,d.X);
            var rays=Enumerable.Range(0,5).Select(i=>ArtifactStroke(root,"LaunchRay"+i,7,1.4f,new Color("#ffc08b"))).ToArray();
            AddNativeFX(root,"ram-launch",.28f,3,(k,fade)=>{
                SetFXAlpha(glow,.55f*fade);
                for(int i=0;i<5;i++)SetRadialStroke(rays[i],angle+(i-2)*.34f,(8+17*k)/ArtPixelsPerUnit,.29f,1,fade);
            });
        }
        void OriginalMortarImpact(Vector3 a,float radius){
            var root=FXRoot("MortarImpact");root.Position=FloorPoint(a);
            var glow=ArtifactRadial(root,"MortarLight",new[]{new Color("#ffc08bb0"),new Color("#e8a56a45"),new Color("#e8a56a00")},new[]{0f,.45f,1f},2);
            var ring=GradientMesh(root,"MortarRing",t=>Ring(t,1,2/(radius*ArtPixelsPerUnit),new Color("#ffc08b")),.28f,3);
            var rays=Enumerable.Range(0,12).Select(i=>ArtifactStroke(root,"ImpactRay"+i,7,1.4f,new Color("#ffc08b"))).ToArray();
            AddNativeFX(root,"mortar-impact",.35f,3,(k,fade)=>{
                float r=radius*(.3f+.7f*k);glow.Scale=ring.Scale=new Vector3(r,1,r);
                SetFXAlpha(glow,fade);SetFXAlpha(ring,fade);
                for(int i=0;i<12;i++)SetRadialStroke(rays[i],i*Mathf.Tau/12,(.3f+.8f*k)*radius,.29f,1,fade);
            });
        }
        async Task VerifyEnemyCharge(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            string file=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"overstack-charge-"+Guid.NewGuid()+".json");
            try{
                AdvanceNativeFX(2);R.phase="combat";R.enemies.Clear();R.projectiles.Clear();R.artifacts.Clear();
                R.x=R.z=0;R.hp=CombatRules.MaxHp(R);R.invulnerability=0;
                var e=CombatRules.Spawn(R,"ram",-1.5f,0);e.attack=0;
                CombatSimulation.TickRam(R,e,0,FX);SyncArt(0);
                if(e.wind!=CombatSimulation.RamWind||!warnings.ContainsKey(e.id))throw new Exception("Ram warning");
                await Capture("original_ram_warning");
                CombatSimulation.TickRam(R,e,.81f,FX);SyncArt(0);
                if(e.chargeTime!=CombatSimulation.RamCharge||e.x!=-1.5f||warnings.ContainsKey(e.id))throw new Exception("Ram launch state");
                CombatSimulation.TickRam(R,e,.1f,FX);SyncArt(0);
                if(Math.Abs(e.x+.98f)>.001f||e.chargeHit)throw new Exception("Ram intermediate movement");
                if(!ProfileStoreGodot.WriteAt(profile,file))throw new Exception("Charge save");
                profile=ProfileStoreGodot.LoadAt(file);e=R.enemies.Single();
                if(Math.Abs(e.chargeTime-.44f)>.001f||Math.Abs(e.chargeVX-5.2f)>.001f)throw new Exception("Charge restore");
                Rebuild();await Capture("original_ram_charge");
                float hp=R.hp;CombatSimulation.TickRam(R,e,.1f,FX);
                if(!e.chargeHit||R.hp>=hp)throw new Exception("Ram collision");
                hp=R.hp;R.invulnerability=0;CombatSimulation.TickRam(R,e,.1f,FX);
                if(R.hp!=hp)throw new Exception("Repeated ram hit");
                R.enemies.Clear();var mortar=CombatRules.Spawn(R,"mortar",0,2);mortar.cryo=false;mortar.attack=0;
                CombatSimulation.TickMortar(R,mortar,0,FX);SyncArt(0);
                if(mortar.wind!=CombatSimulation.MortarWind)throw new Exception("Mortar wind");
                await Capture("original_mortar_warning");
                R.invulnerability=0;R.x=.95f;R.z=0;hp=R.hp;
                CombatSimulation.TickMortar(R,mortar,1.06f,FX);
                if(R.hp>=hp||mortar.attack!=2.65f||!nativeFX.Any(n=>n.group=="mortar-impact"))throw new Exception("Mortar impact");
                await Capture("original_mortar_impact");
                GD.Print("G1_R_ENEMY_CHARGE_OK warning flight disk restore single collision mortar");
            }finally{
                profile=snapshot;Rebuild();
                foreach(string suffix in new[]{"",".tmp",".bak"})if(System.IO.File.Exists(file+suffix))System.IO.File.Delete(file+suffix);
            }
        }
    }
}
