// ============================================================
// SurvivorTypes.cs — Concrete survivor NPC implementations
// All extend SurvivorBase. Each type has unique stat defaults
// and a special ability hook used by the mission system.
// ============================================================

using UnityEngine;
using ZombieApocalypse.Core;
using ZombieApocalypse.Player;

namespace ZombieApocalypse.Survivors
{
    // ── Child Survivor ────────────────────────────────────────
    // Fragile, slow, panics when player is far away.
    public class ChildSurvivor : SurvivorBase
    {
        [Header("Child Specific")]
        [SerializeField] private float _panicRange  = 6f;   // starts crying if player >6m away
        [SerializeField] private float _panicTimer  = 0f;
        private bool _isPanicking = false;

        protected override void OnSurvivorAwake()
        {
            if (_stats.SurvivorName == "Survivor")
            {
                _stats.SurvivorName = "Child";
                _stats.Type         = SurvivorType.Child;
                _stats.MaxHealth    = 40f;
                _stats.MoveSpeed    = 2.8f;
                _stats.DialogueLines = new[]
                {
                    "I'm scared... please don't leave me!",
                    "Are we safe yet?",
                    "Thank you for saving me!"
                };
            }
        }

        protected override void OnSurvivorUpdate()
        {
            if (AIState != SurvivorAIState.Following) return;

            // Panic mechanic — cry sound if player too far
            var player = GameObject.FindWithTag("Player");
            if (player == null) return;

            float dist = Vector3.Distance(transform.position, player.transform.position);
            bool  far  = dist > _panicRange;

            if (far && !_isPanicking)
            {
                _isPanicking = true;
                PlayDialogue(0);
            }
            else if (!far && _isPanicking)
            {
                _isPanicking = false;
            }
        }
    }

    // ── Civilian Survivor ────────────────────────────────────
    // Standard escort target. No special mechanics.
    public class CivilianSurvivor : SurvivorBase
    {
        protected override void OnSurvivorAwake()
        {
            if (_stats.SurvivorName == "Survivor")
            {
                _stats.SurvivorName = "Civilian";
                _stats.Type         = SurvivorType.Civilian;
                _stats.MaxHealth    = 60f;
                _stats.MoveSpeed    = 3.5f;
                _stats.DialogueLines = new[]
                {
                    "I'll follow your lead!",
                    "Watch out — more of them!",
                    "I can't believe we made it..."
                };
            }
        }
    }

    // ── Doctor Survivor ──────────────────────────────────────
    // Periodically heals the player when nearby.
    public class DoctorSurvivor : SurvivorBase
    {
        [Header("Doctor Specific")]
        [SerializeField] private float _healAmount    = 10f;
        [SerializeField] private float _healInterval  = 8f;
        [SerializeField] private float _healRange     = 4f;

        private float _healTimer = 0f;

        protected override void OnSurvivorAwake()
        {
            if (_stats.SurvivorName == "Survivor")
            {
                _stats.SurvivorName = "Doctor";
                _stats.Type         = SurvivorType.Doctor;
                _stats.MaxHealth    = 70f;
                _stats.MoveSpeed    = 3.2f;
                _stats.DialogueLines = new[]
                {
                    "I'll patch you up when I can!",
                    "Hold still — this'll help.",
                    "My medical supplies won't last forever."
                };
            }
        }

        protected override void OnSurvivorUpdate()
        {
            if (AIState != SurvivorAIState.Following) return;

            _healTimer -= Time.deltaTime;
            if (_healTimer > 0f) return;

            var player = GameObject.FindWithTag("Player");
            if (player == null) return;

            float dist = Vector3.Distance(transform.position, player.transform.position);
            if (dist > _healRange) return;

            var health = player.GetComponent<PlayerHealth>();
            if (health != null && health.IsAlive && health.CurrentHealth < health.MaxHealth)
            {
                health.Heal(_healAmount);
                PlayDialogue(1);
                _healTimer = _healInterval;
            }
        }
    }

    // ── Mechanic Survivor ─────────────────────────────────────
    // Must reach a repair point and stay there for a duration.
    // Used in Level18 — Protect the Mechanic.
    public class MechanicSurvivor : SurvivorBase
    {
        [Header("Mechanic Specific")]
        [SerializeField] private Transform _repairTarget;
        [SerializeField] private float     _repairDuration = 60f;  // seconds to complete repair
        [SerializeField] private float     _repairRange    = 2f;

        private float _repairProgress  = 0f;
        private bool  _isRepairing     = false;
        private bool  _repairComplete  = false;

        public float RepairProgress => _repairDuration > 0f ? _repairProgress / _repairDuration : 0f;
        public bool  RepairComplete  => _repairComplete;

        protected override void OnSurvivorAwake()
        {
            if (_stats.SurvivorName == "Survivor")
            {
                _stats.SurvivorName = "Mechanic";
                _stats.Type         = SurvivorType.Mechanic;
                _stats.MaxHealth    = 80f;
                _stats.MoveSpeed    = 3.0f;
                _stats.DialogueLines = new[]
                {
                    "Cover me — I need to fix this!",
                    "Almost done... keep them back!",
                    "Vehicle is ready — let's go!"
                };
            }
        }

        protected override void OnSurvivorUpdate()
        {
            if (_repairComplete) return;
            if (_repairTarget == null) return;

            float dist = Vector3.Distance(transform.position, _repairTarget.position);

            if (dist > _repairRange)
            {
                // Move to repair target
                if (AIState != SurvivorAIState.MovingToZone)
                    SetSafeZone(_repairTarget);
                _isRepairing = false;
            }
            else
            {
                // At repair point — start repairing
                if (!_isRepairing)
                {
                    _isRepairing = true;
                    StartWaiting(); // stand still while repairing
                    PlayDialogue(0);
                }

                _repairProgress += Time.deltaTime;
                GameEvents.PublishObjectiveUpdated(new ObjectiveData
                {
                    Description = "Protect the Mechanic",
                    Type        = ObjectiveType.Escort,
                    Current     = Mathf.FloorToInt(_repairProgress),
                    Target      = Mathf.FloorToInt(_repairDuration)
                });

                if (_repairProgress >= _repairDuration)
                    CompleteRepair();
            }
        }

        private void CompleteRepair()
        {
            _repairComplete = true;
            _isRepairing    = false;
            PlayDialogue(2);
            GameEvents.PublishSurvivorRescued(SurvivorID);
            GameEvents.PublishMissionComplete();
        }

        public void SetRepairTarget(Transform target) => _repairTarget = target;
    }
}
