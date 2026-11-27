using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VanCan.Editor
{
    public static class PrototypeTools
    {
        private const string ScenePath = "Assets/Fishing/Scenes/Bootstrap.unity";

        public static void VerifyBootstrap()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath);
            FishingGame game = UnityEngine.Object.FindObjectOfType<FishingGame>();
            EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
            if (!scene.isLoaded || game == null || !game.isActiveAndEnabled || Camera.main == null ||
                buildScenes.Length == 0 || !buildScenes[0].enabled || buildScenes[0].path != ScenePath)
            {
                throw new InvalidOperationException("Bootstrap scene or build configuration is incomplete.");
            }

            Debug.Log("Fishing prototype bootstrap verified.");
        }

        public static void BuildMac()
        {
            VerifyBootstrap();
            string output = Environment.GetEnvironmentVariable("VAN_CAN_BUILD_PATH");
            if (string.IsNullOrWhiteSpace(output))
            {
                output = Path.Combine("Build", "VanCan.app");
            }

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None,
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException("macOS build failed: " + report.summary.result);
            }
        }

        public static void BuildAndroid()
        {
            VerifyBootstrap();
            string[] arguments = Environment.GetCommandLineArgs();
            int outputArgument = Array.IndexOf(arguments, "-buildOutput");
            string output = outputArgument >= 0 && outputArgument + 1 < arguments.Length
                ? arguments[outputArgument + 1]
                : Path.Combine("Build", "Android", "VanCan.apk");
            output = Path.GetFullPath(output);
            if (!string.Equals(Path.GetExtension(output), ".apk", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("The Android output path must end in .apk.", nameof(output));

            Directory.CreateDirectory(Path.GetDirectoryName(output));
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Android APK build failed: " + report.summary.result);

            Debug.Log("Android APK built at " + output);
        }
    }
}
