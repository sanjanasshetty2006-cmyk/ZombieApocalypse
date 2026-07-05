// ============================================================
// ArmoredZombie.cs — Heavily armored zombie with damage resistance
// Extends ZombieBase. Bullet damage reduced; melee/explosion normal.
// ============================================================

using UnityEngine;
using ZombieApocalypse.Core;

namespace ZombieApocalypse.Enemies
{
    public class ArmoredZombie : ZombieBase
    {
        [Header("Armor Specific")]
        [SerializeField] private float _bulletDamageReduction = 0.5f; // 50% bullet damage reduction
        [SerializeField] private GameObject _armorBreakVFXPrefab;     // optional VFX when armor breaks
        [SerializeField] private float _armorBreakHealthThreshold = 0.4f; // at 40% HP armor breaks

        private bool _armorBroken = false;

        protected override void OnAwake()
        {
            if (_stats.EnemyName == "Walker Zombie")
            {
                _stats.EnemyName      = "Armored Zombie";
                _stats.Type           = EnemyType.Armored;
                _stats.MaxHealth      = 150f;
                _stats.MovementSpeed  = 1.0f;
                _stats.AttackDamage   = 20f;
                _stats.AttackRange    = 2.0f;
                _stats.AttackRate     = 0.4f;   // slow but heavy hits
                _stats.DetectionRange = 8f;
                _stats.XPReward       = 30;
                _stats.CoinReward     = 15;
            }
            _currentHealth = _stats.MaxHealth;
        }

        // Reduce bullet damage until armor breaks
        protected override float GetDamageMultiplier(DamageType type)
        {
            if (_armorBroken) return 1f;
            return type == DamageType.Bullet ? (1f - _bulletDamageReduction) : 1f;
        }

        protected override void OnDamageReceived(DamageInfo info)
        {
            // Check for armor break threshold
            if (!_armorBroken && _currentHealth / _stats.MaxHealth <= _armorBreakHealthThreshold)
            {
                BreakArmor();
            }

            GameEvents.PublishAudioEvent(AudioEventType.ArmoredZombieFootstep, transform.position);
        }

        private void BreakArmor()
        {
            _armorBroken = true;
            if (_armorBreakVFXPrefab != null)
            {
                var vfx = Instantiate(_armorBreakVFXPrefab, transform.position, Quaternion.identity);
                Destroy(vfx, 2f);
            }

            // Flash white to indicate armor break
            _hitFlashColor = Color.white;
            Debug.Log($"[ArmoredZombie] Armor broken on {gameObject.name}!");
        }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            // Show armor-break health threshold ring
            Gizmos.color = new Color(0.5f, 0.5f, 1f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, 0.6f);
        }
    }
}
