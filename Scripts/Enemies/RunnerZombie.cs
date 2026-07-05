// ============================================================
// RunnerZombie.cs — Fast zombie with a sprint charge attack
// Extends ZombieBase. Does NOT touch WalkerZombie.
// ============================================================

using System.Collections;
using UnityEngine;
using ZombieApocalypse.Core;

namespace ZombieApocalypse.Enemies
{
    public class RunnerZombie : ZombieBase
    {
        [Header("Runner Specific")]
        [SerializeField] private float _sprintSpeedMultiplier = 2.5f;  // burst sprint
        [SerializeField] private float _chargeDistance        = 8f;    // activate charge from this range
        [SerializeField] private float _chargeDuration        = 1.2f;
        [SerializeField] private float _chargeCooldown        = 4f;

        private bool  _isCharging        = false;
        private float _chargeCooldownTimer = 0f;

        // Default stats for Runner — lower health, faster movement
        protected override void OnAwake()
        {
            if (_stats.EnemyName == "Walker Zombie") // only override if not set in Inspector
            {
                _stats.EnemyName      = "Runner Zombie";
                _stats.Type           = EnemyType.Runner;
                _stats.MaxHealth      = 30f;
                _stats.MovementSpeed  = 3.5f;
                _stats.AttackDamage   = 12f;
                _stats.AttackRange    = 1.5f;
                _stats.AttackRate     = 1.2f;
                _stats.DetectionRange = 14f;
                _stats.XPReward       = 15;
                _stats.CoinReward     = 8;
            }
            _currentHealth = _stats.MaxHealth;
        }

        protected override void OnUpdate()
        {
            _chargeCooldownTimer -= Time.deltaTime;
        }

        // Override chase to add sprint charge
        protected override void UpdateChase()
        {
            if (_player == null) { ChangeState(EnemyState.Patrol); return; }

            float dist = Vector3.Distance(transform.position, _player.position);

            // Trigger charge when close enough and cooldown ready
            if (!_isCharging && _chargeCooldownTimer <= 0f && dist <= _chargeDistance && dist > _stats.AttackRange)
            {
                StartCoroutine(ChargeRoutine());
                return;
            }

            _agent.SetDestination(_player.position);
            _animator.SetFloat(AnimSpeed, 1f);

            if (dist <= _stats.AttackRange)
                ChangeState(EnemyState.Attack);
            else if (dist > _stats.DetectionRange * 1.5f)
            {
                OnPlayerLost();
                ChangeState(EnemyState.Patrol);
            }
        }

        private IEnumerator ChargeRoutine()
        {
            _isCharging = true;
            float originalSpeed = _agent.speed;
            _agent.speed = _stats.MovementSpeed * _sprintSpeedMultiplier;
            _animator.SetFloat(AnimSpeed, 2f); // fast run animation blend

            GameEvents.PublishAudioEvent(AudioEventType.RunnerZombieDetect, transform.position);

            float elapsed = 0f;
            while (elapsed < _chargeDuration && IsAlive)
            {
                if (_player != null) _agent.SetDestination(_player.position);

                float dist = Vector3.Distance(transform.position, _player != null ? _player.position : transform.position);
                if (dist <= _stats.AttackRange)
                    break;

                elapsed += Time.deltaTime;
                yield return null;
            }

            _agent.speed = originalSpeed;
            _isCharging  = false;
            _chargeCooldownTimer = _chargeCooldown;
        }

        protected override void OnAttackHit(IDamageable target)
        {
            GameEvents.PublishAudioEvent(AudioEventType.RunnerZombieAttack, transform.position);
        }
    }
}
