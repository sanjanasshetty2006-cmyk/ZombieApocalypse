// ============================================================
// EscortMission.cs — Mission controller for survivor escort levels
// Manages: find survivor, reach survivor, escort to extraction,
//          ambush spawning, failure conditions, mission complete.
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;
using ZombieApocalypse.Survivors;

namespace ZombieApocalypse.Utilities
{
    public class EscortMission : MonoBehaviour
    {
        [Header("Mission Setup")]
        [SerializeField] private SurvivorBase[] _survivors;
        [SerializeField] private Transform      _extractionPoint;
        [SerializeField] private float          _missionTimeLimit  = 600f;  // 10 minutes, 0 = no limit
        [SerializeField] private MissionBriefingData _briefing;

        [Header("Ambush Waves")]
        [SerializeField] private AmbushWaveConfig[] _ambushWaves;

        // State
        private List<SurvivorBase> _activeSurvivors   = new List<SurvivorBase>();
        private int                _rescuedCount       = 0;
        private float              _timeRemaining;
        private bool               _missionActive      = false;
        private bool               _missionEnded       = false;
        private int                _totalSurvivors;

        // ── Lifecycle ─────────────────────────────────────────

        private void Start()
        {
            _timeRemaining   = _missionTimeLimit;
            _totalSurvivors  = _survivors?.Length ?? 0;

            // Subscribe to survivor events
            GameEvents.OnSurvivorDied    += HandleSurvivorDied;
            GameEvents.OnSurvivorRescued += HandleSurvivorRescued;

            StartCoroutine(MissionStartRoutine());
        }

        private void OnDestroy()
        {
            GameEvents.OnSurvivorDied    -= HandleSurvivorDied;
            GameEvents.OnSurvivorRescued -= HandleSurvivorRescued;
        }

        private void Update()
        {
            if (!_missionActive || _missionEnded) return;
            if (!GameManager.Instance.IsPlaying) return;

            // Count down timer if enabled
            if (_missionTimeLimit > 0f)
            {
                _timeRemaining -= Time.deltaTime;
                GameEvents.PublishEscapeTimerUpdated(_timeRemaining);
                if (_timeRemaining <= 0f) FailMission("Time expired!");
            }
        }

        // ── Mission Flow ──────────────────────────────────────

        private IEnumerator MissionStartRoutine()
        {
            yield return new WaitForSeconds(1.5f);

            // Register all survivors
            if (_survivors != null)
                foreach (var s in _survivors)
                    if (s != null) _activeSurvivors.Add(s);

            GameEvents.PublishActiveSurvivorCountChanged(_activeSurvivors.Count);
            PushObjectiveUpdate();
            _missionActive = true;

            // Start ambush waves
            if (_ambushWaves != null)
                foreach (var wave in _ambushWaves)
                    StartCoroutine(AmbushWaveRoutine(wave));
        }

        public void ActivateSurvivor(SurvivorBase survivor)
        {
            // Called when player reaches the survivor's location
            survivor.StartFollowing();
            survivor.PlayDialogue(0);
            GameEvents.PublishAudioEvent(AudioEventType.SurvivorFollowing, survivor.transform.position);
        }

        public void SendSurvivorToExtraction(SurvivorBase survivor)
        {
            if (_extractionPoint != null)
                survivor.SetSafeZone(_extractionPoint);
        }

        private void HandleSurvivorRescued(string id)
        {
            _rescuedCount++;
            GameEvents.PublishActiveSurvivorCountChanged(_activeSurvivors.Count - _rescuedCount);
            PushObjectiveUpdate();

            if (_rescuedCount >= _totalSurvivors)
                CompleteMission();
        }

        private void HandleSurvivorDied(string id)
        {
            FailMission($"Survivor lost!");
        }

        private void CompleteMission()
        {
            if (_missionEnded) return;
            _missionEnded  = true;
            _missionActive = false;
            SaveManager.Instance?.SaveGame();
            GameEvents.PublishMissionComplete();
        }

        private void FailMission(string reason)
        {
            if (_missionEnded) return;
            _missionEnded  = true;
            _missionActive = false;
            Debug.Log($"[EscortMission] Failed: {reason}");
            GameEvents.PublishMissionFailed();
        }

        private void PushObjectiveUpdate()
        {
            GameEvents.PublishObjectiveUpdated(new ObjectiveData
            {
                Description = $"Escort Survivors to Extraction ({_rescuedCount}/{_totalSurvivors})",
                Type        = ObjectiveType.Escort,
                Current     = _rescuedCount,
                Target      = _totalSurvivors
            });
        }

        // ── Ambush ────────────────────────────────────────────

        private IEnumerator AmbushWaveRoutine(AmbushWaveConfig wave)
        {
            yield return new WaitForSeconds(wave.TriggerAfterSeconds);
            if (_missionEnded) yield break;

            GameEvents.PublishAudioEvent(AudioEventType.DefenseAlertWave, Vector3.zero);

            for (int i = 0; i < wave.EnemyCount; i++)
            {
                if (_missionEnded) yield break;
                if (wave.SpawnPoints == null || wave.SpawnPoints.Length == 0) break;

                var point = wave.SpawnPoints[Random.Range(0, wave.SpawnPoints.Length)];
                if (wave.EnemyPrefab != null)
                    Instantiate(wave.EnemyPrefab, point.position, point.rotation);

                yield return new WaitForSeconds(wave.SpawnInterval);
            }
        }
    }

    // ── Ambush Wave Config ─────────────────────────────────────
    [System.Serializable]
    public class AmbushWaveConfig
    {
        public float       TriggerAfterSeconds = 30f;
        public int         EnemyCount          = 5;
        public float       SpawnInterval       = 2f;
        public Transform[] SpawnPoints;
        public GameObject  EnemyPrefab;
    }

    // ── Survivor Trigger ─────────────────────────────────────
    // Place on a trigger collider at survivor start location.
    // When player enters, activates the survivor.
    public class SurvivorActivationTrigger : MonoBehaviour
    {
        [SerializeField] private SurvivorBase   _survivor;
        [SerializeField] private EscortMission  _mission;
        private bool _triggered = false;

        private void OnTriggerEnter(Collider other)
        {
            if (_triggered || !other.CompareTag("Player")) return;
            _triggered = true;
            _mission?.ActivateSurvivor(_survivor);
            GetComponent<Collider>().enabled = false;
        }
    }

    // ── Extraction Zone Trigger ───────────────────────────────
    public class ExtractionZoneTrigger : MonoBehaviour
    {
        [SerializeField] private EscortMission _mission;

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            // Send all following survivors to this extraction zone
            var survivors = FindObjectsOfType<SurvivorBase>();
            foreach (var s in survivors)
                if (s.AIState == SurvivorAIState.Following)
                    _mission?.SendSurvivorToExtraction(s);
        }
    }
}
