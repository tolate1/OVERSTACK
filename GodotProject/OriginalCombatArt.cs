using Godot;
using System;
using System.Collections.Generic;

namespace Overstack {
    public partial class ExpeditionGame {
        // Original actor() size multipliers. Domain radii are source pixels.
        static readonly float[] BossArtScale={1.09f,1.08f,1.10f,1.07f,1.08f,1.08f,1.09f,1.07f,1.10f,1.06f,1.025f,1.025f};
        sealed class EnemyVisual {
            public Node3D pivot,shadowPivot;
            public Node3D heatMarks;
            public MeshInstance3D designation;
            public MeshInstance3D body,shadowA,shadowB,exhaust;
            public int exhaustFrame=-1;
            public float artSize;
            public MeshInstance3D reactor;
            public MeshInstance3D[] rotors,reactorFloor,damageSmoke,damageSparks,bossArrival;
            public MeshInstance3D bossArrivalLight;
            public MeshInstance3D statusWindArcs,statusWindRing,statusSlow,statusPhase,statusHpBack,statusHpFill;
            public float statusRadius=-1;
            public int reactorFrame=-1,rotorLoad=-1;
            public float rotorTime=-1,rotorAngle,rotorSpeed=.65f;
            public double impactAt=-100;
            public float impactLife=.19f;
            public Vector2 impactDirection;
            public int pose=99,armor=-1;
            public float lastHp,lastWind,fireAt=-100,hitAt=-100;
        }
        readonly Dictionary<int,EnemyVisual> originalEnemyVisuals=new();
        static int ArmorStage(float hp,float max){
            float q=hp/Math.Max(.001f,max);
            return q<=.20f?3:q<=.45f?2:q<=.72f?1:0;
        }
        static int ArtPose(EnemyState e,float time,float fireAt){
            float progress=e.wind>0?Mathf.Clamp(1-e.wind/Math.Max(.001f,e.windTotal),0,1):0;
            if(e.cryo)return Mathf.FloorToInt(6*progress+.5f);
            if(e.kind=="boss"&&e.bossIndex==9&&e.phase2)return 3+(e.wind>0?Mathf.FloorToInt(3*progress+.5f):0);
            if(e.wind>0)return Mathf.FloorToInt(6*progress*progress*(3-2*progress)+.5f);
            float age=time-fireAt;
            if(age>=0&&age<.32f)return Mathf.FloorToInt(-6*Mathf.Exp(-age*12)*(1-age/.32f)+.5f);
            if(e.kind=="ram"&&e.chargeTime>0)return 6;
            if(e.kind=="mite")return Mathf.FloorToInt(3*Mathf.Sin(time*15+e.id)+.5f);
            if(e.kind=="splitter")return Mathf.FloorToInt(6*Mathf.Clamp((.55f-e.hp/Math.Max(.001f,e.maxHp))/.55f,0,1)+.5f);
            return 0;
        }
        // 5.08 draw loop (024.part): most bosses rotate independently of
        // aiming; Titan locks its windup/recoil direction and mini 10 aims.
        // Canvas clockwise angle becomes negative Godot Y rotation.
        static float EnemyFacing(EnemyState e,float time,float playerX,float playerZ,int pose){
            bool boss=e.kind=="boss";
            if(boss&&e.bossIndex!=2&&e.bossIndex!=10)return -time*.25f;
            if(!boss&&e.kind=="ram"&&e.chargeTime>0)return Mathf.Atan2(e.chargeVX,e.chargeVZ);
            bool locked=e.wind>0||(boss&&e.bossIndex==2&&pose<0);
            float tx=locked?e.aimX:playerX,tz=locked?e.aimZ:playerZ;
            return Mathf.Atan2(tx-e.x,tz-e.z);
        }
        static string EnemyAtlas(EnemyState e,int armor)=>"combat_atlas/"+(e.cryo?"enemy_cryo":e.kind=="boss"?"boss_"+Math.Clamp(e.bossIndex,0,11)+"_armor_"+armor:"enemy_"+e.kind);
        static void SetPoseMaterial(MeshInstance3D mesh,Texture2D atlas,int pose){
            var mat=(StandardMaterial3D)mesh.MaterialOverride;
            int n=Math.Clamp(pose,-6,6)+6;
            mat.AlbedoTexture=atlas;
            // Each tile has a transparent one-pixel gutter. Inset half a texel
            // to avoid neighboring pose bleed when sampled by the GPU.
            mat.Uv1Scale=new Vector3(191f/1358,191f/388,1);
            mat.Uv1Offset=new Vector3((n%7*194+1.5f)/1358,(n/7*194+1.5f)/388,0);
        }
        Node3D BuildOriginalEnemy(EnemyState e){
            bool boss=e.kind=="boss";int index=Math.Clamp(e.bossIndex,0,11);
            float r=CombatRules.EnemyRadius(e);
            float size=r*(e.cryo?2.3f:boss?(index<4?3.75f:3.45f)*BossArtScale[index]:e.kind=="mite"?3.35f:e.kind=="dart"||e.kind=="ram"?2.85f:3.40f)/ArtPixelsPerUnit;
            var n=new Node3D{Name="OriginalEnemy_"+e.id};world.AddChild(n);
            var v=new EnemyVisual{lastHp=e.hp,lastWind=e.wind,artSize=size};
            v.pivot=new Node3D{Name="ChassisPivot"};n.AddChild(v.pivot);
            string key=EnemyAtlas(e,ArmorStage(e.hp,e.maxHp));
            v.body=OriginalPlane(v.pivot,"Chassis",key,size,size,new Vector2(.5f,.5f),.23f,0);
            if(e.kind=="interceptor"){
                v.exhaust=OriginalPlane(v.pivot,"OriginalInterceptorExhaust","combat_atlas/interceptor_exhaust",size,size,new Vector2(.5f,.25f),.22f,-1);
                v.exhaust.Visible=false;
            }
            if(boss){
                v.shadowPivot=new Node3D{Name="ShadowPivot",Position=ArtOffset(4,5,.008f)};n.AddChild(v.shadowPivot);
                v.shadowA=OriginalPlane(v.shadowPivot,"OuterShadow",key,size*1.06f,size*1.06f,new Vector2(.5f,.5f),0,-5);
                v.shadowB=OriginalPlane(v.shadowPivot,"InnerShadow",key,size,size,new Vector2(.5f,.5f),.001f,-4);
                ((StandardMaterial3D)v.shadowA.MaterialOverride).AlbedoColor=new Color(6/255f,16/255f,20/255f,.22f);
                ((StandardMaterial3D)v.shadowB.MaterialOverride).AlbedoColor=new Color(6/255f,16/255f,20/255f,.33f);
            }else{
                v.shadowA=OriginalPlane(n,"ContactShadow","fx_enemy_contact_shadow",3*r/ArtPixelsPerUnit,3*r/ArtPixelsPerUnit,new Vector2(.5f,.5f),.008f,-5);
                v.shadowA.Position+=ArtOffset(3,r*.25f+3);
            }
            BuildBossHardware(e,v);
            originalEnemyVisuals.Add(e.id,v);
            SyncOriginalEnemy(e,n);
            return n;
        }
        void SyncOriginalEnemy(EnemyState e,Node3D n){
            var v=originalEnemyVisuals[e.id];float time=R.activeTime;
            if(v.lastWind>0&&e.wind<=0)v.fireAt=time;
            if(e.hp<v.lastHp)v.hitAt=time;
            v.lastWind=e.wind;v.lastHp=e.hp;
            int pose=R.phase=="combat"?ArtPose(e,time,v.fireAt):e.kind=="boss"&&e.bossIndex==9&&e.phase2?3:0;
            int armor=e.kind=="boss"?ArmorStage(e.hp,e.maxHp):0;
            if(pose!=v.pose||armor!=v.armor){
                var atlas=OriginalTexture(EnemyAtlas(e,armor));
                SetPoseMaterial(v.body,atlas,pose);
                if(e.kind=="boss"){SetPoseMaterial(v.shadowA,atlas,pose);SetPoseMaterial(v.shadowB,atlas,pose);}
                v.pose=pose;v.armor=armor;
            }
            n.Position=P(e.x,e.z);
            float facing=EnemyFacing(e,time,R.x,R.z,pose);
            v.pivot.Rotation=new Vector3(0,facing,0);
            if(v.shadowPivot!=null)v.shadowPivot.Rotation=v.pivot.Rotation;
            float alpha=1;
            if(e.kind=="chameleon"){
                if(CombatRules.Cloaked(R,e))alpha=.34f+.04f*Mathf.Sin(R.activeTime*3);
                else if(e.wind>0)alpha=.55f+.45f*Mathf.Clamp((1-e.wind/Math.Max(.001f,e.windTotal))*5,0,1);
            }
            float brightness=time-v.hitAt<.12f?1.7f:1;
            if(brightness>1)alpha=1;
            ((StandardMaterial3D)v.body.MaterialOverride).AlbedoColor=new Color(brightness,brightness,brightness,alpha);
            SyncEnemyImpact(e,v,Time.GetTicksMsec()/1000.0);
            SyncInterceptorExhaust(e,v,pose,brightness>1);
            SyncBossHardware(e,v,pose);
            SyncBossAtmosphere(e,n,v,pose);
            SyncBossArrival(e,n,v);
            SyncHeatMarks(e,n,v);
            SyncEnemyStatus(e,n,v);
            SyncDesignation(e,n,v);
        }
        void VerifyOriginalCombatArt(){
            foreach(var kind in CombatRules.Enemies.Keys){
                if(kind=="boss")continue;
                if(!ResourceLoader.Exists("res://Assets/OriginalArt/combat_atlas/enemy_"+kind+".png"))throw new InvalidOperationException("Missing original enemy "+kind);
            }
            if(!ResourceLoader.Exists("res://Assets/OriginalArt/combat_atlas/enemy_cryo.png"))throw new InvalidOperationException("Missing original cryo atlas");
            var cryo=new EnemyState{kind="mortar",cryo=true,windTotal=1.35f,wind=.135f,hp=1,maxHp=1};
            if(ArtPose(cryo,0,-100)!=5||!EnemyAtlas(cryo,0).EndsWith("enemy_cryo"))throw new InvalidOperationException("Cryo pose");
            for(int i=0;i<12;i++)for(int stage=0;stage<4;stage++)
                if(!ResourceLoader.Exists("res://Assets/OriginalArt/combat_atlas/boss_"+i+"_armor_"+stage+".png"))throw new InvalidOperationException("Missing boss atlas "+i+"/"+stage);
            if(ArmorStage(.73f,1)!=0||ArmorStage(.72f,1)!=1||ArmorStage(.45f,1)!=2||ArmorStage(.20f,1)!=3)throw new InvalidOperationException("Armor thresholds");
            var e=new EnemyState{kind="ram",windTotal=1,wind=.5f,hp=1,maxHp=1};
            if(ArtPose(e,0,-100)!=3)throw new InvalidOperationException("Windup pose");
            e.wind=0;
            if(ArtPose(e,0,0)!=-6||ArtPose(e,.4f,0)!=0)throw new InvalidOperationException("Recoil pose");
            var shadow=OriginalTexture("fx_enemy_contact_shadow");
            if(shadow.GetWidth()!=192||shadow.GetHeight()!=192)throw new InvalidOperationException("Contact shadow dimensions");
            // Source facing vectors independent of actual combat state.
            var b=new EnemyState{kind="boss",x=0,z=0,aimX=2,aimZ=0,wind=1};
            for(int i=0;i<12;i++){
                b.bossIndex=i;
                float expected=i==2||i==10?Mathf.Pi/2:-.5f;
                if(Math.Abs(EnemyFacing(b,2,0,2,3)-expected)>.0001f)throw new InvalidOperationException("Boss facing "+i);
            }
            b.bossIndex=2;b.wind=0;
            if(Math.Abs(EnemyFacing(b,2,0,2,-3)-Mathf.Pi/2)>.0001f||Math.Abs(EnemyFacing(b,2,0,2,0))>.0001f)throw new InvalidOperationException("Titan recoil aim");
            b.bossIndex=10;
            if(Math.Abs(EnemyFacing(b,2,0,2,-3))>.0001f)throw new InvalidOperationException("Mini facing after shot");
            e.x=e.z=0;e.chargeTime=1;e.chargeVX=-1;e.chargeVZ=0;
            if(Math.Abs(EnemyFacing(e,2,0,2,6)+Mathf.Pi/2)>.0001f)throw new InvalidOperationException("Ram charge facing");
            GD.Print("G1_R_ENEMY_ART_FACING_OK bosses=12 titan_recoil=true source_shadow=true");
        }
    }
}
