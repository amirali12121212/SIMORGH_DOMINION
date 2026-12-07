#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEditor.Events;
using TMPro;
using RTLTMPro;

namespace SimorghDominion.Editor
{
    /// <summary>
    /// Builds the launcher scenes (MainMenu / ArmyScene / MapScene). Each is a
    /// thin launcher with a canvas + logo + "Enter the game" button wired to
    /// SceneBootstrapper, which loads GameScene and navigates to the requested
    /// panel. Run via:  Simorgh Dominion ▸ Build Launcher Scenes
    /// </summary>
    public static class GameLauncherSceneBuilder
    {
        const string ScenesFolder = "Assets/Scenes";
        const string PersianFontPath = "Assets/Fonts/PersianFallback SDF.asset";

        [MenuItem("Simorgh Dominion/Build Launcher Scenes")]
        public static void Build()
        {
            BuildInternal(true);
        }

        public static void BuildInternal(bool showDialog)
        {
            if (!AssetDatabase.IsValidFolder(ScenesFolder))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            BuildLauncher("MainMenu.unity",
                          "فرمانروایان سیمرغ",
                          "شروع بازی",
                          SimorghDominion.Game.UI.GameScreen.MainMenu);
            BuildLauncher("ArmyScene.unity",
                          "فرمانروایان سیمرغ",
                          "فتح خیل",
                          SimorghDominion.Game.UI.GameScreen.Army);
            BuildLauncher("MapScene.unity",
                          "فرمانروایان سیمرغ",
                          "نقشه مراحل",
                          SimorghDominion.Game.UI.GameScreen.LevelMap);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (showDialog)
                EditorUtility.DisplayDialog("Launcher scenes built",
                    "MainMenu.unity, ArmyScene.unity, MapScene.unity were built.",
                    "OK");
        }

        private static void BuildLauncher(string sceneFileName, string title, string buttonLabel, SimorghDominion.Game.UI.GameScreen targetScreen)
        {
            var path = ScenesFolder + "/" + sceneFileName;

            // Remove the old .unity file if it exists so the saved scene is fresh
            if (System.IO.File.Exists(path))
                System.IO.File.Delete(path);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Launcher root
            var root = new GameObject("LauncherRoot");
            var bootstrapper = root.AddComponent<SimorghDominion.Game.UI.SceneBootstrapper>();
            SetPropertyTargetScreen(bootstrapper, targetScreen);

            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            eventSystemGo.AddComponent<StandaloneInputModule>();

            // Canvas + background
            var canvasGo = new GameObject("LauncherCanvas");
            canvasGo.AddComponent<RectTransform>();
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            canvasGo.transform.SetParent(root.transform, false);

            var bg = Panel("Background");
            bg.transform.SetParent(canvasGo.transform, false);
            FullStretch(bg.GetComponent<RectTransform>());
            var bgImg = bg.AddComponent<Image>();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Environment/env_kingdom_bg.png");
            if (sprite != null) { bgImg.sprite = sprite; bgImg.preserveAspect = true; bgImg.color = new Color(0.45f, 0.5f, 0.65f, 1f); }
            else { bgImg.color = new Color(0.07f, 0.09f, 0.15f, 1f); }
            bgImg.raycastTarget = false;

            // Logo / title
            var titleGo = Panel("Title");
            titleGo.transform.SetParent(canvasGo.transform, false);
            var titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 0.72f);
            titleRt.anchorMax = new Vector2(0.5f, 0.72f);
            titleRt.pivot = new Vector2(0.5f, 0.5f);
            titleRt.sizeDelta = new Vector2(900, 160);
            var persianFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PersianFontPath);
            var titleText = titleGo.AddComponent<RTLTextMeshPro>();
            if (persianFont != null) titleText.font = persianFont;
            titleText.Farsi = true;
            titleText.FixTags = true;
            titleText.ForceFix = true;
            titleText.text = title;
            titleText.fontSize = 56;
            titleText.color = new Color(0.95f, 0.88f, 0.65f);
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.raycastTarget = false;

            // Button (centered)
            var btn = Panel("StartButton");
            btn.transform.SetParent(canvasGo.transform, false);
            var btnRt = btn.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.5f, 0.38f);
            btnRt.anchorMax = new Vector2(0.5f, 0.38f);
            btnRt.pivot = new Vector2(0.5f, 0.5f);
            btnRt.sizeDelta = new Vector2(560, 140);
            var btnImg = btn.AddComponent<Image>();
            btnImg.color = new Color(0.18f, 0.45f, 0.28f, 1f);
            var button = btn.AddComponent<Button>();
            button.targetGraphic = btnImg;
            UnityEventTools.AddPersistentListener(button.onClick, bootstrapper.Begin);

            var label = Panel("Label");
            label.transform.SetParent(btn.transform, false);
            FullStretch(label.GetComponent<RectTransform>());
            var labelText = label.AddComponent<TextMeshProUGUI>();
            if (persianFont != null) labelText.font = persianFont;
            labelText.Farsi = true;
            labelText.FixTags = true;
            labelText.ForceFix = true;
            labelText.text = buttonLabel;
            labelText.fontSize = 36;
            labelText.color = Color.white;
            labelText.alignment = TextAlignmentOptions.Center;
            labelText.raycastTarget = false;

            // Save
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void SetPropertyTargetScreen(SimorghDominion.Game.UI.SceneBootstrapper bootstrapper, SimorghDominion.Game.UI.GameScreen target)
        {
            var so = new UnityEditor.SerializedObject(bootstrapper);
            var prop = so.FindProperty("_targetScreen");
            if (prop == null)
            {
                Debug.LogWarning("[GameLauncherSceneBuilder] Missing _targetScreen on SceneBootstrapper");
                return;
            }
            prop.enumValueIndex = (int)target;
            so.ApplyModifiedProperties();
        }

        private static GameObject Panel(string name)
        {
            var go = new GameObject(name);
            go.AddComponent<RectTransform>();
            return go;
        }

        private static void FullStretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
#endif
