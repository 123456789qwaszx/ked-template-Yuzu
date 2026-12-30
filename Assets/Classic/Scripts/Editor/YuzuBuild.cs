using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class YuzuBuild
{
    public static void Windows()
    {
        var target = Environment.GetEnvironmentVariable("KED_BUILD_STAGE");
        if (!Application.isBatchMode || !Path.IsPathRooted(target) || Directory.EnumerateFileSystemEntries(target).Any())
            throw new InvalidOperationException("Specify an empty, absolute KED_BUILD_STAGE.");
        YuzuArtwork.Check();
        if (!ClassicSceneUI.Validate(out var result)) throw new InvalidDataException(result);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = Path.Combine(target, "KedPlayer.exe"),
            target = BuildTarget.StandaloneWindows64,
            extraScriptingDefines = Environment.GetEnvironmentVariable("KED_YUZU_CHECK") == "1"
                ? new[] { "KED_YUZU_CHECK" } : Array.Empty<string>()
        });
        if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0)
            throw new InvalidOperationException(report.summary.result.ToString());
        Debug.Log("YUZU_BUILD_OK " + PlayerSettings.bundleVersion);
    }
}
