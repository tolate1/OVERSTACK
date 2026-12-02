using Godot;
using System;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        Node3D lanceMount,lanceRecoil;
        MeshInstance3D lanceBody;
        int lancePose=-1;
        const int LanceSteps=120,LanceColumns=11,LanceWidth=128,LanceHeight=48,LancePitchX=130,LancePitchY=50;
        void ResetLanceMount(){lanceMount=lanceRecoil=null;lanceBody=null;lancePose=-1;}
        // The sealed Canvas function supplies all colors, gradient stops,
        // strokes, fractional fill coverage and threshold LED states.
        // Floor quantization preserves the source 1/3, 2/3 and ready thresholds.
        static int LancePose(float charge)=>charge>=1?LanceSteps:Math.Clamp(Mathf.FloorToInt(Mathf.Clamp(charge,0,1)*LanceSteps),0,LanceSteps-1);
        void SetLancePose(int pose){
            if(lancePose==pose)return;
            var mat=(StandardMaterial3D)lanceBody.MaterialOverride;
            mat.Uv1Scale=new Vector3((LanceWidth-1f)/(LanceColumns*LancePitchX),(LanceHeight-1f)/(LanceColumns*LancePitchY),1);
            mat.Uv1Offset=new Vector3((pose%LanceColumns*LancePitchX+1.5f)/(LanceColumns*LancePitchX),(pose/LanceColumns*LancePitchY+1.5f)/(LanceColumns*LancePitchY),0);
            lancePose=pose;
        }
        void BuildLanceMount(){
            lanceMount=new Node3D{Name="DorsalLance452"};world.AddChild(lanceMount);
            lanceRecoil=new Node3D{Name="Recoil"};lanceMount.AddChild(lanceRecoil);
            lanceBody=OriginalPlane(lanceRecoil,"SourceTurret","combat_atlas/lance_charge",32f/ArtPixelsPerUnit,12f/ArtPixelsPerUnit,new Vector2(.5f,.5f),.28f,4);
            // OriginalPlane uses negative screen axes; the established turret
            // pivot uses simulation +X/+Z. Keep the existing aiming convention.
            lanceBody.Rotation=new Vector3(0,Mathf.Pi,0);
            lancePose=-1;
        }
        void SyncLanceMount(){
            if(R.Stacks("lance")==0){Remove(lanceMount);ResetLanceMount();return;}
            if(!GodotObject.IsInstanceValid(lanceMount))BuildLanceMount();
            var target=CombatSimulation.LanceAim(R);
            float age=R.activeTime-R.lanceLast,angle=age>=0&&age<.24f?R.lanceAngle:target!=null?Mathf.Atan2(target.z-R.z,target.x-R.x):Mathf.Atan2(R.facingZ,R.facingX);
            float charge=Mathf.Clamp(1-R.lanceClock/4.5f,0,1),recoil=age>=0?Mathf.Max(0,1-age/.2f)*1.6f:0;
            lanceMount.Position=P(R.x,R.z);lanceMount.Rotation=new Vector3(0,-angle,0);
            lanceRecoil.Position=new Vector3(-recoil/ArtPixelsPerUnit,0,0);
            SetLancePose(LancePose(charge));
        }
        void SyncHeatMarks(EnemyState e,Node3D n,EnemyVisual v){
            bool hot=R.phase=="combat"&&e.hp>0&&CombatRules.Pair(R,"lance","rocket")&&e.heatUntil>R.activeTime&&!(e.kind=="chameleon"&&e.wind<=0&&CombatRules.Distance(R.x,R.z,e.x,e.z)>1.1f);
            if(!hot){if(GodotObject.IsInstanceValid(v.heatMarks))v.heatMarks.Visible=false;return;}
            if(!GodotObject.IsInstanceValid(v.heatMarks)){
                v.heatMarks=new Node3D{Name="ThermalMarks451"};n.AddChild(v.heatMarks);
                float r=CombatRules.EnemyRadius(e)*.65f;
                GradientMesh(v.heatMarks,"HeatStrokes",t=>{
                    for(int i=0;i<3;i++){
                        float a=1.1f+i*2.1f,x=Mathf.Cos(a)*r,y=Mathf.Sin(a)*r;
                        Strip(t,ArtOffset(x-1,y+1),ArtOffset(x+1,y-2),1.8f/ArtPixelsPerUnit,new Color("#ffd7a0"),new Color("#ffd7a0"));
                    }
                },.31f,4);
            }
            v.heatMarks.Visible=true;
            SetFXAlpha((MeshInstance3D)v.heatMarks.GetChild(0),.35f+.55f*Mathf.Clamp((e.heatUntil-R.activeTime)/3,0,1));
        }
        async Task VerifyLanceMount(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                R.phase="combat";R.enemies.Clear();R.x=0;R.z=0;
                if(R.Stacks("lance")==0)CombatRules.Grant(R,"lance");
                if(R.Stacks("rocket")==0)CombatRules.Grant(R,"rocket");
                if(R.Stacks("needle")==0)CombatRules.Grant(R,"needle");
                var e=CombatRules.Spawn(R,"ram",0,2);e.hp=e.maxHp=10000;
                R.lanceClock=0;SyncArt(0);
                if(lanceMount==null||lancePose!=120||lanceBody==null)throw new Exception("Lance ready mount");
                var tex=((StandardMaterial3D)lanceBody.MaterialOverride).AlbedoTexture;
                if(tex.GetWidth()!=1430||tex.GetHeight()!=550)throw new Exception("Lance atlas dimensions");
                if(LancePose(0)!=0||LancePose(.329f)!=39||LancePose(1f/3)!=40||LancePose(.665f)!=79||LancePose(2f/3)!=80||LancePose(.999f)!=119||LancePose(1)!=120)throw new Exception("Lance charge thresholds");
                await Capture("original_lance_ready");
                CombatSimulation.TickLance(R,FX);SyncArt(0);
                if(lancePose!=0||Math.Abs(lanceRecoil.Position.X)<.02f||!originalEnemyVisuals[e.id].heatMarks.Visible)throw new Exception("Lance recoil/heat");
                await Capture("original_lance_mount_and_heat");
                R.activeTime+=.25f;R.lanceClock=4.25f;SyncArt(0);
                if(Math.Abs(lanceRecoil.Position.X)>.001f||lancePose<6||lancePose>7)throw new Exception("Lance recovery");
                R.lanceClock=2.25f;SyncArt(0);
                if(lancePose!=60)throw new Exception("Lance half charge");
                await Capture("original_lance_half_charge");
                R.activeTime+=3;SyncArt(0);
                if(originalEnemyVisuals[e.id].heatMarks.Visible)throw new Exception("Heat expiration");
                GD.Print("G1_R_LANCE_MOUNT_OK charge recoil heat expiration source_poses=121");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
