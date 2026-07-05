// ============================================================
// PlayerHealth.cs — Damage, death, and respawn logic
// Implements IDamageable. Broadcasts events for UI and GameManager.
// ============================================================

using System.Collections;
using UnityEngine;
using ZombieApocalypse.Core;

namespace ZombieApocalypse.Player
{
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        // ── Inspector ─────────────────────────────────────────
        [Header("Health")]
        [SerializeField] private float _maxHealth    = 100f;
        [SerializeField] private float _currentHealth;

        [Header("Invincibility Frames")]
        [SerializeField] private float _iFrameDuration = 0.5f;
        private bool _isInvincible = false;

        [Header("Respawn")]
        [SerializeField] private float _respawnDelay = 3f;
        [SerializeField] private Transform _respawnPoint;  // set in scene or auto-found

        // ── IDamageable ───────────────────────────────────────
        public float CurrentHealth => _currentHealth;
        public float MaxHealth     => _maxHealth;
        public bool  IsAlive       => _currentHealth > 0f;

        // ── Lifecycle ─────────────────────────────────────────
        private void Start()
        {
            _currentHealth = _maxHealth;
            GameEvents.PublishPlayerHealthChanged(_currentHealth, _maxHealth);
        }

        // ── IDamageable Implementation ────────────────────────

        public void TakeDamage(float amount, DamageInfo info)
        {
            // Phase 2: Apply armor damage reduction if ArmorSystem is present
            var armor = GetComponent<ArmorSystem>();
            if (armor != null) amount = armor.ApplyArmor(amount, info.Type);

            if (!IsAlive || _isInvincible) return;

            _currentHealth = Mathf.Clamp(_currentHealth - amount, 0f, _maxHealth);
            GameEvents.PublishPlayerHealthChanged(_currentHealth, _maxHealth);
            GameEvents.PublishAudioEvent(AudioEventType.PlayerHurt, transform.position);

            if (_currentHealth <= 0f)
                Die();
            else
                StartCoroutine(IFrameRoutine());
        }

        public void Heal(float amount)
        {
            if (!IsAlive) return;
            _currentHealth = Mathf.Clamp(_currentHealth + amount, 0f, _maxHealth);
            GameEvents.PublishPlayerHealthChanged(_currentHealth, _maxHealth);
        }


        // ── Phase 2: Skill System Extension ──────────────────

        private float _healthBonus = 0f;

        /// <summary>Called by SkillSystem when health skill level changes.</summary>
        public void SetMaxHealthBonus(float bonus)
        {
            float oldMax   = _maxHealth;
            _healthBonus   = bonus;
            _maxHealth     = 100f + _healthBonus;   // base + bonus
            // Scale current health proportionally
            if (oldMax > 0f)
                _currentHealth = (_currentHealth / oldMax) * _maxHealth;
            _currentHealth = Mathf.Clamp(_currentHealth, 0f, _maxHealth);
            GameEvents.PublishPlayerHealthChanged(_currentHealth, _maxHealth);
        }

        public void Die()
        {
            if (!IsAlive) return;  // guard double-call
            _currentHealth = 0f;

            GameEvents.PublishAudioEvent(AudioEventType.PlayerDeath, transform.position);
            GameEvents.PublishPlayerDied();

            var controller = GetComponent<PlayerController>();
            if (controller != null) controller.enabled = false;
            StartCoroutine(RespawnRoutine());
        }

        // ── Routines ─────────────────────────────────────────

        private IEnumerator IFrameRoutine()
        {
            _isInvincible = true;
            yield return new WaitForSeconds(_iFrameDuration);
            _isInvincible = false;
        }

        private IEnumerator RespawnRoutine()
        {
            yield return new WaitForSeconds(_respawnDelay);
            Respawn();
        }

        private void Respawn()
        {
            _currentHealth = _maxHealth;

            // Move to respawn point
            if (_respawnPoint == null)
            {
                var rp = GameObject.FindWithTag("Respawn");
                if (rp) _respawnPoint = rp.transform;
            }

            if (_respawnPoint != null)
            {
                var cc = GetComponent<CharacterController>();
                if (cc) cc.enabled = false;
                transform.position = _respawnPoint.position;
                transform.rotation = _respawnPoint.rotation;
                if (cc) cc.enabled = true;
            }

            GameEvents.PublishPlayerHealthChanged(_currentHealth, _maxHealth);
            GameEvents.PublishPlayerRespawned();

            var ctrl = GetComponent<PlayerController>();
            if (ctrl != null) ctrl.enabled = true;
        }
    }
}
