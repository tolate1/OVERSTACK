using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Overstack {
    public partial class ExpeditionGame {
        // 5.08 salvage507.js is the authoritative physical two-hold workspace.
        // It intentionally rejects occupied footprints instead of moving neighbours.
        int cargoFinger=-1;
        bool cargoTouchMoved,cargoTouchTurn,cargoTouchEmulated;
        string cargoTouchFrom;
        Item cargoTouchItem;
        Vector2 cargoTouchStart,cargoTouchPoint,cargoTouchAnchor;
        Panel cargoTouchGhost;
        TextureRect cargoTouchIcon;
        ColorRect cargoTouchOutline;
        Rect2 cargoTouchOrigin;
        bool CargoTouchActive=>cargoFinger>=0;
        CargoGrid CargoGridAt(Vector2 point)=>cargoGrids.Values.FirstOrDefault(g=>GodotObject.IsInstanceValid(g)&&g.Visible&&!g.Trade&&g.GetGlobalRect().HasPoint(point));
        void CancelCargoTouch(){
            cargoFinger=-1;cargoTouchItem=null;cargoTouchFrom=null;cargoTouchMoved=false;
            Remove(cargoTouchGhost);Remove(cargoTouchOutline);cargoTouchGhost=null;cargoTouchOutline=null;cargoTouchIcon=null;
        }
        bool HandleCargoTouch(InputEvent e){
            if(screen!="cargo"&&screen!="cargoOnly"){cargoTouchEmulated=false;return false;}
            // Godot-generated mouse events must not duplicate native finger commits.
            if(e is InputEventMouse m&&m.Device==-1&&cargoTouchEmulated){
                if(m is InputEventMouseButton b&&!b.Pressed&&!CargoTouchActive)cargoTouchEmulated=false;
                return true;
            }
            if(e is InputEventScreenTouch finger){
                if(finger.Pressed){
                    if(CargoTouchActive)return true;
                    cargoTouchEmulated=false;
                    var grid=CargoGridAt(finger.Position);
                    if(grid==null||GetViewport().GuiIsDragging())return false;
                    cargoTouchEmulated=true;UnlockOriginalAudio();CancelCargoVisuals();
                    var item=grid.At(finger.Position-grid.GetGlobalRect().Position);
                    if(item==null||!Known(grid.Location,item)){
                        if(item==null)TapEmpty(grid.Location,Mathf.FloorToInt((finger.Position.X-grid.GetGlobalRect().Position.X)/grid.Cell),Mathf.FloorToInt((finger.Position.Y-grid.GetGlobalRect().Position.Y)/grid.Cell));
                        return true;
                    }
                    cargoTouchOrigin=grid.TileRect(item.id).Value;
                    cargoTouchTurn=CargoDragTurn(grid.Location,item.id);
                    Select(grid.Location,item);
                    cargoFinger=finger.Index;cargoTouchFrom=grid.Location;cargoTouchItem=item.Copy();
                    cargoTouchStart=cargoTouchPoint=finger.Position;
                    var q=(finger.Position-cargoTouchOrigin.Position)/cargoTouchOrigin.Size;
                    cargoTouchAnchor=new Vector2(Mathf.Clamp(q.X,0,.999f),Mathf.Clamp(q.Y,0,.999f));
                    return true;
                }
                if(finger.Index!=cargoFinger)return CargoTouchActive||cargoTouchEmulated;
                if(finger.Canceled){CancelCargoTouch();return true;}
                UpdateCargoTouch(finger.Position);
                var from=cargoTouchFrom;var itemId=cargoTouchItem.id;var itemCopy=cargoTouchItem;
                bool moved=cargoTouchMoved,turn=cargoTouchTurn;
                var source=GodotObject.IsInstanceValid(cargoTouchGhost)?cargoTouchGhost.GetGlobalRect():cargoTouchOrigin;
                bool valid=TouchPlan(finger.Position,out var destination,out var cell,out _,out _);
                CancelCargoTouch();
                if(moved){
                    if(valid)Move(from,itemId,destination,cell.X,cell.Y,turn,source);
                    else{message="Предмет остался в исходных ячейках.";QueueCargoMotion(from,itemId,source);dirty=true;CargoCue("blocked");}
                }
                return true;
            }
            if(e is InputEventScreenDrag drag&&CargoTouchActive){
                if(drag.Index==cargoFinger)UpdateCargoTouch(drag.Position);
                return true;
            }
            return false;
        }
        bool TouchPlan(Vector2 point,out string destination,out Vector2I cell,out Rect2 footprint,out bool inGrid){
            destination=null;cell=Vector2I.Zero;footprint=new Rect2();inGrid=false;
            if(cargoTouchItem==null)return false;
            var grid=CargoGridAt(point);if(grid==null)return false;
            inGrid=true;destination=grid.Location;var hold=HoldAt(destination);
            int w=cargoTouchTurn?cargoTouchItem.h:cargoTouchItem.w,h=cargoTouchTurn?cargoTouchItem.w:cargoTouchItem.h;
            cell=CargoGrid.PlanCell(point-grid.GetGlobalRect().Position,grid.Cell,cargoTouchAnchor,w,h,hold.width,hold.height);
            footprint=new Rect2(grid.GetGlobalRect().Position+new Vector2(cell.X*grid.Cell+1,cell.Y*grid.Cell+1),new Vector2(Math.Min(w,hold.width)*grid.Cell-2,Math.Min(h,hold.height)*grid.Cell-2));
            return CanMove(cargoTouchFrom,cargoTouchItem.id,destination,cell.X,cell.Y,cargoTouchTurn);
        }
        void RotateCargoTouch(){
            if(cargoTouchItem==null||cargoTouchItem.w==cargoTouchItem.h)return;
            cargoTouchTurn=!cargoTouchTurn;CargoCue("rotate");UpdateCargoTouch(cargoTouchPoint);
        }
        void UpdateCargoTouch(Vector2 point){
            if(!CargoTouchActive||cargoTouchItem==null)return;
            cargoTouchPoint=point;
            if(!cargoTouchMoved&&point.DistanceTo(cargoTouchStart)<5)return;
            if(!cargoTouchMoved){
                cargoTouchMoved=true;CargoCue("grab");
                cargoTouchGhost=new Panel{MouseFilter=Control.MouseFilterEnum.Ignore,ZIndex=30};
                var style=new StyleBoxFlat{BgColor=new Color("#314638b0"),BorderColor=new Color("#d9e8ba")};style.SetBorderWidthAll(1);
                cargoTouchGhost.AddThemeStyleboxOverride("panel",style);root.AddChild(cargoTouchGhost);
                cargoTouchIcon=new TextureRect{ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,Texture=OriginalTexture("world_item_"+cargoTouchItem.kind),StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,MouseFilter=Control.MouseFilterEnum.Ignore};cargoTouchGhost.AddChild(cargoTouchIcon);
                cargoTouchOutline=new ColorRect{MouseFilter=Control.MouseFilterEnum.Ignore,ZIndex=25};root.AddChild(cargoTouchOutline);
            }
            var item=cargoTouchItem.Copy();if(cargoTouchTurn)(item.w,item.h)=(item.h,item.w);
            float cell=cargoGrids[cargoTouchFrom].Cell;
            var size=new Vector2(item.w*cell-2,item.h*cell-2);
            cargoTouchGhost.Size=size;cargoTouchGhost.GlobalPosition=point-cargoTouchAnchor*size;CargoGrid.FitIcon(cargoTouchIcon,item,size);
            bool valid=TouchPlan(point,out _,out _,out var footprint,out bool inGrid);
            cargoTouchOutline.Visible=inGrid;
            if(inGrid){cargoTouchOutline.GlobalPosition=footprint.Position;cargoTouchOutline.Size=footprint.Size;cargoTouchOutline.Color=valid?new Color(.65f,.91f,.52f,.45f):new Color(.96f,.35f,.25f,.48f);}
        }
        async Task VerifyCargoTouch(){
            var snapshot=ProfileStoreGodot.Copy(profile);var vp=GetViewport();
            void Finger(int index,Vector2 p,bool pressed)=>vp.PushInput(new InputEventScreenTouch{Index=index,Position=p,Pressed=pressed},true);
            void Drag(int index,Vector2 p)=>vp.PushInput(new InputEventScreenDrag{Index=index,Position=p},true);
            void Check(bool ok,string reason){if(!ok)throw new Exception("Native cargo touch: "+reason);}
            async Task Frame(){await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
            try{
                dirty=false;BuildPage();await Frame();
                var item=R.crate.hold.items[0].Copy();var origin=cargoGrids["crate"].TileRect(item.id).Value.GetCenter();
                var target=cargoGrids["cargo"].GetGlobalRect().Position+new Vector2(24,24);
                int total=R.crate.hold.Value+R.cargo.Value,bank=profile.credits;
                Finger(0,origin,true);Check(CargoTouchActive&&cargoFinger==0,"owner press");
                Drag(0,target);Check(cargoTouchMoved&&TouchPlan(target,out _,out _,out _,out _),"valid footprint");
                Finger(1,target,true);Drag(1,new Vector2(8,690));Finger(1,target,false);
                Check(cargoFinger==0&&cargoTouchPoint==target,"second finger isolation");
                await Capture("cargo_touch_preview");
                Finger(0,target,false);await Frame();
                Check(!CargoTouchActive&&R.cargo.items.Any(p=>p.id==item.id)&&!R.crate.hold.items.Any(p=>p.id==item.id),"cross-grid move");
                Check(R.cargo.Valid()&&R.crate.hold.Valid()&&R.cargo.Value+R.crate.hold.Value==total&&profile.credits==bank,"transaction invariants");
                var placed=cargoGrids["cargo"].TileRect(item.id).Value.GetCenter();
                Finger(0,placed,true);Drag(0,new Vector2(8,690));CancelCargoDrag();Finger(0,new Vector2(8,690),false);await Frame();
                Check(!CargoTouchActive&&cargoTouchGhost==null&&R.cargo.items.Any(p=>p.id==item.id),"cancel without mutation");
                GD.Print("G1_R_CARGO_TOUCH_OK ownership preview cross-grid cancellation");
            }finally{
                CancelCargoDrag();CancelCargoVisuals();cargoMotions.Clear();cargoTouchEmulated=false;profile=snapshot;
                selectedId=selectedHold=null;cargoTurn=false;discardId="";dirty=false;BuildPage();await Frame();
            }
        }
    }
}
