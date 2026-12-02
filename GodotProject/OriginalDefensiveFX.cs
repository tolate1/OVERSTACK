using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        // Source 023.part paintRelay453. Local full-length meshes scaled as
        // the bolt reaches the target; delay/fade is independent of gameplay.
        void OriginalRelay(Vector3 a,Vector3 b,int link){
            a=FloorPoint(a);b=FloorPoint(b);float len=a.DistanceTo(b);if(len<.001f||link<0||link>3)return;
            var root=FXRoot("Relay453");root.Position=a;
            root.Rotation=new Vector3(0,-Mathf.Atan2(b.Z-a.Z,b.X-a.X),0);
            var trace=new Node3D{Name="RelayReach"};root.AddChild(trace);
            var halo=GradientMesh(trace,"Halo",t=>Strip(t,Vector3.Zero,Vector3.Right*len,6/ArtPixelsPerUnit,new Color("#60c2ca"),new Color("#60c2ca")),.28f,2);
            var core=GradientMesh(trace,"Bolt",t=>{
                Vector3 prev=Vector3.Zero;
                for(int i=1;i<=5;i++){
                    var next=new Vector3(len*i/5,0,i==5?0:(i%2==1?1:-1)*Math.Min(4/ArtPixelsPerUnit,len*.07f));
                    Strip(t,prev,next,1.5f/ArtPixelsPerUnit,new Color("#c1fff0"),new Color("#c1fff0"));prev=next;
                }
            },.29f,3);
            var glow=FXLight(root,"RelayTip","blue",18/ArtPixelsPerUnit,Vector3.Zero);
            var contact=ArtifactStroke(root,"Contact",4,2,new Color("#ecfff4"));
            var rays=Enumerable.Range(0,5).Select(i=>ArtifactStroke(root,"RelayRay"+i,5,1,new Color("#d0fff2"))).ToArray();
            float delay=link*.065f,life=.54f+delay;
            AddNativeFX(root,"relay",life,3,(p,fade)=>{
                float age=p*life-delay;root.Visible=age>=0;if(age<0)return;
                float k=Mathf.Clamp(age/.54f,0,1),alpha=1-k,reach=Math.Min(1,age/.045f+.12f);
                trace.Scale=new Vector3(reach,1,reach);SetFXAlpha(halo,alpha*.23f);SetFXAlpha(core,alpha*.92f);
                glow.Position=new Vector3(len*reach,.005f,0);SetFXAlpha(glow,alpha*.35f);
                contact.Visible=reach>=1;contact.Position=new Vector3(len-2/ArtPixelsPerUnit,.29f,0);SetFXAlpha(contact,alpha);
                for(int i=0;i<5;i++){
                    rays[i].Visible=reach>=1;
                    SetRadialStroke(rays[i],i*Mathf.Tau/5+link,(4+18*k)/ArtPixelsPerUnit,.29f,(4*alpha+1)/5,alpha);
                    rays[i].Position+=Vector3.Right*len;
                }
            });
        }
        void OriginalInverter(Vector3 a,Vector3 b){
            a=FloorPoint(a);b=FloorPoint(b);var d=b-a;float len=d.Length();if(len<.001f)return;
            var root=FXRoot("Inverter457");var normal=new Vector3(-d.Z,0,d.X)/len;
            var halo=GradientMesh(root,"VioletHalo",t=>DrawInverter(t,a,b,normal,len,5,new Color("#ac85bd")),.28f,2);
            var core=GradientMesh(root,"VioletCore",t=>DrawInverter(t,a,b,normal,len,1.6f,new Color("#f3d9fa")),.29f,3);
            var glow=FXLight(root,"InverterLight","warm",26/ArtPixelsPerUnit,a);
            var rays=Enumerable.Range(0,3).Select(i=>ArtifactStroke(root,"InverterRay"+i,3,1.2f,new Color("#e9c4f4"))).ToArray();
            AddNativeFX(root,"inverter",.48f,3,(k,fade)=>{
                SetFXAlpha(halo,fade*.28f);SetFXAlpha(core,fade);SetFXAlpha(glow,fade*.25f);
                for(int i=0;i<3;i++){SetRadialStroke(rays[i],i*2.094f+k*2,(4+k*10)/ArtPixelsPerUnit,.29f,1,fade);rays[i].Position+=b;}
            });
        }
        static void DrawInverter(SurfaceTool t,Vector3 a,Vector3 b,Vector3 normal,float len,float width,Color color){
            var prev=a;
            for(int i=1;i<=4;i++){
                var next=a.Lerp(b,i/4f)+(i==4?Vector3.Zero:normal*((i%2==1?1:-1)*Math.Min(5/ArtPixelsPerUnit,len*.07f)));
                Strip(t,prev,next,width/ArtPixelsPerUnit,color,color);prev=next;
            }
        }
        void OriginalDamper(Vector3 center,bool arm){
            var root=FXRoot("Damper443");root.Position=FloorPoint(center);
            var glow=ArtifactRadial(root,"ShieldGlow",new[]{new Color("#e5eab477"),new Color("#e5eab400")},new[]{0f,1f},2);
            var brackets=new MeshInstance3D[2];
            for(int i=0;i<2;i++){
                int side=i==0?-1:1;
                brackets[i]=GradientMesh(root,"ShieldBracket"+i,t=>{
                    var a=AuxPoint(0,-7);var b=AuxPoint(side*3,0);var c=AuxPoint(0,7);
                    Strip(t,a,b,2/ArtPixelsPerUnit,new Color("#e7e8ba"),new Color("#e7e8ba"));
                    Strip(t,b,c,2/ArtPixelsPerUnit,new Color("#e7e8ba"),new Color("#e7e8ba"));
                },.29f,3);
            }
            var rays=arm?Array.Empty<MeshInstance3D>():Enumerable.Range(0,8).Select(i=>ArtifactStroke(root,"AbsorbRay"+i,5,1.5f,new Color("#d9d5a5"))).ToArray();
            AddNativeFX(root,"damper",arm?.36f:.48f,3,(k,a)=>{
                float r=(16+14*k)/ArtPixelsPerUnit;glow.Scale=new Vector3(r,1,r);SetFXAlpha(glow,a);
                for(int i=0;i<2;i++){brackets[i].Position=new Vector3((i==0?-1:1)*r,.29f,0);brackets[i].Scale=new Vector3(1,1,(7+4*k)/7);SetFXAlpha(brackets[i],a);}
                for(int i=0;i<rays.Length;i++)SetRadialStroke(rays[i],i*Mathf.Tau/8,(13+k*27)/ArtPixelsPerUnit,.29f,1,a);
            });
        }
        async Task VerifyDefensiveFX(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                AdvanceNativeFX(2);
                R.phase="combat";R.x=0;R.z=0;
                foreach(string id in new[]{"damper","shell","inverter","medic"})if(R.Stacks(id)==0)CombatRules.Grant(R,id);
                R.enemies.Clear();var e=CombatRules.Spawn(R,"ram",.8f,0);e.hp=e.maxHp=10000;
                R.hp=CombatRules.MaxHp(R)*.4f;R.invulnerability=0;R.inverterClock=0;R.damperArmed=true;
                FX(0,0,0,0,"damper-arm");CombatRules.Hurt(R,10,FX);
                if(R.damperArmed||R.inverterClock!=12||!nativeFX.Any(n=>n.group=="inverter")||nativeFX.Count(n=>n.group=="damper")!=2)throw new Exception("Defense events");
                FX(-1,-1,0,-1,"relay-0");FX(0,-1,1,-1,"relay-1");
                var links=nativeFX.Where(n=>n.group=="relay").ToArray();
                if(links.Length!=2||links[1].root.Visible)throw new Exception("Relay delayed reveal");
                AdvanceNativeFX(.08f);
                if(!links[1].root.Visible)throw new Exception("Relay reveal");
                await Capture("original_defensive_and_relay_fx");
                AdvanceNativeFX(1);if(nativeFX.Count!=0)throw new Exception("Defense FX cleanup");
                GD.Print("G1_R_DEFENSIVE_FX_OK damper inverter delayed relay");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
