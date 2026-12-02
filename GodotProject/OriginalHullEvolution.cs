using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Overstack {
    public partial class ExpeditionGame {
        // Original 5.08 source-parts/023.part evolvedHull(), 272px authoring
        // canvas over the unchanged original actor image. Mesh triangles are
        // emitted in source draw order, including gradient stop boundaries.
        static readonly string[] EvolutionIds={"edge","shell","stride","spark","reflect","focus","damper","outpost","rocket","lance"};
        static int EvolutionTier(int n)=>n>=6?3:n>=3?2:n>=1?1:0;
        static readonly Dictionary<string,(int x,int gun,int armor,int engine,int rocketX,int rocketY)> EvolutionMounts=new(){
            ["scout"]=(50,34,174,235,50,126),["tank"]=(43,25,173,222,43,128),
            ["striker"]=(61,48,176,237,49,136),["vector"]=(48,43,170,239,48,114),["frontier"]=(46,110,170,218,46,128)
        };
        MeshInstance3D hullEvolution;
        string hullEvolutionKey;
        int hullEvolutionShapes;
        void ResetHullEvolution(){hullEvolution=null;hullEvolutionKey=null;hullEvolutionShapes=0;}
        sealed class EvolutionPainter {
            readonly SurfaceTool tool;
            public int shapes;
            public float originX=0,mirror=1;
            const float CanvasScale=19*2.45f/272/ArtPixelsPerUnit;
            static readonly float[] SteelStops={0,.18f,.42f,.57f,.78f,1},DarkStops={0,.25f,.48f,.68f,1};
            static readonly Color[] Steel={new("#273b3d"),new("#81918b"),new("#d0d0b8"),new("#a1aa9d"),new("#5d7170"),new("#34494c")},
                Dark={new("#23383d"),new("#657a7a"),new("#a7b3a5"),new("#52696c"),new("#24363b")};
            public EvolutionPainter(SurfaceTool t){tool=t;}
            Vector3 V(Vector2 p)=>new(-(originX+mirror*p.X-136)*CanvasScale,0,-(p.Y-136)*CanvasScale);
            void Emit(Vector2 p,Color c)=>FXVert(tool,V(p),c);
            static Vector2[] P(float[] v)=>Enumerable.Range(0,v.Length/2).Select(i=>new Vector2(v[2*i],v[2*i+1])).ToArray();
            void Fan(Vector2[] p,Func<Vector2,Color> color){
                for(int i=1;i<p.Length-1;i++){Emit(p[0],color(p[0]));Emit(p[i],color(p[i]));Emit(p[i+1],color(p[i+1]));}
            }
            static Vector2[] Clip(Vector2[] p,float x,bool greater){
                var result=new List<Vector2>();if(p.Length==0)return p;
                var prev=p[^1];bool a=greater?prev.X>=x:prev.X<=x;
                foreach(var cur in p){
                    bool b=greater?cur.X>=x:cur.X<=x;
                    if(a!=b)result.Add(prev.Lerp(cur,(x-prev.X)/(cur.X-prev.X)));
                    if(b)result.Add(cur);prev=cur;a=b;
                }
                return result.ToArray();
            }
            public void Line(float x,float y,float a,float b,string color,float width=1){
                Strip(tool,V(new Vector2(x,y)),V(new Vector2(a,b)),width*CanvasScale,new Color(color),new Color(color));
            }
            void Outline(Vector2[] p,string color,float width){
                if(color==null)return;
                for(int i=0;i<p.Length;i++){var a=p[i];var b=p[(i+1)%p.Length];Line(a.X,a.Y,b.X,b.Y,color,width);}
            }
            public void Poly(string color,string stroke,float width,params float[] pts){
                var p=P(pts);Fan(p,_=>new Color(color));Outline(p,stroke,width);shapes++;
            }
            public void Rect(float x,float y,float w,float h,string color)=>Poly(color,null,0,x,y,x+w,y,x+w,y+h,x,y+h);
            public void Metal(float x,float w,bool steel,params float[] pts){
                var p=P(pts);var stops=steel?SteelStops:DarkStops;var colors=steel?Steel:Dark;
                // Clamp gradient outside its declared bounds, then clip to
                // each stop interval. This avoids flattening interior stops.
                float L=x-w,R=x+w;
                Fan(Clip(p,L,false),_=>colors[0]);
                for(int j=0;j<stops.Length-1;j++){
                    float a=L+(R-L)*stops[j],b=L+(R-L)*stops[j+1];
                    var clipped=Clip(Clip(p,a,true),b,false);
                    int k=j;Fan(clipped,v=>colors[k].Lerp(colors[k+1],Mathf.Clamp((v.X-a)/(b-a),0,1)));
                }
                Fan(Clip(p,R,true),_=>colors[^1]);Outline(p,"#29383a",1.6f);shapes++;
            }
            public void Bolt(float x,float y){Rect(x-1.6f,y-1.6f,3.2f,3.2f,"#283c40");Line(x-1,y-1,x+1,y-1,"#aab8a7",.8f);}
            public void Circle(float x,float y,float r,string color){
                for(int i=0;i<32;i++){
                    float a=i*Mathf.Tau/32,b=(i+1)*Mathf.Tau/32;
                    var c=new Color(color);Emit(new Vector2(x,y),c);Emit(new Vector2(x+Mathf.Cos(a)*r,y+Mathf.Sin(a)*r),c);Emit(new Vector2(x+Mathf.Cos(b)*r,y+Mathf.Sin(b)*r),c);
                }shapes++;
            }
            public void Draw(string hull,int[] t){
                var m=EvolutionMounts[hull];int weapon=t[0],armor=t[1],engine=t[2],capacitor=t[3],reflector=t[4],resonator=t[5],damper=t[6],outpost=t[7];
                foreach(int side in new[]{-1,1}){
                    originX=side<0?m.x:272-m.x;mirror=side<0?1:-1;
                    if(weapon>0){
                        float y=m.gun,w=10+weapon*2;Rect(-w-2,y+4,2*w+4,42,"#101e23aa");
                        Metal(0,w,false,-w,y+7,-w+3,y-5,w-3,y-5,w,y+7,w,y+33,-w,y+33);
                        Metal(0,w+2,true,-w-2,y+3,-w+1,y-3,w-1,y-3,w+2,y+3,w+2,y+10,-w-2,y+10);
                        Rect(-w+4,y-4,2*w-8,4,"#202e32");
                        for(int i=0;i<weapon;i++){float yy=y+15+i*6;Line(-w+2,yy,w-2,yy,"#172a30",2);Line(-w+2,yy+2,w-2,yy+2,"#acb8a5");}
                        Bolt(-w+3,y+30);Bolt(w-3,y+30);
                    }
                    if(armor>0){
                        float y=m.armor,w=hull=="striker"?12:15;Rect(-w-2,y-13,2*w+5,35,"#19282d99");
                        Metal(0,w,true,-w,y-12,w-4,y-16,w+3,y-8,w+3,y+17,w-4,y+24,-w,y+18);
                        Poly("#a9af9d","#4d6260",1,-w+4,y-8,w-5,y-12,w-1,y-6,w-1,y+12,-w+4,y+17);
                        for(int i=0;i<armor;i++){float yy=y-4+i*7;Poly("#586e6b",null,0,-w+5,yy,w-3,yy-3,w-3,yy+1,-w+5,yy+4);}
                        Bolt(-w+3,y-7);Bolt(-w+3,y+17);
                    }
                    if(engine>0){
                        float y=m.engine,w=10+engine*2;
                        Metal(0,w,false,-w,y-9,w,y-9,w+2,y+1,w,y+10,-w,y+10,-w-2,y+1);
                        for(int i=0;i<engine;i++){float yy=y-6+i*5;Line(-w+2,yy,w-2,yy,"#152c32",3);Line(-w+3,yy,w-3,yy,"#8bdac8",1.8f);}
                        Poly("#526a68","#29383a",1.6f,-w+3,y+9,w-3,y+9,w-5,y+13,-w+5,y+13);Line(-w+5,y+11,w-5,y+11,"#a7e8d7",2);
                    }
                }
                originX=0;mirror=1;
                if(capacitor>0){
                    float x=136,y=157,w=17+capacitor*3;Rect(x-w-3,y-10,2*w+6,21,"#14292eaa");
                    Metal(x,w,false,x-w,y-7,x-w+5,y-12,x+w-5,y-12,x+w,y-7,x+w,y+7,x-w,y+7);
                    Poly("#18383e","#29383a",1.6f,x-w+6,y-7,x+w-6,y-7,x+w-6,y+4,x-w+6,y+4);
                    for(int i=0;i<capacitor;i++){float xx=x+(i-(capacitor-1)/2f)*10;Rect(xx-3,y-5,6,8,"#73d3ce");Line(xx-2,y-5,xx-2,y+1,"#ccfff0");}
                    Bolt(x-w+3,y-1);Bolt(x+w-3,y-1);
                }
                if(reflector>0)foreach(int side in new[]{-1,1}){
                    float x=136+side*(hull=="tank"?67:53),y=112;
                    Metal(x,15,true,x-12,y-19,x+10,y-19,x+16,y-8,x+13,y+15,x-11,y+17,x-15,y+6);
                    Poly("#18363c","#29383a",1.6f,x-8,y-13,x+7,y-13,x+10,y+9,x-8,y+11);
                    for(int i=0;i<reflector;i++)Line(x-6,y-8+i*7,x+6,y-8+i*7,"#79dbd0",3);Bolt(x-8,y+14);
                }
                if(resonator>0){
                    float x=136,y=hull=="striker"?94:82,w=13+resonator*2;
                    Metal(x,w,false,x-w,y+12,x-w,y-9,x-7,y-20,x+7,y-20,x+w,y-9,x+w,y+12);
                    Rect(x-7,y-14,14,21,"#1b292e");for(int i=0;i<3;i++)Line(x-5,y-9+i*6,x+5,y-9+i*6,"#a08f61",2);
                }
                if(damper>0){
                    float x=136,y=188,w=19+damper*2;
                    Metal(x,w,true,x-w,y-10,x-w+5,y-15,x+w-5,y-15,x+w,y-10,x+w,y+8,x+w-5,y+12,x-w+5,y+12,x-w,y+8);
                    Rect(x-12,y-8,24,13,"#1c3032");for(int j=0;j<damper;j++)Line(x-9,y-5+j*4,x+9,y-5+j*4,"#a69b6b",2);
                    Bolt(x-w+4,y);Bolt(x+w-4,y);
                }
                if(outpost>0){
                    float x=136,y=218,w=17+outpost*2;
                    Metal(x,w,false,x-w,y-9,x-w+5,y-14,x+w-5,y-14,x+w,y-9,x+w,y+8,x-w,y+8);
                    Rect(x-10,y-9,20,12,"#344c4b");for(int j=0;j<3;j++)Line(x-8,y-7+j*4,x+8,y-7+j*4,"#91baa3",1.6f);
                    Bolt(x-w+4,y);Bolt(x+w-4,y);
                }
                if(t[8]>0)foreach(float x in new[]{(float)m.rocketX,272f-m.rocketX}){
                    float y=m.rocketY,side=x<136?1:-1;
                    Rect(x-12,y-14,24,28,"#18282b");
                    Metal(x+side*12,10,false,x+side*5,y-11,x+side*21,y-8,x+side*21,y+12,x+side*5,y+15);
                    Metal(x,11,true,x-11,y-16,x-8,y-21,x+8,y-21,x+11,y-16,x+11,y+17,x+7,y+21,x-7,y+21,x-11,y+17);
                    Rect(x-8,y-19,16,10,"#23363b");
                    foreach(float z in new[]{-4f,4f}){Rect(x+z-2.8f,y-18,5.6f,6,"#101e23");Line(x+z-2,y-18,x+z+2,y-18,"#c7c9b0");}
                    Line(x-8,y+1,x+8,y+1,"#40565b",1.8f);Line(x-8,y+4,x+8,y+4,"#c3c6b0");Bolt(x-7,y+16);Bolt(x+7,y+16);
                }
                if(t[9]>0){
                    Metal(136,12,false,124,128,128,124,144,124,148,128,148,144,144,148,128,148,124,144);
                    Circle(136,136,8,"#20343b");
                }
            }
        }
        void SyncHullEvolution(){
            if(!GodotObject.IsInstanceValid(ship)||R==null)return;
            var tiers=EvolutionIds.Select((id,i)=>i<8?EvolutionTier(R.Stacks(id)):R.Stacks(id)>0?1:0).ToArray();
            string key=R.hull+":"+string.Join("",tiers);
            if(key!=hullEvolutionKey){
                Remove(hullEvolution);hullEvolution=null;hullEvolutionShapes=0;hullEvolutionKey=key;
                if(tiers.Any(t=>t>0)){
                    hullEvolution=GradientMesh(ship,"OriginalEvolution",t=>{
                        var painter=new EvolutionPainter(t);painter.Draw(R.hull,tiers);hullEvolutionShapes=painter.shapes;
                    },.24f,1);
                }
            }
            if(GodotObject.IsInstanceValid(hullEvolution))SetFXAlpha(hullEvolution,R.invulnerability>0?.78f:1f);
        }
        async Task VerifyHullEvolution(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                if(new[]{0,1,2,3,5,6,7}.Select(EvolutionTier).SequenceEqual(new[]{0,1,1,2,2,3,3})==false)throw new Exception("Evolution tier thresholds");
                foreach(string hull in EvolutionMounts.Keys){
                    R.hull=hull;R.artifacts.Clear();R.invulnerability=0;Rebuild();
                    if(hullEvolution!=null)throw new Exception("Empty evolution");
                    for(int tier=1;tier<=3;tier++){
                        R.artifacts.Clear();
                        foreach(string id in EvolutionIds)R.artifacts.Add(new ArtifactStack{id=id,count=tier==1?1:tier==2?3:6});
                        SyncArt(0);
                        if(hullEvolution==null||hullEvolutionShapes<35||hullEvolution.Mesh.GetSurfaceCount()!=1)throw new Exception("Evolution geometry "+hull+"/"+tier);
                        var old=hullEvolution;SyncArt(0);if(old!=hullEvolution)throw new Exception("Evolution rebuilt unchanged");
                        if(tier==3)await Capture("evolution_"+hull+"_tier3");
                    }
                    R.invulnerability=.2f;SyncArt(0);
                    if(Math.Abs(((StandardMaterial3D)hullEvolution.MaterialOverride).AlbedoColor.A-.78f)>.001f)throw new Exception("Evolution invulnerability");
                    R.artifacts.Clear();SyncArt(0);if(hullEvolution!=null)throw new Exception("Evolution removal");
                }
                GD.Print("G1_R_HULL_EVOLUTION_OK hulls=5 tiers=3 modules=10");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
