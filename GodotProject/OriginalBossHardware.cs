using Godot;
using System;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        // Original 023.part reactor430Local / kinetic431Local.
        // Art-only overlays live under the chassis, never the collision root.
        void BuildBossHardware(EnemyState e,EnemyVisual v){
            if(e.kind!="boss")return;
            if(e.bossIndex==4||e.bossIndex==5){
                v.reactor=OriginalPlane(v.pivot,"OriginalReactor430","combat_atlas/reactor_"+e.bossIndex,v.artSize,v.artSize,new Vector2(.5f,.5f),.24f,2);
                v.reactor.Visible=false;
            }
            if(e.bossIndex!=7&&e.bossIndex!=11)return;
            int count=e.bossIndex==7?2:3;
            float size=48*v.artSize/192*1.08f;
            v.rotors=new MeshInstance3D[count];
            for(int i=0;i<count;i++){
                v.rotors[i]=OriginalPlane(v.pivot,"OriginalRotor431_"+i,"combat_atlas/kinetic_rotor",size,size,new Vector2(.5f,.5f),.241f,2);
                v.rotors[i].Visible=false;
            }
        }
        static float HardwareProgress(EnemyState e)=>e.wind>0?Mathf.Clamp(1-e.wind/Math.Max(.001f,e.windTotal),0,1):0;
        static int ReactorFrame(EnemyState e,int pose,float time){
            if(e.wind>0){
                int charge=Math.Clamp(Mathf.FloorToInt(HardwareProgress(e)*12+.5f),0,12);
                float cycle=time*2.7f;cycle-=Mathf.Floor(cycle);
                int phase=Math.Clamp(Mathf.FloorToInt(cycle*12),0,11);
                return charge*12+phase;
            }
            return pose<0?156+Math.Clamp(-pose,1,6)-1:-1;
        }
        static void HardwareUV(MeshInstance3D mesh,int frame,int tile,int pitch,int columns,int width,int height){
            var mat=(StandardMaterial3D)mesh.MaterialOverride;
            mat.Uv1Scale=new Vector3((tile-1f)/width,(tile-1f)/height,1);
            mat.Uv1Offset=new Vector3((frame%columns*pitch+1.5f)/width,(frame/columns*pitch+1.5f)/height,0);
        }
        static void AdvanceRotor(EnemyVisual v,float time,float load){
            if(v.rotorTime<0||time<v.rotorTime){v.rotorTime=time;v.rotorAngle=0;v.rotorSpeed=.65f;}
            float dt=Mathf.Clamp(time-v.rotorTime,0,.1f),target=.65f+load*9;
            float rate=target>v.rotorSpeed?5:2.6f,decay=Mathf.Exp(-dt*rate);
            v.rotorAngle=(v.rotorAngle+target*dt+(v.rotorSpeed-target)*(1-decay)/rate)%Mathf.Tau;
            v.rotorSpeed=target+(v.rotorSpeed-target)*decay;v.rotorTime=time;
        }
        void SyncBossHardware(EnemyState e,EnemyVisual v,int pose){
            bool active=R.phase=="combat"&&e.hp>0;
            if(v.reactor!=null){
                int frame=active?ReactorFrame(e,pose,R.activeTime):-1;
                v.reactor.Visible=frame>=0;
                if(frame>=0&&frame!=v.reactorFrame){
                    HardwareUV(v.reactor,frame,192,194,13,2522,2522);
                    v.reactorFrame=frame;
                }
            }
            if(v.rotors==null)return;
            foreach(var rotor in v.rotors)rotor.Visible=active;
            if(!active)return;
            float load=e.wind>0?HardwareProgress(e):Math.Max(0,-pose/6f)*.7f;
            AdvanceRotor(v,R.activeTime,load);
            int hot=load>.7f?1:0;
            float scale=v.artSize/192*1.08f;
            float ext=Math.Max(0,pose/6f)*7+Math.Min(0,pose/6f)*4;
            for(int i=0;i<v.rotors.Length;i++){
                var rotor=v.rotors[i];
                float x,y,angle;int tile;
                if(e.bossIndex==7){
                    int side=i==0?-1:1;
                    x=side*36;y=0;angle=side*v.rotorAngle;
                    // Mirroring the outer transform and the blade direction
                    // cancels out; the two rotor angles have opposite signs.
                    tile=hot;
                }else{
                    float a=i*Mathf.Tau/3,r=-51-ext;
                    x=-r*Mathf.Sin(a);y=r*Mathf.Cos(a);
                    angle=a+v.rotorAngle+i*.42f;tile=4+(i==1?2:0)+hot;
                }
                rotor.Position=new Vector3(-x*scale,.241f,-y*scale);
                rotor.Rotation=new Vector3(0,-angle,0);
                if(hot!=v.rotorLoad)HardwareUV(rotor,tile,96,98,4,392,196);
            }
            v.rotorLoad=hot;
        }
        async Task VerifyBossHardware(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                R.phase="combat";R.enemies.Clear();R.x=0;R.z=0;
                foreach(int index in new[]{4,5,7,11}){
                    R.enemies.Clear();R.activeTime=1;
                    var e=CombatRules.Spawn(R,"boss",0,2,index,index==11);
                    e.wind=0;Rebuild();SyncArt(0);
                    var v=originalEnemyVisuals[e.id];
                    if(index==4||index==5){
                        if(v.reactor==null||v.reactor.Visible)throw new Exception("Idle reactor "+index);
                        var tex=((StandardMaterial3D)v.reactor.MaterialOverride).AlbedoTexture;
                        if(tex.GetWidth()!=2522||tex.GetHeight()!=2522)throw new Exception("Reactor atlas dimensions");
                        e.windTotal=1;e.wind=.5f;SyncArt(0);
                        if(!v.reactor.Visible||v.reactorFrame/12!=6)throw new Exception("Reactor charging "+index);
                        await Capture("boss_reactor_"+index+"_charging");
                        e.wind=0;SyncArt(0);
                        if(!v.reactor.Visible||v.reactorFrame!=161)throw new Exception("Reactor recoil "+index);
                        await Capture("boss_reactor_"+index+"_recoil");
                        R.activeTime+=.4f;SyncArt(0);
                        if(v.reactor.Visible)throw new Exception("Reactor expiration "+index);
                    }else{
                        if(v.rotors==null||v.rotors.Length!=(index==7?2:3)||!v.rotors[0].Visible)throw new Exception("Rotor setup "+index);
                        var tex=((StandardMaterial3D)v.rotors[0].MaterialOverride).AlbedoTexture;
                        if(tex.GetWidth()!=392||tex.GetHeight()!=196)throw new Exception("Rotor atlas dimensions");
                        e.windTotal=1;e.wind=.1f;R.activeTime+=.1f;SyncArt(0);
                        if(v.rotorSpeed<=.65f||v.rotorAngle<=0||v.rotorLoad!=1)throw new Exception("Rotor acceleration "+index);
                        float speed=v.rotorSpeed,angle=v.rotorAngle;
                        SyncArt(0);
                        if(Math.Abs(speed-v.rotorSpeed)>.00001f||Math.Abs(angle-v.rotorAngle)>.00001f)throw new Exception("Rotor repeated render "+index);
                        await Capture("boss_rotor_"+index+"_charging");
                        // Observe wind -> recoil at the actual transition time.
                        // Recoil still has load=.7 at pose -6; it is not idle.
                        e.wind=0;SyncArt(0);
                        if(v.pose!=-6||Math.Abs(v.rotorSpeed-speed)>.00001f)throw new Exception("Rotor recoil boundary "+index);
                        R.activeTime+=.1f;SyncArt(0);
                        float beforeIdle=v.rotorSpeed;
                        R.activeTime+=.4f;SyncArt(0);
                        float expected=.65f+(beforeIdle-.65f)*Mathf.Exp(-.1f*2.6f);
                        if(v.pose!=0||v.rotorLoad!=0||v.rotorSpeed>=beforeIdle||Math.Abs(v.rotorSpeed-expected)>.0001f)throw new Exception("Rotor deceleration "+index);
                        R.phase="reward";SyncArt(0);
                        if(v.rotors[0].Visible)throw new Exception("Inactive rotor "+index);
                        R.phase="combat";
                    }
                }
                GD.Print("G1_R_BOSS_HARDWARE_OK reactors=2 rotor_bosses=2 idempotent=true");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
