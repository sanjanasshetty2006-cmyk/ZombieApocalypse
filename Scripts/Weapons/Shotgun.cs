// ============================================================
// Shotgun.cs — Shotgun weapon: multi-pellet spread, hitscan
// Extends WeaponBase. Unlocked after Level 5 completion.
// ============================================================

using UnityEngine;
using ZombieApocalypse.Core;

namespace ZombieApocalypse.Weapons
{
    public class Shotgun : WeaponBase
    {
        [Header("Shotgun Specific")]
        [SerializeField] private int   _pelletCount    = 8;
        [SerializeField] private float _pelletSpread   = 5f;    // degrees cone
        [SerializeField] private float _pelletDamage   = 15f;   // per pellet (8x = 120 total max)

        protected override void OnWeaponStart()
        {
            // Apply default stats if not configured in Inspector
            if (_stats == null || _stats.WeaponName == "Pistol")
            {
                _stats = new WeaponStats
                {
                    WeaponName   = "Shotgun",
                    Type         = WeaponType.Shotgun,
                    Damage       = _pelletDamage,
                    MagazineSize = 8,
                    ReserveAmmo  = 48,
                    FireRate     = 0.8f,
                    ReloadTime   = 2.5f,
                    Range        = 40f,
                    Spread       = _pelletSpread
                };
            }
        }

        protected override AudioEventType GetFireAudioEvent()        => AudioEventType.ShotgunFire;
        protected override AudioEventType GetEmptyAudioEvent()       => AudioEventType.ShotgunEmpty;
        protected override AudioEventType GetReloadStartAudioEvent() => AudioEventType.ShotgunReloadStart;
        protected override AudioEventType GetReloadEndAudioEvent()   => AudioEventType.ShotgunReloadEnd;

        protected override void PerformFire()
        {
            if (_playerCamera == null) return;

            // Fire each pellet as an independent raycast
            for (int i = 0; i < _pelletCount; i++)
            {
                // Randomize direction within spread cone
                Vector3 spread = new Vector3(
                    Random.Range(-_pelletSpread, _pelletSpread),
                    Random.Range(-_pelletSpread, _pelletSpread),
                    0f) * 0.017453f; // degrees to radians

                Vector3 dir = _playerCamera.transform.rotation * (Vector3.forward + spread);

                if (Physics.Raycast(_playerCamera.transform.position, dir,
                        out RaycastHit hit, _stats.Range, _shootableLayers))
                {
                    ProcessHit(hit, _pelletDamage * DamageMultiplier);
                }
            }
        }
    }
}
