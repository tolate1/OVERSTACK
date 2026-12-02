using Godot;
using System;
namespace Overstack {
    public partial class ExpeditionGame {
        Node3D cryoAtmosphere;
        readonly MeshInstance3D[] cryoDust=new MeshInstance3D[24];
        float cryoAge;
        void ResetCryoAtmosphere(){cryoAtmosphere=null;Array.Clear(cryoDust,0,cryoDust.Length);cryoAge=0;}
        void BuildCryoAtmosphere(){
            cryoAtmosphere=new Node3D{Name="OriginalCryoAtmosphere"};world.AddChild(cryoAtmosphere);
            for(int i=0;i<24;i++){
                float rx=(.65f+(i%3)*.35f)/ArtPixelsPerUnit,ry=.55f/ArtPixelsPerUnit;
                cryoDust[i]=GradientMesh(cryoAtmosphere,"CryoDust_"+i,t=>{
                    var c=Colors.White;
                    for(int j=0;j<12;j++){
                        float a=j*Mathf.Tau/12,b=(j+1)*Mathf.Tau/12;
                        FXVert(t,Vector3.Zero,c);
                        FXVert(t,new Vector3(Mathf.Cos(a)*rx,0,Mathf.Sin(a)*ry),c);
                        FXVert(t,new Vector3(Mathf.Cos(b)*rx,0,Mathf.Sin(b)*ry),c);
                    }
                },.04f,-2);
            }
            SyncCryoAtmosphere(0);
        }
        // Exact cryoAtmos461 particle count, side assignment, phase and drift
        // coefficients. Native ellipses approximate source subpixel antialiasing.
        void SyncCryoAtmosphere(float dt){
            if(!GodotObject.IsInstanceValid(cryoAtmosphere))return;
            cryoAge+=Math.Max(0,dt);
            for(int i=0;i<24;i++){
                float u=(i*.61803398875f+cryoAge*.035f)%1,v=(i*.41713f+cryoAge*.011f)%1;
                float x=i%2==1?360-5-u*31:5+u*31,y=v*520;
                var mesh=cryoDust[i];mesh.Position=ArtOffset(x-180,y-260,.04f);
                ((StandardMaterial3D)mesh.MaterialOverride).AlbedoColor=new Color(177/255f,214/255f,224/255f,.06f+.14f*Mathf.Sin(Mathf.Pi*u));
            }
        }
        void VerifyCryoAtmosphere(){
            if(!GodotObject.IsInstanceValid(cryoAtmosphere)||cryoAtmosphere.GetChildCount()!=24)throw new InvalidOperationException("Cryo atmosphere count");
            var start=cryoDust[1].Position;SyncCryoAtmosphere(1);
            if(start.DistanceTo(cryoDust[1].Position)<.001f)throw new InvalidOperationException("Cryo atmosphere motion");
        }
    }
}
