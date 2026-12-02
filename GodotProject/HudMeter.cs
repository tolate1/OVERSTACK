using Godot;
namespace Overstack {
    public partial class HudMeter : Control {
        float value;
        Color fillColor=new("#acd8b7"),trackColor=new("#414141");
        public float Value {
            get=>value;
            set {float next=Mathf.Clamp(value,0f,1f);if(next==this.value)return;this.value=next;QueueRedraw();}
        }
        public Color FillColor {get=>fillColor;set{if(fillColor==value)return;fillColor=value;QueueRedraw();}}
        public Color TrackColor {get=>trackColor;set{if(trackColor==value)return;trackColor=value;QueueRedraw();}}
        void Capsule(float w,float h,Color color){
            if(w<=0||h<=0)return;
            // Pure CanvasItem geometry: avoid per-meter RefCounted styleboxes.
            float r=Mathf.Min(w,h)*.5f;
            if(w>=h){
                DrawRect(new Rect2(r,0,w-2*r,h),color);
                DrawCircle(new Vector2(r,r),r,color,true,-1,true);
                DrawCircle(new Vector2(w-r,r),r,color,true,-1,true);
            }else{
                DrawRect(new Rect2(0,r,w,h-2*r),color);
                DrawCircle(new Vector2(r,r),r,color,true,-1,true);
                DrawCircle(new Vector2(r,h-r),r,color,true,-1,true);
            }
        }
        public override void _Draw(){Capsule(Size.X,Size.Y,trackColor);Capsule(Size.X*value,Size.Y,fillColor);}
    }
}
