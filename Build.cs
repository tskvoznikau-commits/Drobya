using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Builder
{
    public static void Android()
    {
        System.IO.Directory.CreateDirectory("Assets/Resources");
        AssetDatabase.CreateAsset(new Material(Shader.Find("Standard")), "Assets/Resources/M.mat");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        EditorSceneManager.SaveScene(scene, "Assets/Main.unity");
        PlayerSettings.productName = "Drobya";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.mafart.shotgunhouse");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/icon.png") });
        var args = Environment.GetCommandLineArgs();
        var path = args[Array.IndexOf(args, "-customBuildPath") + 1];
        var report = BuildPipeline.BuildPlayer(new[] { "Assets/Main.unity" }, path, BuildTarget.Android, BuildOptions.None);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
