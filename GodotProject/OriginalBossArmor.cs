using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        // Original armorBreak425 / paintArmor425: detached native planes
        // use the actual part-only atlas for the pose at damage time.
        static readonly float[][] ArmorDirections={
            new[]{0f,Mathf.Pi,Mathf.Pi/2},new[]{0f,Mathf.Pi,Mathf.Pi/2},new[]{0f,Mathf.Pi,Mathf.Pi/2},
            new[]{-Mathf.Pi/2,Mathf.Pi/6,5*Mathf.Pi/6},new[]{-Mathf.Pi/2,Mathf.Pi/6,5*Mathf.Pi/6},
            new[]{-Mathf.Pi/3,Mathf.Pi/3,Mathf.Pi},new[]{-Mathf.Pi/4,3*Mathf.Pi/4,-3*Mathf.Pi/4},
            new[]{0f,Mathf.Pi,-Mathf.Pi/2},new[]{0f,Mathf.Pi,Mathf.Pi/2},
            new[]{Mathf.Pi/3,Mathf.Pi,-Mathf.Pi/3},new[]{0f,Mathf.Pi,Mathf.Pi/2},
            new[]{-Mathf.Pi/2,Mathf.Pi/6,5*Mathf.Pi/6}
        };
        sealed class ArmorFlight {
            public Node3D root;
            public MeshInstance3D part,shadow;
            public MeshInstance3D[] sparks;
            public Vector3 origin;
            public float size,angle,rotation,start;
            public double wall;
            public int index,plate,pose;
        }
        readonly List<ArmorFlight> armorFlights=new();
        void ResetBossArmor(){foreach(var f in armorFlights)Remove(f.root);armorFlights.Clear();}
        void RegisterBossArmorHit(int id,float oldHp){
            if(R.phase!="combat")return;
            var e=R.enemies.FirstOrDefault(o=>o.id==id);
            if(e==null||e.kind!="boss"||e.hp<=0)return;
            int before=ArmorStage(oldHp,e.maxHp),after=ArmorStage(e.hp,e.maxHp);
            if(after<=before)return;
            int index=Math.Clamp(e.bossIndex,0,11);
            float fireAt=originalEnemyVisuals.TryGetValue(id,out var v)?v.fireAt:-100;
            int pose=ArtPose(e,R.activeTime,fireAt);
            float size=CombatRules.EnemyRadius(e)*(index<4?3.75f:3.45f)*BossArtScale[index]/ArtPixelsPerUnit;
            float rotation=-EnemyFacing(e,R.activeTime,R.x,R.z,pose);
            for(int i=before;i<after;i++){
                var f=new ArmorFlight{origin=P(e.x,e.z),size=size,angle=ArmorDirections[index][i],rotation=rotation,start=R.activeTime,wall=Time.GetTicksMsec()/1000.0,index=index,plate=i,pose=pose};
                f.root=new Node3D{Name="ArmorFlight425"};world.AddChild(f.root);f.root.Position=f.origin;
                f.part=OriginalPlane(f.root,"DetachedPlate","combat_atlas/boss_"+index+"_parts",size,size,new Vector2(.5f,.5f),.35f,7);
                HardwareUV(f.part,i*13+pose+6,192,194,13,2522,582);
                f.shadow=OriginalPlane(f.root,"DetachedShadow","fx_armor_shadow",size*.26f,size*.12f,new Vector2(.5f,.5f),.015f,-4);
                f.sparks=new MeshInstance3D[5];
                for(int j=0;j<5;j++)f.sparks[j]=OriginalPlane(f.root,"ArmorSpark_"+j,"fx_armor_spark",9/ArtPixelsPerUnit,4/ArtPixelsPerUnit,new Vector2(.5f,.5f),.36f,8);
                armorFlights.Add(f);PoseArmorFlight(f,0);
                if(armorFlights.Count>18){Remove(armorFlights[0].root);armorFlights.RemoveAt(0);}
            }
        }
        void PoseArmorFlight(ArmorFlight f,float p){
            float a=f.angle+f.rotation,d=f.size*.38f*(1-(1-p)*(1-p)),lift=Mathf.Sin(p*Mathf.Pi)*11/ArtPixelsPerUnit;
            float c=Mathf.Cos(a),s=Mathf.Sin(a);
            f.part.Position=new Vector3(-c*d,.35f,-s*d+lift);
            f.part.Rotation=new Vector3(0,-(f.rotation+p*(f.angle>0?1.5f:-1.5f)),0);
            AtmosphereAlpha(f.part,Math.Min(1,(1-p)*2.8f));
            f.shadow.Position=new Vector3(-c*(d+f.size*.25f),.015f,-s*(d+f.size*.25f)-4/ArtPixelsPerUnit);
            f.shadow.Rotation=new Vector3(0,-a,0);AtmosphereAlpha(f.shadow,(1-p)*.33f);
            for(int i=0;i<5;i++){
                float angle=a+(i-2)*.25f,dist=f.size*(.19f+p*(.35f+i*.035f))-2.5f/ArtPixelsPerUnit;
                var spark=f.sparks[i];spark.Position=new Vector3(-Mathf.Cos(angle)*dist,.36f,-Mathf.Sin(angle)*dist);
                spark.Rotation=new Vector3(0,-angle,0);AtmosphereAlpha(spark,(1-p)*(1-p));
            }
        }
        void SyncBossArmor(){
            bool visible=R.phase=="combat"||R.phase=="reward";
            double wall=Time.GetTicksMsec()/1000.0;
            for(int i=armorFlights.Count-1;i>=0;i--){
                var f=armorFlights[i];f.root.Visible=visible;
                if(!visible)continue;
                float age=Math.Max(R.activeTime-f.start,R.phase=="reward"?(float)(wall-f.wall):0);
                if(age>=.95f){Remove(f.root);armorFlights.RemoveAt(i);continue;}
                PoseArmorFlight(f,Mathf.Clamp(age/.95f,0,1));
            }
        }
        // The final draw loop calls bossArrival426 for all boss indices,
        // including mini-bosses; do not activate the unused miniArrival424.
        void SyncBossArrival(EnemyState e,Node3D n,EnemyVisual v){
            if(e.kind!="boss")return;
            if(R.phase!="combat"||R.roomTime>=1.15f||e.hp<=0){
                AtmosphereHide(v.bossArrival);if(v.bossArrivalLight!=null)v.bossArrivalLight.Visible=false;return;
            }
            if(v.bossArrival==null){
                v.bossArrival=new MeshInstance3D[18];
                for(int i=0;i<18;i++)v.bossArrival[i]=OriginalPlane(n,"BossArrival426_"+i,"fx_boss_arrival",1,1,new Vector2(.5f,.5f),.20f,-1);
                v.bossArrivalLight=OriginalPlane(n,"BossArrivalFloor","fx_light_warm",1,1,new Vector2(.5f,.5f),.016f,-6);
                ((StandardMaterial3D)v.bossArrivalLight.MaterialOverride).BlendMode=BaseMaterial3D.BlendModeEnum.Add;
            }
            float t=Mathf.Clamp(R.roomTime/1.15f,0,1),f=1-t,r=CombatRules.EnemyRadius(e),size=2*(2+t*8)/ArtPixelsPerUnit;
            for(int i=0;i<18;i++){
                float a=i*Mathf.Tau/18+.21f,dist=r*(.75f+t*(1.6f+(i%3)*.25f));
                var p=v.bossArrival[i];p.Position=ArtOffset(Mathf.Cos(a)*dist,Mathf.Sin(a)*dist*.8f,.20f);
                p.Scale=new Vector3(size,1,size);AtmosphereAlpha(p,f*f*.38f);p.Visible=true;
            }
            float light=6*r/ArtPixelsPerUnit;
            v.bossArrivalLight.Scale=new Vector3(light,1,light);
            AtmosphereAlpha(v.bossArrivalLight,f*.15f);v.bossArrivalLight.Visible=true;
        }
        async Task VerifyBossArmorAndArrival(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                R.phase="combat";R.enemies.Clear();R.roomTime=0;R.activeTime=1;
                var e=CombatRules.Spawn(R,"boss",0,2,2);e.hp=e.maxHp=10000;e.wind=0;
                Rebuild();SyncArt(0);
                var v=originalEnemyVisuals[e.id];
                if(v.bossArrival==null||v.bossArrival.Length!=18||!v.bossArrivalLight.Visible)throw new Exception("Boss arrival pool");
                var start=v.bossArrival[0].Position;R.roomTime=.5f;SyncArt(0);
                if(v.bossArrival[0].Position.DistanceTo(start)<.0001f)throw new Exception("Boss arrival movement");
                await Capture("boss_arrival_source");
                R.roomTime=1.15f;SyncArt(0);
                if(v.bossArrival[0].Visible||v.bossArrivalLight.Visible)throw new Exception("Boss arrival expiry");
                CombatRules.Hit(R,e,8100,"armor-fixture",FX);SyncArt(0);
                if(v.armor!=3||armorFlights.Count!=3||e.hp<=0)throw new Exception("Three simultaneous armor thresholds "+armorFlights.Count);
                for(int i=0;i<3;i++){
                    var a=armorFlights[i];
                    var tex=((StandardMaterial3D)a.part.MaterialOverride).AlbedoTexture;
                    if(a.plate!=i||a.index!=2||tex.GetWidth()!=2522||tex.GetHeight()!=582||a.sparks.Length!=5)throw new Exception("Source armor part "+i);
                }
                var flight=armorFlights[0];float x=e.x,z=e.z,hp=e.hp;int kills=R.kills;
                R.activeTime+=.35f;SyncArt(0);
                if(flight.part.Position.DistanceTo(new Vector3(0,.35f,0))<.001f||e.x!=x||e.z!=z||e.hp!=hp||R.kills!=kills)throw new Exception("Armor flight motion/invariance");
                await Capture("boss_detached_armor_source");
                R.activeTime+=.61f;SyncArt(0);
                if(armorFlights.Count!=0)throw new Exception("Armor flight expiry");
                CombatRules.Hit(R,e,e.hp+1,"armor-fixture",FX);SyncArt(0);
                if(armorFlights.Count!=0)throw new Exception("Lethal hit created armor");
                for(int i=0;i<12;i++)if(!ResourceLoader.Exists("res://Assets/OriginalArt/combat_atlas/boss_"+i+"_parts.png"))throw new Exception("Missing armor atlas "+i);
                GD.Print("G1_R_BOSS_ARMOR_ARRIVAL_OK parts=468 arrival_particles=18");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
