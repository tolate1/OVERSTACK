using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        // Source tactical impact lasts .58s; repair beam .35s. Native
        // presentation shares committed endpoints, with source-inspired styling.
        void OriginalTacticalTrace(Vector3 a,Vector3 b,string kind){
            a=FloorPoint(a);b=FloorPoint(b);if(a.DistanceTo(b)<.001f)return;
            bool repair=kind=="enemy-repair",intercept=kind=="interceptor-impact";
            var root=FXRoot("Tactical_"+kind);
            var col=new Color(repair?"#a8dfc7":"#ffc08b");
            float width=repair?2.4f:intercept?9:5;
            var halo=GradientMesh(root,"TraceHalo",t=>Strip(t,a,b,(width+6)/ArtPixelsPerUnit,col,col),.28f,2);
            var core=GradientMesh(root,"TraceCore",t=>Strip(t,a,b,width/ArtPixelsPerUnit,col,col),.29f,3);
            var light=FXLight(root,"ContactLight",repair?"blue":"warm",.4f,b);
            var rays=Enumerable.Range(0,repair?4:6).Select(i=>ArtifactStroke(root,"ContactRay"+i,5,1.3f,col)).ToArray();
            AddNativeFX(root,kind,repair?.35f:.58f,3,(k,fade)=>{
                SetFXAlpha(halo,fade*.22f);SetFXAlpha(core,fade);SetFXAlpha(light,fade*.4f);
                for(int i=0;i<rays.Length;i++){
                    SetRadialStroke(rays[i],i*Mathf.Tau/rays.Length,(5+16*k)/ArtPixelsPerUnit,.29f,1,fade);rays[i].Position+=b;
                }
            });
        }
        async Task VerifyTacticalEnemies(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                AdvanceNativeFX(2);R.phase="combat";R.enemies.Clear();R.projectiles.Clear();R.artifacts.Clear();
                R.x=R.z=0;R.hp=CombatRules.MaxHp(R);R.invulnerability=0;
                var sniper=CombatRules.Spawn(R,"sniper",-2,0);sniper.attack=0;
                CombatSimulation.TickTacticalEnemy(R,sniper,0,FX);SyncArt(0);
                if(sniper.wind!=1.15f||!warnings.ContainsKey(sniper.id)||CombatSimulation.TacticalEnemyZones(sniper).Single().half!=.24f)throw new Exception("Sniper warning");
                await Capture("original_sniper_warning");
                R.z=1;float hp=R.hp;
                CombatSimulation.TickTacticalEnemy(R,sniper,1.16f,FX);SyncArt(0);
                if(R.hp!=hp||sniper.attack!=2.2f||!nativeFX.Any(n=>n.group=="sniper-impact"))throw new Exception("Sniper committed miss");
                R.enemies.Clear();R.x=R.z=0;
                var repair=CombatRules.Spawn(R,"repair",0,2);repair.attack=0;
                var ally=CombatRules.Spawn(R,"ram",.5f,2);ally.hp=ally.maxHp*.5f;
                float before=ally.hp,expected=Math.Min(ally.maxHp*.12f,16*CombatRules.Difficulty(R));
                CombatSimulation.TickTacticalEnemy(R,repair,0,FX);
                if(repair.repairTargetId!=ally.id||repair.wind!=.9f)throw new Exception("Repair target");
                CombatSimulation.TickTacticalEnemy(R,repair,.91f,FX);SyncArt(0);
                if(Math.Abs(ally.hp-before-expected)>.001f||repair.charges!=2||!nativeFX.Any(n=>n.group=="enemy-repair"))throw new Exception("Repair amount");
                await Capture("original_enemy_repair");
                R.enemies.Clear();R.x=3;R.z=0;
                var interceptor=CombatRules.Spawn(R,"interceptor",2.4f,0);interceptor.attack=0;
                CombatSimulation.TickTacticalEnemy(R,interceptor,0,FX);SyncArt(0);
                var zone=CombatSimulation.TacticalEnemyZones(interceptor).Single();
                if(Math.Abs(zone.length-.88f)>.001f||interceptor.wind!=.8f)throw new Exception("Interceptor boundary");
                await Capture("original_interceptor_warning");
                R.z=1;CombatSimulation.TickTacticalEnemy(R,interceptor,.81f,FX);SyncArt(0);
                if(Math.Abs(interceptor.x-3.28f)>.001f||!nativeFX.Any(n=>n.group=="interceptor-impact"))throw new Exception("Interceptor endpoint");
                await Capture("original_interceptor_impact");
                AdvanceNativeFX(2);
                GD.Print("G1_R_TACTICAL_ENEMIES_OK locked rail repair target clipped intercept");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
