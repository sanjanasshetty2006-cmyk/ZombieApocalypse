// ============================================================
// SaveManager.cs — JSON-based persistent save system
// Supports autosave, manual save, and future expansion fields
// ============================================================

using System;
using System.IO;
using UnityEngine;
using ZombieApocalypse.Core;

namespace ZombieApocalypse.Managers
{
    // ── Save File Schema ─────────────────────────────────────
    // All fields are nullable/defaulted so older saves remain compatible.
    // New Phase 2/3 fields can be appended without breaking existing saves.
    [Serializable]
    public class SaveData
    {
        // Meta
        public string   SaveVersion     = "1.0.0";
        public string   SaveTimestamp   = "";

        // Player progress
        public int      PlayerLevel     = 1;
        public int      PlayerXP        = 0;
        public int      Coins           = 0;

        // Campaign progress
        public int      CurrentLevelID  = (int)LevelID.Level01_Street;
        public bool[]   UnlockedLevels  = new bool[26];  // index = LevelID int (Phase 3: 26 entries)

        // Weapon ownership  (index = WeaponType int)
        public bool[]   OwnedWeapons    = new bool[8];   // index = WeaponType int

        // Settings
        public GameSettings Settings    = new GameSettings();

        // Reserved expansion slots
        public string   ExtensionData   = "";  // JSON-encoded extension payload

        // ── Phase 2 Fields ────────────────────────────────────
        // Skill system
        public int      SkillPoints         = 0;
        public int      SkillDamageLevel    = 0;
        public int      SkillHealthLevel    = 0;
        public int      SkillSprintLevel    = 0;
        public int      SkillReloadLevel    = 0;

        // Armor
        public int      ArmorLevel          = 0;

        // Weapon upgrades (serialized as flat arrays for JsonUtility compat)
        // Index = WeaponType int; 3 values per weapon: damage, ammo, reload
        public int[]    WeaponUpgrades      = new int[12]; // 4 weapons x 3 upgrade slots

        // Grenade inventory
        public int      GrenadeCount        = 0;

        // ── Phase 3 Fields ────────────────────────────────────
        // Achievements — one bool per achievement ID (8 achievements)
        public bool[]   Achievements        = new bool[8];

        // Survivor/Defense/Boss progress
        public int      SurvivorsRescued    = 0;
        public int      DefensesCompleted   = 0;
        public int      BossesDefeated      = 0;
        public bool     FinalBossDefeated   = false;
        public bool     CampaignComplete    = false;
        public bool     EndingWatched       = false;

        // Campaign statistics
        public int      TotalKills          = 0;
        public int      TotalDeaths         = 0;
        public int      TotalShotsFired     = 0;
        public int      TotalCoinsEarned    = 0;
        public float    TotalTimePlayed     = 0f;
    }

    public class SaveManager : Singleton<SaveManager>
    {
        private const string SAVE_FILE_NAME = "savegame.json";
        private const string SAVE_VERSION   = "3.0.0";

        private SaveData _currentSave;
        public  SaveData CurrentSave => _currentSave;

        private string SavePath => Path.Combine(Application.persistentDataPath, SAVE_FILE_NAME);

        // ── Lifecycle ────────────────────────────────────────
        protected override void OnInitialize()
        {
            LoadGame();
        }

        // ── Public API ───────────────────────────────────────

        public void SaveGame()
        {
            if (_currentSave == null) _currentSave = new SaveData();

            // Snapshot live data from other managers
            SnapshotPlayerData();
            SnapshotLevelData();

            _currentSave.SaveTimestamp = DateTime.UtcNow.ToString("o");
            _currentSave.SaveVersion   = SAVE_VERSION;

            try
            {
                string json = JsonUtility.ToJson(_currentSave, prettyPrint: true);
                File.WriteAllText(SavePath, json);
                Debug.Log($"[SaveManager] Game saved to {SavePath}");
                GameEvents.PublishGameSaved();
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Save failed: {e.Message}");
            }
        }

        public void LoadGame()
        {
            if (!File.Exists(SavePath))
            {
                Debug.Log("[SaveManager] No save file found. Creating new save.");
                _currentSave = CreateNewSave();
                SaveGame();
                return;
            }

            try
            {
                string   json = File.ReadAllText(SavePath);
                SaveData loaded = JsonUtility.FromJson<SaveData>(json);

                // Forward-compatibility: migrate older saves if needed
                loaded = MigrateSave(loaded);
                _currentSave = loaded;

                Debug.Log($"[SaveManager] Save loaded (version {_currentSave.SaveVersion}).");
                GameEvents.PublishGameLoaded();
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Load failed: {e.Message}. Creating new save.");
                _currentSave = CreateNewSave();
            }
        }

        public void DeleteSave()
        {
            if (File.Exists(SavePath))
            {
                File.Delete(SavePath);
                Debug.Log("[SaveManager] Save file deleted.");
            }
            _currentSave = CreateNewSave();
        }

        public bool SaveExists() => File.Exists(SavePath);

        // ── Settings Helpers ─────────────────────────────────

        public GameSettings GetSettings()
        {
            return _currentSave?.Settings ?? new GameSettings();
        }

        public void SaveSettings(GameSettings settings)
        {
            if (_currentSave == null) _currentSave = CreateNewSave();
            _currentSave.Settings = settings;
            SaveGame();
        }

        // ── Level Unlock Helpers ──────────────────────────────

        public bool IsLevelUnlocked(LevelID id)
        {
            int index = (int)id;
            if (_currentSave == null || index >= _currentSave.UnlockedLevels.Length) return false;
            return _currentSave.UnlockedLevels[index];
        }

        public void UnlockLevel(LevelID id)
        {
            if (_currentSave == null) return;
            int index = (int)id;
            if (index < _currentSave.UnlockedLevels.Length)
                _currentSave.UnlockedLevels[index] = true;
        }

        // ── Weapon Ownership ─────────────────────────────────

        public bool OwnsWeapon(WeaponType type)
        {
            int index = (int)type;
            if (_currentSave == null || index >= _currentSave.OwnedWeapons.Length) return false;
            return _currentSave.OwnedWeapons[index];
        }

        public void UnlockWeapon(WeaponType type)
        {
            if (_currentSave == null) return;
            int index = (int)type;
            if (index < _currentSave.OwnedWeapons.Length)
                _currentSave.OwnedWeapons[index] = true;
        }


        // ── Phase 2: Skill Data ───────────────────────────────

        public SkillData GetSkillData()
        {
            if (_currentSave == null) return new SkillData();
            return new SkillData
            {
                SkillPoints      = _currentSave.SkillPoints,
                DamageLevel      = _currentSave.SkillDamageLevel,
                HealthLevel      = _currentSave.SkillHealthLevel,
                SprintLevel      = _currentSave.SkillSprintLevel,
                ReloadSpeedLevel = _currentSave.SkillReloadLevel
            };
        }

        public void SaveSkillData(SkillData data)
        {
            if (_currentSave == null) return;
            _currentSave.SkillPoints      = data.SkillPoints;
            _currentSave.SkillDamageLevel = data.DamageLevel;
            _currentSave.SkillHealthLevel = data.HealthLevel;
            _currentSave.SkillSprintLevel = data.SprintLevel;
            _currentSave.SkillReloadLevel = data.ReloadSpeedLevel;
        }

        // ── Phase 2: Armor ────────────────────────────────────

        public int GetArmorLevel() => _currentSave?.ArmorLevel ?? 0;

        public void SetArmorLevel(int level)
        {
            if (_currentSave == null) return;
            _currentSave.ArmorLevel = Mathf.Clamp(level, 0, ArmorData.MaxArmorLevel);
        }

        // ── Phase 2: Weapon Upgrades ─────────────────────────
        // Layout: [weaponIndex * 3 + 0] = damage, [+1] = ammo, [+2] = reload

        public WeaponUpgradeData GetWeaponUpgrade(WeaponType type)
        {
            int base_ = (int)type * 3;
            if (_currentSave == null || _currentSave.WeaponUpgrades == null
                || base_ + 2 >= _currentSave.WeaponUpgrades.Length)
                return new WeaponUpgradeData { WeaponType = type };

            return new WeaponUpgradeData
            {
                WeaponType   = type,
                DamageLevel  = _currentSave.WeaponUpgrades[base_],
                AmmoLevel    = _currentSave.WeaponUpgrades[base_ + 1],
                ReloadLevel  = _currentSave.WeaponUpgrades[base_ + 2]
            };
        }

        public void SaveWeaponUpgrade(WeaponUpgradeData data)
        {
            if (_currentSave == null || _currentSave.WeaponUpgrades == null) return;
            int base_ = (int)data.WeaponType * 3;
            if (base_ + 2 >= _currentSave.WeaponUpgrades.Length) return;
            _currentSave.WeaponUpgrades[base_]     = data.DamageLevel;
            _currentSave.WeaponUpgrades[base_ + 1] = data.AmmoLevel;
            _currentSave.WeaponUpgrades[base_ + 2] = data.ReloadLevel;
        }

        // ── Phase 2: Grenades ─────────────────────────────────

        public int GetGrenadeCount() => _currentSave?.GrenadeCount ?? 0;

        public void SetGrenadeCount(int count)
        {
            if (_currentSave == null) return;
            _currentSave.GrenadeCount = Mathf.Max(0, count);
        }


        // ── Phase 3: Achievements ─────────────────────────────

        public bool IsAchievementUnlocked(int index)
            => _currentSave != null && index < _currentSave.Achievements.Length
               && _currentSave.Achievements[index];

        public void UnlockAchievement(int index)
        {
            if (_currentSave == null || index >= _currentSave.Achievements.Length) return;
            if (_currentSave.Achievements[index]) return; // already unlocked
            _currentSave.Achievements[index] = true;
            SaveGame(); // autosave on achievement
        }

        // ── Phase 3: Campaign Progress ───────────────────────

        public void RecordSurvivorRescued()
        {
            if (_currentSave == null) return;
            _currentSave.SurvivorsRescued++;
        }

        public void RecordDefenseCompleted()
        {
            if (_currentSave == null) return;
            _currentSave.DefensesCompleted++;
        }

        public void RecordBossDefeated(bool isFinalBoss = false)
        {
            if (_currentSave == null) return;
            _currentSave.BossesDefeated++;
            if (isFinalBoss) _currentSave.FinalBossDefeated = true;
        }

        public void SetCampaignComplete()
        {
            if (_currentSave == null) return;
            _currentSave.CampaignComplete = true;
            _currentSave.EndingWatched    = true;
            SaveGame();
        }

        public bool IsCampaignComplete() => _currentSave?.CampaignComplete ?? false;

        // ── Phase 3: Campaign Statistics ─────────────────────

        public void RecordKill()
        {
            if (_currentSave == null) return;
            _currentSave.TotalKills++;
        }

        public void RecordDeath()
        {
            if (_currentSave == null) return;
            _currentSave.TotalDeaths++;
        }

        public void RecordShotFired()
        {
            if (_currentSave == null) return;
            _currentSave.TotalShotsFired++;
        }

        public void AddCoinsEarned(int amount)
        {
            if (_currentSave == null) return;
            _currentSave.TotalCoinsEarned += amount;
        }

        public CampaignStats GetCampaignStats()
        {
            if (_currentSave == null) return new CampaignStats();
            return new CampaignStats
            {
                TotalKills         = _currentSave.TotalKills,
                TotalDeaths        = _currentSave.TotalDeaths,
                SurvivorsRescued   = _currentSave.SurvivorsRescued,
                ObjectivesDefended = _currentSave.DefensesCompleted,
                BossesDefeated     = _currentSave.BossesDefeated,
                TotalTimePlayed    = _currentSave.TotalTimePlayed,
                TotalCoinsEarned   = _currentSave.TotalCoinsEarned,
                TotalShotsFired    = _currentSave.TotalShotsFired
            };
        }

        public SaveData CurrentSave => _currentSave;

        // ── Private Helpers ───────────────────────────────────

        private void SnapshotPlayerData()
        {
            // Pull live stats from PlayerStatsManager if it exists in scene
            var statsManager = FindObjectOfType<PlayerStatsManager>();
            if (statsManager == null) return;

            var stats = statsManager.Stats;
            _currentSave.PlayerLevel = stats.Level;
            _currentSave.PlayerXP    = stats.XP;
            _currentSave.Coins       = stats.Coins;
        }

        private void SnapshotLevelData()
        {
            if (LevelManager.Instance == null) return;
            _currentSave.CurrentLevelID = (int)LevelManager.Instance.CurrentLevelID;
        }

        private SaveData CreateNewSave()
        {
            var save = new SaveData
            {
                PlayerLevel    = 1,
                PlayerXP       = 0,
                Coins          = 0,
                CurrentLevelID = (int)LevelID.Level01_Street,
                UnlockedLevels = new bool[26],
                OwnedWeapons   = new bool[8],
                Settings       = new GameSettings(),
                SaveVersion    = SAVE_VERSION,
                SaveTimestamp  = DateTime.UtcNow.ToString("o")
            };
            // Level 1 and pistol are always unlocked by default
            save.UnlockedLevels[(int)LevelID.Level01_Street] = true;
            save.OwnedWeapons[(int)WeaponType.Pistol]        = true;
            return save;
        }

        private SaveData MigrateSave(SaveData loaded)
        {
            if (loaded == null) return CreateNewSave();

            // ── v1.0.0 → v2.0.0: expand arrays for Phase 2 ──────
            if (loaded.UnlockedLevels == null || loaded.UnlockedLevels.Length < 15)
            {
                var extended = new bool[15];
                if (loaded.UnlockedLevels != null)
                    Array.Copy(loaded.UnlockedLevels, extended,
                               Math.Min(loaded.UnlockedLevels.Length, 15));
                // Level01_Street always unlocked
                extended[(int)LevelID.Level01_Street] = true;
                loaded.UnlockedLevels = extended;
            }

            if (loaded.OwnedWeapons == null || loaded.OwnedWeapons.Length < 8)
            {
                var extended = new bool[8];
                if (loaded.OwnedWeapons != null)
                    Array.Copy(loaded.OwnedWeapons, extended,
                               Math.Min(loaded.OwnedWeapons.Length, 8));
                extended[(int)WeaponType.Pistol] = true;
                loaded.OwnedWeapons = extended;
            }

            if (loaded.Settings == null)
                loaded.Settings = new GameSettings();

            // Phase 2: weapon upgrades array
            if (loaded.WeaponUpgrades == null || loaded.WeaponUpgrades.Length < 12)
                loaded.WeaponUpgrades = new int[12];

            // Phase 3: expand UnlockedLevels to 26
            if (loaded.UnlockedLevels == null || loaded.UnlockedLevels.Length < 26)
            {
                var extended = new bool[26];
                if (loaded.UnlockedLevels != null)
                    Array.Copy(loaded.UnlockedLevels, extended,
                               Math.Min(loaded.UnlockedLevels.Length, 26));
                extended[(int)LevelID.Level01_Street] = true;
                loaded.UnlockedLevels = extended;
            }

            // Phase 3: achievement array
            if (loaded.Achievements == null || loaded.Achievements.Length < 8)
            {
                var extended = new bool[8];
                if (loaded.Achievements != null)
                    Array.Copy(loaded.Achievements, extended,
                               Math.Min(loaded.Achievements.Length, 8));
                loaded.Achievements = extended;
            }

            // Bump version chain
            if (loaded.SaveVersion == "1.0.0") loaded.SaveVersion = "2.0.0";
            if (loaded.SaveVersion == "2.0.0") loaded.SaveVersion = "3.0.0";

            return loaded;
        }
    }
}
