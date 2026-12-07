using UnityEngine;
using UnityEngine.SceneManagement;
using SimorghDominion.Game;
using SimorghDominion.Game.UI;

namespace SimorghDominion.Store
{
    /// <summary>
    /// Lightweight shop destination while in-app purchases are deferred.
    /// No billing SDK, network connection, or purchase flow is invoked.
    /// </summary>
    public sealed class StoreDeferredView : MonoBehaviour
    {
        public void ReturnToGame()
        {
            GameManager.PendingTargetScreen = GameScreen.Kingdom;
            SceneManager.LoadScene("GameScene", LoadSceneMode.Single);
        }
    }
}
