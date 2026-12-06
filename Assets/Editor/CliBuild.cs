using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class CliBuild
{
    static void Build(BuildTarget target, string path)
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var report = BuildPipeline.BuildPlayer(scenes, path, target, BuildOptions.None);
        Debug.Log($"BUILD {target}: {report.summary.result} size={report.summary.totalSize}");
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    public static void Windows() => Build(BuildTarget.StandaloneWindows64, "../Build_Windows/Build_NoCallerID/UTS_NoCallerID.exe");
    public static void Mac() => Build(BuildTarget.StandaloneOSX, "../Build_Mac/UTS_NoCallerID.app");
}
