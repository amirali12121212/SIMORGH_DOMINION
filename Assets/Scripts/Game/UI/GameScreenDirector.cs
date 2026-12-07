using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using SimorghDominion.Game.Data;
using UnityEngine.SceneManagement;

namespace SimorghDominion.Game.UI
{
    /// <summary>
    /// Wires the GameScene panel set + RTL nav bar to the pure-logic screen
    /// controllers in <see cref="GameScreenHub"/>. This is the ONLY view-wiring
    /// component in the main scene — all business rules live in the pure C#
    /// screens; this class never calculates anything.
    ///
    /// Lifetime: one instance in GameScene, found automatically by the builder.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class GameScreenDirector : MonoBehaviour
    {
        [SerializeField] private TMP_Text _balanceLabel;
        [SerializeField] private Transform _screenRoot;   // title/balance panels
        [SerializeField] private Transform _navRoot;      // NavBar transform

        private MainMenuController _menu;
        private readonly Dictionary<GameScreen, GameObject> _panels = new Dictionary<GameScreen, GameObject>();
        private readonly Dictionary<GameScreen, Button> _buttons = new Dictionary<GameScreen, Button>();

        private void Awake()
        {
            _menu = GameManager.Instance?.Hub?.MainMenu;
            if (_menu == null)
            {
                Debug.LogWarning("[GameScreenDirector] No GameManager/Hub found — panels will not navigate.");
                return;
            }

            // Cache panels by name
            if (_screenRoot != null)
            {
                foreach (Transform child in _screenRoot)
                {
                    if (TryParsePanelName(child.name, out var screen))
                        _panels[screen] = child.gameObject;
                }
            }

            // Cache nav buttons by name NavButton_N
            if (_navRoot != null)
            {
                foreach (Transform child in _navRoot)
                {
                    if (TryParseNavName(child.name, out var screen))
                    {
                        var btn = child.GetComponent<Button>();
                        if (btn != null)
                            _buttons[screen] = btn;
                    }
                }
            }

            // Wire nav buttons
            foreach (var kv in _buttons)
            {
                var target = kv.Key;
                if (kv.Value != null)
                    kv.Value.onClick.AddListener(() => Activate(target));
            }

            // Subscribe to the main-menu router so initial navigation takes effect
            _menu.OnScreenChanged += Apply;
            Apply(_menu.Current);
        }

        private void OnDestroy()
        {
            if (_menu != null) _menu.OnScreenChanged -= Apply;
        }

        // ---- Navigation -----------------------------------------------------

        public void Activate(GameScreen screen)
        {
            if (screen == GameScreen.Store)
            {
                // The store is its own scene — save + transition.
                GameState.Save();
                SceneManager.LoadScene("ShopScene", LoadSceneMode.Single);
                return;
            }
            _menu?.Show(screen);
        }

        private void Apply(GameScreen screen)
        {
            foreach (var kv in _panels)
                kv.Value.SetActive(kv.Key == screen);

            foreach (var kv in _buttons)
            {
                var img = kv.Value?.targetGraphic as Image;
                bool active = kv.Key == screen;
                if (img != null)
                    img.color = active
                        ? new Color(0.34f, 0.24f, 0.44f, 1f)   // active nav cell
                        : new Color(0.14f, 0.18f, 0.28f, 1f); // inactive
                if (kv.Value != null)
                    kv.Value.transform.localScale = active ? Vector3.one * 1.06f : Vector3.one;
            }
        }

        // ---- Balance display (called on Update by GameManager) ---------------

        public void RefreshBalance(ResourceAmount resources)
        {
            if (_balanceLabel == null) return;
            _balanceLabel.text =
                $"طلا ◉ {resources.gold:N0}   چوب ◉ {resources.wood:N0}   سنگ ◉ {resources.stone:N0}   کریستال ◉ {resources.crystal:N0}";
        }

        // ---- Name parsers ----------------------------------------------------

        private static bool TryParsePanelName(string name, out GameScreen screen)
        {
            switch (name)
            {
                case "Screen_MainMenu": screen = GameScreen.MainMenu; return true;
                case "Screen_Kingdom": screen = GameScreen.Kingdom; return true;
                case "Screen_Army": screen = GameScreen.Army; return true;
                case "Screen_Heroes": screen = GameScreen.Heroes; return true;
                case "Screen_LevelMap": screen = GameScreen.LevelMap; return true;
                case "Screen_Reward": screen = GameScreen.RewardWindow; return true;
                case "Screen_Settings": screen = GameScreen.Settings; return true;
                case "Screen_Missions": screen = GameScreen.Missions; return true;
                case "Screen_Achievements": screen = GameScreen.Achievements; return true;
            }
            screen = default;
            return false;
        }

        // Matches builder's nav layout: NavButton_0 = MainMenu, 1 = Kingdom,
        // 2 = Army, 3 = Heroes, 4 = LevelMap, 5 = Store, 6 = Settings,
        // 7 = Missions, 8 = Achievements
        private static bool TryParseNavName(string name, out GameScreen screen)
        {
            const string Prefix = "NavButton_";
            if (!name.StartsWith(Prefix)) { screen = default; return false; }
            if (!int.TryParse(name.Substring(Prefix.Length), out var idx)) { screen = default; return false; }
            switch (idx)
            {
                case 0: screen = GameScreen.MainMenu; return true;
                case 1: screen = GameScreen.Kingdom; return true;
                case 2: screen = GameScreen.Army; return true;
                case 3: screen = GameScreen.Heroes; return true;
                case 4: screen = GameScreen.LevelMap; return true;
                case 5: screen = GameScreen.Store; return true;
                case 6: screen = GameScreen.Settings; return true;
                case 7: screen = GameScreen.Missions; return true;
                case 8: screen = GameScreen.Achievements; return true;
            }
            screen = default;
            return false;
        }
    }
}
