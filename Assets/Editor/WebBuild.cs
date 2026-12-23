using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class WebBuild
{
    [MenuItem("Jackpot/Build WebGL")]
    public static void Export()
    {
        // Uncompressed files also work on a basic localhost server.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.defaultWebScreenWidth = 1120;
        PlayerSettings.defaultWebScreenHeight = 660;
        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Jackpot.unity" },
            target = BuildTarget.WebGL,
            locationPathName = "Build/UnityWebGL",
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("WebGL build failed: " + report.summary.result);
        Debug.Log("Unity export complete: " + report.summary.outputPath);
    }
}
