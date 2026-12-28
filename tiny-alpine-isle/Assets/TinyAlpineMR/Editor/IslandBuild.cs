using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TinyAlpineMR.Editor
{
    public static class IslandBuild
    {
        public const string Level="Assets/TinyAlpineMR/Scenes/TinyAlpineMR_Main.unity";
        [MenuItem("TinyAlpineMR/Build Windows")]
        public static void Desktop()=>Build(BuildTarget.StandaloneWindows64, "TinyAlpineIsle-Windows/TinyAlpineIsle.exe");
        [MenuItem("TinyAlpineMR/Build WebXR")]
        public static void Web()=>Build(BuildTarget.WebGL, "TinyAlpineIsle-WebXR");
        private static void Build(BuildTarget target,string leaf)
        {
            var dest=Path.GetFullPath(Path.Combine("../IslandBuild",leaf));
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            PlayerSettings.companyName="PICO6 Game";
            PlayerSettings.productName="Tiny Alpine Isle";
            PlayerSettings.bundleVersion="1.1";
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth=1280;
            PlayerSettings.defaultScreenHeight=800;
            PlayerSettings.WebGL.template="PROJECT:SunshineXR";
            PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
            PlayerSettings.runInBackground=false;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone,"studio.sunrise.alpine");
            var report=BuildPipeline.BuildPlayer(new[]{Level},dest,target,BuildOptions.None);
            Debug.Log("PICO2 "+target+" "+report.summary.result+" bytes "+report.summary.totalSize+" errors "+report.summary.totalErrors);
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Player build failed");
        }
    }
}
