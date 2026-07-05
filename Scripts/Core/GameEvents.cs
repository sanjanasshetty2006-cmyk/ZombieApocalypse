// ============================================================
// GameEvents.cs — Central event bus (Observer pattern)
// Systems publish and subscribe without direct references.
// New events can be added in Phase 2/3 without touching subscribers.
// ============================================================

using System;
using UnityEngine;

namespace ZombieApocalypse.Core
{
    public static class GameEvents
    {
        // ── Player ───────────────────────────────────────────
        public static event Action<float, float>       OnPlayerHealthChanged;   // current, max
        public static event Action<int, int>           OnPlayerXPChanged;       // current, toNext
        public static event Action<int>                OnPlayerLevelUp;         // new level
        public static event Action<int>                OnPlayerCoinsChanged;    // total coins
        public static event Action                     OnPlayerDied;
        public static event Action                     OnPlayerRespawned;
        public static event Action<PlayerState>        OnPlayerStateChanged;

        // ── Weapons ──────────────────────────────────────────
        public static event Action<int, int>           OnAmmoChanged;           // current mag, reserve
        public static event Action                     OnWeaponFired;
        public static event Action                     OnWeaponReloadStart;
        public static event Action                     OnWeaponReloadEnd;
        public static event Action<WeaponType>         OnWeaponEquipped;

        // ── Enemies ──────────────────────────────────────────
        public static event Action<GameObject>         OnEnemyDied;
        public static event Action<int, int>           OnEnemyKilled;           // xp reward, coin reward
        public static event Action<int>                OnActiveEnemyCountChanged;

        // ── Mission / Level ──────────────────────────────────
        public static event Action<ObjectiveData>      OnObjectiveUpdated;
        public static event Action                     OnMissionComplete;
        public static event Action                     OnMissionFailed;
        public static event Action<LevelID>            OnLevelLoading;
        public static event Action<LevelID>            OnLevelLoaded;

        // ── Game State ───────────────────────────────────────
        public static event Action<GameState>          OnGameStateChanged;
        public static event Action                     OnGamePaused;
        public static event Action                     OnGameResumed;

        // ── Save System ──────────────────────────────────────
        public static event Action                     OnGameSaved;
        public static event Action                     OnGameLoaded;

        // ── Audio ────────────────────────────────────────────
        public static event Action<AudioEventType, Vector3> OnAudioEvent;   // event + world position

        // ── Publishers (static helpers called by game systems) ──

        public static void PublishPlayerHealthChanged(float current, float max)
            => OnPlayerHealthChanged?.Invoke(current, max);

        public static void PublishPlayerXPChanged(int current, int toNext)
            => OnPlayerXPChanged?.Invoke(current, toNext);

        public static void PublishPlayerLevelUp(int newLevel)
            => OnPlayerLevelUp?.Invoke(newLevel);

        public static void PublishPlayerCoinsChanged(int total)
            => OnPlayerCoinsChanged?.Invoke(total);

        public static void PublishPlayerDied()
            => OnPlayerDied?.Invoke();

        public static void PublishPlayerRespawned()
            => OnPlayerRespawned?.Invoke();

        public static void PublishPlayerStateChanged(PlayerState state)
            => OnPlayerStateChanged?.Invoke(state);

        public static void PublishAmmoChanged(int current, int reserve)
            => OnAmmoChanged?.Invoke(current, reserve);

        public static void PublishWeaponFired()
            => OnWeaponFired?.Invoke();

        public static void PublishWeaponReloadStart()
            => OnWeaponReloadStart?.Invoke();

        public static void PublishWeaponReloadEnd()
            => OnWeaponReloadEnd?.Invoke();

        public static void PublishWeaponEquipped(WeaponType type)
            => OnWeaponEquipped?.Invoke(type);

        public static void PublishEnemyDied(GameObject enemy)
            => OnEnemyDied?.Invoke(enemy);

        public static void PublishEnemyKilled(int xp, int coins)
            => OnEnemyKilled?.Invoke(xp, coins);

        public static void PublishActiveEnemyCountChanged(int count)
            => OnActiveEnemyCountChanged?.Invoke(count);

        public static void PublishObjectiveUpdated(ObjectiveData data)
            => OnObjectiveUpdated?.Invoke(data);

        public static void PublishMissionComplete()
            => OnMissionComplete?.Invoke();

        public static void PublishMissionFailed()
            => OnMissionFailed?.Invoke();

        public static void PublishLevelLoading(LevelID id)
            => OnLevelLoading?.Invoke(id);

        public static void PublishLevelLoaded(LevelID id)
            => OnLevelLoaded?.Invoke(id);

        public static void PublishGameStateChanged(GameState state)
            => OnGameStateChanged?.Invoke(state);

        public static void PublishGamePaused()
            => OnGamePaused?.Invoke();

        public static void PublishGameResumed()
            => OnGameResumed?.Invoke();

        public static void PublishGameSaved()
            => OnGameSaved?.Invoke();

        public static void PublishGameLoaded()
            => OnGameLoaded?.Invoke();

        public static void PublishAudioEvent(AudioEventType type, Vector3 position = default)
            => OnAudioEvent?.Invoke(type, position);


        // ── Phase 2: Weapons ─────────────────────────────────
        public static event Action<int>                OnGrenadeCountChanged;   // remaining grenades
        public static event Action<WeaponType, WeaponType> OnWeaponSwitched;    // from, to
        public static event Action<float>              OnExplosion;             // blast radius

        // ── Phase 2: Skill / Progression ─────────────────────
        public static event Action<SkillData>          OnSkillDataChanged;
        public static event Action<int>                OnSkillPointsChanged;    // total available

        // ── Phase 2: Shop ─────────────────────────────────────
        public static event Action<ShopItemData>       OnShopItemPurchased;
        public static event Action<bool>               OnShopOpened;            // true=open

        // ── Phase 2: Armor ────────────────────────────────────
        public static event Action<float>              OnArmorChanged;          // current reduction %

        // ── Phase 2: Special Mission (Level14) ───────────────
        public static event Action<float>              OnEscapeTimerUpdated;    // seconds remaining
        public static event Action<int>                OnWaypointReached;       // index
        public static event Action                     OnEscapeComplete;
        public static event Action                     OnEscapeFailed;

        // ── Phase 2: Poison ───────────────────────────────────
        public static event Action<bool>               OnPlayerPoisoned;        // true = poisoned

        // ── Phase 2 Publishers ────────────────────────────────

        public static void PublishGrenadeCountChanged(int count)
            => OnGrenadeCountChanged?.Invoke(count);

        public static void PublishWeaponSwitched(WeaponType from, WeaponType to)
            => OnWeaponSwitched?.Invoke(from, to);

        public static void PublishExplosion(float radius)
            => OnExplosion?.Invoke(radius);

        public static void PublishSkillDataChanged(SkillData data)
            => OnSkillDataChanged?.Invoke(data);

        public static void PublishSkillPointsChanged(int points)
            => OnSkillPointsChanged?.Invoke(points);

        public static void PublishShopItemPurchased(ShopItemData item)
            => OnShopItemPurchased?.Invoke(item);

        public static void PublishShopOpened(bool isOpen)
            => OnShopOpened?.Invoke(isOpen);

        public static void PublishArmorChanged(float reduction)
            => OnArmorChanged?.Invoke(reduction);

        public static void PublishEscapeTimerUpdated(float seconds)
            => OnEscapeTimerUpdated?.Invoke(seconds);

        public static void PublishWaypointReached(int index)
            => OnWaypointReached?.Invoke(index);

        public static void PublishEscapeComplete()
            => OnEscapeComplete?.Invoke();

        public static void PublishEscapeFailed()
            => OnEscapeFailed?.Invoke();

        public static void PublishPlayerPoisoned(bool isPoisoned)
            => OnPlayerPoisoned?.Invoke(isPoisoned);


        // ── Phase 3: Survivors ────────────────────────────────
        public static event Action<string, float, float> OnSurvivorHealthChanged;  // id, current, max
        public static event Action<string>               OnSurvivorDied;            // survivorID
        public static event Action<string>               OnSurvivorRescued;         // survivorID
        public static event Action<int>                  OnActiveSurvivorCountChanged;

        // ── Phase 3: Defense ──────────────────────────────────
        public static event Action<float, float>         OnDefenseObjectiveHealthChanged; // current, max
        public static event Action                       OnDefenseObjectiveDestroyed;
        public static event Action<int, int>             OnWaveChanged;             // current, total
        public static event Action                       OnAllWavesComplete;

        // ── Phase 3: Boss ─────────────────────────────────────
        public static event Action<float, float>         OnBossHealthChanged;       // current, max
        public static event Action<int>                  OnBossPhaseChanged;        // phase 1-4
        public static event Action                       OnBossDefeated;
        public static event Action                       OnBossIntroStarted;

        // ── Phase 3: Achievements ─────────────────────────────
        public static event Action<AchievementData>      OnAchievementUnlocked;

        // ── Phase 3: Campaign / Ending ───────────────────────
        public static event Action<CampaignStats>        OnCampaignComplete;
        public static event Action                       OnCreditsStarted;
        public static event Action<GameState>            OnCinematicStarted;

        // ── Phase 3: Stats Tracking ───────────────────────────
        public static event Action                       OnShotFired;
        public static event Action                       OnSurvivorKillCredited;

        // ── Phase 3 Publishers ────────────────────────────────

        public static void PublishSurvivorHealthChanged(string id, float current, float max)
            => OnSurvivorHealthChanged?.Invoke(id, current, max);

        public static void PublishSurvivorDied(string id)
            => OnSurvivorDied?.Invoke(id);

        public static void PublishSurvivorRescued(string id)
            => OnSurvivorRescued?.Invoke(id);

        public static void PublishActiveSurvivorCountChanged(int count)
            => OnActiveSurvivorCountChanged?.Invoke(count);

        public static void PublishDefenseObjectiveHealthChanged(float current, float max)
            => OnDefenseObjectiveHealthChanged?.Invoke(current, max);

        public static void PublishDefenseObjectiveDestroyed()
            => OnDefenseObjectiveDestroyed?.Invoke();

        public static void PublishWaveChanged(int current, int total)
            => OnWaveChanged?.Invoke(current, total);

        public static void PublishAllWavesComplete()
            => OnAllWavesComplete?.Invoke();

        public static void PublishBossHealthChanged(float current, float max)
            => OnBossHealthChanged?.Invoke(current, max);

        public static void PublishBossPhaseChanged(int phase)
            => OnBossPhaseChanged?.Invoke(phase);

        public static void PublishBossDefeated()
            => OnBossDefeated?.Invoke();

        public static void PublishBossIntroStarted()
            => OnBossIntroStarted?.Invoke();

        public static void PublishAchievementUnlocked(AchievementData data)
            => OnAchievementUnlocked?.Invoke(data);

        public static void PublishCampaignComplete(CampaignStats stats)
            => OnCampaignComplete?.Invoke(stats);

        public static void PublishCreditsStarted()
            => OnCreditsStarted?.Invoke();

        public static void PublishCinematicStarted(GameState context)
            => OnCinematicStarted?.Invoke(context);

        public static void PublishShotFired()
            => OnShotFired?.Invoke();

        public static void PublishSurvivorKillCredited()
            => OnSurvivorKillCredited?.Invoke();

        /// <summary>
        /// Call this when a scene is unloaded to avoid null-ref subscriber leaks.
        /// Managers that persist between scenes should re-subscribe on Awake.
        /// </summary>
        public static void ClearAllSceneListeners()
        {
            OnPlayerHealthChanged    = null;
            OnPlayerXPChanged        = null;
            OnPlayerLevelUp          = null;
            OnPlayerCoinsChanged     = null;
            OnPlayerDied             = null;
            OnPlayerRespawned        = null;
            OnPlayerStateChanged     = null;
            OnAmmoChanged            = null;
            OnWeaponFired            = null;
            OnWeaponReloadStart      = null;
            OnWeaponReloadEnd        = null;
            OnWeaponEquipped         = null;
            OnEnemyDied              = null;
            OnEnemyKilled            = null;
            OnActiveEnemyCountChanged= null;
            OnObjectiveUpdated       = null;
            OnMissionComplete        = null;
            OnMissionFailed          = null;
            OnLevelLoading           = null;
            OnLevelLoaded            = null;
            OnGameStateChanged       = null;
            OnGamePaused             = null;
            OnGameResumed            = null;
            OnAudioEvent             = null;
            // NOTE: OnGameSaved / OnGameLoaded are NOT cleared —
            //       SaveManager is persistent and needs to keep its subscription.
        }
    }
}
