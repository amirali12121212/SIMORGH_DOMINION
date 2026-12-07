#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SimorghDominion.Editor
{
    /// <summary>
    /// Configures the offline Android build after all five scenes have been generated.
    /// It does not create an APK and does not configure or enable in-app purchases.
    /// </summary>
    public static class AndroidBuildConfigurator
    {
        private static readonly string[] ScenePaths =
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/GameScene.unity",
            "Assets/Scenes/ShopScene.unity",
            "Assets/Scenes/ArmyScene.unity",
            "Assets/Scenes/MapScene.unity"
        };

        [MenuItem("Simorgh Dominion/Configure Android Build (IAP Deferred)")]
        public static void Configure()
        {
            ConfigureInternal(true);
        }

        public static void ConfigureInternal(bool showDialog)
        {
            foreach (var scenePath in ScenePaths)
            {
                if (!File.Exists(scenePath))
                {
                    var message = "Generate all game scenes before configuring the Android build. Missing: " + scenePath;
                    if (showDialog)
                    {
                        EditorUtility.DisplayDialog("Scenes are missing", message, "OK");
                        return;
                    }
                    throw new FileNotFoundException(message, scenePath);
                }
            }

            var buildScenes = new EditorBuildSettingsScene[ScenePaths.Length];
            for (int i = 0; i < ScenePaths.Length; i++)
                buildScenes[i] = new EditorBuildSettingsScene(ScenePaths[i], true);
            EditorBuildSettings.scenes = buildScenes;

            PlayerSettings.productName = "فرمانروایان سیمرغ";
            PlayerSettings.bundleVersion = "1.0.0";
            if (PlayerSettings.Android.bundleVersionCode < 1)
                PlayerSettings.Android.bundleVersionCode = 1;

            var currentIdentifier = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);
            if (string.IsNullOrWhiteSpace(currentIdentifier) || (currentIdentifier.StartsWith("com.example") || currentIdentifier.StartsWith("com.DefaultCompany")))
                PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.amirali12121212.simorghdominion");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.Android, ApiCompatibilityLevel.NET_Standard_2_1);

            var applicationId = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);
            if (string.IsNullOrWhiteSpace(applicationId) || (applicationId.StartsWith("com.example") || applicationId.StartsWith("com.DefaultCompany")))
                throw new System.InvalidOperationException("[Simorgh Dominion] Android Application Identifier is missing or still a sample value.");

            AssetDatabase.SaveAssets();
            if (showDialog)
                EditorUtility.DisplayDialog(
                    "Android build configured",
                    "Five scenes registered. Android is configured for ARM64 / IL2CPP. The project is prepared; this command does not create an APK.",
                    "OK");
        }
    }
}
#endif
