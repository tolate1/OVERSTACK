using System;
using System.Linq;

namespace Overstack {
    // Native simulation. Distances are original pixels / 50. Attack patterns
    // are a first-pass native translation, not exact animation/boss parity.
    public static class CombatSimulation {
        static float Dist(Expedition r,EnemyState e)=>CombatRules.Distance(r.x,r.z,e.x,e.z);
        static int N(Expedition r,string id)=>r.Stacks(id);
        static float Clamp(float x,float min,float max)=>Math.Max(min,Math.Min(max,x));
        static EnemyState Target(Expedition r,float radius)=>CombatRules.Targets(r,r.x,r.z,radius,1).FirstOrDefault();
        static void Beam(CombatRules.Effect fx,float x,float z,EnemyState e,string kind)=>fx?.Invoke(x,z,e.x,e.z,kind);
        static void Fire(Expedition r,EnemyState e,float angle,float speed,float damage,float radius=.13f){
            if(r.projectiles.Count>=100)return;
            r.projectiles.Add(new ProjectileState{x=e.x,z=e.z,vx=(float)Math.Cos(angle)*speed,vz=(float)Math.Sin(angle)*speed,damage=damage,life=3.5f,radius=radius});
        }
        static void Attack(Expedition r,EnemyState e,CombatRules.Effect fx){
            var d=CombatRules.Enemies[e.kind];float damage=d.damage*(float)Math.Pow(CombatRules.Difficulty(r),.65)*(e.bossIndex>=10?.69f:1);
            float dx=e.aimX-e.x,dz=e.aimZ-e.z,angle=(float)Math.Atan2(dz,dx),length=Math.Max(.001f,CombatRules.Distance(e.x,e.z,e.aimX,e.aimZ));
            if(e.kind=="mite"||e.kind=="interceptor"||e.kind=="chameleon"){
                if(Dist(r,e)<.72f)CombatRules.Hurt(r,damage,fx);
            }else if(e.kind=="ram"){
                float endX=Clamp(e.x+dx/length*2.35f,-3.3f,3.3f),endZ=Clamp(e.z+dz/length*2.35f,-4.8f,4.8f);
                float lx=endX-e.x,lz=endZ-e.z,den=Math.Max(.0001f,lx*lx+lz*lz),t=Clamp(((r.x-e.x)*lx+(r.z-e.z)*lz)/den,0,1);
                if(CombatRules.Distance(r.x,r.z,e.x+lx*t,e.z+lz*t)<.44f)CombatRules.Hurt(r,damage,fx);
                fx?.Invoke(e.x,e.z,endX,endZ,"ram");e.x=endX;e.z=endZ;
            }else if(e.kind=="mortar"){
                fx?.Invoke(e.aimX,e.aimZ,e.aimX,e.aimZ,"mortar");
                if(CombatRules.Distance(r.x,r.z,e.aimX,e.aimZ)<.82f)CombatRules.Hurt(r,damage,fx);
            }else if(e.kind=="sniper"||e.kind=="turret"){
                float px=r.x-e.x,pz=r.z-e.z;
                if((px*dx+pz*dz)/length>0&&Math.Abs(px*dz-pz*dx)/length<.25f)CombatRules.Hurt(r,damage,fx);
                fx?.Invoke(e.x,e.z,e.x+dx/length*9,e.z+dz/length*9,"enemy");
            }else if(e.kind=="repair"){
                var target=r.enemies.Where(o=>o!=e&&o.hp>0&&o.hp<o.maxHp&&CombatRules.Distance(e.x,e.z,o.x,o.z)<2.6f).OrderBy(o=>o.hp/o.maxHp).FirstOrDefault();
                if(target!=null&&e.charges>0){target.hp=Math.Min(target.maxHp,target.hp+target.maxHp*.18f);e.charges--;Beam(fx,e.x,e.z,target,"heal");}
                else Fire(r,e,angle,3.6f,damage);
            }else if(e.kind=="engineer"&&e.charges>1&&r.enemies.Count(o=>o.kind=="turret"&&o.hp>0)<4){
                e.charges--;CombatRules.Spawn(r,"turret",Clamp(e.x+.55f,-3.3f,3.3f),e.z);
            }else if(e.kind=="boss"){
                // Distinct pattern families derived from existing boss indices.
                // Exact 12 bespoke boss sequences remain to be ported.
                int style=e.bossIndex%4;
                if(style==0){for(int i=0;i<9;i++)Fire(r,e,angle+i*(float)(Math.PI*2/9),2.65f,damage*.65f);}
                else if(style==1){for(int i=-2;i<=2;i++)Fire(r,e,angle+i*.20f,3.8f,damage*.72f);}
                else if(style==2){fx?.Invoke(e.aimX,e.aimZ,e.aimX,e.aimZ,"mortar");if(CombatRules.Distance(r.x,r.z,e.aimX,e.aimZ)<1.12f)CombatRules.Hurt(r,damage,fx);for(int i=-1;i<=1;i++)Fire(r,e,angle+i*.35f,3.2f,damage*.65f);}
                else{for(int i=0;i<12;i++)Fire(r,e,angle+i*(float)(Math.PI*2/12),3.0f,damage*.60f);}
            }else Fire(r,e,angle,3.6f,damage);
        }
        static void EnemyTick(Expedition r,EnemyState e,float dt,CombatRules.Effect fx){
            if(e.hp<=0)return;var def=CombatRules.Enemies[e.kind];
            e.slow=Math.Max(0,e.slow-dt);
            if(e.wind>0){e.wind-=dt;if(e.wind<=0){e.wind=0;Attack(r,e,fx);e.attack=e.kind=="boss"?1.5f:e.kind=="sniper"?2.4f:e.kind=="mortar"?2.1f:e.kind=="ram"?1.65f:1.15f;}return;}
            float dist=Dist(r,e),dx=r.x-e.x,dz=r.z-e.z;
            float range=e.kind=="mite"?.54f:e.kind=="ram"?1.9f:e.kind=="interceptor"?.66f:e.kind=="chameleon"?.9f:e.kind=="boss"?2.45f:e.kind=="mortar"||e.kind=="sniper"?3.6f:2.5f;
            float speed=def.speed/50f*(e.kind=="mite"?1.55f:e.kind=="ram"?1.18f:e.kind=="dart"?1.12f:1)*Math.Min(1.35f,(float)Math.Pow(CombatRules.Difficulty(r),.15))*(e.slow>0?.6f:1);
            if(dist>range&&dist>.001f){e.x=Clamp(e.x+dx/dist*speed*dt,-3.3f,3.3f);e.z=Clamp(e.z+dz/dist*speed*dt,-4.8f,4.8f);}
            else if(dist<range*.60f&&e.kind!="ram"&&e.kind!="mite"&&e.kind!="interceptor"&&e.kind!="chameleon"&&dist>.001f){e.x=Clamp(e.x-dx/dist*speed*.45f*dt,-3.3f,3.3f);e.z=Clamp(e.z-dz/dist*speed*.45f*dt,-4.8f,4.8f);}
            e.attack-=dt;
            if(e.attack<=0&&dist<=range+.22f){e.aimX=r.x;e.aimZ=r.z;e.wind=e.kind=="boss"?.85f:e.kind=="mortar"?.78f:e.kind=="sniper"?.65f:e.kind=="ram"?.48f:.28f;}
        }
        public static void Dash(Expedition r,CombatRules.Effect fx){
            if(r.dashClock>0||r.hp<=0)return;
            float ox=r.x,oz=r.z;r.x=Clamp(r.x+r.facingX*1.76f,-3.35f,3.35f);r.z=Clamp(r.z+r.facingZ*1.76f,-4.85f,4.85f);
            r.dashClock=CombatRules.DashCooldown(r);r.invulnerability=.40f;fx?.Invoke(ox,oz,r.x,r.z,"dash");
            if(CombatRules.Pair(r,"orbit","stride")&&Target(r,2)!=null)r.orbitClock=0;
            if(N(r,"pulse")>0)foreach(var e in CombatRules.Targets(r,r.x,r.z,1.7f,30)){Beam(fx,r.x,r.z,e,"pulse");CombatRules.Hit(r,e,.8f*CombatRules.Damage(r)*N(r,"pulse"),"pulse",fx,1);}
        }
        public static void Tick(Expedition r,float dt,CombatRules.Effect fx){
            CombatRules.Initialize(r);
            r.elapsed+=dt;r.roomTime+=dt;r.invulnerability=Math.Max(0,r.invulnerability-dt);r.surge=Math.Max(0,r.surge-dt);r.shotClock-=dt;r.weaponClock-=dt;
            r.orbitClock-=dt;r.medicClock-=dt;r.lanceClock-=dt;r.rocketClock-=dt;r.reflectClock-=dt;r.inverterClock-=dt;
            float damage=CombatRules.Damage(r);var target=Target(r,3.44f);
            if(target!=null&&r.shotClock<=0){
                bool critical=CombatRules.RandomCombat(r)<Math.Min(1,.05+.07*N(r,"lens"));float amount=damage*(critical?2:1);
                if(N(r,"focus")>0){if(r.focusId!=target.id){r.focusId=target.id;r.focusHits=0;}if(++r.focusHits>=3){r.focusHits=0;amount*=1+.6f*N(r,"focus");if(CombatRules.Pair(r,"focus","spark")){var o=CombatRules.Targets(r,target.x,target.z,2.2f,1,target).FirstOrDefault();if(o!=null){Beam(fx,target.x,target.z,o,"spark");CombatRules.Hit(r,o,.45f*damage,"spark",fx,1);}}}}
                Beam(fx,r.x,r.z,target,critical?"crit":"shot");CombatRules.Hit(r,target,amount,"shot",fx);
                r.shotClock=1/CombatRules.Rate(r);
            }
            var gunTarget=Target(r,4.6f);
            if(gunTarget!=null&&r.weapon!="pulse"&&r.weaponClock<=0){
                if(r.weapon=="rail"){
                    Beam(fx,r.x,r.z,gunTarget,"rail");CombatRules.Hit(r,gunTarget,damage*4,"weapon",fx);
                    float dx=gunTarget.x-r.x,dz=gunTarget.z-r.z,l=Math.Max(.001f,Dist(r,gunTarget));
                    foreach(var e in r.enemies.Where(e=>e!=gunTarget&&e.hp>0).ToArray()){float x=e.x-r.x,z=e.z-r.z;if((x*dx+z*dz)/l>0&&Math.Abs(x*dz-z*dx)/l<.36f)CombatRules.Hit(r,e,damage*2,"weapon",fx,1);}
                }else{float x=r.x,z=r.z;foreach(var e in CombatRules.Targets(r,r.x,r.z,4.6f,3)){Beam(fx,x,z,e,"tesla");CombatRules.Hit(r,e,damage*1.5f,"weapon",fx);x=e.x;z=e.z;}}
                r.weaponClock=r.weapon=="tesla"?6:5;
            }
            var orb=Target(r,2);if(N(r,"orbit")>0&&orb!=null&&r.orbitClock<=0){Beam(fx,r.x,r.z,orb,"orbit");CombatRules.Hit(r,orb,.55f*damage*N(r,"orbit"),"orbit",fx,1);r.orbitClock=1.5f;}
            if(N(r,"medic")>0&&r.medicClock<=0&&r.hp<CombatRules.MaxHp(r)){r.hp=Math.Min(CombatRules.MaxHp(r),r.hp+CombatRules.MaxHp(r)*.03f*N(r,"medic"));r.medicClock=8;fx?.Invoke(r.x,r.z,r.x,r.z,"heal");}
            var lance=Target(r,4.4f);
            if(N(r,"lance")>0&&lance!=null&&r.lanceClock<=0){
                float dx=lance.x-r.x,dz=lance.z-r.z,l=Math.Max(.001f,Dist(r,lance));
                fx?.Invoke(r.x,r.z,r.x+dx/l*4.4f,r.z+dz/l*4.4f,"rail");
                foreach(var e in r.enemies.Where(e=>e.hp>0).Where(e=>{float x=e.x-r.x,z=e.z-r.z,t=(x*dx+z*dz)/l;return t>0&&t<4.4f&&Math.Abs(x*dz-z*dx)/l<.35f;}).OrderBy(e=>Dist(r,e)).Take(3).ToArray())CombatRules.Hit(r,e,damage*1.4f*N(r,"lance"),"lance",fx,1);
                r.lanceClock=4.5f;
            }
            var rocket=Target(r,3.44f);if(N(r,"rocket")>0&&rocket!=null&&r.rocketClock<=0){
                fx?.Invoke(r.x,r.z,rocket.x,rocket.z,"rocket");foreach(var e in CombatRules.Targets(r,rocket.x,rocket.z,.98f,30))CombatRules.Hit(r,e,1.1f*damage*N(r,"rocket"),"rocket",fx,1);r.rocketClock=5;
            }
            foreach(var e in r.enemies.ToArray())EnemyTick(r,e,dt,fx);
            // Separate actors without frame-dependent overlap or clipping.
            for(int i=0;i<r.enemies.Count;i++)for(int j=i+1;j<r.enemies.Count;j++){
                var a=r.enemies[i];var b=r.enemies[j];if(a.hp<=0||b.hp<=0||a.kind=="boss"||b.kind=="boss"||a.kind=="turret"||b.kind=="turret")continue;
                float dx=b.x-a.x,dz=b.z-a.z,l=CombatRules.Distance(a.x,a.z,b.x,b.z),gap=(CombatRules.Enemies[a.kind].radius+CombatRules.Enemies[b.kind].radius+3)/50;
                if(l>.001f&&l<gap){float push=Math.Min((gap-l)*.5f,.7f*dt);a.x=Clamp(a.x-dx/l*push,-3.3f,3.3f);a.z=Clamp(a.z-dz/l*push,-4.8f,4.8f);b.x=Clamp(b.x+dx/l*push,-3.3f,3.3f);b.z=Clamp(b.z+dz/l*push,-4.8f,4.8f);}
            }
            foreach(var p in r.projectiles){
                float oldX=p.x,oldZ=p.z;p.x+=p.vx*dt;p.z+=p.vz*dt;p.life-=dt;
                float dx=p.x-oldX,dz=p.z-oldZ,den=Math.Max(.00001f,dx*dx+dz*dz),t=Clamp(((r.x-oldX)*dx+(r.z-oldZ)*dz)/den,0,1);
                if(CombatRules.Distance(r.x,r.z,oldX+t*dx,oldZ+t*dz)<.28f+p.radius){
                    p.life=0;
                    if(r.invulnerability<=0&&N(r,"reflect")>0&&r.reflectClock<=0){r.reflectClock=Math.Max(3,(8-1.25f*(N(r,"reflect")-1))*(N(r,"shell")>0?.75f:1));var e=Target(r,3.44f);if(e!=null){Beam(fx,r.x,r.z,e,"reflect");CombatRules.Hit(r,e,.8f*damage,"reflect",fx,1);}}
                    else CombatRules.Hurt(r,p.damage,fx);
                }
            }
            r.projectiles.RemoveAll(p=>p.life<=0||Math.Abs(p.x)>3.8f||Math.Abs(p.z)>5.5f);r.enemies.RemoveAll(e=>e.hp<=0);
            if(r.hp>0&&r.phase=="combat")CombatRules.Arrivals(r);
        }
    }
}
