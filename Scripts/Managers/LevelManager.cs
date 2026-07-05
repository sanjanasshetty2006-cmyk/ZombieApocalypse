// ============================================================
// LevelManager.cs — Scene loading, level flow, enemy spawning
// ============================================================

using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using ZombieApocalypse.Core;

namespace ZombieApocalypse.Managers
{
    public class LevelManager : Singleton<LevelManager>
    {
        // ── State ─────────────────────────────────────────────
        private LevelID _currentLevelID = LevelID.MainMenu;
        public  LevelID CurrentLevelID  => _currentLevelID;

        private bool _isLoading = false;

        // ── Spawn Points (assigned in each scene via Inspector) ──
        [Header("Enemy Spawning")]
        [SerializeField] private Transform[] _spawnPoints;
        [SerializeField] private GameObject  _walkerZombiePrefab;

        // Phase 2 enemy prefabs — assign in Inspector
        [SerializeField] private GameObject  _runnerZombiePrefab;
        [SerializeField] private GameObject  _poisonZombiePrefab;
        [SerializeField] private GameObject  _armoredZombiePrefab;

        // Phase 2: enemy type weights per level (set via EnemySpawnConfig)
        [SerializeField] private EnemySpawnConfig _spawnConfig;

        // Phase 3 enemy prefabs
        [SerializeField] private GameObject  _mutantZombiePrefab;
        [SerializeField] private GameObject  _zombieDogPrefab;
        [SerializeField] private GameObject  _miniBossPrefab;

        private int   _enemiesAlive    = 0;
        private float _nextSpawnTime   = 0f;
        private bool  _spawningEnabled = false;

        // ── Objective Tracking ───────────────────────────────
        private ObjectiveData _currentObjective;
        private float         _survivalTimer   = 0f;  // for Survival objective type
        private bool          _objectiveActive = false;

        // ── Lifecycle ────────────────────────────────────────
        protected override void OnInitialize()
        {
            SceneManager.sceneLoaded   += OnSceneLoaded;
            GameEvents.OnEnemyDied     += HandleEnemyDied;
            // Phase 3
            GameEvents.OnEnemyKilled   += HandleEnemyKilledStats;
            GameEvents.OnPlayerDied    += HandlePlayerDiedStats;
            GameEvents.OnBossDefeated  += HandleBossDefeated;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded   -= OnSceneLoaded;
            GameEvents.OnEnemyDied     -= HandleEnemyDied;
            // Phase 3
            GameEvents.OnEnemyKilled   -= HandleEnemyKilledStats;
            GameEvents.OnPlayerDied    -= HandlePlayerDiedStats;
            GameEvents.OnBossDefeated  -= HandleBossDefeated;
        }

        private void Update()
        {
            if (!GameManager.Instance.IsPlaying) return;

            HandleSpawning();
            HandleSurvivalObjective();
        }

        // ── Public API ───────────────────────────────────────

        public void LoadLevel(LevelID id)
        {
            if (_isLoading) return;
            StartCoroutine(LoadLevelRoutine(id));
        }

        public void LoadMainMenu()
        {
            if (_isLoading) return;
            StartCoroutine(LoadSceneRoutine("MainMenu"));
        }

        public void LoadNextLevel()
        {
            int next = (int)_currentLevelID + 1;
            if (next > (int)LevelID.Level25_FinalExtraction)
            {
                // All levels complete — go to main menu
                LoadMainMenu();
                return;
            }

            LevelID nextLevel = (LevelID)next;
            SaveManager.Instance.UnlockLevel(nextLevel);
            LoadLevel(nextLevel);
        }

        // ── Scene Loading ─────────────────────────────────────

        private IEnumerator LoadLevelRoutine(LevelID id)
        {
            _isLoading = true;
            _spawningEnabled = false;
            _objectiveActive = false;

            GameEvents.PublishLevelLoading(id);

            var config = GameManager.Instance.GetLevelConfig(id);
            yield return StartCoroutine(LoadSceneRoutine(config.SceneName));

            _currentLevelID = id;
        }

        private IEnumerator LoadSceneRoutine(string sceneName)
        {
            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            op.allowSceneActivation = false;

            while (op.progress < 0.9f)
                yield return null;

            op.allowSceneActivation = true;
            yield return null; // wait one frame for scene to activate

            _isLoading = false;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Parse level ID from scene name
            _currentLevelID = SceneNameToLevelID(scene.name);

            if (_currentLevelID == LevelID.MainMenu) return;

            // Find spawn points in scene (tagged "SpawnPoint")
            RefreshSpawnPoints();

            // Initialize objective
            InitObjective();

            // Begin play
            GameManager.Instance.SetPlaying();

            GameEvents.PublishLevelLoaded(_currentLevelID);

            // Short delay before first spawn
            _nextSpawnTime   = Time.time + 2f;
            _spawningEnabled = true;
            _objectiveActive = true;
            _enemiesAlive    = 0;

            GameEvents.PublishActiveEnemyCountChanged(0);
        }

        // ── Spawning ──────────────────────────────────────────

        private void HandleSpawning()
        {
            if (!_spawningEnabled) return;
            if (_walkerZombiePrefab == null) return;
            if (_spawnPoints == null || _spawnPoints.Length == 0) return;

            var config = GameManager.Instance.ActiveLevelConfig;
            if (config == null) return;
            if (_enemiesAlive >= config.MaxEnemies) return;
            if (Time.time < _nextSpawnTime) return;

            SpawnEnemy();
            _nextSpawnTime = Time.time + config.SpawnInterval;
        }

        private void SpawnEnemy()
        {
            if (_spawnPoints.Length == 0) return;

            Transform spawnPoint = _spawnPoints[Random.Range(0, _spawnPoints.Length)];
            GameObject prefab    = SelectEnemyPrefab();
            if (prefab == null) prefab = _walkerZombiePrefab;
            if (prefab == null) return;

            Instantiate(prefab, spawnPoint.position, spawnPoint.rotation);
            _enemiesAlive++;
            GameEvents.PublishActiveEnemyCountChanged(_enemiesAlive);
        }

        private GameObject SelectEnemyPrefab()
        {
            if (_spawnConfig == null) return _walkerZombiePrefab;

            float roll = Random.value;
            float cumulative = 0f;

            cumulative += _spawnConfig.WalkerWeight;
            if (roll < cumulative) return _walkerZombiePrefab ?? _walkerZombiePrefab;

            cumulative += _spawnConfig.RunnerWeight;
            if (roll < cumulative && _runnerZombiePrefab  != null) return _runnerZombiePrefab;

            cumulative += _spawnConfig.PoisonWeight;
            if (roll < cumulative && _poisonZombiePrefab  != null) return _poisonZombiePrefab;

            cumulative += _spawnConfig.ArmoredWeight;
            if (roll < cumulative && _armoredZombiePrefab != null) return _armoredZombiePrefab;

            // Phase 3 weights pulled from EnemySpawnWeights embedded in WaveConfig or spawnConfig
            if (_mutantZombiePrefab != null) return _mutantZombiePrefab;
            if (_zombieDogPrefab    != null) return _zombieDogPrefab;

            return _walkerZombiePrefab;
        }

        // ── Phase 3 Stat Tracking Handlers ──────────────────

        private void HandleEnemyKilledStats(int xp, int coins)
        {
            SaveManager.Instance?.RecordKill();
            SaveManager.Instance?.AddCoinsEarned(coins);
        }

        private void HandlePlayerDiedStats()
        {
            SaveManager.Instance?.RecordDeath();
        }

        private void HandleBossDefeated()
        {
            // Level 25 boss defeat — trigger mission complete after cinematic
            // (FinalBoss.OnDeathEffects handles the cinematic; MissionComplete fires after)
        }

        private void HandleEnemyDied(GameObject enemy)
        {
            _enemiesAlive = Mathf.Max(0, _enemiesAlive - 1);
            GameEvents.PublishActiveEnemyCountChanged(_enemiesAlive);

            // Progress kill-count objective
            if (_currentObjective != null && _currentObjective.Type == ObjectiveType.KillCount)
            {
                _currentObjective.Current++;
                GameEvents.PublishObjectiveUpdated(_currentObjective);

                if (_currentObjective.IsComplete)
                    CompleteObjective();
            }
        }

        // ── Objective ─────────────────────────────────────────

        private void InitObjective()
        {
            var config = GameManager.Instance.ActiveLevelConfig;
            if (config == null) return;

            _currentObjective = new ObjectiveData
            {
                Type    = config.ObjectiveType,
                Target  = config.ObjectiveTarget,
                Current = 0
            };

            _currentObjective.Description = config.ObjectiveType switch
            {
                ObjectiveType.KillCount => $"Kill {config.ObjectiveTarget} Zombies",
                ObjectiveType.Survival  => $"Survive for {config.ObjectiveTarget} minutes",
                ObjectiveType.Reach     => $"Reach {config.ObjectiveTarget} extraction points",
                ObjectiveType.Escort    => $"Escort {config.ObjectiveTarget} survivor(s) to safety",
                ObjectiveType.Defend    => $"Survive {config.ObjectiveTarget} waves",
                ObjectiveType.BossKill  => "Defeat the Final Boss",
                ObjectiveType.Timed     => $"Survive for {config.ObjectiveTarget} seconds",
                _                       => "Complete the objective"
            };

            _survivalTimer   = 0f;
            GameEvents.PublishObjectiveUpdated(_currentObjective);
        }

        private void HandleSurvivalObjective()
        {
            if (!_objectiveActive) return;
            if (_currentObjective == null) return;
            if (_currentObjective.Type != ObjectiveType.Survival) return;

            _survivalTimer += Time.deltaTime;
            float targetSeconds = _currentObjective.Target * 60f;

            _currentObjective.Current = Mathf.FloorToInt(_survivalTimer);
            _currentObjective.Target  = Mathf.FloorToInt(targetSeconds);
            GameEvents.PublishObjectiveUpdated(_currentObjective);

            if (_survivalTimer >= targetSeconds)
                CompleteObjective();
        }

        private void CompleteObjective()
        {
            if (!_objectiveActive) return;
            _objectiveActive = false;
            _spawningEnabled = false;

            GameEvents.PublishMissionComplete();
        }

        // ── Utilities ─────────────────────────────────────────

        private void RefreshSpawnPoints()
        {
            var tagged = GameObject.FindGameObjectsWithTag("SpawnPoint");
            _spawnPoints = new Transform[tagged.Length];
            for (int i = 0; i < tagged.Length; i++)
                _spawnPoints[i] = tagged[i].transform;
        }

        private LevelID SceneNameToLevelID(string sceneName) => sceneName switch
        {
            // Phase 1
            "Level01_Street"       => LevelID.Level01_Street,
            "Level02_Parking"      => LevelID.Level02_Parking,
            "Level03_Market"       => LevelID.Level03_Market,
            "Level04_Warehouse"    => LevelID.Level04_Warehouse,
            "Level05_Police"       => LevelID.Level05_Police,
            // Phase 2
            "Level06_Hospital"     => LevelID.Level06_Hospital,
            "Level07_School"       => LevelID.Level07_School,
            "Level08_Subway"       => LevelID.Level08_Subway,
            "Level09_Factory"      => LevelID.Level09_Factory,
            "Level10_CityHall"     => LevelID.Level10_CityHall,
            "Level11_Industrial"   => LevelID.Level11_Industrial,
            "Level12_WarehouseDist"=> LevelID.Level12_WarehouseDist,
            "Level13_PowerPlant"   => LevelID.Level13_PowerPlant,
            "Level14_Special"         => LevelID.Level14_Special,
            // Phase 3
            "Level15_SaveDoctor"      => LevelID.Level15_SaveDoctor,
            "Level16_EscortChild"     => LevelID.Level16_EscortChild,
            "Level17_RescueFamily"    => LevelID.Level17_RescueFamily,
            "Level18_Mechanic"        => LevelID.Level18_Mechanic,
            "Level19_SafeHouse"       => LevelID.Level19_SafeHouse,
            "Level20_RadioTower"      => LevelID.Level20_RadioTower,
            "Level21_Bridge"          => LevelID.Level21_Bridge,
            "Level22_EvacBus"         => LevelID.Level22_EvacBus,
            "Level23_MutantFacility"  => LevelID.Level23_MutantFacility,
            "Level24_MilitaryComplex" => LevelID.Level24_MilitaryComplex,
            "Level25_FinalExtraction" => LevelID.Level25_FinalExtraction,
            _                      => LevelID.MainMenu
        };
    }
}
