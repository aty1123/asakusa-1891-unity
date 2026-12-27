using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class BuildRail
{
    const string SceneFile="Assets/Asakusa.unity";
    [InitializeOnLoadMethod]
    static void OnLoad() {EditorApplication.delayCall+=EnsureProject;}
    [MenuItem("Asakusa/Prepare driving scene")]
    public static void EnsureProject()
    {
        if(EditorApplication.isCompiling || EditorApplication.isUpdating){EditorApplication.delayCall+=EnsureProject; return;}
        RailBuildChecks.UseDrivingPipeline();
        ConfigureAndroid();
        if(!File.Exists(SceneFile)){
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Asakusa Line").AddComponent<RailDrive>();
            EditorSceneManager.SaveScene(scene,SceneFile);
        }
        if(string.IsNullOrEmpty(SceneManager.GetActiveScene().path) && !SceneManager.GetActiveScene().isDirty)EditorSceneManager.OpenScene(SceneFile);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(SceneFile,true)};
    }
    public static void ConfigureAndroid()
    {
        PlayerSettings.productName="Asakusa 1001F";PlayerSettings.companyName="ATY";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,"kr.aty.asakusa1001.unity");
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel28;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.colorSpace=ColorSpace.Linear;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.Vulkan,GraphicsDeviceType.OpenGLES3});
        EditorUserBuildSettings.buildAppBundle=false;
        PlayerSettings.bundleVersion="1.7.0";
        PlayerSettings.Android.bundleVersionCode=10;
    }
    [MenuItem("Asakusa/Build Android APK")]
    public static void Android()
    {
        EnsureProject();
        ConfigureAndroid();
        Directory.CreateDirectory("Build");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{SceneFile},locationPathName="Build/Asakusa1001_Unity.apk",target=BuildTarget.Android});
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception(report.summary.result.ToString());
    }
}
