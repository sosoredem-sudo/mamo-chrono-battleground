#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MAMO.Editor
{
    /// <summary>
    /// Configures Android 14 ARM64 Landscape APK settings for com.mamo.chronobattleground
    /// and executes headless or interactive builds with strict success verification.
    /// </summary>
    public static class AndroidBuildScript
    {
        public const string PackageId = "com.mamo.chronobattleground";
        public const string OutputDirectory = "Builds/Android";
        public const string ApkFileName = "MAMO_ChronoBattleground.apk";

        [MenuItem("MAMO/2. Apply Android 14 ARM64 Build Settings")]
        public static void ApplyAndroidSettings()
        {
            PlayerSettings.companyName = "MAMO Studios";
            PlayerSettings.productName = "MAMO: Chrono Battleground";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;

            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, PackageId);
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            // Android 14+ (API 34)
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)34;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)34;

            // Landscape orientation locked for third-person shooter ergonomics
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // APK output (not AAB) for direct Android 14 installation
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            // Mid-range mobile optimization settings
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Medium);

            AssetDatabase.SaveAssets();
            Debug.Log("[MAMO] Applied Android 14 ARM64 APK settings: " + PackageId);
        }

        [MenuItem("MAMO/3. Build Android ARM64 APK")]
        public static void BuildAndroidApk()
        {
            try
            {
                BattleArenaSceneBuilder.BuildAllAssetsAndScenes();
                ApplyAndroidSettings();

                Directory.CreateDirectory(OutputDirectory);
                string outputPath = Path.Combine(OutputDirectory, ApkFileName);

                string[] scenes =
                {
                    "Assets/Scenes/MainMenu.unity",
                    "Assets/Scenes/BattleArena.unity"
                };

                var options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = outputPath,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;

                if (summary.result == BuildResult.Succeeded && File.Exists(outputPath))
                {
                    long sizeBytes = new FileInfo(outputPath).Length;
                    Debug.Log($"[MAMO] APK BUILD SUCCEEDED: {outputPath} ({sizeBytes / (1024f * 1024f):F2} MB)");
                    if (Application.isBatchMode) EditorApplication.Exit(0);
                    return;
                }

                Debug.LogError($"[MAMO] APK BUILD FAILED: result={summary.result}, errors={summary.totalErrors}");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }
    }
}
#endif
