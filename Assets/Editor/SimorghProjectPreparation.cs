#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace SimorghDominion.Editor
{
    /// <summary>
    /// One-click generation and pre-build validation for the offline Android game.
    /// This prepares the Unity project but deliberately does not build an APK.
    /// </summary>
    public static class SimorghProjectPreparation
    {
        private static readonly string[] RequiredScenes =
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/GameScene.unity",
            "Assets/Scenes/ShopScene.unity",
            "Assets/Scenes/ArmyScene.unity",
            "Assets/Scenes/MapScene.unity"
        };

        private static readonly string[] RequiredPrefabs =
        {
            "Assets/Prefabs/Buildings/BuildingCard.prefab",
            "Assets/Prefabs/Units/UnitCard.prefab",
            "Assets/Prefabs/Heroes/HeroCard.prefab",
            "Assets/Prefabs/Resources/ResourceChip.prefab",
            "Assets/Prefabs/UI/ScreenButton.prefab",
            "Assets/Prefabs/UI/NavCell.prefab",
            "Assets/Prefabs/Effects/RewardBurst.prefab"
        };

        [MenuItem("Simorgh Dominion/Prepare Complete Project (Before APK Build)")]
        public static void PrepareFromMenu()
        {
            try
            {
                Prepare();
                EditorUtility.DisplayDialog(
                    "Project prepared",
                    "All five scenes, seven prefabs, Persian font asset and Android settings were generated.\n\n" +
                    "Unity compilation, EditMode tests, Play Mode and device testing must still pass before the APK build.",
                    "OK");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Project preparation failed", ex.Message, "OK");
            }
        }

        /// <summary>
        /// Entry point for Unity batchmode:
        /// -executeMethod SimorghDominion.Editor.SimorghProjectPreparation.PrepareForAndroidBuildBatchmode
        /// </summary>
        public static void PrepareForAndroidBuildBatchmode()
        {
            Prepare();
            Debug.Log("[Simorgh Dominion] PREPARATION PASSED. No APK was built.");
        }

        [MenuItem("Simorgh Dominion/Validate Prepared Project")]
        public static void ValidateFromMenu()
        {
            try
            {
                ValidatePreparedProject();
                EditorUtility.DisplayDialog("Pre-build validation passed", "Generated assets and Android build settings are present.", "OK");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Pre-build validation failed", ex.Message, "OK");
            }
        }

        private static void Prepare()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
                throw new InvalidOperationException("Unity is compiling or importing assets. Wait for it to finish, then run preparation again.");

            EditorUtility.DisplayProgressBar("Simorgh Dominion", "Preparing Persian font…", 0.1f);
            try
            {
                PersianFontAssetBuilder.EnsureFontAsset();

                EditorUtility.DisplayProgressBar("Simorgh Dominion", "Building reusable prefabs…", 0.25f);
                GamePrefabFactory.BuildInternal(false);

                EditorUtility.DisplayProgressBar("Simorgh Dominion", "Building gameplay scene…", 0.45f);
                GameSceneBuilder.BuildInternal(false);

                EditorUtility.DisplayProgressBar("Simorgh Dominion", "Building launcher scenes…", 0.65f);
                GameLauncherSceneBuilder.BuildInternal(false);

                EditorUtility.DisplayProgressBar("Simorgh Dominion", "Building deferred shop scene…", 0.8f);
                ShopSceneBuilder.BuildInternal(false);

                EditorUtility.DisplayProgressBar("Simorgh Dominion", "Configuring Android…", 0.92f);
                AndroidBuildConfigurator.ConfigureInternal(false);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            ValidatePreparedProject();
        }

        public static void ValidatePreparedProject()
        {
            var failures = new List<string>();

            for (int i = 0; i < RequiredScenes.Length; i++)
            {
                var path = RequiredScenes[i];
                if (!File.Exists(path) || AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                    failures.Add("Missing generated scene: " + path);
            }

            for (int i = 0; i < RequiredPrefabs.Length; i++)
            {
                var path = RequiredPrefabs[i];
                if (!File.Exists(path) || AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                    failures.Add("Missing generated prefab: " + path);
            }

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/PersianFallback SDF.asset");
            if (font == null)
                failures.Add("Missing Persian TMP font asset: Assets/Fonts/PersianFallback SDF.asset");

            var scenes = EditorBuildSettings.scenes;
            if (scenes == null || scenes.Length != RequiredScenes.Length)
            {
                failures.Add("Build Settings must contain exactly five enabled scenes in the required order.");
            }
            else
            {
                for (int i = 0; i < RequiredScenes.Length; i++)
                {
                    if (!scenes[i].enabled || !string.Equals(scenes[i].path, RequiredScenes[i], StringComparison.Ordinal))
                        failures.Add("Build Settings scene order mismatch at index " + i + ". Expected: " + RequiredScenes[i]);
                }
            }

            var appId = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);
            if (string.IsNullOrWhiteSpace(appId) || appId.StartsWith("com.example", StringComparison.OrdinalIgnoreCase))
                failures.Add("Set a non-sample Android Application Identifier in Player Settings.");

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                Debug.LogWarning("[Simorgh Dominion] Android is configured but is not the active build target. Switch to Android before creating the APK.");

            if (failures.Count > 0)
                throw new InvalidOperationException("Project preparation is incomplete:\n• " + string.Join("\n• ", failures));

            Debug.Log("[Simorgh Dominion] Pre-build validation passed: 5 scenes, 7 prefabs, Persian font, scene order and Android identifier.");
        }
    }
}
#endif
