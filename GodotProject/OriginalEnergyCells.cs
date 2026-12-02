using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        // Source 022.part paintCells: tilted 10x16 battery, rounded 2px
        // corners, 13px green halo and fade in its final half-second.
        readonly Dictionary<EnergyCellState,Node3D> cellArt=new();
        void ResetCellArt()=>cellArt.Clear();
        Node3D BuildCellArt(){
            var root=new Node3D{Name="EnergyCell"};world.AddChild(root);
            var glow=ArtifactRadial(root,"CellHalo",new[]{new Color("#b7eece77"),new Color("#b7eece77"),new Color("#b7eece00")},new[]{0f,1f/13,1f},2);
            glow.Scale=new Vector3(13/ArtPixelsPerUnit,1,13/ArtPixelsPerUnit);
            var body=new Node3D{Name="CellBody",Rotation=new Vector3(0,.25f,0)};root.AddChild(body);
            var corners=new[]{new Vector2(3,6),new Vector2(-3,6),new Vector2(-3,-6),new Vector2(3,-6)};
            var points=new List<float>();
            for(int i=0;i<4;i++)for(int j=0;j<=5;j++){
                float angle=i*Mathf.Pi/2+j*Mathf.Pi/10;
                points.Add(corners[i].X+2*Mathf.Cos(angle));
                points.Add(corners[i].Y+2*Mathf.Sin(angle));
            }
            AuxPoly(body,"Battery","#192e2a","#b8e4d3",.16f,points.ToArray());
            AuxRect(body,"Charge",-2,-5,4,10,"#b4efce",.17f);
            AuxRect(body,"Terminal",-2,-10,4,2,"#b4efce",.17f);
            return root;
        }
        void SyncCellArt(){
            foreach(var c in cellArt.Keys.Where(c=>!R.cells.Contains(c)).ToArray()){Remove(cellArt[c]);cellArt.Remove(c);}
            foreach(var c in R.cells){
                if(!cellArt.TryGetValue(c,out var root)){root=BuildCellArt();cellArt[c]=root;}
                root.Position=P(c.x,c.z);root.Visible=R.phase=="combat";
                float alpha=Mathf.Clamp(c.life*2,0,1);
                SetFXAlpha(root.GetNode<MeshInstance3D>("CellHalo"),alpha);
                foreach(var child in root.GetNode<Node3D>("CellBody").GetChildren().OfType<MeshInstance3D>())SetFXAlpha(child,alpha);
            }
        }
        void OriginalCellPickup(Vector3 a){
            var root=FXRoot("CellPickup");root.Position=FloorPoint(a);
            var light=FXLight(root,"RepairGlow","blue",.44f,Vector3.Zero);
            var rays=Enumerable.Range(0,6).Select(i=>ArtifactStroke(root,"RepairRay"+i,4,1.3f,new Color("#b4efce"))).ToArray();
            AddNativeFX(root,"cell-pickup",.36f,2,(k,fade)=>{
                SetFXAlpha(light,.45f*fade);
                for(int i=0;i<6;i++)SetRadialStroke(rays[i],i*Mathf.Tau/6,(9+13*k)/ArtPixelsPerUnit,.29f,1,fade);
            });
        }
        async Task VerifyEnergyCells(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            string file=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"overstack-cells-"+Guid.NewGuid()+".json");
            try{
                AdvanceNativeFX(2);R.phase="combat";R.enemies.Clear();R.cells.Clear();R.artifacts.Clear();
                R.x=R.z=0;R.dashClock=3;R.hp=CombatRules.MaxHp(R)*.5f;
                var e=CombatRules.Spawn(R,"ram",.8f,0);e.role="elite";
                CombatRules.Hit(R,e,e.hp,"shot",FX);SyncArt(0);
                if(R.cells.Count!=1||cellArt.Count!=1||R.cells[0].heal!=8)throw new Exception("Cell creation");
                await Capture("original_energy_cell");
                if(!ProfileStoreGodot.WriteAt(profile,file))throw new Exception("Cell save");
                profile=ProfileStoreGodot.LoadAt(file);Rebuild();
                var c=R.cells.Single();if(c.life!=6||c.heal!=8||Math.Abs(c.x-.8f)>.001f)throw new Exception("Cell restore");
                float hp=R.hp;
                CombatSimulation.CollectCells(R,.1f,FX);SyncArt(0);
                if(R.cells.Count!=1||c.x>=.8f||cellArt.Count!=1)throw new Exception("Cell attraction");
                CombatSimulation.CollectCells(R,.3f,FX);SyncArt(0);
                if(R.cells.Count!=0||cellArt.Count!=0||Math.Abs(R.dashClock-1.75f)>.001f||Math.Abs(R.hp-hp-CombatRules.MaxHp(R)*.08f)>.001f||!nativeFX.Any(n=>n.group=="cell-pickup"))throw new Exception("Cell collection");
                await Capture("original_energy_cell_pickup");
                GD.Print("G1_R_ENERGY_CELLS_OK drop magnet disk restore pickup cleanup");
            }finally{
                profile=snapshot;Rebuild();
                foreach(string suffix in new[]{"",".tmp",".bak"})if(System.IO.File.Exists(file+suffix))System.IO.File.Delete(file+suffix);
            }
        }
    }
}
