// ============================================================
// Pistol.cs — Pistol weapon: fire, reload, ammo management
// Uses raycast-based hitscan shooting. Implements IWeapon.
// ============================================================

using System.Collections;
using UnityEngine;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;

namespace ZombieApocalypse.Weapons
{
    public class Pistol : MonoBehaviour, IWeapon
    {
        // ── Inspector ─────────────────────────────────────────
        [Header("Stats")]
        [SerializeField] private WeaponStats _stats = new WeaponStats
        {
            WeaponName   = "Pistol",
            Type         = WeaponType.Pistol,
            Damage       = 25f,
            MagazineSize = 12,
            ReserveAmmo  = 120,
            FireRate     = 2f,
            ReloadTime   = 1.5f,
            Range        = 100f,
            Spread       = 0.5f
        };

        [Header("References")]
        [SerializeField] private Camera        _playerCamera;
        [SerializeField] private Transform     _muzzlePoint;
        [SerializeField] private GameObject    _muzzleFlashPrefab;
        [SerializeField] private GameObject    _bulletImpactPrefab;
        [SerializeField] private LayerMask     _shootableLayers;
        [SerializeField] private Animator      _weaponAnimator;

        // ── IWeapon ───────────────────────────────────────────
        public string WeaponName  => _stats.WeaponName;
        public int    CurrentAmmo => _currentAmmo;
        public int    ReserveAmmo => _reserveAmmo;
        public bool   CanFire     => _currentAmmo > 0 && !_isReloading && _fireCooldown <= 0f;
        public bool   IsReloading => _isReloading;

        // ── Private ───────────────────────────────────────────
        private int   _currentAmmo;
        private int   _reserveAmmo;
        private bool  _isReloading  = false;
        private float _fireCooldown = 0f;

        // ── Lifecycle ─────────────────────────────────────────
        private void Start()
        {
            _currentAmmo = _stats.MagazineSize;
            _reserveAmmo = _stats.ReserveAmmo;

            if (_playerCamera == null)
                _playerCamera = Camera.main;

            PublishAmmo();
            GameEvents.PublishWeaponEquipped(_stats.Type);
        }

        private void Update()
        {
            if (!GameManager.Instance.IsPlaying) return;

            _fireCooldown -= Time.deltaTime;

            if (Input.GetButton("Fire1"))
                Fire();

            if (Input.GetKeyDown(KeyCode.R) && !_isReloading)
                Reload();
        }

        // ── IWeapon Implementation ────────────────────────────

        public void Fire()
        {
            if (!CanFire) 
            {
                if (_currentAmmo == 0 && !_isReloading)
                {
                    // Dry fire click
                    GameEvents.PublishAudioEvent(AudioEventType.PistolEmpty, transform.position);
                    Reload();
                }
                return;
            }

            _currentAmmo--;
            _fireCooldown = 1f / _stats.FireRate;

            PerformRaycast();
            SpawnMuzzleFlash();

            _weaponAnimator?.SetTrigger("Fire");
            GameEvents.PublishAudioEvent(AudioEventType.PistolFire, transform.position);
            GameEvents.PublishWeaponFired();
            GameEvents.PublishShotFired();
            SaveManager.Instance?.RecordShotFired();
            PublishAmmo();

            if (_currentAmmo == 0 && _reserveAmmo > 0)
                Reload();
        }

        public void Reload()
        {
            if (_isReloading) return;
            if (_currentAmmo == _stats.MagazineSize) return;
            if (_reserveAmmo == 0) return;

            StartCoroutine(ReloadRoutine());
        }

        public void AddAmmo(int amount)
        {
            _reserveAmmo += amount;
            PublishAmmo();
        }

        // ── Raycast ───────────────────────────────────────────

        private void PerformRaycast()
        {
            if (_playerCamera == null) return;

            // Calculate spread
            float spread = _stats.Spread;
            Vector3 direction = _playerCamera.transform.forward
                + _playerCamera.transform.right   * Random.Range(-spread, spread) * 0.01f
                + _playerCamera.transform.up      * Random.Range(-spread, spread) * 0.01f;

            Ray ray = new Ray(_playerCamera.transform.position, direction);

            if (Physics.Raycast(ray, out RaycastHit hit, _stats.Range, _shootableLayers))
            {
                HandleHit(hit);
            }
        }

        private void HandleHit(RaycastHit hit)
        {
            // Damage
            var damageable = hit.collider.GetComponentInParent<IDamageable>();
            if (damageable != null && damageable.IsAlive)
            {
                var info = new DamageInfo(
                    _stats.Damage,
                    DamageType.Bullet,
                    hit.point,
                    hit.normal,
                    gameObject
                );
                damageable.TakeDamage(_stats.Damage, info);

                GameEvents.PublishAudioEvent(AudioEventType.BulletImpactFlesh, hit.point);
            }
            else
            {
                // Environmental impact
                SpawnBulletImpact(hit.point, hit.normal);
                GameEvents.PublishAudioEvent(AudioEventType.BulletImpactConcrete, hit.point);
            }
        }

        // ── Reload Coroutine ──────────────────────────────────

        private IEnumerator ReloadRoutine()
        {
            _isReloading = true;
            _weaponAnimator?.SetTrigger("Reload");

            GameEvents.PublishAudioEvent(AudioEventType.PistolReloadStart, transform.position);
            GameEvents.PublishWeaponReloadStart();

            yield return new WaitForSeconds(_stats.ReloadTime);

            int needed   = _stats.MagazineSize - _currentAmmo;
            int take     = Mathf.Min(needed, _reserveAmmo);
            _currentAmmo += take;
            _reserveAmmo -= take;

            _isReloading = false;
            GameEvents.PublishAudioEvent(AudioEventType.PistolReloadEnd, transform.position);
            GameEvents.PublishWeaponReloadEnd();
            PublishAmmo();
        }

        // ── Visual Effects ────────────────────────────────────

        private void SpawnMuzzleFlash()
        {
            if (_muzzleFlashPrefab == null || _muzzlePoint == null) return;
            var flash = Instantiate(_muzzleFlashPrefab, _muzzlePoint.position, _muzzlePoint.rotation);
            Destroy(flash, 0.05f);
        }

        private void SpawnBulletImpact(Vector3 position, Vector3 normal)
        {
            if (_bulletImpactPrefab == null) return;
            var impact = Instantiate(_bulletImpactPrefab, position,
                                     Quaternion.LookRotation(normal));
            Destroy(impact, 2f);
        }

        // ── Helpers ──────────────────────────────────────────
        private void PublishAmmo() => GameEvents.PublishAmmoChanged(_currentAmmo, _reserveAmmo);
    }
}
