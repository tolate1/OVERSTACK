using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Overstack {
    public partial class ExpeditionGame {
        // Presentation only. Catalog, actual combat cooldowns and purchasing are
        // untouched. Durations are native candidate approximations of the 5.08
        // ready/preparation/impulse/cooling choreography, not measured parity.
        readonly record struct DemoTiming(float Charge,float Kick,float Recover,float Recoil,Color Tint);
        static DemoTiming HangarTiming(string weapon)=>weapon switch {
            "rail"=>new(.48f,.10f,.55f,.13f,new Color("#f3dfa0")),
            "tesla"=>new(.38f,.16f,.48f,.055f,new Color("#83dfff")),
            _=>new(.16f,.09f,.30f,.075f,new Color("#c7f1ac"))
        };
        string demoWeapon="";
        float demoAge;
        bool demoFired;
        int demoShots;
        Node3D demoMount,hangarEffects;
        OmniLight3D demoLight;
        Vector3 demoRest;
        Label hangarStatus;
        bool HangarDemoActive=>demoWeapon!="";
        string HangarPhase {
            get {
                if(!HangarDemoActive)return "Готово к испытанию";
                var t=HangarTiming(demoWeapon);
                return demoAge<t.Charge?"Подготовка":demoAge<t.Charge+t.Kick?"Импульс":"Охлаждение";
            }
        }
        void UpdateHangarStatus(){
            if(screen=="hangar"&&GodotObject.IsInstanceValid(hangarStatus))
                hangarStatus.Text=HangarPhase;
        }
        void CancelHangarDemo(){
            if(GodotObject.IsInstanceValid(demoMount))demoMount.Position=demoRest;
            if(GodotObject.IsInstanceValid(demoLight))Remove(demoLight);
            if(GodotObject.IsInstanceValid(hangarEffects))Remove(hangarEffects);
            demoMount=null;demoLight=null;hangarEffects=null;
            demoWeapon="";demoAge=0;demoFired=false;
            UpdateHangarStatus();
        }
        void BeginHangarDemo(string weapon){
            if(screen!="hangar"||HangarDemoActive||!GodotObject.IsInstanceValid(preview)||weapon!=Rules.Weapons[viewGun])return;
            demoWeapon=weapon;demoAge=0;demoFired=false;demoShots=0;
            demoMount=preview.GetNode<Node3D>("Mount");demoRest=demoMount.Position;
            var t=HangarTiming(weapon);
            hangarEffects=new Node3D{Name="HangarDemoEffects"};showroom.AddChild(hangarEffects);
            demoLight=new OmniLight3D{Name="DemoMuzzleLight",LightColor=t.Tint,LightEnergy=0,OmniRange=2.2f};
            var muzzle=Muzzles(preview).First();muzzle.AddChild(demoLight);
            UpdateHangarStatus();
        }
        void AdvanceHangar(float dt){
            if(!HangarDemoActive){
                angle=(angle+dt*.25f)%Mathf.Tau;
                preview.Rotation=new Vector3(0,angle,0);
                return;
            }
            if(!GodotObject.IsInstanceValid(demoMount)||!GodotObject.IsInstanceValid(demoLight)){CancelHangarDemo();return;}
            var t=HangarTiming(demoWeapon);
            demoAge+=Mathf.Max(0,dt);
            if(demoAge<t.Charge){
                demoLight.LightEnergy=.85f*Mathf.Pow(demoAge/t.Charge,2);
            }else{
                if(!demoFired){
                    demoFired=true;
                    // Reuse the actual imported mounted weapon's muzzle nodes,
                    // existing distinct beam geometry and original sound cue.
                    demoShots=Discharge(preview,hangarEffects,preview.GlobalPosition+preview.GlobalTransform.Basis.Z.Normalized()*3.2f+Vector3.Up*.55f,demoWeapon);
                }
                float elapsed=demoAge-t.Charge;
                float recoil=elapsed<t.Kick?Mathf.Sin(Mathf.Clamp(elapsed/t.Kick,0,1)*Mathf.Pi*.5f):
                    Mathf.Pow(1-Mathf.Clamp((elapsed-t.Kick)/t.Recover,0,1),2);
                demoMount.Position=demoRest-demoMount.Transform.Basis.Z*t.Recoil*recoil;
                demoLight.LightEnergy=2.8f*(1-Mathf.Clamp(elapsed/t.Kick,0,1));
                if(elapsed>=t.Kick+t.Recover){CancelHangarDemo();return;}
            }
            UpdateHangarStatus();
        }
        async Task VerifyHangarDemo(){
            var original=ProfileStoreGodot.Copy(profile);
            int oldHull=viewHull,oldGun=viewGun;
            int bank=profile.credits;string owned=string.Join(",",profile.owned.OrderBy(x=>x));
            for(int i=0;i<Rules.Hulls.Length;i++){
                viewHull=i;
                for(int j=0;j<Rules.Weapons.Length;j++){
                    viewGun=j;Hangar();dirty=false;BuildPage();
                    string weapon=Rules.Weapons[j];var t=HangarTiming(weapon);
                    var mount=preview.GetNode<Node3D>("Mount");
                    var rest=mount.Position;var stand=showroom.GlobalTransform;
                    if(Muzzles(preview).Count()!=(weapon=="rail"?1:2))throw new Exception("Hangar mount "+Rules.Hulls[i].id+"/"+weapon);
                    BeginHangarDemo(weapon);AdvanceHangar(t.Charge*.5f);
                    if(!HangarDemoActive||demoFired||HangarPhase!="Подготовка")throw new Exception("Hangar charge");
                    float age=demoAge;BeginHangarDemo(weapon);
                    if(demoAge!=age)throw new Exception("Demo reentry");
                    AdvanceHangar(t.Charge*.5f+t.Kick*.5f);
                    if(!demoFired||demoShots!=(weapon=="rail"?1:2)||mount.Position.IsEqualApprox(rest)||showroom.GlobalTransform!=stand)throw new Exception("Hangar recoil/muzzle/stand");
                    if(i==0)await Capture("hangar_demo_"+weapon);
                    AdvanceHangar(t.Kick+t.Recover+.01f);
                    if(HangarDemoActive||!mount.Position.IsEqualApprox(rest)||hangarEffects!=null)throw new Exception("Hangar demo recovery");
                    BeginHangarDemo(weapon);CancelHangarDemo();
                    if(HangarDemoActive||demoLight!=null||hangarEffects!=null)throw new Exception("Hangar cancellation");
                }
                await Capture("hangar_hull_"+Rules.Hulls[i].id);
            }
            BeginHangarDemo(Rules.Weapons[viewGun]);Switch("home");
            if(HangarDemoActive||hangarEffects!=null)throw new Exception("Hangar detach");
            if(profile.credits!=bank||string.Join(",",profile.owned.OrderBy(x=>x))!=owned||profile.hull!=original.hull||profile.weapon!=original.weapon)throw new Exception("Demo changed ownership");
            viewHull=oldHull;viewGun=oldGun;
            GD.Print("G1_R_HANGAR_DEMO_OK combinations="+(Rules.Hulls.Length*Rules.Weapons.Length));
        }
    }
}
