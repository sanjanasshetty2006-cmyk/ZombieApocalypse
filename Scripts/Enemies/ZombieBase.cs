// ============================================================
// ZombieBase.cs — Abstract base for all Phase 2+ zombie types
// Phase 1: WalkerZombie implements interfaces directly (untouched).
// Phase 2: RunnerZombie, PoisonZombie, ArmoredZombie inherit this.
// Contains the complete shared state machine, damage, death, and event logic.
// Subclasses override virtual methods to customise behaviour.
// ============================================================

using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;

namespace ZombieApocalypse.Enemies
{
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(Animator))]
    public abstract class ZombieBase : MonoBehaviour, IDamageable, IEnemy, IAttacker
    {
        // ── Inspector ─────────────────────────────────────────
        [Header("Base Stats")]
        [SerializeField] protected EnemyStats _stats = new EnemyStats();

        [Header("Visual Feedback")]
        [SerializeField] protected Renderer _bodyRenderer;
        [SerializeField] protected Color    _hitFlashColor    = Color.red;
        [SerializeField] protected float    _hitFlashDuration = 0.1f;

        [Header("Patrol")]
        [SerializeField] protected Transform[] _patrolPoints;

        // ── IDamageable ───────────────────────────────────────
        public float CurrentHealth => _currentHealth;
        public float MaxHealth     => _stats.MaxHealth;
        public bool  IsAlive       => _currentState != EnemyState.Dead;

        // ── IEnemy ───────────────────────────────────────────
        public EnemyState CurrentState   => _currentState;
        public float      DetectionRange => _stats.DetectionRange;
        public int        XPReward       => _stats.XPReward;
        public int        CoinReward     => _stats.CoinReward;

        // ── IAttacker ────────────────────────────────────────
        public float AttackDamage => _stats.AttackDamage;
        public float AttackRange  => _stats.AttackRange;
        public float AttackRate   => _stats.AttackRate;

        // ── Shared State ──────────────────────────────────────
        protected NavMeshAgent _agent;
        protected Animator     _animator;
        protected EnemyState   _currentState   = EnemyState.Idle;
        protected float        _currentHealth;
        protected Transform    _player;
        protected int          _patrolIndex    = 0;
        protected float        _stateTimer     = 0f;
        protected float        _attackCooldown = 0f;
        protected bool         _isDying        = false;
        protected Color        _originalColor;

        // ── Animator Hash IDs ─────────────────────────────────
        protected static readonly int AnimSpeed  = Animator.StringToHash("Speed");
        protected static readonly int AnimAttack = Animator.StringToHash("Attack");
        protected static readonly int AnimDie    = Animator.StringToHash("Die");
        protected static readonly int AnimHit    = Animator.StringToHash("Hit");

        // ── Lifecycle ─────────────────────────────────────────

        protected virtual void Awake()
        {
            _agent    = GetComponent<NavMeshAgent>();
            _animator = GetComponent<Animator>();

            _currentHealth          = _stats.MaxHealth;
            _agent.speed            = _stats.MovementSpeed;
            _agent.stoppingDistance = _stats.AttackRange * 0.9f;

            if (_bodyRenderer != null)
                _originalColor = _bodyRenderer.material.color;

            OnAwake();
        }

        protected virtual void Start()
        {
            _player = GameObject.FindWithTag("Player")?.transform;
            ChangeState(EnemyState.Idle);
            OnStart();
        }

        protected virtual void Update()
        {
            if (!IsAlive) return;
            if (!GameManager.Instance.IsPlaying) return;

            _attackCooldown -= Time.deltaTime;
            _stateTimer     += Time.deltaTime;

            UpdateStateMachine();
            OnUpdate();
        }

        // ── Extension Hooks (override in subclasses) ──────────

        /// <summary>Called at end of Awake() for subclass-specific init.</summary>
        protected virtual void OnAwake()  { }

        /// <summary>Called at end of Start() for subclass-specific init.</summary>
        protected virtual void OnStart() { }

        /// <summary>Called every Update() after state machine runs.</summary>
        protected virtual void OnUpdate() { }

        /// <summary>Override to customise attack damage logic.</summary>
        protected virtual void OnAttackHit(IDamageable target) { }

        /// <summary>Override to add special on-death effects (e.g. poison cloud).</summary>
        protected virtual void OnDeathEffects() { }

        /// <summary>Override to add special on-damage effects (e.g. poison proc).</summary>
        protected virtual void OnDamageReceived(DamageInfo info) { }

        /// <summary>Returns damage multiplier applied to incoming bullet damage.</summary>
        protected virtual float GetDamageMultiplier(DamageType type) => 1f;

        // ── State Machine ─────────────────────────────────────

        private void UpdateStateMachine()
        {
            switch (_currentState)
            {
                case EnemyState.Idle:   UpdateIdle();   break;
                case EnemyState.Patrol: UpdatePatrol(); break;
                case EnemyState.Alert:  UpdateAlert();  break;
                case EnemyState.Chase:  UpdateChase();  break;
                case EnemyState.Attack: UpdateAttack(); break;
            }
        }

        protected void ChangeState(EnemyState newState)
        {
            _currentState = newState;
            _stateTimer   = 0f;

            switch (newState)
            {
                case EnemyState.Idle:
                    _agent.isStopped = true;
                    _animator.SetFloat(AnimSpeed, 0f);
                    break;

                case EnemyState.Patrol:
                    _agent.isStopped = false;
                    _agent.speed     = _stats.MovementSpeed * 0.6f;
                    MoveToNextPatrolPoint();
                    break;

                case EnemyState.Alert:
                    _agent.isStopped = true;
                    GameEvents.PublishAudioEvent(AudioEventType.ZombieAlert, transform.position);
                    break;

                case EnemyState.Chase:
                    _agent.isStopped = false;
                    _agent.speed     = _stats.MovementSpeed;
                    OnPlayerDetected();
                    break;

                case EnemyState.Attack:
                    _agent.isStopped = true;
                    break;

                case EnemyState.Dead:
                    _agent.isStopped = true;
                    _agent.enabled   = false;
                    break;
            }
        }

        private void UpdateIdle()
        {
            _animator.SetFloat(AnimSpeed, 0f);
            if (_stateTimer > 2f)
                ChangeState(_patrolPoints != null && _patrolPoints.Length > 0
                    ? EnemyState.Patrol : EnemyState.Idle);
            CheckForPlayer();
        }

        private void UpdatePatrol()
        {
            _animator.SetFloat(AnimSpeed, 0.4f);
            if (_agent.remainingDistance < 0.5f && !_agent.pathPending)
            {
                _patrolIndex = (_patrolIndex + 1) % _patrolPoints.Length;
                MoveToNextPatrolPoint();
            }
            CheckForPlayer();
        }

        private void UpdateAlert()
        {
            _animator.SetFloat(AnimSpeed, 0f);
            if (_stateTimer > 1.2f) ChangeState(EnemyState.Chase);
        }

        protected virtual void UpdateChase()
        {
            if (_player == null) { ChangeState(EnemyState.Patrol); return; }

            _agent.SetDestination(_player.position);
            _animator.SetFloat(AnimSpeed, 1f);

            float dist = Vector3.Distance(transform.position, _player.position);
            if (dist <= _stats.AttackRange)
                ChangeState(EnemyState.Attack);
            else if (dist > _stats.DetectionRange * 1.5f)
            {
                OnPlayerLost();
                ChangeState(EnemyState.Patrol);
            }
        }

        private void UpdateAttack()
        {
            if (_player == null) { ChangeState(EnemyState.Patrol); return; }

            // Face player
            Vector3 dir = (_player.position - transform.position).normalized;
            dir.y = 0f;
            if (dir != Vector3.zero)
                transform.rotation = Quaternion.Slerp(
                    transform.rotation, Quaternion.LookRotation(dir), 10f * Time.deltaTime);

            float dist = Vector3.Distance(transform.position, _player.position);
            if (dist > _stats.AttackRange * 1.2f) { ChangeState(EnemyState.Chase); return; }
            if (_attackCooldown <= 0f) PerformAttack();
        }

        // ── IEnemy ───────────────────────────────────────────

        public virtual void OnPlayerDetected()
        {
            GameEvents.PublishAudioEvent(AudioEventType.ZombieAlert, transform.position);
        }

        public virtual void OnPlayerLost()
        {
            _agent.ResetPath();
        }

        public virtual void OnDeath() { }   // called after Die() effects

        // ── IAttacker ────────────────────────────────────────

        public virtual void PerformAttack()
        {
            _attackCooldown = 1f / _stats.AttackRate;
            _animator.SetTrigger(AnimAttack);
            GameEvents.PublishAudioEvent(AudioEventType.ZombieAttack, transform.position);
            StartCoroutine(DelayedAttackDamage());
        }

        protected virtual IEnumerator DelayedAttackDamage()
        {
            yield return new WaitForSeconds(0.4f);
            if (_player == null) yield break;
            float dist = Vector3.Distance(transform.position, _player.position);
            if (dist > _stats.AttackRange * 1.3f) yield break;

            var target = _player.GetComponent<IDamageable>();
            if (target != null && target.IsAlive)
            {
                var info = new DamageInfo(
                    _stats.AttackDamage, DamageType.Melee,
                    _player.position,
                    (_player.position - transform.position).normalized,
                    gameObject);
                target.TakeDamage(_stats.AttackDamage, info);
                OnAttackHit(target);
            }
        }

        // ── IDamageable ──────────────────────────────────────

        public virtual void TakeDamage(float amount, DamageInfo info)
        {
            if (!IsAlive) return;

            float finalDamage = amount * GetDamageMultiplier(info.Type);
            _currentHealth -= finalDamage;

            _animator.SetTrigger(AnimHit);
            GameEvents.PublishAudioEvent(AudioEventType.ZombieHurt, transform.position);
            StartCoroutine(HitFlashRoutine());
            OnDamageReceived(info);

            if (_currentHealth <= 0f)
                Die();
            else if (_currentState == EnemyState.Idle || _currentState == EnemyState.Patrol)
                ChangeState(EnemyState.Alert);
        }

        public virtual void Heal(float amount)
        {
            if (!IsAlive) return;
            _currentHealth = Mathf.Min(_currentHealth + amount, _stats.MaxHealth);
        }

        public virtual void Die()
        {
            if (_isDying) return;
            _isDying = true;

            ChangeState(EnemyState.Dead);
            _animator.SetTrigger(AnimDie);
            GameEvents.PublishAudioEvent(AudioEventType.ZombieDeath, transform.position);
            GameEvents.PublishEnemyDied(gameObject);
            GameEvents.PublishEnemyKilled(_stats.XPReward, _stats.CoinReward);
            OnDeathEffects();
            OnDeath();

            Destroy(gameObject, 3f);
        }

        // ── Helpers ──────────────────────────────────────────

        protected void CheckForPlayer()
        {
            if (_player == null) return;
            if (Vector3.Distance(transform.position, _player.position) <= _stats.DetectionRange)
                ChangeState(EnemyState.Alert);
        }

        private void MoveToNextPatrolPoint()
        {
            if (_patrolPoints == null || _patrolPoints.Length == 0) return;
            _agent.SetDestination(_patrolPoints[_patrolIndex].position);
        }

        private IEnumerator HitFlashRoutine()
        {
            if (_bodyRenderer == null) yield break;
            _bodyRenderer.material.color = _hitFlashColor;
            yield return new WaitForSeconds(_hitFlashDuration);
            _bodyRenderer.material.color = _originalColor;
        }

        protected virtual void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _stats.DetectionRange);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, _stats.AttackRange);
        }
    }
}
