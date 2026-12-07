#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace SimorghDominion.Editor
{
    /// <summary>
    /// Builds the RTL main Game Scene from code.
    /// Run INSIDE Unity via:  Simorgh Dominion ▸ Build Game Scene
    ///
    /// Wires:
    ///   GameRoot → GameManager (Awake/Update)
    ///   GameCanvas → GameScreenDirector (panel/nav wiring)
    ///     ├── Background
    ///     ├── TopBar (Title + Balance)
    ///     ├── NavBar (RTL: منو | قلمرو | ارتش | قهرمانان | نقشه | فروشگاه | تنظیمات)
    ///     └── Screen_MainMenu / Screen_Kingdom / Screen_Army / Screen_Heroes /
    ///         Screen_LevelMap / Screen_Reward / Screen_Settings  (placeholders only)
    ///
    /// Runs inside Unity — not verified in the sandbox.
    /// </summary>
    public static class GameSceneBuilder
    {
        const string ScenesFolder = "Assets/Scenes";
        const string ScenePath = ScenesFolder + "/GameScene.unity";
        const string BackgroundPath = "Assets/Art/Environment/env_kingdom_bg.png";

        public static readonly string[] Screens = new[]
        {
            "Screen_MainMenu",
            "Screen_Kingdom",
            "Screen_Army",
            "Screen_Heroes",
            "Screen_LevelMap",
            "Screen_Reward",
            "Screen_Settings",
            "Screen_Missions",
            "Screen_Achievements"
        };

        public static readonly string[] NavLabels = new[]
        {
            "منو", "قلمرو", "ارتش", "قهرمانان", "نقشه", "فروشگاه", "تنظیمات", "مأموریت‌ها", "دستاوردها"
        };

        [MenuItem("Simorgh Dominion/Build Game Scene")]
        public static void Build()
        {
            EnsureFolders();

            // Always build fresh so re-runs never duplicate scene content.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---- Root ----
            var root = new GameObject("GameRoot");
            root.AddComponent<SimorghDominion.Game.GameManager>();

            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            eventSystemGo.AddComponent<StandaloneInputModule>();

            // ---- Canvas (RTL, 1080x1920 portrait) ----
            var canvasGo = new GameObject("GameCanvas");
            canvasGo.AddComponent<RectTransform>();
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            canvasGo.transform.SetParent(root.transform, false);

            // ---- Background ----
            var bg = Panel("Background");
            bg.transform.SetParent(canvasGo.transform, false);
            FullStretch(bg.GetComponent<RectTransform>());
            var bgImg = bg.AddComponent<Image>();
            var bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
            if (bgSprite != null)
            {
                bgImg.sprite = bgSprite;
                bgImg.preserveAspect = true;
                bgImg.color = new Color(0.45f, 0.5f, 0.65f, 1f);
            }
            else
            {
                bgImg.color = new Color(0.07f, 0.09f, 0.15f, 1f);
            }
            bgImg.raycastTarget = false;

            // ---- TopBar (Title + Balance) ----
            var topBar = Panel("TopBar");
            topBar.transform.SetParent(canvasGo.transform, false);
            var topRt = topBar.GetComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0, 1);
            topRt.anchorMax = new Vector2(1, 1);
            topRt.offsetMin = new Vector2(0, -150);
            topRt.offsetMax = new Vector2(0, 0);
            var topImg = topBar.AddComponent<Image>();
            topImg.color = new Color(0.06f, 0.09f, 0.16f, 0.92f);
            topImg.raycastTarget = false;

            var title = Panel("Title");
            title.transform.SetParent(topBar.transform, false);
            var titleRt = title.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(1, 0.5f);
            titleRt.anchorMax = new Vector2(1, 0.5f);
            titleRt.pivot = new Vector2(1, 0.5f);
            titleRt.offsetMin = new Vector2(-400, -28);
            titleRt.offsetMax = new Vector2(-30, 28);
            var titleText = title.AddComponent<TextMeshProUGUI>();
            titleText.text = "فرمانروایان سیمرغ";
            titleText.fontSize = 40;
            titleText.color = new Color(0.95f, 0.88f, 0.65f);
            titleText.alignment = TextAlignmentOptions.CenterRight;
            titleText.raycastTarget = false;

            var balance = Panel("Balance");
            balance.transform.SetParent(topBar.transform, false);
            var balanceRt = balance.GetComponent<RectTransform>();
            balanceRt.anchorMin = new Vector2(0, 0.5f);
            balanceRt.anchorMax = new Vector2(0, 0.5f);
            balanceRt.pivot = new Vector2(0, 0.5f);
            balanceRt.offsetMin = new Vector2(30, -26);
            balanceRt.offsetMax = new Vector2(430, 26);
            var balanceText = balance.AddComponent<TextMeshProUGUI>();
            balanceText.text = "طلا ◉  چوب ◉";
            balanceText.fontSize = 22;
            balanceText.color = new Color(0.62f, 0.95f, 0.62f);
            balanceText.alignment = TextAlignmentOptions.Center;
            balanceText.raycastTarget = false;

            // ---- NavBar (RTL, 7 cells) ----
            var nav = Panel("NavBar");
            nav.transform.SetParent(canvasGo.transform, false);
            var navRt = nav.GetComponent<RectTransform>();
            navRt.anchorMin = new Vector2(0, 0);
            navRt.anchorMax = new Vector2(1, 0);
            navRt.offsetMin = new Vector2(0, 0);
            navRt.offsetMax = new Vector2(0, 150);
            var navImg = nav.AddComponent<Image>();
            navImg.color = new Color(0.06f, 0.09f, 0.15f, 0.98f);
            navImg.raycastTarget = true;

            var navGrid = nav.AddComponent<GridLayoutGroup>();
            navGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            navGrid.constraintCount = NavLabels.Length;
            navGrid.startCorner = GridLayoutGroup.Corner.LowerRight;
            navGrid.spacing = new Vector2(4, 4);
            // Fit whatever number of nav buttons we ship into the 1080-wide canvas.
            float available = 1080f - 12f;                    // canvas minus nav padding
            float cell = (available - 4f * (NavLabels.Length - 1)) / NavLabels.Length;
            navGrid.cellSize = new Vector2(cell, 130);
            navGrid.padding = new RectOffset(6, 6, 6, 6);
            navGrid.childAlignment = TextAnchor.MiddleCenter;

            var navButtons = new List<GameObject>();
            for (int i = 0; i < NavLabels.Length; i++)
            {
                var btn = Panel($"NavButton_{i}");
                btn.transform.SetParent(nav.transform, false);
                var btnImg = btn.AddComponent<Image>();
                btnImg.color = new Color(0.14f, 0.18f, 0.28f, 1f);
                btnImg.raycastTarget = true;

                var button = btn.AddComponent<Button>();
                button.targetGraphic = btnImg;

                var labelGo = Panel("Label");
                labelGo.transform.SetParent(btn.transform, false);
                FullStretch(labelGo.GetComponent<RectTransform>());
                var labelText = labelGo.AddComponent<TextMeshProUGUI>();
                labelText.text = NavLabels[i];
                labelText.fontSize = 18;
                labelText.color = new Color(0.9f, 0.88f, 0.82f);
                labelText.alignment = TextAlignmentOptions.Center;
                labelText.raycastTarget = false;
                navButtons.Add(btn);
            }

            // ---- Screens (placeholders inside the matching panels) ----
            var screenRoot = Panel("ScreenRoot");
            screenRoot.transform.SetParent(canvasGo.transform, false);
            var screenRootRt = screenRoot.GetComponent<RectTransform>();
            screenRootRt.anchorMin = new Vector2(0, 0);
            screenRootRt.anchorMax = new Vector2(1, 1);
            screenRootRt.offsetMin = new Vector2(0, 150);
            screenRootRt.offsetMax = new Vector2(0, -150);
            screenRoot.AddComponent<Image>().color = new Color(0.04f, 0.06f, 0.11f, 0.95f);

            foreach (var name in Screens)
            {
                var screen = Panel(name);
                screen.transform.SetParent(screenRoot.transform, false);
                var rt = screen.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                var img = screen.AddComponent<Image>();
                img.color = new Color(0.05f, 0.08f, 0.14f, 1f);
                img.raycastTarget = true;

                var lbl = Panel("Placeholder");
                lbl.transform.SetParent(screen.transform, false);
                FullStretch(lbl.GetComponent<RectTransform>());
                var text = lbl.AddComponent<TextMeshProUGUI>();
                text.text = name.Replace("Screen_", "");
                text.fontSize = 40;
                text.color = new Color(0.62f, 0.65f, 0.78f);
                text.alignment = TextAlignmentOptions.Center;
                text.raycastTarget = false;

                // Only the main menu is visible on scene entry.
                if (!name.Contains("MainMenu"))
                    screen.SetActive(false);
            }

            // ---- GameScreenDirector (view-wiring) ----
            var director = root.AddComponent<SimorghDominion.Game.UI.GameScreenDirector>();
            SetProperty(director, "_balanceLabel", balanceText);
            SetProperty(director, "_screenRoot", screenRoot.transform);
            SetProperty(director, "_navRoot", nav.transform);

            // Runtime-built panels bind the existing pure gameplay controllers.
            var runtimeView = root.AddComponent<SimorghDominion.Game.UI.GameSceneRuntimeView>();
            AssignArtSprites(runtimeView);

            // ---- Save scene ----
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "Game Scene built",
                "GameScene.unity was built with GameManager + GameScreenDirector + RTL panels + nav bar.\n\n" +
                "Screens are functional shells (placeholder labels); wiring views (buildings/army/heroes) is done in-engine.\n\n" +
                "Not run in this sandbox. Open the scene and press Play.",
                "OK");
        }

        // ---------------- Helpers ----------------

        private static void AssignArtSprites(SimorghDominion.Game.UI.GameSceneRuntimeView target)
        {
            var sprites = new List<Sprite>();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }
                if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
                if (importer.isReadable) { importer.isReadable = false; changed = true; }
                if (importer.maxTextureSize != 2048) { importer.maxTextureSize = 2048; changed = true; }
                if (importer.textureCompression != TextureImporterCompression.Compressed)
                {
                    importer.textureCompression = TextureImporterCompression.Compressed;
                    importer.compressionQuality = 80;
                    changed = true;
                }
                if (changed) importer.SaveAndReimport();

                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null) sprites.Add(sprite);
            }

            var serialized = new SerializedObject(target);
            var art = serialized.FindProperty("_artSprites");
            if (art == null)
            {
                Debug.LogWarning("[GameSceneBuilder] _artSprites field was not found on GameSceneRuntimeView.");
                return;
            }

            art.arraySize = sprites.Count;
            for (int i = 0; i < sprites.Count; i++)
                art.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            serialized.ApplyModifiedProperties();
        }

        private static void SetProperty(UnityEngine.Object target, string property, UnityEngine.Object value)
        {
            if (target == null) return;
            var so = new UnityEditor.SerializedObject(target);
            var prop = so.FindProperty(property);
            if (prop == null)
            {
                Debug.LogWarning($"[GameSceneBuilder] Missing property '{property}' on {target.GetType().Name}");
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedProperties();
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(ScenesFolder))
                AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");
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
