// ============================================================
// ShopCatalog.cs — ScriptableObject defining all shop items
// Create via Assets > Create > ZombieApocalypse > Shop Catalog
// Assign to ShopManager in Inspector.
// ============================================================

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ZombieApocalypse.Core;

namespace ZombieApocalypse.Managers
{
    [CreateAssetMenu(
        fileName = "ShopCatalog",
        menuName  = "ZombieApocalypse/Shop Catalog",
        order     = 2)]
    public class ShopCatalog : ScriptableObject
    {
        [SerializeField] private List<ShopItemData> _items = new List<ShopItemData>();

        public List<ShopItemData> AllItems => _items;

        public List<ShopItemData> GetByCategory(ShopCategory category)
            => _items.Where(i => i.Category == category).ToList();

        public ShopItemData GetByID(string id)
            => _items.FirstOrDefault(i => i.ItemID == id);

        // ── Default Item Definitions ──────────────────────────
        // These can be replaced by Inspector configuration.

        private void Reset()
        {
            _items = new List<ShopItemData>
            {
                // ── Ammo ─────────────────────────────────────
                new ShopItemData { ItemID="ammo_pistol",   DisplayName="Pistol Ammo (60)",  Category=ShopCategory.Ammo,   Cost=30,  AmmoAmount=60,  WeaponType=WeaponType.Pistol       },
                new ShopItemData { ItemID="ammo_shotgun",  DisplayName="Shotgun Ammo (24)", Category=ShopCategory.Ammo,   Cost=50,  AmmoAmount=24,  WeaponType=WeaponType.Shotgun      },
                new ShopItemData { ItemID="ammo_rifle",    DisplayName="Rifle Ammo (90)",   Category=ShopCategory.Ammo,   Cost=70,  AmmoAmount=90,  WeaponType=WeaponType.AssaultRifle },
                new ShopItemData { ItemID="ammo_grenade",  DisplayName="Grenades (2)",      Category=ShopCategory.Ammo,   Cost=100, AmmoAmount=2,   WeaponType=WeaponType.Grenade      },

                // ── Weapons ───────────────────────────────────
                new ShopItemData { ItemID="weapon_shotgun",DisplayName="Shotgun",           Category=ShopCategory.Weapon, Cost=500, WeaponType=WeaponType.Shotgun      },
                new ShopItemData { ItemID="weapon_rifle",  DisplayName="Assault Rifle",     Category=ShopCategory.Weapon, Cost=800, WeaponType=WeaponType.AssaultRifle },
                new ShopItemData { ItemID="weapon_grenade",DisplayName="Grenade Unlock",    Category=ShopCategory.Weapon, Cost=300, WeaponType=WeaponType.Grenade      },

                // ── Medkits ───────────────────────────────────
                new ShopItemData { ItemID="medkit_small",  DisplayName="Small Medkit",      Category=ShopCategory.Medkit, Cost=40,  HealAmount=25f },
                new ShopItemData { ItemID="medkit_large",  DisplayName="Large Medkit",      Category=ShopCategory.Medkit, Cost=100, HealAmount=75f },
                new ShopItemData { ItemID="medkit_full",   DisplayName="Full Restore",      Category=ShopCategory.Medkit, Cost=200, HealAmount=999f},

                // ── Armor ─────────────────────────────────────
                new ShopItemData { ItemID="armor_tier1",   DisplayName="Light Armor (10%)", Category=ShopCategory.Armor,  Cost=200 },
                new ShopItemData { ItemID="armor_tier2",   DisplayName="Heavy Armor (20%)", Category=ShopCategory.Armor,  Cost=400 },
                new ShopItemData { ItemID="armor_tier3",   DisplayName="Max Armor (30%)",   Category=ShopCategory.Armor,  Cost=700 },

                // ── Upgrades ──────────────────────────────────
                new ShopItemData { ItemID="pistol_Damage", DisplayName="Pistol Damage +15%",Category=ShopCategory.Upgrade,Cost=150, WeaponType=WeaponType.Pistol       },
                new ShopItemData { ItemID="pistol_Reload", DisplayName="Pistol Reload -15%",Category=ShopCategory.Upgrade,Cost=100, WeaponType=WeaponType.Pistol       },
                new ShopItemData { ItemID="pistol_Ammo",   DisplayName="Pistol Mag +25%",  Category=ShopCategory.Upgrade,Cost=100, WeaponType=WeaponType.Pistol       },
                new ShopItemData { ItemID="shotgun_Damage",DisplayName="Shotgun Dmg +15%", Category=ShopCategory.Upgrade,Cost=200, WeaponType=WeaponType.Shotgun      },
                new ShopItemData { ItemID="shotgun_Ammo",  DisplayName="Shotgun Mag +25%", Category=ShopCategory.Upgrade,Cost=150, WeaponType=WeaponType.Shotgun      },
                new ShopItemData { ItemID="rifle_Damage",  DisplayName="Rifle Dmg +15%",   Category=ShopCategory.Upgrade,Cost=250, WeaponType=WeaponType.AssaultRifle },
                new ShopItemData { ItemID="rifle_Reload",  DisplayName="Rifle Reload -15%",Category=ShopCategory.Upgrade,Cost=200, WeaponType=WeaponType.AssaultRifle },
                new ShopItemData { ItemID="rifle_Ammo",    DisplayName="Rifle Mag +25%",   Category=ShopCategory.Upgrade,Cost=200, WeaponType=WeaponType.AssaultRifle },
            };
        }
    }
}
