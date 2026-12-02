using Godot;
using System;
using System.Linq;
using System.IO;
using System.Text.Json;
namespace Overstack {
    public partial class ExpeditionGame {
        // Observed, not inferred: frozen 5.08 browser artifact 15589524837,
        // workflow 46854012905, seed 12345, 320x568 and 390x844.
        const string SealedReferenceCommit="838342490bbaffc9f954369a7e127081cc0262d9";
        void VerifySealedEntryState(){
            var expectedHp=new[]{32f,24f,24f};var expectedKinds=new[]{"dart","mite","mite"};
            if(R.seed!=12345||R.room!=1||R.hull!="scout"||R.phase!="combat"||R.hp!=100||R.elapsed!=0||R.activeTime!=0)
                throw new Exception("Sealed entry identity");
            for(int i=0;i<3;i++)
                if(R.enemies[i].kind!=expectedKinds[i]||Math.Abs(R.enemies[i].hp-expectedHp[i])>.001f)
                    throw new Exception("Sealed enemy identity/HP "+i);
            if(!R.reserve.SequenceEqual(new[]{"ram","mite","mite"}))throw new Exception("Sealed reserve composition");
            var crate=CratePos();
            if(R.crate.id!="sector-1-cache"||R.crate.family!="supply"||Math.Abs(SourceArena.ScreenX(crate.X)-273.6f)>.001f||Math.Abs(SourceArena.ScreenY(crate.Z)-156)>.001f)
                throw new Exception("Sealed crate position");
            if(R.spawnRng!=4148119648u||R.combatRng!=2246834770u||R.lootRng!=2654423424u)
                throw new Exception("Sealed entry RNG "+R.spawnRng+"/"+R.combatRng+"/"+R.lootRng);
            GD.Print("G1_R_SEALED_ENTRY_STATE_OK seed=12345 hp=true reserve=true crate=true rng=true");
        }
        void WriteMatchedEntryState(){
            if(DisplayServer.GetName()=="headless")return;
            var dir=OS.GetEnvironment("OVERSTACK_CAPTURE_DIR");if(string.IsNullOrEmpty(dir))return;
            Directory.CreateDirectory(dir);
            var crate=CratePos();
            var state=new {
                reference_commit=SealedReferenceCommit,seed=R.seed,room=R.room,phase="active",hero=R.hull,
                x=SourceArena.ScreenX(R.x),y=SourceArena.ScreenY(R.z),hp=R.hp,elapsed=R.elapsed,activeTime=R.activeTime,
                enemies=R.enemies.Select(e=>new {kind=e.kind,x=SourceArena.ScreenX(e.x),y=SourceArena.ScreenY(e.z),hp=e.hp}).ToArray(),
                reserve=R.reserve.ToArray(),
                crate=new {id=R.crate.id,family=R.crate.family,x=SourceArena.ScreenX(crate.X),y=SourceArena.ScreenY(crate.Z)},
                rng=new[]{R.spawnRng,R.combatRng,R.lootRng},
                viewport=new {width=GetViewport().GetTexture().GetWidth(),height=GetViewport().GetTexture().GetHeight()}
            };
            File.WriteAllText(Path.Combine(dir,"source_arena_entry.json"),JsonSerializer.Serialize(state,new JsonSerializerOptions{WriteIndented=true}));
        }
    }
}
