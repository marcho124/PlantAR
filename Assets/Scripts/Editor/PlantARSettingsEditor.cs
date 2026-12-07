using System.IO;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using Vuforia;

// Mengatur konfigurasi Android, Built-in Render Pipeline, dan Vuforia Engine (License Key & API Level 29).
public static class PlantARSettingsEditor
{
    private const string DefaultPackageId = "com.plantar.edukasisdgs";
    private const string ARCoreLoaderType = "UnityEngine.XR.ARCore.ARCoreLoader";
    private const string VuforiaConfigAssetPath = "Assets/Resources/VuforiaConfiguration.asset";

    // Kunci lisensi Vuforia Engine (Basic License) milik pengguna
    private const string VuforiaLicenseKey =
        "AbIaQKj/////AAABmR0t58zaDErfrD+TQhFmFQ1G7i7gf3Rj8VKcsCQDVPkblBgHYVW07E61aLSF6nKSb+wIy8izzXFHcRkpqUroYFJZPCj2XIKbdYLLXJGXDvPzqmaf3CRL9rVHc8TMe41fV8HFpqAK3L24XdytNNwkzuoZadJ89r+aFANAxs9GbkE8Th3OPR5cKRwoEzZccKTl2fdwUoPLhxwhT5ocJPoRdnP/tsKfl2lEQjajRcwDr/kJp87031MB6E81wOKN3oyvGxoS7irxbSh7IgjuCzAIgHYiAmKRbGwLtrs68sJrGsoZos3Xr3G6tQOPUiLaonUwsaTuVpQQMN+Otd/WJWv8inCxTnJenAfhdIHyEesxf1nG";

    [MenuItem("Tools/Plant AR/Setup Android Settings", false, 1)]
    public static void SetupAndroidSettings()
    {
        // 1. Pastikan proyek memakai Built-in Render Pipeline (nonaktifkan URP).
        SwitchToBuiltInRenderPipeline();

        // 2. Pindah ke target build Android jika belum aktif.
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        }

        // 3. Terapkan PlayerSettings Android: IL2CPP, ARM64, Min API 29 (syarat Vuforia 11.4.4), OpenGLES3 saja.
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;

        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

        string currentAppId = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);
        if (string.IsNullOrEmpty(currentAppId) || currentAppId.Contains("DefaultCompany"))
        {
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, DefaultPackageId);
        }

        // 4. Nonaktifkan ARCore XR Loader agar kamera dikelola langsung oleh Vuforia Engine.
        bool arCoreRemoved = DisableARCoreLoader();

        // 5. Terapkan License Key & konfigurasi Vuforia Engine.
        bool vuforiaSaved = ConfigureVuforia();

        AssetDatabase.SaveAssets();
        ReimportModelsIfUsingURP();

        string msg =
            "Pengaturan Android & Vuforia selesai:\n" +
            "- Render Pipeline: Built-in (URP dinonaktifkan)\n" +
            "- Scripting Backend: IL2CPP\n" +
            "- Target Architecture: ARM64\n" +
            "- Min SDK: API Level 29 (Android 10.0)\n" +
            "- Graphics API: OpenGLES3 saja\n" +
            $"- ARCore XR Loader dinonaktifkan: {(arCoreRemoved ? "Ya" : "Sudah nonaktif")}\n" +
            $"- Vuforia License Key & Config: {(vuforiaSaved ? "Tersimpan" : "Periksa Vuforia Configuration")}";

        Debug.Log("[Plant AR] " + msg);
    }

    private static bool ConfigureVuforia()
    {
        var config = VuforiaConfiguration.Instance;
        if (config == null)
            return false;

        if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(config)))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            AssetDatabase.CreateAsset(config, VuforiaConfigAssetPath);
        }

        config.Vuforia.LicenseKey = VuforiaLicenseKey;
        config.Vuforia.MaxSimultaneousImageTargets = 4;

        var so = new SerializedObject(config);
        var thirdPartyProp = so.FindProperty("deviceTracker.thirdPartyARCoreClientDetected");
        if (thirdPartyProp != null)
            thirdPartyProp.boolValue = false;

        // Matikan Extended/Device Tracker otomatis agar model 3D langsung hilang saat marker dijauhkan.
        var autoStartTrackerProp = so.FindProperty("deviceTracker.autoStartTracker");
        if (autoStartTrackerProp != null)
            autoStartTrackerProp.boolValue = false;

        so.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(config);
        return true;
    }

    private static void SwitchToBuiltInRenderPipeline()
    {
        if (GraphicsSettings.defaultRenderPipeline != null)
            GraphicsSettings.defaultRenderPipeline = null;

        int currentLevel = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            if (QualitySettings.renderPipeline != null)
                QualitySettings.renderPipeline = null;
        }
        QualitySettings.SetQualityLevel(currentLevel, false);
    }

    private static bool DisableARCoreLoader()
    {
        if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perBuildTarget)
            || perBuildTarget == null)
        {
            return false;
        }

        var androidSettings = perBuildTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
        if (androidSettings == null || androidSettings.Manager == null)
            return false;

        if (XRPackageMetadataStore.IsLoaderAssigned(ARCoreLoaderType, BuildTargetGroup.Android))
        {
            bool removed = XRPackageMetadataStore.RemoveLoader(androidSettings.Manager, ARCoreLoaderType, BuildTargetGroup.Android);
            EditorUtility.SetDirty(androidSettings);
            EditorUtility.SetDirty(perBuildTarget);
            return removed;
        }
        return false;
    }

    private static void ReimportModelsIfUsingURP()
    {
        const string modelsFolder = "Assets/Models";
        if (!AssetDatabase.IsValidFolder(modelsFolder)) return;

        string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { modelsFolder });
        foreach (string guid in modelGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) continue;

            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) continue;

            var renderer = go.GetComponentInChildren<Renderer>(true);
            if (renderer != null && renderer.sharedMaterial != null &&
                renderer.sharedMaterial.shader != null &&
                renderer.sharedMaterial.shader.name.Contains("Universal Render Pipeline"))
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
        }
    }
}
