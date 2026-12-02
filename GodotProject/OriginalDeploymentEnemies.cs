using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        sealed class DeployVisual {
            public Node3D root;
            public MeshInstance3D ghost,payload,shadow;
        }
        readonly Dictionary<int,DeployVisual> deployArt=new();
        void ResetDeployArt()=>deployArt.Clear();
        DeployVisual BuildDeployArt(EnemyState e){
            var v=new DeployVisual{root=new Node3D{Name="TurretDeployment_"+e.id}};world.AddChild(v.root);
            var target=P(e.aimX,e.aimZ);var from=P(e.x,e.z);
            GradientMesh(v.root,"DeploymentGuide",t=>{
                var c=new Color("#b4d2c45c");Strip(t,from,target,1/ArtPixelsPerUnit,c,c);
                var b=new Color("#c1e3cc");
                foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1}){
                    var corner=target+new Vector3(sx*.28f,0,sz*.28f);
                    Strip(t,corner,corner+new Vector3(-sx*.12f,0,0),1.5f/ArtPixelsPerUnit,b,b);
                    Strip(t,corner,corner+new Vector3(0,0,-sz*.12f),1.5f/ArtPixelsPerUnit,b,b);
                }
            },.035f,1);
            const string atlas="combat_atlas/enemy_turret";
            v.ghost=OriginalPlane(v.root,"Ghost",atlas,.68f,.68f,new Vector2(.5f,.5f),.055f,2);
            SetPoseMaterial(v.ghost,OriginalTexture(atlas),0);v.ghost.Position=target+Vector3.Up*.055f;
            v.payload=OriginalPlane(v.root,"AirborneTurret",atlas,.56f,.56f,new Vector2(.5f,.5f),.25f,3);
            SetPoseMaterial(v.payload,OriginalTexture(atlas),0);
            v.shadow=GradientMesh(v.root,"PayloadShadow",t=>Disc(t,Vector3.Zero,1,new Color("#061316"),24),.008f,-4);
            v.shadow.Scale=new Vector3(.20f,1,.14f);SetFXAlpha(v.shadow,.32f);
            return v;
        }
        void SyncDeployArt(){
            var active=R.enemies.Where(e=>e.hp>0&&e.kind=="engineer"&&e.wind>0&&e.attackPattern=="deploy421").ToArray();
            foreach(int id in deployArt.Keys.Where(id=>!active.Any(e=>e.id==id)).ToArray()){Remove(deployArt[id].root);deployArt.Remove(id);}
            foreach(var e in active){
                if(!deployArt.TryGetValue(e.id,out var v)){v=BuildDeployArt(e);deployArt[e.id]=v;}
                float p=Mathf.Clamp(1-e.wind/Math.Max(.001f,e.windTotal),0,1);
                SetFXAlpha(v.ghost,.22f+.2f*p);
                v.payload.Visible=v.shadow.Visible=p>.30f;
                float u=Mathf.Clamp((p-.30f)/.70f,0,1),q=u*u*(3-2*u);
                var at=P(e.x,e.z).Lerp(P(e.aimX,e.aimZ),q);
                v.payload.Position=at+new Vector3(0,.25f,Mathf.Sin(Mathf.Pi*u)*.24f);
                v.payload.Scale=new Vector3(.5f+.5f*u,1,.5f+.5f*u);
                v.payload.Rotation=new Vector3(0,Mathf.Atan2(e.aimX-e.x,e.aimZ-e.z),0);
                v.shadow.Position=at+ArtOffset(2,4,.008f);
            }
        }
        void OriginalDeployImpact(Vector3 a){
            var root=FXRoot("TurretDeploymentImpact");root.Position=FloorPoint(a);
            var ring=GradientMesh(root,"ArrivalRing",t=>Ring(t,1,.08f,new Color("#c1e3cc")),.035f,2);
            AddNativeFX(root,"turret-deploy",.65f,3,(k,fade)=>{
                float r=.18f+.3f*k;ring.Scale=new Vector3(r,1,r);SetFXAlpha(ring,fade);
            });
        }
        async Task VerifyDeploymentEnemies(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                AdvanceNativeFX(2);R.phase="combat";R.enemies.Clear();R.projectiles.Clear();R.artifacts.Clear();
                R.x=R.z=0;R.hp=CombatRules.MaxHp(R);R.invulnerability=0;
                var e=CombatRules.Spawn(R,"engineer",0,2);e.attack=0;
                CombatSimulation.TickDeploymentEnemy(R,e,0,FX);SyncArt(0);
                if(e.wind!=1.1f||deployArt.Count!=1||R.enemies.Count!=1)throw new Exception("Deployment warning");
                await Capture("original_turret_deploy_marker");
                CombatSimulation.TickDeploymentEnemy(R,e,.6f,FX);SyncArt(0);
                if(!deployArt[e.id].payload.Visible||R.enemies.Count!=1)throw new Exception("Deployment payload not real");
                await Capture("original_turret_deploy_flight");
                CombatSimulation.TickDeploymentEnemy(R,e,.51f,FX);SyncArt(0);
                var turret=R.enemies.Single(t=>t.kind=="turret");
                if(deployArt.Count!=0||e.deployed!=1||turret.attack!=1.35f||!nativeFX.Any(n=>n.group=="turret-deploy"))throw new Exception("Deployment completion");
                await Capture("original_turret_deployed");
                R.enemies.Clear();
                var c=CombatRules.Spawn(R,"chameleon",0,2);c.attack=0;SyncArt(0);
                if(!CombatRules.Cloaked(R,c))throw new Exception("Cloak");
                await Capture("original_chameleon_cloak");
                CombatSimulation.TickDeploymentEnemy(R,c,0,FX);SyncArt(0);
                if(CombatRules.Cloaked(R,c)||c.wind!=1.05f||!warnings.ContainsKey(c.id))throw new Exception("Ambush reveal");
                await Capture("original_chameleon_warning");
                R.x=1;float hp=R.hp;CombatSimulation.TickDeploymentEnemy(R,c,1.06f,FX);
                if(R.hp!=hp||!CombatRules.Cloaked(R,c))throw new Exception("Ambush dodge");
                GD.Print("G1_R_DEPLOYMENT_ENEMIES_OK real deploy payload cloak reveal ambush");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
