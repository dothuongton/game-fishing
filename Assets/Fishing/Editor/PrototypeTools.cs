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
    }
}
