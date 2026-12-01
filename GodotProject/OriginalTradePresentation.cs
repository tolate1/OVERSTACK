using Godot;
using System;
using System.Linq;

namespace Overstack {
    public partial class ExpeditionGame {
        // Source cargoProjection495/cargoPose505/drawCargo495, assembled 5.08.
        // Coordinates use the original 50 px/world-unit convention.
        struct TradePose {
            public int index;
            public float fraction,travel,seat,gap;
            public bool complete;
            public string phase;
        }
        static float TradeSmooth(float p){p=Mathf.Clamp(p,0,1);return p*p*(3-2*p);}
        static TradePose HandlingPose(float held,float required,int count){
            float progress=Mathf.Clamp(held/Math.Max(.001f,required),0,1);
            if(progress>=1)return new TradePose{index=count,complete=true,phase="ready",fraction=1,travel=1,seat=1,gap=21};
            int i=Math.Min(count-1,Mathf.FloorToInt(progress*count));float f=progress*count-i;
            float seat=f>=.83f?TradeSmooth((f-.83f)/.17f):0;
            return new TradePose{index=i,fraction=f,phase=f<.30f?"scan":f<.83f?"carry":"seat",
                travel=TradeSmooth((f-.30f)/.53f),seat=seat,
                gap=f<.30f?20-3*TradeSmooth(f/.30f):17+4*seat};
        }
        Node3D tradeScene,jawLeft,jawRight;
        MeshInstance3D cargoPlane,cargoShadow,scanLine,socketFill,transferArc,relayLink,relayProgress;
        Node3D relayScene;
        int progressKey=-1,relayKey=-1,relayPercent=-1;
        string cargoPoseId="";
        static readonly Color RailMetal=new("#293a34"),RailEdge=new("#82948a"),RailCross=new("#52665c");
        static void TradeRect(SurfaceTool t,float x,float z,float w,float h,Color c){
            Vector3 a=new(x-w/2,0,z-h/2),b=new(x+w/2,0,z-h/2),d=new(x-w/2,0,z+h/2),e=new(x+w/2,0,z+h/2);
            FXVert(t,a,c);FXVert(t,b,c);FXVert(t,e,c);FXVert(t,a,c);FXVert(t,e,c);FXVert(t,d,c);
        }
        void ResetTradePresentation(){
            tradeScene=jawLeft=jawRight=relayScene=null;
            cargoPlane=cargoShadow=scanLine=socketFill=transferArc=relayLink=relayProgress=null;
            progressKey=relayKey=relayPercent=-1;cargoPoseId="";
        }
        Vector3 RailStart()=>DockPos()+P(0,.36f);
        Vector3 RailEnd()=>TraderPos()+P(0,-.78f);
        void BuildTransferArt(){
            tradeScene=new Node3D{Name="OriginalTransferTrack"};world.AddChild(tradeScene);
            var a=RailStart();var b=RailEnd();float length=Math.Abs(a.Z-b.Z),mid=(a.Z+b.Z)*.5f,x=a.X;
            GradientMesh(tradeScene,"PhysicalTrack",t=>{
                TradeRect(t,x,mid,.76f,length,new Color("#0a1512a8"));
                foreach(int side in new[]{-1,1}){
                    TradeRect(t,x+side*.32f,mid,.12f,length,RailMetal);
                    TradeRect(t,x+side*.32f,mid,.02f,length,RailEdge);
                }
                for(int i=1;i<5;i++)TradeRect(t,x,a.Z+(b.Z-a.Z)*i/5f,.72f,.04f,RailCross);
                TradeRect(t,b.X,b.Z,.84f,.20f,new Color("#192820"));
                TradeRect(t,b.X,b.Z,.76f,.16f,new Color("#c2b38b"));
                TradeRect(t,b.X,b.Z,.72f,.12f,new Color("#192820"));
                TradeRect(t,b.X,b.Z-.02f,.64f,.04f,new Color("#52635a"));
                foreach(int side in new[]{-1,1})TradeRect(t,a.X+side*.32f,a.Z,.08f,.08f,new Color("#c6a779"));
            },.035f,-4);
            socketFill=GradientMesh(tradeScene,"CommittedLoadingProgress",t=>TradeRect(t,0,0,.64f,.04f,new Color("#bad0a8")),.045f,-3);
            jawLeft=BuildJaw("LeftGrip");jawRight=BuildJaw("RightGrip");
            scanLine=GradientMesh(tradeScene,"ScanningLine",t=>TradeRect(t,0,0,.76f,.02f,new Color("#d4e4b7c9")),.22f,2);
            cargoShadow=OriginalPlane(tradeScene,"CargoContactShadow","merchant_shadow",1,1,new Vector2(.5f,.5f),.10f,-1);
            GradientMesh(tradeScene,"DeliveryZoneDashed",t=>{
                var dock=DockPos();const float r=1.12f;
                float circumference=Mathf.Tau*r,period=.22f;
                for(float s=0;s<circumference;s+=period){
                    float start=s/r,end=Math.Min(s+.10f,circumference)/r;
                    Vector3 A(float theta)=>dock+P(Mathf.Cos(theta)*r,Mathf.Sin(theta)*r);
                    Strip(t,A(start),A(end),.028f,new Color("#a3b7ad"),new Color("#a3b7ad"));
                }
                for(int i=0;i<4;i++){float angle=i*Mathf.Tau/4;
                    var p=dock+P(Mathf.Cos(angle)*r,Mathf.Sin(angle)*r);
                    TradeRect(t,p.X,p.Z,.24f,.20f,new Color("#a6b7a4"));
                    TradeRect(t,p.X,p.Z,.20f,.16f,new Color("#1b2c29"));
                    TradeRect(t,p.X,p.Z,.12f,.08f,new Color("#cbe5ad"));
                }
            },.065f,-3);
            transferArc=Overlay(tradeScene,new Color("#d7c69b"));transferArc.Position=Vector3.Up*.075f;
            progressKey=-1;
        }
        Node3D BuildJaw(string name){
            var n=new Node3D{Name=name};tradeScene.AddChild(n);
            GradientMesh(n,"Grip",t=>{
                TradeRect(t,0,0,.12f,.36f,new Color("#a0ada2"));
                TradeRect(t,0,0,.09f,.32f,new Color("#283631"));
                TradeRect(t,0,0,.04f,.12f,new Color("#c5d3b5"));
            },.20f,1);
            return n;
        }
        // Native UV crop at the loading lip. Fully occluded items disappear
        // without popping into the next slot; original sprite remains intact.
        static void ClipTradePlane(MeshInstance3D n,Vector3 center,float width,float height,float cutZ,float elevation){
            float top=center.Z+height*.5f,bottom=center.Z-height*.5f,visibleTop=Math.Min(top,cutZ);
            if(visibleTop<=bottom+.0001f){n.Visible=false;return;}
            n.Visible=true;float visibleHeight=visibleTop-bottom;
            n.Position=new Vector3(center.X,elevation,(visibleTop+bottom)*.5f);
            n.Scale=new Vector3(width,1,visibleHeight);
            var mat=(StandardMaterial3D)n.MaterialOverride;
            mat.Uv1Scale=new Vector3(1,visibleHeight/height,1);
            mat.Uv1Offset=new Vector3(0,(top-visibleTop)/height,0);
        }
        static ArrayMesh TradeArcMesh(Vector3 center,float radius,float progress,float width){
            var t=new SurfaceTool();t.Begin(Mesh.PrimitiveType.Triangles);
            // Emit a tiny degenerate strip at zero progress; caller hides it.
            int steps=Math.Max(1,Mathf.CeilToInt(progress*64));
            for(int i=0;i<steps;i++){
                float a=Mathf.Pi/2-Mathf.Tau*progress*i/steps,b=Mathf.Pi/2-Mathf.Tau*progress*(i+1)/steps;
                Vector3 A(float angle,float r)=>center+P(-Mathf.Cos(angle)*r,Mathf.Sin(angle)*r);
                var p=A(a,radius-width/2);var q=A(a,radius+width/2);var s=A(b,radius+width/2);var u=A(b,radius-width/2);
                t.AddVertex(p);t.AddVertex(q);t.AddVertex(s);t.AddVertex(p);t.AddVertex(s);t.AddVertex(u);
            }
            return t.Commit();
        }
        void SyncTradeRelay(){
            var t=R.trade;
            if(!t.Blocked){if(GodotObject.IsInstanceValid(relayScene))relayScene.Visible=false;return;}
            var point=RelayPos(t.relayDone);
            if(!GodotObject.IsInstanceValid(relayScene)||relayKey!=t.relayDone){
                Remove(relayScene);relayScene=new Node3D{Name="OriginalTradeRelay"};world.AddChild(relayScene);relayKey=t.relayDone;relayPercent=-1;
                GradientMesh(relayScene,"RelayHardware",mesh=>{
                    TradeRect(mesh,point.X,point.Z,.52f,.68f,new Color("#b4c9ac"));
                    TradeRect(mesh,point.X,point.Z,.48f,.64f,new Color("#192721"));
                    TradeRect(mesh,point.X,point.Z+.17f,.24f,.10f,new Color("#c9a56d"));
                    var d=point-DockPos();float len=d.Length();
                    if(len>.001f)for(float p=0;p<len;p+=.22f){
                        var a=DockPos()+d*(p/len);var b=DockPos()+d*(Math.Min(p+.10f,len)/len);
                        Strip(mesh,a,b,.024f,new Color("#e2b47799"),new Color("#e2b47799"));
                    }
                    RingAt(mesh,point,.70f,.02f,new Color("#e5c494"));
                },.15f,-1);
                relayProgress=Overlay(relayScene,new Color("#c0dfb0"));relayProgress.Position=Vector3.Up*.16f;
            }
            relayScene.Visible=true;int pct=Mathf.FloorToInt(t.relayHeld/1.2f*100);
            if(pct!=relayPercent){relayPercent=pct;relayProgress.Visible=pct>0;relayProgress.Mesh=TradeArcMesh(point,.7f,pct/100f,.06f);}
        }
        static void RingAt(SurfaceTool mesh,Vector3 center,float r,float width,Color c){
            for(int i=0;i<64;i++){
                float a=i*Mathf.Tau/64,b=(i+1)*Mathf.Tau/64;
                Strip(mesh,center+P(Mathf.Cos(a)*r,Mathf.Sin(a)*r),center+P(Mathf.Cos(b)*r,Mathf.Sin(b)*r),width,c,c);
            }
        }
        void SyncOriginalTrade(){
            if(!Pending){
                if(GodotObject.IsInstanceValid(tradeScene))tradeScene.Visible=false;
                if(GodotObject.IsInstanceValid(relayScene))relayScene.Visible=false;
                return;
            }
            if(!GodotObject.IsInstanceValid(tradeScene))BuildTransferArt();
            tradeScene.Visible=true;var t=R.trade;var pose=HandlingPose(t.held,t.required,t.lines.Count);
            var a=RailStart();var b=RailEnd();
            // The transport grows to the original 96 px loading projection.
            if(GodotObject.IsInstanceValid(merchant))merchant.Scale=new Vector3(96f/85,1,96f/85);
            float progress=t.held/t.required;int pct=Mathf.FloorToInt(progress*100);
            if(pct!=progressKey){progressKey=pct;transferArc.Visible=pct>0;transferArc.Mesh=TradeArcMesh(DockPos(),1.12f,pct/100f,.06f);}
            float committed=pose.index/(float)t.lines.Count;
            socketFill.Visible=committed>0;socketFill.Scale=new Vector3(Math.Max(.001f,committed),1,1);socketFill.Position=new Vector3(b.X+.32f*(1-committed),.045f,b.Z-.02f);
            jawLeft.Visible=jawRight.Visible=!pose.complete;scanLine.Visible=!pose.complete&&pose.phase=="scan"&&!t.Blocked&&Near(DockPos(),1.12f);
            if(!pose.complete){
                var item=t.lines[pose.index];var pos=a.Lerp(b,pose.travel);float gap=pose.gap/ArtPixelsPerUnit;
                jawLeft.Position=pos+P(gap,0);jawRight.Position=pos-P(gap,0);
                scanLine.Position=pos+P(0,(13-26*pose.fraction/.30f)/ArtPixelsPerUnit,.22f);
                if(cargoPoseId!=item.id||!GodotObject.IsInstanceValid(cargoPlane)){
                    Remove(cargoPlane);cargoPoseId=item.id;
                    cargoPlane=OriginalPlane(tradeScene,"SelectedCargo","world_item_"+item.kind,1,1,new Vector2(.5f,.5f),.14f,0);
                }
                var sprite=OriginalTexture("world_item_"+item.kind);
                var held=R.cargo.items.FirstOrDefault(p=>p.id==item.id);
                int cells=held==null?1:held.w*held.h;
                float size=Math.Min(38,25+Mathf.Sqrt(cells)*5)/ArtPixelsPerUnit;
                float scale=size/Math.Max(sprite.GetWidth(),sprite.GetHeight());
                Vector3 cargoPos=pos+P(0,24*pose.seat/ArtPixelsPerUnit);
                ClipTradePlane(cargoPlane,cargoPos,sprite.GetWidth()*scale,sprite.GetHeight()*scale,b.Z+.08f,.14f);
                ClipTradePlane(cargoShadow,cargoPos+P(0,-.14f),.72f,.16f,b.Z+.08f,.10f);
            }else{
                if(GodotObject.IsInstanceValid(cargoPlane))cargoPlane.Visible=false;
                cargoShadow.Visible=false;
            }
            SyncTradeRelay();
        }
        void VerifyTradePose(){
            var start=HandlingPose(0,4,1);var carry=HandlingPose(2,4,1);var seat=HandlingPose(3.8f,4,1);var done=HandlingPose(4,4,1);
            if(start.phase!="scan"||start.gap!=20||carry.phase!="carry"||carry.travel<=0||carry.travel>=1||seat.phase!="seat"||seat.seat<=0||!done.complete||done.index!=1)
                throw new InvalidOperationException("Original transfer pose");
        }
    }
}
