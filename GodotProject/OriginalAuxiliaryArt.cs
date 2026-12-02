using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        // Original source-parts/023.part paintDrone445, paintMedic447,
        // paintOutpost444, paintMines440, paintOrbit445. Source-pixel
        // polygons, shared simulation anchors, no per-frame mesh rebuilding.
        sealed class AuxVisual {
            public Node3D root,pivot,barrel;
            public MeshInstance3D lamp,progress;
            public Node3D[] arms,claws;
            public MeshInstance3D[] leds;
        }
        readonly Dictionary<MineState,AuxVisual> originalMines=new();
        AuxVisual escortVisual,medicVisual,outpostVisual,orbitVisual;
        void ResetAuxiliaryArt(){originalMines.Clear();escortVisual=medicVisual=outpostVisual=orbitVisual=null;}
        static Vector3 AuxPoint(float x,float y)=>new(x/ArtPixelsPerUnit,0,y/ArtPixelsPerUnit);
        MeshInstance3D AuxPoly(Node3D root,string name,string color,string outline,float height,params float[] pts){
            var p=Enumerable.Range(0,pts.Length/2).Select(i=>AuxPoint(pts[i*2],pts[i*2+1])).ToArray();
            return GradientMesh(root,name,t=>{
                for(int i=1;i<p.Length-1;i++){foreach(var a in new[]{p[0],p[i],p[i+1]})FXVert(t,a,new Color(color));}
                if(outline!=null)for(int i=0;i<p.Length;i++)Strip(t,p[i],p[(i+1)%p.Length],.8f/ArtPixelsPerUnit,new Color(outline),new Color(outline));
            },height,3);
        }
        MeshInstance3D AuxMetal(Node3D root,string name,float height,params float[] pts){
            var p=Enumerable.Range(0,pts.Length/2).Select(i=>AuxPoint(pts[2*i],pts[2*i+1])).ToArray();
            return GradientMesh(root,name,t=>{
                Color Col(Vector3 a){
                    float q=Mathf.Clamp((a.X+a.Z)*ArtPixelsPerUnit/42+.5f,0,1);
                    return q<.4f?new Color("#e1e5d7").Lerp(new Color("#a0b0aa"),q/.4f):
                        q<.65f?new Color("#a0b0aa").Lerp(new Color("#536b71"),(q-.4f)/.25f):new Color("#536b71").Lerp(new Color("#25383f"),(q-.65f)/.35f);
                }
                for(int i=1;i<p.Length-1;i++)foreach(var a in new[]{p[0],p[i],p[i+1]})FXVert(t,a,Col(a));
                for(int i=0;i<p.Length;i++)Strip(t,p[i],p[(i+1)%p.Length],.8f/ArtPixelsPerUnit,new Color("#263d43"),new Color("#263d43"));
            },height,3);
        }
        MeshInstance3D AuxRect(Node3D root,string name,float x,float y,float w,float h,string color,float elevation=.29f)
            =>AuxPoly(root,name,color,null,elevation,x,y,x+w,y,x+w,y+h,x,y+h);
        MeshInstance3D AuxLine(Node3D root,string name,float x,float y,float a,float b,float w,string color,float elevation=.29f)
            =>GradientMesh(root,name,t=>Strip(t,AuxPoint(x,y),AuxPoint(a,b),w/ArtPixelsPerUnit,new Color(color),new Color(color)),elevation,4);
        MeshInstance3D AuxDot(Node3D root,string name,float x,float y,float r,string color,float elevation=.29f){
            var n=GradientMesh(root,name,t=>Disc(t,Vector3.Zero,r/ArtPixelsPerUnit,new Color(color),24),elevation,4);
            n.Position+=AuxPoint(x,y);return n;
        }
        static void AuxTint(MeshInstance3D mesh,string color)=>((StandardMaterial3D)mesh.MaterialOverride).AlbedoColor=new Color(color);
        AuxVisual AuxRoot(string name,float shadowW,float shadowH,float shadowX,float shadowY){
            var a=new AuxVisual{root=new Node3D{Name=name}};world.AddChild(a.root);
            var shadow=GradientMesh(a.root,"ContactShadow",t=>Disc(t,Vector3.Zero,1,new Color("#06131675"),32),.006f,-4);
            shadow.Scale=new Vector3(shadowW/ArtPixelsPerUnit,1,shadowH/ArtPixelsPerUnit);shadow.Position+=AuxPoint(shadowX,shadowY);
            a.pivot=new Node3D{Name="ChassisPivot"};a.root.AddChild(a.pivot);return a;
        }
        AuxVisual BuildEscortArt(){
            var a=AuxRoot("Escort445",13,8,2,7);
            foreach(int s in new[]{-1,1}){
                AuxMetal(a.pivot,"Wing"+s,.24f,-11,s*4,-8,s*11,3,s*10,7,s*5);
                AuxLine(a.pivot,"WingEdge"+s,-7,s*9,2,s*8,1,"#cfddd7");
                AuxPoly(a.pivot,"Thruster"+s,"#80b9e8","#344e5b",.25f,-12,s*5,-8,s*5,-8,s*9,-12,s*9);
            }
            AuxMetal(a.pivot,"Hull",.26f,-10,-5,-5,-8,6,-7,10,0,6,7,-5,8,-10,5);
            AuxPoly(a.pivot,"Core","#304a56","#a1b9be",.27f,-5,-4,2,-5,6,0,2,5,-5,4);
            a.barrel=new Node3D{Name="Recoil"};a.pivot.AddChild(a.barrel);
            AuxMetal(a.barrel,"Gun",.28f,1,-3,12,-3,14,-1,14,1,12,3,1,3);
            AuxLine(a.barrel,"Muzzle",13,-1,13,1,1.5f,"#e0f3ff");
            a.lamp=AuxRect(a.pivot,"ReadyLamp",-6,-2,4,4,"#ffffff");return a;
        }
        AuxVisual BuildMedicArt(){
            var a=AuxRoot("Medic447",15,8,2,7);a.arms=new Node3D[2];a.claws=new Node3D[2];a.leds=new MeshInstance3D[3];
            AuxPoly(a.pivot,"Shell","#223234","#a9bab1",.24f,-13,-7,-8,-10,3,-10,8,-6,8,6,3,10,-8,10,-13,7);
            AuxMetal(a.pivot,"InnerShell",.25f,-9,-6,2,-7,6,-4,6,4,2,7,-9,6);
            for(int i=0;i<2;i++){
                int s=i==0?-1:1;
                a.arms[i]=new Node3D{Name="Arm"+i,Position=AuxPoint(-3,s*7)};a.pivot.AddChild(a.arms[i]);
                AuxPoly(a.arms[i],"Actuator","#354846","#a5b6ab",.26f,-6,-2,5,-2,8,0,5,3,-6,3);
                AuxLine(a.arms[i],"ActuatorRidge",-4,1,6,1,1.2f,"#d7e0d1");
                AuxDot(a.arms[i],"Joint",0,0,2.1f,"#203c3b");
                a.claws[i]=new Node3D{Name="Claw",Position=AuxPoint(7,0)};a.arms[i].AddChild(a.claws[i]);
                AuxPoly(a.claws[i],"Gripper","#839c93","#c3d5c6",.28f,-1,-2,6,-2,8,0,6,2,-1,2);
                AuxLine(a.claws[i],"TipA",7,-1,9,-3,1,"#9dbbb0");AuxLine(a.claws[i],"TipB",7,1,9,3,1,"#9dbbb0");
                AuxLine(a.pivot,"Exhaust"+i,-12,s*5,-15,s*5,1.6f,"#8bcdd1");
            }
            AuxPoly(a.pivot,"MedicalCore","#203736","#8aafa1",.27f,-5,-4,2,-4,4,0,2,4,-5,4);
            AuxLine(a.pivot,"CrossHorizontal",-3,0,2,0,1.3f,"#c9efb6");
            AuxLine(a.pivot,"CrossVertical",-.5f,-2.5f,-.5f,2.5f,1.3f,"#c9efb6");
            for(int i=0;i<3;i++)a.leds[i]=AuxDot(a.pivot,"Charge"+i,-9+i*3,-7,.8f,"#ffffff");
            return a;
        }
        AuxVisual BuildOutpostArt(){
            var a=AuxRoot("Outpost444",16,12,2,4);a.arms=new Node3D[2];
            for(int i=0;i<2;i++){
                int s=i==0?-1:1;a.arms[i]=new Node3D{Name="DeployWing"+i};a.pivot.AddChild(a.arms[i]);
                AuxMetal(a.arms[i],"Wing",.24f,-11,s*5,-8,s*13,4,s*13,8,s*5);
                AuxLine(a.arms[i],"Ridge",-7,s*13,3,s*13,1.2f,"#b4c7b2");
            }
            AuxMetal(a.pivot,"Housing",.26f,-12,-7,-7,-11,7,-11,11,-6,11,6,7,11,-7,11,-12,7);
            AuxPoly(a.pivot,"Inner","#30484a","#9baea0",.27f,-8,-5,-4,-7,6,-7,8,-4,8,4,6,7,-4,7,-8,5);
            a.progress=AuxRect(a.pivot,"DeployLamp",-7,0,3,6,"#a1e5c0");
            a.barrel=new Node3D{Name="GunExtension"};a.pivot.AddChild(a.barrel);
            AuxMetal(a.barrel,"Gun",.28f,0,-4,15,-3,17,-1,17,1,15,3,0,4);
            AuxLine(a.barrel,"Rail",2,-2,15,-2,1,"#d7e1c9");AuxLine(a.barrel,"Muzzle",16,-1,16,1,2,"#c9ffdd");return a;
        }
        AuxVisual BuildOrbitArt(){
            var a=AuxRoot("Orbit445",8,4,1,4);
            GradientMesh(a.pivot,"Orb",t=>{
                for(int i=0;i<48;i++){
                    float a0=i*Mathf.Tau/48,a1=(i+1)*Mathf.Tau/48;
                    FXVert(t,AuxPoint(-2,-3),new Color("#b3d5eb"));
                    FXVert(t,AuxPoint(Mathf.Cos(a0)*6.6f,Mathf.Sin(a0)*6.6f),new Color("#213d50"));
                    FXVert(t,AuxPoint(Mathf.Cos(a1)*6.6f,Mathf.Sin(a1)*6.6f),new Color("#213d50"));
                }
            },.26f,3);
            GradientMesh(a.pivot,"GoldRing",t=>{
                Vector3 V(float angle){float x=Mathf.Cos(angle)*9,y=Mathf.Sin(angle)*3.8f;return AuxPoint(x*Mathf.Cos(-.4f)-y*Mathf.Sin(-.4f),x*Mathf.Sin(-.4f)+y*Mathf.Cos(-.4f));}
                for(int i=0;i<48;i++)Strip(t,V(i*Mathf.Tau/48),V((i+1)*Mathf.Tau/48),2/ArtPixelsPerUnit,new Color("#e1bb79"),new Color("#e1bb79"));
            },.27f,4);
            AuxRect(a.pivot,"Glint",-2,-4,4,2,"#c2e9ff");return a;
        }
        AuxVisual BuildMineArt(){
            var a=AuxRoot("Mine440",11,7,1,3);
            var p=Enumerable.Range(0,6).SelectMany(i=>new[]{Mathf.Cos(i*Mathf.Tau/6)*9,Mathf.Sin(i*Mathf.Tau/6)*8}).ToArray();
            AuxPoly(a.pivot,"HexHousing","#414c4b","#9daaa4",.16f,p);
            a.lamp=AuxRect(a.pivot,"ArmingCore",-3,-3,6,6,"#ffffff",.17f);
            a.progress=AuxRect(a.pivot,"ArmingProgress",0,0,6,2,"#b8c5a5",.18f);
            a.leds=new[]{AuxRect(a.pivot,"Left",-7,-1,2,2,"#e2b87580",.18f),AuxRect(a.pivot,"Right",5,-1,2,2,"#e2b87580",.18f)};
            return a;
        }
        void SyncGadgets(){
            foreach(var m in originalMines.Keys.Where(m=>!R.mines.Contains(m)).ToArray()){Remove(originalMines[m].root);originalMines.Remove(m);}
            foreach(var m in R.mines){
                if(!originalMines.TryGetValue(m,out var a)){a=BuildMineArt();originalMines[m]=a;}
                a.root.Position=P(m.x,m.z);a.root.Visible=R.phase=="combat";
                bool armed=m.arm<=0;
                AuxTint(a.lamp,armed?(CombatRules.Pair(R,"mine","frost")?"#b9ecf4":"#f0d093"):"#52635c");
                a.progress.Visible=!armed;a.progress.Position=AuxPoint(-3,-3)+Vector3.Up*.18f;a.progress.Scale=new Vector3(Math.Max(.001f,Mathf.Clamp(1-m.arm/.45f,0,1)),1,1);
                foreach(var led in a.leds)led.Visible=armed;
            }
            if(R.outpost!=null){
                outpostVisual??=BuildOutpostArt();var a=outpostVisual;var u=R.outpost;
                a.root.Position=P(u.x,u.z);a.root.Visible=R.phase=="combat";
                a.pivot.Rotation=new Vector3(0,-u.angle,0);
                float open=Mathf.Clamp((5-u.life)/.48f,0,1),recoil=Mathf.Max(0,1-(R.activeTime-u.last)/.16f)*3;
                for(int i=0;i<2;i++)a.arms[i].Scale=new Vector3(1,1,(8+5*open)/13);
                a.barrel.Scale=new Vector3(Math.Max(.01f,(5+10*open-recoil)/15),1,1);
                a.progress.Position=AuxPoint(0,-3)+Vector3.Up*.29f;a.progress.Scale=new Vector3(1,1,Math.Max(.001f,open));
            }else if(outpostVisual!=null){Remove(outpostVisual.root);outpostVisual=null;}
            if(R.Stacks("escort")>0){
                escortVisual??=BuildEscortArt();var a=escortVisual;var p=CombatSimulation.EscortPosition(R);
                var target=CombatRules.Targets(R,p.x,p.z,2.4f,1).FirstOrDefault();float age=R.activeTime-R.escortLast;
                float angle=age>=0&&age<.19f?R.escortAngle:target!=null?Mathf.Atan2(target.z-p.z,target.x-p.x):R.activeTime*1.65f+Mathf.Tau*1.25f;
                a.root.Position=P(p.x,p.z);a.pivot.Rotation=new Vector3(0,-angle,0);a.barrel.Position=AuxPoint(-Mathf.Max(0,1-age/.16f)*2.5f,0);
                AuxTint(a.lamp,R.escortClock<=0?"#b9e8ff":"#536b73");
            }else if(escortVisual!=null){Remove(escortVisual.root);escortVisual=null;}
            if(R.Stacks("medic")>0){
                medicVisual??=BuildMedicArt();var a=medicVisual;var p=CombatSimulation.MedicPosition(R);float age=R.activeTime-R.medicLast;
                bool repair=age>=0&&age<.55f;float opening=repair?Mathf.Sin(Mathf.Pi*Mathf.Clamp(age/.55f,0,1)):R.medicClock<=0?.28f:0;
                a.root.Position=P(p.x,p.z);a.pivot.Rotation=new Vector3(0,-Mathf.Atan2(R.z-p.z,R.x-p.x),0);
                for(int i=0;i<2;i++){int s=i==0?-1:1;a.arms[i].Rotation=new Vector3(0,-s*(-.15f-opening*.68f),0);a.claws[i].Rotation=new Vector3(0,s*(.35f+opening*.48f),0);}
                float charge=Mathf.Clamp(1-R.medicClock/8,0,1);for(int i=0;i<3;i++)AuxTint(a.leds[i],charge>=(i+1)/3f?"#d8f4bc":"#425d55");
            }else if(medicVisual!=null){Remove(medicVisual.root);medicVisual=null;}
            if(R.Stacks("orbit")>0){
                orbitVisual??=BuildOrbitArt();float a=R.activeTime*3;
                orbitVisual.root.Position=P(R.x-Mathf.Cos(a)*.62f,R.z-Mathf.Sin(a)*.62f);orbitVisual.pivot.Rotation=new Vector3(0,-a*.55f,0);
            }else if(orbitVisual!=null){Remove(orbitVisual.root);orbitVisual=null;}
        }
        void OriginalMedicPulse(Vector3 a,Vector3 b){
            a=FloorPoint(a);b=FloorPoint(b);var d=b-a;float len=d.Length();if(len<.001f)return;
            var u=d/len;var n=new Vector3(-u.Z,0,u.X);var start=a+u*(10/ArtPixelsPerUnit);
            var root=FXRoot("MedicPulse447");
            var beam=GradientMesh(root,"RepairBeam",t=>{
                foreach(int side in new[]{-1,1})Strip(t,start+n*(side*3/ArtPixelsPerUnit),b+n*(side*6/ArtPixelsPerUnit),2/ArtPixelsPerUnit,new Color("#bceec178"),new Color("#bceec178"));
                Strip(t,start,b,1.2f/ArtPixelsPerUnit,new Color("#d7f4c8"),new Color("#d7f4c8"));
            },.3f,3);
            var dots=Enumerable.Range(0,5).Select(i=>AuxDot(root,"RepairParticle"+i,0,0,1.4f,"#e3ffd4",.31f)).ToArray();
            var rays=Enumerable.Range(0,6).Select(i=>ArtifactStroke(root,"RepairRay"+i,3,1.1f,new Color("#d0edb6"))).ToArray();
            var glow=ArtifactRadial(root,"RepairGlow",new[]{new Color("#c9f8b94f"),new Color("#c9f8b900")},new[]{0f,1f},2);glow.Position=b+Vector3.Up*.24f;glow.Scale=new Vector3(.48f,1,.48f);
            AddNativeFX(root,"medic",.55f,3,(k,fade)=>{
                SetFXAlpha(beam,fade);SetFXAlpha(glow,fade);
                for(int i=0;i<5;i++){dots[i].Position=start.Lerp(b,Mathf.Clamp(k*1.6f-i*.12f,0,1))+Vector3.Up*.31f;SetFXAlpha(dots[i],fade);}
                for(int i=0;i<6;i++){SetRadialStroke(rays[i],i*Mathf.Tau/6,(8+k*14)/ArtPixelsPerUnit,.29f,1,fade);rays[i].Position+=b;}
            });
        }
        async Task VerifyAuxiliaryArt(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                R.phase="combat";R.x=0;R.z=0;
                foreach(string id in new[]{"escort","medic","outpost","mine","orbit"})if(R.Stacks(id)==0)CombatRules.Grant(R,id);
                R.outpost=new OutpostState{x=1,z=1};R.mines.Clear();var m=new MineState{x=-1,z=1};R.mines.Add(m);
                R.medicLast=R.activeTime-.275f;R.escortLast=R.activeTime;R.escortAngle=.5f;R.medicClock=7.725f;
                SyncArt(0);
                if(escortVisual==null||medicVisual==null||outpostVisual==null||orbitVisual==null||originalMines.Count!=1)throw new Exception("Auxiliary visuals");
                var p=CombatSimulation.MedicPosition(R);var e=CombatSimulation.EscortPosition(R);
                if(medicVisual.root.Position.DistanceTo(P(p.x,p.z))>.001f||escortVisual.root.Position.DistanceTo(P(e.x,e.z))>.001f)throw new Exception("Auxiliary anchor");
                float arm=medicVisual.arms[0].Rotation.Y;
                if(Math.Abs(escortVisual.barrel.Position.X)<.04f||!originalMines[m].progress.Visible)throw new Exception("Recoil/arming");
                FX(p.x,p.z,R.x,R.z,"medic-pulse");
                if(!nativeFX.Any(n=>n.group=="medic"))throw new Exception("Medic pulse");
                await Capture("original_auxiliary_deployment");
                R.activeTime+=.6f;R.outpost.life=4.4f;m.arm=0;SyncArt(0);
                if(Math.Abs(medicVisual.arms[0].Rotation.Y-arm)<.1f||Math.Abs(escortVisual.barrel.Position.X)>.001f||originalMines[m].progress.Visible||outpostVisual.barrel.Scale.X<.99f)throw new Exception("Auxiliary recovery/deployment");
                await Capture("original_auxiliary_ready");
                R.artifacts.Clear();R.mines.Clear();R.outpost=null;SyncArt(0);
                if(escortVisual!=null||medicVisual!=null||outpostVisual!=null||orbitVisual!=null||originalMines.Count!=0)throw new Exception("Auxiliary cleanup");
                GD.Print("G1_R_AUXILIARY_ART_OK escort medic orbit mine outpost pulse deployment cleanup");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
