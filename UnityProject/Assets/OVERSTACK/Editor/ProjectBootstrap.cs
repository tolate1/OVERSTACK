using System.IO;
using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Overstack;

public static class ProjectBootstrap {
    const string ScenePath="Assets/OVERSTACK/Scenes/Expedition.unity";
    static string ProjectRoot=>Path.GetDirectoryName(Application.dataPath);
    // Initial import: create the native scene without replacing any scene
    // the developer has edited. Batch builds explicitly generate it below.
    [InitializeOnLoadMethod]
    static void ScheduleFirstScene(){
        if(Application.isBatchMode)return;
        EditorApplication.delayCall+=()=>{
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||File.Exists(ScenePath))return;
            var scene=SceneManager.GetActiveScene();
            if(scene.isDirty||!string.IsNullOrEmpty(scene.path))return;
            CreateScene();
        };
    }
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
        PlayerSettings.runInBackground=true;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
    }
    static void CreateScene() {
        ConfigurePlayer();
        Directory.CreateDirectory("Assets/OVERSTACK/Scenes");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        new GameObject("OVERSTACK").AddComponent<ExpeditionScene>();
        if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new BuildFailedException("Unable to save native expedition scene.");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        AssetDatabase.SaveAssets();
    }
    static void EnsureRuntimeMaterials(){
        const string folder="Assets/Resources/BuildSupport";
        Directory.CreateDirectory(folder);AssetDatabase.Refresh();
        foreach(var pair in new[]{("Surface","Standard"),("Effects","Sprites/Default"),("Fallback","Unlit/Color")}){
            string path=folder+"/"+pair.Item1+".mat";
            if(AssetDatabase.LoadAssetAtPath<Material>(path)!=null)continue;
            var shader=Shader.Find(pair.Item2);
            if(!shader)throw new BuildFailedException("Missing built-in shader: "+pair.Item2);
            AssetDatabase.CreateAsset(new Material(shader),path);
        }
        AssetDatabase.SaveAssets();
    }
    static void ValidateNativeAssets(){
        // Fail loudly before packaging a player full of fallback geometry.
        var models=Directory.GetFiles("Assets/Resources/Models","*.obj",SearchOption.TopDirectoryOnly);
        int imported=0;
        foreach(string file in models){
            var path=file.Replace('\\','/');
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(!model||!model.GetComponentInChildren<MeshFilter>(true))throw new BuildFailedException("Invalid imported mesh: "+path);
            imported++;
        }
        if(imported!=56)throw new BuildFailedException("Expected 56 imported OBJ models; got "+imported+". Export models before opening Unity.");
        foreach(string key in new[]{"microchip","power","drive","optic","rod","bearing","fastener507","fuse507","connector507","cable507"}){
            if(!Resources.Load<Texture2D>("Icons/item_"+key))throw new BuildFailedException("Missing item icon: "+key);
        }
        if(!Resources.Load<Texture2D>("Icons/hauler"))throw new BuildFailedException("Missing hauler icon");
        if(AssetDatabase.FindAssets("t:AudioClip",new[]{"Assets/Resources/Audio"}).Length!=14)throw new BuildFailedException("Expected 14 imported original audio clips");
        if(!Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"))throw new BuildFailedException("Missing UI font");
        Debug.Log("OVERSTACK: imported 56 models, 11 icons and 14 audio clips.");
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
    [MenuItem("OVERSTACK/Build Windows player")]
    public static void BuildWindows(){
        BuildWindowsAt(Path.Combine(ProjectRoot,"Builds","Windows","OVERSTACK.exe"));
    }
    // GameCI runs with repository workspace mounted; the output is outside
    // the Unity project and is uploaded together with its data and DLLs.
    public static void BuildWindowsCI(){
        BuildWindowsAt(Path.Combine(Directory.GetParent(ProjectRoot).FullName,"build","StandaloneWindows64","OVERSTACK.exe"));
    }
    static void BuildWindowsAt(string path){
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64))
            throw new BuildFailedException("Install Windows Build Support (Mono) for the pinned Unity editor.");
        ConfigurePlayer();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ValidateNativeAssets();EnsureRuntimeMaterials();
        if(!File.Exists(ScenePath)){
            if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            CreateScene();
        }
        var original=SceneManager.GetActiveScene();
        var scene=SceneManager.GetSceneByPath(ScenePath);
        bool opened=!scene.IsValid()||!scene.isLoaded;
        if(opened)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
        try{
            if(scene.GetRootGameObjects().SelectMany(go=>go.GetComponentsInChildren<ExpeditionScene>(true)).Count()!=1)
                throw new BuildFailedException("Expected exactly one native expedition controller in build scene.");
        }finally{
            if(opened){EditorSceneManager.CloseScene(scene,true);if(original.IsValid()&&original.isLoaded)SceneManager.SetActiveScene(original);}
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        string output=Path.GetFullPath(path);Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{ScenePath},locationPathName=output,target=BuildTarget.StandaloneWindows64,
            options=BuildOptions.None
        });
        if(report.summary.result!=BuildResult.Succeeded||!File.Exists(output))
            throw new BuildFailedException("Windows player build failed: "+report.summary.result);
        Debug.Log("OVERSTACK_WINDOWS_BUILD_OK "+output+" "+report.summary.totalSize+" bytes");
    }
}
