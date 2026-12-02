using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        void SyncDesignation(EnemyState e,Node3D n,EnemyVisual v){
            bool visible=CombatSimulation.IsDesignated(R,e);
            if(!visible){if(GodotObject.IsInstanceValid(v.designation))v.designation.Visible=false;return;}
            if(!GodotObject.IsInstanceValid(v.designation)){
                v.designation=AuxPoly(n,"FireDesignation446","#f6d69d","#433a29",.32f,-5,-3,5,-3,0,3);
            }
            v.designation.Visible=true;
            // Source marker is 14px above the body radius in screen coordinates.
            v.designation.Position=ArtOffset(0,-CombatRules.EnemyRadius(e)-14,.32f);
            v.designation.Rotation=new Vector3(0,Mathf.Pi,0);
            SetFXAlpha(v.designation,Mathf.Clamp((R.fireLinkUntil-R.activeTime)/.3f,0,1));
        }
        void OriginalFireLink(Vector3 a,Vector3 b){
            a=FloorPoint(a);b=FloorPoint(b);if(a.DistanceTo(b)<.001f)return;
            var root=FXRoot("FireLink446");float angle=Mathf.Atan2(b.Z-a.Z,b.X-a.X);
            var beam=GradientMesh(root,"CoordinatedTrace",t=>{
                Strip(t,a,b,8/ArtPixelsPerUnit,new Color("#d7aa6744"),new Color("#d7aa6744"));
                Strip(t,a,b,2.4f/ArtPixelsPerUnit,new Color("#fff0c8"),new Color("#fff0c8"));
            },.28f,3);
            var from=FXLight(root,"LinkMuzzle","gold",20/ArtPixelsPerUnit,a);
            var to=FXLight(root,"LinkImpact","gold",25/ArtPixelsPerUnit,b);
            var rays=Enumerable.Range(0,2).Select(i=>ArtifactStroke(root,"LinkRay"+i,5,1.8f,new Color("#ffe1a0"))).ToArray();
            AddNativeFX(root,"fire-link",.28f,3,(k,fade)=>{
                SetFXAlpha(beam,fade);SetFXAlpha(from,.45f*fade);SetFXAlpha(to,.55f*fade);
                for(int i=0;i<2;i++){
                    SetRadialStroke(rays[i],angle+Mathf.Pi+(i==0?-.65f:.65f),(7+16*k)/ArtPixelsPerUnit,.29f,1,fade);
                    rays[i].Position+=b;
                }
            });
        }
        void OriginalServiceLoop(Vector3 a,Vector3 b){
            a=FloorPoint(a);b=FloorPoint(b);if(a.DistanceTo(b)<.001f)return;
            var root=FXRoot("ServiceLoop448");
            var beam=GradientMesh(root,"ServiceTrace",t=>Strip(t,a,b,3/ArtPixelsPerUnit,new Color("#84d2cf70"),new Color("#84d2cf70")),.28f,3);
            var dot=AuxDot(root,"ServicePacket",0,0,2.6f,"#ddfff3",.29f);
            AddNativeFX(root,"service-loop",.38f,3,(k,fade)=>{
                SetFXAlpha(beam,fade);dot.Position=a.Lerp(b,k)+Vector3.Up*.29f;SetFXAlpha(dot,fade);
            });
        }
        async Task VerifyAuxiliarySynergies(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                R.phase="combat";R.enemies.Clear();R.x=0;R.z=0;
                foreach(string id in new[]{"escort","outpost","medic","reflect"})if(R.Stacks(id)==0)CombatRules.Grant(R,id);
                var p=CombatSimulation.EscortPosition(R);
                var e=CombatRules.Spawn(R,"ram",p.x,p.z+.5f);e.hp=e.maxHp=10000;
                R.escortClock=0;R.outpost=null;
                CombatSimulation.TickAuxiliary(R,0,FX);SyncArt(0);
                if(R.fireLinkId!=e.id||!originalEnemyVisuals[e.id].designation.Visible)throw new Exception("Designation marker");
                await Capture("original_fire_designation");
                R.outpost=new OutpostState{x=e.x+.5f,z=e.z,shot=0};
                float before=e.hp;
                CombatSimulation.TickAuxiliary(R,0,FX);SyncArt(0);
                if(R.fireLinkId!=0||originalEnemyVisuals[e.id].designation.Visible||
                    Math.Abs(before-e.hp-.9f*CombatRules.Damage(R)*R.Stacks("outpost"))>.01f||
                    !nativeFX.Any(n=>n.group=="fire-link"))throw new Exception("Designated shot");
                R.medicClock=3;
                if(!CombatSimulation.ServiceLoop(R,FX)||R.medicClock!=1||!nativeFX.Any(n=>n.group=="service-loop"))throw new Exception("Service link");
                await Capture("original_coordinated_and_service");
                GD.Print("G1_R_AUX_SYNERGIES_OK designation consumed service packet");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
