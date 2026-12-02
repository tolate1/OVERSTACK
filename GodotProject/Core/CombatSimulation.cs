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
        static void EnemyTick(Expedition r,EnemyState e,float dt,CombatRules.Effect fx){
            if(e.hp<=0)return;
            if(e.kind=="sniper"||e.kind=="repair"||e.kind=="interceptor"){TickTacticalEnemy(r,e,dt,fx);return;}
            if(e.kind=="ram"){TickRam(r,e,dt,fx);return;}
            if(e.kind=="dart"){TickDart(r,e,dt,fx);return;}
            if(e.kind=="mite"||e.kind=="splitter"){TickContactEnemy(r,e,dt,fx);return;}
            if(e.kind=="mortar"){if(e.cryo)CryoTick(r,e,dt,fx);else TickMortar(r,e,dt,fx);return;}
            if(e.kind=="boss"){BossTactics.Tick(r,e,dt,fx);return;}
            if(e.kind=="engineer"||e.kind=="turret"||e.kind=="chameleon")TickDeploymentEnemy(r,e,dt,fx);
        }
        // Source enemy421. Pending deployment is visual only, does not reserve
        // a real turret slot; enforce both caps again at completion.
        public static void TickDeploymentEnemy(Expedition r,EnemyState e,float dt,CombatRules.Effect fx){
            if(r.phase!="combat"||r.hp<=0||e.hp<=0||dt<0||(e.kind!="engineer"&&e.kind!="turret"&&e.kind!="chameleon"))return;
            bool engineer=e.kind=="engineer",turret=e.kind=="turret";
            e.attack-=dt;e.slow=Math.Max(0,e.slow-dt);
            if(e.wind>0){
                e.wind=Math.Max(0,e.wind-dt);if(e.wind>0)return;
                e.attack=turret?2.45f:engineer?2.8f:2.1f;
                string pattern=e.attackPattern??(engineer?"repairShot":turret?"turret421":"ambush421");
                e.attackPattern=pattern;
                if(pattern=="deploy421"){
                    if(e.deployed<2&&r.enemies.Count(t=>t.kind=="turret"&&t.hp>0)<4){
                        var t=CombatRules.Spawn(r,"turret",e.aimX,e.aimZ,encounterModifiers:false);t.attack=1.35f;e.deployed++;
                        fx?.Invoke(t.x,t.z,t.x,t.z,"turret-deploy");
                    }
                    return;
                }
                if(pattern=="turret421"||pattern=="ambush421"){
                    var zone=TacticalEnemyZones(e).Single();
                    bool hit=TacticalEnemyHit(zone,r.x,r.z,.16f);
                    if(pattern=="ambush421"){
                        e.cloaked=true;fx?.Invoke(zone.x,zone.z,zone.outer,0,"ambush-impact");
                    }else fx?.Invoke(zone.x,zone.z,zone.x+(float)Math.Cos(zone.angle)*zone.length,zone.z+(float)Math.Sin(zone.angle)*zone.length,"turret-impact");
                    if(hit)CombatRules.Hurt(r,EnemyDamage(r,e),fx);
                    return;
                }
                float a=(float)Math.Atan2(e.aimZ-e.z,e.aimX-e.x);
                if(r.projectiles.Count<100)r.projectiles.Add(new ProjectileState{x=e.x,z=e.z,vx=(float)Math.Cos(a)*3.6f,vz=(float)Math.Sin(a)*3.6f,life=3,damage=EnemyDamage(r,e),source="engineer"});
                return;
            }
            float d=Dist(r,e),dx=(r.x-e.x)/Math.Max(d,.02f),dz=(r.z-e.z)/Math.Max(d,.02f),speed=EnemyMoveSpeed(r,e);
            if(!turret){
                float desired=engineer?2.5f:1.44f,sign=d>desired?1:engineer&&d<1.6f?-.55f:0;
                e.x=Clamp(e.x+dx*speed*dt*sign,-3.24f,3.24f);
                e.z=Clamp(e.z+dz*speed*dt*sign,-4.84f,4.84f);
            }
            if(e.attack>0)return;
            if(!engineer&&!turret&&d>2.9f){e.cloaked=true;return;}
            if(turret&&d>3.3f)return;
            e.aimX=r.x;e.aimZ=r.z;e.cloaked=false;e.sequence++;
            if(engineer&&e.deployed<2&&r.enemies.Count(t=>t.kind=="turret"&&t.hp>0)<4){
                e.attackPattern="deploy421";int side=e.deployed%2==0?1:-1;
                e.aimX=Clamp(e.x-dz*.96f*side,-3.16f,3.16f);
                e.aimZ=Clamp(e.z+dx*.96f*side,-4.76f,4.76f);e.windTotal=1.1f;
            }else if(engineer){e.attackPattern="repairShot";e.windTotal=.75f;}
            else if(turret){e.attackPattern="turret421";e.windTotal=.95f;}
            else{e.attackPattern="ambush421";e.windTotal=1.05f;e.aimX=Clamp(r.x,-3.24f,3.24f);e.aimZ=Clamp(r.z,-4.84f,4.84f);}
            e.wind=e.windTotal;
        }
        // Source 000.part tacticalZones/tacticalTick. Share warning and impact
        // geometry, but use source lane end tests (padding only across lane).
        public static AttackZone[] TacticalEnemyZones(EnemyState e){
            float a=(float)Math.Atan2(e.aimZ-e.z,e.aimX-e.x),dx=(float)Math.Cos(a),dz=(float)Math.Sin(a);
            if(e.attackPattern=="ambush421")return new[]{new AttackZone{kind="disk",x=e.aimX,z=e.aimZ,outer=.64f}};
            if(e.attackPattern=="turret421")return new[]{new AttackZone{kind="lane",x=e.x,z=e.z,angle=a,length=3.3f,half=.16f}};
            if(e.attackPattern=="rail")return new[]{new AttackZone{kind="lane",x=e.x,z=e.z,angle=a,length=(float)Math.Sqrt(7.2*7.2+10.4*10.4),half=.24f}};
            if(e.attackPattern=="intercept"){
                float lx=Math.Abs(dx)<.001f?float.PositiveInfinity:((dx>0?3.28f:-3.28f)-e.x)/dx;
                float lz=Math.Abs(dz)<.001f?float.PositiveInfinity:((dz>0?4.88f:-4.88f)-e.z)/dz;
                return new[]{new AttackZone{kind="lane",x=e.x,z=e.z,angle=a,length=Math.Max(0,Math.Min(2.9f,Math.Min(lx,lz))),half=.24f}};
            }
            return Array.Empty<AttackZone>();
        }
        public static bool TacticalEnemyHit(AttackZone z,float x,float pz,float padding){
            if(z.kind=="disk")return CombatRules.Distance(x,pz,z.x,z.z)<z.outer+padding;
            float dx=x-z.x,dz=pz-z.z,c=(float)Math.Cos(z.angle),s=(float)Math.Sin(z.angle);
            float along=dx*c+dz*s,across=-dx*s+dz*c;
            return along>=0&&along<=z.length&&Math.Abs(across)<z.half+padding;
        }
        public static void TickTacticalEnemy(Expedition r,EnemyState e,float dt,CombatRules.Effect fx){
            if(r.phase!="combat"||r.hp<=0||e.hp<=0||dt<0||(e.kind!="sniper"&&e.kind!="repair"&&e.kind!="interceptor"))return;
            bool repair=e.kind=="repair",intercept=e.kind=="interceptor";
            e.attack-=dt;e.slow=Math.Max(0,e.slow-dt);
            if(e.wind>0){
                e.wind=Math.Max(0,e.wind-dt);if(e.wind>0)return;
                e.attack=repair?2.8f:intercept?2f:2.2f;
                // Old saves lack a pattern; infer the attack, never retarget an
                // already committed repair beam to another ally on load.
                string pattern=e.attackPattern??(repair?"repairShot":intercept?"intercept":"rail");
                e.attackPattern=pattern;
                if(pattern=="repair"){
                    var target=r.enemies.FirstOrDefault(t=>t.id==e.repairTargetId&&t.hp>0);
                    if(target!=null&&CombatRules.Distance(e.x,e.z,target.x,target.z)<=3.1f&&e.charges>0){
                        float healed=Math.Min(target.maxHp-target.hp,Math.Min(target.maxHp*.12f,16*CombatRules.Difficulty(r)));
                        target.hp+=Math.Max(0,healed);e.charges--;
                        fx?.Invoke(e.x,e.z,target.x,target.z,"enemy-repair");
                    }
                    e.repairTargetId=0;return;
                }
                if(pattern=="repairShot"){
                    float angle=(float)Math.Atan2(e.aimZ-e.z,e.aimX-e.x);
                    if(r.projectiles.Count<100)r.projectiles.Add(new ProjectileState{x=e.x,z=e.z,vx=(float)Math.Cos(angle)*3.6f,vz=(float)Math.Sin(angle)*3.6f,life=3,damage=EnemyDamage(r,e),source="repair"});
                    return;
                }
                foreach(var zone in TacticalEnemyZones(e)){
                    bool hit=TacticalEnemyHit(zone,r.x,r.z,.16f);
                    float x=zone.x+(float)Math.Cos(zone.angle)*zone.length,z=zone.z+(float)Math.Sin(zone.angle)*zone.length;
                    fx?.Invoke(zone.x,zone.z,x,z,intercept?"interceptor-impact":"sniper-impact");
                    if(intercept){e.x=Clamp(x,-3.28f,3.28f);e.z=Clamp(z,-4.88f,4.88f);}
                    if(hit)CombatRules.Hurt(r,EnemyDamage(r,e),fx);
                }
                return;
            }
            var ally=repair&&e.charges>0?r.enemies.Where(t=>t!=e&&t.kind!="repair"&&t.hp>0&&t.hp<t.maxHp*.92f&&CombatRules.Distance(e.x,e.z,t.x,t.z)<3.1f)
                .OrderBy(t=>t.hp/t.maxHp).ThenBy(t=>t.id).FirstOrDefault():null;
            float d=Dist(r,e),desired=intercept?1.96f:repair?2.2f:2.9f;
            float speed=EnemyMoveSpeed(r,e),factor=d>desired?1:d<desired-.8f?-.65f:0;
            e.x=Clamp(e.x+(r.x-e.x)/Math.Max(d,.02f)*speed*dt*factor,-3.24f,3.24f);
            e.z=Clamp(e.z+(r.z-e.z)/Math.Max(d,.02f)*speed*dt*factor,-4.84f,4.84f);
            if(e.attack<=0&&(ally!=null||d<(intercept?2.8f:4.9f))){
                e.attackPattern=intercept?"intercept":repair?(ally!=null?"repair":"repairShot"):"rail";
                e.wind=e.windTotal=intercept?.8f:repair?.9f:1.15f;
                e.aimX=ally?.x??r.x;e.aimZ=ally?.z??r.z;e.repairTargetId=ally?.id??0;e.sequence++;
            }
        }
        public const float RamWind=.8f,RamCharge=.54f,RamSpeed=5.2f;
        public const float MortarWind=1.05f,MortarRadius=.86f;
        static float EnemyMoveSpeed(Expedition r,EnemyState e)=>CombatRules.EnemyMoveSpeed(r,e);
        static float EnemyDamage(Expedition r,EnemyState e)=>CombatRules.EnemyDamage(r,e);
        // Source enemyTickCore420: locked direction, continuous charge, at
        // most one collision per charge even if invulnerability blocked it.
        public static void TickRam(Expedition r,EnemyState e,float dt,CombatRules.Effect fx){
            if(r.phase!="combat"||r.hp<=0||e.kind!="ram"||e.hp<=0||dt<0)return;
            e.attack-=dt;e.slow=Math.Max(0,e.slow-dt);
            if(e.wind>0){
                e.wind=Math.Max(0,e.wind-dt);
                if(e.wind<=0){
                    float dx=e.aimX-e.x,dz=e.aimZ-e.z,len=CombatRules.Distance(e.x,e.z,e.aimX,e.aimZ);
                    float den=len>.000001f?len:1f;
                    e.chargeVX=dx/den*RamSpeed;e.chargeVZ=dz/den*RamSpeed;
                    e.chargeTime=RamCharge;e.chargeHit=false;
                    fx?.Invoke(e.x,e.z,CombatRules.EnemyRadius(e),(float)Math.Atan2(dz,dx),"feel-ram-fire");
                    fx?.Invoke(e.x,e.z,e.x+e.chargeVX*RamCharge,e.z+e.chargeVZ*RamCharge,"ram-launch");
                }
                return;
            }
            if(e.chargeTime>0){
                e.chargeTime=Math.Max(0,e.chargeTime-dt);
                e.x=Clamp(e.x+e.chargeVX*dt,-3.28f,3.28f);e.z=Clamp(e.z+e.chargeVZ*dt,-4.88f,4.88f);
                if(!e.chargeHit&&Dist(r,e)<(CombatRules.EnemyRadius(e)+12)/50){
                    e.chargeHit=true;CombatRules.Hurt(r,EnemyDamage(r,e),fx);
                }
                if(e.chargeTime<=0){e.attack=e.role=="elite"?1.65f:2.5f;e.chargeVX=e.chargeVZ=0;}
                return;
            }
            float d=Dist(r,e),speed=EnemyMoveSpeed(r,e);
            if(d>1.5f){e.x+=(r.x-e.x)/Math.Max(d,.02f)*speed*dt;e.z+=(r.z-e.z)/Math.Max(d,.02f)*speed*dt;}
            if(e.attack<=0&&d<3.3f){e.wind=e.windTotal=RamWind;e.aimX=r.x;e.aimZ=r.z;}
        }
        // Original enemyTickCore420 dart: fixed aim, 230px/s, three-second
        // projectile lifetime, 100 live projectile cap and crossfire strafe.
        public static void TickDart(Expedition r,EnemyState e,float dt,CombatRules.Effect fx){
            if(r.phase!="combat"||r.hp<=0||e.kind!="dart"||e.hp<=0||dt<0)return;
            e.attack-=dt;e.slow=Math.Max(0,e.slow-dt);
            if(e.wind>0){
                e.wind=Math.Max(0,e.wind-dt);
                if(e.wind<=0){
                    float dx=e.aimX-e.x,dz=e.aimZ-e.z,len=CombatRules.Distance(e.x,e.z,e.aimX,e.aimZ);
                    float den=len>.000001f?len:1f;
                    if(r.projectiles.Count<100)r.projectiles.Add(new ProjectileState{x=e.x,z=e.z,vx=dx/den*4.6f,vz=dz/den*4.6f,life=3,damage=EnemyDamage(r,e),source="dart"});
                    fx?.Invoke(e.x,e.z,CombatRules.EnemyRadius(e),(float)Math.Atan2(dz,dx),"feel-enemy-fire");
                    fx?.Invoke(e.x,e.z,e.aimX,e.aimZ,"dart-launch");
                    e.attack=e.role=="strafe"?1.35f:1.65f;
                }
                return;
            }
            float d=Dist(r,e),speed=EnemyMoveSpeed(r,e);
            float dx0=(r.x-e.x)/Math.Max(d,.02f),dz0=(r.z-e.z)/Math.Max(d,.02f);
            if(d>2.6f){e.x+=dx0*speed*dt;e.z+=dz0*speed*dt;}
            else if(d<1.6f){e.x=Clamp(e.x-dx0*speed*dt,-3.28f,3.28f);e.z=Clamp(e.z-dz0*speed*dt,-4.88f,4.88f);}
            else if(e.role=="strafe"){
                int side=e.id%2!=0?1:-1;
                e.x=Clamp(e.x-dz0*speed*dt*side*.8f,-3.28f,3.28f);
                e.z=Clamp(e.z+dx0*speed*dt*side*.8f,-4.88f,4.88f);
            }
            if(e.attack<=0&&d<4.6f){e.wind=e.windTotal=.65f;e.aimX=r.x;e.aimZ=r.z;}
        }
        // Source contact enemies attack immediately once within body-radius
        // padding; splitter is melee, never a generic ranged shooter.
        public static void TickContactEnemy(Expedition r,EnemyState e,float dt,CombatRules.Effect fx){
            if(r.phase!="combat"||r.hp<=0||e.hp<=0||dt<0||(e.kind!="mite"&&e.kind!="splitter"))return;
            e.attack-=dt;e.slow=Math.Max(0,e.slow-dt);e.wind=0;
            float d=Dist(r,e),radius=CombatRules.EnemyRadius(e),speed=EnemyMoveSpeed(r,e);
            if(d>(radius+10)/50){
                e.x+=(r.x-e.x)/Math.Max(d,.02f)*speed*dt;e.z+=(r.z-e.z)/Math.Max(d,.02f)*speed*dt;
            }
            if(d<(radius+13)/50&&e.attack<=0){CombatRules.Hurt(r,EnemyDamage(r,e),fx);e.attack=1.05f;}
        }
        // Source mortarTick: static committed impact point, midrange retreat,
        // 43px disk + 8px player padding, 2.65s recovery.
        public static void TickMortar(Expedition r,EnemyState e,float dt,CombatRules.Effect fx){
            if(r.phase!="combat"||r.hp<=0||e.kind!="mortar"||e.cryo||e.hp<=0||dt<0)return;
            e.attack-=dt;e.slow=Math.Max(0,e.slow-dt);
            if(e.wind>0){
                e.wind=Math.Max(0,e.wind-dt);
                if(e.wind<=0){
                    fx?.Invoke(e.aimX,e.aimZ,20,0,"feel-ram-fire");
                    fx?.Invoke(e.aimX,e.aimZ,MortarRadius,0,"mortar-impact");
                    if(CombatRules.Distance(r.x,r.z,e.aimX,e.aimZ)<MortarRadius+.16f)CombatRules.Hurt(r,EnemyDamage(r,e),fx);
                    e.attack=2.65f;
                }
                return;
            }
            float d=Dist(r,e),speed=EnemyMoveSpeed(r,e),factor=d>2.96f?1:d<1.9f?-.55f:0;
            e.x=Clamp(e.x+(r.x-e.x)/Math.Max(d,.02f)*speed*dt*factor,-3.24f,3.24f);
            e.z=Clamp(e.z+(r.z-e.z)/Math.Max(d,.02f)*speed*dt*factor,-4.84f,4.84f);
            if(e.attack<=0&&d<4.4f){e.wind=e.windTotal=MortarWind;e.aimX=r.x;e.aimZ=r.z;}
        }
        // Original cryo462: 1.35s wind-up, annulus 24..58 source pixels,
        // 8px player padding, 3.1s recovery and 148px stand-off.
        public static AttackZone CryoZone(EnemyState e)=>new AttackZone{kind="annulus",x=e.aimX,z=e.aimZ,inner=.48f,outer=1.16f};
        static void CryoTick(Expedition r,EnemyState e,float dt,CombatRules.Effect fx){
            e.slow=Math.Max(0,e.slow-dt);
            if(e.wind>0){
                e.wind=Math.Max(0,e.wind-dt);
                if(e.wind<=0){
                    fx?.Invoke(e.aimX,e.aimZ,1.16f,.48f,"cryo-ring");
                    if(CryoZone(e).Hits(r.x,r.z,.16f))CombatRules.Hurt(r,EnemyDamage(r,e),fx);
                    e.attack=3.1f;
                }
                return;
            }
            float d=Dist(r,e);
            if(d>2.96f){
                float speed=EnemyMoveSpeed(r,e);
                e.x=Clamp(e.x+(r.x-e.x)/d*speed*dt,-3.24f,3.24f);e.z=Clamp(e.z+(r.z-e.z)/d*speed*dt,-4.84f,4.84f);
            }
            e.attack-=dt;
            if(e.attack<=0&&d<4.4f){e.wind=e.windTotal=1.35f;e.aimX=Clamp(r.x,-2.44f,2.44f);e.aimZ=Clamp(r.z,-4.04f,4.04f);}
        }
        static float Closest(float x,float z,ProjectileState p,float window){
            float vv=p.vx*p.vx+p.vz*p.vz,t=vv<=.0001f?0:Clamp(((x-p.x)*p.vx+(z-p.z)*p.vz)/vv,0,Math.Min(window,p.life));
            return CombatRules.Distance(x,z,p.x+p.vx*t,p.z+p.vz*t);
        }
        static bool Precise(Expedition r,float ox,float oz){
            if(r.invulnerability>0||CombatRules.Distance(ox,oz,r.x,r.z)<.7f)return false;
            if(r.projectiles.Any(p=>p.life>0&&Closest(ox,oz,p,.2f)<.28f&&Closest(r.x,r.z,p,.4f)>.38f))return true;
            foreach(var e in r.enemies.Where(e=>e.hp>0&&e.kind=="ram"&&e.chargeTime>0&&!e.chargeHit)){
                var threat=new ProjectileState{x=e.x,z=e.z,vx=e.chargeVX,vz=e.chargeVZ,life=e.chargeTime};
                float radius=(CombatRules.EnemyRadius(e)+12)/50;
                if(Closest(ox,oz,threat,.2f)<radius&&Closest(r.x,r.z,threat,.4f)>radius+.1f)return true;
            }
            if(r.enemies.Any(e=>e.hp>0&&e.wind>0&&e.wind<=.30f&&(e.kind=="sniper"||e.kind=="interceptor"||e.kind=="turret"||e.kind=="chameleon")&&
                TacticalEnemyZones(e).Any(z=>TacticalEnemyHit(z,ox,oz,.16f))&&!TacticalEnemyZones(e).Any(z=>TacticalEnemyHit(z,r.x,r.z,.26f))))return true;
            if(r.enemies.Any(e=>e.hp>0&&e.kind=="boss"&&e.wind>0&&e.wind<=.30f&&e.attackPattern!="volley"&&BossTactics.Zones(r,e).Any(zone=>BossTactics.Hits(zone,ox,oz,.16f))&&!BossTactics.Zones(r,e).Any(zone=>BossTactics.Hits(zone,r.x,r.z,.26f))))return true;
            return r.enemies.Any(e=>e.hp>0&&e.wind>0&&e.wind<=.30f&&e.kind=="mortar"&&(e.cryo?CryoZone(e).Hits(ox,oz,.16f)&&!CryoZone(e).Hits(r.x,r.z,.26f):CombatRules.Distance(ox,oz,e.aimX,e.aimZ)<1.02f&&CombatRules.Distance(r.x,r.z,e.aimX,e.aimZ)>1.12f));
        }
        public static void Dash(Expedition r,CombatRules.Effect fx){
            if(r.dashClock>0||r.hp<=0)return;
            float ox=r.x,oz=r.z;r.x=Clamp(r.x+r.facingX*1.76f,-3.32f,3.32f);r.z=Clamp(r.z+r.facingZ*1.76f,-4.92f,4.92f);
            bool precise=Precise(r,ox,oz);
            r.dashClock=CombatRules.DashCooldown(r)*(precise&&r.hull=="vector"?.6f:1);r.invulnerability=.40f;fx?.Invoke(ox,oz,r.x,r.z,"dash");
            if(precise){fx?.Invoke(ox,oz,r.x,r.z,"perfect-dodge");r.counterClock=1.6f;r.shotClock=Math.Min(r.shotClock,.08f);if(N(r,"damper")>0&&!r.damperArmed){r.damperArmed=true;fx?.Invoke(r.x,r.z,r.x,r.z,"damper-arm");}}
            if(CombatRules.Distance(ox,oz,r.x,r.z)>=.4f){
                if(N(r,"mine")>0){r.mines.Add(new MineState{x=ox,z=oz});if(r.mines.Count>3)r.mines.RemoveAt(0);}
                if(N(r,"outpost")>0&&r.outpostClock<=0){r.outpost=new OutpostState{x=ox,z=oz,angle=(float)Math.Atan2(r.facingZ,r.facingX)};r.outpostClock=8;}
            }
            if(CombatRules.Pair(r,"orbit","stride")&&r.orbitClock>0&&CombatRules.Distance(ox,oz,r.x,r.z)>=.7f&&CombatRules.Targets(r,r.x,r.z,2,1,includeCloaked:true).Any()){
                r.orbitClock=0;fx?.Invoke(r.x,r.z,0,0,"feel-dash-ready");
            }
            bool boosted=precise&&CombatRules.Pair(r,"pulse","cooler");
            if(N(r,"pulse")>0){
                float radius=boosted?2.3f:1.7f;
                fx?.Invoke(r.x,r.z,radius,boosted?1:0,"pulse-wave");
                foreach(var e in r.enemies.Where(e=>e.hp>0&&CombatRules.Distance(r.x,r.z,e.x,e.z)<radius).ToArray())
                    CombatRules.Hit(r,e,.8f*CombatRules.Damage(r)*N(r,"pulse")*(boosted?1.5f:1),"pulse",fx,coefficient:.30f);
            }
        }
        public static (float x,float z) EscortPosition(Expedition r){
            double angle=r.activeTime*1.65+Math.PI;return (Clamp(r.x-(float)Math.Cos(angle)*.86f,-3.36f,3.36f),Clamp(r.z-(float)Math.Sin(angle)*.86f,-4.96f,4.96f));
        }
        public static (float x,float z) MedicPosition(Expedition r){
            double angle=-r.activeTime*1.1+.65;
            return (Clamp(r.x-(float)Math.Cos(angle)*1.06f,-3.32f,3.32f),Clamp(r.z-(float)Math.Sin(angle)*1.06f,-4.92f,4.92f));
        }
        // Original 4.50/4.51/4.52: single persistent missile; fixed target,
        // impact after .65 active seconds. No combat RNG at launch.
        public const float RocketFlight=.65f;
        public static (float x,float z) RocketPosition(RocketState u,float age,bool visual){
            float q=Clamp(age/RocketFlight,0,1),k=1-Clamp(age/.18f,0,1);
            return (u.x+(u.tx-u.x)*q+(visual?(u.visualX-u.x)*k*k:0),
                    u.z+(u.tz-u.z)*q+(visual?(u.visualZ-u.z)*k*k:0));
        }
        public static void TickRocket(Expedition r,float dt,CombatRules.Effect fx){
            if(r.phase!="combat"||r.hp<=0||N(r,"rocket")==0)return;
            if(r.rocket!=null){
                var u=r.rocket;u.age+=dt;
                if(u.age+1e-6f<RocketFlight)return;
                r.rocket=null;fx?.Invoke(u.tx,u.tz,u.radius,u.angle,"rocket-impact");
                foreach(var e in r.enemies.Where(e=>e.hp>0&&CombatRules.Distance(e.x,e.z,u.tx,u.tz)<=u.radius+CombatRules.EnemyRadius(e)/50).ToArray()){
                    if(e.hp<=0)continue;
                    bool hot=CombatRules.Pair(r,"lance","rocket")&&e.heatUntil>r.activeTime;
                    if(hot){e.heatUntil=0;fx?.Invoke(e.x,e.z,e.x,e.z,"thermal-impact");}
                    CombatRules.Hit(r,e,u.damage*(hot?1.35f:1),"rocket",fx,1);
                }
                return;
            }
            if(r.rocketClock>0)return;
            var target=Target(r,3.44f);if(target==null)return;
            float dx=target.x-r.x,dz=target.z-r.z,len=Math.Max(.001f,Dist(r,target));
            dx/=len;dz/=len;float offset=Math.Min(.24f,len*.5f);
            var uNew=new RocketState{x=r.x+dx*offset-dz*.28f,z=r.z+dz*offset+dx*.28f,tx=target.x,tz=target.z,
                paired=CombatRules.Pair(r,"rocket","blast"),damage=1.1f*CombatRules.Damage(r)*N(r,"rocket")};
            uNew.radius=uNew.paired?1.04f:.76f;uNew.angle=(float)Math.Atan2(uNew.tz-uNew.z,uNew.tx-uNew.x);
            var mount=r.hull switch{"tank"=>(43f,128f),"striker"=>(49f,136f),"vector"=>(48f,114f),"frontier"=>(46f,128f),_=>(50f,126f)};
            float lx=(136-mount.Item1)*19*2.45f/272/50,ly=(mount.Item2-19-136)*19*2.45f/272/50;
            uNew.visualX=r.x-r.facingZ*lx-r.facingX*ly;
            uNew.visualZ=r.z+r.facingX*lx-r.facingZ*ly;
            r.rocket=uNew;r.rocketClock=5;fx?.Invoke(uNew.visualX,uNew.visualZ,uNew.tx,uNew.tz,"rocket-launch");
        }
        // Original lanceAim449 / lanceHits449. Finite segment with each
        // target's actual radius, stable projected-distance ordering.
        public static EnemyState LanceAim(Expedition r)=>Target(r,3.44f);
        public static EnemyState[] LanceHits(Expedition r,float x,float z,float dx,float dz,float length,int limit){
            return r.enemies.Where(e=>e.hp>0&&!CombatRules.Cloaked(r,e))
                .Select(e=>{float ex=e.x-x,ez=e.z-z,t=ex*dx+ez*dz,q=Clamp(t,0,length);
                    return (e,t,hit:t>=0&&CombatRules.Distance(ex,ez,q*dx,q*dz)<=(CombatRules.EnemyRadius(e)+2)/50);})
                .Where(v=>v.hit).OrderBy(v=>v.t).ThenBy(v=>v.e.id).Take(limit).Select(v=>v.e).ToArray();
        }
        public static void TickLance(Expedition r,CombatRules.Effect fx){
            if(r.phase!="combat"||r.hp<=0||N(r,"lance")==0||r.lanceClock>0)return;
            var target=LanceAim(r);if(target==null)return;
            float dx=target.x-r.x,dz=target.z-r.z,len=Dist(r,target);
            float angle=(float)Math.Atan2(dz,dx);dx=(float)Math.Cos(angle);dz=(float)Math.Sin(angle);
            float offset=Math.Min(.24f,len*.5f),x=r.x+dx*offset,z=r.z+dz*offset;
            bool paired=CombatRules.Pair(r,"lance","needle");float length=paired?5f:4.4f;
            var hits=LanceHits(r,x,z,dx,dz,length,paired?4:3);if(hits.Length==0)return;
            r.lanceClock=4.5f;r.lanceLast=r.activeTime;r.lanceAngle=angle;
            fx?.Invoke(x,z,x+dx*length,z+dz*length,"lance");
            float damage=1.4f*CombatRules.Damage(r)*N(r,"lance");
            foreach(var e in hits){
                if(e.hp<=0)continue;
                fx?.Invoke(e.x,e.z,e.x,e.z,"lance-impact");CombatRules.Hit(r,e,damage,"lance",fx,1);
                if(e.hp>0&&CombatRules.Pair(r,"lance","rocket"))e.heatUntil=r.activeTime+3;
            }
        }
        // Original fireLink446: one designation, one consuming shot, no new attack.
        public static bool IsDesignated(Expedition r,EnemyState e)=>r.phase=="combat"&&
            CombatRules.Pair(r,"escort","outpost")&&r.fireLinkId>0&&r.fireLinkId==e.id&&
            r.fireLinkRoom==r.room&&r.activeTime<r.fireLinkUntil&&e.hp>0&&
            !CombatRules.Cloaked(r,e);
        public static void TickAuxiliary(Expedition r,float dt,CombatRules.Effect fx){
            if(r.phase!="combat"||r.hp<=0)return;
            if(r.fireLinkId>0&&(r.fireLinkRoom!=r.room||r.activeTime>=r.fireLinkUntil||
                !r.enemies.Any(e=>e.id==r.fireLinkId&&e.hp>0))){
                r.fireLinkId=0;r.fireLinkRoom=0;r.fireLinkUntil=0;
            }
            float damage=CombatRules.Damage(r);
            if(r.outpost!=null){
                var u=r.outpost;u.life-=dt;u.shot-=dt;
                if(u.life<=0)r.outpost=null;
                else if(u.shot<=0&&N(r,"outpost")>0){
                    var marked=r.enemies.FirstOrDefault(e=>IsDesignated(r,e)&&CombatRules.Distance(e.x,e.z,u.x,u.z)<2.8f);
                    var e=marked??CombatRules.Targets(r,u.x,u.z,2.8f,1).FirstOrDefault();
                    if(e!=null){
                        u.angle=(float)Math.Atan2(e.z-u.z,e.x-u.x);u.last=r.activeTime;
                        u.shot=CombatRules.Pair(r,"outpost","spring")?.8f:1.1f;
                        bool coordinated=marked!=null;
                        if(coordinated){r.fireLinkId=0;r.fireLinkRoom=0;r.fireLinkUntil=0;}
                        Beam(fx,u.x+(float)Math.Cos(u.angle)*.26f,u.z+(float)Math.Sin(u.angle)*.26f,e,coordinated?"fire-link":"outpost");
                        CombatRules.Hit(r,e,.6f*damage*N(r,"outpost")*(coordinated?1.5f:1),"outpost",fx,1);
                    }
                }
            }
            if(N(r,"escort")>0&&r.escortClock<=0){
                var p=EscortPosition(r);var e=CombatRules.Targets(r,p.x,p.z,2.4f,1).FirstOrDefault();
                if(e!=null){
                    r.escortAngle=(float)Math.Atan2(e.z-p.z,e.x-p.x);r.escortLast=r.activeTime;
                    r.escortClock=CombatRules.Pair(r,"escort","orbit")?1.2f:1.8f;
                    Beam(fx,p.x+(float)Math.Cos(r.escortAngle)*.24f,p.z+(float)Math.Sin(r.escortAngle)*.24f,e,"escort");
                    CombatRules.Hit(r,e,.75f*damage*N(r,"escort"),"escort",fx,1);
                    if(e.hp>0&&CombatRules.Pair(r,"escort","outpost")){r.fireLinkId=e.id;r.fireLinkRoom=r.room;r.fireLinkUntil=r.activeTime+2.2f;}
                }
            }
        }
        // Only called from the successful projectile interception branch.
        public static bool ServiceLoop(Expedition r,CombatRules.Effect fx){
            if(r.phase!="combat"||r.hp<=0||!CombatRules.Pair(r,"medic","reflect")||r.medicClock<=0)return false;
            r.medicClock=Math.Max(0,r.medicClock-2);
            var p=MedicPosition(r);fx?.Invoke(r.x,r.z,p.x,p.z,"service-loop");return true;
        }
        // Original focus440: every third shot at the same target, separate
        // arcFocus damage source; a target switch resets the counter.
        public static float FocusMultiplier(Expedition r,EnemyState target,CombatRules.Effect fx){
            if(N(r,"focus")<=0||target==null||target.hp<=0)return 1;
            if(r.focusId!=target.id){r.focusId=target.id;r.focusHits=0;}
            if(++r.focusHits<3)return 1;
            r.focusHits=0;
            Beam(fx,r.x,r.z,target,"focus");
            if(CombatRules.Pair(r,"focus","spark")){
                var o=CombatRules.Targets(r,target.x,target.z,2.2f,1,target,includeCloaked:true).FirstOrDefault();
                if(o!=null){Beam(fx,target.x,target.z,o,"spark");CombatRules.Hit(r,o,.45f*CombatRules.Damage(r),"arcFocus",fx,1);}
            }
            return 1+.6f*N(r,"focus");
        }
        public static void CollectCells(Expedition r,float dt,CombatRules.Effect fx){
            if(r.phase!="combat"||r.hp<=0||dt<0)return;
            foreach(var c in r.cells.ToArray()){
                c.life-=dt;
                float d=CombatRules.Distance(r.x,r.z,c.x,c.z);
                if(d<.86f&&d>0){
                    float amount=Math.Min(d,dt*(1.8f+(.86f-d)*5));
                    c.x+=(r.x-c.x)*amount/d;c.z+=(r.z-c.z)*amount/d;
                    d=CombatRules.Distance(r.x,r.z,c.x,c.z);
                }
                if(d<.36f&&c.life>0){
                    CombatRules.ApplyCell(r,c);r.cells.Remove(c);
                    fx?.Invoke(r.x,r.z,r.x,r.z,"cell-pickup");
                }else if(c.life<=0)r.cells.Remove(c);
            }
        }
        public static void Tick(Expedition r,float dt,CombatRules.Effect fx,Action move=null){
            CombatRules.Initialize(r);
            r.elapsed+=dt;r.activeTime+=dt;r.roomTime+=dt;r.surge=Math.Max(0,r.surge-dt);r.shotClock-=dt;r.weaponClock-=dt;
            r.orbitClock-=dt;r.medicClock-=dt;r.lanceClock-=dt;r.rocketClock-=dt;r.reflectClock-=dt;r.inverterClock-=dt;r.escortClock-=dt;r.outpostClock-=dt;r.counterClock=Math.Max(0,r.counterClock-dt);
            // Freeze legacy enemy spawn scaling before any movement or damage.
            foreach(var e in r.enemies)CombatRules.SpawnDifficulty(r,e);
            float damage=CombatRules.Damage(r);
            // Reference order: orbit, mines, outpost/escort, medic, movement,
            // rocket, lance, main shot, then the native extra weapon slot.
            var orb=CombatRules.Targets(r,r.x,r.z,2,1,includeCloaked:true).FirstOrDefault();if(N(r,"orbit")>0&&orb!=null&&r.orbitClock<=0){Beam(fx,r.x,r.z,orb,"orbit");CombatRules.Hit(r,orb,.55f*damage*N(r,"orbit"),"orbit",fx,coefficient:.30f);r.orbitClock=1.5f;}
            // Reference resets the shared secondary budget after orbit.
            r.invulnerability=Math.Max(0,r.invulnerability-dt);r.damageEvents=0;
            foreach(var m in r.mines.ToArray()){
                m.arm-=dt;m.life-=dt;if(m.life<=0){r.mines.Remove(m);continue;}
                if(m.arm>0||!r.enemies.Any(e=>e.hp>0&&CombatRules.Distance(m.x,m.z,e.x,e.z)<=.54f))continue;
                r.mines.Remove(m);fx?.Invoke(m.x,m.z,1.12f,CombatRules.Pair(r,"mine","frost")?1:0,"mine-wave");
                var mineRoot=new CombatRules.DamageContext();
                foreach(var e in CombatRules.Targets(r,m.x,m.z,1.12f,12,includeCloaked:true)){CombatRules.Hit(r,e,1.2f*damage*N(r,"mine"),"mine",fx,1,root:mineRoot);if(e.hp>0&&CombatRules.Pair(r,"mine","frost"))e.slow=Math.Max(e.slow,2);}
            }
            TickAuxiliary(r,dt,fx);
            if(N(r,"medic")>0&&r.medicClock<=0&&r.hp<CombatRules.MaxHp(r)){r.hp=Math.Min(CombatRules.MaxHp(r),r.hp+CombatRules.MaxHp(r)*.03f*N(r,"medic"));r.medicClock=8;r.medicLast=r.activeTime;var p=MedicPosition(r);fx?.Invoke(p.x,p.z,r.x,r.z,"medic-pulse");}
            move?.Invoke();
            TickRocket(r,dt,fx);
            TickLance(r,fx);
            var target=Target(r,3.44f);
            if(target!=null&&r.shotClock<=0){
                bool charged=r.counterClock>0;
                bool critical=CombatRules.RandomCombat(r)<Math.Min(1,.05+.07*N(r,"lens"));
                bool ranged=r.hull=="frontier"&&Dist(r,target)>=2.4f;
                float amount=damage*(critical?2:1)*(charged?1.75f:1)*(ranged?1.4f:1);
                r.counterClock=0;
                Beam(fx,r.x,r.z,target,critical?"crit":"shot");
                if(charged){Beam(fx,r.x,r.z,target,"counter-shot");fx?.Invoke(target.x,target.z,0,0,"feel-counter-impact");}
                if(ranged)Beam(fx,r.x,r.z,target,"frontier-range");
                amount*=FocusMultiplier(r,target,fx);CombatRules.Hit(r,target,amount,"shot",fx,root:new CombatRules.DamageContext{critical=critical});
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
            foreach(var e in r.enemies.ToArray()){
                if(r.hp<=0)break;
                EnemyTick(r,e,dt,fx);
            }
            if(r.hp<=0){r.enemies.RemoveAll(e=>e.hp<=0);return;}
            // Separate actors without frame-dependent overlap or clipping.
            for(int i=0;i<r.enemies.Count;i++)for(int j=i+1;j<r.enemies.Count;j++){
                var a=r.enemies[i];var b=r.enemies[j];if(a.hp<=0||b.hp<=0||a.wind>0||b.wind>0||a.chargeTime>0||b.chargeTime>0||a.kind=="boss"||b.kind=="boss"||a.kind=="turret"||b.kind=="turret")continue;
                float dx=b.x-a.x,dz=b.z-a.z,l=CombatRules.Distance(a.x,a.z,b.x,b.z),gap=(CombatRules.EnemyRadius(a)+CombatRules.EnemyRadius(b)+3)/50;
                if(l>.001f&&l<gap){float push=Math.Min((gap-l)*.5f,.7f*dt);a.x=Clamp(a.x-dx/l*push,-3.3f,3.3f);a.z=Clamp(a.z-dz/l*push,-4.8f,4.8f);b.x=Clamp(b.x+dx/l*push,-3.3f,3.3f);b.z=Clamp(b.z+dz/l*push,-4.8f,4.8f);}
            }
            CollectCells(r,dt,fx);
            foreach(var p in r.projectiles){
                if(r.hp<=0)break;
                float oldX=p.x,oldZ=p.z;p.x+=p.vx*dt;p.z+=p.vz*dt;p.life-=dt;
                float dx=p.x-oldX,dz=p.z-oldZ,den=Math.Max(.00001f,dx*dx+dz*dz),t=Clamp(((r.x-oldX)*dx+(r.z-oldZ)*dz)/den,0,1);
                if(CombatRules.Distance(r.x,r.z,oldX+t*dx,oldZ+t*dz)<(p.source=="dart"||p.source=="repair"||p.source=="engineer"||p.source=="boss"?.28f:.28f+p.radius)){
                    p.life=0;
                    if(r.invulnerability<=0&&N(r,"reflect")>0&&r.reflectClock<=0){r.reflectClock=Math.Max(3,(8-1.25f*(N(r,"reflect")-1))*(N(r,"shell")>0?.75f:1));var e=Target(r,3.44f);if(e!=null){Beam(fx,r.x,r.z,e,"reflect");CombatRules.Hit(r,e,.8f*damage,"reflect",fx,1);}
                        else fx?.Invoke(r.x,r.z,Clamp(r.x-p.vx*.12f,-3.6f,3.6f),Clamp(r.z-p.vz*.12f,-5.2f,5.2f),"reflect");
                        ServiceLoop(r,fx);}
                    else CombatRules.Hurt(r,p.damage,fx);
                }
            }
            r.projectiles.RemoveAll(p=>p.life<=0||Math.Abs(p.x)>3.8f||Math.Abs(p.z)>5.5f);r.enemies.RemoveAll(e=>e.hp<=0);
            if(r.hp>0&&r.phase=="combat")CombatRules.Arrivals(r,fx);
        }
    }
}
