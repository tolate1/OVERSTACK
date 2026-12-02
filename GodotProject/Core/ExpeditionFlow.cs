namespace Overstack {
    // Shared production route operations used by both the Godot scene and
    // the standalone behavioral QA. No scene dependencies and no QA-only grants.
    public static class ExpeditionFlow {
        public static void EnterBattle(Expedition r,int room){
            r.room=room;r.trade=null;r.x=SourceArena.X(180);r.z=SourceArena.Z(350);r.crate=Rules.Generate(r.seed,room);
            r.bonusUsed=false;r.supplyVisited=false;r.repaired=false;r.rerolled=false;r.supply.Clear();r.offered.Clear();r.shotClock=.12f;
            CombatRules.Begin(r,false);
        }
        public static bool VisitSupply(Expedition r){
            if(r.phase!="exit"||r.trade!=null&&!r.trade.done||r.room==16||!Rules.ShopRoom(r.room+1))return false;
            r.room++;r.phase="supply";r.trade=null;r.crate=null;
            r.enemies.Clear();r.reserve.Clear();r.arrivals.Clear();r.projectiles.Clear();r.mines.Clear();r.cells.Clear();r.outpost=null;r.rocket=null;r.fireLinkId=0;r.fireLinkRoom=0;r.fireLinkUntil=0;
            r.supplyVisited=false;r.repaired=false;r.supply.Clear();CombatRules.PrepareSupply(r);
            return true;
        }
        public static bool Advance(Expedition r){
            if(r.phase!="exit"&&r.phase!="supply"||r.trade!=null&&!r.trade.done)return false;
            int next=Rules.NextRoom(r.room);
            if(next==0)r.phase="evac";else EnterBattle(r,next);
            return true;
        }
        public static bool Continue(Expedition r){
            if(r.phase!="evac")return false;
            EnterBattle(r,r.room+1);return true;
        }
        public static void Finish(Profile p,bool success){
            var r=p.run;r.phase=success?"complete":"dead";
            if(r.recordsCommitted)return;
            p.runs++;if(success)p.wins++;p.best=System.Math.Max(p.best,r.room);p.kills+=r.kills;r.recordsCommitted=true;
        }
        // Identical movement, arena bounds and dash ordering for live input and QA.
        public static void Move(Expedition r,float right,float forward,float dt){
            float length=(float)System.Math.Sqrt(right*right+forward*forward);
            if(length>1){right/=length;forward/=length;}
            if(length>.1f){float n=(float)System.Math.Sqrt(right*right+forward*forward);r.facingX=right/n;r.facingZ=forward/n;}
            r.x=System.Math.Clamp(r.x+right*CombatRules.Speed(r)*dt,-SourceArena.MoveX,SourceArena.MoveX);
            r.z=System.Math.Clamp(r.z+forward*CombatRules.Speed(r)*dt,-SourceArena.MoveZ,SourceArena.MoveZ);
        }
    }
}
