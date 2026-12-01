using System;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace Overstack {
    public static class ProfileStore {
        public static string PathName=>Path.Combine(Application.persistentDataPath,"overstack-unity-v1.json");
        public static string Error { get; private set; }
        static readonly JsonSerializerSettings Settings=new JsonSerializerSettings{TypeNameHandling=TypeNameHandling.None,ObjectCreationHandling=ObjectCreationHandling.Replace,ContractResolver=new DefaultContractResolver{IgnoreSerializableAttribute=true}};
        static string Encode(Profile p)=>JsonConvert.SerializeObject(p,Formatting.None,Settings);
        public static Profile Decode(string json)=>JsonConvert.DeserializeObject<Profile>(json,Settings);
        static bool Valid(Profile p) {
            if(p==null||p.version!=1||p.credits<0||p.owned==null||p.receipts==null||!p.owned.Contains("pulse")||!p.owned.Contains(p.weapon)||!Array.Exists(Rules.Hulls,h=>h.id==p.hull))return false;
            if(p.receipts.Exists(x=>x==null||string.IsNullOrEmpty(x.id)||x.amount<=0||x.bonus<0))return false;
            var ids=new System.Collections.Generic.HashSet<string>();foreach(var x in p.receipts)if(!ids.Add(x.id))return false;
            var r=p.run;
            return r==null || (r.cargo!=null&&r.cargo.Valid()&&r.enemies!=null&&r.sales!=null&&r.crate!=null&&r.crate.hold!=null&&r.crate.hold.Valid()&&r.crate.spot>=0&&r.crate.spot<5&&r.crate.room==r.room&&r.crate.revealed!=null&&Array.Exists(Rules.Hulls,h=>h.id==r.hull)&&Array.Exists(Rules.Weapons,w=>w==r.weapon)
                && r.room>=1&&r.room<=16&&r.artifacts!=null&&r.projectiles!=null&&r.mines!=null&&r.reserve!=null&&r.offered!=null&&r.supply!=null
                && Array.Exists(new[]{"combat","reward","exit","dead","complete"},phase=>phase==r.phase)
                && !float.IsNaN(r.hp)&&!float.IsInfinity(r.hp)&&r.hp>=0
                && !r.artifacts.Exists(v=>v==null||v.count<=0||CombatRules.Artifact(v.id)==null)
                && !r.enemies.Exists(e=>e==null||!CombatRules.Enemies.ContainsKey(e.kind))
                && !r.reserve.Exists(id=>!CombatRules.Enemies.ContainsKey(id))
                && !r.offered.Exists(id=>CombatRules.Artifact(id)==null)
                && !r.cargo.items.Exists(i=>r.crate.hold.items.Exists(q=>q.id==i.id)));
        }
        public static Profile Load() {
            Error=null;
            foreach(string path in new[]{PathName,PathName+".bak"}) {
                if(!File.Exists(path))continue;
                try {
                    var p=Decode(File.ReadAllText(path));
                    if(Valid(p))return p;
                }catch(Exception e){Error=e.Message;}
            }
            if(File.Exists(PathName)||File.Exists(PathName+".bak")) {
                Error="Сохранение не читается. Исходные файлы оставлены без изменений.";
                return null;
            }
            return new Profile();
        }
        public static Profile Copy(Profile p)=>Decode(Encode(p));
        public static bool Write(Profile p) {
            Error=null;
            try {
                if(!Valid(p))throw new InvalidDataException("Invalid profile");
                Directory.CreateDirectory(Application.persistentDataPath);
                string temp=PathName+".tmp";
                using(var stream=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None))
                using(var writer=new StreamWriter(stream)) {
                    writer.Write(Encode(p));writer.Flush();stream.Flush(true);
                }
                // Wallet, receipts, run and cargo share one committed envelope.
                // Never delete the old save to work around an unsupported replace.
                if(File.Exists(PathName))File.Replace(temp,PathName,PathName+".bak");
                else File.Move(temp,PathName);
                return true;
            }catch(Exception e){Error=e.Message;Debug.LogWarning("OVERSTACK save: "+Error);return false;}
        }
    }
}
