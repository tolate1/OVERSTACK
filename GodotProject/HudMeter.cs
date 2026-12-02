using Godot;
namespace Overstack {
    // The original HUD uses fixed-height canvas bars, without theme minimum sizes.
    public partial class HudMeter : Control {
        float value;
        public float Value {
            get=>value;
            set {float next=Mathf.Clamp(value,0f,1f);if(next==this.value)return;this.value=next;QueueRedraw();}
        }
        public override void _Draw(){
            DrawRect(new Rect2(Vector2.Zero,Size),new Color("#2d3735"));
            if(value>0)DrawRect(new Rect2(Vector2.Zero,new Vector2(Size.X*value,Size.Y)),new Color("#b5d8c1"));
        }
    }
}
