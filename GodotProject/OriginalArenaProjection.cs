using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        async Task VerifySourceArenaProjection(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                profile=new Profile();Switch("home");StartRun();
                if(Math.Abs(R.z+1.8f)>.0001f||R.x!=0||R.enemies.Count!=3||R.crate.projectionVersion!=1)throw new Exception("Source room entry");
                var pixels=new[]{(180f,188f),(77f,237f),(283f,236f)};
                for(int i=0;i<3;i++){
                    var e=R.enemies[i];var p=pixels[i];
                    if(Math.Abs(SourceArena.ScreenX(e.x)-p.Item1)>.001f||Math.Abs(SourceArena.ScreenY(e.z)-p.Item2)>.001f)throw new Exception("Source spawn coordinates "+i);
                }
                dirty=false;BuildPage();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                Vector2 Project(float x,float y)=>new Vector2(ArenaLeft+x*ArenaWidth/360,ArenaTop+y*ArenaHeight/520);
                if(WorldUiPoint(P(R.x,R.z)).DistanceTo(Project(180,350))>2)throw new Exception("Camera source projection");
                foreach(var e in R.enemies)if(WorldUiPoint(P(e.x,e.z)).DistanceTo(Project(SourceArena.ScreenX(e.x),SourceArena.ScreenY(e.z)))>2)throw new Exception("Enemy projection");
                VerifySealedEntryState();
                await Capture("source_arena_entry");
                WriteMatchedEntryState();
                float x=R.x,z=R.z;
                ExpeditionFlow.Move(R,1,1,20);
                if(Math.Abs(SourceArena.ScreenX(R.x)-12)>.001f||Math.Abs(SourceArena.ScreenY(R.z)-12)>.001f)throw new Exception("Source upper movement bound");
                ExpeditionFlow.Move(R,-1,-1,20);
                if(Math.Abs(SourceArena.ScreenX(R.x)-348)>.001f||Math.Abs(SourceArena.ScreenY(R.z)-508)>.001f)throw new Exception("Source lower movement bound");
                R.x=x;R.z=z;
                for(int i=0;i<5;i++){
                    R.crate.spot=i;R.crate.projectionVersion=1;var a=CratePos();
                    R.crate.projectionVersion=0;var b=CratePos();
                    if(Math.Abs(a.X+b.X)>.001f||Math.Abs(a.Z-b.Z)>.001f)throw new Exception("Legacy crate projection "+i);
                }
                R.crate.spot=0;R.crate.projectionVersion=1;R.enemies.Clear();R.reserve.Clear();R.phase="exit";R.x=0;R.z=-1.8f;
                Rebuild();dirty=false;BuildPage();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(!crateAction.Visible||crateAction.GetGlobalRect().GetCenter().DistanceTo(WorldUiPoint(CratePos()))>.01f)throw new Exception("World crate hit region");
                var vp=GetViewport();var point=crateAction.GetGlobalRect().GetCenter();
                void Click(Vector2 at){vp.PushInput(new InputEventMouseButton{Position=at,GlobalPosition=at,ButtonIndex=MouseButton.Left,Pressed=true},true);
                    vp.PushInput(new InputEventMouseButton{Position=at,GlobalPosition=at,ButtonIndex=MouseButton.Left,Pressed=false},true);}
                Click(point);
                if(flightTarget!="crate"||PilotActive||R.crate.opened||screen!="world")throw new Exception("World click approach");
                // Source approach stops short and requires a second click.
                R.x=CratePos().X;R.z=CratePos().Z-1.08f;flightTarget="";SyncArt(0);dirty=false;BuildPage();WorldFeedback();
                if(!crateMarker.Visible||crateMarker.Text!="Открыть")throw new Exception("World near label");
                await Capture("source_crate_world_action");
                Click(crateAction.GetGlobalRect().GetCenter());
                if(screen!="opening"||!R.crate.opened)throw new Exception("World click open");
                dirty=false;BuildPage();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(!crateAction.Visible||crateMarker.Text!="Пропустить")throw new Exception("World opening skip");
                Click(crateAction.GetGlobalRect().GetCenter());
                if(screen!="cargo")throw new Exception("World click skip");
                GD.Print("G1_R_SOURCE_ARENA_OK entry=180/350 camera=true legacy_crates=true world_click=true sealed_state=true");
            }finally{profile=snapshot;Rebuild();Switch("world");dirty=false;BuildPage();}
        }
    }
}
