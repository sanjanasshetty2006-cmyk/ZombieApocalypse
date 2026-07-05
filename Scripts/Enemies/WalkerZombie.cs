// ============================================================
// WalkerZombie.cs — Walker Zombie state machine
// States: Idle → Patrol → Alert → Chase → Attack → Dead
// Implements IDamageable + IEnemy + IAttacker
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
    public class WalkerZombie : MonoBehaviour, IDamageable, IEnemy, IAttacker
    {
        // ── Inspector ─────────────────────────────────────────
        [Header("Stats")]
        [SerializeField] private EnemyStats _stats = new EnemyStats();

        [Header("References")]
        [SerializeField] private Animator _animator;

        [Header("Patrol")]
        [SerializeField] private Transform[] _patrolPoints;

        [Header("Visual Feedback")]
        [SerializeField] private Renderer _bodyRenderer;
        [SerializeField] private Color    _hitFlashColor = Color.red;
        [SerializeField] private float    _hitFlashDuration = 0.1f;

        // ── IDamageable ───────────────────────────────────────
        public float CurrentHealth => _currentHealth;
        public float MaxHealth     => _stats.MaxHealth;
        public bool  IsAlive       => _currentState != EnemyState.Dead;

        // ── IEnemy ───────────────────────────────────────────
        public EnemyState CurrentState  => _currentState;
        public float      DetectionRange => _stats.DetectionRange;
        public int        XPReward      => _stats.XPReward;
        public int        CoinReward    => _stats.CoinReward;

        // ── IAttacker ────────────────────────────────────────
        public float AttackDamage => _stats.AttackDamage;
        public float AttackRange  => _stats.AttackRange;
        public float AttackRate   => _stats.AttackRate;

        // ── Private ───────────────────────────────────────────
        private NavMeshAgent _agent;
        private EnemyState   _currentState  = EnemyState.Idle;
        private float        _currentHealth;
        private Transform    _player;
        private int          _patrolIndex   = 0;
        private float        _stateTimer    = 0f;
        private float        _attackCooldown = 0f;
        private Color        _originalColor;
        private bool         _isDying       = false;

        // ── Animator Hash IDs (fast string lookup avoidance) ──
        private static readonly int AnimSpeed    = Animator.StringToHash("Speed");
        private static readonly int AnimAttack   = Animator.StringToHash("Attack");
        private static readonly int AnimDie      = Animator.StringToHash("Die");
        private static readonly int AnimHit      = Animator.StringToHash("Hit");

        // ── Lifecycle ─────────────────────────────────────────
        private void Awake()
        {
            _agent    = GetComponent<NavMeshAgent>();
            _animator = GetComponent<Animator>();

            _currentHealth          = _stats.MaxHealth;
            _agent.speed            = _stats.MovementSpeed;
            _agent.stoppingDistance = _stats.AttackRange * 0.9f;

            if (_bodyRenderer != null)
                _originalColor = _bodyRenderer.material.color;
        }

        private void Start()
        {
            _player = GameObject.FindWithTag("Player")?.transform;
            ChangeState(EnemyState.Idle);
        }

        private void Update()
        {
            if (!IsAlive) return;
            if (!GameManager.Instance.IsPlaying) return;

            _attackCooldown -= Time.deltaTime;
            _stateTimer     += Time.deltaTime;

            switch (_currentState)
            {
                case EnemyState.Idle:    UpdateIdle();    break;
                case EnemyState.Patrol:  UpdatePatrol();  break;
                case EnemyState.Alert:   UpdateAlert();   break;
                case EnemyState.Chase:   UpdateChase();   break;
                case EnemyState.Attack:  UpdateAttack();  break;
            }
        }

        // ── State Machine ─────────────────────────────────────

        private void ChangeState(EnemyState newState)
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
                    ? EnemyState.Patrol
                    : EnemyState.Idle);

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
            if (_stateTimer > 1.2f)
                ChangeState(EnemyState.Chase);
        }

        private void UpdateChase()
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

            // Face the player
            Vector3 dir = (_player.position - transform.position).normalized;
            dir.y = 0f;
            if (dir != Vector3.zero)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(dir), 10f * Time.deltaTime);

            float dist = Vector3.Distance(transform.position, _player.position);

            if (dist > _stats.AttackRange * 1.2f)
            {
                ChangeState(EnemyState.Chase);
                return;
            }

            if (_attackCooldown <= 0f)
                PerformAttack();
        }

        // ── IEnemy Implementation ─────────────────────────────

        public void OnPlayerDetected()
        {
            GameEvents.PublishAudioEvent(AudioEventType.ZombieAlert, transform.position);
        }

        public void OnPlayerLost()
        {
            _agent.ResetPath();
        }

        public void OnDeath()
        {
            // Handled internally in Die()
        }

        // ── IAttacker Implementation ──────────────────────────

        public void PerformAttack()
        {
            _attackCooldown = 1f / _stats.AttackRate;
            _animator.SetTrigger(AnimAttack);
            GameEvents.PublishAudioEvent(AudioEventType.ZombieAttack, transform.position);

            // Deal damage via overlap sphere (animation-driven: called in Update)
            StartCoroutine(DelayedAttackDamage());
        }

        private IEnumerator DelayedAttackDamage()
        {
            yield return new WaitForSeconds(0.4f); // sync with animation wind-up

            if (_player == null) yield break;
            float dist = Vector3.Distance(transform.position, _player.position);
            if (dist > _stats.AttackRange * 1.3f) yield break;

            var playerHealth = _player.GetComponent<IDamageable>();
            if (playerHealth != null && playerHealth.IsAlive)
            {
                var info = new DamageInfo(
                    _stats.AttackDamage,
                    DamageType.Melee,
                    _player.position,
                    (_player.position - transform.position).normalized,
                    gameObject
                );
                playerHealth.TakeDamage(_stats.AttackDamage, info);
            }
        }

        // ── IDamageable Implementation ────────────────────────

        public void TakeDamage(float amount, DamageInfo info)
        {
            if (!IsAlive) return;

            _currentHealth -= amount;
            _animator.SetTrigger(AnimHit);
            GameEvents.PublishAudioEvent(AudioEventType.ZombieHurt, transform.position);

            StartCoroutine(HitFlashRoutine());

            if (_currentHealth <= 0f)
                Die();
            else if (_currentState == EnemyState.Idle || _currentState == EnemyState.Patrol)
                ChangeState(EnemyState.Alert);
        }

        public void Heal(float amount)
        {
            if (!IsAlive) return;
            _currentHealth = Mathf.Min(_currentHealth + amount, _stats.MaxHealth);
        }

        public void Die()
        {
            if (_isDying) return;
            _isDying = true;

            ChangeState(EnemyState.Dead);
            _animator.SetTrigger(AnimDie);
            GameEvents.PublishAudioEvent(AudioEventType.ZombieDeath, transform.position);

            // Notify systems
            GameEvents.PublishEnemyDied(gameObject);
            GameEvents.PublishEnemyKilled(_stats.XPReward, _stats.CoinReward);
            OnDeath();

            Destroy(gameObject, 3f);  // cleanup after death animation
        }

        // ── Helpers ──────────────────────────────────────────

        private void CheckForPlayer()
        {
            if (_player == null) return;
            float dist = Vector3.Distance(transform.position, _player.position);
            if (dist <= _stats.DetectionRange)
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

        // ── Gizmos ───────────────────────────────────────────
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _stats.DetectionRange);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, _stats.AttackRange);
        }
    }
}
