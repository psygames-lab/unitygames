using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class ReefBuild
{
    public static void Windows()
    {
        bool smoke = Array.IndexOf(Environment.GetCommandLineArgs(), "-reefSmoke") >= 0;
        if (smoke) ReefChecks.Verify();
        string path = smoke ? "Build/QA" : "Build/Windows";
        Directory.CreateDirectory(path);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { "Assets/Scenes/SampleScene.unity" },
            locationPathName = path+"/PearlDrift.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.CleanBuildCache,
            extraScriptingDefines = smoke ? new[]{"REEF_SMOKE"} : Array.Empty<string>()
        });
        Debug.Log($"Pearl Drift: {report.summary.result} / {report.summary.totalSize} bytes");
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Player build failed");
    }
}
