using Godot;
namespace Overstack {
    public partial class HudMeter : Control {
        float value;
        readonly StyleBoxFlat track=new(){BgColor=new Color("#414141")};
        readonly StyleBoxFlat fill=new(){BgColor=new Color("#acd8b7")};
        public float Value {
            get=>value;
            set {float next=Mathf.Clamp(value,0f,1f);if(next==this.value)return;this.value=next;QueueRedraw();}
        }
        public Color FillColor {get=>fill.BgColor;set{if(fill.BgColor==value)return;fill.BgColor=value;QueueRedraw();}}
        public Color TrackColor {get=>track.BgColor;set{if(track.BgColor==value)return;track.BgColor=value;QueueRedraw();}}
        public override void _Draw(){
            int radius=Mathf.RoundToInt(Size.Y*.5f);track.SetCornerRadiusAll(radius);fill.SetCornerRadiusAll(radius);
            DrawStyleBox(track,new Rect2(Vector2.Zero,Size));
            if(value>0)DrawStyleBox(fill,new Rect2(Vector2.Zero,new Vector2(Size.X*value,Size.Y)));
        }
    }
}
