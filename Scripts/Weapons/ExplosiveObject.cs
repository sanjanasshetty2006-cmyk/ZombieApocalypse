// ============================================================
// ExplosiveObject.cs — Environmental explosive (barrel, fuel tank)
// Takes damage. When health reaches 0, explodes via ExplosionSystem.
// Can be chained by nearby explosions.
// ============================================================

using System.Collections;
using UnityEngine;
using ZombieApocalypse.Core;

namespace ZombieApocalypse.Weapons
{
    public class ExplosiveObject : MonoBehaviour, IDamageable
    {
        [Header("Health")]
        [SerializeField] private float _maxHealth     = 30f;
        [SerializeField] private bool  _isFuelTank    = false;   // fuel tanks make bigger explosion

        [Header("Explosion")]
        [SerializeField] private ExplosiveData _explosionData = new ExplosiveData();
        [SerializeField] private GameObject    _explosionVFXPrefab;
        [SerializeField] private GameObject    _fireVFXPrefab;    // visual before explosion
        [SerializeField] private Renderer      _renderer;

        [Header("Chain")]
        [SerializeField] private float _chainDelay = 0.3f;       // delay before chain-triggered explosion

        // ── IDamageable ───────────────────────────────────────
        public float CurrentHealth => _currentHealth;
        public float MaxHealth     => _maxHealth;
        public bool  IsAlive       => !_hasExploded;

        private float _currentHealth;
        private bool  _hasExploded = false;
        private bool  _onFire      = false;

        private void Awake()
        {
            _currentHealth = _maxHealth;
            if (_isFuelTank)
            {
                // Fuel tanks deal more damage
                _explosionData.Damage      *= 2f;
                _explosionData.OuterRadius *= 1.5f;
                _explosionData.InnerRadius *= 1.5f;
                _explosionData.Force       *= 1.5f;
            }
        }

        // ── IDamageable ──────────────────────────────────────

        public void TakeDamage(float amount, DamageInfo info)
        {
            if (_hasExploded) return;
            _currentHealth -= amount;

            // Catch fire when below 50% health
            if (!_onFire && _currentHealth < _maxHealth * 0.5f)
                StartFire();

            if (_currentHealth <= 0f)
                Explode();
        }

        public void Heal(float amount) { /* barrels don't heal */ }

        public void Die() => Explode();

        // ── Chain Trigger ─────────────────────────────────────

        public void TriggerChainExplosion()
        {
            if (_hasExploded) return;
            StartCoroutine(ChainExplosionRoutine());
        }

        private IEnumerator ChainExplosionRoutine()
        {
            yield return new WaitForSeconds(_chainDelay);
            Explode();
        }

        // ── Explosion ─────────────────────────────────────────

        private void Explode()
        {
            if (_hasExploded) return;
            _hasExploded = true;

            AudioEventType audioEvent = _isFuelTank
                ? AudioEventType.FuelTankExplosion
                : AudioEventType.BarrelExplosion;

            GameEvents.PublishAudioEvent(audioEvent, transform.position);

            if (_explosionVFXPrefab != null)
            {
                var vfx = Instantiate(_explosionVFXPrefab, transform.position, Quaternion.identity);
                Destroy(vfx, 4f);
            }

            ExplosionSystem.TriggerExplosion(transform.position, _explosionData, gameObject);

            // Hide mesh before destroying
            if (_renderer != null) _renderer.enabled = false;
            Destroy(gameObject, 0.1f);
        }

        private void StartFire()
        {
            _onFire = true;
            if (_fireVFXPrefab != null)
                Instantiate(_fireVFXPrefab, transform.position, Quaternion.identity, transform);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, _explosionData.OuterRadius);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, _explosionData.InnerRadius);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _explosionData.ChainRadius);
        }
    }
}
