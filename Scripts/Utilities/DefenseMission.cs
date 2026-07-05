// ============================================================
// DefenseMission.cs — Wave defense mission controller (Levels 19–22)
// Manages: defense objective health, wave spawning, repair system,
//          win condition (survive all waves), fail condition (objective destroyed).
// ============================================================

using System.Collections;
using UnityEngine;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;

namespace ZombieApocalypse.Utilities
{
    public class DefenseMission : MonoBehaviour
    {
        [Header("Defense Objective")]
        [SerializeField] private DefenseObjectiveHealth _objectiveHealth;

        [Header("Waves")]
        [SerializeField] private WaveConfig[]   _waves;
        [SerializeField] private Transform[]    _spawnPoints;
        [SerializeField] private GameObject     _walkerPrefab;
        [SerializeField] private GameObject     _runnerPrefab;
        [SerializeField] private GameObject     _poisonPrefab;
        [SerializeField] private GameObject     _armoredPrefab;
        [SerializeField] private GameObject     _mutantPrefab;

        [Header("Between Waves")]
        [SerializeField] private float _timeBetweenWaves = 8f;

        // State
        private int  _currentWave     = 0;
        private int  _totalWaves;
        private bool _missionActive   = false;
        private bool _missionEnded    = false;
        private int  _enemiesAliveThisWave = 0;

        // ── Lifecycle ─────────────────────────────────────────

        private void Start()
        {
            _totalWaves = _waves?.Length ?? 0;

            GameEvents.OnDefenseObjectiveDestroyed += HandleObjectiveDestroyed;
            GameEvents.OnEnemyDied                 += HandleEnemyDied;

            StartCoroutine(MissionRoutine());
        }

        private void OnDestroy()
        {
            GameEvents.OnDefenseObjectiveDestroyed -= HandleObjectiveDestroyed;
            GameEvents.OnEnemyDied                 -= HandleEnemyDied;
        }

        // ── Mission Flow ──────────────────────────────────────

        private IEnumerator MissionRoutine()
        {
            yield return new WaitForSeconds(2f);
            _missionActive = true;

            for (int w = 0; w < _totalWaves; w++)
            {
                if (_missionEnded) yield break;

                _currentWave = w;
                GameEvents.PublishWaveChanged(_currentWave + 1, _totalWaves);
                GameEvents.PublishAudioEvent(AudioEventType.DefenseAlertWave, Vector3.zero);

                // Brief delay before wave starts
                yield return new WaitForSeconds(_waves[w].DelayBeforeWave);
                if (_missionEnded) yield break;

                yield return StartCoroutine(SpawnWave(_waves[w]));

                // Wait for all wave enemies to die
                while (_enemiesAliveThisWave > 0 && !_missionEnded)
                    yield return new WaitForSeconds(0.5f);

                if (_missionEnded) yield break;

                // Break between waves (repair window)
                if (w < _totalWaves - 1)
                {
                    yield return new WaitForSeconds(_timeBetweenWaves);
                }
            }

            if (!_missionEnded) CompleteMission();
        }

        private IEnumerator SpawnWave(WaveConfig wave)
        {
            _enemiesAliveThisWave = 0;

            for (int i = 0; i < wave.EnemyCount; i++)
            {
                if (_missionEnded) yield break;
                if (_spawnPoints == null || _spawnPoints.Length == 0) yield break;

                var point  = _spawnPoints[Random.Range(0, _spawnPoints.Length)];
                var prefab = SelectPrefabFromWeights(wave.Weights);

                if (prefab != null)
                {
                    Instantiate(prefab, point.position, point.rotation);
                    _enemiesAliveThisWave++;
                }

                yield return new WaitForSeconds(wave.SpawnInterval);
            }
        }

        private void HandleEnemyDied(GameObject enemy)
        {
            if (_enemiesAliveThisWave > 0) _enemiesAliveThisWave--;
        }

        private void HandleObjectiveDestroyed()
        {
            FailMission();
        }

        private void CompleteMission()
        {
            if (_missionEnded) return;
            _missionEnded = true;
            GameEvents.PublishAllWavesComplete();
            SaveManager.Instance?.RecordDefenseCompleted();
            SaveManager.Instance?.SaveGame();
            GameEvents.PublishMissionComplete();
        }

        private void FailMission()
        {
            if (_missionEnded) return;
            _missionEnded = true;
            GameEvents.PublishMissionFailed();
        }

        private GameObject SelectPrefabFromWeights(EnemySpawnWeights w)
        {
            float roll = Random.value;
            float cumul = 0f;

            cumul += w.Walker;  if (roll < cumul) return _walkerPrefab;
            cumul += w.Runner;  if (roll < cumul && _runnerPrefab  != null) return _runnerPrefab;
            cumul += w.Poison;  if (roll < cumul && _poisonPrefab  != null) return _poisonPrefab;
            cumul += w.Armored; if (roll < cumul && _armoredPrefab != null) return _armoredPrefab;
            cumul += w.Mutant;  if (roll < cumul && _mutantPrefab  != null) return _mutantPrefab;

            return _walkerPrefab;
        }
    }

    // ── Defense Objective Health ──────────────────────────────
    // Attach to the safe house/tower/bus/bridge GameObject.
    public class DefenseObjectiveHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] private DefenseObjectiveData _data = new DefenseObjectiveData();
        [SerializeField] private Renderer _renderer;

        public float CurrentHealth => _data.CurrentHealth;
        public float MaxHealth     => _data.MaxHealth;
        public bool  IsAlive       => !_data.IsDestroyed;

        private bool _repairing = false;

        private void Start()
        {
            _data.CurrentHealth = _data.MaxHealth;
            GameEvents.PublishDefenseObjectiveHealthChanged(_data.CurrentHealth, _data.MaxHealth);
        }

        // ── IDamageable ──────────────────────────────────────

        public void TakeDamage(float amount, DamageInfo info)
        {
            if (!IsAlive) return;
            _data.CurrentHealth -= amount;
            _data.CurrentHealth  = Mathf.Max(0f, _data.CurrentHealth);

            GameEvents.PublishDefenseObjectiveHealthChanged(_data.CurrentHealth, _data.MaxHealth);
            GameEvents.PublishAudioEvent(AudioEventType.DefenseObjectiveDamaged, transform.position);

            if (_data.CurrentHealth <= 0f) Die();
        }

        public void Heal(float amount)
        {
            if (!IsAlive) return;
            _data.CurrentHealth = Mathf.Min(_data.CurrentHealth + amount, _data.MaxHealth);
            GameEvents.PublishDefenseObjectiveHealthChanged(_data.CurrentHealth, _data.MaxHealth);
        }

        public void Die()
        {
            GameEvents.PublishDefenseObjectiveDestroyed();
            GameEvents.PublishAudioEvent(AudioEventType.DefenseObjectiveDestroyed, transform.position);
            if (_renderer != null) _renderer.enabled = false;
        }

        // ── Repair System ────────────────────────────────────
        public void StartRepair()  => _repairing = true;
        public void StopRepair()   => _repairing = false;

        private void Update()
        {
            if (!_repairing || !IsAlive) return;
            Heal(_data.RepairRate * Time.deltaTime);
        }
    }

    // ── Repair Trigger ────────────────────────────────────────
    // Player holds E near this trigger to repair the objective.
    public class RepairTrigger : MonoBehaviour
    {
        [SerializeField] private DefenseObjectiveHealth _objective;
        [SerializeField] private KeyCode               _repairKey   = KeyCode.E;
        [SerializeField] private float                 _repairRange = 3f;

        private Transform _player;
        private bool      _playerInRange = false;

        private void Start() => _player = GameObject.FindWithTag("Player")?.transform;

        private void Update()
        {
            if (_player == null) return;
            _playerInRange = Vector3.Distance(transform.position, _player.position) <= _repairRange;

            if (_playerInRange && Input.GetKeyDown(_repairKey))
                _objective?.StartRepair();
            else if (Input.GetKeyUp(_repairKey))
                _objective?.StopRepair();
        }
    }
}
