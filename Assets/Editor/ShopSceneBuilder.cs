#if UNITY_EDITOR
using System;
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
    /// Builds the Persian RTL Shop Scene and its prefabs from code.
    /// This script is meant to be run INSIDE Unity (not in the sandbox).
    /// Run it via the menu:  Simorgh Dominion ▸ Build Shop Scene & Prefabs
    /// </summary>
    public static class ShopSceneBuilder
    {
        const string PrefabFolder = "Assets/Prefabs/Store";
        const string ScenesFolder = "Assets/Scenes";
        const string ScenePath = "Assets/Scenes/ShopScene.unity";
        const string CardPrefabPath = PrefabFolder + "/ProductCard.prefab";
        const string TabPrefabPath = PrefabFolder + "/CategoryTab.prefab";
        const string CrystalSpritePath = "Assets/Art/Icons/icon_crystal.png";
        const string BackgroundSpritePath = "Assets/Art/Environment/env_kingdom_bg.png";

        // ---------------- Menu ----------------

        [MenuItem("Simorgh Dominion/Build Shop Scene & Prefabs")]
        public static void Build()
        {
            EnsureFolders();
            DeletePrefab(CardPrefabPath);
            DeletePrefab(TabPrefabPath);

            BuildProductCardPrefab();
            BuildCategoryTabPrefab();
            BuildScene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Shop Scene built",
                "ShopScene.unity + prefabs were built. Open the scene and press Play.", "OK");
        }

        [MenuItem("Simorgh Dominion/Confirm Crystal Packs (manual, no code write)")]
        public static void RegisterCrystalPacksAfterConsole()
        {
            // This menu item is DELIBERATELY a printable reminder, not a registrar.
            // Build-time registration lives in ProductCatalogue.BuildTimeConfirmedProductIds
            // and ships with the APK — local registration (the removed code did this)
            // never reaches players and must not be relied on.
            //
            // Only do ANY registration step after the products exist in the Bazaar console.
            var ids = SimorghDominion.Data.ProductCatalogue.GetCrystalPacks().Select(p => p.Id).ToArray();
            Debug.Log("[ShopSceneBuilder] Build-time confirmed product ids (must be confirmed in the Bazaar console):");
            foreach (var id in ids)
                Debug.Log($"  {id}");
            Debug.Log("[ShopSceneBuilder] To ship a product, add its id to " +
                      "ProductCatalogue.BuildTimeConfirmedProductIds and rebuild the APK.");
        }

        // ---------------- Helpers ----------------

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder(PrefabFolder))
                AssetDatabase.CreateFolder("Assets/Prefabs", "Store");
            if (!AssetDatabase.IsValidFolder(ScenesFolder))
                AssetDatabase.CreateFolder("Assets", "Scenes");
        }

        private static void DeletePrefab(string path)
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

        private static void SetRef(UnityEngine.Object target, string property, UnityEngine.Object value)
        {
            if (target == null) return;
            var so = new UnityEditor.SerializedObject(target);
            var prop = so.FindProperty(property);
            if (prop == null)
            {
                Debug.LogWarning($"[ShopSceneBuilder] Missing property '{property}' on {target.GetType().Name}");
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedProperties();
        }

        // ---------------- ProductCard prefab ----------------

        private static void BuildProductCardPrefab()
        {
            var root = Panel("ProductCard");
            root.AddComponent<CanvasGroup>();

            var rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 0.5f);
            rt.anchorMax = new Vector2(1, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(0, 0);
            rt.offsetMax = new Vector2(0, 0);
            rt.sizeDelta = new Vector2(0, 250);

            // Frame
            var frame = Panel("Frame");
            FullStretch(frame.GetComponent<RectTransform>());
            var frameImg = frame.AddComponent<Image>();
            frameImg.color = new Color(0.13f, 0.18f, 0.27f, 0.96f);
            frameImg.raycastTarget = false;

            // Art
            var art = Panel("Art");
            var artRt = art.GetComponent<RectTransform>();
            artRt.anchorMin = new Vector2(0, 0.55f);
            artRt.anchorMax = new Vector2(1, 1);
            artRt.offsetMin = new Vector2(8, 8);
            artRt.offsetMax = new Vector2(-8, -8);
            var artImg = art.AddComponent<Image>();
            var artSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CrystalSpritePath);
            if (artSprite != null)
            {
                artImg.sprite = artSprite;
                artImg.preserveAspect = true;
            }
            artImg.raycastTarget = false;

            // Badge (top-right in RTL)
            var badge = Panel("Badge");
            var badgeRt = badge.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(1, 1);
            badgeRt.anchorMax = new Vector2(1, 1);
            badgeRt.pivot = new Vector2(1, 1);
            badgeRt.offsetMin = new Vector2(-170, -40);
            badgeRt.offsetMax = new Vector2(-8, -8);
            var badgeText = badge.AddComponent<TextMeshProUGUI>();
            badgeText.text = "در انتظار ثبت";
            badgeText.fontSize = 16;
            badgeText.color = new Color(1f, 0.85f, 0.4f);
            badgeText.alignment = TextAlignmentOptions.CenterRight;
            badgeText.raycastTarget = false;

            // Name
            var name = Panel("Name");
            var nameRt = name.GetComponent<RectTransform>();
            nameRt.anchorMin = new Vector2(0, 0.44f);
            nameRt.anchorMax = new Vector2(1, 0.55f);
            nameRt.offsetMin = new Vector2(20, 0);
            nameRt.offsetMax = new Vector2(-20, 0);
            var nameText = name.AddComponent<TextMeshProUGUI>();
            nameText.text = "محصول";
            nameText.fontSize = 24;
            nameText.color = new Color(0.96f, 0.95f, 0.85f);
            nameText.alignment = TextAlignmentOptions.Center;
            nameText.raycastTarget = false;

            // Contents
            var contents = Panel("Contents");
            var cRt = contents.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0, 0.34f);
            cRt.anchorMax = new Vector2(1, 0.42f);
            cRt.offsetMin = new Vector2(20, 0);
            cRt.offsetMax = new Vector2(-20, 0);
            var contentsText = contents.AddComponent<TextMeshProUGUI>();
            contentsText.text = "محتویات این محصول";
            contentsText.fontSize = 16;
            contentsText.color = new Color(0.75f, 0.82f, 0.90f);
            contentsText.alignment = TextAlignmentOptions.Center;
            contentsText.raycastTarget = false;

            // Price (bottom-left)
            var price = Panel("Price");
            var pRt = price.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0, 0.05f);
            pRt.anchorMax = new Vector2(0.55f, 0.32f);
            pRt.offsetMin = new Vector2(20, 0);
            pRt.offsetMax = new Vector2(-10, 0);
            var priceText = price.AddComponent<TextMeshProUGUI>();
            priceText.text = "قیمت";
            priceText.fontSize = 20;
            priceText.color = new Color(0.62f, 0.95f, 0.62f);
            priceText.alignment = TextAlignmentOptions.Left;
            priceText.raycastTarget = false;

            // Buy button (bottom-right)
            var buy = Panel("BuyButton");
            var buyRt = buy.GetComponent<RectTransform>();
            buyRt.anchorMin = new Vector2(0.58f, 0.05f);
            buyRt.anchorMax = new Vector2(1, 0.32f);
            buyRt.offsetMin = new Vector2(0, 0);
            buyRt.offsetMax = new Vector2(-16, 0);
            var buyImg = buy.AddComponent<Image>();
            buyImg.color = new Color(0.18f, 0.45f, 0.28f, 1f);
            buyImg.type = Image.Type.Simple;
            var buyBtn = buy.AddComponent<Button>();
            buyBtn.targetGraphic = buyImg;

            // Buy label
            var buyLabel = Panel("Label");
            FullStretch(buyLabel.GetComponent<RectTransform>());
            var labelText = buyLabel.AddComponent<TextMeshProUGUI>();
            labelText.text = "خرید";
            labelText.fontSize = 24;
            labelText.color = Color.white;
            labelText.alignment = TextAlignmentOptions.Center;
            labelText.raycastTarget = false;
            buyLabel.transform.SetParent(buy.transform, false);

            frame.transform.SetParent(root.transform, false);
            art.transform.SetParent(root.transform, false);
            badge.transform.SetParent(root.transform, false);
            name.transform.SetParent(root.transform, false);
            contents.transform.SetParent(root.transform, false);
            price.transform.SetParent(root.transform, false);
            buy.transform.SetParent(root.transform, false);

            frame.transform.SetSiblingIndex(0);
            art.transform.SetSiblingIndex(1);
            name.transform.SetSiblingIndex(2);
            contents.transform.SetSiblingIndex(3);
            price.transform.SetSiblingIndex(4);
            buy.transform.SetSiblingIndex(5);
            badge.transform.SetSiblingIndex(6);

            PrefabUtility.SaveAsPrefabAsset(root, CardPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        // ---------------- CategoryTab prefab ----------------

        private static void BuildCategoryTabPrefab()
        {
            var root = new GameObject("CategoryTab");
            root.AddComponent<RectTransform>();
            root.AddComponent<Button>();

            var rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(240, 64);

            var frame = Panel("Frame");
            FullStretch(frame.GetComponent<RectTransform>());
            var frameImg = frame.AddComponent<Image>();
            frameImg.color = new Color(0.15f, 0.21f, 0.30f, 1f);
            frameImg.raycastTarget = false;

            var button = root.GetComponent<Button>();
            button.targetGraphic = frameImg;

            var label = Panel("Label");
            FullStretch(label.GetComponent<RectTransform>());
            var labelText = label.AddComponent<TextMeshProUGUI>();
            labelText.text = "دسته";
            labelText.fontSize = 20;
            labelText.color = Color.white;
            labelText.alignment = TextAlignmentOptions.Center;
            labelText.raycastTarget = false;

            frame.transform.SetParent(root.transform, false);
            label.transform.SetParent(root.transform, false);
            frame.transform.SetSiblingIndex(0);
            label.transform.SetSiblingIndex(1);

            PrefabUtility.SaveAsPrefabAsset(root, TabPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        // ---------------- Scene ----------------

        private static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject("ShopManager");

            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            eventSystemGo.AddComponent<StandaloneInputModule>();

            var bazaar = root.AddComponent<SimorghDominion.IAP.BazaarIapManager>();
            var executor = root.AddComponent<SimorghDominion.IAP.PurchaseExecutor>();
            var controller = root.AddComponent<SimorghDominion.Store.StoreController>();
            var view = root.AddComponent<SimorghDominion.Store.StoreScreenView>();

            SetRef(executor, "_iapManager", bazaar);
            SetRef(controller, "_executor", executor);
            SetRef(view, "_controller", controller);

            // ---- Canvas ----
            var canvasGo = new GameObject("ShopCanvas");
            canvasGo.AddComponent<RectTransform>();
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // ---- Background ----
            var bg = Panel("Background");
            FullStretch(bg.GetComponent<RectTransform>());
            var bgImg = bg.AddComponent<Image>();
            bgImg.color = new Color(0.05f, 0.07f, 0.12f, 1f);
            var bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundSpritePath);
            if (bgSprite != null)
            {
                bgImg.sprite = bgSprite;
                bgImg.preserveAspect = false;
                bgImg.color = Color.white;
            }
            bgImg.raycastTarget = false;

            // ---- IAP deferral notice bar ----
            var noticeBar = Panel("NoticeBar");
            var noticeRt = noticeBar.GetComponent<RectTransform>();
            noticeRt.anchorMin = new Vector2(0, 1);
            noticeRt.anchorMax = new Vector2(1, 1);
            noticeRt.pivot = new Vector2(0.5f, 1f);
            noticeRt.offsetMin = new Vector2(0, -92 - 52);
            noticeRt.offsetMax = new Vector2(0, -92);
            var noticeImg = noticeBar.AddComponent<Image>();
            noticeImg.color = new Color(0.17f, 0.13f, 0.05f, 0.96f);
            noticeImg.raycastTarget = true;
            var noticeTextGo = Panel("NoticeText");
            FullStretch(noticeTextGo.GetComponent<RectTransform>());
            var noticeText = noticeTextGo.AddComponent<TextMeshProUGUI>();
            noticeText.text = "خرید درون‌برنامه‌ای در به‌روزرسانی آینده فعال خواهد شد.";
            noticeText.fontSize = 22;
            noticeText.color = new Color(1.0f, 0.78f, 0.45f);
            noticeText.alignment = TextAlignmentOptions.Center;
            noticeText.raycastTarget = false;

            // ---- Top bar ----
            var topBar = Panel("TopBar");
            var topBarRt = topBar.GetComponent<RectTransform>();
            topBarRt.anchorMin = new Vector2(0, 1);
            topBarRt.anchorMax = new Vector2(1, 1);
            topBarRt.offsetMin = new Vector2(0, -92);
            topBarRt.offsetMax = new Vector2(0, 0);
            var topBarImg = topBar.AddComponent<Image>();
            topBarImg.color = new Color(0.05f, 0.08f, 0.14f, 0.92f);
            topBarImg.raycastTarget = false;

            var title = Panel("Title");
            var titleRt = title.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(1, 0.5f);
            titleRt.anchorMax = new Vector2(1, 0.5f);
            titleRt.pivot = new Vector2(1, 0.5f);
            titleRt.offsetMin = new Vector2(-400, -28);
            titleRt.offsetMax = new Vector2(-40, 28);
            var titleText = title.AddComponent<TextMeshProUGUI>();
            titleText.text = "فروشگاه";
            titleText.fontSize = 44;
            titleText.color = new Color(0.95f, 0.9f, 0.6f);
            titleText.alignment = TextAlignmentOptions.CenterRight;
            titleText.raycastTarget = false;

            var chip = Panel("BalanceChip");
            var chipRt = chip.GetComponent<RectTransform>();
            chipRt.anchorMin = new Vector2(0, 0.5f);
            chipRt.anchorMax = new Vector2(0, 0.5f);
            chipRt.pivot = new Vector2(0, 0.5f);
            chipRt.offsetMin = new Vector2(40, -32);
            chipRt.offsetMax = new Vector2(360, 32);
            var chipImg = chip.AddComponent<Image>();
            chipImg.color = new Color(0.10f, 0.20f, 0.35f, 0.92f);
            chipImg.raycastTarget = false;

            var balanceGo = Panel("BalanceText");
            FullStretch(balanceGo.GetComponent<RectTransform>());
            var balanceText = balanceGo.AddComponent<TextMeshProUGUI>();
            balanceText.text = "💎 ۰ کریستال";
            balanceText.fontSize = 24;
            balanceText.color = new Color(0.62f, 0.95f, 0.62f);
            balanceText.alignment = TextAlignmentOptions.Center;
            balanceText.raycastTarget = false;

            // ---- Tab row ----
            var tabRow = Panel("CategoryTabs");
            var tabRowRt = tabRow.GetComponent<RectTransform>();
            tabRowRt.anchorMin = new Vector2(0, 1);
            tabRowRt.anchorMax = new Vector2(1, 1);
            // top bar (92) + IAP notice bar (52) below it
            tabRowRt.offsetMin = new Vector2(0, -240);
            tabRowRt.offsetMax = new Vector2(0, -152);
            var tabRowImg = tabRow.AddComponent<Image>();
            tabRowImg.color = new Color(0.05f, 0.07f, 0.12f, 0.7f);
            tabRowImg.raycastTarget = false;
            var hlg = tabRow.AddComponent<HorizontalLayoutGroup>();
            hlg.reverseLayout = true;
            hlg.spacing = 10;
            hlg.padding = new RectOffset(30, 30, 8, 8);
            hlg.childAlignment = TextAnchor.MiddleCenter;

            // ---- Scroll view ----
            var scroll = Panel("CardsScroll");
            var scrollRt = scroll.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0, 0);
            scrollRt.anchorMax = new Vector2(1, 1);
            scrollRt.offsetMin = new Vector2(0, 0);
            scrollRt.offsetMax = new Vector2(0, -248);

            var scrollRect = scroll.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;

            var viewport = Panel("Viewport");
            FullStretch(viewport.GetComponent<RectTransform>());
            viewport.AddComponent<RectMask2D>();

            var content = Panel("Content");
            var contentRt = content.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0, 1);
            contentRt.anchorMax = new Vector2(1, 1);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.offsetMin = new Vector2(0, 0);
            contentRt.offsetMax = new Vector2(0, 0);

            var vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.spacing = 16;
            vlg.padding = new RectOffset(24, 24, 16, 16);
            vlg.childAlignment = TextAnchor.UpperCenter;

            var fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            scrollRect.content = contentRt;
            scrollRect.viewport = viewport.GetComponent<RectTransform>();

            // ---- Toast panel ----
            var toastPanel = Panel("ToastPanel");
            var toastRt = toastPanel.GetComponent<RectTransform>();
            toastRt.anchorMin = new Vector2(0.5f, 0.08f);
            toastRt.anchorMax = new Vector2(0.5f, 0.08f);
            toastRt.pivot = new Vector2(0.5f, 0f);
            toastRt.offsetMin = new Vector2(-420, 0);
            toastRt.offsetMax = new Vector2(420, 80);
            var toastImg = toastPanel.AddComponent<Image>();
            toastImg.color = new Color(0.05f, 0.07f, 0.12f, 0.92f);
            toastImg.raycastTarget = false;
            toastPanel.AddComponent<CanvasGroup>();
            toastPanel.SetActive(false);

            var toastTextGo = Panel("ToastText");
            FullStretch(toastTextGo.GetComponent<RectTransform>());
            var toastText = toastTextGo.AddComponent<TextMeshProUGUI>();
            toastText.text = "";
            toastText.fontSize = 24;
            toastText.color = Color.white;
            toastText.alignment = TextAlignmentOptions.Center;
            toastText.raycastTarget = false;

            // ---- Parenting ----
            title.transform.SetParent(topBar.transform, false);
            chip.transform.SetParent(topBar.transform, false);
            balanceGo.transform.SetParent(chip.transform, false);

            bg.transform.SetParent(canvasGo.transform, false);
            noticeBar.transform.SetParent(canvasGo.transform, false);
            topBar.transform.SetParent(canvasGo.transform, false);
            tabRow.transform.SetParent(canvasGo.transform, false);
            scroll.transform.SetParent(canvasGo.transform, false);
            toastPanel.transform.SetParent(canvasGo.transform, false);

            bg.transform.SetSiblingIndex(0);
            topBar.transform.SetSiblingIndex(1);
            noticeBar.transform.SetSiblingIndex(2);
            tabRow.transform.SetSiblingIndex(3);
            scroll.transform.SetSiblingIndex(3);
            toastPanel.transform.SetSiblingIndex(5);

            canvasGo.transform.SetParent(root.transform, false);

            viewport.transform.SetParent(scroll.transform, false);
            content.transform.SetParent(viewport.transform, false);
            noticeTextGo.transform.SetParent(noticeBar.transform, false);
            toastTextGo.transform.SetParent(toastPanel.transform, false);

            // ---- Serialized refs ----
            SetRef(view, "_cardPrefab", AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(CardPrefabPath));
            SetRef(view, "_tabPrefab", AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(TabPrefabPath));
            SetRef(view, "_tabRow", tabRow.transform);
            SetRef(view, "_cardsPanel", content.transform);
            SetRef(view, "_toastText", toastText);
            SetRef(view, "_balanceLabel", balanceText);
            SetRef(view, "_noticeLabel", noticeText);
            SetRef(view, "_toastPanel", toastPanel);

            EditorSceneManager.SaveScene(scene, ScenePath);
        }
    }
}
#endif
