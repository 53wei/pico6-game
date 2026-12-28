using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;
using System.IO;

namespace SunEscape.Editor {
 public static class CampusBuild {
    public const string Level="Assets/Sun/Scenes/Sunrise.unity";
    [MenuItem("Sunshine/Prepare campus")]
    public static void Prepare(){
        if(!File.Exists("Assets/Sun/Resources/Palette.mat")){
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m,"Assets/Sun/Resources/Palette.mat");
        }
        if(!File.Exists(Level)){
            var s=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("向着阳光的盛大逃亡").AddComponent<SunGame>();
            EditorSceneManager.SaveScene(s,Level);
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Level,true)};
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone,"studio.sunrise.greatescape");
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"studio.sunrise.greatescape");
        PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.template="PROJECT:SunshineXR";
        PlayerSettings.runInBackground=true;
        AssetDatabase.SaveAssets();
        Debug.Log("SUN CREATED "+Level);
    }
    [MenuItem("Sunshine/Build Windows")]
    public static void Desktop(){Build(BuildTarget.StandaloneWindows64,"../SunBuild/Windows/SunshineEscape.exe");}
    [MenuItem("Sunshine/Build WebXR")]
    public static void Web(){Build(BuildTarget.WebGL,"../SunBuild/WebXR");}
    static void Build(BuildTarget target,string path){
        Prepare();
        path=Path.GetFullPath(path);Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report=BuildPipeline.BuildPlayer(new[]{Level},path,target,BuildOptions.None);
        Debug.Log("SUN BUILD "+report.summary.result+" size "+report.summary.totalSize+" errors "+report.summary.totalErrors);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed");
    }
 }
}
