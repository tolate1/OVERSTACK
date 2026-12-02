using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        // Source 023.part actor() and artifactModule441() use fillRect
        // in 272px chassis coordinates. Rectangles stay attached to the
        // native hull; clocks and combat state are read, never modified.
        readonly Dictionary<string,MeshInstance3D> hullIndicators=new();
        static readonly float HullIndicatorScale=19*2.45f/(272*ArtPixelsPerUnit);
        static readonly PlaneMesh IndicatorQuad=new PlaneMesh{Size=Vector2.One};
        void BuildHullIndicators(Node3D craft,string hull){
            hullIndicators.Clear();
            void Add(string id,int layer=3){
                var mat=new StandardMaterial3D{
                    AlbedoColor=Colors.White,ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                    Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
                    CullMode=BaseMaterial3D.CullModeEnum.Disabled,
                    DepthDrawMode=BaseMaterial3D.DepthDrawModeEnum.Disabled,RenderPriority=layer
                };
                var node=new MeshInstance3D{Name="SourceIndicator_"+id,Mesh=IndicatorQuad,MaterialOverride=mat,
                    CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,Visible=false};
                craft.AddChild(node);hullIndicators.Add(id,node);
            }
            if(hull=="frontier"){Add("frontier_rail");Add("frontier_tip");}
            if(hull=="vector"){
                for(int side=0;side<2;side++){
                    Add("vector_base"+side,2);
                    for(int i=0;i<3;i++)Add("vector_"+side+"_"+i);
                }
                Add("vector_bar_base",2);Add("vector_bar");
            }
            Add("reflect_0");Add("reflect_1");
            for(int i=0;i<3;i++)Add("focus_"+i);
            Add("rocket_0");Add("rocket_1");Add("outpost");Add("damper_0");Add("damper_1");
            for(int i=0;i<2;i++){Add("inverter_edge"+i,4);Add("inverter_base"+i,5);Add("inverter_led"+i,6);}
        }
        void HullIndicator(string id,bool show,float x,float y,float w,float h,string color){
            if(!hullIndicators.TryGetValue(id,out var node))return;
            node.Visible=show&&w>0&&h>0;
            if(!node.Visible)return;
            float k=HullIndicatorScale;
            node.Position=new Vector3(-(x+w/2-136)*k,.245f,-(y+h/2-136)*k);
            node.Scale=new Vector3(w*k,1,h*k);
            var col=new Color(color);col.A=R.invulnerability>0?.78f:1;
            ((StandardMaterial3D)node.MaterialOverride).AlbedoColor=col;
        }
        static bool FrontierIndicatorReady(Expedition r){
            if(r.phase!="combat"||r.hull!="frontier")return false;
            var target=CombatRules.Targets(r,r.x,r.z,3.44f,1).FirstOrDefault();
            return target!=null&&CombatRules.Distance(r.x,r.z,target.x,target.z)>=2.4f;
        }
        void SyncHullIndicators(){
            if(!GodotObject.IsInstanceValid(originalHull)||R==null)return;
            string hull=R.hull;
            if(hull=="frontier"){
                bool active=R.phase=="combat",ready=FrontierIndicatorReady(R);
                HullIndicator("frontier_rail",active,132,29,8,47,ready?"#c6fff0":"#577278");
                HullIndicator("frontier_tip",active,130,14,12,6,ready?"#e4fff5":"#829c9c");
            }
            if(hull=="vector"){
                float q=Mathf.Clamp(1-R.dashClock/CombatRules.DashCooldown(R),0,1);
                for(int side=0;side<2;side++){
                    int x=side==0?36:212;
                    HullIndicator("vector_base"+side,true,x-2,191,28,12,"#192e32");
                    for(int i=0;i<3;i++)HullIndicator("vector_"+side+"_"+i,true,x+i*9,193,7,8,q>=(i+1)/3f?"#c9ffdf":"#46595c");
                }
                HullIndicator("vector_bar_base",true,121,209,30,7,"#203439");
                HullIndicator("vector_bar",true,123,211,26*q,3,R.dashClock<=0?"#d9ffe7":"#70aaa5");
            }
            bool modulePhase=R.phase=="combat"||R.phase=="exit";
            bool reflect=modulePhase&&R.Stacks("reflect")>0;
            for(int i=0;i<2;i++){
                int x=136+(i==0?-1:1)*(hull=="tank"?67:53);
                HullIndicator("reflect_"+i,reflect,x-5,98,10,3,R.reflectClock<=0?"#c5fff0":"#526967");
            }
            int focusY=hull=="striker"?94:82;
            for(int i=0;i<3;i++)HullIndicator("focus_"+i,modulePhase&&R.Stacks("focus")>0,131,focusY-10+i*6,10,3,i<R.focusHits?"#ffe3a2":"#685f47");
            var rocket=hull switch{"tank"=>(43,128),"striker"=>(49,136),"vector"=>(48,114),"frontier"=>(46,128),_=>(50,126)};
            for(int i=0;i<2;i++)HullIndicator("rocket_"+i,R.Stacks("rocket")>0,(i==0?rocket.Item1:272-rocket.Item1)-5,rocket.Item2+9,10,3,R.rocketClock<=0?"#ffe1a0":"#766b50");
            HullIndicator("outpost",R.Stacks("outpost")>0,130,210,12,4,R.outpostClock<=0?"#c2ffcd":"#52665e");
            bool damper=R.Stacks("damper")>0&&R.damperArmed;
            HullIndicator("damper_0",damper,127,183,18,4,"#e5ebbb");
            HullIndicator("damper_1",damper,127,189,18,3,"#a9bd8f");
            // 024.part inverter overlay is drawn AFTER the hull opacity scope.
            bool inverter=R.Stacks("inverter")>0,readyInverter=R.inverterClock<=0,low=R.hp<=CombatRules.MaxHp(R)*.4f;
            for(int i=0;i<2;i++){
                float x=(i==0?-7:7);
                InverterIndicator("inverter_edge"+i,inverter,x-2.35f,6.65f,4.7f,7.7f,"#859296");
                InverterIndicator("inverter_base"+i,inverter,x-1.65f,7.35f,3.3f,6.3f,"#19282e");
                InverterIndicator("inverter_led"+i,inverter,x-1,8,2,4,readyInverter?(low?"#e7b5ee":"#a08caf"):"#514b59");
            }
        }
        void InverterIndicator(string id,bool show,float x,float y,float w,float h,string color){
            var n=hullIndicators[id];n.Visible=show;if(!show)return;
            n.Position=ArtOffset(x+w/2,y+h/2,.27f);n.Scale=new Vector3(w/ArtPixelsPerUnit,1,h/ArtPixelsPerUnit);
            ((StandardMaterial3D)n.MaterialOverride).AlbedoColor=new Color(color);
        }
        void VerifyIndicator(string id,bool visible,string color=null){
            var n=hullIndicators[id];
            if(n.Visible!=visible)throw new Exception("Hull indicator visibility "+id);
            if(color!=null){
                var actual=((StandardMaterial3D)n.MaterialOverride).AlbedoColor;var expected=new Color(color);
                if(Math.Abs(actual.R-expected.R)>.001f||Math.Abs(actual.G-expected.G)>.001f||Math.Abs(actual.B-expected.B)>.001f)throw new Exception("Hull indicator color "+id);
            }
        }
        async Task VerifyHullIndicators(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                R.phase="combat";R.enemies.Clear();R.invulnerability=0;
                foreach(string hull in EvolutionHulls){
                    R.hull=hull;R.artifacts.Clear();Rebuild();SyncArt(0);
                    VerifyIndicator("reflect_0",false);VerifyIndicator("focus_0",false);VerifyIndicator("rocket_0",false);VerifyIndicator("outpost",false);VerifyIndicator("damper_0",false);
                    foreach(string id in new[]{"reflect","focus","rocket","outpost","damper"})R.artifacts.Add(new ArtifactStack{id=id,count=1});
                    R.reflectClock=0;R.focusHits=2;R.rocketClock=0;R.outpostClock=0;R.damperArmed=true;
                    SyncArt(0);
                    VerifyIndicator("reflect_0",true,"#c5fff0");VerifyIndicator("focus_1",true,"#ffe3a2");VerifyIndicator("focus_2",true,"#685f47");
                    VerifyIndicator("rocket_1",true,"#ffe1a0");VerifyIndicator("outpost",true,"#c2ffcd");VerifyIndicator("damper_0",true,"#e5ebbb");
                    if(hull=="vector"){
                        R.dashClock=CombatRules.DashCooldown(R)*.5f;SyncArt(0);
                        VerifyIndicator("vector_0_0",true,"#c9ffdf");VerifyIndicator("vector_0_1",true,"#46595c");
                        if(Math.Abs(hullIndicators["vector_bar"].Scale.X-13*HullIndicatorScale)>.0001f)throw new Exception("Vector fractional bar");
                        await Capture("hull_vector_indicators");
                    }
                    if(hull=="frontier"){
                        R.x=R.z=0;R.enemies.Clear();
                        var e=CombatRules.Spawn(R,"ram",0,2.8f);SyncArt(0);
                        VerifyIndicator("frontier_rail",true,"#c6fff0");
                        await Capture("hull_frontier_indicators");
                        e.z=1;SyncArt(0);VerifyIndicator("frontier_rail",true,"#577278");
                        R.enemies.Clear();
                    }
                    if(hull=="tank")await Capture("hull_tank_indicators");
                    R.reflectClock=1;R.rocketClock=1;R.outpostClock=1;R.damperArmed=false;R.focusHits=0;
                    R.invulnerability=.2f;SyncArt(0);
                    VerifyIndicator("reflect_0",true,"#526967");VerifyIndicator("rocket_0",true,"#766b50");VerifyIndicator("outpost",true,"#52665e");VerifyIndicator("damper_0",false);
                    if(Math.Abs(((StandardMaterial3D)hullIndicators["rocket_0"].MaterialOverride).AlbedoColor.A-.78f)>.001f)throw new Exception("Indicator invulnerability alpha");
                    R.phase="reward";SyncArt(0);VerifyIndicator("reflect_0",false);VerifyIndicator("focus_0",false);
                    R.phase="combat";R.invulnerability=0;
                    if(R.reflectClock!=1||R.rocketClock!=1||R.outpostClock!=1||R.focusHits!=0||R.damperArmed)throw new Exception("Indicators mutated state");
                }
                GD.Print("G1_R_HULL_INDICATORS_OK hulls=5 modules=7 source_rects=true");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
