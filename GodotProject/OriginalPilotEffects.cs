using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        void OriginalPilotTrace(Vector3 a,Vector3 b,string kind){
            a=FloorPoint(a);b=FloorPoint(b);if(a.DistanceTo(b)<.001f)return;
            var root=FXRoot("PilotTrace_"+kind);
            float life=kind=="perfect-dodge"?.32f:kind=="counter-shot"?.28f:.22f;
            var color=new Color(kind=="perfect-dodge"?"#d4f5c2":kind=="counter-shot"?"#caffb7":"#b9e8e4");
            var trace=GradientMesh(root,"Trace",t=>Strip(t,a,b,2.4f/ArtPixelsPerUnit,color,color),.29f,3);
            AddNativeFX(root,kind,life,2,(k,fade)=>SetFXAlpha(trace,Math.Min(1,fade*life*5)));
        }
        // Original paintArtifact440 reflect/focus: bright stroke, growing
        // contact ring, shield arc or paired converging chevrons.
        void OriginalFocusedTrace(Vector3 a,Vector3 b,bool reflect){
            a=FloorPoint(a);b=FloorPoint(b);var d=b-a;float len=d.Length();if(len<.001f)return;
            var root=FXRoot(reflect?"Reflect440":"Focus440");root.Position=a;
            root.Rotation=new Vector3(0,-Mathf.Atan2(d.Z,d.X),0);
            var col=new Color(reflect?"#9ae2dc":"#ffe3a2");
            var halo=GradientMesh(root,"Halo",t=>Strip(t,Vector3.Zero,Vector3.Right*len,12/ArtPixelsPerUnit,col,col),.28f,2);
            var core=GradientMesh(root,"Core",t=>Strip(t,Vector3.Zero,Vector3.Right*len,2.4f/ArtPixelsPerUnit,col,col),.29f,3);
            var ring=GradientMesh(root,"ContactRing",t=>Ring(t,1,1.8f/12,col),.29f,3);ring.Position=new Vector3(len,.29f,0);
            var detail=GradientMesh(root,"Detail",t=>{
                if(reflect){
                    for(int i=0;i<32;i++){
                        float v=-1.1f+i*2.2f/32,w=-1.1f+(i+1)*2.2f/32;
                        Strip(t,new Vector3(Mathf.Cos(v),0,Mathf.Sin(v)),new Vector3(Mathf.Cos(w),0,Mathf.Sin(w)),3f/22,col,col);
                    }
                }else foreach(int side in new[]{-1,1})Strip(t,new Vector3(-14/ArtPixelsPerUnit,0,side*6/ArtPixelsPerUnit),Vector3.Zero,1.5f/ArtPixelsPerUnit,col,col);
            },.3f,3);
            if(!reflect)detail.Position=new Vector3(len,.3f,0);
            AddNativeFX(root,reflect?"reflect":"focus",reflect?.34f:.27f,3,(k,fade)=>{
                halo.Scale=new Vector3(1,1,(10*fade+2)/12);SetFXAlpha(halo,fade*.282f);SetFXAlpha(core,fade);
                float r=(4+8*k)/ArtPixelsPerUnit;ring.Scale=new Vector3(r,1,r);SetFXAlpha(ring,fade);
                if(reflect){float rad=(16+6*k)/ArtPixelsPerUnit;detail.Scale=new Vector3(rad,1,rad);}
                SetFXAlpha(detail,fade);
            });
        }
        void OriginalArtifactWave(Vector3 point,float radius,bool mine,bool special){
            if(!float.IsFinite(radius)||radius<=0)return;
            if(!mine){OriginalFeelWave(point,radius,false,0);return;}
            var root=FXRoot(mine?"MineWave440":"PulseWave");root.Position=FloorPoint(point);
            string color=mine?(special?"#bcebf7":"#f9d49e"):(special?"#e7fbd6":"#d1edaa");
            Color[] stops=mine?(special?new[]{new Color("#e1faffcc"),new Color("#a1e5f590"),new Color("#77bed438"),new Color("#e7a65a00")}:new[]{new Color("#ffe7aacc"),new Color("#ffd28990"),new Color("#e7a65a38"),new Color("#e7a65a00")}):
                new[]{new Color("#d1edaa00"),new Color("#d1edaa16"),new Color("#d1edaa50"),new Color("#d1edaa00")};
            var glow=ArtifactRadial(root,"WaveGradient",stops,new[]{0f,.35f,.68f,1f},2);
            var ring=GradientMesh(root,"WaveRing",t=>Ring(t,1,2/(radius*ArtPixelsPerUnit),new Color(color)),.28f,3);
            var rays=Enumerable.Range(0,mine?14:0).Select(i=>ArtifactStroke(root,"MineRay"+i,12,1.8f,new Color("#e9bd7a"))).ToArray();
            AddNativeFX(root,mine?"mine-wave":"pulse-wave",mine?.55f:.4f,3,(k,fade)=>{
                float r=radius*(mine?Math.Min(1,.42f+k*2.6f):Math.Max(.05f,k));
                glow.Scale=ring.Scale=new Vector3(r,1,r);SetFXAlpha(glow,fade);SetFXAlpha(ring,fade);
                for(int i=0;i<rays.Length;i++)SetRadialStroke(rays[i],i*Mathf.Tau/14+.19f,r*(.45f+(i%3)*.17f),.29f,(5+7*k)/12,fade);
            });
        }
        async Task VerifyPilotEffects(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                AdvanceNativeFX(2);R.phase="combat";R.enemies.Clear();R.projectiles.Clear();R.artifacts.Clear();
                foreach(string id in new[]{"focus","spark","pulse","cooler","damper"})CombatRules.Grant(R,id);
                R.x=R.z=0;R.facingX=1;R.facingZ=0;R.dashClock=0;R.invulnerability=0;
                var e=CombatRules.Spawn(R,"ram",0,1);e.hp=e.maxHp=10000;
                R.projectiles.Add(new ProjectileState{x=0,z=.15f,vx=0,vz=-1,life=1});
                CombatSimulation.Dash(R,FX);
                if(R.counterClock!=1.6f||!R.damperArmed||!nativeFX.Any(n=>n.group=="perfect-dodge")||!nativeFX.Any(n=>n.group=="pulse-wave"))throw new Exception("Pilot effects");
                R.focusId=0;R.focusHits=0;
                CombatSimulation.FocusMultiplier(R,e,FX);CombatSimulation.FocusMultiplier(R,e,FX);
                if(Math.Abs(CombatSimulation.FocusMultiplier(R,e,FX)-1.6f)>.001f||!nativeFX.Any(n=>n.group=="focus"))throw new Exception("Focus effect");
                FX(-1,-1,1,-1,"reflect");FX(0,-1,1.12f,1,"mine-wave");
                await Capture("original_pilot_and_artifact_effects");
                AdvanceNativeFX(2);if(nativeFX.Count!=0)throw new Exception("Pilot FX cleanup");
                GD.Print("G1_R_PILOT_EFFECTS_OK precise focus reflect pulse mine");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
