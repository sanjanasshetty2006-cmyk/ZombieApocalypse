// ============================================================
// PoisonZombie.cs — Zombie with poison aura and death cloud
// Extends ZombieBase. Poison damage is applied to players in range.
// ============================================================

using System.Collections;
using UnityEngine;
using ZombieApocalypse.Core;

namespace ZombieApocalypse.Enemies
{
    public class PoisonZombie : ZombieBase
    {
        [Header("Poison Specific")]
        [SerializeField] private float _poisonAuraRadius  = 2.5f;
        [SerializeField] private float _poisonAuraDamage  = 3f;    // per tick
        [SerializeField] private float _poisonAuraRate    = 1.5f;  // ticks per second
        [SerializeField] private float _poisonDuration    = 4f;    // how long player stays poisoned
        [SerializeField] private GameObject _poisonAuraVFXPrefab;  // green particle effect
        [SerializeField] private GameObject _deathCloudVFXPrefab;  // cloud left on death
        [SerializeField] private float _deathCloudDuration = 8f;

        private float     _auraTick   = 0f;
        private GameObject _auraInstance;

        protected override void OnAwake()
        {
            if (_stats.EnemyName == "Walker Zombie")
            {
                _stats.EnemyName      = "Poison Zombie";
                _stats.Type           = EnemyType.Poison;
                _stats.MaxHealth      = 60f;
                _stats.MovementSpeed  = 1.8f;
                _stats.AttackDamage   = 8f;
                _stats.AttackRange    = 2.0f;
                _stats.AttackRate     = 0.6f;
                _stats.DetectionRange = 10f;
                _stats.XPReward       = 20;
                _stats.CoinReward     = 10;
            }
            _currentHealth = _stats.MaxHealth;
        }

        protected override void OnStart()
        {
            // Spawn persistent aura VFX
            if (_poisonAuraVFXPrefab != null)
            {
                _auraInstance = Instantiate(_poisonAuraVFXPrefab, transform.position, Quaternion.identity, transform);
            }
        }

        protected override void OnUpdate()
        {
            // Only apply aura when chasing or attacking
            if (_currentState != EnemyState.Chase && _currentState != EnemyState.Attack) return;

            _auraTick -= Time.deltaTime;
            if (_auraTick <= 0f)
            {
                _auraTick = 1f / _poisonAuraRate;
                ApplyPoisonAura();
            }
        }

        private void ApplyPoisonAura()
        {
            if (_player == null) return;
            float dist = Vector3.Distance(transform.position, _player.position);
            if (dist > _poisonAuraRadius) return;

            var target = _player.GetComponent<IDamageable>();
            if (target != null && target.IsAlive)
            {
                var info = new DamageInfo(
                    _poisonAuraDamage, DamageType.Environmental,
                    _player.position, Vector3.up, gameObject);
                target.TakeDamage(_poisonAuraDamage, info);

                // Notify UI of poisoned state
                GameEvents.PublishPlayerPoisoned(true);
                GameEvents.PublishAudioEvent(AudioEventType.PoisonZombieIdle, transform.position);

                // Auto-clear poison flag after duration
                StopAllCoroutines();
                StartCoroutine(ClearPoisonAfterDelay());
            }
        }

        private IEnumerator ClearPoisonAfterDelay()
        {
            yield return new WaitForSeconds(_poisonDuration);
            GameEvents.PublishPlayerPoisoned(false);
        }

        protected override void OnDeathEffects()
        {
            // Destroy aura VFX
            if (_auraInstance != null) Destroy(_auraInstance);

            // Spawn death cloud
            if (_deathCloudVFXPrefab != null)
            {
                var cloud = Instantiate(_deathCloudVFXPrefab, transform.position, Quaternion.identity);
                StartCoroutine(DeathCloudDamage(cloud));
                Destroy(cloud, _deathCloudDuration);
            }
        }

        private IEnumerator DeathCloudDamage(GameObject cloud)
        {
            float elapsed = 0f;
            while (elapsed < _deathCloudDuration && _player != null)
            {
                float dist = Vector3.Distance(cloud.transform.position, _player.position);
                if (dist <= _poisonAuraRadius * 1.5f)
                {
                    var target = _player.GetComponent<IDamageable>();
                    if (target != null && target.IsAlive)
                    {
                        var info = new DamageInfo(
                            _poisonAuraDamage * 0.5f, DamageType.Environmental,
                            _player.position, Vector3.up, null);
                        target.TakeDamage(_poisonAuraDamage * 0.5f, info);
                    }
                }
                elapsed += 1f / _poisonAuraRate;
                yield return new WaitForSeconds(1f / _poisonAuraRate);
            }
        }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, _poisonAuraRadius);
        }
    }
}
