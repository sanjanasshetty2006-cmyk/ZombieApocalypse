// ============================================================
// AssaultRifle.cs — Full-auto weapon with recoil accumulation
// Extends WeaponBase. Unlocked after Level 10 completion.
// ============================================================

using UnityEngine;
using ZombieApocalypse.Core;

namespace ZombieApocalypse.Weapons
{
    public class AssaultRifle : WeaponBase
    {
        [Header("Assault Rifle Specific")]
        [SerializeField] private float _recoilPerShot     = 0.3f;   // degrees kick per shot
        [SerializeField] private float _recoilRecovery    = 4f;     // degrees recovered per second
        [SerializeField] private float _maxRecoil         = 6f;     // degrees max accumulated
        [SerializeField] private float _spreadPerRecoil   = 0.5f;   // spread multiplier from recoil

        private float _currentRecoil = 0f;

        protected override void OnWeaponStart()
        {
            if (_stats == null || _stats.WeaponName == "Pistol")
            {
                _stats = new WeaponStats
                {
                    WeaponName   = "Assault Rifle",
                    Type         = WeaponType.AssaultRifle,
                    Damage       = 20f,
                    MagazineSize = 30,
                    ReserveAmmo  = 180,
                    FireRate     = 8f,      // 8 rounds per second (full-auto)
                    ReloadTime   = 2.2f,
                    Range        = 120f,
                    Spread       = 0.3f
                };
            }
        }

        // Full-auto: hold Fire1
        protected override void HandleInput()
        {
            if (Input.GetButton("Fire1")) Fire();
            if (Input.GetKeyDown(KeyCode.R) && !_isReloading) Reload();
        }

        protected override void PerformFire()
        {
            // Accumulate recoil
            _currentRecoil = Mathf.Min(_currentRecoil + _recoilPerShot, _maxRecoil);

            float spread = _stats.Spread + (_currentRecoil * _spreadPerRecoil);

            if (FireRaycast(out RaycastHit hit, spread))
                ProcessHit(hit);

            ApplyCameraRecoil();
        }

        protected override void Update()
        {
            base.Update();

            // Recover recoil over time
            _currentRecoil = Mathf.Max(0f, _currentRecoil - _recoilRecovery * Time.deltaTime);
        }

        private void ApplyCameraRecoil()
        {
            if (_playerCamera == null) return;

            // Visual-only recoil kick — does not affect the raycast origin
            // CameraHolder parent is rotated; recovers naturally via recoil recovery
            _playerCamera.transform.localRotation *= Quaternion.Euler(-_recoilPerShot, 0f, 0f);
        }

        protected override AudioEventType GetFireAudioEvent()        => AudioEventType.AssaultRifleFire;
        protected override AudioEventType GetEmptyAudioEvent()       => AudioEventType.AssaultRifleEmpty;
        protected override AudioEventType GetReloadStartAudioEvent() => AudioEventType.AssaultRifleReloadStart;
        protected override AudioEventType GetReloadEndAudioEvent()   => AudioEventType.AssaultRifleReloadEnd;
    }
}
