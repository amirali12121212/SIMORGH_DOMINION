#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RTLTMPro;

namespace SimorghDominion.Editor
{
    /// <summary>
    /// Builds reusable prefabs for the game UI from code.
    /// Run INSIDE Unity via:  Simorgh Dominion ▸ Build Game Prefabs
    ///
    /// Prefab classes (unit-agnostic, data-driven — no per-instance prefabs):
    ///   Assets/Prefabs/Buildings/BuildingCard.prefab
    ///   Assets/Prefabs/Units/UnitCard.prefab
    ///   Assets/Prefabs/Heroes/HeroCard.prefab
    ///   Assets/Prefabs/Resources/ResourceChip.prefab
    ///   Assets/Prefabs/UI/ScreenButton.prefab
    ///   Assets/Prefabs/UI/NavCell.prefab
    ///   Assets/Prefabs/Effects/RewardBurst.prefab
    /// </summary>
    public static class GamePrefabFactory
    {
        const string PrefabRoot = "Assets/Prefabs";

        [MenuItem("Simorgh Dominion/Build Game Prefabs")]
        public static void Build()
        {
            BuildInternal(true);
        }

        public static void BuildInternal(bool showDialog)
        {
            EnsureFolder(PrefabRoot + "/Buildings");
            EnsureFolder(PrefabRoot + "/Units");
            EnsureFolder(PrefabRoot + "/Heroes");
            EnsureFolder(PrefabRoot + "/Resources");
            EnsureFolder(PrefabRoot + "/UI");
            EnsureFolder(PrefabRoot + "/Effects");

            BuildBuildingCardPrefab();
            BuildUnitCardPrefab();
            BuildHeroCardPrefab();
            BuildResourceChipPrefab();
            BuildScreenButtonPrefab();
            BuildNavCellPrefab();
            BuildRewardBurstPrefab();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (showDialog)
                EditorUtility.DisplayDialog("Prefabs built",
                    "7 prefabs built under Assets/Prefabs/{Buildings,Units,Heroes,Resources,UI,Effects}.",
                    "OK");
        }

        // ---------------- Helpers ----------------

        private static void EnsureFolder(string path)
        {
            var parts = path.Split('/');
            string current = "";
            for (int i = 0; i < parts.Length; i++)
            {
                var prefix = current == "" ? "" : current + "/";
                current = prefix + parts[i];
                if (i == 0) continue; // Assets folder always exists
                if (!AssetDatabase.IsValidFolder(current))
                {
                    var parent = current.Substring(0, current.LastIndexOf('/'));
                    AssetDatabase.CreateFolder(parent, parts[i]);
                }
            }
        }

        private static void DeleteIfExists(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path) != null)
                AssetDatabase.DeleteAsset(path);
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

        private static Sprite LoadSprite(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void BuildLabel(GameObject parent, string text, float fontSize, Color color,
                                       TextAlignmentOptions alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 sizeDelta)
        {
            var label = Panel("Label");
            label.transform.SetParent(parent.transform, false);
            var rt = label.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.sizeDelta = sizeDelta;
            var txt = label.AddComponent<RTLTextMeshPro>();
            var persianFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/PersianFallback SDF.asset");
            if (persianFont != null) txt.font = persianFont;
            txt.Farsi = true;
            txt.FixTags = true;
            txt.ForceFix = true;
            txt.text = text;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = alignment;
            txt.raycastTarget = false;
        }

        // ---------------- Prefabs ----------------

        private static void BuildBuildingCardPrefab()
        {
            var path = PrefabRoot + "/Buildings/BuildingCard.prefab";
            DeleteIfExists(path);

            var root = Panel("BuildingCard");
            root.AddComponent<Image>();
            root.GetComponent<Image>().color = new Color(0.13f, 0.18f, 0.27f, 0.96f);
            root.GetComponent<Image>().raycastTarget = false;

            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0, 240);

            // Icon
            var icon = Panel("Icon");
            icon.transform.SetParent(root.transform, false);
            var iconRt = icon.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(100, 100);
            var iconImg = icon.AddComponent<Image>();
            iconImg.color = new Color(0.18f, 0.24f, 0.35f, 1f);
            iconImg.raycastTarget = false;

            BuildLabel(root, "نام ساختمان", 28, new Color(0.96f, 0.94f, 0.85f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.18f), new Vector2(0.95f, 0.42f), new Vector2(0.5f, 0.5f), new Vector2(0, 0));
            BuildLabel(root, "سطح ۱", 22, new Color(0.7f, 0.74f, 0.85f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.18f), new Vector2(0.5f, 0.5f), new Vector2(0, 0));

            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void BuildUnitCardPrefab()
        {
            var path = PrefabRoot + "/Units/UnitCard.prefab";
            DeleteIfExists(path);

            var root = Panel("UnitCard");
            var rootImg = root.AddComponent<Image>();
            rootImg.color = new Color(0.11f, 0.16f, 0.24f, 0.96f);
            rootImg.raycastTarget = false;
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 180);

            BuildLabel(root, "نام نیرو", 26, new Color(0.96f, 0.94f, 0.85f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.45f), new Vector2(0.95f, 0.78f), new Vector2(0.5f, 0.5f), new Vector2(0, 0));
            BuildLabel(root, "تعداد ◉  حمله ◉", 20, new Color(0.7f, 0.74f, 0.85f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.40f), new Vector2(0.5f, 0.5f), new Vector2(0, 0));

            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void BuildHeroCardPrefab()
        {
            var path = PrefabRoot + "/Heroes/HeroCard.prefab";
            DeleteIfExists(path);

            var root = Panel("HeroCard");
            var rootImg = root.AddComponent<Image>();
            rootImg.color = new Color(0.15f, 0.13f, 0.24f, 0.96f);
            rootImg.raycastTarget = false;
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 200);

            BuildLabel(root, "نام قهرمان", 26, new Color(0.98f, 0.95f, 0.72f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.45f), new Vector2(0.95f, 0.82f), new Vector2(0.5f, 0.5f), new Vector2(0, 0));
            BuildLabel(root, "قدرت: ◉", 22, new Color(0.7f, 0.74f, 0.85f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.38f), new Vector2(0.5f, 0.5f), new Vector2(0, 0));

            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void BuildResourceChipPrefab()
        {
            var path = PrefabRoot + "/Resources/ResourceChip.prefab";
            DeleteIfExists(path);

            var root = Panel("ResourceChip");
            var rootImg = root.AddComponent<Image>();
            rootImg.color = new Color(0.18f, 0.20f, 0.32f, 0.95f);
            rootImg.raycastTarget = false;
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(140, 64);

            BuildLabel(root, "🪙  ۰", 22, new Color(0.95f, 0.92f, 0.78f), TextAlignmentOptions.Center,
                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), new Vector2(0.5f, 0.5f), new Vector2(0, 0));

            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void BuildScreenButtonPrefab()
        {
            var path = PrefabRoot + "/UI/ScreenButton.prefab";
            DeleteIfExists(path);

            var root = Panel("ScreenButton");
            var rootImg = root.AddComponent<Image>();
            rootImg.color = new Color(0.18f, 0.45f, 0.28f, 1f);
            rootImg.raycastTarget = true;

            var btn = root.AddComponent<Button>();
            btn.targetGraphic = rootImg;

            root.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 120);

            BuildLabel(root, "دکمه", 30, Color.white, TextAlignmentOptions.Center,
                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), new Vector2(0.5f, 0.5f), new Vector2(0, 0));

            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void BuildNavCellPrefab()
        {
            var path = PrefabRoot + "/UI/NavCell.prefab";
            DeleteIfExists(path);

            var root = Panel("NavCell");
            var rootImg = root.AddComponent<Image>();
            rootImg.color = new Color(0.14f, 0.18f, 0.28f, 1f);
            rootImg.raycastTarget = true;
            var btn = root.AddComponent<Button>();
            btn.targetGraphic = rootImg;
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(140, 120);

            BuildLabel(root, "سلول", 20, new Color(0.9f, 0.88f, 0.82f), TextAlignmentOptions.Center,
                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), new Vector2(0.5f, 0.5f), new Vector2(0, 0));

            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void BuildRewardBurstPrefab()
        {
            var path = PrefabRoot + "/Effects/RewardBurst.prefab";
            DeleteIfExists(path);

            var root = Panel("RewardBurst");
            var rootImg = root.AddComponent<Image>();
            rootImg.color = new Color(0.05f, 0.07f, 0.12f, 0.92f);
            rootImg.raycastTarget = true;

            root.GetComponent<RectTransform>().anchorMin = Vector2.zero;
            root.GetComponent<RectTransform>().anchorMax = Vector2.one;
            root.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            root.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            BuildLabel(root, "👑 پاداش", 40, new Color(1f, 0.85f, 0.4f), TextAlignmentOptions.Center,
                new Vector2(0.1f, 0.65f), new Vector2(0.9f, 0.82f), new Vector2(0.5f, 0.5f), new Vector2(0, 0));
            BuildLabel(root, "", 32, new Color(0.92f, 0.9f, 0.8f), TextAlignmentOptions.Center,
                new Vector2(0.1f, 0.32f), new Vector2(0.9f, 0.62f), new Vector2(0.5f, 0.5f), new Vector2(0, 0));

            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
        }
    }
}
#endif
