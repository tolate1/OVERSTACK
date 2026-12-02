using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        async Task VerifyProjectilePresentation(){
            var saved=R.projectiles.ToArray();float inv=R.invulnerability;string phase=R.phase;
            uint combat=R.combatRng,spawn=R.spawnRng,loot=R.lootRng;
            float hp=R.hp;int kills=R.kills;
            try{
                R.phase="combat";R.invulnerability=0;R.projectiles.Clear();
                var threat=new ProjectileState{x=R.x-1,z=R.z,vx=4,vz=0,life=1};
                R.projectiles.Add(threat);
                for(int i=0;i<32;i++)R.projectiles.Add(new ProjectileState{x=-3+i*.18f,z=2.2f,vx=0,vz=-1,life=1});
                SyncArt(0);
                if(projectileLights.Count!=28||!projectileLights.ContainsKey(threat))throw new Exception("Projectile light cap/order");
                if(!IncomingSegment(R,out var a,out var b)||Math.Abs(b.X-R.x)>.001f||!GodotObject.IsInstanceValid(incomingTrace)||!incomingTrace.Visible)throw new Exception("Incoming trajectory");
                await Capture("projectile_light_and_warning");
                // Original find() ordering, .38s horizon and strict 14px threshold.
                R.projectiles.Clear();
                var late=new ProjectileState{x=R.x-2,z=R.z,vx=4,vz=0,life=1};
                R.projectiles.Add(late);
                if(IncomingSegment(R,out _,out _))throw new Exception("Incoming beyond horizon");
                var expiring=new ProjectileState{x=R.x-1,z=R.z,vx=4,vz=0,life=.1f};
                R.projectiles.Add(expiring);
                if(IncomingSegment(R,out _,out _))throw new Exception("Incoming beyond projectile lifetime");
                var outside=new ProjectileState{x=R.x-1,z=R.z+.29f,vx=4,vz=0,life=1};
                R.projectiles.Add(outside);
                if(IncomingSegment(R,out _,out _))throw new Exception("Incoming outside source radius");
                R.projectiles.Add(threat);SyncArt(0);
                if(!IncomingSegment(R,out _,out _)||!incomingTrace.Visible)throw new Exception("Incoming valid after rejected threats");
                R.invulnerability=.2f;SyncArt(0);
                if(incomingTrace.Visible||Math.Abs(((StandardMaterial3D)originalHull.MaterialOverride).AlbedoColor.A-.78f)>.001f)throw new Exception("Invulnerability presentation");
                await Capture("invulnerable_hull");
                R.invulnerability=0;R.projectiles.Clear();SyncArt(0);
                if(projectileLights.Count!=0||incomingTrace.Visible||Math.Abs(((StandardMaterial3D)originalHull.MaterialOverride).AlbedoColor.A-1)>.001f)throw new Exception("Projectile cleanup");
                if(R.combatRng!=combat||R.spawnRng!=spawn||R.lootRng!=loot||R.hp!=hp||R.kills!=kills)throw new Exception("FX mutated combat");
                OriginalHitNumber(P(R.x,R.z+1),14,true);
                var number=nativeFX.Last(); // Just-created hit effect; Godot may rename sibling nodes.
                if(number.root.GetChildren().OfType<MeshInstance3D>().Count(n=>n.Visible)!=4)throw new Exception("Hit rays");
                AdvanceNativeFX(.15f);
                if(number.root.GetChildren().OfType<MeshInstance3D>().Any(n=>n.Visible))throw new Exception("Hit ray lifetime");
                GD.Print("G1_R_PROJECTILE_PRESENTATION_OK cap=28 warning=.38s hull=.78 hit-rays=.14s");
            }finally{
                R.projectiles.Clear();R.projectiles.AddRange(saved);R.invulnerability=inv;R.phase=phase;SyncArt(0);
            }
        }
    }
}
