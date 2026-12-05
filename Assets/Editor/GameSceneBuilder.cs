#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SimorghDominion.Editor
{
    /// <summary>
    /// Builds the RTL main Game Scene skeleton from code.
    /// Run INSIDE Unity via:  Simorgh Dominion ▸ Build Game Scene
    ///
    /// This is a SKELETON — real screen views (Kingdom, Army, Heroes, Level Map,
    /// Reward Window, Settings) are to be wired in-engine against the pure C#
    /// screen logic. Not verified in this sandbox.
    /// </summary>
    public static class GameSceneBuilder
    {
        const string ScenesFolder = "Assets/Scenes";
        const string ScenePath = ScenesFolder + "/GameScene.unity";

        [MenuItem("Simorgh Dominion/Build Game Scene")]
        public static void Build()
        {
            EnsureFolders();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---- Root ----
            var root = new GameObject("GameRoot");
            var gameManager = root.AddComponent<SimorghDominion.Game.GameManager>();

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

            // ---- Background ----
            var bg = Panel("Background");
            FullStretch(bg.GetComponent<RectTransform>());
            var bgImg = bg.AddComponent<Image>();
            var bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Environment/env_kingdom_bg.png");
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

            // ---- Top bar ----
            var topBar = Panel("TopBar");
            var topBarRt = topBar.GetComponent<RectTransform>();
            topBarRt.anchorMin = new Vector2(0, 1);
            topBarRt.anchorMax = new Vector2(1, 1);
            topBarRt.offsetMin = new Vector2(0, -150);
            topBarRt.offsetMax = new Vector2(0, 0);
            var topBarImg = topBar.AddComponent<Image>();
            topBarImg.color = new Color(0.06f, 0.09f, 0.16f, 0.92f);
            topBarImg.raycastTarget = false;

            var title = Panel("Title");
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

            var balanceGo = Panel("Balance");
            var balanceRt = balanceGo.GetComponent<RectTransform>();
            balanceRt.anchorMin = new Vector2(0, 0.5f);
            balanceRt.anchorMax = new Vector2(0, 0.5f);
            balanceRt.pivot = new Vector2(0, 0.5f);
            balanceRt.offsetMin = new Vector2(30, -26);
            balanceRt.offsetMax = new Vector2(280, 26);
            var balanceText = balanceGo.AddComponent<TextMeshProUGUI>();
            balanceText.text = "طلا ◉   چوب ◉";
            balanceText.fontSize = 24;
            balanceText.color = new Color(0.62f, 0.95f, 0.62f);
            balanceText.alignment = TextAlignmentOptions.Center;
            balanceText.raycastTarget = false;

            // ---- Bottom nav (RTL) ----
            var nav = Panel("NavBar");
            var navRt = nav.GetComponent<RectTransform>();
            navRt.anchorMin = new Vector2(0, 0);
            navRt.anchorMax = new Vector2(1, 0);
            navRt.offsetMin = new Vector2(0, 0);
            navRt.offsetMax = new Vector2(0, 150);
            var navImg = nav.AddComponent<Image>();
            navImg.color = new Color(0.06f, 0.09f, 0.15f, 0.98f);
            navImg.raycastTarget = true;
            var navGrid = nav.AddComponent<UnityEngine.UI.GridLayoutGroup>();
            navGrid.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
            navGrid.constraintCount = 7;
            navGrid.spacing = new Vector2(4, 4);
            navGrid.cellSize = new Vector2(150, 130);
            navGrid.padding = new RectOffset(6, 6, 6, 6);
            navGrid.childAlignment = TextAnchor.MiddleCenter;

            var navLabels = new[] { "منو", "قلمرو", "ارتش", "قهرمانان", "نقشه", "فروشگاه", "تنظیمات" };
            for (int i = 0; i < navLabels.Length; i++)
            {
                var btn = Panel($"NavButton_{i}");
                btn.transform.SetParent(nav.transform, false);
                var btnImg = btn.AddComponent<Image>();
                btnImg.color = new Color(0.14f, 0.18f, 0.28f, 1f);
                btnImg.raycastTarget = true;
                var btn = btn.AddComponent<Button>();
                btn.targetGraphic = btnImg;
                var label = Panel("Label");
                label.transform.SetParent(btn.transform, false);
                FullStretch(label.GetComponent<RectTransform>());
                var labelText = label.AddComponent<TextMeshProUGUI>();
                labelText.text = navLabels[i];
                labelText.fontSize = 22;
                labelText.color = new Color(0.9f, 0.88f, 0.82f);
                labelText.alignment = TextAlignmentOptions.Center;
                labelText.raycastTarget = false;
            }

            // ---- Placeholder screen panels ----
            var screenNames = new[] { "Screen_MainMenu", "Screen_Kingdom", "Screen_Army", "Screen_Heroes", "Screen_LevelMap", "Screen_Reward", "Screen_Settings" };
            foreach (var name in screenNames)
            {
                var screen = Panel(name);
                screen.transform.SetParent(canvasGo.transform, false);
                var rt = screen.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0, 0);
                rt.anchorMax = new Vector2(1, 1);
                rt.offsetMin = new Vector2(0, 150);
                rt.offsetMax = new Vector2(0, -150);
                var img = screen.AddComponent<Image>();
                img.color = new Color(0.05f, 0.08f, 0.14f, 0.96f);
                img.raycastTarget = true;
                var lbl = Panel("Placeholder");
                lbl.transform.SetParent(screen.transform, false);
                FullStretch(lbl.GetComponent<RectTransform>());
                var text = lbl.AddComponent<TextMeshProUGUI>();
                text.text = name.Replace("Screen_", "");
                text.fontSize = 48;
                text.color = new Color(0.6f, 0.62f, 0.72f);
                text.alignment = TextAlignmentOptions.Center;
                text.raycastTarget = false;

                if (!name.Contains("MainMenu"))
                    screen.SetActive(false);
            }

            // ---- Parent back into scene root ----
            canvasGo.transform.SetParent(root.transform, false);

            // ---- Save scene ----
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "Game Scene built",
                "GameScene.unity was built with a GameManager root, RTL Canvas, top bar, nav bar and placeholder screens.\n\n" +
                "Real screen wiring (views + hub + nav buttons) is done in-engine.\n" +
                "Not run in this sandbox. Open the scene and press Play.",
                "OK");
        }

        // ---------------- Helpers ----------------

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Game"))
                AssetDatabase.CreateFolder("Assets/Prefabs", "Game");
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
