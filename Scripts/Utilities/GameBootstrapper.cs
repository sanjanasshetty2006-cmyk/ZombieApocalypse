// ============================================================
// GameBootstrapper.cs — Guarantees core managers exist
// Place one instance in the FIRST scene only (MainMenu).
// Because all managers use DontDestroyOnLoad via Singleton<T>,
// they persist for the rest of the application lifetime.
// ============================================================

using UnityEngine;
using ZombieApocalypse.Managers;

namespace ZombieApocalypse.Utilities
{
    /// <summary>
    /// Touches each manager's Instance property once at startup so they
    /// initialize in a predictable order, regardless of which scene
    /// is opened first in the Editor. Safe to include in every scene —
    /// the Singleton base class prevents duplicates automatically.
    /// </summary>
    public class GameBootstrapper : MonoBehaviour
    {
        private void Awake()
        {
            // Order matters: SaveManager must exist before others read settings/save data.
            _ = SaveManager.Instance;
            _ = AudioManager.Instance;
            _ = GameManager.Instance;
            _ = LevelManager.Instance;
            _ = UIManager.Instance;
            _ = ShopManager.Instance;
            _ = AchievementSystem.Instance;

            Destroy(gameObject); // bootstrapper itself is not needed after this frame
        }
    }
}
