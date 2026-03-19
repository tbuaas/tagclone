using UnityEditor;
using UnityEngine;

public static class BatchBuild
{
    public static void BuildWindows()
    {
        string[] scenes = { "Assets/Scenes/MainScene.unity" };
        string buildPath = "Build/TagGame.exe";
        
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = buildPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        
        var report = BuildPipeline.BuildPlayer(options);
        
        if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            Debug.Log("BUILD_SUCCESS");
        }
        else
        {
            Debug.LogError($"BUILD_FAILED: {report.summary.totalErrors} errors");
            EditorApplication.Exit(1);
        }
    }
}
