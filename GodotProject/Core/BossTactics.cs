using System;
using System.Collections.Generic;
using System.Linq;

namespace Overstack {
    public struct AttackZone {
        public string kind;public float x,z,angle,length,half,inner,outer;
        public bool Hits(float px,float pz,float padding){
            float dx=px-x,dz=pz-z;
            if(kind=="lane"){
                float c=(float)Math.Cos(angle),s=(float)Math.Sin(angle),along=dx*c+dz*s,across=dx*s-dz*c;
                return along>=-padding&&along<=length+padding&&Math.Abs(across)<=half+padding;
            }
            float d=CombatRules.Distance(x,z,px,pz);
            return d<=outer+padding&&(kind!="annulus"||d>=Math.Max(0,inner-padding));
        }
    }
    // Port source tacticalZones, tacticalTick, bossTick422 and miniTick424.
    // Classic bosses retain shared close/volley rules from enemyTickCore420.
    public static class BossTactics {
        const float Pi=(float)Math.PI,Tau=Pi*2;
        static float Clamp(float x,float min,float max)=>Math.Max(min,Math.Min(max,x));
        static AttackZone Disk(float x,float z,float r)=>new AttackZone{kind="disk",x=x,z=z,outer=r};
        static AttackZone Lane(float x,float z,float a,float l,float w)=>new AttackZone{kind="lane",x=x,z=z,angle=a,length=l,half=w};
        // Source tacticalHit: lane padding only across the segment, not
        // before its origin or past its endpoint. Keep generic AttackZone.Hits
        // unchanged for callers using conservative path planning.
        public static bool Hits(AttackZone z,float x,float y,float padding){
            if(z.kind=="lane")return CombatSimulation.TacticalEnemyHit(z,x,y,padding);
            float d=CombatRules.Distance(z.x,z.z,x,y);
            return z.kind=="annulus"?d>=z.inner-padding&&d<=z.outer+padding:d<z.outer+padding;
        }
        public static AttackZone[] Zones(Expedition r,EnemyState e){
            var x=e.aimX;var z=e.aimZ;var a=(float)Math.Atan2(z-e.z,x-e.x);bool p=e.attackPhase2;
            switch(e.attackPattern){
                case "close":return new[]{Disk(e.x,e.z,(e.phase2?105:88)/50f+(((r.room-1)/4+1)%4==3?.08f:0))};
                case "volley":return new[]{Lane(e.x,e.z,a,4.6f,.10f)};
                case "rail":return new[]{Lane(e.x,e.z,a,12.65f,.24f)};
                case "prism":return (p?new[]{-.52f,-.26f,0,.26f,.52f}:new[]{-.34f,0,.34f}).Select(o=>Lane(e.x,e.z,a+o,12.65f,.22f)).ToArray();
                case "gravity":
                    float dx=(float)Math.Cos(a+Pi/2)*1.22f,dz=(float)Math.Sin(a+Pi/2)*1.22f,rad=p?.70f:.62f;
                    return new[]{Disk(x,z,rad),Disk(x+dx,z+dz,rad),Disk(x-dx,z-dz,rad)};
                case "lattice":{
                    x=Clamp(x,-2.7f,2.7f);z=Clamp(z,-4.3f,4.3f);
                    var list=new List<AttackZone>{Lane(-3.6f,z,0,7.2f,.26f),Lane(x,-5.2f,Pi/2,10.4f,.26f)};
                    if(p)list.Add(Lane(-3.6f,Clamp(z+(z>0?-1.68f:1.68f),-4.8f,4.8f),0,7.2f,.20f));return list.ToArray();
                }
                case "vortex":{
                    var ring=new AttackZone{kind="annulus",x=x,z=z,inner=.56f,outer=p?1.64f:1.36f};
                    return p?new[]{ring,Disk(x,z,.26f)}:new[]{ring};
                }
                case "leviathan":{
                    bool vertical=e.sequence%2==0;float center=vertical?x:z,limit=vertical?3.24f:4.84f;
                    return (p?new[]{-1.36f,0,1.36f}:new[]{0,e.sequence%3==0?-1.36f:1.36f})
                        .Select(v=>Clamp(center+v,-limit,limit)).Distinct()
                        .Select(v=>vertical?Lane(v,-5.2f,Pi/2,10.4f,p?.22f:.26f):Lane(-3.6f,v,0,7.2f,p?.22f:.26f)).ToArray();
                }
                case "parasite":{
                    int n=p?5:2;float petalRadius=p?.54f:.60f,dist=p?1.22f:1.08f;
                    return Enumerable.Range(0,n).Select(i=>{float t=-e.sequence*Pi/6+i*Tau/n;return Disk(Clamp(x+(float)Math.Cos(t)*dist,-3.24f,3.24f),Clamp(z+(float)Math.Sin(t)*dist,-4.84f,4.84f),petalRadius);}).Concat(new[]{Disk(x,z,.44f)}).ToArray();
                }
                case "ambush":return new[]{Disk(x,z,.64f)};
                default:return Array.Empty<AttackZone>();
            }
        }
        static void Fire(Expedition r,EnemyState e,float a,float speed,float damage){
            if(r.projectiles.Count<100)r.projectiles.Add(new ProjectileState{x=e.x,z=e.z,vx=(float)Math.Cos(a)*speed,vz=(float)Math.Sin(a)*speed,life=3,damage=damage,source="boss"});
        }
        public static void Tick(Expedition r,EnemyState e,float dt,CombatRules.Effect fx){
            if(r.phase!="combat"||r.hp<=0||e.hp<=0||e.kind!="boss"||dt<0)return;
            int id=Math.Max(0,Math.Min(11,e.bossIndex));bool mini=id>=10,classic=id<4;
            e.attack-=dt;e.slow=Math.Max(0,e.slow-dt);if(mini&&r.roomTime<.85f)return;
            if(!e.phase2&&e.hp<e.maxHp*.5f){
                e.phase2=true;fx?.Invoke(e.x,e.z,CombatRules.EnemyRadius(e),0,"feel-phase-shift");fx?.Invoke(e.x,e.z,e.x,e.z,"phase");
                if(!mini)for(int side=-1;side<=1;side+=2){
                    var unit=CombatRules.Spawn(r,id==4||id==8?"dart":"mite",Clamp(e.x+side*(classic?1.2f:1.28f),-3.2f,3.2f),Clamp(e.z+(classic?.8f:.84f),-4.8f,4.8f));
                    if(id>=8)unit.attack=1.6f;
                    else if(unit.kind=="mite"){unit.hp=unit.maxHp=CombatRules.Enemies["mite"].hp*(float)Math.Pow(CombatRules.Difficulty(r),.95);unit.damageScale=unit.speedScale=1;unit.radiusOverride=0;}
                }
            }
            float damage=CombatRules.EnemyDamage(r,e);
            if(e.wind>0){
                e.wind=Math.Max(0,e.wind-dt);if(e.wind>0)return;
                float angle=(float)Math.Atan2(e.aimZ-e.z,e.aimX-e.x);
                int stage=(r.room-1)/4+1;
                if(e.attackPattern=="volley"){
                    fx?.Invoke(e.x,e.z,CombatRules.EnemyRadius(e),angle,"feel-enemy-fire");
                    var offsets=stage%4==2?new[]{-.42f,-.21f,0,.21f,.42f}:stage%4==0?new[]{-.6f,-.3f,0,.3f,.6f}:new[]{-.23f,0,.23f};
                    foreach(float o in offsets)Fire(r,e,angle+o,4.2f,damage*.72f);e.attack=2.3f;
                }else{
                    var zones=Zones(r,e);
                    if(zones.Any(z=>Hits(z,r.x,r.z,.16f)))CombatRules.Hurt(r,damage,fx);
                    foreach(var z in zones){
                        if(z.kind=="lane")fx?.Invoke(z.x,z.z,z.x+(float)Math.Cos(z.angle)*z.length,z.z+(float)Math.Sin(z.angle)*z.length,"boss-lane");
                        else fx?.Invoke(z.x,z.z,z.outer,z.inner,z.kind=="annulus"?"boss-ring":"boss-disk");
                    }
                    if(classic&&stage%4==0)for(int i=0;i<8;i++)Fire(r,e,i*Tau/8,3.1f,damage*.55f);
                    e.attack=mini?(e.phase2?1.95f:2.55f):id>=8?(e.phase2?2.45f:3f):classic?(stage%4==3?(e.phase2?2.45f:3.1f):(e.phase2?1.9f:2.7f)):(e.phase2?2.25f:2.9f);
                }
                return;
            }
            float dx=r.x-e.x,dz=r.z-e.z,dist=CombatRules.Distance(r.x,r.z,e.x,e.z);
            float wanted=classic?1.24f:id==10?2.64f:id==11?1.88f:id==8?2.6f:id==9?2.1f:2.4f;
            float sign=dist>wanted?1:!classic&&dist<wanted-(mini?.6f:id>=8?.76f:.8f)?(mini?-.48f:id>=8?-.55f:-.65f):0;
            float speed=CombatRules.EnemyMoveSpeed(r,e);
            if(dist>.001f){
                float nx=e.x+dx/Math.Max(.02f,dist)*speed*dt*sign,nz=e.z+dz/Math.Max(.02f,dist)*speed*dt*sign;
                if(classic){e.x=nx;e.z=nz;}
                else{float bx=mini?3.1f:id>=8?3f:3.24f,bz=mini?4.7f:id>=8?4.6f:4.84f;e.x=Clamp(nx,-bx,bx);e.z=Clamp(nz,-bz,bz);}
            }
            if(e.attack>0||(classic?dist>=3.8f:mini||id>=8?dist>(mini?4.6f:4.9f):dist>=4.9f))return;
            e.sequence++;e.attackPhase2=e.phase2;e.aimX=r.x;e.aimZ=r.z;
            if(classic){
                int stage=(r.room-1)/4+1;e.attackPattern=dist>2.3f||stage%4==2&&CombatRules.RandomCombat(r)<.7?"volley":"close";
                e.windTotal=stage%4==3?(e.phase2?.95f:1.15f):(e.phase2?.75f:1);
            }else if(mini){
                e.attackPattern=id==10?(e.phase2&&e.sequence%2==0?"prism":"rail"):(e.phase2&&e.sequence%2==0?"gravity":"ambush");e.attackPhase2=false;
                e.windTotal=e.phase2?1:1.25f;e.aimX=Clamp(r.x,-3.24f,3.24f);e.aimZ=Clamp(r.z,-4.84f,4.84f);
            }else if(id>=8){
                e.attackPattern=id==8?"leviathan":"parasite";e.windTotal=e.phase2?1.35f:1.55f;e.aimX=Clamp(r.x,-2.2f,2.2f);e.aimZ=Clamp(r.z,-3.8f,3.8f);
            }else{
                e.attackPattern=new[]{"prism","gravity","lattice","vortex"}[id-4];
                e.windTotal=id>=6?(e.phase2?1.15f:1.45f):(e.phase2?1.05f:1.35f);
                if(id==7){e.aimX=Clamp(r.x+(r.x<0?.96f:-.96f),-2.7f,2.7f);e.aimZ=Clamp(r.z,-4.3f,4.3f);}
            }
            e.wind=e.windTotal;
        }
    }
}
