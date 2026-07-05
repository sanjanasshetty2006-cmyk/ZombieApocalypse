// ============================================================
// WeaponBase.cs — Abstract base for Phase 2 weapons
// Phase 1 Pistol implements IWeapon directly (untouched).
// Shotgun and AssaultRifle inherit from this.
// Provides: ammo management, reload coroutine, fire rate cooldown,
//           raycast helper, muzzle flash, bullet impact, event publishing.
// ============================================================

using System.Collections;
using UnityEngine;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;

namespace ZombieApocalypse.Weapons
{
    [RequireComponent(typeof(Animator))]
    public abstract class WeaponBase : MonoBehaviour, IWeapon
    {
        // ── Inspector ─────────────────────────────────────────
        [Header("Base Stats")]
        [SerializeField] protected WeaponStats _stats;

        [Header("References")]
        [SerializeField] protected Camera     _playerCamera;
        [SerializeField] protected Transform  _muzzlePoint;
        [SerializeField] protected GameObject _muzzleFlashPrefab;
        [SerializeField] protected GameObject _bulletImpactPrefab;
        [SerializeField] protected LayerMask  _shootableLayers;
        [SerializeField] protected Animator   _weaponAnimator;

        // ── IWeapon ───────────────────────────────────────────
        public string WeaponName  => _stats.WeaponName;
        public int    CurrentAmmo => _currentAmmo;
        public int    ReserveAmmo => _reserveAmmo;
        public bool   CanFire     => _currentAmmo > 0 && !_isReloading && _fireCooldown <= 0f;
        public bool   IsReloading => _isReloading;

        // ── Shared State ──────────────────────────────────────
        protected int   _currentAmmo;
        protected int   _reserveAmmo;
        protected bool  _isReloading  = false;
        protected float _fireCooldown = 0f;

        // Skill multipliers — applied by SkillSystem after equip
        public float DamageMultiplier    { get; set; } = 1f;
        public float ReloadSpeedMult     { get; set; } = 1f;

        // ── Lifecycle ─────────────────────────────────────────

        protected virtual void Start()
        {
            _currentAmmo = _stats.MagazineSize;
            _reserveAmmo = _stats.ReserveAmmo;

            if (_playerCamera == null) _playerCamera = Camera.main;
            if (_weaponAnimator == null) _weaponAnimator = GetComponent<Animator>();

            PublishAmmo();
            GameEvents.PublishWeaponEquipped(_stats.Type);
            OnWeaponStart();
        }

        protected virtual void Update()
        {
            if (!GameManager.Instance.IsPlaying) return;

            _fireCooldown -= Time.deltaTime;

            HandleInput();
        }

        // ── Extension Hooks ───────────────────────────────────

        /// <summary>Called at end of Start(). Override for weapon-specific init.</summary>
        protected virtual void OnWeaponStart() { }

        /// <summary>Handle fire/reload input. Default: Fire1 + R.</summary>
        protected virtual void HandleInput()
        {
            if (Input.GetButton("Fire1")) Fire();
            if (Input.GetKeyDown(KeyCode.R) && !_isReloading) Reload();
        }

        /// <summary>Override to change what audio fires on shoot.</summary>
        protected abstract AudioEventType GetFireAudioEvent();
        protected abstract AudioEventType GetEmptyAudioEvent();
        protected abstract AudioEventType GetReloadStartAudioEvent();
        protected abstract AudioEventType GetReloadEndAudioEvent();

        // ── IWeapon Implementation ────────────────────────────

        public virtual void Fire()
        {
            if (!CanFire)
            {
                if (_currentAmmo == 0 && !_isReloading)
                {
                    GameEvents.PublishAudioEvent(GetEmptyAudioEvent(), transform.position);
                    Reload();
                }
                return;
            }

            _currentAmmo--;
            _fireCooldown = 1f / _stats.FireRate;

            PerformFire();
            SpawnMuzzleFlash();

            _weaponAnimator?.SetTrigger("Fire");
            GameEvents.PublishAudioEvent(GetFireAudioEvent(), transform.position);
            GameEvents.PublishWeaponFired();
            GameEvents.PublishShotFired();
            SaveManager.Instance?.RecordShotFired();
            PublishAmmo();

            if (_currentAmmo == 0 && _reserveAmmo > 0) Reload();
        }

        /// <summary>Override to define what happens when fire is triggered (raycast / physics).</summary>
        protected abstract void PerformFire();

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

        // ── Reload ────────────────────────────────────────────

        protected virtual IEnumerator ReloadRoutine()
        {
            _isReloading = true;
            _weaponAnimator?.SetTrigger("Reload");

            GameEvents.PublishAudioEvent(GetReloadStartAudioEvent(), transform.position);
            GameEvents.PublishWeaponReloadStart();

            float reloadTime = _stats.ReloadTime * ReloadSpeedMult;
            yield return new WaitForSeconds(reloadTime);

            int needed    = _stats.MagazineSize - _currentAmmo;
            int take      = Mathf.Min(needed, _reserveAmmo);
            _currentAmmo += take;
            _reserveAmmo -= take;

            _isReloading = false;
            GameEvents.PublishAudioEvent(GetReloadEndAudioEvent(), transform.position);
            GameEvents.PublishWeaponReloadEnd();
            PublishAmmo();
        }

        // ── Raycast Helpers ───────────────────────────────────

        /// <summary>Single centered raycast from camera.</summary>
        protected bool FireRaycast(out RaycastHit hit, float spread = 0f)
        {
            if (_playerCamera == null) { hit = default; return false; }

            Vector3 dir = _playerCamera.transform.forward;
            if (spread > 0f)
            {
                dir += _playerCamera.transform.right * Random.Range(-spread, spread) * 0.01f
                     + _playerCamera.transform.up    * Random.Range(-spread, spread) * 0.01f;
            }

            return Physics.Raycast(
                _playerCamera.transform.position, dir, out hit, _stats.Range, _shootableLayers);
        }

        /// <summary>Process a single raycast hit — damage or impact VFX.</summary>
        protected void ProcessHit(RaycastHit hit, float damageOverride = -1f)
        {
            float damage = damageOverride >= 0f ? damageOverride : _stats.Damage * DamageMultiplier;

            var damageable = hit.collider.GetComponentInParent<IDamageable>();
            if (damageable != null && damageable.IsAlive)
            {
                var info = new DamageInfo(damage, DamageType.Bullet, hit.point, hit.normal, gameObject);
                damageable.TakeDamage(damage, info);
                GameEvents.PublishAudioEvent(AudioEventType.BulletImpactFlesh, hit.point);
            }
            else
            {
                SpawnBulletImpact(hit.point, hit.normal);
                GameEvents.PublishAudioEvent(AudioEventType.BulletImpactConcrete, hit.point);
            }
        }

        // ── VFX ──────────────────────────────────────────────

        protected void SpawnMuzzleFlash()
        {
            if (_muzzleFlashPrefab == null || _muzzlePoint == null) return;
            var flash = Instantiate(_muzzleFlashPrefab, _muzzlePoint.position, _muzzlePoint.rotation);
            Destroy(flash, 0.05f);
        }

        protected void SpawnBulletImpact(Vector3 pos, Vector3 normal)
        {
            if (_bulletImpactPrefab == null) return;
            var impact = Instantiate(_bulletImpactPrefab, pos, Quaternion.LookRotation(normal));
            Destroy(impact, 2f);
        }

        // ── Helpers ──────────────────────────────────────────

        protected void PublishAmmo() => GameEvents.PublishAmmoChanged(_currentAmmo, _reserveAmmo);
    }
}
