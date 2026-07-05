// ============================================================
// Level14MissionController.cs — Special Mission (Level 14)
// Replaces the standard kill-count objective with:
//   1. Reach 4 waypoints (extraction checkpoints)
//   2. Survive environmental hazards (periodic area damage)
//   3. Escape before timer expires
// Integrates with LevelManager objective system via GameEvents.
// ============================================================

using System.Collections;
using UnityEngine;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;

namespace ZombieApocalypse.Utilities
{
    public class Level14MissionController : MonoBehaviour
    {
        [Header("Mission Config")]
        [SerializeField] private SpecialMissionConfig _config = new SpecialMissionConfig();

        [Header("Waypoints (assign in scene order)")]
        [SerializeField] private Transform[] _waypoints;

        [Header("Hazard Zone Triggers (assign trigger colliders)")]
        [SerializeField] private HazardZone[] _hazardZones;

        [Header("Extraction VFX")]
        [SerializeField] private GameObject _waypointActivePrefab;
        [SerializeField] private GameObject _waypointClearedPrefab;

        private int   _currentWaypoint = 0;
        private float _timeRemaining;
        private bool  _missionActive   = false;
        private bool  _missionEnded    = false;

        // ── Lifecycle ─────────────────────────────────────────

        private void Start()
        {
            _timeRemaining = _config.EscapeTimerSeconds;
            ActivateWaypoint(0);
            StartCoroutine(MissionRoutine());
        }

        private void Update()
        {
            if (!_missionActive || _missionEnded) return;
            if (!GameManager.Instance.IsPlaying) return;

            _timeRemaining -= Time.deltaTime;
            GameEvents.PublishEscapeTimerUpdated(_timeRemaining);

            if (_timeRemaining <= 0f)
                FailMission();
        }

        // ── Waypoint Handling ─────────────────────────────────

        /// <summary>Called by WaypointTrigger child components when player enters.</summary>
        public void OnWaypointReached(int index)
        {
            if (index != _currentWaypoint) return;
            if (_missionEnded) return;

            // Clear current waypoint
            ShowClearedEffect(_waypoints[index].position);
            GameEvents.PublishWaypointReached(index);

            // Update objective
            var objData = new ObjectiveData
            {
                Description = $"Reach Extraction Point {_currentWaypoint + 1}/{_config.WaypointCount}",
                Type        = ObjectiveType.Reach,
                Current     = _currentWaypoint + 1,
                Target      = _config.WaypointCount
            };
            GameEvents.PublishObjectiveUpdated(objData);

            _currentWaypoint++;

            if (_currentWaypoint >= _config.WaypointCount)
                CompleteMission();
            else
                ActivateWaypoint(_currentWaypoint);
        }

        // ── Mission Flow ──────────────────────────────────────

        private IEnumerator MissionRoutine()
        {
            // Brief delay to let scene finish loading
            yield return new WaitForSeconds(1f);
            _missionActive = true;

            // Push initial objective
            GameEvents.PublishObjectiveUpdated(new ObjectiveData
            {
                Description = $"Reach Extraction Point 1/{_config.WaypointCount}",
                Type        = ObjectiveType.Reach,
                Current     = 0,
                Target      = _config.WaypointCount
            });
        }

        private void CompleteMission()
        {
            if (_missionEnded) return;
            _missionEnded  = true;
            _missionActive = false;

            GameEvents.PublishEscapeComplete();
            GameEvents.PublishMissionComplete();
        }

        private void FailMission()
        {
            if (_missionEnded) return;
            _missionEnded  = true;
            _missionActive = false;

            GameEvents.PublishEscapeFailed();
            GameEvents.PublishMissionFailed();
        }

        // ── Helpers ──────────────────────────────────────────

        private void ActivateWaypoint(int index)
        {
            if (index >= _waypoints.Length) return;
            if (_waypointActivePrefab != null)
            {
                var marker = Instantiate(
                    _waypointActivePrefab,
                    _waypoints[index].position,
                    Quaternion.identity);
                Destroy(marker, _config.EscapeTimerSeconds); // cleanup if not reached
            }
        }

        private void ShowClearedEffect(Vector3 pos)
        {
            if (_waypointClearedPrefab == null) return;
            var vfx = Instantiate(_waypointClearedPrefab, pos, Quaternion.identity);
            Destroy(vfx, 2f);
        }
    }

    // ── Hazard Zone (sibling component) ──────────────────────

    /// <summary>
    /// Periodic-damage trigger zone placed in Level14 scene.
    /// Deals damage to player on enter and at fixed intervals.
    /// </summary>
    public class HazardZone : MonoBehaviour
    {
        [SerializeField] private float _damagePerTick   = 15f;
        [SerializeField] private float _tickInterval    = 3f;
        [SerializeField] private bool  _continuousDamage = true;  // damage while inside

        private PlayerHealth _playerInZone;
        private float        _tickTimer;

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            _playerInZone = other.GetComponentInParent<PlayerHealth>();
            _tickTimer    = 0f;
            if (_playerInZone != null) DealDamage();
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player"))
                _playerInZone = null;
        }

        private void Update()
        {
            if (!_continuousDamage || _playerInZone == null) return;
            _tickTimer -= Time.deltaTime;
            if (_tickTimer <= 0f)
            {
                DealDamage();
                _tickTimer = _tickInterval;
            }
        }

        private void DealDamage()
        {
            if (_playerInZone == null || !_playerInZone.IsAlive) return;
            var info = new DamageInfo(
                _damagePerTick, DamageType.Environmental,
                _playerInZone.transform.position, Vector3.up, gameObject);
            _playerInZone.TakeDamage(_damagePerTick, info);
        }
    }

    // ── Waypoint Trigger (child of waypoint GameObject) ──────

    /// <summary>
    /// Placed on each waypoint as a trigger collider.
    /// Notifies Level14MissionController on player entry.
    /// </summary>
    public class WaypointTrigger : MonoBehaviour
    {
        [SerializeField] private int _waypointIndex;

        private Level14MissionController _controller;

        private void Start()
        {
            _controller = FindObjectOfType<Level14MissionController>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            _controller?.OnWaypointReached(_waypointIndex);
            GetComponent<Collider>().enabled = false; // one-shot trigger
        }
    }
}
