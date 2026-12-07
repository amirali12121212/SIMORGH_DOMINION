using System;
using System.Collections.Generic;
using System.Linq;
using SimorghDominion.Game.Data;
using TMPro;
using RTLTMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SimorghDominion.Game.UI
{
    /// <summary>
    /// Runtime UGUI adapter for the pure gameplay controllers. The Editor scene
    /// builder supplies the panels and sprite references; this component binds
    /// the actual build/train/recruit/battle/claim/settings actions.
    /// </summary>
    public sealed class GameSceneRuntimeView : MonoBehaviour
    {
        [SerializeField] private List<Sprite> _artSprites = new List<Sprite>();
        [SerializeField] private TMP_FontAsset _persianFont;

        private readonly Dictionary<string, Sprite> _art = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        private GameManager _manager;
        private GameScreenDirector _director;
        private Transform _screenRoot;
        private string _notice;
        private const float CardHeight = 190f;

        private void Start()
        {
            _manager = GetComponent<GameManager>();
            _director = GetComponent<GameScreenDirector>();
            _screenRoot = transform.Find("GameCanvas/ScreenRoot");

            if (_manager == null || _screenRoot == null)
            {
                Debug.LogError("[GameSceneRuntimeView] GameManager or ScreenRoot is missing.");
                return;
            }

            foreach (var sprite in _artSprites)
                if (sprite != null) _art[sprite.name] = sprite;

            foreach (Transform panel in _screenRoot)
            {
                var placeholder = panel.Find("Placeholder");
                if (placeholder != null) placeholder.gameObject.SetActive(false);
            }

            if (_manager.Hub != null)
                _manager.Hub.MainMenu.OnScreenChanged += OnScreenChanged;

            if (!_manager.IsReady)
                _notice = "محتوای بازی بارگذاری نشد. فایل‌های محتوا را بررسی کنید.";

            RenderAll();
        }

        private void OnDestroy()
        {
            if (_manager != null && _manager.Hub != null && _manager.Hub.MainMenu != null)
                _manager.Hub.MainMenu.OnScreenChanged -= OnScreenChanged;
        }

        private void OnScreenChanged(GameScreen screen)
        {
            RenderScreen(screen);
            _director?.RefreshBalance(GameState.CurrentResources());
        }

        private void RenderAll()
        {
            foreach (Transform panel in _screenRoot)
            {
                var screenName = panel.name.Replace("Screen_", "");
                if (screenName == "Reward") screenName = nameof(GameScreen.RewardWindow);
                if (Enum.TryParse(screenName, out GameScreen screen))
                    RenderScreen(screen);
            }
            _director?.RefreshBalance(GameState.CurrentResources());
        }

        private void RefreshAfterAction(string message)
        {
            _notice = message;
            RenderAll();
        }

        private void RenderScreen(GameScreen screen)
        {
            if (_screenRoot == null || _manager == null || _manager.Hub == null) return;
            var panelName = screen == GameScreen.RewardWindow ? "Screen_Reward" : "Screen_" + screen;
            var panel = _screenRoot.Find(panelName);
            if (panel == null) return;

            var content = EnsureContent(panel);
            Clear(content);

            if (!_manager.IsReady)
            {
                AddCard(content, "بازی آماده نیست", _notice ?? "بارگذاری محتوا ناموفق بود.", null, null, null);
                return;
            }

            if (!string.IsNullOrEmpty(_notice))
                AddCard(content, "پیام", _notice, null, null, null);

            switch (screen)
            {
                case GameScreen.MainMenu: RenderMainMenu(content); break;
                case GameScreen.Kingdom: RenderKingdom(content); break;
                case GameScreen.Army: RenderArmy(content); break;
                case GameScreen.Heroes: RenderHeroes(content); break;
                case GameScreen.LevelMap: RenderLevelMap(content); break;
                case GameScreen.Missions: RenderObjectives(content, false); break;
                case GameScreen.Achievements: RenderObjectives(content, true); break;
                case GameScreen.Settings: RenderSettings(content); break;
                case GameScreen.RewardWindow: RenderReward(content); break;
                case GameScreen.Store:
                    AddCard(content, "فروشگاه", StoreNotice, null, null, null);
                    break;
            }
        }

        private static string StoreNotice =>
            "خرید درون‌برنامه‌ای در به‌روزرسانی آینده فعال خواهد شد.";

        private void RenderMainMenu(Transform content)
        {
            AddCard(content, "فرمانروایان سیمرغ",
                "قلمرو خود را بسازید، منابع جمع کنید، ارتش آموزش دهید و در کارزار آفلاین پیشروی کنید.",
                "ورود به قلمرو", () => _manager.Hub.MainMenu.Show(GameScreen.Kingdom), null);
            AddCard(content, "راهنمای شروع",
                "ابتدا کارخانه چوب و معدن سنگ بسازید؛ سپس اردوگاه نظامی را فعال کنید و سرباز آموزش دهید.",
                "مشاهده آموزش", () => _manager.Hub.MainMenu.Show(GameScreen.Settings), null);
            AddCard(content, "پیشرفت کارزار",
                $"{GameState.Data.completedStages.Count} از {_manager.Runtime.Stages.stages.Count} مرحله تکمیل شده",
                "رفتن به نقشه", () => _manager.Hub.MainMenu.Show(GameScreen.LevelMap), null);
        }

        private void RenderKingdom(Transform content)
        {
            foreach (var vm in _manager.Hub.Kingdom.BuildAll())
            {
                string state = !vm.Unlocked ? "ساخته نشده" : vm.MaxedOut ? "حداکثر سطح" : $"سطح {vm.Level}";
                string details = $"{vm.Description}\n{state}  •  سلامتی: {vm.HealthLabel}\nتولید هر نوبت: {vm.ProductionPerTick:N0}\nهزینه بعدی: {vm.CostNextLabel}";
                bool canAct = !vm.Unlocked
                    ? _manager.Hub.Kingdom.CanBuild(vm.Id)
                    : !vm.MaxedOut && _manager.Hub.Kingdom.CanUpgrade(vm.Id, vm.Level + 1);
                string action = !vm.Unlocked ? "ساخت ساختمان" : vm.MaxedOut ? "تکمیل شده" : "ارتقای سطح";
                AddCard(content, vm.NameFa, details, action,
                    () =>
                    {
                        bool ok = !vm.Unlocked
                            ? _manager.Hub.Kingdom.Build(vm.Id)
                            : _manager.Hub.Kingdom.Upgrade(vm.Id, vm.Level + 1);
                        RefreshAfterAction(ok ? "ساخت یا ارتقای ساختمان انجام شد." : "منابع کافی نیست یا این عملیات مجاز نیست.");
                    },
                    SpriteFor(vm.Image), canAct);
            }
        }

        private void RenderArmy(Transform content)
        {
            foreach (var vm in _manager.Hub.Army.BuildAll())
            {
                string details = $"تعداد: {vm.Count}  •  سطح: {vm.Level}\nظرفیت ارتش: {GameState.ArmyTotal()}/{_manager.Hub.Army.ArmyCapacity}\nسلامتی: {vm.Health}  •  حمله: {vm.Attack}\nتوانایی: {vm.Ability}\nهزینه هر سرباز: {vm.CostPerUnit}";
                bool canTrain = _manager.Hub.Army.CanTrain(vm.Id, vm.Level, 1);
                AddCard(content, vm.NameFa, details, "آموزش یک سرباز",
                    () =>
                    {
                        bool ok = _manager.Hub.Army.Train(vm.Id, vm.Level, 1);
                        RefreshAfterAction(ok ? "یک سرباز به ارتش اضافه شد." : "منابع کافی برای آموزش این سرباز ندارید.");
                    },
                    SpriteFor(vm.Image), canTrain);
            }
        }

        private void RenderHeroes(Transform content)
        {
            foreach (var vm in _manager.Hub.Heroes.BuildAll())
            {
                int targetLevel = vm.Level <= 0 ? 1 : vm.Level + 1;
                string status = vm.Unlocked ? $"سطح {vm.Level}" : "استخدام نشده";
                string details = $"{status}  •  سلامتی: {vm.Health}  •  حمله: {vm.Attack}\nظرفیت قهرمانان: {GameState.Data.heroes.Count(h => h.unlocked)}/{_manager.Hub.Heroes.HeroCapacity}\nتوانایی: {vm.Ability}\nهزینه مرحله بعد: {vm.CostLabel}";
                bool canRecruit = _manager.Hub.Heroes.CanRecruit(vm.Id, targetLevel);
                AddCard(content, vm.NameFa, details,
                    vm.Unlocked ? "ارتقای قهرمان" : "استخدام قهرمان",
                    () =>
                    {
                        bool ok = _manager.Hub.Heroes.Recruit(vm.Id, targetLevel);
                        RefreshAfterAction(ok ? "قهرمان با موفقیت ارتقا یافت." : "منابع کافی نیست یا سطح بالاتری وجود ندارد.");
                    },
                    SpriteFor(vm.Image), canRecruit);
            }
        }

        private void RenderLevelMap(Transform content)
        {
            var stages = _manager.Hub.LevelMap.Snapshot();
            for (int i = 0; i < stages.Count; i++)
            {
                var vm = stages[i];
                bool unlocked = _manager.Hub.LevelMap.IsUnlocked(vm.Id);
                string status = vm.Completed ? "تکمیل شده" : unlocked ? "آماده نبرد" : "قفل است؛ ابتدا مرحله قبل را تکمیل کنید";
                string details = $"{vm.NameEn}  •  دشواری {vm.Difficulty}\n{status}\nقدرت دشمن: {vm.EnemyPower:N0}\nپاداش: {FormatResources(vm.Rewards)}";
                AddCard(content, vm.NameFa, details, vm.Completed ? "تکمیل شده" : "شروع نبرد",
                    () =>
                    {
                        var resolver = new BattleSessionAdapter(new BattleSession(_manager.Runtime));
                        var outcome = _manager.Hub.LevelMap.TryCompleteStage(vm.Id, resolver);
                        if (outcome == StageOutcomeResult.Win)
                        {
                            var definition = _manager.Runtime.Stages.stages.FirstOrDefault(s => s.id == vm.Id);
                            _manager.Hub.RewardWindow.Show(definition);
                            _manager.Hub.MainMenu.Show(GameScreen.RewardWindow);
                            _notice = "پیروزی! پاداش مرحله به منابع شما اضافه شد.";
                            RenderAll();
                        }
                        else
                        {
                            RefreshAfterAction(outcome == StageOutcomeResult.AlreadyCompleted
                                ? "این مرحله قبلاً تکمیل شده است."
                                : outcome == StageOutcomeResult.Locked
                                    ? "ابتدا مرحله قبلی را تکمیل کنید."
                                    : "برای این مرحله هنوز آمادگی کافی ندارید؛ ابتدا قلمرو و نیروهای خود را آماده کنید.");
                        }
                    },
                    null, unlocked && !vm.Completed);
            }
        }

        private void RenderObjectives(Transform content, bool achievements)
        {
            var controller = achievements ? _manager.Hub.Achievements : _manager.Hub.Missions;
            foreach (var vm in controller.BuildAll())
            {
                string status = vm.IsClaimed ? "پاداش دریافت شده" : vm.IsComplete ? "تکمیل شده؛ آماده دریافت پاداش" : "در حال پیشرفت";
                string details = $"{vm.Description}\nپیشرفت: {vm.ProgressLabel}\nوضعیت: {status}\nپاداش: {vm.RewardLabel}";
                AddCard(content, vm.NameFa, details, vm.IsClaimed ? "دریافت شده" : "دریافت پاداش",
                    () =>
                    {
                        bool ok = controller.Claim(vm.Id);
                        RefreshAfterAction(ok ? "پاداش با موفقیت دریافت شد." : "این هدف هنوز کامل نشده یا قبلاً دریافت شده است.");
                    },
                    null, vm.Claimable);
            }
        }

        private void RenderSettings(Transform content)
        {
            var settings = _manager.Hub.Settings.Get();
            AddCard(content, "افکت‌های صوتی",
                $"وضعیت: {(settings.sfxEnabled ? "روشن" : "خاموش")}",
                settings.sfxEnabled ? "خاموش کردن افکت‌ها" : "روشن کردن افکت‌ها",
                () =>
                {
                    _manager.Hub.Settings.SetSfxEnabled(!settings.sfxEnabled);
                    RefreshAfterAction("تنظیمات افکت‌های صوتی ذخیره شد.");
                }, null);

            AddCard(content, "موسیقی پس‌زمینه",
                $"وضعیت: {(settings.musicEnabled ? "روشن" : "خاموش")}",
                settings.musicEnabled ? "خاموش کردن موسیقی" : "روشن کردن موسیقی",
                () =>
                {
                    _manager.Hub.Settings.SetMusicEnabled(!settings.musicEnabled);
                    RefreshAfterAction("تنظیمات موسیقی ذخیره شد.");
                }, null);

            AddCard(content, "بلندی صدا",
                $"میزان صدای اصلی: {(settings.masterVolume * 100f):0} درصد",
                "کاهش ۱۰ درصد",
                () =>
                {
                    float value = Mathf.Clamp(settings.masterVolume - 0.1f, 0f, 1f);
                    _manager.Hub.Settings.SetVolume(value);
                    AudioListener.volume = value;
                    RefreshAfterAction($"بلندی صدا روی {value * 100f:0} درصد قرار گرفت.");
                }, null);

            AddCard(content, "بلندی صدا",
                $"میزان صدای اصلی: {(settings.masterVolume * 100f):0} درصد",
                "افزایش ۱۰ درصد",
                () =>
                {
                    float value = Mathf.Clamp(settings.masterVolume + 0.1f, 0f, 1f);
                    _manager.Hub.Settings.SetVolume(value);
                    AudioListener.volume = value;
                    RefreshAfterAction($"بلندی صدا روی {value * 100f:0} درصد قرار گرفت.");
                }, null);

            AddCard(content, "بازنشانی تنظیمات",
                "تنظیمات ذخیره‌شده به حالت پیش‌فرض برمی‌گردد.",
                "بازنشانی", () =>
                {
                    _manager.Hub.Settings.ResetToDefaults();
                    AudioListener.volume = GameState.Data.settings.masterVolume;
                    RefreshAfterAction("تنظیمات به حالت پیش‌فرض بازگشت.");
                }, null);

            AddCard(content, "آموزش اولیه",
                $"{_manager.Hub.Tutorial.CompletedCount()} از {_manager.Hub.Tutorial.TotalCount()} گام تکمیل شده",
                null, null, null);
            foreach (var step in _manager.Hub.Tutorial.BuildAll())
            {
                AddCard(content, step.NameFa,
                    $"{step.Description}\n{(step.Done ? "تکمیل شده" : step.Current ? "گام بعدی" : "در انتظار")}",
                    null, null, null);
            }
        }

        private void RenderReward(Transform content)
        {
            var reward = _manager.Hub.RewardWindow;
            AddCard(content, reward.Title,
                reward.Visible
                    ? $"{reward.StageNameFa}\nپاداش دریافت‌شده: {reward.RewardSummary()}"
                    : "هنوز پاداشی برای نمایش وجود ندارد.",
                "بازگشت به قلمرو",
                () => _manager.Hub.MainMenu.Show(GameScreen.Kingdom), null);
        }

        private Transform EnsureContent(Transform panel)
        {
            var existing = panel.Find("RuntimeScroll/Viewport/Content");
            if (existing != null) return existing;

            var scrollGo = new GameObject("RuntimeScroll", typeof(RectTransform), typeof(ScrollRect));
            scrollGo.transform.SetParent(panel, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(18, 18);
            scrollRt.offsetMax = new Vector2(-18, -18);

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewport.transform.SetParent(scrollGo.transform, false);
            var viewportRt = viewport.GetComponent<RectTransform>();
            viewportRt.anchorMin = Vector2.zero;
            viewportRt.anchorMax = Vector2.one;
            viewportRt.offsetMin = Vector2.zero;
            viewportRt.offsetMax = Vector2.zero;
            var viewportImage = viewport.GetComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
            viewportImage.raycastTarget = true;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(viewport.transform, false);
            var contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0, 1);
            contentRt.anchorMax = new Vector2(1, 1);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;

            var layout = contentGo.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 12f;
            layout.padding = new RectOffset(8, 8, 10, 10);
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.UpperCenter;

            var fitter = contentGo.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.viewport = viewportRt;
            scroll.content = contentRt;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return contentRt;
        }

        private static void Clear(Transform content)
        {
            for (int i = content.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(content.GetChild(i).gameObject);
        }

        private GameObject AddCard(Transform parent, string title, string details,
            string buttonText, Action action, Sprite sprite, bool interactable = true)
        {
            var card = new GameObject("Card", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            card.transform.SetParent(parent, false);
            card.GetComponent<Image>().color = new Color(0.10f, 0.14f, 0.22f, 0.97f);
            card.GetComponent<LayoutElement>().preferredHeight = CardHeight;

            CreateText(card.transform, title, new Vector2(0.30f, 0.70f), new Vector2(0.96f, 0.97f), 28, new Color(0.98f, 0.88f, 0.64f), TextAlignmentOptions.Right, true);
            CreateText(card.transform, details ?? "", new Vector2(0.05f, buttonText == null ? 0.08f : 0.28f), new Vector2(0.96f, 0.68f), 18, new Color(0.88f, 0.90f, 0.94f), TextAlignmentOptions.Right, false);

            if (sprite != null)
            {
                var artGo = new GameObject("Art", typeof(RectTransform), typeof(Image));
                artGo.transform.SetParent(card.transform, false);
                var artRt = artGo.GetComponent<RectTransform>();
                artRt.anchorMin = new Vector2(0.04f, 0.70f);
                artRt.anchorMax = new Vector2(0.25f, 0.96f);
                artRt.offsetMin = Vector2.zero;
                artRt.offsetMax = Vector2.zero;
                var img = artGo.GetComponent<Image>();
                img.sprite = sprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }

            if (!string.IsNullOrEmpty(buttonText))
            {
                var buttonGo = new GameObject("ActionButton", typeof(RectTransform), typeof(Image), typeof(Button));
                buttonGo.transform.SetParent(card.transform, false);
                var rt = buttonGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.08f, 0.04f);
                rt.anchorMax = new Vector2(0.92f, 0.24f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                var image = buttonGo.GetComponent<Image>();
                image.color = interactable
                    ? new Color(0.18f, 0.43f, 0.30f, 1f)
                    : new Color(0.23f, 0.26f, 0.31f, 1f);
                var button = buttonGo.GetComponent<Button>();
                button.targetGraphic = image;
                button.interactable = interactable && action != null;
                if (action != null) button.onClick.AddListener(() => action());
                CreateText(buttonGo.transform, buttonText, Vector2.zero, Vector2.one, 18, Color.white, TextAlignmentOptions.Center, true);
            }
            return card;
        }

        private RTLTextMeshPro CreateText(Transform parent, string value,
            Vector2 min, Vector2 max, float fontSize, Color color,
            TextAlignmentOptions alignment, bool bold)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(RTLTextMeshPro));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var text = go.GetComponent<RTLTextMeshPro>();
            if (_persianFont != null) text.font = _persianFont;
            text.Farsi = true;
            text.FixTags = true;
            text.ForceFix = true;
            text.text = value ?? "";
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.enableWordWrapping = true;
            text.raycastTarget = false;
            if (bold) text.fontStyle = FontStyles.Bold;
            return text;
        }

        private Sprite SpriteFor(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            return _art.TryGetValue(key, out var sprite) ? sprite : null;
        }

        private static string FormatResources(ResourceAmount amount)
        {
            if (amount == null) return "-";
            var parts = new List<string>();
            if (amount.gold > 0) parts.Add($"{amount.gold:N0} طلا");
            if (amount.wood > 0) parts.Add($"{amount.wood:N0} چوب");
            if (amount.stone > 0) parts.Add($"{amount.stone:N0} سنگ");
            if (amount.crystal > 0) parts.Add($"{amount.crystal:N0} کریستال");
            return parts.Count == 0 ? "-" : string.Join(" • ", parts);
        }
    }
}
