using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        Node3D lanceMount,lanceRecoil;
        MeshInstance3D lanceCharge;
        MeshInstance3D[] lanceLeds;
        void ResetLanceMount(){lanceMount=lanceRecoil=null;lanceCharge=null;lanceLeds=null;}
        // Pixel geometry of lanceTurret452(), drawn as native planar triangles.
        // Gradient is interpolated across the plate; no generic GLB gun.
        MeshInstance3D LancePlate(Node3D root,string name,Vector2[] p,bool metal,Color flat,float layer){
            Color Metal(float y){
                float q=Mathf.Clamp((y+3.3f)/6.6f,0,1);
                Color[] c={new("#e1e3cc"),new("#9bada8"),new("#60787b"),new("#263b42")};
                float[] t={0,.35f,.48f,1};int i=q<=t[1]?0:q<=t[2]?1:2;
                return c[i].Lerp(c[i+1],(q-t[i])/(t[i+1]-t[i]));
            }
            return GradientMesh(root,name,t=>{
                Vector3 V(Vector2 a)=>new(a.X/ArtPixelsPerUnit,0,a.Y/ArtPixelsPerUnit);
                for(int i=1;i<p.Length-1;i++){
                    foreach(var v in new[]{p[0],p[i],p[i+1]})FXVert(t,V(v),metal?Metal(v.Y):flat);
                }
                if(metal)for(int i=0;i<p.Length;i++)Strip(t,V(p[i]),V(p[(i+1)%p.Length]),.55f/ArtPixelsPerUnit,new Color("#26393d"),new Color("#26393d"));
            },layer,4);
        }
        static Vector2[] LRect(float x,float y,float w,float h)=>new[]{new Vector2(x,y),new Vector2(x+w,y),new Vector2(x+w,y+h),new Vector2(x,y+h)};
        void BuildLanceMount(){
            lanceMount=new Node3D{Name="DorsalLance452"};world.AddChild(lanceMount);
            var baseDisc=GradientMesh(lanceMount,"DorsalPivot",t=>Disc(t,Vector3.Zero,8*19*2.45f/272/ArtPixelsPerUnit,new Color("#20343b")), .265f,2);
            lanceRecoil=new Node3D{Name="Recoil"};lanceMount.AddChild(lanceRecoil);
            LancePlate(lanceRecoil,"GunHousing",new[]{new Vector2(-5,-3),new Vector2(2,-3),new Vector2(5,-2),new Vector2(5,2),new Vector2(2,3),new Vector2(-5,3),new Vector2(-7,1),new Vector2(-7,-1)},true,Colors.White,.28f);
            foreach(int side in new[]{-1,1})LancePlate(lanceRecoil,"Rail"+side,new[]{new Vector2(0,side*.8f),new Vector2(11,side*.8f),new Vector2(13,side*1.7f),new Vector2(12,side*2.7f),new Vector2(0,side*2.7f)},true,Colors.White,.281f);
            LancePlate(lanceRecoil,"ChargeChannel",LRect(-3,-.65f,15,1.3f),false,new Color("#192e35"),.282f);
            lanceCharge=LancePlate(lanceRecoil,"ChargeFill",LRect(0,-.45f,15,.9f),false,Colors.White,.283f);
            lanceLeds=Enumerable.Range(0,3).Select(i=>LancePlate(lanceRecoil,"ChargeLed"+i,LRect(-5+i*2,-2.5f,1.1f,1),false,Colors.White,.284f)).ToArray();
        }
        void SyncLanceMount(){
            if(R.Stacks("lance")==0){Remove(lanceMount);ResetLanceMount();return;}
            if(!GodotObject.IsInstanceValid(lanceMount))BuildLanceMount();
            var target=CombatSimulation.LanceAim(R);
            float age=R.activeTime-R.lanceLast,angle=age>=0&&age<.24f?R.lanceAngle:target!=null?Mathf.Atan2(target.z-R.z,target.x-R.x):Mathf.Atan2(R.facingZ,R.facingX);
            float charge=Mathf.Clamp(1-R.lanceClock/4.5f,0,1),recoil=age>=0?Mathf.Max(0,1-age/.2f)*1.6f:0;
            lanceMount.Position=P(R.x,R.z);lanceMount.Rotation=new Vector3(0,-angle,0);
            lanceRecoil.Position=new Vector3(-recoil/ArtPixelsPerUnit,0,0);
            lanceCharge.Position=new Vector3(-3/ArtPixelsPerUnit,.283f,0);lanceCharge.Scale=new Vector3(Math.Max(.0001f,charge),1,1);lanceCharge.Visible=charge>0;
            ((StandardMaterial3D)lanceCharge.MaterialOverride).AlbedoColor=new Color(charge>=1?"#e1fbff":"#83cbd8");
            for(int i=0;i<3;i++)((StandardMaterial3D)lanceLeds[i].MaterialOverride).AlbedoColor=new Color(charge>=(i+1)/3f?"#d7f7ff":"#516766");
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
                if(lanceMount==null||!lanceCharge.Visible||lanceCharge.Scale.X<.99f)throw new Exception("Lance ready mount");
                CombatSimulation.TickLance(R,FX);SyncArt(0);
                if(lanceCharge.Visible||Math.Abs(lanceRecoil.Position.X)<.02f||!originalEnemyVisuals[e.id].heatMarks.Visible)throw new Exception("Lance recoil/heat");
                await Capture("original_lance_mount_and_heat");
                R.activeTime+=.25f;R.lanceClock=4.25f;SyncArt(0);
                if(Math.Abs(lanceRecoil.Position.X)>.001f||!lanceCharge.Visible)throw new Exception("Lance recovery");
                R.activeTime+=3;SyncArt(0);
                if(originalEnemyVisuals[e.id].heatMarks.Visible)throw new Exception("Heat expiration");
                GD.Print("G1_R_LANCE_MOUNT_OK charge recoil heat expiration");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
