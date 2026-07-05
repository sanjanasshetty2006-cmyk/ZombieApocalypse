// ============================================================
// StatsTracker.cs — Session time tracker (per-scene MonoBehaviour)
// Writes elapsed play time to SaveManager on scene unload.
// ============================================================

using UnityEngine;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;

namespace ZombieApocalypse.Utilities
{
    public class StatsTracker : MonoBehaviour
    {
        private float _sessionStart;

        private void Start()
        {
            _sessionStart = Time.time;
        }

        private void OnDestroy()
        {
            float elapsed = Time.time - _sessionStart;
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
                SaveManager.Instance.CurrentSave.TotalTimePlayed += elapsed;
        }
    }
}
