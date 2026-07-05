// ============================================================
// ShopManager.cs — In-game shop accessible between levels
// Uses existing PlayerStatsManager coin system.
// Manages ammo, weapons, medkits, armor, and upgrade purchases.
// Persists purchases via SaveManager.
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;
using ZombieApocalypse.Player;
using ZombieApocalypse.Weapons;

namespace ZombieApocalypse.Managers
{
    public class ShopManager : Singleton<ShopManager>
    {
        [Header("Shop Catalog")]
        [SerializeField] private ShopCatalog _catalog;

        private PlayerStatsManager _statsManager;
        private WeaponManager      _weaponManager;
        private ArmorSystem        _armorSystem;

        // ── Lifecycle ─────────────────────────────────────────

        protected override void OnInitialize()
        {
            // ShopManager persists but needs per-scene references resolved at shop open time
        }

        private void OnEnable()
        {
            GameEvents.OnShopOpened += HandleShopOpened;
        }

        private void OnDisable()
        {
            GameEvents.OnShopOpened -= HandleShopOpened;
        }

        // ── Public API ────────────────────────────────────────

        /// <summary>Attempt to purchase an item. Returns true if successful.</summary>
        public bool TryPurchase(ShopItemData item)
        {
            ResolvePlayerRefs();

            if (_statsManager == null) return false;
            if (_statsManager.Stats.Coins < item.Cost) return false;

            bool success = ExecutePurchase(item);
            if (!success) return false;

            _statsManager.SpendCoins(item.Cost);
            GameEvents.PublishShopItemPurchased(item);
            GameEvents.PublishAudioEvent(AudioEventType.ShopPurchase, Vector3.zero);
            return true;
        }

        public List<ShopItemData> GetCatalogByCategory(ShopCategory category)
        {
            return _catalog != null
                ? _catalog.GetByCategory(category)
                : new List<ShopItemData>();
        }

        public bool CanAfford(int cost)
        {
            ResolvePlayerRefs();
            return _statsManager != null && _statsManager.Stats.Coins >= cost;
        }

        // ── Purchase Execution ────────────────────────────────

        private bool ExecutePurchase(ShopItemData item)
        {
            switch (item.Category)
            {
                case ShopCategory.Ammo:
                    return BuyAmmo(item);

                case ShopCategory.Weapon:
                    return BuyWeapon(item);

                case ShopCategory.Medkit:
                    return BuyMedkit(item);

                case ShopCategory.Armor:
                    return BuyArmor(item);

                case ShopCategory.Upgrade:
                    return BuyUpgrade(item);

                default:
                    return false;
            }
        }

        private bool BuyAmmo(ShopItemData item)
        {
            if (_weaponManager == null) return false;
            var weapon = _weaponManager.GetEquippedWeapon();
            if (weapon == null) return false;
            weapon.AddAmmo(item.AmmoAmount);
            return true;
        }

        private bool BuyWeapon(ShopItemData item)
        {
            if (SaveManager.Instance.OwnsWeapon(item.WeaponType)) return false;
            SaveManager.Instance.UnlockWeapon(item.WeaponType);
            return true;
        }

        private bool BuyMedkit(ShopItemData item)
        {
            var health = FindObjectOfType<PlayerHealth>();
            if (health == null) return false;
            health.Heal(item.HealAmount);
            return true;
        }

        private bool BuyArmor(ShopItemData item)
        {
            if (_armorSystem == null) return false;
            int current = SaveManager.Instance.GetArmorLevel();
            if (current >= ArmorData.MaxArmorLevel) return false;
            _armorSystem.SetArmorLevel(current + 1);
            return true;
        }

        private bool BuyUpgrade(ShopItemData item)
        {
            // Weapon upgrades — stored in SaveManager
            var weaponType = item.WeaponType;
            var upgradeData = SaveManager.Instance.GetWeaponUpgrade(weaponType);

            if (item.ItemID.Contains("_Damage"))
            {
                if (upgradeData.DamageLevel >= WeaponUpgradeData.MaxUpgradeLevel) return false;
                upgradeData.DamageLevel++;
            }
            else if (item.ItemID.Contains("_Ammo"))
            {
                if (upgradeData.AmmoLevel >= WeaponUpgradeData.MaxUpgradeLevel) return false;
                upgradeData.AmmoLevel++;
            }
            else if (item.ItemID.Contains("_Reload"))
            {
                if (upgradeData.ReloadLevel >= WeaponUpgradeData.MaxUpgradeLevel) return false;
                upgradeData.ReloadLevel++;
            }
            else return false;

            SaveManager.Instance.SaveWeaponUpgrade(upgradeData);
            return true;
        }

        // ── Helpers ──────────────────────────────────────────

        private void ResolvePlayerRefs()
        {
            if (_statsManager == null)
                _statsManager = FindObjectOfType<PlayerStatsManager>();
            if (_weaponManager == null)
                _weaponManager = FindObjectOfType<WeaponManager>();
            if (_armorSystem == null)
                _armorSystem = FindObjectOfType<ArmorSystem>();
        }

        private void HandleShopOpened(bool isOpen)
        {
            ResolvePlayerRefs();
        }
    }
}
