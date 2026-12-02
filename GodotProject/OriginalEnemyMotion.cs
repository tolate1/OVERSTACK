using Godot;
using System;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        // Original 000.part feelRecoil(): only surviving direct-shot impacts.
        // Never translate the simulation root or any targeting/telegraph node.
        void RegisterEnemyImpact(int id,float x,float z,bool critical){
            if(!originalEnemyVisuals.TryGetValue(id,out var v))return;
            v.impactAt=Time.GetTicksMsec()/1000.0;
            v.impactLife=critical?.24f:.19f;
            v.impactDirection=new Vector2(x-R.x,z-R.z).Normalized();
        }
        static float ImpactEnvelope(double age,float life){
            if(age<=0||age>=life)return 0;
            float t=(float)(age/life);
            return Mathf.Sin(Mathf.Pi*t)*Mathf.Pow(1-t,1.3f);
        }
        void SyncEnemyImpact(EnemyState e,EnemyVisual v,double now){
            float k=ImpactEnvelope(now-v.impactAt,v.impactLife),scale=1+k*.11f;
            var shift=P(v.impactDirection.X*k*3.2f/ArtPixelsPerUnit,v.impactDirection.Y*k*3.2f/ArtPixelsPerUnit);
            v.pivot.Position=shift;v.pivot.Scale=new Vector3(scale,1,scale);
            if(v.shadowPivot!=null){
                v.shadowPivot.Position=ArtOffset(4,5,.008f)+shift;
                v.shadowPivot.Scale=v.pivot.Scale;
            }else{
                float r=CombatRules.EnemyRadius(e)*scale;
                v.shadowA.Position=ArtOffset(3,r*.25f+3,.008f)+shift;
                v.shadowA.Scale=v.pivot.Scale;
            }
        }
        static int InterceptorExhaustFrame(EnemyState e,float time,float fireAt,int pose){
            float p=e.wind>0?Mathf.Clamp(1-e.wind/Math.Max(.001f,e.windTotal),0,1):0;
            float age=time-fireAt,boost=age>=0&&age<.32f?1-age/.32f:0;
            int len=Math.Clamp(Mathf.FloorToInt(5+9*p+13*boost+.5f),5,27);
            return (Math.Clamp(pose,-6,6)+6)*23+len-5;
        }
        void SyncInterceptorExhaust(EnemyState e,EnemyVisual v,int pose,bool flash){
            if(v.exhaust==null)return;
            v.exhaust.Visible=R.phase=="combat"&&e.hp>0&&!flash;
            if(!v.exhaust.Visible)return;
            int frame=InterceptorExhaustFrame(e,R.activeTime,v.fireAt,pose);
            if(frame==v.exhaustFrame)return;
            var mat=(StandardMaterial3D)v.exhaust.MaterialOverride;
            mat.Uv1Scale=new Vector3(95f/1666,95f/1764,1);
            mat.Uv1Offset=new Vector3((frame%17*98+1.5f)/1666,(frame/17*98+1.5f)/1764,0);
            v.exhaustFrame=frame;
        }
        async Task VerifyEnemyMotionArt(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                R.phase="combat";R.enemies.Clear();R.x=0;R.z=0;
                var e=CombatRules.Spawn(R,"interceptor",0,2);e.hp=e.maxHp=10000;e.wind=0;
                Rebuild();SyncArt(0);
                var v=originalEnemyVisuals[e.id];var tex=((StandardMaterial3D)v.exhaust.MaterialOverride).AlbedoTexture;
                if(tex.GetWidth()!=1666||tex.GetHeight()!=1764||!v.exhaust.Visible||v.exhaustFrame!=138)throw new Exception("Interceptor idle exhaust");
                e.windTotal=1;e.wind=.5f;SyncArt(0);
                if(v.exhaustFrame!=212||!v.exhaust.Visible)throw new Exception("Interceptor wind exhaust "+v.exhaustFrame);
                await Capture("interceptor_exhaust_wind");
                e.wind=0;SyncArt(0);
                if(v.exhaustFrame!=13)throw new Exception("Interceptor recoil exhaust "+v.exhaustFrame);
                await Capture("interceptor_exhaust_recoil");
                float x=e.x,z=e.z;int rngBefore=R.kills;
                CombatRules.Hit(R,e,1,"shot",FX);SyncArt(0);
                if(v.impactAt<0||v.exhaust.Visible)throw new Exception("Impact routing/flash exhaust");
                SyncEnemyImpact(e,v,v.impactAt+.07);
                if(v.pivot.Position.Z<=0||v.pivot.Scale.X<=1||e.x!=x||e.z!=z||R.kills!=rngBefore)throw new Exception("Presentation changed simulation");
                SyncEnemyImpact(e,v,v.impactAt+.25);
                if(v.pivot.Position.LengthSquared()>.000001f||Math.Abs(v.pivot.Scale.X-1)>.0001f)throw new Exception("Impact cleanup");
                R.phase="reward";SyncArt(0);if(v.exhaust.Visible)throw new Exception("Inactive exhaust");
                GD.Print("G1_R_ENEMY_MOTION_ART_OK exhaust_frames=299 impact=true");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
