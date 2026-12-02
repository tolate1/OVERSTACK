using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
namespace Overstack {
    public static class ProfileStoreGodot {
        static readonly JsonSerializerOptions Options=new JsonSerializerOptions{IncludeFields=true,IgnoreReadOnlyProperties=true};
        static string PathName=>ProjectSettings.GlobalizePath("user://overstack-godot-v1.json");
        public static string Error="";
        public static bool Valid(Profile p){
            if(p==null||p.version!=1||p.credits<0||p.owned==null||p.receipts==null||!p.owned.Contains(p.weapon)||!p.owned.Contains("pulse"))return false;
            if(new[]{p.master,p.ui,p.combat,p.music,p.ambience}.Any(n=>n<0||n>100)||p.runs<0||p.wins<0||p.wins>p.runs||p.best<0||p.kills<0)return false;
            if(p.receipts.Any(x=>x==null||string.IsNullOrEmpty(x.id)||x.amount<=0||x.bonus<0)||p.receipts.Select(x=>x.id).Distinct().Count()!=p.receipts.Count)return false;
            var r=p.run;return r==null||(Rules.ValidSavedTrade(r,p.receipts)&&r.ValidDamageLedger()&&r.room>=1&&r.cargo!=null&&r.cargo.Valid()&&(r.phase=="supply"?r.crate==null&&Rules.ShopRoom(r.room):r.crate?.hold!=null&&r.crate.hold.Valid()&&r.crate.room==r.room&&r.crate.spot>=0&&r.crate.spot<5)&&r.enemies!=null&&r.enemies.All(e=>e!=null&&e.ValidCharge()&&e.ValidSpawnDifficulty())&&r.artifacts!=null&&r.projectiles!=null&&r.reserve!=null&&r.arrivals!=null&&r.arrivals.Count<=8&&(r.arrivals.Count==0||r.phase=="combat"&&r.arrivals.Count==r.reserve.Count&&r.arrivals.All(a=>a!=null&&a.Valid()))&&r.offered!=null&&r.sales!=null&&r.mines!=null&&r.cells!=null&&r.cells.Count<=10&&r.cells.All(c=>c!=null&&c.Valid())&&(r.phase=="combat"||r.cells.Count==0)&&(r.rocket==null||r.phase=="combat"&&r.rocket.Valid())&&r.supply!=null&&(r.phase=="supply"||r.crate.revealed!=null&&!r.cargo.items.Any(p=>r.crate.hold.items.Any(q=>q.id==p.id))));
        }
        public static Profile Copy(Profile p)=>JsonSerializer.Deserialize<Profile>(JsonSerializer.Serialize(p,Options),Options);
        // Corrupt primary must never overwrite the known-good backup.
        static Profile ReadValid(string path){
            if(!File.Exists(path))return null;
            try{var p=JsonSerializer.Deserialize<Profile>(File.ReadAllText(path),Options);return Valid(p)?p:null;}
            catch{return null;}
        }
        public static Profile Load()=>LoadAt(PathName);
        internal static Profile LoadAt(string file){
            Error="";
            foreach(var path in new[]{file,file+".bak"}){
                if(!File.Exists(path))continue;
                try{var p=JsonSerializer.Deserialize<Profile>(File.ReadAllText(path),Options);if(Valid(p))return p;}catch(Exception e){Error=e.Message;}
            }
            if(File.Exists(file)||File.Exists(file+".bak")){Error="Сохранение не читается. Исходные файлы оставлены без изменений.";return null;}
            return new Profile();
        }
        public static bool Write(Profile p)=>WriteAt(p,PathName);
        internal static bool WriteAt(Profile p,string file){
            try{
                if(!Valid(p))throw new InvalidDataException("Invalid profile");
                string path=file,tmp=path+".tmp";Directory.CreateDirectory(Path.GetDirectoryName(path));
                using(var stream=new FileStream(tmp,FileMode.Create,System.IO.FileAccess.Write,FileShare.None)){JsonSerializer.Serialize(stream,p,Options);stream.Flush(true);}
                if(File.Exists(path)){
                    // A normal replace keeps the previous valid generation.
                    // After fallback, replace a corrupt primary without rotating
                    // its bytes into the already valid backup.
                    bool preserveBackup=ReadValid(path)==null&&ReadValid(path+".bak")!=null;
                    File.Replace(tmp,path,preserveBackup?null:path+".bak");
                }else File.Move(tmp,path);
                Error="";return true;
            }catch(Exception e){Error=e.Message;GD.PushWarning("Save: "+Error);return false;}
        }
    }
}
