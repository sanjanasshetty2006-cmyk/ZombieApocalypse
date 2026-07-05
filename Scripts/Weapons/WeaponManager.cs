// ============================================================
// WeaponManager.cs — Per-player weapon slot controller
// Manages equip/unequip, switching between owned weapons.
// Reads ownership from SaveManager. Publishes WeaponSwitched event.
// Place on the Player GameObject alongside PlayerController.
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;

namespace ZombieApocalypse.Weapons
{
    public class WeaponManager : MonoBehaviour
    {
        [Header("Weapon Slots (assign prefab instances as children)")]
        [SerializeField] private GameObject _pistolObject;
        [SerializeField] private GameObject _shotgunObject;
        [SerializeField] private GameObject _assaultRifleObject;
        // Grenade is a separate component on the player, not a slot weapon

        [Header("Input")]
        [SerializeField] private KeyCode _slot1Key = KeyCode.Alpha1;
        [SerializeField] private KeyCode _slot2Key = KeyCode.Alpha2;
        [SerializeField] private KeyCode _slot3Key = KeyCode.Alpha3;

        private WeaponType            _equippedType = WeaponType.Pistol;
        private WeaponType            _previousType = WeaponType.Pistol;

        private readonly Dictionary<WeaponType, GameObject> _weaponObjects
            = new Dictionary<WeaponType, GameObject>();

        // ── Lifecycle ─────────────────────────────────────────

        private void Start()
        {
            RegisterWeapons();
            EquipFromSave();
        }

        private void Update()
        {
            if (!GameManager.Instance.IsPlaying) return;
            HandleSwitchInput();
        }

        // ── Public API ────────────────────────────────────────

        public WeaponType EquippedType => _equippedType;

        public IWeapon GetEquippedWeapon()
        {
            if (_weaponObjects.TryGetValue(_equippedType, out var go) && go != null)
                return go.GetComponent<IWeapon>();
            return null;
        }

        public void EquipWeapon(WeaponType type)
        {
            if (!SaveManager.Instance.OwnsWeapon(type)) return;
            if (_equippedType == type) return;

            _previousType = _equippedType;
            SetWeaponActive(_equippedType, false);
            _equippedType = type;
            SetWeaponActive(_equippedType, true);

            GameEvents.PublishWeaponSwitched(_previousType, _equippedType);
            GameEvents.PublishAudioEvent(AudioEventType.WeaponSwitched, transform.position);

            // Publish ammo for new weapon
            var weapon = GetEquippedWeapon();
            if (weapon != null)
                GameEvents.PublishAmmoChanged(weapon.CurrentAmmo, weapon.ReserveAmmo);
        }

        public void ApplySkillMultipliers(SkillData skills)
        {
            // Push damage + reload multipliers into all owned WeaponBase instances
            foreach (var kvp in _weaponObjects)
            {
                if (kvp.Value == null) continue;
                var wb = kvp.Value.GetComponent<WeaponBase>();
                if (wb == null) continue;
                wb.DamageMultiplier = skills.DamageMultiplier;
                wb.ReloadSpeedMult  = skills.ReloadSpeedMult;
            }
        }

        // ── Private ──────────────────────────────────────────

        private void RegisterWeapons()
        {
            if (_pistolObject        != null) _weaponObjects[WeaponType.Pistol]       = _pistolObject;
            if (_shotgunObject       != null) _weaponObjects[WeaponType.Shotgun]      = _shotgunObject;
            if (_assaultRifleObject  != null) _weaponObjects[WeaponType.AssaultRifle] = _assaultRifleObject;

            // Hide all to start
            foreach (var kvp in _weaponObjects)
                SetWeaponActive(kvp.Key, false);
        }

        private void EquipFromSave()
        {
            // Equip best owned weapon by default
            if (SaveManager.Instance.OwnsWeapon(WeaponType.AssaultRifle))
                EquipWeapon(WeaponType.AssaultRifle);
            else if (SaveManager.Instance.OwnsWeapon(WeaponType.Shotgun))
                EquipWeapon(WeaponType.Shotgun);
            else
                EquipWeapon(WeaponType.Pistol);
        }

        private void HandleSwitchInput()
        {
            if (Input.GetKeyDown(_slot1Key)) EquipWeapon(WeaponType.Pistol);
            if (Input.GetKeyDown(_slot2Key)) EquipWeapon(WeaponType.Shotgun);
            if (Input.GetKeyDown(_slot3Key)) EquipWeapon(WeaponType.AssaultRifle);

            // Scroll wheel
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (scroll != 0f) CycleWeapon(scroll > 0f);
        }

        private void CycleWeapon(bool forward)
        {
            var owned = new List<WeaponType>();
            foreach (WeaponType t in System.Enum.GetValues(typeof(WeaponType)))
            {
                if (t != WeaponType.Grenade && SaveManager.Instance.OwnsWeapon(t))
                    owned.Add(t);
            }
            if (owned.Count <= 1) return;

            int idx  = owned.IndexOf(_equippedType);
            int next = (idx + (forward ? 1 : -1) + owned.Count) % owned.Count;
            EquipWeapon(owned[next]);
        }

        private void SetWeaponActive(WeaponType type, bool active)
        {
            if (_weaponObjects.TryGetValue(type, out var go) && go != null)
                go.SetActive(active);
        }
    }
}
