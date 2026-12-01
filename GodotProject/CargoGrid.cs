using Godot;
using System.Linq;
namespace Overstack {
    public partial class CargoGrid : Control {
        public ExpeditionGame Game;
        public string Location;
        public float Cell;
        public bool Trade;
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
                    var texture=GD.Load<Texture2D>("res://Assets/Icons/item_"+p.kind+".png");
                    var icon=new TextureRect{ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,Texture=texture,Position=new Vector2(4,4),Size=new Vector2(tile.Size.X-8,tile.Size.Y-23),StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,MouseFilter=MouseFilterEnum.Ignore};
                    tile.AddChild(icon);
                }
                var label=new Label{Text=known?Game.Price(p).ToString():"?",Position=new Vector2(2,known?tile.Size.Y-21:5),Size=new Vector2(tile.Size.X-4,known?19:tile.Size.Y-10),HorizontalAlignment=HorizontalAlignment.Center,MouseFilter=MouseFilterEnum.Ignore};
                label.AddThemeFontSizeOverride("font_size",known?13:24);label.AddThemeColorOverride("font_color",known?Rarity[p.rarity]:Colors.White);tile.AddChild(label);
            }
        }
        public override void _GuiInput(InputEvent e){
            if(e is InputEventMouseButton m&&m.ButtonIndex==MouseButton.Left&&!m.Pressed){
                var p=At(m.Position);if(p!=null)Game.Select(Location,p);
            }
        }
        public override Variant _GetDragData(Vector2 atPosition){
            if(Trade)return default;
            var p=At(atPosition);if(p==null||!Game.Known(Location,p))return default;
            var data=new Godot.Collections.Dictionary{
                {"from",Location},{"id",p.id},{"ox",Mathf.FloorToInt(atPosition.X/Cell)-p.x},{"oy",Mathf.FloorToInt(atPosition.Y/Cell)-p.y}
            };
            var ghost=new TextureRect{ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,Texture=GD.Load<Texture2D>("res://Assets/Icons/item_"+p.kind+".png"),Size=new Vector2(p.w*Cell,p.h*Cell),StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,Modulate=new Color(1,1,1,.85f)};
            SetDragPreview(ghost);return data;
        }
        public override bool _CanDropData(Vector2 atPosition,Variant data){
            if(Trade||data.VariantType!=Variant.Type.Dictionary)return false;
            var d=data.AsGodotDictionary();if(!d.ContainsKey("from")||!d.ContainsKey("id")||!d.ContainsKey("ox")||!d.ContainsKey("oy"))return false;
            return Game.CanMove(d["from"].AsString(),d["id"].AsString(),Location,Mathf.FloorToInt(atPosition.X/Cell)-d["ox"].AsInt32(),Mathf.FloorToInt(atPosition.Y/Cell)-d["oy"].AsInt32(),false);
        }
        public override void _DropData(Vector2 atPosition,Variant data){
            if(!_CanDropData(atPosition,data))return;var d=data.AsGodotDictionary();
            Game.Move(d["from"].AsString(),d["id"].AsString(),Location,Mathf.FloorToInt(atPosition.X/Cell)-d["ox"].AsInt32(),Mathf.FloorToInt(atPosition.Y/Cell)-d["oy"].AsInt32());
        }
    }
}
