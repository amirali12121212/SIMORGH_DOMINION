#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using RTLTMPro;

namespace SimorghDominion.Editor
{
    /// <summary>
    /// Builds the non-purchasing shop placeholder for the current release phase.
    /// Bazaar SDK code is compiled only when SIMORGH_BAZAAR_IAP is explicitly enabled.
    /// </summary>
    public static class ShopSceneBuilder
    {
        private const string SceneFolder = "Assets/Scenes";
        private const string ScenePath = SceneFolder + "/ShopScene.unity";
        private const string BackgroundPath = "Assets/Art/Environment/env_kingdom_bg.png";
        private const string PersianFontPath = "Assets/Fonts/PersianFallback SDF.asset";

        [MenuItem("Simorgh Dominion/Build Shop Scene (Purchases Deferred)")]
        public static void Build()
        {
            BuildInternal(true);
        }

        public static void BuildInternal(bool showDialog)
        {
            if (!AssetDatabase.IsValidFolder(SceneFolder))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject("ShopRoot");
            var deferredView = root.AddComponent<SimorghDominion.Store.StoreDeferredView>();

            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();

            var canvasGo = new GameObject("ShopCanvas");
            canvasGo.AddComponent<RectTransform>();
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var background = Panel("Background", canvasGo.transform);
            Stretch(background.GetComponent<RectTransform>());
            var bgImage = background.AddComponent<Image>();
            var bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
            if (bgSprite != null)
            {
                bgImage.sprite = bgSprite;
                bgImage.preserveAspect = false;
                bgImage.color = Color.white;
            }
            else
            {
                bgImage.color = new Color(0.06f, 0.08f, 0.14f, 1f);
            }
            bgImage.raycastTarget = false;

            var shade = Panel("Shade", canvasGo.transform);
            Stretch(shade.GetComponent<RectTransform>());
            shade.AddComponent<Image>().color = new Color(0.02f, 0.04f, 0.08f, 0.72f);

            var title = Panel("Title", canvasGo.transform);
            Place(title.GetComponent<RectTransform>(), new Vector2(0.08f, 0.67f), new Vector2(0.92f, 0.78f));
            var persianFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PersianFontPath);
            var titleText = title.AddComponent<RTLTextMeshPro>();
            if (persianFont != null) titleText.font = persianFont;
            titleText.Farsi = true;
            titleText.FixTags = true;
            titleText.ForceFix = true;
            titleText.text = "فروشگاه";
            titleText.fontSize = 58;
            titleText.color = new Color(0.97f, 0.88f, 0.63f);
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.raycastTarget = false;

            var notice = Panel("DeferredNotice", canvasGo.transform);
            Place(notice.GetComponent<RectTransform>(), new Vector2(0.08f, 0.42f), new Vector2(0.92f, 0.64f));
            var noticeImage = notice.AddComponent<Image>();
            noticeImage.color = new Color(0.12f, 0.15f, 0.22f, 0.96f);
            noticeImage.raycastTarget = false;

            var noticeTextGo = Panel("NoticeText", notice.transform);
            Stretch(noticeTextGo.GetComponent<RectTransform>());
            var noticeText = noticeTextGo.AddComponent<TextMeshProUGUI>();
            if (persianFont != null) noticeText.font = persianFont;
            noticeText.Farsi = true;
            noticeText.FixTags = true;
            noticeText.ForceFix = true;
            noticeText.text = "خرید درون‌برنامه‌ای در به‌روزرسانی آینده فعال خواهد شد.\n\nبازی در حال حاضر بدون خرید درون‌برنامه‌ای قابل تجربه است.";
            noticeText.fontSize = 32;
            noticeText.color = new Color(0.96f, 0.91f, 0.80f);
            noticeText.alignment = TextAlignmentOptions.Center;
            noticeText.enableWordWrapping = true;
            noticeText.raycastTarget = false;

            var back = Panel("BackButton", canvasGo.transform);
            Place(back.GetComponent<RectTransform>(), new Vector2(0.22f, 0.25f), new Vector2(0.78f, 0.34f));
            var backImage = back.AddComponent<Image>();
            backImage.color = new Color(0.18f, 0.42f, 0.29f, 1f);
            var button = back.AddComponent<Button>();
            button.targetGraphic = backImage;
            UnityEventTools.AddPersistentListener(button.onClick, deferredView.ReturnToGame);

            var backLabelGo = Panel("Label", back.transform);
            Stretch(backLabelGo.GetComponent<RectTransform>());
            var backLabel = backLabelGo.AddComponent<TextMeshProUGUI>();
            if (persianFont != null) backLabel.font = persianFont;
            backLabel.Farsi = true;
            backLabel.FixTags = true;
            backLabel.ForceFix = true;
            backLabel.text = "بازگشت به قلمرو";
            backLabel.fontSize = 32;
            backLabel.color = Color.white;
            backLabel.alignment = TextAlignmentOptions.Center;
            backLabel.raycastTarget = false;

            canvasGo.transform.SetParent(root.transform, false);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (showDialog)
                EditorUtility.DisplayDialog(
                    "Shop Scene built",
                    "A non-purchasing Persian shop notice scene was generated. Bazaar purchase code remains excluded in this phase.",
                    "OK");
        }

        private static GameObject Panel(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
#endif
