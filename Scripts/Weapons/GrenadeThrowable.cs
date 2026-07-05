// ============================================================
// GrenadeThrowable.cs — Physics grenade projectile
// Instantiated by GrenadeWeapon. Bounces, then explodes via ExplosionSystem.
// ============================================================

using System.Collections;
using UnityEngine;
using ZombieApocalypse.Core;

namespace ZombieApocalypse.Weapons
{
    [RequireComponent(typeof(Rigidbody))]
    public class GrenadeThrowable : MonoBehaviour
    {
        [Header("Grenade Config")]
        [SerializeField] private GrenadeStats  _stats;
        [SerializeField] private GameObject    _explosionVFXPrefab;

        private Rigidbody _rb;
        private bool      _hasExploded = false;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            if (_stats == null) _stats = new GrenadeStats();
        }

        private void Start()
        {
            StartCoroutine(FuseRoutine());
        }

        /// <summary>Called by GrenadeWeapon immediately after Instantiate.</summary>
        public void Initialize(GrenadeStats stats, Vector3 throwDirection, float force)
        {
            _stats = stats;
            _rb.AddForce(throwDirection * force, ForceMode.VelocityChange);
            _rb.AddTorque(Random.insideUnitSphere * 3f, ForceMode.VelocityChange);
        }

        private IEnumerator FuseRoutine()
        {
            yield return new WaitForSeconds(_stats != null ? _stats.FuseTime : 2.5f);
            Explode();
        }

        private void Explode()
        {
            if (_hasExploded) return;
            _hasExploded = true;

            GameEvents.PublishAudioEvent(AudioEventType.ExplosionSmall, transform.position);

            // Spawn VFX
            if (_explosionVFXPrefab != null)
            {
                var vfx = Instantiate(_explosionVFXPrefab, transform.position, Quaternion.identity);
                Destroy(vfx, 3f);
            }

            // Deal area damage through ExplosionSystem
            ExplosionSystem.TriggerExplosion(
                transform.position,
                _stats?.Explosion ?? new ExplosiveData(),
                gameObject);

            Destroy(gameObject);
        }

        // Safety: also explode on heavy collision (optional)
        private void OnCollisionEnter(Collision col)
        {
            // Don't explode on first bounce — only if fuse is near end
            // (handled by fuse coroutine; this is just a safeguard for future config)
        }
    }
}
