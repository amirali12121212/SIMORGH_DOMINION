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
            foreach (var scenePath in ScenePaths)
            {
                if (!File.Exists(scenePath))
                {
                    EditorUtility.DisplayDialog(
                        "Scenes are missing",
                        "Generate all game scenes before configuring the Android build. Missing: " + scenePath,
                        "OK");
                    return;
                }
            }

            var buildScenes = new EditorBuildSettingsScene[ScenePaths.Length];
            for (int i = 0; i < ScenePaths.Length; i++)
                buildScenes[i] = new EditorBuildSettingsScene(ScenePaths[i], true);
            EditorBuildSettings.scenes = buildScenes;

            PlayerSettings.productName = "فرمانروایان سیمرغ";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.Android, ApiCompatibilityLevel.NET_Standard_2_1);

            var applicationId = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);
            if (string.IsNullOrWhiteSpace(applicationId) || applicationId.StartsWith("com.example"))
                Debug.LogWarning("[Simorgh Dominion] Set a unique Android Application Identifier in Player Settings before building the APK.");

            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog(
                "Android build configured",
                "The five scenes are registered in build order and Android is configured for ARM64 / IL2CPP. Set a unique Application Identifier, select Android as the active platform, then build a debug APK. No APK was created by this command.",
                "OK");
        }
    }
}
#endif
