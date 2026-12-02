using Godot;
using System.Linq;
using System;
using System.Collections.Generic;
namespace Overstack {
    public partial class CargoGrid : Control {
        public ExpeditionGame Game;
        public string Location;
        public float Cell;
        public bool Trade;
        bool previewVisible,previewValid;
        Rect2 previewRect;
        bool rotate;
        Vector2 anchor;
        TextureRect ghost;
        Panel ghostFrame;
        readonly Dictionary<string,Control> tiles=new();
        static readonly float[] SearchDelays={.21f,.28f,.39f,.54f},RevealTimes={.18f,.25f,.34f,.50f};
        internal static float SearchDelay(int rarity)=>SearchDelays[Math.Clamp(rarity,0,3)];
        static readonly string[] Tier={"I","II","III","IV"};
        static StyleBoxFlat Border(Color bg,Color edge,int width=1){
            var s=new StyleBoxFlat{BgColor=bg,BorderColor=edge};s.SetBorderWidthAll(width);s.SetCornerRadiusAll(1);return s;
        }
        internal bool IsItemArtVisible(string id)=>tiles.TryGetValue(id,out var tile)&&tile.GetNodeOrNull<TextureRect>("SourceItemArt")!=null;
        internal Rect2? TileRect(string id)=>tiles.TryGetValue(id,out var tile)&&GodotObject.IsInstanceValid(tile)?tile.GetGlobalRect():null;
        Rect2? released;
        internal Rect2? DragRect=>released??(GodotObject.IsInstanceValid(ghostFrame)?ghostFrame.GetGlobalRect():(Rect2?)null);
        internal void RememberRelease(Vector2 point){
            if(dragSource!=null&&GodotObject.IsInstanceValid(ghostFrame))released=new Rect2(point-anchor*ghostFrame.Size,ghostFrame.Size);
        }
        internal void SuppressReturn()=>released=null;
        internal static void FitIcon(TextureRect icon,Item p,Vector2 extent){
            bool turn=(p.kind=="drive"&&p.h>p.w)||((p.kind=="rod"||p.kind=="cable507")&&p.w>p.h);
            Vector2 inner=extent*.93f;icon.Size=turn?new Vector2(inner.Y,inner.X):inner;
            icon.Position=(extent-icon.Size)*.5f;icon.PivotOffset=icon.Size*.5f;icon.RotationDegrees=turn?90:0;
        }
        Item dragSource;
        static readonly Color[] Rarity={new("#a4b3ad"),new("#7eae8b"),new("#b5a0d4"),new("#dfbe7c")};
        internal Item At(Vector2 pos){
            var x=Mathf.FloorToInt(pos.X/Cell);var y=Mathf.FloorToInt(pos.Y/Cell);
            return Game.HoldAt(Location).items.FirstOrDefault(p=>x>=p.x&&x<p.x+p.w&&y>=p.y&&y<p.y+p.h);
        }
        public override void _Ready(){
            MouseFilter=MouseFilterEnum.Stop;
            var hold=Game.HoldAt(Location);
            var cellStyle=Border(new Color("#101a16"),new Color("#52645b"));
            cellStyle.SetCornerRadiusAll(0);
            for(int y=0;y<hold.height;y++)for(int x=0;x<hold.width;x++){
                var cellPanel=new Panel{Position=new Vector2(x*Cell,y*Cell),Size=new Vector2(Cell,Cell),MouseFilter=MouseFilterEnum.Ignore};
                cellPanel.AddThemeStyleboxOverride("panel",cellStyle);AddChild(cellPanel);
            }
            foreach(var p in hold.items){
                bool known=Game.Known(Location,p),selected=Game.IsSelected(Location,p);
                var tile=new Panel{Position=new Vector2(p.x*Cell+1,p.y*Cell+1),Size=new Vector2(p.w*Cell-2,p.h*Cell-2),MouseFilter=MouseFilterEnum.Ignore,ClipContents=true};
                var edge=known?(selected?new Color(Trade?"#d5e6ae":"#d6e5bb"):Trade?new Color("#87978b"):Rarity[p.rarity]):new Color("#7a8a7e");
                var bg=known?(selected?new Color(Trade?"#445b38":"#354b36"):new Color(Trade?"#26382d":"#314136")):new Color("#29362e");
                tile.AddThemeStyleboxOverride("panel",Border(bg,edge,selected?2:1));
                AddChild(tile);tiles[p.id]=tile;
                var surface=new CargoTileSurface{Known=known,Selected=selected,Trade=Trade,Position=Vector2.Zero,Size=tile.Size,MouseFilter=MouseFilterEnum.Ignore};
                tile.AddChild(surface);
                if(known){
                    var texture=GD.Load<Texture2D>("res://Assets/OriginalArt/world_item_"+p.kind+".png");
                    var icon=new TextureRect{Name="SourceItemArt",ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,Texture=texture,Position=new Vector2(4,4),Size=new Vector2(tile.Size.X-8,tile.Size.Y-23),StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,MouseFilter=MouseFilterEnum.Ignore};
                    tile.AddChild(icon);FitIcon(icon,p,tile.Size);
                    if(!Trade||selected){
                        var tier=new Label{Text=Trade?"✓":Tier[p.rarity],Position=new Vector2(3,3),Size=new Vector2(27,17),MouseFilter=MouseFilterEnum.Ignore};
                        tier.AddThemeFontSizeOverride("font_size",13);tier.AddThemeColorOverride("font_color",Trade?new Color("#deefc9"):Rarity[p.rarity]);
                        tier.AddThemeStyleboxOverride("normal",Border(new Color("#132019aa"),Colors.Transparent,0));tile.AddChild(tier);
                    }
                    if(Game.NewlyRevealed(p.id)){
                        tile.Modulate=new Color(.5f,.5f,.5f,.55f);float duration=RevealTimes[p.rarity];var tween=tile.CreateTween();
                        tween.TweenProperty(tile,"modulate",new Color(1.16f,1.16f,1.16f,1),duration*.65f);
                        tween.TweenProperty(tile,"modulate",Colors.White,duration*.35f);
                    }
                    if(Game.TakeCargoMotion(Location,p.id,out var source))Game.AnimateCargo(p,tile,source);
                }
                var value=known?Game.Price(p).ToString():"?";
                float badgeWidth=known?Math.Min(tile.Size.X-4,value.Length*8+8):tile.Size.X-4;
                var label=new Label{Text=value,Position=new Vector2(known?tile.Size.X-badgeWidth-3:2,known?tile.Size.Y-21:2),Size=new Vector2(badgeWidth,known?18:tile.Size.Y-4),HorizontalAlignment=known?HorizontalAlignment.Right:HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,MouseFilter=MouseFilterEnum.Ignore};
                label.AddThemeFontSizeOverride("font_size",known?13:33);label.AddThemeColorOverride("font_color",known?new Color(Trade?"#e6dcb5":"#ecedda"):new Color("#87988c"));
                if(known)label.AddThemeStyleboxOverride("normal",Border(new Color("#132019aa"),Colors.Transparent,0));tile.AddChild(label);
            }
        }
        public override void _GuiInput(InputEvent e){
            if(e is InputEventMouseButton m&&m.ButtonIndex==MouseButton.Left&&!m.Pressed){
                if(GetViewport().GuiIsDragging())return;var p=At(m.Position);if(p!=null)Game.Select(Location,p);else if(!Trade)Game.TapEmpty(Location,Mathf.FloorToInt(m.Position.X/Cell),Mathf.FloorToInt(m.Position.Y/Cell));
            }
        }
        public override Variant _GetDragData(Vector2 atPosition){
            if(Trade)return default;
            var p=At(atPosition);if(p==null||!Game.Known(Location,p))return default;
            dragSource=p.Copy();released=null;rotate=Game.CargoDragTurn(Location,p.id);anchor=new Vector2(Mathf.Clamp((atPosition.X/Cell-p.x)/p.w,0,.999f),Mathf.Clamp((atPosition.Y/Cell-p.y)/p.h,0,.999f));
            var data=new Godot.Collections.Dictionary{{"from",Location},{"id",p.id},{"ax",anchor.X},{"ay",anchor.Y}};
            ghost=new TextureRect{ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,Texture=GD.Load<Texture2D>("res://Assets/OriginalArt/world_item_"+p.kind+".png"),Size=new Vector2(p.w*Cell,p.h*Cell),StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,Modulate=new Color(1,1,1,.85f)};
            var preview=new Control{MouseFilter=MouseFilterEnum.Ignore};
            ghostFrame=new Panel{Size=ghost.Size,MouseFilter=MouseFilterEnum.Ignore};ghostFrame.AddThemeStyleboxOverride("panel",Border(new Color("#314638b0"),new Color("#d9e8ba")));
            preview.AddChild(ghostFrame);ghostFrame.AddChild(ghost);UpdateGhost();
            tiles[p.id].Modulate=new Color(1,1,1,.30f);
            Game.BeginGridDrag(this);Game.CargoCue("grab");SetDragPreview(preview);return data;
        }
        internal bool DragRotated=>rotate;
        internal void RotateGhost(){
            if(dragSource==null||dragSource.w==dragSource.h||!GodotObject.IsInstanceValid(ghost))return;
            rotate=!rotate;UpdateGhost();Game.CargoCue("rotate");
        }
        void UpdateGhost(){
            if(!GodotObject.IsInstanceValid(ghostFrame)||dragSource==null)return;
            var p=dragSource.Copy();if(rotate)(p.w,p.h)=(p.h,p.w);
            ghostFrame.Size=new Vector2(p.w*Cell,p.h*Cell);
            ghostFrame.Position=-anchor*ghostFrame.Size;FitIcon(ghost,p,ghostFrame.Size);
        }
        internal static Vector2I PlanCell(Vector2 point,float cell,Vector2 grab,int w,int h,int gw,int gh){
            return new Vector2I(
                Math.Clamp(Mathf.FloorToInt(point.X/cell)-Mathf.FloorToInt(grab.X*w),0,Math.Max(0,gw-w)),
                Math.Clamp(Mathf.FloorToInt(point.Y/cell)-Mathf.FloorToInt(grab.Y*h),0,Math.Max(0,gh-h)));
        }
        bool Plan(Vector2 atPosition,Variant data,out string from,out string id,out int x,out int y,out int w,out int h,out bool rotated){
            from=id=null;x=y=w=h=0;rotated=false;
            if(Trade||data.VariantType!=Variant.Type.Dictionary)return false;
            var d=data.AsGodotDictionary();if(!d.ContainsKey("from")||!d.ContainsKey("id")||!d.ContainsKey("ax")||!d.ContainsKey("ay"))return false;
            from=d["from"].AsString();id=d["id"].AsString();if(from!="crate"&&from!="cargo")return false;
            string itemId=id;var item=Game.HoldAt(from).items.Find(p=>p.id==itemId);if(item==null)return false;
            rotated=Game.GridDragRotated;w=rotated?item.h:item.w;h=rotated?item.w:item.h;
            var hold=Game.HoldAt(Location);
            var grab=new Vector2(Mathf.Clamp(d["ax"].AsSingle(),0,.999f),Mathf.Clamp(d["ay"].AsSingle(),0,.999f));
            var pos=PlanCell(atPosition,Cell,grab,w,h,hold.width,hold.height);x=pos.X;y=pos.Y;return true;
        }
        public override bool _CanDropData(Vector2 atPosition,Variant data){
            if(!Plan(atPosition,data,out var from,out var id,out int x,out int y,out int w,out int h,out bool rotated))return false;
            previewRect=new Rect2(x*Cell+1,y*Cell+1,w*Cell-2,h*Cell-2);
            bool valid=Game.CanMove(from,id,Location,x,y,rotated);
            bool changed=!previewVisible||previewValid!=valid;previewVisible=true;previewValid=valid;
            if(changed)Game.CargoCue(valid?"slot":"blocked");QueueRedraw();return valid;
        }
        public override void _Draw(){
            // Child tiles render over parent's _Draw. A separate topmost overlay
            // created below draws the footprint above every item.
        }
        Control outline;
        public override void _Process(double delta){
            if(!GetViewport().GuiIsDragging()&&dragSource!=null){
                if(tiles.TryGetValue(dragSource.id,out var tile)&&GodotObject.IsInstanceValid(tile)){
                    tile.Modulate=Colors.White;
                    if(released.HasValue&&!GetViewport().GuiIsDragSuccessful())Game.AnimateCargo(dragSource,tile,released.Value);
                }
                dragSource=null;ghost=null;ghostFrame=null;released=null;rotate=false;
            }
            bool show=previewVisible&&GetViewport().GuiIsDragging()&&new Rect2(Vector2.Zero,Size).HasPoint(GetLocalMousePosition());
            if(!show){previewVisible=false;if(GodotObject.IsInstanceValid(outline))outline.Visible=false;return;}
            if(!GodotObject.IsInstanceValid(outline)){outline=new ColorRect{MouseFilter=MouseFilterEnum.Ignore,ZIndex=10};AddChild(outline);}
            outline.Visible=true;outline.Position=previewRect.Position;outline.Size=previewRect.Size;
            ((ColorRect)outline).Color=previewValid?new Color("#99bd8450"):new Color("#bd776b44");
        }
        public override void _DropData(Vector2 atPosition,Variant data){
            if(!Plan(atPosition,data,out var from,out var id,out int x,out int y,out _,out _,out bool rotated)||!Game.CanMove(from,id,Location,x,y,rotated))return;
            Game.Move(from,id,Location,x,y,rotated);previewVisible=false;
        }
    }
}
