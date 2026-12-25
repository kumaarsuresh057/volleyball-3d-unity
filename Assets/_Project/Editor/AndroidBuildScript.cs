#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Volleyball3D.Editor
{
    /// <summary>
    /// Headless CLI & menu build script to compile a REAL Unity 6 LTS Android APK or Play Store AAB.
    /// CLI usage:
    ///   unity-editor -batchmode -nographics -quit -projectPath . -buildTarget Android \
    ///     -executeMethod Volleyball3D.Editor.AndroidBuildScript.BuildAPK
    /// </summary>
    public static class AndroidBuildScript
    {
        private const string ScenePath = "Assets/_Project/Scenes/MainMatch.unity";
        private const string ApkOutput = "Builds/Android/Volleyball3D.apk";
        private const string AabOutput = "Builds/Android/Volleyball3D.aab";

        [MenuItem("Volleyball3D/Build Android APK")]
        public static void BuildAPK() => BuildAndroid(buildAppBundle: false, outputPath: ApkOutput);

        [MenuItem("Volleyball3D/Build Android AAB (Google Play)")]
        public static void BuildAAB() => BuildAndroid(buildAppBundle: true, outputPath: AabOutput);

        private static void BuildAndroid(bool buildAppBundle, string outputPath)
        {
            EnsureSceneExists();

            // Android mobile optimization & store settings
            PlayerSettings.companyName = "KumaarGames";
            PlayerSettings.productName = "Volleyball 3D 6v6";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.kumaar.volleyball3d");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = buildAppBundle;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath) ?? "Builds/Android");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"[AndroidBuildScript] Build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }

            Debug.Log($"[AndroidBuildScript] Succeeded: {outputPath} ({report.summary.totalSize / (1024 * 1024)} MB)");
        }

        private static void EnsureSceneExists()
        {
            if (File.Exists(ScenePath)) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            VolleyballSceneBuilder.BuildScene();
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath) ?? "Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
#endif
