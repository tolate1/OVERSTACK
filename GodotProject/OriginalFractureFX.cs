using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        // Original paintFracture455: broken outward edges, not a generic explosion.
        void OriginalFracture(Vector3 point,float radius){
            float r=Math.Max(9/ArtPixelsPerUnit,radius);
            var root=FXRoot("Fracture455");root.Position=FloorPoint(point);
            var halo=new MeshInstance3D[2];var core=new MeshInstance3D[2];
            for(int i=0;i<2;i++){
                int side=i==0?-1:1;
                void Edge(SurfaceTool t,float width,Color color){
                    Vector3[] p={new(side*r*.65f,0,-r*.22f),new(side*r*.99f,0,r*.04f),new(side*r*.79f,0,r*.27f),new(side*r*1.14f,0,r*.67f)};
                    for(int j=1;j<p.Length;j++)Strip(t,p[j-1],p[j],width/ArtPixelsPerUnit,color,color);
                }
                halo[i]=GradientMesh(root,"FaultHalo"+i,t=>Edge(t,4,new Color("#b978ad")),.28f,2);
                core[i]=GradientMesh(root,"FaultCore"+i,t=>Edge(t,2,new Color("#f0c3e1")),.29f,3);
            }
            var glow=FXLight(root,"FractureGlow","warm",r*1.6f,Vector3.Zero);
            var rays=Enumerable.Range(0,6).Select(i=>ArtifactStroke(root,"FractureRay"+i,3.6f,1.2f,new Color("#f3d9e8"))).ToArray();
            AddNativeFX(root,"fracture",.58f,3,(k,fade)=>{
                float a=Mathf.Pow(fade,.75f);
                for(int i=0;i<2;i++){halo[i].Scale=core[i].Scale=new Vector3(1.04f+.48f*k,1,1);SetFXAlpha(halo[i],a*.32f);SetFXAlpha(core[i],a);}
                SetFXAlpha(glow,a*.22f);
                for(int i=0;i<6;i++){
                    int side=i%2==1?1:-1;float angle=(i%3-1)*.43f,rad=r*(1.15f+k*.9f);
                    rays[i].Position=new Vector3(side*Mathf.Cos(angle)*rad,.29f,Mathf.Sin(angle)*rad+r*.25f);
                    rays[i].Rotation=new Vector3(0,-Mathf.Atan2(2,side*3),0);
                    rays[i].Scale=new Vector3(Math.Max(.001f,a),1,1);SetFXAlpha(rays[i],a*.82f);
                }
            });
        }
        async Task VerifyFractureFX(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                AdvanceNativeFX(2);R.phase="combat";R.enemies.Clear();R.artifacts.Clear();
                CombatRules.Grant(R,"fracture");CombatRules.Grant(R,"frost");
                var e=CombatRules.Spawn(R,"ram",0,1);e.maxHp=100;e.hp=22;e.slow=2;
                CombatRules.Hit(R,e,10,"shot",FX);
                if(e.hp>0||!nativeFX.Any(n=>n.group=="fracture"))throw new Exception("Cold fracture FX");
                AdvanceNativeFX(.12f);await Capture("original_cold_fracture");
                AdvanceNativeFX(2);if(nativeFX.Count!=0)throw new Exception("Fracture cleanup");
                GD.Print("G1_R_FRACTURE_OK cold threshold and presentation");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
