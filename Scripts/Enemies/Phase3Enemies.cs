// ============================================================
// Phase3Enemies.cs — MutantZombie, ZombieDog, MiniBoss
// All extend ZombieBase (Phase 2). Phase 1 WalkerZombie untouched.
// ============================================================

using System.Collections;
using UnityEngine;
using ZombieApocalypse.Core;

namespace ZombieApocalypse.Enemies
{
    // ============================================================
    // MutantZombie — high damage, leap attack, rage mode at low HP
    // ============================================================
    public class MutantZombie : ZombieBase
    {
        [Header("Mutant Specific")]
        [SerializeField] private float _leapForce       = 12f;
        [SerializeField] private float _leapRange       = 7f;
        [SerializeField] private float _leapCooldown    = 6f;
        [SerializeField] private float _rageThreshold   = 0.35f;  // rage at 35% HP
        [SerializeField] private float _rageDamageMulti = 1.5f;
        [SerializeField] private float _rageSpeedMulti  = 1.8f;
        [SerializeField] private GameObject _rageFXPrefab;

        private float _leapTimer  = 0f;
        private bool  _isEnraged  = false;
        private bool  _isLeaping  = false;

        protected override void OnAwake()
        {
            if (_stats.EnemyName == "Walker Zombie")
            {
                _stats.EnemyName      = "Mutant Zombie";
                _stats.Type           = EnemyType.Mutant;
                _stats.MaxHealth      = 200f;
                _stats.MovementSpeed  = 2.5f;
                _stats.AttackDamage   = 30f;
                _stats.AttackRange    = 2.2f;
                _stats.AttackRate     = 0.6f;
                _stats.DetectionRange = 12f;
                _stats.XPReward       = 40;
                _stats.CoinReward     = 20;
            }
            _currentHealth = _stats.MaxHealth;
        }

        protected override void OnUpdate()
        {
            _leapTimer -= Time.deltaTime;

            // Trigger rage when below threshold
            if (!_isEnraged && _currentHealth / _stats.MaxHealth <= _rageThreshold)
                EnterRageMode();
        }

        protected override void UpdateChase()
        {
            if (_player == null) { ChangeState(EnemyState.Patrol); return; }

            float dist = Vector3.Distance(transform.position, _player.position);

            // Leap attack from range
            if (!_isLeaping && _leapTimer <= 0f && dist <= _leapRange && dist > _stats.AttackRange)
            {
                StartCoroutine(LeapAttack());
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

        private IEnumerator LeapAttack()
        {
            _isLeaping = true;
            _agent.isStopped = true;

            GameEvents.PublishAudioEvent(AudioEventType.MutantLeap, transform.position);

            // Launch toward player
            if (TryGetComponent<Rigidbody>(out var rb))
            {
                Vector3 dir = (_player.position - transform.position).normalized + Vector3.up * 0.5f;
                rb.AddForce(dir * _leapForce, ForceMode.VelocityChange);
            }

            yield return new WaitForSeconds(0.8f);

            // Landing damage
            if (_player != null)
            {
                float dist = Vector3.Distance(transform.position, _player.position);
                if (dist <= _stats.AttackRange * 1.5f)
                {
                    var damageable = _player.GetComponent<IDamageable>();
                    if (damageable != null && damageable.IsAlive)
                    {
                        float dmg = _stats.AttackDamage * (_isEnraged ? _rageDamageMulti : 1f);
                        damageable.TakeDamage(dmg, new DamageInfo(dmg, DamageType.Melee,
                            _player.position, Vector3.up, gameObject));
                    }
                }
            }

            _agent.isStopped = false;
            _leapTimer = _leapCooldown;
            _isLeaping = false;
        }

        private void EnterRageMode()
        {
            _isEnraged = true;
            _agent.speed = _stats.MovementSpeed * _rageSpeedMulti;
            _hitFlashColor = new Color(1f, 0.3f, 0f);

            if (_rageFXPrefab != null)
                Instantiate(_rageFXPrefab, transform.position, Quaternion.identity, transform);

            GameEvents.PublishAudioEvent(AudioEventType.MutantRage, transform.position);
        }

        protected override float GetDamageMultiplier(DamageType type) => 1f;
    }

    // ============================================================
    // ZombieDog — very fast, hard to hit, pack behaviour
    // ============================================================
    public class ZombieDog : ZombieBase
    {
        [Header("Dog Specific")]
        [SerializeField] private float _packDetectionRange = 15f;   // detects player when pack member detects
        [SerializeField] private float _circleRadius       = 4f;    // circle before attacking
        [SerializeField] private float _circleSpeed        = 3f;
        [SerializeField] private bool  _isAlphaInPack      = false;

        private float _circleAngle = 0f;
        private bool  _isCircling  = false;

        protected override void OnAwake()
        {
            if (_stats.EnemyName == "Walker Zombie")
            {
                _stats.EnemyName      = "Zombie Dog";
                _stats.Type           = EnemyType.ZombieDog;
                _stats.MaxHealth      = 35f;
                _stats.MovementSpeed  = 6f;
                _stats.AttackDamage   = 14f;
                _stats.AttackRange    = 1.4f;
                _stats.AttackRate     = 1.5f;
                _stats.DetectionRange = 16f;
                _stats.XPReward       = 12;
                _stats.CoinReward     = 6;
            }
            _currentHealth = _stats.MaxHealth;
        }

        public override void OnPlayerDetected()
        {
            base.OnPlayerDetected();

            // Pack alert — notify nearby dogs
            if (_isAlphaInPack)
            {
                var pack = Physics.OverlapSphere(transform.position, _packDetectionRange);
                foreach (var col in pack)
                {
                    var dog = col.GetComponentInParent<ZombieDog>();
                    if (dog != null && dog != this && dog.IsAlive)
                        dog.AlertFromPack();
                }
            }

            GameEvents.PublishAudioEvent(AudioEventType.DogBark, transform.position);
        }

        public void AlertFromPack()
        {
            if (CurrentState == EnemyState.Idle || CurrentState == EnemyState.Patrol)
                ChangeState(EnemyState.Chase);
        }

        protected override void UpdateChase()
        {
            if (_player == null) return;

            float dist = Vector3.Distance(transform.position, _player.position);

            // Circle behaviour — makes dogs harder to hit
            if (dist < _circleRadius * 1.5f && dist > _stats.AttackRange)
            {
                _isCircling = true;
                _circleAngle += _circleSpeed * Time.deltaTime;
                Vector3 offset = new Vector3(
                    Mathf.Sin(_circleAngle) * _circleRadius,
                    0f,
                    Mathf.Cos(_circleAngle) * _circleRadius);
                _agent.SetDestination(_player.position + offset);
                _animator.SetFloat(AnimSpeed, 1f);
            }
            else
            {
                _isCircling = false;
                _agent.SetDestination(_player.position);
                _animator.SetFloat(AnimSpeed, 1f);
            }

            if (dist <= _stats.AttackRange)
                ChangeState(EnemyState.Attack);
        }

        protected override void OnAttackHit(IDamageable target)
        {
            GameEvents.PublishAudioEvent(AudioEventType.DogAttack, transform.position);
        }
    }

    // ============================================================
    // MiniBoss — large enemy with area sweep attack and high health
    // ============================================================
    public class MiniBoss : ZombieBase
    {
        [Header("Mini Boss Specific")]
        [SerializeField] private float _sweepRange    = 4f;
        [SerializeField] private float _sweepDamage   = 35f;
        [SerializeField] private float _sweepCooldown = 8f;
        [SerializeField] private GameObject _sweepFXPrefab;
        [SerializeField] private GameObject _deathRewardPrefab;   // drops loot

        private float _sweepTimer = 0f;

        protected override void OnAwake()
        {
            if (_stats.EnemyName == "Walker Zombie")
            {
                _stats.EnemyName      = "Mini Boss";
                _stats.Type           = EnemyType.MiniBoss;
                _stats.MaxHealth      = 600f;
                _stats.MovementSpeed  = 1.8f;
                _stats.AttackDamage   = 40f;
                _stats.AttackRange    = 2.5f;
                _stats.AttackRate     = 0.4f;
                _stats.DetectionRange = 15f;
                _stats.XPReward       = 100;
                _stats.CoinReward     = 50;
            }
            _currentHealth = _stats.MaxHealth;
        }

        protected override void OnUpdate()
        {
            _sweepTimer -= Time.deltaTime;
        }

        public override void PerformAttack()
        {
            // Alternate between sweep AoE and standard melee
            if (_sweepTimer <= 0f)
                StartCoroutine(SweepAttack());
            else
                base.PerformAttack();
        }

        private IEnumerator SweepAttack()
        {
            _sweepTimer = _sweepCooldown;
            _animator.SetTrigger(AnimAttack);
            GameEvents.PublishAudioEvent(AudioEventType.MiniBossAttack, transform.position);

            if (_sweepFXPrefab != null)
            {
                var vfx = Instantiate(_sweepFXPrefab, transform.position, transform.rotation);
                Destroy(vfx, 1f);
            }

            yield return new WaitForSeconds(0.5f);

            // AoE damage around self
            var hits = Physics.OverlapSphere(transform.position, _sweepRange);
            foreach (var hit in hits)
            {
                if (!hit.CompareTag("Player")) continue;
                var target = hit.GetComponentInParent<IDamageable>();
                if (target != null && target.IsAlive)
                {
                    var info = new DamageInfo(_sweepDamage, DamageType.Melee,
                        hit.transform.position,
                        (hit.transform.position - transform.position).normalized, gameObject);
                    target.TakeDamage(_sweepDamage, info);
                }
            }
        }

        protected override void OnDeathEffects()
        {
            if (_deathRewardPrefab != null)
                Instantiate(_deathRewardPrefab, transform.position + Vector3.up, Quaternion.identity);

            GameEvents.PublishAudioEvent(AudioEventType.MiniBossRoar, transform.position);
        }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, _sweepRange);
        }
    }
}
