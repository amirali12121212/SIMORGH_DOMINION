using UnityEngine;
using UnityEngine.SceneManagement;

namespace SimorghDominion.Game.UI
{
    /// <summary>
    /// Thin launcher — used by the launcher scene files (MainMenu / ArmyScene /
    /// MapScene). Sets a one-shot target screen and loads GameScene, which
    /// consumes the intent and navigates to the requested screen.
    /// </summary>
    public class SceneBootstrapper : MonoBehaviour
    {
        [SerializeField] private GameScreen _targetScreen = GameScreen.MainMenu;
        [SerializeField] private string _targetScene = "GameScene";

        private bool _isLoading;

        /// <summary>Called by the launcher's visible start button.</summary>
        public void Begin()
        {
            if (_isLoading) return;
            _isLoading = true;
            SimorghDominion.Game.GameManager.PendingTargetScreen = _targetScreen;
            SceneManager.LoadScene(_targetScene, LoadSceneMode.Single);
        }
    }
}
