// ============================================================
// GameManager.cs — Master game state machine
// Controls game flow: playing → paused → game over → mission complete
// ============================================================

using System.Collections;
using UnityEngine;
using ZombieApocalypse.Core;

namespace ZombieApocalypse.Managers
{
    public class GameManager : Singleton<GameManager>
    {
        // ── State ─────────────────────────────────────────────
        private GameState _currentState = GameState.MainMenu;

        public GameState CurrentState
        {
            get => _currentState;
            private set
            {
                if (_currentState == value) return;
                _currentState = value;
                GameEvents.PublishGameStateChanged(_currentState);
            }
        }

        public bool IsPlaying  => _currentState == GameState.Playing;
        public bool IsPaused   => _currentState == GameState.Paused;
        public bool IsGameOver => _currentState == GameState.GameOver;

        // ── Level Config ─────────────────────────────────────
        [Header("Level Configurations")]
        [SerializeField] private LevelConfig[] _levelConfigs;

        private LevelConfig _activeLevelConfig;
        public  LevelConfig ActiveLevelConfig => _activeLevelConfig;

        // ── Respawn ──────────────────────────────────────────
        [Header("Respawn")]
        [SerializeField] private float _respawnDelay = 3f;

        // ── Lifecycle ────────────────────────────────────────
        protected override void OnInitialize()
        {
            InitDefaultLevelConfigs();
            SubscribeToEvents();
        }

        private void SubscribeToEvents()
        {
            GameEvents.OnPlayerDied       += HandlePlayerDied;
            GameEvents.OnMissionComplete  += HandleMissionComplete;
        }

        private void OnDestroy()
        {
            GameEvents.OnPlayerDied       -= HandlePlayerDied;
            GameEvents.OnMissionComplete  -= HandleMissionComplete;
        }

        // ── Public API ───────────────────────────────────────

        public void StartGame(LevelID levelId)
        {
            CurrentState = GameState.Loading;
            _activeLevelConfig = GetLevelConfig(levelId);
            LevelManager.Instance.LoadLevel(levelId);
        }

        public void SetPlaying()
        {
            CurrentState = GameState.Playing;
            Time.timeScale = 1f;
            GameEvents.PublishGameResumed();
        }

        public void PauseGame()
        {
            if (_currentState != GameState.Playing) return;
            CurrentState   = GameState.Paused;
            Time.timeScale = 0f;
            GameEvents.PublishGamePaused();
        }

        public void ResumeGame()
        {
            if (_currentState != GameState.Paused) return;
            CurrentState   = GameState.Playing;
            Time.timeScale = 1f;
            GameEvents.PublishGameResumed();
        }

        public void RestartLevel()
        {
            Time.timeScale = 1f;
            var current = LevelManager.Instance.CurrentLevelID;
            StartGame(current);
        }

        public void LoadMainMenu()
        {
            Time.timeScale = 1f;
            CurrentState   = GameState.MainMenu;
            LevelManager.Instance.LoadMainMenu();
        }

        // ── Event Handlers ───────────────────────────────────

        private void HandlePlayerDied()
        {
            if (IsGameOver) return;
            CurrentState = GameState.GameOver;
            StartCoroutine(GameOverRoutine());
        }

        private void HandleMissionComplete()
        {
            if (!IsPlaying) return;
            CurrentState = GameState.MissionComplete;

            // Autosave on mission complete
            SaveManager.Instance.SaveGame();

            StartCoroutine(MissionCompleteRoutine());
        }

        private IEnumerator GameOverRoutine()
        {
            yield return new WaitForSeconds(2f);  // death animation window
            UIManager.Instance.ShowScreen(UIScreen.GameOver);
        }

        private IEnumerator MissionCompleteRoutine()
        {
            yield return new WaitForSeconds(1f);
            UIManager.Instance.ShowScreen(UIScreen.MissionComplete);
        }

        // ── Level Config Helpers ─────────────────────────────

        public LevelConfig GetLevelConfig(LevelID id)
        {
            foreach (var cfg in _levelConfigs)
                if (cfg.LevelId == id) return cfg;

            Debug.LogWarning($"[GameManager] No config found for {id}. Returning default.");
            return CreateDefaultConfig(id);
        }

        private void InitDefaultLevelConfigs()
        {
            // Provide runtime defaults if Inspector hasn't been wired yet.
            // Inspector assignments always win (checked by having _levelConfigs assigned).
            if (_levelConfigs != null && _levelConfigs.Length > 0) return;

            _levelConfigs = new LevelConfig[]
            {
                // Phase 1
                CreateDefaultConfig(LevelID.Level01_Street),
                CreateDefaultConfig(LevelID.Level02_Parking),
                CreateDefaultConfig(LevelID.Level03_Market),
                CreateDefaultConfig(LevelID.Level04_Warehouse),
                CreateDefaultConfig(LevelID.Level05_Police),
                // Phase 2
                CreateDefaultConfig(LevelID.Level06_Hospital),
                CreateDefaultConfig(LevelID.Level07_School),
                CreateDefaultConfig(LevelID.Level08_Subway),
                CreateDefaultConfig(LevelID.Level09_Factory),
                CreateDefaultConfig(LevelID.Level10_CityHall),
                CreateDefaultConfig(LevelID.Level11_Industrial),
                CreateDefaultConfig(LevelID.Level12_WarehouseDist),
                CreateDefaultConfig(LevelID.Level13_PowerPlant),
                CreateDefaultConfig(LevelID.Level14_Special),
                // Phase 3
                CreateDefaultConfig(LevelID.Level15_SaveDoctor),
                CreateDefaultConfig(LevelID.Level16_EscortChild),
                CreateDefaultConfig(LevelID.Level17_RescueFamily),
                CreateDefaultConfig(LevelID.Level18_Mechanic),
                CreateDefaultConfig(LevelID.Level19_SafeHouse),
                CreateDefaultConfig(LevelID.Level20_RadioTower),
                CreateDefaultConfig(LevelID.Level21_Bridge),
                CreateDefaultConfig(LevelID.Level22_EvacBus),
                CreateDefaultConfig(LevelID.Level23_MutantFacility),
                CreateDefaultConfig(LevelID.Level24_MilitaryComplex),
                CreateDefaultConfig(LevelID.Level25_FinalExtraction),
            };
        }

        private LevelConfig CreateDefaultConfig(LevelID id)
        {
            return id switch
            {
                LevelID.Level01_Street    => new LevelConfig { LevelId = id, SceneName = "Level01_Street",    DisplayName = "Abandoned Street",   ObjectiveType = ObjectiveType.KillCount, ObjectiveTarget = 10, MaxEnemies = 15, SpawnInterval = 5f, IsUnlocked = true },
                LevelID.Level02_Parking   => new LevelConfig { LevelId = id, SceneName = "Level02_Parking",   DisplayName = "Parking Garage",     ObjectiveType = ObjectiveType.KillCount, ObjectiveTarget = 20, MaxEnemies = 25, SpawnInterval = 4f, IsUnlocked = false },
                LevelID.Level03_Market    => new LevelConfig { LevelId = id, SceneName = "Level03_Market",    DisplayName = "Supermarket",        ObjectiveType = ObjectiveType.KillCount, ObjectiveTarget = 30, MaxEnemies = 35, SpawnInterval = 4f, IsUnlocked = false },
                LevelID.Level04_Warehouse => new LevelConfig { LevelId = id, SceneName = "Level04_Warehouse", DisplayName = "Warehouse",          ObjectiveType = ObjectiveType.Survival,  ObjectiveTarget = 5,  MaxEnemies = 40, SpawnInterval = 3f, IsUnlocked = false },
                LevelID.Level05_Police    => new LevelConfig { LevelId = id, SceneName = "Level05_Police",    DisplayName = "Police Station",     ObjectiveType = ObjectiveType.KillCount, ObjectiveTarget = 50, MaxEnemies = 60, SpawnInterval = 2f, IsUnlocked = false },
                // Phase 2 levels
                LevelID.Level06_Hospital  => new LevelConfig { LevelId = id, SceneName = "Level06_Hospital",  DisplayName = "Hospital",           ObjectiveType = ObjectiveType.KillCount, ObjectiveTarget = 40, MaxEnemies = 50, SpawnInterval = 3f, IsUnlocked = false },
                LevelID.Level07_School    => new LevelConfig { LevelId = id, SceneName = "Level07_School",    DisplayName = "School",             ObjectiveType = ObjectiveType.KillCount, ObjectiveTarget = 45, MaxEnemies = 55, SpawnInterval = 3f, IsUnlocked = false },
                LevelID.Level08_Subway    => new LevelConfig { LevelId = id, SceneName = "Level08_Subway",    DisplayName = "Subway Station",     ObjectiveType = ObjectiveType.Survival,  ObjectiveTarget = 7,  MaxEnemies = 60, SpawnInterval = 2f, IsUnlocked = false },
                LevelID.Level09_Factory   => new LevelConfig { LevelId = id, SceneName = "Level09_Factory",   DisplayName = "Factory",            ObjectiveType = ObjectiveType.KillCount, ObjectiveTarget = 55, MaxEnemies = 65, SpawnInterval = 2f, IsUnlocked = false },
                LevelID.Level10_CityHall  => new LevelConfig { LevelId = id, SceneName = "Level10_CityHall",  DisplayName = "City Hall",          ObjectiveType = ObjectiveType.KillCount, ObjectiveTarget = 60, MaxEnemies = 70, SpawnInterval = 2f, IsUnlocked = false },
                LevelID.Level11_Industrial=> new LevelConfig { LevelId = id, SceneName = "Level11_Industrial",DisplayName = "Industrial Zone",     ObjectiveType = ObjectiveType.Survival,  ObjectiveTarget = 10, MaxEnemies = 80, SpawnInterval = 2f, IsUnlocked = false },
                LevelID.Level12_WarehouseDist=>new LevelConfig{LevelId = id, SceneName = "Level12_WarehouseDist",DisplayName="Warehouse District", ObjectiveType = ObjectiveType.KillCount, ObjectiveTarget = 70, MaxEnemies = 85, SpawnInterval = 1.5f,IsUnlocked = false},
                LevelID.Level13_PowerPlant=> new LevelConfig { LevelId = id, SceneName = "Level13_PowerPlant",DisplayName = "Power Plant",         ObjectiveType = ObjectiveType.KillCount, ObjectiveTarget = 80, MaxEnemies = 90, SpawnInterval = 1.5f,IsUnlocked = false },
                LevelID.Level14_Special   => new LevelConfig { LevelId = id, SceneName = "Level14_Special",   DisplayName = "Special Mission",        ObjectiveType = ObjectiveType.Reach,     ObjectiveTarget = 4,  MaxEnemies = 30,  SpawnInterval = 4f,   IsUnlocked = false },
                // Phase 3 — Survivor Missions
                LevelID.Level15_SaveDoctor   => new LevelConfig { LevelId = id, SceneName = "Level15_SaveDoctor",   DisplayName = "Save the Doctor",        ObjectiveType = ObjectiveType.Escort,    ObjectiveTarget = 1,  MaxEnemies = 35,  SpawnInterval = 4f,   IsUnlocked = false },
                LevelID.Level16_EscortChild  => new LevelConfig { LevelId = id, SceneName = "Level16_EscortChild",  DisplayName = "Escort the Child",       ObjectiveType = ObjectiveType.Escort,    ObjectiveTarget = 1,  MaxEnemies = 40,  SpawnInterval = 3.5f, IsUnlocked = false },
                LevelID.Level17_RescueFamily => new LevelConfig { LevelId = id, SceneName = "Level17_RescueFamily", DisplayName = "Rescue the Family",      ObjectiveType = ObjectiveType.Escort,    ObjectiveTarget = 3,  MaxEnemies = 50,  SpawnInterval = 3f,   IsUnlocked = false },
                LevelID.Level18_Mechanic     => new LevelConfig { LevelId = id, SceneName = "Level18_Mechanic",     DisplayName = "Protect the Mechanic",   ObjectiveType = ObjectiveType.Escort,    ObjectiveTarget = 1,  MaxEnemies = 55,  SpawnInterval = 3f,   IsUnlocked = false },
                // Phase 3 — Defense Missions
                LevelID.Level19_SafeHouse    => new LevelConfig { LevelId = id, SceneName = "Level19_SafeHouse",    DisplayName = "Defend the Safe House",  ObjectiveType = ObjectiveType.Defend,    ObjectiveTarget = 5,  MaxEnemies = 60,  SpawnInterval = 2.5f, IsUnlocked = false },
                LevelID.Level20_RadioTower   => new LevelConfig { LevelId = id, SceneName = "Level20_RadioTower",   DisplayName = "Defend the Radio Tower", ObjectiveType = ObjectiveType.Defend,    ObjectiveTarget = 6,  MaxEnemies = 65,  SpawnInterval = 2f,   IsUnlocked = false },
                LevelID.Level21_Bridge       => new LevelConfig { LevelId = id, SceneName = "Level21_Bridge",       DisplayName = "Hold the Bridge",        ObjectiveType = ObjectiveType.Defend,    ObjectiveTarget = 7,  MaxEnemies = 70,  SpawnInterval = 2f,   IsUnlocked = false },
                LevelID.Level22_EvacBus      => new LevelConfig { LevelId = id, SceneName = "Level22_EvacBus",      DisplayName = "Protect the Evac Bus",   ObjectiveType = ObjectiveType.Defend,    ObjectiveTarget = 8,  MaxEnemies = 75,  SpawnInterval = 1.5f, IsUnlocked = false },
                // Phase 3 — Elite
                LevelID.Level23_MutantFacility  => new LevelConfig { LevelId = id, SceneName = "Level23_MutantFacility",  DisplayName = "Mutant Outbreak Facility",  ObjectiveType = ObjectiveType.KillCount, ObjectiveTarget = 60, MaxEnemies = 80,  SpawnInterval = 2f,   IsUnlocked = false },
                LevelID.Level24_MilitaryComplex => new LevelConfig { LevelId = id, SceneName = "Level24_MilitaryComplex", DisplayName = "Military Research Complex", ObjectiveType = ObjectiveType.KillCount, ObjectiveTarget = 70, MaxEnemies = 90,  SpawnInterval = 1.5f, IsUnlocked = false },
                // Phase 3 — Final
                LevelID.Level25_FinalExtraction => new LevelConfig { LevelId = id, SceneName = "Level25_FinalExtraction", DisplayName = "Final Extraction",         ObjectiveType = ObjectiveType.BossKill,  ObjectiveTarget = 1,  MaxEnemies = 100, SpawnInterval = 1f,   IsUnlocked = false },
                _                         => new LevelConfig { LevelId = id, SceneName = "Level01_Street",    DisplayName = "Unknown",             ObjectiveType = ObjectiveType.KillCount, ObjectiveTarget = 10, MaxEnemies = 10, SpawnInterval = 5f, IsUnlocked = true  }
            };
        }

        // ── Quit ─────────────────────────────────────────────
        public void StartCredits()
        {
            CurrentState = GameState.Credits;
            SaveManager.Instance.SetCampaignComplete();
            GameEvents.PublishCreditsStarted();
        }

        public void SetCinematic()
        {
            CurrentState = GameState.Cinematic;
            Time.timeScale = 1f;
        }

        public void SetGameComplete()
        {
            CurrentState = GameState.GameComplete;
        }

        public void QuitGame()
        {
            SaveManager.Instance.SaveGame();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
