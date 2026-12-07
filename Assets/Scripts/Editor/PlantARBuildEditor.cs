using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Memvalidasi scene dan membangun APK Android ke Builds/PlantAR.apk.
public static class PlantARBuildEditor
{
    private const string OutputApkPath = "Builds/PlantAR.apk";

    [MenuItem("Tools/Plant AR/Build APK", false, 5)]
    public static void BuildApk()
    {
        string[] scenePaths =
        {
            "Assets/Scenes/Menu.unity",
            "Assets/Scenes/AR.unity",
            "Assets/Scenes/Credits.unity",
        };

        foreach (string path in scenePaths)
        {
            if (!File.Exists(path))
            {
                string err = $"Scene {path} belum ada. Jalankan Tools/Plant AR/Build Scenes terlebih dahulu.";
                Debug.LogError("[Plant AR] " + err);
                return;
            }
        }

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        }

        string buildsDir = Path.GetDirectoryName(OutputApkPath);
        if (!string.IsNullOrEmpty(buildsDir) && !Directory.Exists(buildsDir))
            Directory.CreateDirectory(buildsDir);

        var options = new BuildPlayerOptions
        {
            scenes = scenePaths,
            locationPathName = OutputApkPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            string ok = $"Build APK berhasil: {OutputApkPath} ({summary.totalSize / (1024f * 1024f):F1} MB)";
            Debug.Log("[Plant AR] " + ok);
        }
        else
        {
            string fail = $"Build APK gagal ({summary.result}) dengan {summary.totalErrors} error. Periksa Console.";
            Debug.LogError("[Plant AR] " + fail);
        }
    }
}
