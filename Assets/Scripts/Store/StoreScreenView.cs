#if SIMORGH_BAZAAR_IAP
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SimorghDominion.Core;
using SimorghDominion.Data;
using SimorghDominion.IAP;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Button = UnityEngine.UI.Button;

namespace SimorghDominion.Store
{
    /// <summary>Persian numeral conversion for display strings.</summary>
    public static class Persian
    {
        private static readonly char[] PersianDigits = { '۰', '۱', '۲', '۳', '۴', '۵', '۶', '۷', '۸', '۹' };

        public static string Digits(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            var chars = input.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                if (chars[i] >= '0' && chars[i] <= '9')
                    chars[i] = PersianDigits[chars[i] - '0'];
            }
            return new string(chars);
        }

        public static string Number(long value)
        {
            return Digits(value.ToString("N0")).Replace(",", "٬");
        }

        public static string Price(string price)
        {
            if (string.IsNullOrEmpty(price)) return price;
            // Convert only the digits to Persian numerals — everything else
            // (currency symbol, separators) is displayed exactly as the SDK returned it.
            return Digits(price);
        }
    }

    /// <summary>
    /// Renders the Persian RTL store UI and drives <see cref="StoreController"/>.
    /// Layout is owned by the editor-built Shop Scene (see
    /// Assets/Editor/ShopSceneBuilder.cs) — this view finds its anchors by path
    /// and never assumes a scene-relative offset.
    /// </summary>
    public class StoreScreenView : MonoBehaviour
    {
        /// <summary>Persian notice shown while IAP is strictly deferred.</summary>
        public const string IapDeferredNotice = "خرید درون‌برنامه‌ای در به‌روزرسانی آینده فعال خواهد شد.";
        private const bool IapEnabled = false;

        [SerializeField] private StoreController _controller;
        [SerializeField] private GameObject _cardPrefab;
        [SerializeField] private GameObject _tabPrefab;
        [SerializeField] private Transform _tabRow;
        [SerializeField] private Transform _cardsPanel;
        [SerializeField] private TMP_Text _toastText;
        [SerializeField] private TMP_Text _balanceLabel;
        [SerializeField] private TMP_Text _noticeLabel;
        [SerializeField] private GameObject _toastPanel;

        // Child names inside a ProductCard (must match ShopSceneBuilder)
        private const string ArtChild = "Art";
        private const string BadgeChild = "Badge";
        private const string NameChild = "Name";
        private const string ContentsChild = "Contents";
        private const string PriceChild = "Price";
        private const string BuyButtonChild = "BuyButton";
        private const string BuyLabelChild = "Label";

        private Coroutine _toastRoutine;

        private void Awake()
        {
            if (_controller == null) _controller = GetComponent<StoreController>();
            if (_controller == null) _controller = GetComponentInChildren<StoreController>();
        }

        private void Start()
        {
            Initialize();
        }

        /// <summary>(Re)builds the whole view. Safe to call any time.</summary>
        public void Initialize()
        {
            if (_controller == null)
            {
                Debug.LogError("[Store] StoreController not found — view disabled.");
                return;
            }

            // Clear listeners before subscribing
            _controller.OnProductsChanged -= RebuildCards;
            _controller.OnPurchaseResult -= OnPurchaseResult;

            _controller.OnProductsChanged += RebuildCards;
            _controller.OnPurchaseResult += OnPurchaseResult;

            BuildTabs();
            _controller.SelectCategory(0);
            ShowIapDeferredNotice();
            Toast("خوش آمدید — اینجا مرکز خرید شماست");
            RefreshBalance();

            // Lifecycle: connect → (success) → restore → refresh prices.
            // Runs one sequential async flow so the UI never starts SKU/restore
            // work against an unconnected bridge. Offline is a healthy state —
            // the cards render immediately and stay usable.
            if (IapEnabled)
                _ = InitializeStoreAsync();
        }

        private async System.Threading.Tasks.Task InitializeStoreAsync()
        {
            try
            {
                await _controller.RestorePurchasesAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Store] Restore failed: {e.Message}");
            }
            try
            {
                await _controller.RefreshPricesAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Store] Price refresh failed: {e.Message}");
            }
            RefreshBalance();
        }

        /// <summary>
        /// IAP is strictly deferred in this phase: show the Persian deferral notice
        /// on the view. The store remains fully usable for browsing; no purchase
        /// is ever made or simulated. The label binding is optional — when the
        /// scene has no notice anchor, the notice is still surfaced via toast.
        /// </summary>
        private void ShowIapDeferredNotice()
        {
            if (_noticeLabel != null)
            {
                _noticeLabel.text = IapDeferredNotice;
            }
            else
            {
                Toast(IapDeferredNotice);
            }
        }

        // ---- Tabs -----------------------------------------------------------

        private void BuildTabs()
        {
            if (_tabRow == null || _tabPrefab == null)
            {
                Debug.LogWarning("[Store] TabRow or CategoryTab prefab missing.");
                return;
            }

            // Remove old tabs
            foreach (Transform child in _tabRow)
                Destroy(child.gameObject);

            foreach (var category in StoreController.Categories)
            {
                var go = Instantiate(_tabPrefab, _tabRow);
                go.name = $"Tab_{category.Category}";

                var label = go.transform.Find("Label");
                if (label != null)
                {
                    var tmp = label.GetComponent<TMP_Text>();
                    if (tmp != null) tmp.text = category.TitlePerso;
                }

                int index = Array.IndexOf(StoreController.Categories.ToArray(), category);
                var button = go.GetComponent<Button>();
                if (button != null)
                    button.onClick.AddListener(() => OnTabClicked(index));
            }

            // Right-to-left row: first category on the right.
            var hlg = _tabRow.GetComponent<HorizontalLayoutGroup>();
            if (hlg != null && !hlg.reverseLayout)
                hlg.reverseLayout = true;
        }

        private void OnTabClicked(int index)
        {
            if (_controller == null) return;
            _controller.SelectCategory(index);
            _ = _controller.RefreshPricesAsync();
        }

        // ---- Cards ----------------------------------------------------------

        private void RebuildCards(List<ProductViewModel> _)
        {
            if (_cardsPanel == null)
            {
                Debug.LogWarning("[Store] CardsPanel not found.");
                return;
            }

            // Remove old cards
            foreach (Transform child in _cardsPanel)
                Destroy(child.gameObject);

            if (_controller == null) return;

            foreach (var product in _controller.CurrentProducts)
            {
                var card = Instantiate(_cardPrefab, _cardsPanel);
                card.name = $"Card_{product.ProductId}";
                BindCard(card, product);
            }
        }

        private void BindCard(GameObject card, ProductViewModel product)
        {
            var art = card.transform.Find(ArtChild);
            var badge = card.transform.Find(BadgeChild);
            var name = card.transform.Find(NameChild);
            var contents = card.transform.Find(ContentsChild);
            var price = card.transform.Find(PriceChild);
            var buyButtonGo = card.transform.Find(BuyButtonChild);

            // Art: only crystal packs have real art; drafts show a neutral frame
            var isCrystal = product.ProductId != null && product.ProductId.StartsWith("crystal_");

            if (art != null)
            {
                var image = art.GetComponent<Image>();
                if (image != null)
                    image.enabled = isCrystal;   // draft cards hide the art frame
            }

            if (name != null)
                SetText(name, product.Name, 26);

            if (contents != null)
                SetText(contents, product.Contents, 18);

            if (price != null)
            {
                var priceText = !isCrystal
                    ? "—"
                    : (string.IsNullOrEmpty(product.Price) || product.Price == "…" ? "قیمت در دسترس نیست" : $"قیمت: {Persian.Price(product.Price)}");
                SetText(price, priceText, 22);
            }

            // Ownership / availability badge
            if (badge != null)
            {
                badge.gameObject.SetActive(true);
                var tmp = badge.GetComponent<TMP_Text>();
                if (tmp != null)
                {
                    if (product.Owned)
                    {
                        tmp.text = "خرید شده";
                        tmp.color = new Color(0.45f, 1f, 0.45f);
                    }
                    else if (!product.Purchasable)
                    {
                        tmp.text = "در انتظار ثبت";
                        tmp.color = new Color(1f, 0.85f, 0.4f);
                    }
                    else if (!product.AvailableInBazaar)
                    {
                        tmp.text = "در دسترس نیست";
                        tmp.color = new Color(1f, 0.5f, 0.45f);
                    }
                    else
                    {
                        tmp.text = "در دسترس";
                        tmp.color = new Color(0.6f, 0.95f, 0.6f);
                    }
                }
            }

            // Buy button — disabled unless the SDK reports the product available
            var button = buyButtonGo != null ? buyButtonGo.GetComponent<Button>() : null;
            if (button != null)
            {
                bool canBuy = IapEnabled && product.Purchasable && product.AvailableInBazaar && !product.Owned;
                button.interactable = canBuy;

                var label = buyButtonGo.transform.Find(BuyLabelChild);
                if (label != null)
                {
                    var tmp = label.GetComponent<TMP_Text>();
                    if (tmp != null)
                        tmp.text = product.Owned ? "خرید شده" : "خرید";
                }

                button.onClick.RemoveAllListeners();
                var capturedId = product.ProductId;
                button.onClick.AddListener(() => OnBuy(capturedId));
            }
            else
            {
                Debug.LogWarning($"[Store] Card {product.ProductId} missing BuyButton.");
            }
        }

        private void SetText(Transform t, string text, int fontSize)
        {
            var tmp = t.GetComponent<TMP_Text>();
            if (tmp == null) return;
            tmp.text = text;
            tmp.fontSize = fontSize;
        }

        // ---- Purchase -------------------------------------------------------

        private async void OnBuy(string productId)
        {
            if (!IapEnabled)
            {
                Toast(IapDeferredNotice);
                return;
            }
            if (_controller == null) return;

            Toast("در حال خرید — منتظر تأیید Bazaar باشید…");

            // Subscribe to loading state
            var executor = _controller.Executor;
            if (executor != null)
                executor.OnPhaseChanged += OnPhaseChanged;

            var outcome = await _controller.Purchase(productId, OnPurchaseStatus);

            if (executor != null)
                executor.OnPhaseChanged -= OnPhaseChanged;

            RefreshBalance();

            switch (outcome)
            {
                case PurchaseOutcome.Success:
                    Toast("خرید موفق! کریستال‌ها اضافه شدند.");
                    break;
                case PurchaseOutcome.Cancelled:
                    Toast("خرید لغو شد.");
                    break;
                case PurchaseOutcome.Refused:
                    Toast("محصول در دسترس نیست.");
                    break;
                case PurchaseOutcome.IapNotReady:
                    Toast("اتصال به Bazaar ناموفق بود.");
                    break;
                case PurchaseOutcome.RefundOrFinalized:
                    Toast("این خرید بازگردانده شده است — تخفیف اعمال نشده.");
                    break;
                default:
                    Toast("خرید ناموفق — لطفاً دوباره تلاش کنید.");
                    break;
            }
        }

        private void OnPhaseChanged(PurchasePhase phase)
        {
            if (phase == PurchasePhase.AwaitingConfirmation)
                Toast("لطفاً تأیید کنید یا خرید را لغو کنید…");
        }

        private void OnPurchaseResult(string productId, PurchaseOutcome outcome)
        {
            // Keep the view consistent with controller decisions.
            if (outcome == PurchaseOutcome.Success || outcome == PurchaseOutcome.Refused)
                RefreshBalance();
        }

        private void OnPurchaseStatus(string message)
        {
            // Route English SDK messages through Persian-friendly wording
            if (!string.IsNullOrEmpty(message))
            {
                if (message.Contains("Connecting") || message.Contains("connection"))
                    Toast("اتصال به Bazaar…");
            }
        }

        // ---- Balance --------------------------------------------------------

        private void RefreshBalance()
        {
            if (_balanceLabel == null) return;
            _balanceLabel.text = $"💎 {Persian.Number(SaveSystem.Data != null ? SaveSystem.Data.Crystals : 0)} کریستال";
        }

        // ---- Toast ----------------------------------------------------------

        private void Toast(string message)
        {
            if (_toastText == null || _toastPanel == null) return;

            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ToastRoutine(message));
        }

        private System.Collections.IEnumerator ToastRoutine(string message)
        {
            _toastText.text = message;
            _toastPanel.SetActive(true);
            var canvasGroup = _toastPanel.GetComponent<CanvasGroup>();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                var t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime * 3f;
                    canvasGroup.alpha = Mathf.Clamp01(t);
                    yield return null;
                }
            }
            yield return new WaitForSeconds(2.2f);
            var fade = 0f;
            while (fade < 1f)
            {
                fade += Time.deltaTime * 2.5f;
                if (canvasGroup != null) canvasGroup.alpha = 1f - Mathf.Clamp01(fade);
                yield return null;
            }
            _toastPanel.SetActive(false);
        }
    }
}

#endif
