// ============================================================
// GrenadeWeapon.cs — Grenade throwing system
// Attach to player. Manages grenade count, aim, throw arc.
// Uses GrenadeThrowable prefab for the projectile.
// Unlocked at Level 11. Count persisted via SaveManager.
// ============================================================

using UnityEngine;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;

namespace ZombieApocalypse.Weapons
{
    public class GrenadeWeapon : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera     _playerCamera;
        [SerializeField] private Transform  _throwOrigin;       // near camera/hand position
        [SerializeField] private GameObject _grenadeThrowablePrefab;

        [Header("Grenade Config")]
        [SerializeField] private GrenadeStats _grenadeStats = new GrenadeStats();

        [Header("Throw")]
        [SerializeField] private KeyCode _throwKey = KeyCode.G;

        private int _grenadeCount = 0;

        // ── Lifecycle ─────────────────────────────────────────

        private void Start()
        {
            if (_playerCamera == null) _playerCamera = Camera.main;

            // Load count from save
            _grenadeCount = SaveManager.Instance?.GetGrenadeCount() ?? 0;
            GameEvents.PublishGrenadeCountChanged(_grenadeCount);
        }

        private void Update()
        {
            if (!GameManager.Instance.IsPlaying) return;

            if (Input.GetKeyDown(_throwKey))
                ThrowGrenade();
        }

        // ── Public API ────────────────────────────────────────

        public void AddGrenades(int amount)
        {
            _grenadeCount = Mathf.Min(_grenadeCount + amount, _grenadeStats.MaxCarry);
            SaveManager.Instance?.SetGrenadeCount(_grenadeCount);
            GameEvents.PublishGrenadeCountChanged(_grenadeCount);
        }

        // ── Throw ─────────────────────────────────────────────

        private void ThrowGrenade()
        {
            if (_grenadeCount <= 0) return;
            if (_grenadeThrowablePrefab == null) return;

            _grenadeCount--;
            SaveManager.Instance?.SetGrenadeCount(_grenadeCount);
            GameEvents.PublishGrenadeCountChanged(_grenadeCount);
            GameEvents.PublishAudioEvent(AudioEventType.GrenadeThrow, transform.position);
            GameEvents.PublishAudioEvent(AudioEventType.GrenadePin, transform.position);

            // Spawn at throw origin or camera position
            Vector3 spawnPos = _throwOrigin != null
                ? _throwOrigin.position
                : _playerCamera.transform.position + _playerCamera.transform.forward * 0.5f;

            var go = Instantiate(_grenadeThrowablePrefab, spawnPos, Quaternion.identity);
            var grenade = go.GetComponent<GrenadeThrowable>();

            if (grenade != null)
            {
                Vector3 throwDir = _playerCamera.transform.forward
                                 + _playerCamera.transform.up * 0.2f; // slight upward arc
                grenade.Initialize(_grenadeStats, throwDir.normalized, _grenadeStats.ThrowForce);
            }
        }
    }
}
