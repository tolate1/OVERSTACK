using Godot;
using System;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        // Exact 024.part source statuses, centered on the simulation actor,
        // not the rotated/recoiling art. No duplicated attack-zone warnings.
        static void StatusArc(SurfaceTool t,float radius,float width,float start,float sweep,Color color){
            int count=Math.Max(8,Mathf.CeilToInt(Math.Abs(sweep)*16));
            for(int i=0;i<count;i++){
                float a=start+sweep*i/count,b=start+sweep*(i+1)/count;
                var p0=ArtOffset(Mathf.Cos(a)*(radius-width/2),Mathf.Sin(a)*(radius-width/2));
                var p1=ArtOffset(Mathf.Cos(a)*(radius+width/2),Mathf.Sin(a)*(radius+width/2));
                var q0=ArtOffset(Mathf.Cos(b)*(radius-width/2),Mathf.Sin(b)*(radius-width/2));
                var q1=ArtOffset(Mathf.Cos(b)*(radius+width/2),Mathf.Sin(b)*(radius+width/2));
                FXVert(t,p0,color);FXVert(t,p1,color);FXVert(t,q1,color);
                FXVert(t,p0,color);FXVert(t,q1,color);FXVert(t,q0,color);
            }
        }
        MeshInstance3D StatusRect(Node3D root,string name,string hex,int layer){
            var material=new StandardMaterial3D{AlbedoColor=new Color(hex),
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,CullMode=BaseMaterial3D.CullModeEnum.Disabled,
                Transparency=BaseMaterial3D.TransparencyEnum.Alpha,DepthDrawMode=BaseMaterial3D.DepthDrawModeEnum.Disabled,RenderPriority=layer};
            var mesh=new MeshInstance3D{Name=name,Mesh=IndicatorQuad,MaterialOverride=material,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,Visible=false};
            root.AddChild(mesh);return mesh;
        }
        static void StatusRectPose(MeshInstance3D node,float x,float y,float w,float h,float height){
            node.Position=ArtOffset(x+w/2,y+h/2,height);
            node.Scale=new Vector3(w/ArtPixelsPerUnit,1,h/ArtPixelsPerUnit);
        }
        void SyncEnemyStatus(EnemyState e,Node3D n,EnemyVisual v){
            float r=CombatRules.EnemyRadius(e);
            bool living=e.hp>0,wind=living&&e.wind>0,slow=living&&e.slow>0,phase=living&&e.kind=="boss"&&e.phase2;
            bool health=living&&e.kind!="boss"&&(e.hp<e.maxHp||e.role=="elite");
            if(v.statusRadius!=r){
                foreach(var m in new[]{v.statusWindArcs,v.statusWindRing,v.statusSlow,v.statusPhase})
                    if(GodotObject.IsInstanceValid(m))Remove(m);
                v.statusWindArcs=v.statusWindRing=v.statusSlow=v.statusPhase=null;v.statusRadius=r;
            }
            if(wind&&v.statusWindArcs==null){
                v.statusWindArcs=GradientMesh(n,"SourceWindBrackets",t=>{
                    foreach(float a in new[]{0f,Mathf.Pi})StatusArc(t,r+2,1.1f,a-.45f,.9f,new Color("#ffbd83c0"));
                },.215f,-1);
                v.statusWindRing=GradientMesh(n,"SourceWindRing",t=>StatusArc(t,r+3,1.3f,0,Mathf.Tau,new Color("#ffb17a")),.265f,4);
            }
            if(slow&&v.statusSlow==null)v.statusSlow=GradientMesh(n,"SourceSlowRing",t=>StatusArc(t,r+5,2,0,Mathf.Tau,new Color("#98e6f4")),.263f,3);
            if(phase&&v.statusPhase==null)v.statusPhase=GradientMesh(n,"SourceBossPhase2",t=>StatusArc(t,r+5,1.8f,0,Mathf.Tau,new Color("#ffb17a")),.267f,5);
            if(v.statusWindArcs!=null){v.statusWindArcs.Visible=wind;v.statusWindRing.Visible=wind;}
            if(v.statusSlow!=null)v.statusSlow.Visible=slow;
            if(v.statusPhase!=null)v.statusPhase.Visible=phase;
            if(health&&v.statusHpBack==null){
                v.statusHpBack=StatusRect(n,"SourceEnemyHealthBack","#10161c",4);
                v.statusHpFill=StatusRect(n,"SourceEnemyHealthFill","#efab8b",5);
            }
            if(v.statusHpBack==null)return;
            float fraction=Mathf.Clamp(e.hp/Math.Max(.001f,e.maxHp),0,1);
            v.statusHpBack.Visible=health;v.statusHpFill.Visible=health&&fraction>0;
            if(!health)return;
            StatusRectPose(v.statusHpBack,-r,-r-8,r*2,4,.265f);
            StatusRectPose(v.statusHpFill,-r,-r-8,r*2*fraction,3,.266f);
        }
        async Task VerifyEnemyStatusArt(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                R.phase="combat";R.enemies.Clear();R.invulnerability=0;R.x=R.z=0;
                var e=CombatRules.Spawn(R,"ram",0,2);e.hp=e.maxHp=100;Rebuild();SyncArt(0);
                var v=originalEnemyVisuals[e.id];
                if(v.statusHpBack!=null||v.statusWindRing!=null||v.statusSlow!=null)throw new Exception("Idle status allocations");
                e.hp=40;e.windTotal=1;e.wind=.5f;e.slow=1;SyncArt(0);
                float r=CombatRules.EnemyRadius(e);
                if(!v.statusHpFill.Visible||!v.statusWindRing.Visible||!v.statusWindArcs.Visible||!v.statusSlow.Visible)throw new Exception("Enemy active status");
                if(Math.Abs(v.statusHpFill.Scale.X-r*2*.4f/ArtPixelsPerUnit)>.0001f||Math.Abs(v.statusHpFill.Position.X-(r-r*.4f)/ArtPixelsPerUnit)>.0001f)throw new Exception("HP left anchored fill");
                await Capture("enemy_status_wind_slow_health");
                e.hp=e.maxHp;e.wind=e.slow=0;SyncArt(0);
                if(v.statusHpBack.Visible||v.statusWindRing.Visible||v.statusSlow.Visible)throw new Exception("Enemy status cleanup");
                e.role="elite";SyncArt(0);if(!v.statusHpBack.Visible)throw new Exception("Full health elite");
                R.enemies.Clear();var boss=CombatRules.Spawn(R,"boss",0,2,2);
                boss.hp=boss.maxHp*.5f;boss.phase2=true;boss.slow=1;SyncArt(0);
                var w=originalEnemyVisuals[boss.id];
                if(w.statusHpBack!=null||!w.statusPhase.Visible||!w.statusSlow.Visible)throw new Exception("Boss phase ring/no ordinary HP bar");
                await Capture("boss_phase2_status");
                boss.phase2=false;boss.slow=0;SyncArt(0);
                if(w.statusPhase.Visible||w.statusSlow.Visible)throw new Exception("Boss ring expiry");
                R.artifacts.Clear();R.artifacts.Add(new ArtifactStack{id="inverter",count=1});
                R.inverterClock=0;R.hp=CombatRules.MaxHp(R)*.4f;R.invulnerability=.2f;SyncArt(0);
                VerifyIndicator("inverter_led0",true,"#e7b5ee");
                if(Math.Abs(((StandardMaterial3D)hullIndicators["inverter_led0"].MaterialOverride).AlbedoColor.A-1)>.0001f)throw new Exception("Inverter separate opacity");
                await Capture("hull_inverter_low_hp");
                R.hp=CombatRules.MaxHp(R);SyncArt(0);VerifyIndicator("inverter_led0",true,"#a08caf");
                R.inverterClock=1;SyncArt(0);VerifyIndicator("inverter_led0",true,"#514b59");
                R.artifacts.Clear();SyncArt(0);VerifyIndicator("inverter_led0",false);
                GD.Print("G1_R_ENEMY_STATUS_ART_OK rings=4 elite_hp=true inverter=true");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
