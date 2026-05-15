using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class AutoBuild
{
    public static void BuildAndroid()
    {
        string outputDir = Path.Combine(Directory.GetCurrentDirectory(), "Builds/Android");
        Directory.CreateDirectory(outputDir);

        string outputPath = Path.Combine(outputDir, "Game.apk");

        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        if (scenes.Length == 0)
            throw new Exception("Build Settings 里没有启用的 Scene");

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);

        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception($"Android build failed: {report.summary.result}");

        Debug.Log($"[JenkinsBuild] Android build success: {outputPath}");
    }
}