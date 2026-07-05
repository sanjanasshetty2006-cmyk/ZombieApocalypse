// ============================================================
// PlayerStatsManager.cs — Manages player progression stats
// XP, levelling, coins. Emits events for UI and save system.
// ============================================================

using UnityEngine;
using ZombieApocalypse.Core;

namespace ZombieApocalypse.Managers
{
    public class PlayerStatsManager : MonoBehaviour
    {
        private PlayerStats _stats = new PlayerStats();
        public  PlayerStats Stats  => _stats;

        private void Start()
        {
            LoadFromSave();

            // Subscribe to enemy kill events to award XP/coins
            GameEvents.OnEnemyKilled += AwardKillRewards;
        }

        private void OnDestroy()
        {
            GameEvents.OnEnemyKilled -= AwardKillRewards;
        }

        // ── Public API ───────────────────────────────────────

        public void AddXP(int amount)
        {
            _stats.XP += amount;
            GameEvents.PublishPlayerXPChanged(_stats.XP, _stats.XPToNextLevel);

            while (_stats.TryLevelUp())
                GameEvents.PublishPlayerLevelUp(_stats.Level);
        }

        public void AddCoins(int amount)
        {
            _stats.Coins += amount;
            GameEvents.PublishPlayerCoinsChanged(_stats.Coins);
        }

        public void SpendCoins(int amount)
        {
            _stats.Coins = Mathf.Max(0, _stats.Coins - amount);
            GameEvents.PublishPlayerCoinsChanged(_stats.Coins);
        }

        // ── Private Helpers ──────────────────────────────────

        private void AwardKillRewards(int xp, int coins)
        {
            AddXP(xp);
            AddCoins(coins);
        }

        private void LoadFromSave()
        {
            var save = SaveManager.Instance?.CurrentSave;
            if (save == null) return;

            _stats.Level  = save.PlayerLevel;
            _stats.XP     = save.PlayerXP;
            _stats.Coins  = save.Coins;

            // Broadcast initial values to UI
            GameEvents.PublishPlayerXPChanged(_stats.XP, _stats.XPToNextLevel);
            GameEvents.PublishPlayerLevelUp(_stats.Level);
            GameEvents.PublishPlayerCoinsChanged(_stats.Coins);
        }
    }
}
