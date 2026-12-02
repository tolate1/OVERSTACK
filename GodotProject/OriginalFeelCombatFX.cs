using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        // Original 000.part feelPaint front/back layers. The existing beam,
        // damage number, kill ring and chassis wreck stay separate.
        static float FeelEase(float p)=>1-(1-p)*(1-p)*(1-p);
        static Vector3 FeelDir(float a)=>new(Mathf.Cos(a),0,Mathf.Sin(a));
        static float FeelAngle(Vector3 a,Vector3 b)=>Mathf.Atan2(b.Z-a.Z,b.X-a.X);
        MeshInstance3D FeelStroke(Node3D root,string name,float width,Color color,int layer=7){
            return GradientMesh(root,name,t=>Strip(t,Vector3.Zero,Vector3.Right/ArtPixelsPerUnit,width/ArtPixelsPerUnit,color,color),.34f,layer);
        }
        MeshInstance3D FeelDisc(Node3D root,string name,Color color,int layer=7){
            return GradientMesh(root,name,t=>Disc(t,Vector3.Zero,1/ArtPixelsPerUnit,color,48),.34f,layer);
        }
        static void FeelPoint(MeshInstance3D n,Vector3 p,float h=.34f){n.Position=FloorPoint(p)+Vector3.Up*h;}
        void OriginalFeelImpact(Vector3 target,Vector3 from,bool critical){
            var root=FXRoot(critical?"FeelCritical":"FeelImpact");
            root.Position=FloorPoint(target);root.Rotation=new Vector3(0,-FeelAngle(from,target),0);
            int count=critical?8:4;
            var rays=new MeshInstance3D[count];
            for(int i=0;i<count;i++)rays[i]=FeelStroke(root,"DirectedImpact_"+i,critical?2:1.25f,new Color(critical?"#ffe6a5":"#e9eed6"));
            var flash=FeelDisc(root,"ImpactCore",new Color(critical?"#ffdc90":"#fff4d9"),8);
            AddNativeFX(root,"feel",critical?.24f:.19f,critical?4:2,(p,k)=>{
                float ease=FeelEase(p);
                for(int i=0;i<count;i++){
                    float a=(i/(count-1f)-.5f)*2.1f,rr=3+ease*(critical?20:12)*(1+(i%2)*.35f);
                    var ray=rays[i];
                    FeelPoint(ray,FeelDir(a)*rr/ArtPixelsPerUnit);
                    ray.Rotation=new Vector3(0,-a,0);ray.Scale=new Vector3(5*k,1,1);
                    SetFXAlpha(ray,k*k);
                }
                float r=2.4f+3*k;flash.Scale=new Vector3(r,1,r);SetFXAlpha(flash,k*k);
            });
        }
        void OriginalFeelShot(Vector3 from,Vector3 target,string hull){
            if(FloorPoint(from).DistanceTo(FloorPoint(target))<.001f)return;
            var root=FXRoot("FeelMuzzle");root.Position=FloorPoint(from);root.Rotation=new Vector3(0,-FeelAngle(from,target),0);
            float v=hull=="tank"?23:hull=="striker"?12:16,width=hull=="tank"?5:3;
            var color=new Color(hull=="striker"?"#d7f6f0":"#fff0bc");
            var flash=GradientMesh(root,"MuzzleDiamond",t=>{
                Vector3 A(float x,float z)=>new(x/ArtPixelsPerUnit,0,z/ArtPixelsPerUnit);
                var a=A(0,0);var b=A(v*.5f,-width);var c=A(v,0);var d=A(v*.5f,width);
                FXVert(t,a,color);FXVert(t,b,color);FXVert(t,c,color);
                FXVert(t,a,color);FXVert(t,c,color);FXVert(t,d,color);
            },.34f,7);
            flash.Position=new Vector3(12/ArtPixelsPerUnit,.34f,0);
            AddNativeFX(root,"feel",.105f,1,(p,k)=>{
                flash.Scale=new Vector3(k,1,k);SetFXAlpha(flash,k*k);
            });
        }
        // Exact radial stop colors from feelPaint's break glow. All radius
        // changes use local transforms; no mesh rebuilds during animation.
        MeshInstance3D FeelBreakGlow(Node3D root){
            var center=new Color("ffc378");center.A=.30f;
            var middle=new Color("e87e38");middle.A=.14f;
            var edge=new Color(0,0,0,0);
            return GradientMesh(root,"BreakGlow",t=>{
                for(int i=0;i<64;i++){
                    float a=i*Mathf.Tau/64,b=(i+1)*Mathf.Tau/64;
                    var u=FeelDir(a)/ArtPixelsPerUnit;var v=FeelDir(b)/ArtPixelsPerUnit;
                    FXVert(t,Vector3.Zero,center);FXVert(t,u*.45f,middle);FXVert(t,v*.45f,middle);
                    FXVert(t,u*.45f,middle);FXVert(t,u,edge);FXVert(t,v,edge);
                    FXVert(t,u*.45f,middle);FXVert(t,v,edge);FXVert(t,v*.45f,middle);
                }
            },.018f,-3);
        }
        MeshInstance3D FeelShard(Node3D root,int index){
            var fill=new Color(index%3==0?"#ffe5b5":index%3==1?"#94705d":"#4c5153");
            var stroke=new Color("#252b2a");
            return GradientMesh(root,"BreakShard_"+index,t=>{
                Vector3 A(float x,float z)=>new(x/ArtPixelsPerUnit,0,z/ArtPixelsPerUnit);
                var points=new[]{A(-1,-.5f),A(.7f,-1),A(1,.35f),A(-.4f,.8f)};
                for(int i=1;i<3;i++){FXVert(t,points[0],fill);FXVert(t,points[i],fill);FXVert(t,points[i+1],fill);}
                // Stroke is a separate layer so its width remains fixed below.
            },.34f,7);
        }
        MeshInstance3D FeelShardOutline(Node3D root,int index,float baseSize){
            return GradientMesh(root,"BreakShardOutline_"+index,t=>{
                Vector3 A(float x,float z)=>new(x*baseSize/ArtPixelsPerUnit,0,z*baseSize/ArtPixelsPerUnit);
                var p=new[]{A(-1,-.5f),A(.7f,-1),A(1,.35f),A(-.4f,.8f)};
                for(int i=0;i<4;i++)Strip(t,p[i],p[(i+1)%4],.6f/ArtPixelsPerUnit,new Color("#252b2a"),new Color("#252b2a"));
            },.341f,8);
        }
        void OriginalFeelBreak(Vector3 center,float radius,string kind,float delay=0){
            bool boss=kind=="boss",ram=kind=="ram",dart=kind=="dart";
            int count=boss?14:ram?10:dart?5:6;
            float size=boss?4:ram?3.5f:2.3f,r=radius*ArtPixelsPerUnit;
            var root=FXRoot("FeelBreak_"+kind);root.Position=FloorPoint(center);
            var glow=FeelBreakGlow(root);
            var ring=GradientMesh(root,"BreakRing",t=>Ring(t,r/ArtPixelsPerUnit,2/ArtPixelsPerUnit,new Color("#f2c78c")),.019f,-2);
            var flash=FeelDisc(root,"BreakFlash",new Color("#fff0c8"),9);
            var pieces=new MeshInstance3D[count];var outlines=new MeshInstance3D[count];var trails=new MeshInstance3D[(count+1)/2];
            for(int i=0;i<count;i++){
                pieces[i]=FeelShard(root,i);outlines[i]=FeelShardOutline(root,i,size);
                if(i%2==0)trails[i/2]=FeelStroke(root,"BreakTrail_"+i,1.7f,new Color("#ffd3a0"),6);
            }
            // Source x is a 360px arena coordinate, world +X points left.
            float sourceX=180-center.X*ArtPixelsPerUnit;
            AddNativeFX(root,"feel",boss?.85f:.55f,boss?5:3,(p,k)=>{
                float ease=FeelEase(p),rad=r*(1.1f+ease*2.7f);
                glow.Scale=new Vector3(rad,1,rad);SetFXAlpha(glow,k*k);
                float rs=.5f+ease*2.15f;ring.Scale=new Vector3(rs,1,rs);SetFXAlpha(ring,k*.8f);
                for(int i=0;i<count;i++){
                    float a=i*2.399963f+sourceX*.043f,vel=.7f+(i%4)*.26f,dd=r*(.45f+ease*(2.5f+vel));
                    var at=ArtOffset(Mathf.Cos(a)*dd,Mathf.Sin(a)*dd+p*p*8);
                    float rotation=-(a+p*(i%2==1?5:-4)),shrink=1-.35f*p;
                    var scale=new Vector3(dart?1.7f:1,1,dart?.65f:1);
                    FeelPoint(pieces[i],at);pieces[i].Rotation=new Vector3(0,rotation,0);
                    pieces[i].Scale=new Vector3(size*shrink*scale.X,1,size*shrink*scale.Z);
                    float alpha=Math.Min(1,k*1.7f);SetFXAlpha(pieces[i],alpha);
                    FeelPoint(outlines[i],at,.341f);outlines[i].Rotation=pieces[i].Rotation;
                    outlines[i].Scale=new Vector3(shrink*scale.X,1,shrink*scale.Z);SetFXAlpha(outlines[i],alpha);
                    if(i%2==0){
                        var trail=trails[i/2];FeelPoint(trail,at,.339f);
                        trail.Rotation=new Vector3(0,-a,0);trail.Scale=new Vector3(r*.65f*k,1,1);
                        SetFXAlpha(trail,k*k);
                    }
                }
                flash.Visible=p<.25f;
                if(flash.Visible){float f=r*(.4f+p*2);flash.Scale=new Vector3(f,1,f);SetFXAlpha(flash,(1-p/.25f)*.85f);}
            },delay);
        }
        async Task VerifyFeelCombatFX(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                R.phase="combat";R.x=R.z=0;R.enemies.Clear();Rebuild();
                uint combat=R.combatRng,spawn=R.spawnRng,loot=R.lootRng;int kills=R.kills;float hp=R.hp;
                OriginalFeelImpact(P(0,2),P(0,0),false);
                var impact=nativeFX.Last(f=>f.group=="feel");
                if(impact.root.GetChildren().Count!=5||Math.Abs(impact.life-.19f)>.0001f)throw new Exception("Normal impact shape/lifetime");
                var ray=impact.root.GetNode<MeshInstance3D>("DirectedImpact_0");var old=ray.Position;
                AdvanceNativeFX(.08f);
                if(ray.Position.DistanceTo(old)<.01f||ray.Scale.X>=5)throw new Exception("Directed impact evolution");
                OriginalFeelImpact(P(0,2),P(0,0),true);
                var critical=nativeFX.Last(f=>f.group=="feel");
                if(critical.root.GetChildren().Count!=9||Math.Abs(critical.life-.24f)>.0001f)throw new Exception("Critical impact shape/lifetime");
                AdvanceNativeFX(.04f);await Capture("feel_directed_impact");
                AdvanceNativeFX(.25f);if(nativeFX.Any(f=>f.group=="feel"))throw new Exception("Impact cleanup");
                foreach(string hull in new[]{"scout","tank","striker"}){
                    OriginalFeelShot(P(0,0),P(0,2),hull);
                    var shot=nativeFX.Last(f=>f.group=="feel");var diamond=shot.root.GetNode<MeshInstance3D>("MuzzleDiamond");
                    float len=diamond.GetAabb().Size.X*ArtPixelsPerUnit;
                    if(Math.Abs(len-(hull=="tank"?23:hull=="striker"?12:16))>.001f||Math.Abs(shot.life-.105f)>.0001f)throw new Exception("Muzzle variant "+hull);
                    if(hull=="tank"){AdvanceNativeFX(.02f);await Capture("feel_tank_muzzle");}
                    AdvanceNativeFX(.11f);if(nativeFX.Contains(shot))throw new Exception("Muzzle cleanup");
                }
                foreach(string kind in new[]{"dart","mite","ram","boss"}){
                    OriginalFeelBreak(P(0,2),.28f,kind);
                    var fx=nativeFX.Last(f=>f.group=="feel");int expected=kind=="boss"?14:kind=="ram"?10:kind=="dart"?5:6;
                    int actual=fx.root.GetChildren().OfType<MeshInstance3D>().Count(n=>n.Name.ToString().StartsWith("BreakShard_"));
                    if(actual!=expected||Math.Abs(fx.life-(kind=="boss"?.85f:.55f))>.0001f)throw new Exception("Break variants "+kind);
                    var shard=fx.root.GetNode<MeshInstance3D>("BreakShard_0");var start=shard.Position;
                    AdvanceNativeFX(.18f);if(shard.Position.DistanceTo(start)<.01f)throw new Exception("Break trajectory");
                    if(kind=="boss")await Capture("feel_boss_break");
                    AdvanceNativeFX(fx.life);if(nativeFX.Contains(fx))throw new Exception("Break cleanup");
                }
                if(R.combatRng!=combat||R.spawnRng!=spawn||R.lootRng!=loot||R.kills!=kills||R.hp!=hp)throw new Exception("Feel FX changed simulation");
                for(int i=0;i<55;i++)OriginalFeelImpact(P(0,2),P(0,0),false);
                if(nativeFX.Count(f=>f.group=="feel")!=48)throw new Exception("Feel capacity");
                AdvanceNativeFX(.25f);if(nativeFX.Any(f=>f.group=="feel"))throw new Exception("Feel capacity cleanup");
                GD.Print("G1_R_FEEL_COMBAT_FX_OK impact=4/8 muzzle=3 break=5/6/10/14 cap=48");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
