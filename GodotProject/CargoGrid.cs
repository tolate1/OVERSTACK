using Godot;
using System.Linq;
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
        Item dragSource;
        static readonly Color[] Rarity={new("#a2b1a7"),new("#8bc28f"),new("#b49bdb"),new("#e8bf69")};
        Item At(Vector2 pos){
            var x=Mathf.FloorToInt(pos.X/Cell);var y=Mathf.FloorToInt(pos.Y/Cell);
            return Game.HoldAt(Location).items.FirstOrDefault(p=>x>=p.x&&x<p.x+p.w&&y>=p.y&&y<p.y+p.h);
        }
        public override void _Ready(){
            MouseFilter=MouseFilterEnum.Stop;
            var hold=Game.HoldAt(Location);
            for(int y=0;y<hold.height;y++)for(int x=0;x<hold.width;x++)
                AddChild(new ColorRect{Position=new Vector2(x*Cell+.5f,y*Cell+.5f),Size=new Vector2(Cell-1,Cell-1),Color=new Color("#202e25"),MouseFilter=MouseFilterEnum.Ignore});
            foreach(var p in hold.items){
                bool known=Game.Known(Location,p),selected=Game.IsSelected(Location,p);
                var tile=new ColorRect{Position=new Vector2(p.x*Cell+1,p.y*Cell+1),Size=new Vector2(p.w*Cell-2,p.h*Cell-2),Color=known?selected?new Color("#506943"):new Color("#354c3c"):new Color("#29332e"),MouseFilter=MouseFilterEnum.Ignore,ClipContents=true};
                AddChild(tile);
                tile.AddChild(new ColorRect{Size=new Vector2(tile.Size.X,3),Color=known?Rarity[p.rarity]:new Color("#536258"),MouseFilter=MouseFilterEnum.Ignore});
                if(known){
                    var texture=GD.Load<Texture2D>("res://Assets/OriginalArt/world_item_"+p.kind+".png");
                    var icon=new TextureRect{ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,Texture=texture,Position=new Vector2(4,4),Size=new Vector2(tile.Size.X-8,tile.Size.Y-23),StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,MouseFilter=MouseFilterEnum.Ignore};
                    tile.AddChild(icon);
                    if(Game.NewlyRevealed(p.id)){tile.Modulate=new Color(1,1,1,0);var tween=tile.CreateTween();tween.TweenProperty(tile,"modulate:a",1f,.18f+p.rarity*.055f);}
                }
                var label=new Label{Text=known?Game.Price(p).ToString():"?",Position=new Vector2(2,known?tile.Size.Y-21:5),Size=new Vector2(tile.Size.X-4,known?19:tile.Size.Y-10),HorizontalAlignment=HorizontalAlignment.Center,MouseFilter=MouseFilterEnum.Ignore};
                label.AddThemeFontSizeOverride("font_size",known?13:24);label.AddThemeColorOverride("font_color",known?Rarity[p.rarity]:Colors.White);tile.AddChild(label);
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
            dragSource=p.Copy();rotate=false;anchor=new Vector2(Mathf.Clamp((atPosition.X/Cell-p.x)/p.w,0,.999f),Mathf.Clamp((atPosition.Y/Cell-p.y)/p.h,0,.999f));
            var data=new Godot.Collections.Dictionary{{"from",Location},{"id",p.id},{"ax",anchor.X},{"ay",anchor.Y}};
            ghost=new TextureRect{ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,Texture=GD.Load<Texture2D>("res://Assets/OriginalArt/world_item_"+p.kind+".png"),Size=new Vector2(p.w*Cell,p.h*Cell),StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,Modulate=new Color(1,1,1,.85f)};
            Game.BeginGridDrag(this);SetDragPreview(ghost);return data;
        }
        internal bool DragRotated=>rotate;
        internal void RotateGhost(){
            if(dragSource==null||!GodotObject.IsInstanceValid(ghost))return;
            rotate=!rotate;ghost.Size=new Vector2((rotate?dragSource.h:dragSource.w)*Cell,(rotate?dragSource.w:dragSource.h)*Cell);
        }
        bool Plan(Vector2 atPosition,Variant data,out string from,out string id,out int x,out int y,out int w,out int h,out bool rotated){
            from=id=null;x=y=w=h=0;rotated=false;
            if(Trade||data.VariantType!=Variant.Type.Dictionary)return false;
            var d=data.AsGodotDictionary();if(!d.ContainsKey("from")||!d.ContainsKey("id")||!d.ContainsKey("ax")||!d.ContainsKey("ay"))return false;
            from=d["from"].AsString();id=d["id"].AsString();if(from!="crate"&&from!="cargo")return false;
            string itemId=id;var item=Game.HoldAt(from).items.Find(p=>p.id==itemId);if(item==null)return false;
            rotated=Game.GridDragRotated;w=rotated?item.h:item.w;h=rotated?item.w:item.h;
            x=Mathf.FloorToInt(atPosition.X/Cell)-Mathf.FloorToInt(d["ax"].AsSingle()*w);
            y=Mathf.FloorToInt(atPosition.Y/Cell)-Mathf.FloorToInt(d["ay"].AsSingle()*h);return true;
        }
        public override bool _CanDropData(Vector2 atPosition,Variant data){
            if(!Plan(atPosition,data,out var from,out var id,out int x,out int y,out int w,out int h,out bool rotated))return false;
            previewRect=new Rect2(x*Cell+1,y*Cell+1,w*Cell-2,h*Cell-2);
            previewVisible=true;previewValid=Game.CanMove(from,id,Location,x,y,rotated);QueueRedraw();return previewValid;
        }
        public override void _Draw(){
            // Child tiles render over parent's _Draw. A separate topmost overlay
            // created below draws the footprint above every item.
        }
        Control outline;
        public override void _Process(double delta){
            bool show=previewVisible&&GetViewport().GuiIsDragging()&&new Rect2(Vector2.Zero,Size).HasPoint(GetLocalMousePosition());
            if(!show){previewVisible=false;if(GodotObject.IsInstanceValid(outline))outline.Visible=false;return;}
            if(!GodotObject.IsInstanceValid(outline)){outline=new ColorRect{MouseFilter=MouseFilterEnum.Ignore,ZIndex=10};AddChild(outline);}
            outline.Visible=true;outline.Position=previewRect.Position;outline.Size=previewRect.Size;
            ((ColorRect)outline).Color=previewValid?new Color(.65f,.91f,.52f,.45f):new Color(.96f,.35f,.25f,.48f);
        }
        public override void _DropData(Vector2 atPosition,Variant data){
            if(!Plan(atPosition,data,out var from,out var id,out int x,out int y,out _,out _,out bool rotated)||!Game.CanMove(from,id,Location,x,y,rotated))return;
            Game.Move(from,id,Location,x,y,rotated);previewVisible=false;
        }
    }
}
