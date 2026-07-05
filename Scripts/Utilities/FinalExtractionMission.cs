// ============================================================
// FinalExtractionMission.cs — Level 25 Final Extraction controller
// Stages:
//   1. Reach military extraction point
//   2. Rescue remaining survivors
//   3. Defend extraction zone from final wave
//   4. Fight Final Boss
//   5. Survive final wave
//   6. Board helicopter → ending triggers
// ============================================================

using System.Collections;
using UnityEngine;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;
using ZombieApocalypse.Survivors;
using ZombieApocalypse.Enemies;

namespace ZombieApocalypse.Utilities
{
    public enum FinalMissionStage
    {
        ReachExtraction,
        RescueSurvivors,
        DefendZone,
        BossFight,
        FinalWave,
        BoardHelicopter,
        Complete
    }

    public class FinalExtractionMission : MonoBehaviour
    {
        [Header("Stage Objects")]
        [SerializeField] private Transform       _extractionPoint;
        [SerializeField] private SurvivorBase[]  _finalSurvivors;
        [SerializeField] private GameObject      _finalBossPrefab;
        [SerializeField] private Transform       _bossSpawnPoint;
        [SerializeField] private GameObject      _helicopterPrefab;
        [SerializeField] private Transform       _helicopterLandingPoint;
        [SerializeField] private Transform       _helicopterDepartureTarget;

        [Header("Final Wave")]
        [SerializeField] private GameObject[]    _finalWaveEnemyPrefabs;
        [SerializeField] private Transform[]     _finalWaveSpawnPoints;
        [SerializeField] private int             _finalWaveEnemyCount = 20;
        [SerializeField] private float           _finalWaveSpawnInterval = 1.5f;

        [Header("Timings")]
        [SerializeField] private float _stageBriefingDelay = 3f;
        [SerializeField] private float _helicopterBoardTime = 5f;

        // State
        private FinalMissionStage _stage       = FinalMissionStage.ReachExtraction;
        private int               _survivorsLeft;
        private bool              _bossSpawned = false;
        private bool              _bossDefeated = false;
        private int               _finalWaveAlive = 0;

        // ── Lifecycle ─────────────────────────────────────────

        private void Start()
        {
            _survivorsLeft = _finalSurvivors?.Length ?? 0;

            GameEvents.OnSurvivorRescued  += HandleSurvivorRescued;
            GameEvents.OnBossDefeated     += HandleBossDefeated;
            GameEvents.OnEnemyDied        += HandleEnemyDied;

            StartCoroutine(MissionRoutine());
        }

        private void OnDestroy()
        {
            GameEvents.OnSurvivorRescued  -= HandleSurvivorRescued;
            GameEvents.OnBossDefeated     -= HandleBossDefeated;
            GameEvents.OnEnemyDied        -= HandleEnemyDied;
        }

        // ── Main Mission Routine ──────────────────────────────

        private IEnumerator MissionRoutine()
        {
            yield return new WaitForSeconds(2f);

            // ── Stage 1: Reach Extraction ─────────────────────
            SetStage(FinalMissionStage.ReachExtraction);
            PublishObjective("Reach the Military Extraction Point", 0, 1, ObjectiveType.Reach);

            yield return WaitForPlayerToReach(_extractionPoint, 6f);

            // ── Stage 2: Rescue Survivors ─────────────────────
            SetStage(FinalMissionStage.RescueSurvivors);
            PublishObjective($"Rescue Survivors (0/{_survivorsLeft})", 0, _survivorsLeft, ObjectiveType.Escort);

            if (_finalSurvivors != null)
                foreach (var s in _finalSurvivors)
                    s?.StartFollowing();

            yield return new WaitUntil(() => _survivorsLeft <= 0);
            yield return new WaitForSeconds(_stageBriefingDelay);

            // ── Stage 3: Defend Zone ──────────────────────────
            SetStage(FinalMissionStage.DefendZone);
            GameEvents.PublishAudioEvent(AudioEventType.DefenseAlertWave, transform.position);
            PublishObjective("Defend the Extraction Zone!", 0, 1, ObjectiveType.Defend);

            yield return StartCoroutine(RunDefendStage());
            yield return new WaitForSeconds(_stageBriefingDelay);

            // ── Stage 4: Boss Fight ───────────────────────────
            SetStage(FinalMissionStage.BossFight);
            PublishObjective("Defeat the Final Boss!", 0, 1, ObjectiveType.BossKill);
            yield return StartCoroutine(SpawnFinalBoss());

            yield return new WaitUntil(() => _bossDefeated);
            yield return new WaitForSeconds(_stageBriefingDelay);

            // ── Stage 5: Final Wave ───────────────────────────
            SetStage(FinalMissionStage.FinalWave);
            PublishObjective("Survive the Final Wave!", 0, 1, ObjectiveType.Defend);
            yield return StartCoroutine(RunFinalWave());

            // ── Stage 6: Board Helicopter ─────────────────────
            SetStage(FinalMissionStage.BoardHelicopter);
            PublishObjective("Board the Helicopter!", 0, 1, ObjectiveType.Reach);
            yield return StartCoroutine(HelicopterSequence());

            // ── Complete ──────────────────────────────────────
            SetStage(FinalMissionStage.Complete);
            SaveManager.Instance?.SaveGame();
            GameEvents.PublishMissionComplete();
        }

        // ── Stage Routines ────────────────────────────────────

        private IEnumerator RunDefendStage()
        {
            // Spawn 15 enemies and wait for them all to die
            _finalWaveAlive = 0;
            for (int i = 0; i < 15; i++)
            {
                SpawnFinalWaveEnemy();
                yield return new WaitForSeconds(2f);
            }
            yield return new WaitUntil(() => _finalWaveAlive <= 0);
        }

        private IEnumerator SpawnFinalBoss()
        {
            if (_finalBossPrefab == null || _bossSpawnPoint == null) yield break;

            GameEvents.PublishAudioEvent(AudioEventType.BossIntro, _bossSpawnPoint.position);
            yield return new WaitForSeconds(1f);

            Instantiate(_finalBossPrefab, _bossSpawnPoint.position, _bossSpawnPoint.rotation);
            _bossSpawned = true;
        }

        private IEnumerator RunFinalWave()
        {
            _finalWaveAlive = 0;
            for (int i = 0; i < _finalWaveEnemyCount; i++)
            {
                SpawnFinalWaveEnemy();
                yield return new WaitForSeconds(_finalWaveSpawnInterval);
            }
            yield return new WaitUntil(() => _finalWaveAlive <= 0);
        }

        private IEnumerator HelicopterSequence()
        {
            if (_helicopterPrefab == null) yield break;

            var heli = Instantiate(_helicopterPrefab,
                _helicopterLandingPoint != null ? _helicopterLandingPoint.position + Vector3.up * 30f : Vector3.up * 30f,
                Quaternion.identity);

            // Land helicopter
            float elapsed = 0f;
            Vector3 landTarget = _helicopterLandingPoint != null ? _helicopterLandingPoint.position : Vector3.zero;
            Vector3 startPos   = heli.transform.position;

            while (elapsed < _helicopterBoardTime)
            {
                elapsed += Time.deltaTime;
                heli.transform.position = Vector3.Lerp(startPos, landTarget, elapsed / _helicopterBoardTime);
                yield return null;
            }

            yield return new WaitForSeconds(2f); // boarding pause

            // Depart upward
            if (_helicopterDepartureTarget != null)
            {
                elapsed = 0f;
                startPos = heli.transform.position;
                while (elapsed < 4f)
                {
                    elapsed += Time.deltaTime;
                    heli.transform.position = Vector3.Lerp(startPos, _helicopterDepartureTarget.position, elapsed / 4f);
                    yield return null;
                }
            }
        }

        // ── Helpers ──────────────────────────────────────────

        private void SetStage(FinalMissionStage stage)
        {
            _stage = stage;
            Debug.Log($"[FinalExtraction] Stage: {stage}");
        }

        private void PublishObjective(string desc, int current, int target, ObjectiveType type)
        {
            GameEvents.PublishObjectiveUpdated(new ObjectiveData
            {
                Description = desc,
                Type        = type,
                Current     = current,
                Target      = target
            });
        }

        private IEnumerator WaitForPlayerToReach(Transform target, float radius)
        {
            var player = GameObject.FindWithTag("Player")?.transform;
            if (player == null) yield break;

            while (Vector3.Distance(player.position, target.position) > radius)
                yield return new WaitForSeconds(0.3f);
        }

        private void SpawnFinalWaveEnemy()
        {
            if (_finalWaveEnemyPrefabs == null || _finalWaveSpawnPoints == null) return;
            var prefab = _finalWaveEnemyPrefabs[Random.Range(0, _finalWaveEnemyPrefabs.Length)];
            var point  = _finalWaveSpawnPoints[Random.Range(0, _finalWaveSpawnPoints.Length)];
            if (prefab != null)
            {
                Instantiate(prefab, point.position, point.rotation);
                _finalWaveAlive++;
            }
        }

        // ── Event Handlers ────────────────────────────────────

        private void HandleSurvivorRescued(string id)
        {
            if (_stage != FinalMissionStage.RescueSurvivors) return;
            _survivorsLeft = Mathf.Max(0, _survivorsLeft - 1);
            int total = _finalSurvivors?.Length ?? 0;
            PublishObjective($"Rescue Survivors ({total - _survivorsLeft}/{total})",
                total - _survivorsLeft, total, ObjectiveType.Escort);
        }

        private void HandleBossDefeated()
        {
            _bossDefeated = true;
        }

        private void HandleEnemyDied(GameObject enemy)
        {
            if (_finalWaveAlive > 0) _finalWaveAlive--;
        }
    }
}
