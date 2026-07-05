// ============================================================
// AchievementSystem.cs — Achievement manager singleton
// Defines all 8 achievements. Listens to GameEvents and auto-unlocks.
// Persists via SaveManager.Achievements[].
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;

namespace ZombieApocalypse.Managers
{
    public class AchievementSystem : Singleton<AchievementSystem>
    {
        // ── Achievement Index Constants ───────────────────────
        public const int ACH_FIRST_BLOOD       = 0;
        public const int ACH_ZOMBIE_HUNTER     = 1;
        public const int ACH_RESCUER           = 2;
        public const int ACH_DEFENDER          = 3;
        public const int ACH_BOSS_SLAYER       = 4;
        public const int ACH_MAX_LEVEL         = 5;
        public const int ACH_CAMPAIGN_COMPLETE = 6;
        public const int ACH_SURVIVOR          = 7;  // complete any level without dying

        private readonly AchievementData[] _definitions = new AchievementData[]
        {
            new AchievementData { AchievementID="first_blood",       Title="First Blood",        Description="Kill your first zombie."                     },
            new AchievementData { AchievementID="zombie_hunter",     Title="Zombie Hunter",      Description="Kill 500 zombies across the campaign."       },
            new AchievementData { AchievementID="rescuer",           Title="Rescuer",            Description="Successfully rescue all survivors."          },
            new AchievementData { AchievementID="defender",          Title="Defender",           Description="Complete all defense missions."               },
            new AchievementData { AchievementID="boss_slayer",       Title="Boss Slayer",        Description="Defeat the Final Boss."                      },
            new AchievementData { AchievementID="max_level",         Title="Max Level",          Description="Reach player level 25."                      },
            new AchievementData { AchievementID="campaign_complete", Title="Campaign Complete",  Description="Complete the full 25-level campaign."        },
            new AchievementData { AchievementID="survivor",          Title="Survivor",           Description="Complete a level without dying."             },
        };

        // Runtime tracking (not saved — derived from events each session)
        private int _killCount      = 0;
        private int _deathThisLevel = 0;
        private int _rescueCount    = 0;
        private int _defenseCount   = 0;

        // ── Lifecycle ─────────────────────────────────────────

        protected override void OnInitialize()
        {
            SubscribeToEvents();
        }

        private void SubscribeToEvents()
        {
            GameEvents.OnEnemyKilled            += HandleEnemyKilled;
            GameEvents.OnPlayerDied             += HandlePlayerDied;
            GameEvents.OnPlayerLevelUp          += HandleLevelUp;
            GameEvents.OnSurvivorRescued        += HandleSurvivorRescued;
            GameEvents.OnBossDefeated           += HandleBossDefeated;
            GameEvents.OnCampaignComplete       += HandleCampaignComplete;
            GameEvents.OnDefenseObjectiveDestroyed += HandleObjectiveDestroyed;
            GameEvents.OnAllWavesComplete       += HandleAllWavesComplete;
            GameEvents.OnLevelLoaded            += HandleLevelLoaded;
            GameEvents.OnMissionComplete        += HandleMissionComplete;
        }

        private void OnDestroy()
        {
            GameEvents.OnEnemyKilled            -= HandleEnemyKilled;
            GameEvents.OnPlayerDied             -= HandlePlayerDied;
            GameEvents.OnPlayerLevelUp          -= HandleLevelUp;
            GameEvents.OnSurvivorRescued        -= HandleSurvivorRescued;
            GameEvents.OnBossDefeated           -= HandleBossDefeated;
            GameEvents.OnCampaignComplete       -= HandleCampaignComplete;
            GameEvents.OnDefenseObjectiveDestroyed -= HandleObjectiveDestroyed;
            GameEvents.OnAllWavesComplete       -= HandleAllWavesComplete;
            GameEvents.OnLevelLoaded            -= HandleLevelLoaded;
            GameEvents.OnMissionComplete        -= HandleMissionComplete;
        }

        // ── Public API ────────────────────────────────────────

        public IReadOnlyList<AchievementData> GetAllAchievements()
        {
            // Sync unlock status from save
            for (int i = 0; i < _definitions.Length; i++)
                _definitions[i].IsUnlocked = SaveManager.Instance?.IsAchievementUnlocked(i) ?? false;
            return _definitions;
        }

        public void TryUnlock(int index)
        {
            if (SaveManager.Instance == null) return;
            if (SaveManager.Instance.IsAchievementUnlocked(index)) return;

            SaveManager.Instance.UnlockAchievement(index);

            var data     = _definitions[index];
            data.IsUnlocked = true;
            data.UnlockedTimestamp = System.DateTime.UtcNow.ToString("o");

            GameEvents.PublishAchievementUnlocked(data);
            GameEvents.PublishAudioEvent(AudioEventType.AchievementUnlocked, Vector3.zero);
        }

        // ── Event Handlers ────────────────────────────────────

        private void HandleEnemyKilled(int xp, int coins)
        {
            _killCount++;
            SaveManager.Instance?.RecordKill();

            TryUnlock(ACH_FIRST_BLOOD);   // first kill

            if (_killCount >= 500)
                TryUnlock(ACH_ZOMBIE_HUNTER);
        }

        private void HandlePlayerDied()
        {
            _deathThisLevel++;
            SaveManager.Instance?.RecordDeath();
        }

        private void HandleLevelUp(int newLevel)
        {
            if (newLevel >= 25) TryUnlock(ACH_MAX_LEVEL);
        }

        private void HandleSurvivorRescued(string id)
        {
            _rescueCount++;
            // ACH_RESCUER is unlocked via HandleMissionComplete on escort levels
        }

        private void HandleBossDefeated()
        {
            TryUnlock(ACH_BOSS_SLAYER);
        }

        private void HandleCampaignComplete(CampaignStats stats)
        {
            TryUnlock(ACH_CAMPAIGN_COMPLETE);
        }

        private void HandleObjectiveDestroyed()
        {
            // Reset defense count on failure — no achievement for failed defense
        }

        private void HandleAllWavesComplete()
        {
            _defenseCount++;
            if (_defenseCount >= 4) // all 4 defense missions
                TryUnlock(ACH_DEFENDER);
        }

        private void HandleLevelLoaded(LevelID id)
        {
            _deathThisLevel = 0; // reset per-level death tracking
        }

        private void HandleMissionComplete()
        {
            if (_deathThisLevel == 0)
                TryUnlock(ACH_SURVIVOR);

            // Check if all survivors rescued (escort missions 15-18)
            var save = SaveManager.Instance;
            if (save != null && save.CurrentSave != null)
            {
                if (save.CurrentSave.SurvivorsRescued >= 6) // total across all escort levels
                    TryUnlock(ACH_RESCUER);
            }
        }
    }
}
