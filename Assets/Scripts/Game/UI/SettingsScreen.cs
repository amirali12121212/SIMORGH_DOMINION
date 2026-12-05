using System;
using System.Linq;
using SimorghDominion.Game.Data;

namespace SimorghDominion.Game.UI
{
    /// <summary>Pure logic for the Settings screen.</summary>
    public class SettingsScreen : IGameScreenController
    {
        public GameScreen Screen => GameScreen.Settings;

        public GameSettings Get() => GameState.Data?.settings ?? new GameSettings();

        public void SetSfxEnabled(bool enabled)
        {
            var s = Get();
            s.sfxEnabled = enabled;
            Save();
        }

        public void SetMusicEnabled(bool enabled)
        {
            var s = Get();
            s.musicEnabled = enabled;
            Save();
        }

        public void SetVolume(float volume)
        {
            var s = Get();
            s.masterVolume = Math.Clamp(volume, 0f, 1f);
            Save();
        }

        public void ResetToDefaults()
        {
            if (GameState.Data == null) return;
            GameState.Data.settings = new GameSettings();
            Save();
        }

        private void Save()
        {
            if (GameState.Data == null) return;
            GameState.Save();
        }

        /// <summary>Label shown next to the volume slider.</summary>
        public string VolumeLabel => $"{Math.Round((Get().masterVolume) * 100f)}%";
    }

    /// <summary>
    /// Pure error display/summary for the reward window. Harmless to display,
    /// never mutates the game state — the reward is applied by Kingdom/
    /// LevelMap actions before the window shows.
    /// </summary>
    public class RewardWindowViewModel
    {
        public string Title => "برد موفقیت آمیز";
        public string StageId { get; private set; }
        public string StageNameFa { get; private set; }
        public ResourceAmount Rewards { get; private set; }
        public bool Visible { get; private set; }

        public void Show(StageDefinition stage)
        {
            StageId = stage?.id;
            StageNameFa = stage?.nameFa ?? "مرحله";
            Rewards = stage?.rewards?.Copy() ?? ResourceAmount.Zero();
            Visible = stage != null;
        }

        public void Hide()
        {
            Visible = false;
            StageId = null;
            StageNameFa = null;
            Rewards = null;
        }

        public string RewardSummary()
        {
            if (!Visible || Rewards == null) return "-";
            var parts = new System.Collections.Generic.List<string>();
            if (Rewards.gold > 0) parts.Add($"{Rewards.gold:n0} طلا");
            if (Rewards.wood > 0) parts.Add($"{Rewards.wood:n0} چوب");
            if (Rewards.stone > 0) parts.Add($"{Rewards.stone:n0} سنگ");
            if (Rewards.crystal > 0) parts.Add($"{Rewards.crystal:n0} کریستال");
            return parts.Count == 0 ? "-" : string.Join(" • ", parts);
        }
    }

    /// <summary>
    /// Navigation between game screens. The UGUI view binds to this; actual
    /// panel swapping happens in the views.
    /// </summary>
    public class MainMenuController : IGameScreenController
    {
        private GameScreen _current = GameScreen.MainMenu;

        public GameScreen Screen => GameScreen.MainMenu;
        public GameScreen Current => _current;
        public event Action<GameScreen> OnScreenChanged;

        public void Show(GameScreen screen)
        {
            if (screen == _current) return;
            _current = screen;
            OnScreenChanged?.Invoke(screen);
        }

        public void Back()
        {
            Show(GameScreen.MainMenu);
        }
    }
}
