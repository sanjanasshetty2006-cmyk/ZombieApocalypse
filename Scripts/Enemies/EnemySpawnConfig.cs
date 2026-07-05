// ============================================================
// EnemySpawnConfig.cs — ScriptableObject defining enemy type weights per level
// Create via Assets > Create > ZombieApocalypse > EnemySpawnConfig
// Assign one per level scene on the LevelManager Inspector field.
// Phase 1 scenes can leave this null — LevelManager falls back to WalkerZombie only.
// ============================================================

using UnityEngine;

namespace ZombieApocalypse.Enemies
{
    [CreateAssetMenu(
        fileName = "EnemySpawnConfig",
        menuName  = "ZombieApocalypse/Enemy Spawn Config",
        order     = 1)]
    public class EnemySpawnConfig : ScriptableObject
    {
        [Header("Spawn Weights (must sum to 1.0)")]
        [Range(0f, 1f)] public float WalkerWeight  = 1.0f;
        [Range(0f, 1f)] public float RunnerWeight  = 0.0f;
        [Range(0f, 1f)] public float PoisonWeight  = 0.0f;
        [Range(0f, 1f)] public float ArmoredWeight = 0.0f;

        // Validates weights in Editor
        private void OnValidate()
        {
            float total = WalkerWeight + RunnerWeight + PoisonWeight + ArmoredWeight;
            if (!Mathf.Approximately(total, 1f) && total > 0f)
                Debug.LogWarning($"[EnemySpawnConfig] '{name}' weights sum to {total:F2} (should be 1.0)");
        }

        // ── Preset Configs ────────────────────────────────────
        // These can be baked as assets in Resources/ for each level.

        /// <summary>Level 1–5 style: walkers only.</summary>
        public static EnemySpawnConfig WalkersOnly()
        {
            var cfg = CreateInstance<EnemySpawnConfig>();
            cfg.WalkerWeight = 1f;
            return cfg;
        }

        /// <summary>Level 6–8: mostly walkers, some runners.</summary>
        public static EnemySpawnConfig EarlyPhase2()
        {
            var cfg = CreateInstance<EnemySpawnConfig>();
            cfg.WalkerWeight = 0.7f;
            cfg.RunnerWeight = 0.3f;
            return cfg;
        }

        /// <summary>Level 9–11: mixed threat.</summary>
        public static EnemySpawnConfig MidPhase2()
        {
            var cfg = CreateInstance<EnemySpawnConfig>();
            cfg.WalkerWeight  = 0.5f;
            cfg.RunnerWeight  = 0.25f;
            cfg.PoisonWeight  = 0.25f;
            return cfg;
        }

        /// <summary>Level 12–14: all types.</summary>
        public static EnemySpawnConfig LatePhase2()
        {
            var cfg = CreateInstance<EnemySpawnConfig>();
            cfg.WalkerWeight  = 0.35f;
            cfg.RunnerWeight  = 0.25f;
            cfg.PoisonWeight  = 0.20f;
            cfg.ArmoredWeight = 0.20f;
            return cfg;
        }
    }
}
