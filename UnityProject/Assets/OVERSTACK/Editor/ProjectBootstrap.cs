using System.IO;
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
        if(!File.Exists(ScenePath)) {
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            CreateScene();
        }else EditorSceneManager.OpenScene(ScenePath);
    }
    static void CreateScene() {
        Directory.CreateDirectory("Assets/OVERSTACK/Scenes");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        new GameObject("OVERSTACK").AddComponent<ExpeditionScene>();
        EditorSceneManager.SaveScene(scene,ScenePath);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        AssetDatabase.SaveAssets();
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
