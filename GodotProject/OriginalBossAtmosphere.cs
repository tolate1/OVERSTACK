using Godot;
using System;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        // Original source 023.part reactor430Floor and bossDamage423.
        // Fixed-size pools owned by the enemy visual; no extra scene roots
        // or allocations per rendered frame. True enemy position is unchanged.
        static void AtmosphereAlpha(MeshInstance3D plane,float alpha){
            ((StandardMaterial3D)plane.MaterialOverride).AlbedoColor=new Color(1,1,1,Mathf.Clamp(alpha,0,1));
        }
        static float AtmosphereCycle(float t)=>t-Mathf.Floor(t);
        static void AtmosphereHide(MeshInstance3D[] pool){
            if(pool==null)return;
            foreach(var p in pool)p.Visible=false;
        }
        void SyncBossAtmosphere(EnemyState e,Node3D n,EnemyVisual v,int pose){
            if(e.kind!="boss")return;
            SyncReactorFloor(e,n,v,pose);
            bool damaged=e.hp>0&&e.hp<e.maxHp*.65f;
            if(!damaged){AtmosphereHide(v.damageSmoke);AtmosphereHide(v.damageSparks);return;}
            if(v.damageSmoke==null){
                v.damageSmoke=new MeshInstance3D[8];v.damageSparks=new MeshInstance3D[5];
                for(int i=0;i<8;i++)v.damageSmoke[i]=OriginalPlane(n,"BossSmoke423_"+i,"fx_boss_smoke",1,1,new Vector2(.5f,.5f),.32f,5);
                for(int i=0;i<5;i++)v.damageSparks[i]=OriginalPlane(n,"BossSpark423_"+i,i%2==1?"fx_boss_spark_warm":"fx_boss_spark_pale",8/ArtPixelsPerUnit,4/ArtPixelsPerUnit,new Vector2(.5f,.5f),.33f,6);
            }
            float t=R.activeTime,severity=Mathf.Clamp(1-e.hp/Math.Max(.001f,e.maxHp),0,1);
            float a=t*.25f,r=CombatRules.EnemyRadius(e);
            float x=Mathf.Cos(a+2.2f)*r*.72f,y=Mathf.Sin(a+2.2f)*r*.72f;
            for(int i=0;i<8;i++){
                var smoke=v.damageSmoke[i];float q=AtmosphereCycle(t*.8f+i/8f),radius=3+q*10;
                float px=x-q*17+Mathf.Sin(i*7+q*4)*q*6,py=y-q*34;
                smoke.Position=ArtOffset(px,py,.32f);smoke.Scale=new Vector3(radius*2/ArtPixelsPerUnit,1,radius*2/ArtPixelsPerUnit);
                AtmosphereAlpha(smoke,(1-q)*severity*.70f);smoke.Visible=true;
            }
            for(int i=0;i<5;i++){
                var spark=v.damageSparks[i];float q=AtmosphereCycle(t*2.2f+i*.173f);
                spark.Visible=q<=.52f;if(!spark.Visible)continue;
                float angle=i*2.4f+a,dx=Mathf.Cos(angle),dy=Mathf.Sin(angle);
                spark.Position=ArtOffset(x+dx*(q*35-2),y+dy*(q*35-2)+q*q*12,.33f);
                spark.Rotation=new Vector3(0,-angle,0);
                AtmosphereAlpha(spark,(1-q/.52f)*Math.Min(1,severity*1.6f));
            }
        }
        void SyncReactorFloor(EnemyState e,Node3D n,EnemyVisual v,int pose){
            if(e.bossIndex!=4&&e.bossIndex!=5)return;
            bool charging=e.wind>0;
            float progress=HardwareProgress(e),recoil=charging?0:Math.Max(0,-pose/6f);
            if(R.phase!="combat"||e.hp<=0||(!charging&&recoil<=0)){AtmosphereHide(v.reactorFloor);return;}
            bool prism=e.bossIndex==4;int count=prism?3:4;
            if(v.reactorFloor==null){
                v.reactorFloor=new MeshInstance3D[count];
                for(int i=0;i<count;i++){
                    var plane=OriginalPlane(n,"ReactorFloor430_"+i,prism?"fx_reactor_prism":"fx_reactor_coil",1,1,new Vector2(.5f,.5f),.016f,-6);
                    // Godot additive light is an approximation of Canvas screen blend.
                    ((StandardMaterial3D)plane.MaterialOverride).BlendMode=BaseMaterial3D.BlendModeEnum.Add;
                    v.reactorFloor[i]=plane;
                }
            }
            float r=CombatRules.EnemyRadius(e),size=r*3.75f*BossArtScale[e.bossIndex]/192*1.16f;
            float energy=charging?.12f+.88f*progress*progress:recoil*.65f;
            float fire=Math.Max(0,pose/6f),angle=R.activeTime*.25f,c=Mathf.Cos(angle),s=Mathf.Sin(angle);
            float diameter=2*(15+r*.35f)/ArtPixelsPerUnit;
            for(int i=0;i<count;i++){
                float a=i*Mathf.Tau/count,x,y;
                if(prism){float root=-61-fire*8-recoil*5;x=-root*Mathf.Sin(a);y=root*Mathf.Cos(a);}
                else{a+=fire*.7f-recoil*.2f;x=26*Mathf.Sin(a);y=-26*Mathf.Cos(a);}
                var plane=v.reactorFloor[i];
                plane.Position=ArtOffset((x*c-y*s)*size,(x*s+y*c)*size,.016f);
                plane.Scale=new Vector3(diameter,1,diameter);
                AtmosphereAlpha(plane,.23f*energy);plane.Visible=true;
            }
        }
        async Task VerifyBossAtmosphere(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                R.phase="combat";R.enemies.Clear();R.x=0;R.z=0;R.activeTime=1;
                var e=CombatRules.Spawn(R,"boss",0,2,4);e.hp=e.maxHp=10000;e.wind=0;
                Rebuild();SyncArt(0);var v=originalEnemyVisuals[e.id];
                if(v.reactorFloor!=null||v.damageSmoke!=null)throw new Exception("Idle boss atmosphere allocated");
                e.windTotal=1;e.wind=.5f;SyncArt(0);
                if(v.reactorFloor==null||v.reactorFloor.Length!=3||!v.reactorFloor[0].Visible)throw new Exception("Prism floor");
                float alpha=((StandardMaterial3D)v.reactorFloor[0].MaterialOverride).AlbedoColor.A;
                if(Math.Abs(alpha-.23f*(.12f+.88f*.25f))>.0001f)throw new Exception("Prism floor alpha");
                await Capture("boss_prism_floor");
                e.hp=e.maxHp*.64f;SyncArt(0);
                if(v.damageSmoke==null||v.damageSmoke.Length!=8||v.damageSparks.Length!=5||!v.damageSmoke[0].Visible)throw new Exception("Boss damage atmosphere");
                var smoke=v.damageSmoke[0];var prev=smoke.Position;float x=e.x,z=e.z,hp=e.hp;int kills=R.kills;
                R.activeTime+=.1f;SyncArt(0);
                if(smoke.Position.DistanceTo(prev)<.0001f||e.x!=x||e.z!=z||e.hp!=hp||R.kills!=kills)throw new Exception("Boss smoke movement/invariance");
                await Capture("boss_damage_smoke_sparks");
                e.hp=e.maxHp*.65f;SyncArt(0);
                if(smoke.Visible||v.damageSparks[0].Visible)throw new Exception("Damage threshold");
                e.wind=0;SyncArt(0);R.activeTime+=.4f;SyncArt(0);
                if(v.reactorFloor[0].Visible)throw new Exception("Floor expiry");
                R.enemies.Clear();
                var coil=CombatRules.Spawn(R,"boss",0,2,5);coil.windTotal=1;coil.wind=.1f;
                SyncArt(0);var w=originalEnemyVisuals[coil.id];
                if(w.reactorFloor==null||w.reactorFloor.Length!=4||!w.reactorFloor[3].Visible)throw new Exception("Coil floor");
                await Capture("boss_coil_floor");
                R.phase="reward";SyncArt(0);
                if(w.reactorFloor[0].Visible)throw new Exception("Inactive floor");
                GD.Print("G1_R_BOSS_ATMOSPHERE_OK floor_emitters=7 smoke=8 sparks=5");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
