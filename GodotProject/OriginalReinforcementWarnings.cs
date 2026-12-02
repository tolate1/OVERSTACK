using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        sealed class ArrivalVisual{
            public Node3D root;
            public MeshInstance3D progress;
            public int step=-1;
        }
        readonly Dictionary<ArrivalPoint,ArrivalVisual> arrivalArt=new();
        void ResetArrivalArt()=>arrivalArt.Clear();
        ArrivalVisual BuildArrivalArt(ArrivalPoint p){
            var v=new ArrivalVisual{root=new Node3D{Name="ReinforcementWarning",Position=P(p.x,p.z)}};world.AddChild(v.root);
            GradientMesh(v.root,"ArrivalFill",t=>Disc(t,Vector3.Zero,.5f,new Color("#e28a4920"),48),.035f,1);
            GradientMesh(v.root,"ArrivalBoundary",t=>Ring(t,.5f,.03f,new Color("#efbc87")),.037f,2);
            GradientMesh(v.root,"ArrivalTicks",t=>{
                var c=new Color("#ffcb94");
                for(int i=0;i<4;i++){float a=i*Mathf.Pi/2;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));Strip(t,d*.42f,d*.56f,.04f,c,c);}
            },.039f,2);
            v.progress=Overlay(v.root,new Color("#ffcf99"));v.progress.Name="ArrivalCountdown";return v;
        }
        void SyncArrivalArt(){
            foreach(var p in arrivalArt.Keys.Where(p=>!R.arrivals.Contains(p)||R.phase!="combat").ToArray()){Remove(arrivalArt[p].root);arrivalArt.Remove(p);}
            if(R.phase!="combat")return;
            foreach(var p in R.arrivals){
                if(!arrivalArt.TryGetValue(p,out var v)){v=BuildArrivalArt(p);arrivalArt[p]=v;}
                int step=Mathf.FloorToInt(Mathf.Clamp(1-(R.reserveAt-R.roomTime)/.8f,0,1)*48);
                if(step==v.step)continue;
                v.step=step;v.progress.Visible=step>0;
                if(step==0)continue;
                var mesh=v.progress.Mesh as ImmediateMesh??new ImmediateMesh();mesh.ClearSurfaces();
                mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
                for(int i=0;i<step;i++){
                    float a=-Mathf.Pi/2+i*Mathf.Tau/48,b=-Mathf.Pi/2+(i+1)*Mathf.Tau/48;
                    Strip(mesh,new Vector3(Mathf.Cos(a)*.4f,.041f,Mathf.Sin(a)*.4f),new Vector3(Mathf.Cos(b)*.4f,.041f,Mathf.Sin(b)*.4f),.04f);
                }
                mesh.SurfaceEnd();v.progress.Mesh=mesh;
            }
        }
        async Task VerifyReinforcementWarnings(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            string file=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"overstack-arrivals-"+Guid.NewGuid()+".json");
            try{
                AdvanceNativeFX(2);R.phase="combat";R.enemies.Clear();R.projectiles.Clear();R.arrivals.Clear();R.reserve.Clear();
                R.reserve.AddRange(new[]{"ram","dart","mite"});R.roomTime=1;R.reserveAt=4;R.x=0;R.z=-2;
                if(CombatRules.Arrivals(R,FX)||R.arrivals.Count!=3||R.enemies.Count!=0)throw new Exception("Early warning");
                SyncArt(0);
                if(arrivalArt.Count!=3)throw new Exception("Arrival marker count");
                await Capture("original_reinforcement_warning");
                if(!ProfileStoreGodot.WriteAt(profile,file))throw new Exception("Arrival save");
                profile=ProfileStoreGodot.LoadAt(file);Rebuild();
                var positions=R.arrivals.Select(p=>P(p.x,p.z)).ToArray();
                if(positions.Length!=3||arrivalArt.Count!=3)throw new Exception("Arrival disk restore");
                R.z=2;R.roomTime=R.reserveAt-.01f;
                if(CombatRules.Arrivals(R,FX)||R.enemies.Count!=0)throw new Exception("Arrival too early");
                SyncArt(0);await Capture("original_reinforcement_countdown");
                R.roomTime=R.reserveAt;
                if(!CombatRules.Arrivals(R,FX)||R.reserve.Count!=0||R.arrivals.Count!=0||R.enemies.Count!=3||
                    R.enemies.Where((e,i)=>P(e.x,e.z).DistanceTo(positions[i])>.001f).Any())throw new Exception("Arrival locked positions");
                SyncArt(0);
                if(arrivalArt.Count!=0||CombatRules.Arrivals(R,FX))throw new Exception("Arrival cleanup");
                await Capture("original_reinforcements_arrived");AdvanceNativeFX(2);
                GD.Print("G1_R_REINFORCEMENTS_OK warning fixed positions disk restore single arrival");
            }finally{
                profile=snapshot;Rebuild();
                foreach(string suffix in new[]{"",".tmp",".bak"})if(System.IO.File.Exists(file+suffix))System.IO.File.Delete(file+suffix);
            }
        }
    }
}
