// ============================================================
// SurvivorBase.cs — Abstract base for all survivor NPC types
// Handles: follow player, wait, move to safe zone, take damage,
//          die, dialogue hooks, and mission failure events.
// Subclasses: ChildSurvivor, CivilianSurvivor, DoctorSurvivor, MechanicSurvivor
// ============================================================

using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;

namespace ZombieApocalypse.Survivors
{
    public enum SurvivorAIState { Waiting, Following, MovingToZone, Hiding, Dead }

    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(Animator))]
    public abstract class SurvivorBase : MonoBehaviour, IDamageable
    {
        [Header("Survivor Stats")]
        [SerializeField] protected SurvivorStats _stats = new SurvivorStats();

        [Header("Follow Behaviour")]
        [SerializeField] private Transform _safeZone;           // set at runtime by EscortMission

        [Header("Visuals")]
        [SerializeField] private Renderer  _bodyRenderer;

        // ── IDamageable ───────────────────────────────────────
        public float CurrentHealth => _currentHealth;
        public float MaxHealth     => _stats.MaxHealth;
        public bool  IsAlive       => _aiState != SurvivorAIState.Dead;

        // ── State ─────────────────────────────────────────────
        protected NavMeshAgent      _agent;
        protected Animator          _animator;
        private   SurvivorAIState   _aiState = SurvivorAIState.Waiting;
        private   float             _currentHealth;
        private   Transform         _player;
        private   bool              _isDying = false;

        public string SurvivorID  { get; private set; }
        public SurvivorAIState AIState => _aiState;

        // ── Animator Hashes ───────────────────────────────────
        private static readonly int AnimSpeed  = Animator.StringToHash("Speed");
        private static readonly int AnimHurt   = Animator.StringToHash("Hurt");
        private static readonly int AnimDie    = Animator.StringToHash("Die");
        private static readonly int AnimIdle   = Animator.StringToHash("Idle");

        // ── Lifecycle ─────────────────────────────────────────

        protected virtual void Awake()
        {
            _agent          = GetComponent<NavMeshAgent>();
            _animator       = GetComponent<Animator>();
            _currentHealth  = _stats.MaxHealth;
            _agent.speed    = _stats.MoveSpeed;
            SurvivorID      = System.Guid.NewGuid().ToString("N").Substring(0, 8);
            OnSurvivorAwake();
        }

        protected virtual void Start()
        {
            _player = GameObject.FindWithTag("Player")?.transform;
            SetState(SurvivorAIState.Waiting);
            OnSurvivorStart();
        }

        protected virtual void Update()
        {
            if (!IsAlive) return;
            if (!GameManager.Instance.IsPlaying) return;

            UpdateAI();
            OnSurvivorUpdate();
        }

        // ── Extension Hooks ───────────────────────────────────
        protected virtual void OnSurvivorAwake()  { }
        protected virtual void OnSurvivorStart()  { }
        protected virtual void OnSurvivorUpdate() { }
        protected virtual void OnSurvivorDeath()  { }
        protected virtual void OnSurvivorRescued(){ }

        // ── Public API ────────────────────────────────────────

        public void StartFollowing()   => SetState(SurvivorAIState.Following);
        public void StartWaiting()     => SetState(SurvivorAIState.Waiting);
        public void StartHiding()      => SetState(SurvivorAIState.Hiding);

        public void SetSafeZone(Transform zone)
        {
            _safeZone = zone;
            SetState(SurvivorAIState.MovingToZone);
        }

        public void PlayDialogue(int lineIndex)
        {
            if (_stats.DialogueLines == null || lineIndex >= _stats.DialogueLines.Length) return;
            OnDialogueLine(_stats.DialogueLines[lineIndex]);
        }

        protected virtual void OnDialogueLine(string line)
        {
            // Hook: override in subclasses to display speech bubbles or trigger VO
            Debug.Log($"[{_stats.SurvivorName}]: {line}");
        }

        // ── IDamageable ──────────────────────────────────────

        public void TakeDamage(float amount, DamageInfo info)
        {
            if (!IsAlive) return;
            _currentHealth -= amount;
            _animator.SetTrigger(AnimHurt);
            GameEvents.PublishAudioEvent(AudioEventType.SurvivorHurt, transform.position);
            GameEvents.PublishSurvivorHealthChanged(SurvivorID, _currentHealth, _stats.MaxHealth);

            if (_currentHealth <= 0f) Die();
        }

        public void Heal(float amount)
        {
            if (!IsAlive) return;
            _currentHealth = Mathf.Min(_currentHealth + amount, _stats.MaxHealth);
            GameEvents.PublishSurvivorHealthChanged(SurvivorID, _currentHealth, _stats.MaxHealth);
        }

        public void Die()
        {
            if (_isDying) return;
            _isDying = true;

            SetState(SurvivorAIState.Dead);
            _animator.SetTrigger(AnimDie);
            GameEvents.PublishAudioEvent(AudioEventType.SurvivorDead, transform.position);
            GameEvents.PublishSurvivorDied(SurvivorID);
            OnSurvivorDeath();

            // Survivor death = mission failure trigger (handled by EscortMission)
            Destroy(gameObject, 4f);
        }

        // ── AI State Machine ──────────────────────────────────

        private void SetState(SurvivorAIState state)
        {
            _aiState = state;
            _agent.isStopped = (state == SurvivorAIState.Waiting || state == SurvivorAIState.Hiding || state == SurvivorAIState.Dead);
        }

        private void UpdateAI()
        {
            switch (_aiState)
            {
                case SurvivorAIState.Following:   UpdateFollowing();    break;
                case SurvivorAIState.MovingToZone:UpdateMovingToZone(); break;
            }

            _animator.SetFloat(AnimSpeed, _agent.velocity.magnitude);
        }

        private void UpdateFollowing()
        {
            if (_player == null) return;

            float dist = Vector3.Distance(transform.position, _player.position);

            if (dist > _stats.FollowDistance)
                _agent.SetDestination(_player.position);
            else
                _agent.isStopped = true;
        }

        private void UpdateMovingToZone()
        {
            if (_safeZone == null) return;

            _agent.isStopped = false;
            _agent.SetDestination(_safeZone.position);

            if (_agent.remainingDistance < _stats.StopDistance && !_agent.pathPending)
                OnReachedSafeZone();
        }

        private void OnReachedSafeZone()
        {
            SetState(SurvivorAIState.Waiting);
            GameEvents.PublishAudioEvent(AudioEventType.SurvivorRescued, transform.position);
            GameEvents.PublishSurvivorRescued(SurvivorID);
            SaveManager.Instance?.RecordSurvivorRescued();
            OnSurvivorRescued();
            Destroy(gameObject, 2f);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, _stats.FollowDistance);
        }
    }
}
