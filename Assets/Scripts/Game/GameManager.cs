using System;
using UnityEngine;
using SimorghDominion.Game.Data;

namespace SimorghDominion.Game
{
    /// <summary>
    /// Root bootstrap for the game. One instance per GameScene scene.
    /// PendingTargetScreen is a one-shot intent set by launcher scenes
    /// (MainMenu / ArmyScene / MapScene) before the main scene loads.
    ///
    /// Lifecycle:
    ///   Awake  — load game state + content, apply offline catch-up
    ///   Update — production ticks every productionTickSec of game time
    ///   quit   — save (hooked once at Awake)
    ///
    /// Keep this thin: real logic lives in the pure-C# screens, runtime and
    /// state classes. This class only wires them together and owns the clock.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        /// <summary>One-shot intent from launcher scenes — consumed in Awake.</summary>
        public static SimorghDominion.Game.UI.GameScreen? PendingTargetScreen { get; set; }

        /// <summary>Read-only hub of every game screen controller.</summary>
        public UI.GameScreenHub Hub { get; private set; }

        /// <summary>The loaded game runtime (content packs + economy).</summary>
        public GameRuntime Runtime { get; private set; }

        public bool IsReady { get; private set; }

        private double _accumulatedTickSeconds = 0.0;
        private SimorghDominion.Game.UI.GameScreenDirector _director;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[GameManager] Duplicate GameManager in scene — self-destructing the extra one.");
                Destroy(gameObject);
                return;
            }
            Instance = this;

            GameState.Load();
            AudioListener.volume = GameState.Data?.settings?.masterVolume ?? 0.8f;

            Runtime = new GameRuntime();
            Runtime.LoadOrReset();

            // Seed a clean first-install save only after content has validated.
            // Existing player progress/resources are preserved by GameState.
            if (Runtime.IsContentValid && GameState.Data != null && !GameState.Data.initialized)
                GameState.InitializeNewGameFromEconomy(Runtime.Economy);

            Hub = new UI.GameScreenHub(Runtime);
            IsReady = Runtime.IsContentValid;
            _director = GetComponent<SimorghDominion.Game.UI.GameScreenDirector>();

            // Navigate to the launcher's requested screen (one-shot).
            if (PendingTargetScreen.HasValue)
            {
                try { Hub.MainMenu.Show(PendingTargetScreen.Value); }
                catch (System.Exception e) { Debug.LogWarning($"[GameManager] Pending target could not be applied: {e.Message}"); }
                finally { PendingTargetScreen = null; }
            }

            _director?.RefreshBalance(GameState.CurrentResources());

            // Offline catch-up once at startup
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var granted = Runtime.ApplyOfflineTicks(now);
            if (granted != null && !granted.IsZero())
            {
                Debug.Log($"[GameManager] Offline catch-up: gold={granted.gold} wood={granted.wood} stone={granted.stone} crystal={granted.crystal}");
                GameState.Save();
            }

            // Save on quit (Unity: Application.quitting, not OnApplicationQuit)
            Application.quitting += SaveOnQuit;
        }

        private void Update()
        {
            if (!IsReady || Runtime == null || Runtime.Economy == null) return;

            int tickSec = Math.Max(1, Runtime.Economy.productionTickSec);
            _accumulatedTickSeconds += Time.deltaTime;
            while (_accumulatedTickSeconds >= tickSec)
            {
                _accumulatedTickSeconds -= tickSec;
                var produced = Runtime.TickProduction();
                if (produced != null && !produced.IsZero())
                {
                    var before = GameState.CurrentResources();
                    var capped = GameEconomy.AddCapped(before, produced, Runtime.Economy.storageCaps);
                    GameState.TrackCrystalEarned(capped.crystal - before.crystal);
                    GameState.Data.gold = capped.gold;
                    GameState.Data.wood = capped.wood;
                    GameState.Data.stone = capped.stone;
                    GameState.Data.crystal = capped.crystal;
                    GameState.Data.lastTickUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    GameState.Save();
                    _director?.RefreshBalance(GameState.CurrentResources());
                }
            }
        }

        private void SaveOnQuit()
        {
            try { GameState.Save(); }
            catch { /* best-effort */ }
        }

        private void OnDestroy()
        {
            Application.quitting -= SaveOnQuit;
            try { GameState.Save(); }
            catch { /* best-effort */ }
            if (Instance == this) Instance = null;
        }
    }
}
