using Godot;
using System;
namespace Overstack {
    // Source tile material, drawn once per UI build; no simulation ownership.
    public partial class CargoTileSurface:Control {
        public bool Known,Selected,Trade;
        static GradientTexture2D tileGradient;
        static GradientTexture2D KnownGradient(){
            if(tileGradient==null)tileGradient=new GradientTexture2D{
                Gradient=new Gradient{Colors=new[]{new Color("#314136"),new Color("#1b2821")}},
                Width=64,Height=64,FillFrom=Vector2.Zero,FillTo=new Vector2(.64f,1)};
            return tileGradient;
        }
        public override void _Draw(){
            var inset=new Rect2(1,1,Math.Max(0,Size.X-2),Math.Max(0,Size.Y-2));
            if(Known){
                if(!Selected&&!Trade)DrawTextureRect(KnownGradient(),inset,false);
                return;
            }
            // Source repeating-linear-gradient(135deg) at 6 CSS pixels,
            // scaled to compact design. Parent clips strokes at footprint.
            DrawRect(inset,new Color("#29362e"));
            for(float x=-Size.Y;x<Size.X+Size.Y;x+=18)
                DrawLine(new Vector2(x,0),new Vector2(x+Size.Y,Size.Y),new Color("#26322b"),9);
            var border=new Color("#7a8a7e");
            for(float x=1;x<Size.X-1;x+=8){
                float end=Math.Min(Size.X-1,x+4);
                DrawLine(new Vector2(x,1),new Vector2(end,1),border,1.5f);
                DrawLine(new Vector2(x,Size.Y-1),new Vector2(end,Size.Y-1),border,1.5f);
            }
            for(float y=1;y<Size.Y-1;y+=8){
                float end=Math.Min(Size.Y-1,y+4);
                DrawLine(new Vector2(1,y),new Vector2(1,end),border,1.5f);
                DrawLine(new Vector2(Size.X-1,y),new Vector2(Size.X-1,end),border,1.5f);
            }
        }
    }
}
