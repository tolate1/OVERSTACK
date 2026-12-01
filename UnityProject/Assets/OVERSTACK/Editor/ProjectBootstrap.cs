using System.IO;
using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Overstack;

public static class ProjectBootstrap {
    const string ScenePath="Assets/OVERSTACK/Scenes/Expedition.unity";
    [MenuItem("OVERSTACK/Create or open migration scene")]
    public static void OpenScene() {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        ConfigurePlayer();
        if(!File.Exists(ScenePath)) {
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            CreateScene();
        }else EditorSceneManager.OpenScene(ScenePath);
    }
    static void ConfigurePlayer(){
        PlayerSettings.companyName="OVERSTACK";PlayerSettings.productName="OVERSTACK";
        PlayerSettings.defaultScreenWidth=480;PlayerSettings.defaultScreenHeight=854;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
    }
    static void CreateScene() {
        ConfigurePlayer();
        Directory.CreateDirectory("Assets/OVERSTACK/Scenes");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        new GameObject("OVERSTACK").AddComponent<ExpeditionScene>();
        EditorSceneManager.SaveScene(scene,ScenePath);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        AssetDatabase.SaveAssets();
    }
    [MenuItem("OVERSTACK/Import banked web profile")]
    public static void ImportWebProfile(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        ConfigurePlayer();
        if(File.Exists(ProfileStore.PathName)||File.Exists(ProfileStore.PathName+".bak")){
            EditorUtility.DisplayDialog("Import refused","A Unity profile already exists. Back it up before creating a new migration profile. Nothing changed.","OK");return;
        }
        var path=EditorUtility.OpenFilePanel("Select exported overstack.meta466 JSON","","json");
        if(string.IsNullOrEmpty(path))return;
        try{
            var raw=JObject.Parse(File.ReadAllText(path));
            if(raw["credits"]?.Type!=JTokenType.Integer)throw new InvalidDataException("Missing integer credits");
            long balance=(long)raw["credits"];if(balance<0||balance>int.MaxValue)throw new InvalidDataException("Credits outside native range");
            var p=new Profile{credits=(int)balance};
            if(raw["owned"] is JArray owned)foreach(var a in owned){var key=(string)a;if((key=="rail"||key=="tesla")&&!p.owned.Contains(key))p.owned.Add(key);}
            var equipped=(string)raw["equipped"];if(p.owned.Contains(equipped))p.weapon=equipped;
            if(raw["receipts"] is JObject receipts)foreach(var v in receipts.Properties()){
                if(v.Value.Type!=JTokenType.Integer)continue;
                long amount=(long)v.Value;if(amount<=0||amount>int.MaxValue)throw new InvalidDataException("Receipt outside native range");
                p.receipts.Add(new Receipt{id=v.Name,amount=(int)amount,bonus=0});
            }
            if(!EditorUtility.DisplayDialog("Import permanent profile","Credits: "+p.credits+"; equipment: "+string.Join(", ",p.owned)+". Active expedition is NOT imported. Original JSON will remain untouched.","Import","Cancel"))return;
            if(!ProfileStore.Write(p))throw new IOException(ProfileStore.Error);
            EditorUtility.DisplayDialog("Imported","Banked credits, owned equipment and receipt IDs copied. No active run imported.","OK");
        }catch(Exception e){EditorUtility.DisplayDialog("Import failed",e.Message,"OK");}
    }
    // Batchmode entry point. No license secret is stored in this repository.
    public static void BuildWindows() {
        if(!File.Exists(ScenePath))CreateScene();
        Directory.CreateDirectory("Builds/Windows");
        var report=BuildPipeline.BuildPlayer(new[]{ScenePath},"Builds/Windows/OVERSTACK.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)
            throw new System.Exception("Windows player build failed: "+report.summary.result);
    }
}
