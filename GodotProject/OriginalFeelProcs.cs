using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        // Unit-length and unit-width stroke meshes, transformed without
        // replacing geometry. Coordinates passed here are native world units.
        static void SetFeelSegment(MeshInstance3D node,Vector3 a,Vector3 b,float widthScale,float alpha,float h=.34f){
            var delta=b-a;float len=delta.Length();
            node.Visible=len>.000001f&&alpha>0;
            if(!node.Visible)return;
            FeelPoint(node,a,h);node.Rotation=new Vector3(0,-Mathf.Atan2(delta.Z,delta.X),0);
            node.Scale=new Vector3(len*ArtPixelsPerUnit,1,widthScale);SetFXAlpha(node,alpha);
        }
        static Vector3 FP(float x,float y)=>new(x/ArtPixelsPerUnit,0,y/ArtPixelsPerUnit);
        MeshInstance3D FeelArc(Node3D root,string name,float radius,float width,float start,float sweep,Color color,int layer=7){
            return GradientMesh(root,name,t=>StatusArc(t,radius,width,start,sweep,color),.34f,layer);
        }
        MeshInstance3D FrostDiamond(Node3D root,int index){
            return GradientMesh(root,"FrostDiamond_"+index,t=>{
                var c=new Color("#b2e8fa");var stroke=new Color("#effbff");
                var p=new[]{ArtOffset(0,-6),ArtOffset(-2.8f,0),ArtOffset(0,3),ArtOffset(2.8f,0)};
                for(int i=1;i<3;i++){FXVert(t,p[0],c);FXVert(t,p[i],c);FXVert(t,p[i+1],c);}
                for(int i=0;i<4;i++)Strip(t,p[i],p[(i+1)%4],.6f/ArtPixelsPerUnit,stroke,stroke);
            },.34f,7);
        }
        void OriginalFeelProc(Vector3 point,float radius,string kind,Vector3 from){
            float life=kind switch{"frost"=>.48f,"needle"=>.16f,"spark"=>.24f,"storm"=>.32f,"bounce"=>.22f,"orbit"=>.25f,"pulse"=>.28f,"blast"=>.32f,_=>0};
            if(life<=0||radius<=0)return;
            float r=radius*ArtPixelsPerUnit;
            float screenAngle=FeelAngle(from,point)+Mathf.Pi;
            var root=FXRoot("FeelProc_"+kind);root.Position=FloorPoint(point);
            if(kind=="frost"){
                var parts=Enumerable.Range(0,6).Select(i=>FrostDiamond(root,i)).ToArray();
                AddNativeFX(root,"feel",life,2,(p,k)=>{
                    float rr=r+2+FeelEase(p)*9;
                    for(int i=0;i<6;i++){
                        float a=i*Mathf.Tau/6;var n=parts[i];FeelPoint(n,ArtOffset(Mathf.Cos(a)*rr,Mathf.Sin(a)*rr));
                        n.Rotation=new Vector3(0,-(a+Mathf.Pi/2),0);n.Scale=new Vector3(k,1,k);SetFXAlpha(n,k*.88f);
                    }
                });return;
            }
            if(kind=="orbit"){
                var arcs=Enumerable.Range(0,2).Select(i=>FeelArc(root,"OrbitArc_"+i,r,1.7f,0,1.3f,new Color("#b8d5ff"))).ToArray();
                AddNativeFX(root,"feel",life,2,(p,k)=>{
                    float scale=(r+FeelEase(p)*7)/r;
                    for(int i=0;i<2;i++){arcs[i].Rotation=new Vector3(0,-(screenAngle+i*Mathf.Pi+p*2),0);arcs[i].Scale=new Vector3(scale,1,scale);SetFXAlpha(arcs[i],k);}
                });return;
            }
            int count=kind=="needle"?3:kind=="spark"?6:kind=="storm"?10:4;
            string hex=kind switch{"needle"=>"#f8e6ab","spark"=>"#a8f4e9","storm"=>"#d9cbff","bounce"=>"#e5baf5","pulse"=>"#cce9aa",_=>"#ffc18b"};
            var strokes=Enumerable.Range(0,count).Select(i=>FeelStroke(root,"ProcStroke_"+i,1,new Color(hex))).ToArray();
            AddNativeFX(root,"feel",life,2,(p,k)=>{
                float ease=FeelEase(p);
                if(kind=="needle"){
                    root.Rotation=new Vector3(0,-(screenAngle-Mathf.Pi),0);
                    for(int i=0;i<3;i++)SetFeelSegment(strokes[i],FP(-8+ease*22,(i-1)*3),FP(2+ease*22,(i-1)*3),i==1?2:1,k);
                }else if(kind=="spark"||kind=="storm"){
                    float sx=180-point.X*ArtPixelsPerUnit,rr=r*.3f+ease*r;
                    for(int i=0;i<count/2;i++){
                        float a=i*Mathf.Tau/(count/2)+sx*.05f,px=Mathf.Cos(a)*rr,py=Mathf.Sin(a)*rr;
                        var mid=ArtOffset(px*.52f+Mathf.Sin(a)*4,py*.52f-Mathf.Cos(a)*4);
                        SetFeelSegment(strokes[i*2],Vector3.Zero,mid,1.3f,k*.9f);
                        SetFeelSegment(strokes[i*2+1],mid,ArtOffset(px,py),1.3f,k*.9f);
                    }
                }else if(kind=="bounce"){
                    root.Rotation=new Vector3(0,-(screenAngle-Mathf.Pi+p*1.5f),0);
                    float d=r+ease*12;
                    for(int i=0;i<2;i++){
                        float j=i==0?-1:1;
                        SetFeelSegment(strokes[i*2],FP(-d,j*d*.3f),FP(0,j*d*.7f),1.8f,k);
                        SetFeelSegment(strokes[i*2+1],FP(0,j*d*.7f),FP(d,j*d*.3f),1.8f,k);
                    }
                }else{
                    float rr=r*.5f+ease*12;
                    for(int i=0;i<4;i++){
                        float a=screenAngle+i*Mathf.Pi/2;
                        SetFeelSegment(strokes[i],ArtOffset(Mathf.Cos(a)*rr,Mathf.Sin(a)*rr),ArtOffset(Mathf.Cos(a)*(rr+6),Mathf.Sin(a)*(rr+6)),2,k*k);
                    }
                }
            });
        }
        void OriginalFeelWave(Vector3 point,float radius,bool blast,float delay){
            if(radius<=0)return;
            var root=FXRoot(blast?"FeelBlastWave":"FeelPulseWave");root.Position=FloorPoint(point);
            var color=new Color(blast?"#ffc18b":"#cce9aa");float r=radius*ArtPixelsPerUnit;
            var outer=FeelArc(root,"OuterWave",r,2.5f,0,Mathf.Tau,color,-1);
            var inner=FeelArc(root,"InnerWave",r,1,0,Mathf.Tau,color,-1);
            var rays=blast?Enumerable.Range(0,8).Select(i=>FeelStroke(root,"WaveRay_"+i,1.6f,color,-1)).ToArray():Array.Empty<MeshInstance3D>();
            AddNativeFX(root,blast?"feel":"pulse-wave",blast?.45f:.38f,3,(p,k)=>{
                float ease=FeelEase(p),rr=Math.Max(1,r*ease),rs=rr/r;
                outer.Position=new Vector3(0,.19f,0);inner.Position=outer.Position;
                outer.Scale=new Vector3(rs,1,rs);inner.Scale=new Vector3(Math.Max(1,r*ease*.77f)/r,1,Math.Max(1,r*ease*.77f)/r);
                SetFXAlpha(outer,k*.65f);SetFXAlpha(inner,k*.24f);
                for(int i=0;i<rays.Length;i++){
                    float a=i*Mathf.Tau/8;
                    SetFeelSegment(rays[i],ArtOffset(Mathf.Cos(a)*rr,Mathf.Sin(a)*rr),ArtOffset(Mathf.Cos(a)*(rr-8*k),Mathf.Sin(a)*(rr-8*k)),1,k*.24f,.19f);
                }
            },delay);
        }
        void OriginalFeelRepair(Vector3 point){
            var root=FXRoot("FeelRepair");root.Position=FloorPoint(point);
            var lines=Enumerable.Range(0,4).Select(i=>FeelStroke(root,"RepairPlus_"+i,1.8f,new Color("#a8e8b3"))).ToArray();
            AddNativeFX(root,"feel",.42f,2,(p,k)=>{
                float y=-8-FeelEase(p)*17;
                for(int i=0;i<2;i++){
                    float x=i==0?-13:13;
                    SetFeelSegment(lines[i*2],ArtOffset(x-3,y),ArtOffset(x+3,y),1,k*.9f);
                    SetFeelSegment(lines[i*2+1],ArtOffset(x,y-3),ArtOffset(x,y+3),1,k*.9f);
                }
            });
        }
        void OriginalFeelDashReady(Vector3 point){
            var root=FXRoot("FeelDashReady");root.Position=FloorPoint(point);
            var arcs=Enumerable.Range(0,2).Select(i=>FeelArc(root,"ReadyArc_"+i,21,1.5f,i*Mathf.Pi-.32f,.64f,new Color("#d5f3d9"))).ToArray();
            AddNativeFX(root,"feel",.36f,2,(p,k)=>{
                float q=(21+FeelEase(p)*5)/21;foreach(var n in arcs){n.Scale=new Vector3(q,1,q);SetFXAlpha(n,k*.8f);}
            });
        }
        async Task VerifyFeelProcAndCascade(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                R.phase="combat";R.x=R.z=0;R.enemies.Clear();R.artifacts.Clear();Rebuild();
                uint combat=R.combatRng,spawn=R.spawnRng,loot=R.lootRng;
                foreach(var kind in new[]{"frost","needle","spark","storm","bounce","orbit","pulse","blast"}){
                    OriginalFeelProc(P(0,1),.28f,kind,P(0,0));
                    var fx=nativeFX.Last();int expected=kind=="frost"?6:kind=="needle"?3:kind=="spark"?6:kind=="storm"?10:kind=="orbit"?2:4;
                    if(fx.root.GetChildren().Count!=expected)throw new Exception("Proc shape "+kind);
                    AdvanceNativeFX(fx.life*.4f);
                    if(kind=="frost"||kind=="storm")await Capture("feel_proc_"+kind);
                    AdvanceNativeFX(fx.life);
                    if(nativeFX.Contains(fx))throw new Exception("Proc expiry "+kind);
                }
                OriginalFeelWave(P(0,1),1.56f,true,.11f);
                var delayed=nativeFX.Last();if(delayed.root.Visible||Math.Abs(delayed.age+.11f)>.001f)throw new Exception("Cascade delay start");
                AdvanceNativeFX(.05f);if(delayed.root.Visible)throw new Exception("Cascade delay early");
                AdvanceNativeFX(.07f);if(!delayed.root.Visible||delayed.age<=0)throw new Exception("Cascade delay release");
                AdvanceNativeFX(.16f);await Capture("feel_cascade_wave");
                AdvanceNativeFX(.5f);
                OriginalFeelRepair(P(0,0));OriginalFeelDashReady(P(0,0));
                if(nativeFX.Count(f=>f.group=="feel")!=2)throw new Exception("Repair and ready overlays");
                AdvanceNativeFX(.2f);await Capture("feel_repair_dash_ready");AdvanceNativeFX(.5f);
                if(R.combatRng!=combat||R.spawnRng!=spawn||R.lootRng!=loot)throw new Exception("Proc RNG invariant");
                // Exercise actual hit routing, not only direct art entrypoints.
                CombatRules.Grant(R,"blast");CombatRules.Grant(R,"surge");
                var a=CombatRules.Spawn(R,"mite",0,1);var b=CombatRules.Spawn(R,"mite",.5f,1);
                a.hp=b.hp=1;SyncArt(0);
                int beforeKills=R.kills;R.damageEvents=0;
                var events=new System.Collections.Generic.List<(string kind,float delay)>();
                CombatRules.Hit(R,a,100,"shot",(x,z,tx,tz,kind)=>{events.Add((kind,tz));FX(x,z,tx,tz,kind);});
                if(a.hp>0||b.hp>0||R.kills!=beforeKills+2)throw new Exception("Cascade damage immediate");
                bool delayedEvent(string kind)=>events.Any(e=>e.kind==kind&&Math.Abs(e.delay-.055f)<.0001f);
                bool delayedVisual(string kind)=>nativeFX.Any(f=>f.kind==kind&&Math.Abs(f.age+.055f)<.0001f&&!f.root.Visible);
                if(!delayedEvent("feel-break")||!delayedEvent("feel-blast-wave")||
                   !delayedVisual("FeelBlastWave")||!delayedVisual("FeelBreak_mite"))
                    throw new Exception("Cascade routing delay: "+string.Join(",",events.Select(e=>e.kind+":"+e.delay))+" / "+string.Join(",",nativeFX.Select(f=>f.kind+":"+f.age)));
                GD.Print("G1_R_FEEL_PROC_CASCADE_OK variants=8 chain_delay=.055 damage_immediate=true");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
