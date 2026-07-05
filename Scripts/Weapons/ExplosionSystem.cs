// ============================================================
// ExplosionSystem.cs — Static area-damage system
// Called by grenades, explosive barrels, fuel tanks.
// Handles: damage falloff, Rigidbody force, chain explosions.
// No MonoBehaviour — pure static logic callable from anywhere.
// ============================================================

using UnityEngine;
using ZombieApocalypse.Core;

namespace ZombieApocalypse.Weapons
{
    public static class ExplosionSystem
    {
        /// <summary>
        /// Trigger an explosion at worldPosition.
        /// Damages all IDamageable targets within outerRadius with falloff.
        /// Applies physics force to all Rigidbodies in range.
        /// Triggers chain explosions on ExplosiveObject components nearby.
        /// </summary>
        public static void TriggerExplosion(Vector3 worldPosition, ExplosiveData data,
                                            GameObject instigator = null)
        {
            GameEvents.PublishExplosion(data.OuterRadius);
            GameEvents.PublishAudioEvent(AudioEventType.ExplosionLarge, worldPosition);

            var colliders = Physics.OverlapSphere(worldPosition, data.OuterRadius);

            foreach (var col in colliders)
            {
                float dist = Vector3.Distance(worldPosition, col.transform.position);

                // ── Damage ────────────────────────────────────
                var damageable = col.GetComponentInParent<IDamageable>();
                if (damageable != null && damageable.IsAlive)
                {
                    float damage = CalculateDamage(data, dist);
                    if (damage > 0f)
                    {
                        Vector3 hitNormal = (col.transform.position - worldPosition).normalized;
                        var info = new DamageInfo(
                            damage, DamageType.Explosion,
                            col.transform.position, hitNormal, instigator);
                        damageable.TakeDamage(damage, info);
                    }
                }

                // ── Physics Force ────────────────────────────
                var rb = col.GetComponentInParent<Rigidbody>();
                if (rb != null)
                {
                    rb.AddExplosionForce(data.Force, worldPosition, data.OuterRadius,
                                         upwardsModifier: 1f, ForceMode.Impulse);
                }

                // ── Chain Explosions ─────────────────────────
                if (dist <= data.ChainRadius)
                {
                    var explosive = col.GetComponentInParent<ExplosiveObject>();
                    if (explosive != null)
                        explosive.TriggerChainExplosion();
                }
            }
        }

        /// <summary>
        /// Damage falls off linearly from full (inner radius) to zero (outer radius).
        /// Anything inside inner radius receives full damage.
        /// </summary>
        public static float CalculateDamage(ExplosiveData data, float distance)
        {
            if (distance <= data.InnerRadius) return data.Damage;
            if (distance >= data.OuterRadius) return 0f;

            float t = (distance - data.InnerRadius) / (data.OuterRadius - data.InnerRadius);
            return Mathf.Lerp(data.Damage, 0f, t);
        }
    }
}
