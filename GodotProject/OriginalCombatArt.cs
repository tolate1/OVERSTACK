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
            public MeshInstance3D body,shadowA,shadowB;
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
            var v=new EnemyVisual{lastHp=e.hp,lastWind=e.wind};
            v.pivot=new Node3D{Name="ChassisPivot"};n.AddChild(v.pivot);
            string key=EnemyAtlas(e,ArmorStage(e.hp,e.maxHp));
            v.body=OriginalPlane(v.pivot,"Chassis",key,size,size,new Vector2(.5f,.5f),.23f,0);
            if(boss){
                v.shadowPivot=new Node3D{Name="ShadowPivot",Position=ArtOffset(4,5,.008f)};n.AddChild(v.shadowPivot);
                v.shadowA=OriginalPlane(v.shadowPivot,"OuterShadow",key,size*1.06f,size*1.06f,new Vector2(.5f,.5f),0,-5);
                v.shadowB=OriginalPlane(v.shadowPivot,"InnerShadow",key,size,size,new Vector2(.5f,.5f),.001f,-4);
                ((StandardMaterial3D)v.shadowA.MaterialOverride).AlbedoColor=new Color(6/255f,16/255f,20/255f,.22f);
                ((StandardMaterial3D)v.shadowB.MaterialOverride).AlbedoColor=new Color(6/255f,16/255f,20/255f,.33f);
            }else{
                v.shadowA=OriginalPlane(n,"ContactShadow","hull_shadow",2*r*1.32f/ArtPixelsPerUnit,2*r*1.11f/ArtPixelsPerUnit,new Vector2(.5f,.5f),.008f,-5);
                v.shadowA.Position+=ArtOffset(3,r*.25f+3);
            }
            originalEnemyVisuals.Add(e.id,v);
            SyncOriginalEnemy(e,n);
            return n;
        }
        void SyncOriginalEnemy(EnemyState e,Node3D n){
            var v=originalEnemyVisuals[e.id];float time=R.elapsed;
            if(v.lastWind>0&&e.wind<=0)v.fireAt=time;
            if(e.hp<v.lastHp)v.hitAt=time;
            v.lastWind=e.wind;v.lastHp=e.hp;
            int pose=ArtPose(e,time,v.fireAt),armor=e.kind=="boss"?ArmorStage(e.hp,e.maxHp):0;
            if(pose!=v.pose||armor!=v.armor){
                var atlas=OriginalTexture(EnemyAtlas(e,armor));
                SetPoseMaterial(v.body,atlas,pose);
                if(e.kind=="boss"){SetPoseMaterial(v.shadowA,atlas,pose);SetPoseMaterial(v.shadowB,atlas,pose);}
                v.pose=pose;v.armor=armor;
            }
            n.Position=P(e.x,e.z);
            // Lock facing on the aim point during windup. This preserves the
            // committed direction of the native attack warning, not player tracking.
            float tx=e.wind>0?e.aimX:R.x,tz=e.wind>0?e.aimZ:R.z;
            float facing=e.kind=="ram"&&e.chargeTime>0?Mathf.Atan2(e.chargeVX,e.chargeVZ):Mathf.Atan2(tx-e.x,tz-e.z);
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
            SyncHeatMarks(e,n,v);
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
        }
    }
}
