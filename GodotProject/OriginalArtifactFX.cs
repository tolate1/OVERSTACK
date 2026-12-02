using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Overstack {
    public partial class ExpeditionGame {
        // Original 5.08 source-parts/023.part paintRocketImpact450,
        // paintLanceBeam449, paintOutpostShot444 and paintEscortShot445.
        // Presentation only; use actual native event endpoints and native radius.
        MeshInstance3D ArtifactStroke(Node3D root,string name,float pixels,float width,Color color){
            return GradientMesh(root,name,t=>Strip(t,Vector3.Zero,Vector3.Right*(pixels/ArtPixelsPerUnit),width/ArtPixelsPerUnit,color,color),.28f,3);
        }
        MeshInstance3D ArtifactRadial(Node3D root,string name,Color[] colors,float[] stops,int layer){
            return GradientMesh(root,name,t=>{
                for(int i=0;i<48;i++){
                    float a=i*Mathf.Tau/48,b=(i+1)*Mathf.Tau/48;
                    Vector3 V(float r,float angle)=>new Vector3(Mathf.Cos(angle)*r,0,Mathf.Sin(angle)*r);
                    for(int j=0;j<stops.Length-1;j++){
                        var a0=V(stops[j],a);var b0=V(stops[j],b);var a1=V(stops[j+1],a);var b1=V(stops[j+1],b);
                        FXVert(t,a0,colors[j]);FXVert(t,a1,colors[j+1]);FXVert(t,b1,colors[j+1]);
                        FXVert(t,a0,colors[j]);FXVert(t,b1,colors[j+1]);FXVert(t,b0,colors[j]);
                    }
                }
            },.24f,layer);
        }
        static void SetRadialStroke(MeshInstance3D mesh,float angle,float radius,float height,float lengthScale,float alpha){
            mesh.Position=new Vector3(Mathf.Cos(angle)*radius,height,Mathf.Sin(angle)*radius);
            mesh.Rotation=new Vector3(0,-angle,0);mesh.Scale=new Vector3(lengthScale,1,1);SetFXAlpha(mesh,alpha);
        }
        void OriginalRocketImpact(Vector3 center,float radius,float angle){
            var root=FXRoot("RocketImpact450");root.Position=FloorPoint(center);
            var glow=FXLight(root,"RocketGroundLight","warm",radius*1.15f,Vector3.Zero);
            var ring=GradientMesh(root,"RocketShockRing",t=>Ring(t,1,1.2f/ArtPixelsPerUnit/radius,new Color("#f3bf83")),.24f,2);
            var core=ArtifactRadial(root,"RocketCore",new[]{new Color("#fff2cb"),new Color("#ffd18d"),new Color("#df794d90"),new Color("#b8603000")},new[]{0f,.28f,.65f,1f},2);
            var rays=new MeshInstance3D[10];var fragments=new MeshInstance3D[5];
            for(int i=0;i<10;i++){
                rays[i]=ArtifactStroke(root,"RocketRay"+i,10,1.15f,new Color("#ffce94"));
                if(i%2==0){
                    fragments[i/2]=GradientMesh(root,"RocketDebris"+i,t=>{
                        Vector3 V(float x,float y)=>new Vector3(x/ArtPixelsPerUnit,0,y/ArtPixelsPerUnit);
                        var color=new Color("#a59b8c");
                        FXVert(t,V(-1,-1),color);FXVert(t,V(2,-.8f),color);FXVert(t,V(1,1.3f),color);
                        FXVert(t,V(-1,-1),color);FXVert(t,V(1,1.3f),color);FXVert(t,V(-1.5f,.4f),color);
                    },.29f,3);
                }
            }
            AddNativeFX(root,"rocket",.52f,4,(k,a)=>{
                float flash=Math.Max(0,1-k/.3f),ease=1-(1-k)*(1-k);
                SetFXAlpha(glow,flash*.7f);
                float r=radius*(.15f+.85f*ease);ring.Scale=new Vector3(r,1,r);SetFXAlpha(ring,a*.9f);
                float cr=radius*(.18f+.36f*Mathf.Sin(Mathf.Pi*k));core.Scale=new Vector3(cr,1,cr);SetFXAlpha(core,flash);
                for(int i=0;i<10;i++){
                    float b=i*2.399963f+angle,d=radius*(.12f+.8f*ease)*(.6f+(i%4)*.12f);
                    SetRadialStroke(rays[i],b+Mathf.Pi,d,.28f,(3+7*a)/10,a*.8f);
                    rays[i].Position=new Vector3(Mathf.Cos(b)*d,.28f,Mathf.Sin(b)*d+k*k*5/ArtPixelsPerUnit);
                    if(i%2==0){var piece=fragments[i/2];piece.Position=rays[i].Position+Vector3.Up*.01f;piece.Rotation=new Vector3(0,-b-k*3,0);SetFXAlpha(piece,a*.8f);}
                }
            });
            OriginalSmoke(center,radius,.52f,angle);
        }
        void OriginalLance(Vector3 a,Vector3 b){
            a=FloorPoint(a);b=FloorPoint(b);var d=b-a;float len=d.Length();if(len<.001f)return;
            var root=FXRoot("LanceBeam449");root.Position=a;root.Rotation=new Vector3(0,-Mathf.Atan2(d.Z,d.X),0);
            var outer=ArtifactStroke(root,"LanceHalo",len*ArtPixelsPerUnit,12,new Color("#83c8ed35"));
            var middle=ArtifactStroke(root,"LanceBody",len*ArtPixelsPerUnit,5,new Color("#9bdef0"));
            var core=ArtifactStroke(root,"LanceCore",len*ArtPixelsPerUnit,1.8f,new Color("#f1ffff"));
            var glow=FXLight(root,"LanceMuzzle","blue",28/ArtPixelsPerUnit,Vector3.Zero);
            AddNativeFX(root,"lance",.42f,3,(k,aFade)=>{
                outer.Scale=new Vector3(1,1,1-k*.7f);middle.Scale=outer.Scale;
                SetFXAlpha(outer,aFade);SetFXAlpha(middle,aFade);SetFXAlpha(core,aFade);SetFXAlpha(glow,.6f*aFade);
            });
        }
        void OriginalLanceImpact(Vector3 point){
            var root=FXRoot("LanceImpact449");root.Position=FloorPoint(point);
            var glow=FXLight(root,"LanceImpactLight","blue",25/ArtPixelsPerUnit,Vector3.Zero);
            var ring=GradientMesh(root,"LanceContact",t=>Ring(t,1,1.3f/ArtPixelsPerUnit/.16f,new Color("#d5faff")),.28f,3);
            var rays=Enumerable.Range(0,6).Select(i=>ArtifactStroke(root,"LanceRay"+i,4,1.1f,new Color("#c9e8f4"))).ToArray();
            AddNativeFX(root,"lance-impact",.42f,3,(k,a)=>{
                float r=(3+k*5)/ArtPixelsPerUnit;ring.Scale=new Vector3(r,1,r);SetFXAlpha(ring,a);SetFXAlpha(glow,.55f*a);
                for(int i=0;i<6;i++)SetRadialStroke(rays[i],i*Mathf.Tau/6+.3f,(3+k*19)/ArtPixelsPerUnit,.29f,1,a);
            });
        }
        void OriginalAuxiliaryShot(Vector3 a,Vector3 b,bool escort){
            a=FloorPoint(a);b=FloorPoint(b);if(a.DistanceTo(b)<.001f)return;
            var root=FXRoot(escort?"EscortShot445":"OutpostShot444");
            var mesh=GradientMesh(root,"AuxiliaryTrace",t=>{
                var halo=new Color(escort?"#90c8ef44":"#94d9ad44");var color=new Color(escort?"#c7e9ff":"#d6f9c9");
                Strip(t,a,b,5/ArtPixelsPerUnit,halo,halo);Strip(t,a,b,(escort?1.6f:1.8f)/ArtPixelsPerUnit,color,color);
            },.28f,3);
            var light=FXLight(root,"AuxiliaryMuzzle",escort?"blue":"gold",(escort?16:14)/ArtPixelsPerUnit,a);
            var rays=Enumerable.Range(0,5).Select(i=>ArtifactStroke(root,"AuxiliaryRay"+i,4,escort?1.2f:1.3f,new Color(escort?"#d0e7f0":"#e1f4c7"))).ToArray();
            AddNativeFX(root,escort?"escort":"outpost",escort?.19f:.20f,2,(k,fade)=>{
                SetFXAlpha(mesh,fade);SetFXAlpha(light,(escort?.38f:.65f)*fade);
                for(int i=0;i<5;i++){
                    SetRadialStroke(rays[i],i*Mathf.Tau/5,((escort?4:0)+12*k)/ArtPixelsPerUnit,.29f,1,fade);
                    rays[i].Position+=b;
                }
            });
        }
        async Task VerifyArtifactFX(){
            // All calls are the same dispatcher used by Core, with controlled
            // endpoints; this is not a natural combat or rocket flight test.
            uint rng=R.combatRng;float hp=R.hp;int kills=R.kills;
            AdvanceNativeFX(2);
            FX(1,0,.76f,0,"rocket-impact");
            FX(-1,-1,1,-1,"lance");FX(1,-1,1,-1,"lance-impact");
            FX(-1,1,1,1,"escort");FX(-1,2,1,2,"outpost");
            var rocket=nativeFX.Single(x=>x.group=="rocket");
            if(Math.Abs(rocket.life-.52f)>.0001f||rocket.root.GetChildren().OfType<MeshInstance3D>().Count(n=>n.Name.ToString().StartsWith("RocketRay"))!=10)throw new Exception("Rocket structure/lifetime");
            if(nativeFX.Count!=6||nativeFX.Count(x=>x.group=="lance"||x.group=="lance-impact")!=2)throw new Exception("Artifact effect routes");
            AdvanceNativeFX(.08f);
            await Capture("artifact_weapon_fx");
            AdvanceNativeFX(1);
            if(nativeFX.Count!=0||R.combatRng!=rng||R.hp!=hp||R.kills!=kills)throw new Exception("Artifact FX cleanup/invariants");
            GD.Print("G1_R_ARTIFACT_FX_OK rocket lance escort outpost");
        }
    }
}
