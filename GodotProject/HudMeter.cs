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
            if(w<=0||h<=0||color.A<=0)return;
            // A single non-overlapping convex polygon avoids the visible
            // double-alpha seams of overlapping rect/circle geometry.
            const int steps=12;
            float r=Mathf.Min(w,h)*.5f;
            var points=new Vector2[2*(steps+1)];
            if(w>=h){
                for(int i=0;i<=steps;i++){
                    float a=-Mathf.Pi/2+i*Mathf.Pi/steps;
                    points[i]=new Vector2(w-r,r)+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
                    a=Mathf.Pi/2+i*Mathf.Pi/steps;
                    points[steps+1+i]=new Vector2(r,r)+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
                }
            }else{
                for(int i=0;i<=steps;i++){
                    float a=i*Mathf.Pi/steps;
                    points[i]=new Vector2(r,h-r)+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
                    a=Mathf.Pi+i*Mathf.Pi/steps;
                    points[steps+1+i]=new Vector2(r,r)+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
                }
            }
            DrawColoredPolygon(points,color);
        }
        public override void _Draw(){Capsule(Size.X,Size.Y,trackColor);Capsule(Size.X*value,Size.Y,fillColor);}
    }
}
